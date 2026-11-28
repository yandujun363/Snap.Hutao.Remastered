// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Microsoft.UI.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Snap.Hutao.Remastered.Core.Graphics;
using Snap.Hutao.Remastered.Factory.Process;
using Snap.Hutao.Remastered.Service;
using Snap.Hutao.Remastered.UI.Windowing;
using Windows.Foundation;
using Windows.Graphics;

namespace Snap.Hutao.Remastered.UI.Xaml.View.Window;

public sealed partial class ExceptionWindow : Microsoft.UI.Xaml.Window
{
    public ExceptionWindow(Exception ex)
    {
        // Message pump will die if we introduce XamlWindowController
        InitializeComponent();
        try
        {
            if (Content is FrameworkElement root)
            {
                root.RequestedTheme = Ioc.Default.GetRequiredService<AppOptions>().ElementTheme.Value;
            }
        }
        catch (Exception themeException)
        {
            // Reporting an initialization/database failure must not depend on
            // successfully resolving the persisted appearance settings.
            System.Diagnostics.Trace.WriteLine($"Unable to apply exception window theme: {themeException}");
        }

        Exception = ex.ToString();

        AppWindow.Title = "Snap Hutao Exception Report";

        AppWindowTitleBar titleBar = AppWindow.TitleBar;
        titleBar.IconShowOptions = IconShowOptions.HideIconAndSystemMenu;
        titleBar.ExtendsContentIntoTitleBar = true;

        Closed += (_, _) => ProcessFactory.KillCurrent();

        UpdateDragRectangles();
        DraggableGrid.SizeChanged += (_, _) => UpdateDragRectangles();

        SizeInt32 size = new(800, 400);
        AppWindow.Resize(size.Scale(this.RasterizationScale));
        Bindings.Update();
    }

    public string Exception { get; }

    public static void Show(Exception ex)
    {
        ExceptionWindow window = new(ex);
        window.AppWindow.Show(true);
        window.AppWindow.MoveInZOrderAtTop();
    }

    [Command("CloseCommand")]
    private void CloseWindow()
    {
        Close();
    }

    private void UpdateDragRectangles()
    {
        if (!DraggableGrid.IsLoaded)
        {
            return;
        }

        Point position = DraggableGrid.TransformToVisual(Content).TransformPoint(default);
        RectInt32 dragRect = RectInt32Convert.RectInt32(position, DraggableGrid.ActualSize).Scale(this.RasterizationScale);
        InputNonClientPointerSource.GetForWindowId(AppWindow.Id).SetRegionRects(NonClientRegionKind.Caption, [dragRect]);
    }
}
