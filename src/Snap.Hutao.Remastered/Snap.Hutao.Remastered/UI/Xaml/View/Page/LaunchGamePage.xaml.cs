// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.UI.Xaml.Control;
using Snap.Hutao.Remastered.ViewModel.Game;
using System.Runtime.CompilerServices;

namespace Snap.Hutao.Remastered.UI.Xaml.View.Page;

public sealed partial class LaunchGamePage : ScopedPage
{
    public LaunchGamePage()
    {
        InitializeComponent();
    }

    protected override void LoadingOverride()
    {
        InitializeDataContext<LaunchGameViewModel>();
    }

    public new LaunchGameViewModel DataContext { get => Unsafe.As<LaunchGameViewModel>(base.DataContext); set => base.DataContext = value; }
}
