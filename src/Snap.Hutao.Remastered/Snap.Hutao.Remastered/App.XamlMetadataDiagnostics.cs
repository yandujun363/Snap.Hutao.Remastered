// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml.Markup;
using Snap.Hutao.Remastered.Core.Logging;

namespace Snap.Hutao.Remastered;

public sealed partial class App : IXamlMetadataProvider
{
    // Temporary diagnostics: the WinUI.LiquidGlass metadata provider faults while the startup
    // metadata chain is queried from XamlControlsResources. Record the requested type so the
    // local log shows which lookup triggers the provider crash.
    IXamlType IXamlMetadataProvider.GetXamlType(Type type)
    {
        FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"GetXamlType(Type): {type.FullName} ({type.Assembly.GetName().Name})", null);
        return GetXamlType(type);
    }

    IXamlType IXamlMetadataProvider.GetXamlType(string fullName)
    {
        FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"GetXamlType(string): {fullName}", null);
        return GetXamlType(fullName);
    }

    XmlnsDefinition[] IXamlMetadataProvider.GetXmlnsDefinitions()
    {
        return GetXmlnsDefinitions();
    }
}
