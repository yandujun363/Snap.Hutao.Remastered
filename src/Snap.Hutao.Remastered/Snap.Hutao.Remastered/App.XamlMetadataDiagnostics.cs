// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.XamlTypeInfo;
using Snap.Hutao.Remastered.Core.Logging;

namespace Snap.Hutao.Remastered;

public sealed partial class App : IXamlMetadataProvider
{
    private static readonly Lazy<XamlControlsXamlMetaDataProvider> FrameworkMetadata = new(static () => new());

    // The generated app metadata provider asks every "other" XAML metadata provider when it
    // does not own a type. During XamlControlsResources construction WinUI resolves framework
    // types such as Microsoft.UI.Xaml.Media.RevealBrush through the app provider; the fallback
    // chain reaches WinUI.LiquidGlass.XamlMetaDataProvider, which faults natively for that type.
    // Resolve WinUI's own types with WinUI's own metadata provider instead, so those lookups
    // never enter the third-party provider chain.
    IXamlType IXamlMetadataProvider.GetXamlType(Type type)
    {
        if (type.Assembly == typeof(Application).Assembly)
        {
            if (FrameworkMetadata.Value.GetXamlType(type) is { } frameworkType)
            {
                FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"Framework GetXamlType(Type): {type.FullName}", null);
                return frameworkType;
            }
        }

        FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"GetXamlType(Type): {type.FullName} ({type.Assembly.GetName().Name})", null);
        return GetXamlType(type);
    }

    IXamlType IXamlMetadataProvider.GetXamlType(string fullName)
    {
        if (fullName.StartsWith("Microsoft.UI.Xaml.", StringComparison.Ordinal))
        {
            if (FrameworkMetadata.Value.GetXamlType(fullName) is { } frameworkType)
            {
                FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"Framework GetXamlType(string): {fullName}", null);
                return frameworkType;
            }
        }

        FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"GetXamlType(string): {fullName}", null);
        return GetXamlType(fullName);
    }

    XmlnsDefinition[] IXamlMetadataProvider.GetXmlnsDefinitions()
    {
        return GetXmlnsDefinitions();
    }
}
