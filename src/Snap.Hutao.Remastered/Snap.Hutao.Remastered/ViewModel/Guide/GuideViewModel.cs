// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.
// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Windows.AppLifecycle;
using Snap.Hutao.Remastered.Core;
using Snap.Hutao.Remastered.Core.Setting;
using Snap.Hutao.Remastered.Core.Shell;
using Snap.Hutao.Remastered.Factory.ContentDialog;
using Snap.Hutao.Remastered.Factory.Picker;
using Snap.Hutao.Remastered.Model;
using Snap.Hutao.Remastered.Service;
using Snap.Hutao.Remastered.Service.Notification;
using Snap.Hutao.Remastered.Service.StaticResource;
using Snap.Hutao.Remastered.UI.Xaml.Control.Theme;
using Snap.Hutao.Remastered.ViewModel.Setting;
using Snap.Hutao.Remastered.Web.Hoyolab;
using Snap.Hutao.Remastered.Web.Response;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;

namespace Snap.Hutao.Remastered.ViewModel.Guide;

[BindableCustomPropertyProvider]
[Service(ServiceLifetime.Singleton)]
public sealed partial class GuideViewModel : Abstraction.ViewModel
{
    private readonly IFileSystemPickerInteraction fileSystemPickerInteraction;
    private readonly IContentDialogFactory contentDialogFactory;
    private readonly IServiceProvider serviceProvider;
    private readonly ITaskContext taskContext;
    private readonly IMessenger messenger;
    private readonly IShellLinkInterop shellLinkInterop;
    private readonly IStaticResourceDownloadService staticResourceDownloadService;

    private CancellationTokenSource? staticResourceDownloadCts;

    [GeneratedConstructor]
    public partial GuideViewModel(IServiceProvider serviceProvider);

