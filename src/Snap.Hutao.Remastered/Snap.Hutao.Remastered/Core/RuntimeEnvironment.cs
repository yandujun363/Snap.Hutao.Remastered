// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using System.Diagnostics;
using Windows.ApplicationModel;

namespace Snap.Hutao.Remastered.Core;

public static class RuntimeEnvironment
{
    private const string ProtocolKeyPath = @"Software\Classes\hutao";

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



    private static void SetProtocolValueIfChanged(string path, string name, string value)
    {
        using RegistryKey? existing = Registry.CurrentUser.OpenSubKey(path, writable: false);
        if (existing?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is string current
            && string.Equals(current, value, StringComparison.Ordinal)
            && existing.GetValueKind(name) == RegistryValueKind.String)
        {
            return;
        }

        using RegistryKey? writable = Registry.CurrentUser.CreateSubKey(path);
        writable?.SetValue(name, value, RegistryValueKind.String);
    }
}
