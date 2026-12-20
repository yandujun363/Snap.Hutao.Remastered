// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Core.LifeCycle.InterProcess.Model;
using Snap.Hutao.Remastered.Core.Security.Principal;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;

namespace Snap.Hutao.Remastered.Core.LifeCycle.InterProcess;

[Service(ServiceLifetime.Singleton)]
public sealed partial class PrivateNamedPipeServer : IDisposable
{
    private const int ActivationPayloadLimit = 256 * 1024;
    private static readonly TimeSpan ActivationSessionTimeout = TimeSpan.FromSeconds(5);

    private readonly PrivateNamedPipeMessageDispatcher messageDispatcher;
    private readonly ILogger<PrivateNamedPipeServer> logger;

    private readonly CancellationTokenSource serverTokenSource = new();
    private readonly AsyncLock serverLock = new();

    [GeneratedConstructor]
    public partial PrivateNamedPipeServer(IServiceProvider serviceProvider);

    public void Dispose()
    {
        serverTokenSource.Cancel();
        using AsyncLock.Releaser discard = serverLock.LockAsync().GetAwaiter().GetResult();
        serverTokenSource.Dispose();
    }

    public void Start()
    {
        RunAsync().SafeForget();
    }

    private static NamedPipeServerStream CreatePipeServerStream(string pipeName)
    {
        // The pipe has to serve a non-elevated launch that redirects to an elevated instance.
        // A default descriptor is labeled with the creating process' integrity level, and the
        // mandatory no-write-up policy then denies that non-elevated client, so label the pipe
        // medium and grant its DACL to the current user. Lowering the label at creation time
        // needs SE_SECURITY_NAME, which only the elevated process holds.
        using (SeSecurityPrivilegeScope? privilege = Environment.IsPrivilegedProcess ? SeSecurityPrivilegeScope.TryEnable() : null)
        {
            try
            {
                return NamedPipeServerStreamAcl.Create(
                    pipeName,
                    PipeDirection.InOut,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.WriteThrough,
                    0,
                    0,
                    CreatePipeSecurity(shared: privilege is not null));
            }
            catch (Exception ex) when (privilege is not null)
            {
                // The label could not be applied; keep the pipe usable within one integrity
                // level instead of failing startup.
                return NamedPipeServerStreamAcl.Create(
                    pipeName,
                    PipeDirection.InOut,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.WriteThrough,
                    0,
                    0,
                    CreatePipeSecurity(shared: false));
            }
        }
    }

    private static PipeSecurity CreatePipeSecurity(bool shared)
    {
        PipeSecurity pipeSecurity = new();

        // Only processes of the signed-in account may talk to this pipe. Elevation keeps the
        // same user SID, so a non-elevated launch can still reach an elevated instance, while
        // another local user can no longer write to it.
        string userSid = SecurityIdentifiers.CurrentUser.Value;
        pipeSecurity.SetSecurityDescriptorSddlForm(shared
            ? $"O:{userSid}D:(A;;FA;;;{userSid})S:(ML;;NW;;;ME)"
            : $"O:{userSid}D:(A;;FA;;;{userSid})");

        return pipeSecurity;
    }

    private async ValueTask RunAsync()
    {
        using (await serverLock.LockAsync().ConfigureAwait(false))
        {
            CancellationToken token = serverTokenSource.Token;
            token.ThrowIfCancellationRequested();

            using NamedPipeServerStream activationStream = CreatePipeServerStream(PrivateNamedPipe.ActivationName);
            using CancellationTokenRegistration stop = token.Register(() => activationStream.Dispose());

            await RunListenerAsync(activationStream, token).ConfigureAwait(false);
        }
    }

    private async Task RunListenerAsync(NamedPipeServerStream stream, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await stream.WaitForConnectionAsync(token).ConfigureAwait(false);
                using CancellationTokenSource session = CancellationTokenSource.CreateLinkedTokenSource(token);
                session.CancelAfter(ActivationSessionTimeout);

                try
                {
                    await RunPacketSession(stream, session.Token).ConfigureAwait(false);
                }
                catch (EndOfStreamException)
                {
                    // The client closed its end of the pipe.
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    logger.LogDebug("Startup pipe session timed out");
                }
                catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException)
                {
                    logger.LogDebug(ex, "Pipe session ended before the request completed");
                }
                finally
                {
                    if (!token.IsCancellationRequested)
                    {
                        stream.Disconnect();
                    }
                }
            }
        }
        catch (Exception ex) when (token.IsCancellationRequested && ex is (OperationCanceledException or ObjectDisposedException or IOException))
        {
        }
    }

    private async ValueTask RunPacketSession(NamedPipeServerStream stream, CancellationToken token)
    {
        while (stream.IsConnected && !token.IsCancellationRequested)
        {
            PipePacketHeader header = await stream.ReadPacketHeaderAsync(token).ConfigureAwait(false);
            if (header.Version != PrivateNamedPipe.PrivateVersion)
            {
                return;
            }

            switch (header.Type, header.Command)
            {
                case (PipePacketType.Request, PipePacketCommand.RequestElevationStatus):
                    ElevationStatusResponse status = new(Environment.IsPrivilegedProcess, Environment.ProcessId);
                    stream.WritePacketWithJsonContent(PrivateNamedPipe.PrivateVersion, PipePacketType.Response, PipePacketCommand.ResponseElevationStatus, status);
                    stream.Flush();
                    break;

                case (PipePacketType.Request, PipePacketCommand.RedirectActivation):
                    HutaoActivationArguments? activation = await stream.ReadJsonContentAsync<HutaoActivationArguments>(header, ActivationPayloadLimit, token).ConfigureAwait(false);
                    if (activation is null || XamlApplicationLifetime.Exiting)
                    {
                        return;
                    }

                    messageDispatcher.RedirectedActivation(activation);
                    stream.WritePacket(PrivateNamedPipe.PrivateVersion, PipePacketType.Response, PipePacketCommand.ActivationAccepted);
                    stream.Flush();
                    break;

                case (PipePacketType.SessionTermination, PipePacketCommand.Exit) when IsTrustedExitClient(stream):
                    messageDispatcher.ExitApplication();
                    return;

                default:
                    return;
            }
        }
    }

    private static bool IsTrustedExitClient(NamedPipeServerStream serverStream)
    {
        // An elevated instance is never replaced over the pipe: only an unelevated owner
        // yields to an elevated launch, so a request to exit an elevated process is never
        // legitimate.
        if (Environment.IsPrivilegedProcess)
        {
            return false;
        }

        try
        {
            // Impersonation is based on data already read from the pipe, so this is valid
            // after the packet header above. Compare the client SID, not a user name.
            SecurityIdentifier currentUser = SecurityIdentifiers.CurrentUser;
            bool trusted = false;
            serverStream.RunAsClient(() =>
            {
                using WindowsIdentity client = WindowsIdentity.GetCurrent();
                trusted = client.User is { } clientSid
                    && currentUser.Equals(clientSid)
                    && new WindowsPrincipal(client).IsInRole(WindowsBuiltInRole.Administrator);
            });

            return trusted;
        }
        catch (Exception ex)
        {
            // Without the client's identity the request is not trusted.
            return false;
        }
    }
}