    public static string AllCulturesWelcomeText
    {
        get => string.Join('+', CultureOptions.Cultures.Select(c => SH.GetString("GuideWindowTitle", c.Value)));
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StepIndex), nameof(VisibleState))]
    public partial uint State { get; set; }

    partial void PostConstruct(IServiceProvider serviceProvider)
    {
        State = GuideNavigation.Normalize((uint)UnsafeLocalSetting.Get(SettingKeys.GuideState, GuideState.Language));
        SelectedControlMaterial = AppOptions.ControlMaterials.Single(material => material.Value == AppOptions.ControlMaterial.Value);
        AppOptions.ControlMaterial.PropertyChanged += OnControlMaterialChanged;
        ApplyGuideState((GuideState)State);
    }

    partial void OnStateChanged(uint value)
    {
        UnsafeLocalSetting.Set(SettingKeys.GuideState, (GuideState)value);
        ApplyGuideState((GuideState)value);
    }

    public int StepIndex => GuideNavigation.StepIndex(State);

    public uint VisibleState => GuideNavigation.VisibleState(State);

    private void ApplyGuideState(GuideState state)
    {
        switch (state)
        {
            case GuideState.Document:
                IsTermOfServiceAgreed = false;
                IsPrivacyPolicyAgreed = false;
                IsIssueReportAgreed = false;
                IsOpenSourceLicenseAgreed = false;
                IsDownStreamAgreed = false;
                (NextOrCompleteButtonText, IsNextOrCompleteButtonEnabled) = (SH.ViewModelGuideActionNext, false);
                break;
            case GuideState.StaticResource:
                (NextOrCompleteButtonText, IsNextOrCompleteButtonEnabled) = (SH.ViewModelGuideActionNext, true);
                break;
            case GuideState.Material:
                (NextOrCompleteButtonText, IsNextOrCompleteButtonEnabled) = (SH.ViewModelGuideActionComplete, true);
                break;
            case GuideState.Completed:
                (NextOrCompleteButtonText, IsNextOrCompleteButtonEnabled) = (SH.ViewModelGuideActionComplete, true);
                break;
            default:
                (NextOrCompleteButtonText, IsNextOrCompleteButtonEnabled) = (SH.ViewModelGuideActionNext, true);
                break;
        }
    }

    [ObservableProperty]
    public partial string NextOrCompleteButtonText { get; set; } = SH.ViewModelGuideActionNext;

    [ObservableProperty]
    public partial bool IsNextOrCompleteButtonEnabled { get; set; } = true;

    [ObservableProperty]
    public partial bool IsSetDataFolderEnabled { get; set; } = true;

    public partial CultureOptions CultureOptions { get; }

    public partial RuntimeOptions RuntimeOptions { get; }

    public partial AppOptions AppOptions { get; }

    public int ControlMaterialState => (int)AppOptions.ControlMaterial.Value;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ControlMaterialState))]
    public partial NameValue<ControlMaterial>? SelectedControlMaterial { get; set; }

    partial void OnSelectedControlMaterialChanged(NameValue<ControlMaterial>? value)
    {
        if (value is not null && AppOptions.ControlMaterial.Value != value.Value)
        {
            AppOptions.ControlMaterial.Value = value.Value;
            MaterialTheme.Apply(value.Value);
        }
    }

    private void OnControlMaterialChanged(object? sender, PropertyChangedEventArgs args)
    {
        SelectedControlMaterial = AppOptions.ControlMaterials.Single(material => material.Value == AppOptions.ControlMaterial.Value);
        OnPropertyChanged(nameof(ControlMaterialState));
    }

    public void SelectControlMaterial(int index)
    {
        if ((uint)index < (uint)AppOptions.ControlMaterials.Length)
            SelectedControlMaterial = AppOptions.ControlMaterials[index];
    }

    public override void Dispose()
    {
        AppOptions.ControlMaterial.PropertyChanged -= OnControlMaterialChanged;
        base.Dispose();
    }

    // TODO: Replace with IObservableProperty
    public NameCultureInfoValue? SelectedCulture
    {
        get => field ??= Selection.Initialize(CultureOptions.Cultures, CultureOptions.CurrentCulture.Value);
        set
        {
            if (SetProperty(ref field, value) && value is not null)
            {
                if (!Equals(CultureOptions.CurrentCulture.Value, value.Value))
                {
                    CultureOptions.CurrentCulture.Value = value.Value;
                    AppInstance.Restart(string.Empty);
                }
            }
        }
    }

    // TODO: Replace with IObservableProperty
    public NameValue<Region>? SelectedRegion
    {
        get => field ??= Selection.Initialize(AppOptions.LazyRegions, AppOptions.Region.Value);
        set
        {
            if (SetProperty(ref field, value) && value is not null)
            {
                AppOptions.Region.Value = value.Value;
            }
        }
    }

    #region Agreement

    public bool IsTermOfServiceAgreed
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnAgreementStateChanged();
            }
        }
    }

    public bool IsPrivacyPolicyAgreed
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnAgreementStateChanged();
            }
        }
    }

    public bool IsIssueReportAgreed
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnAgreementStateChanged();
            }
        }
    }

    public bool IsOpenSourceLicenseAgreed
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnAgreementStateChanged();
            }
        }
    }

    public bool IsDownStreamAgreed
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                OnAgreementStateChanged();
            }
        }
    }

    #endregion

    public bool AgreementUseGrid => CultureOptions.LocaleName.StartsWith("zh", StringComparison.OrdinalIgnoreCase);

    private void OnAgreementStateChanged()
    {
        GuideState current = (GuideState)State;
        if (current == GuideState.Document)
        {
            IsNextOrCompleteButtonEnabled = IsTermOfServiceAgreed
                && IsPrivacyPolicyAgreed
                && IsIssueReportAgreed
                && IsOpenSourceLicenseAgreed
                && IsDownStreamAgreed;
        }
    }

    [Command("NextOrCompleteCommand")]
    private void NextOrComplete()
    {

        if (!IsNextOrCompleteButtonEnabled)
        {
            return;
        }

        if (GuideNavigation.IsFinalStep(State))
        {
            UnsafeLocalSetting.Set(SettingKeys.GuideState, GuideState.Completed);
            AppInstance.Restart(string.Empty);
            return;
        }

        State = GuideNavigation.Next(State);
    }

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

        using CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
        staticResourceDownloadCts = cancellation;

        try
        {
            // Progress<T> captures the current synchronization context, so the callbacks run on the UI thread.
            Progress<StaticResourceDownloadProgress> reporter = new(p =>
            {
                StaticResourceDownloadProgressText = SH.FormatViewGuideStepStaticResourceProgress(p.Completed, p.Total);
            });

            StaticResourceDownloadResult result = await staticResourceDownloadService.DownloadAllAsync(reporter, cancellation.Token).ConfigureAwait(true);

            if (result.MetadataUnavailable)
            {
                StaticResourceDownloadProgressText = SH.ViewModelSettingStaticResourceMetadataNotReady;
                return;
            }

            StaticResourceDownloadProgressText = result.Cancelled
                ? string.Empty
                : SH.FormatViewGuideStepStaticResourceCompleted(result.Succeeded, result.Unavailable, result.Failed);
        }
        catch (OperationCanceledException)
        {
            // The view is closing; the cache state is whatever was downloaded.
        }
        catch (Exception ex)
        {
            StaticResourceDownloadProgressText = ex.Message;
            messenger.Send(InfoBarMessage.Error(ex));
        }
        finally
        {
            staticResourceDownloadCts = null;
            IsStaticResourceDownloading = false;
        }
    }

    [Command("SkipStaticResourceDownloadCommand")]
    private void SkipStaticResourceDownload()
    {
        staticResourceDownloadCts?.Cancel();
        State = GuideNavigation.Next(State);
    }

    [Command("CreateGameLaunchShortcutCommand")]
    private void CreateGameLaunchShortcut()
    {

        _ = shellLinkInterop.TryCreateGameLaunchShortcut()
            ? messenger.Send(InfoBarMessage.Success(SH.ViewModelSettingActionComplete))
            : messenger.Send(InfoBarMessage.Warning(SH.ViewModelSettingCreateDesktopShortcutFailed));
    }

    [Command("CreateDesktopShortcutCommand")]
    private void CreateDesktopShortcutForElevatedLaunchAsync()
    {

        _ = shellLinkInterop.TryCreateDesktopShortcut()
            ? messenger.Send(InfoBarMessage.Success(SH.ViewModelSettingActionComplete))
            : messenger.Send(InfoBarMessage.Warning(SH.ViewModelSettingCreateDesktopShortcutFailed));
    }

    [Command("SetDataFolderCommand")]
    private async Task SetDataFolderAsync()
    {
        // prevent reentrancy
        if (!IsSetDataFolderEnabled)
        {
            return;
        }

        IsSetDataFolderEnabled = false;
        try
        {

            SettingStorageSetDataFolderOperation operation = new()
            {
                FileSystemPickerInteraction = fileSystemPickerInteraction,
                ContentDialogFactory = contentDialogFactory,
                Messenger = messenger,
            };

            if (await operation.TryExecuteAsync().ConfigureAwait(false))
            {
                try
                {
                    AppInstance.Restart(string.Empty);
                }
                catch (COMException ex)
                {
                    messenger.Send(InfoBarMessage.Error(ex));
                }
            }
        }
        finally
        {
            IsSetDataFolderEnabled = true;
        }
    }

    protected override async ValueTask<bool> LoadOverrideAsync(CancellationToken token)
    {
        await taskContext.SwitchToMainThreadAsync();
        MaterialTheme.Apply(AppOptions.ControlMaterial.Value);
        ApplyGuideState((GuideState)State);
        return true;
    }
}
