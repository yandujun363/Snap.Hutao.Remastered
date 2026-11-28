// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Core.Configuration;

namespace Snap.Hutao.Remastered.Web;

/// <summary>
/// Builds the static resource URLs used by XAML value converters.
/// </summary>
/// <remarks>
/// Instances of the converters are created by the XAML parser and their icon helpers are static, so
/// the root cannot be injected. It is read from <see cref="LauncherConfiguration"/> once.
/// The fork has no project CDN; the default root is a public asset mirror with a flat layout.
/// </remarks>
public static class StaticResourcesEndpoints
{
    private const string UnconfiguredRoot = "https://static.unconfigured.invalid";

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(LauncherConfiguration.Current.StaticResourceRoot);

    public static string Root
    {
        get
        {
            string root = LauncherConfiguration.Current.StaticResourceRoot;
            return string.IsNullOrWhiteSpace(root) ? UnconfiguredRoot : root.TrimEnd('/');
        }
    }

    public static Uri UIIconNone { get => new(StaticRaw("Bg", "UI_Icon_None.png")); }

    public static Uri UIItemIconNone { get => new(StaticRaw("Bg", "UI_ItemIcon_None.png")); }

    public static Uri UIAvatarIconSideNone { get => new(StaticRaw("AvatarIcon", "UI_AvatarIcon_Side_None.png")); }

    public static string StaticRaw(string category, string fileName)
    {
        if (string.Equals(LauncherConfiguration.Current.StaticResourceLayout, "Category", StringComparison.OrdinalIgnoreCase))
        {
            return string.Intern($"{Root}/static/raw/{category}/{fileName}");
        }

        return string.Intern($"{Root}/ui/{fileName}");
    }

    /// <summary>Gets the category-relative bundled resource path for a static URL, or null.</summary>
    public static string? ToBundledPath(Uri uri)
    {
        if (!IsConfigured || !uri.IsAbsoluteUri)
        {
            return null;
        }

        string root = Root;
        string raw = uri.GetLeftPart(UriPartial.Path);
        if (!raw.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        string relative = raw[(root.Length + 1)..];
        if (relative.StartsWith("ui/", StringComparison.OrdinalIgnoreCase))
        {
            // Flat layout: the bundle manifest keys files by Category/FileName, and the file name
            // itself normally carries the category prefix (UI_ItemIcon_...), so the bundle lookup
            // falls back to a file-name match.
            return relative["ui/".Length..];
        }

        if (relative.StartsWith("static/raw/", StringComparison.OrdinalIgnoreCase))
        {
            return relative["static/raw/".Length..];
        }

        return null;
    }
}
