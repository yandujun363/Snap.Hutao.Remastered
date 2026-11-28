// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using CommunityToolkit.Mvvm.ComponentModel;
using Snap.Hutao.Remastered.Core.Setting;
using Snap.Hutao.Remastered.Service;
using Snap.Hutao.Remastered.Service.GachaLog.QueryProvider;
using Snap.Hutao.Remastered.Service.Game;
using Snap.Hutao.Remastered.Service.Notification;
using Snap.Hutao.Remastered.Service.StaticResource;
using System.IO;

namespace Snap.Hutao.Remastered.ViewModel.Setting;

[Service(ServiceLifetime.Scoped)]
public sealed partial class SettingGameViewModel : Abstraction.ViewModel
{
    private readonly LaunchOptions launchOptions;
    private readonly IMessenger messenger;
    private readonly IStaticResourceDownloadService staticResourceDownloadService;

    private CancellationTokenSource? staticResourceDownloadCts;

    [GeneratedConstructor]
    public partial SettingGameViewModel(IServiceProvider serviceProvider);

    public partial AppOptions AppOptions { get; }

    [ObservableProperty]
    public partial bool IsStaticResourceDownloading { get; set; }

    [ObservableProperty]
    public partial string StaticResourceDownloadProgressText { get; set; } = string.Empty;

    [Command("DownloadStaticResourceCommand")]
    private async Task DownloadStaticResourceAsync()
    {
        if (IsStaticResourceDownloading)
        {
            return;
        }

        IsStaticResourceDownloading = true;
        StaticResourceDownloadProgressText = SH.ViewModelSettingStaticResourcePreparing;

        using CancellationTokenSource cancellation = new();
        staticResourceDownloadCts = cancellation;

        try
        {
            // Progress<T> captures the current synchronization context, so these callbacks run on the UI thread.
            Progress<StaticResourceDownloadProgress> progress = new(p =>
            {
                StaticResourceDownloadProgressText = SH.FormatViewPageSettingStaticResourceProgress(p.Completed, p.Total);
            });

            StaticResourceDownloadResult result = await staticResourceDownloadService.DownloadAllAsync(progress, cancellation.Token).ConfigureAwait(true);

            if (result.MetadataUnavailable)
            {
                StaticResourceDownloadProgressText = string.Empty;
                messenger.Send(InfoBarMessage.Warning(SH.ViewModelSettingStaticResourceMetadataNotReady));
                return;
            }

            if (result.Cancelled)
            {
                StaticResourceDownloadProgressText = string.Empty;
            }
            else if (result.Failed is 0 && result.Unavailable is 0)
            {
                messenger.Send(InfoBarMessage.Success(SH.FormatViewModelSettingStaticResourceDownloadCompleted(result.Succeeded)));
            }
            else
            {
                // Public mirrors (enka.network) do not serve every asset; that is not a failure of the download.
                messenger.Send(InfoBarMessage.Warning(SH.FormatViewModelSettingStaticResourceDownloadPartial(result.Succeeded, result.Unavailable, result.Failed)));
            }

            StaticResourceDownloadProgressText = string.Empty;
        }
        catch (OperationCanceledException)
        {
            StaticResourceDownloadProgressText = string.Empty;
        }
        catch (Exception ex)
        {
            messenger.Send(InfoBarMessage.Error(ex));
        }
        finally
        {
            staticResourceDownloadCts = null;
            IsStaticResourceDownloading = false;
        }
    }

    [Command("CancelStaticResourceDownloadCommand")]
    private void CancelStaticResourceDownload()
    {
        staticResourceDownloadCts?.Cancel();
    }

    public bool CloseWhenGameStarted
    {
        get => LocalSetting.Get(SettingKeys.LaunchIsCloseWhenGameStarted, false);
        set
        {
            if (CloseWhenGameStarted == value) return;
            LocalSetting.Set(SettingKeys.LaunchIsCloseWhenGameStarted, value);
            OnPropertyChanged(nameof(CloseWhenGameStarted));
        }
    }

    public bool AutoSignInEnabled
    {
        get => LocalSetting.Get(SettingKeys.AutoSignInEnabled, true);
        set
        {
            if (AutoSignInEnabled == value) return;
            LocalSetting.Set(SettingKeys.AutoSignInEnabled, value);
            OnPropertyChanged(nameof(AutoSignInEnabled));
        }
    }

    [Command("DeleteGameWebCacheCommand")]
    private void DeleteGameWebCache()
    {

        string? gamePath = launchOptions.GamePathEntry.Value?.Path;

        if (string.IsNullOrEmpty(gamePath))
        {
            // TODO: show message
            return;
        }

        string cacheFilePath = GachaLogQueryWebCacheProvider.GetCacheFile(gamePath);
        string? cacheFolder = Path.GetDirectoryName(cacheFilePath);

        if (!Directory.Exists(cacheFolder))
        {
            messenger.Send(InfoBarMessage.Warning(SH.FormatViewModelSettingClearWebCachePathInvalid(cacheFolder)));
            return;
        }

        try
        {
            Directory.Delete(cacheFolder, true);
            messenger.Send(InfoBarMessage.Success(SH.ViewModelSettingClearWebCacheSuccess));
        }
        catch (UnauthorizedAccessException)
        {
            messenger.Send(InfoBarMessage.Warning(SH.ViewModelSettingClearWebCacheFail));
        }
    }
}
