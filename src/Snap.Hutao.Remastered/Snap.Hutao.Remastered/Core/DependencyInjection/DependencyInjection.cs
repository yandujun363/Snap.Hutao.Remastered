// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Microsoft.EntityFrameworkCore;
using Microsoft.Windows.Globalization;
using Quartz;
using Snap.Hutao.Remastered.Core.Logging;
using Snap.Hutao.Remastered.Service;
using Snap.Hutao.Remastered.Service.AI;
using Snap.Hutao.Remastered.Service.Notification;
using Snap.Hutao.Remastered.Web.Response;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Snap.Hutao.Remastered.Core.DependencyInjection;

public static class DependencyInjection
{
    public static ServiceProvider Initialize(bool isDefault = false)
    {
        // Diagnostics stay on this machine: structured loggers and the legacy Trace calls share one
        // file under {data directory}/logs. Nothing is uploaded anywhere.
        FileLogSink logSink = FileLogSink.Default;
        TraceLogListener.Install(logSink);

        IServiceCollection services = new ServiceCollection()

            // Microsoft extension
            .AddLogging(builder =>
            {
                builder
                    .SetMinimumLevel(LogLevel.Trace)
                    .AddFilter(DbLoggerCategory.Database.Command.Name, level => level >= LogLevel.Information)
                    .AddFilter(DbLoggerCategory.Query.Name, level => level >= LogLevel.Information)
                    // The file keeps information and above; verbose framework chatter stays on the debugger only.
                    .AddFilter<FileLoggerProvider>(null, LogLevel.Information)
                    // Framework chatter would drown the file: every SQL statement and two lines per HTTP request.
                    // A full prefetch alone produced ~16k of the 18.7k lines in a 19-minute session.
                    .AddFilter<FileLoggerProvider>("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning)
                    .AddFilter<FileLoggerProvider>("System.Net.Http.HttpClient", LogLevel.Warning)
                    .AddProvider(new FileLoggerProvider(logSink))
                    .AddDebug();
            })
            .AddMemoryCache()

            // Quartz
            .AddQuartz()

            // Hutao extensions
            .AddJsonOptions()
            .AddDatabase()
            .AddServices()
            .AddAccountInsightsAgent()
            .AddResponseValidation()
            .AddConfiguredHttpClients()

            // Discrete services
            .AddSingleton<IMessenger, WeakReferenceMessenger>();

        ServiceProvider serviceProvider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        if (isDefault)
        {
            Ioc.Default.ConfigureServices(serviceProvider);
        }

        serviceProvider.InitializeCulture();
        serviceProvider.InitializeNotification();

        return serviceProvider;
    }

    extension(IServiceProvider serviceProvider)
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void InitializeCulture()
        {
            CultureOptions cultureOptions = serviceProvider.GetRequiredService<CultureOptions>();
            cultureOptions.SystemCulture = CultureInfo.CurrentCulture;

            CultureInfo cultureInfo = cultureOptions.CurrentCulture.Value;

            CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
            CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
            CultureInfo.CurrentCulture = cultureInfo;
            CultureInfo.CurrentUICulture = cultureInfo;

            try
            {
                ApplicationLanguages.PrimaryLanguageOverride = cultureInfo.Name;
            }
            catch (COMException)
            {
                // 0x80070032 ERROR_NOT_SUPPORTED
            }

            SH.Culture = cultureInfo;
            XamlApplicationLifetime.CultureInfoInitialized = true;

            ILogger<CultureOptions> logger = serviceProvider.GetRequiredService<ILogger<CultureOptions>>();
            logger.LogDebug("System Culture: {System}", cultureOptions.SystemCulture);
            logger.LogDebug("Current Culture: {Current}", cultureInfo);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void InitializeNotification()
        {
            _ = serviceProvider.GetRequiredService<IAppNotificationLifeTime>();
        }
    }
}
