// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using System.Diagnostics;
using Windows.ApplicationModel;

namespace Snap.Hutao.Remastered.Core;

public static class RuntimeEnvironment
{
    public static bool IsPackaged { get; }
    public static bool IsUnpackaged => !IsPackaged;

    static RuntimeEnvironment()
    {
        try
        {
            _ = Package.Current;
            IsPackaged = true;
        }
        catch
        {
            IsPackaged = false;
        }
    }

}
