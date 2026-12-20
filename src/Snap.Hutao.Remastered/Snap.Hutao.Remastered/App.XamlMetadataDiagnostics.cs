// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.XamlTypeInfo;
using Snap.Hutao.Remastered.Core.Logging;
using System.Reflection;

namespace Snap.Hutao.Remastered;

public sealed partial class App : IXamlMetadataProvider
{
    private static readonly Lazy<IXamlMetadataProvider[]> FrameworkProviders = new(static () =>
    [
        new XamlControlsXamlMetaDataProvider(),
        new XamlControlsChartsXamlMetaDataProvider(),
        new XamlControlsTabularXamlMetaDataProvider(),
    ]);

    private static readonly Lazy<IXamlMetadataProvider> LiquidGlassProvider = new(static () => new WinUI.LiquidGlass.XamlMetaDataProvider());

    private static readonly Lazy<IXamlMetadataProvider[]> OtherProviders = new(DiscoverOtherProviders);

    // The generated app metadata provider asks every "other" XAML metadata provider when it
    // does not own a type. WinUI.LiquidGlass.XamlMetaDataProvider faults natively when asked
    // for any type it does not own (for example RevealBrush, AcrylicBrush or framework type
    // name probes), so keep lookups that do not belong to this app out of that fallback chain.
    IXamlType IXamlMetadataProvider.GetXamlType(Type type)
    {
        if (type.Assembly == typeof(Application).Assembly)
        {
            IXamlType? frameworkType = FindType(FrameworkProviders.Value, type);
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"Framework GetXamlType(Type): {type.FullName} -> {frameworkType is not null}", null);
            return frameworkType!;
        }

        if (type.Assembly == typeof(App).Assembly)
        {
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"GetXamlType(Type): {type.FullName} (app)", null);
            return GetXamlType(type);
        }

        if (type.Namespace is { } ns && ns.StartsWith("WinUI.LiquidGlass", StringComparison.Ordinal))
        {
            IXamlType? glassType = FindType([LiquidGlassProvider.Value], type);
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"LiquidGlass GetXamlType(Type): {type.FullName} -> {glassType is not null}", null);
            return glassType!;
        }

        IXamlType? otherType = FindType(OtherProviders.Value, type);
        FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"Other GetXamlType(Type): {type.FullName} ({type.Assembly.GetName().Name}) -> {otherType is not null}", null);
        return otherType!;
    }

    IXamlType IXamlMetadataProvider.GetXamlType(string fullName)
    {
        if (fullName.StartsWith("Microsoft.UI.Xaml.", StringComparison.Ordinal))
        {
            IXamlType? frameworkType = FindType(FrameworkProviders.Value, fullName);
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"Framework GetXamlType(string): {fullName} -> {frameworkType is not null}", null);
            return frameworkType!;
        }

        if (fullName.StartsWith("Snap.Hutao.Remastered.", StringComparison.Ordinal))
        {
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"GetXamlType(string): {fullName} (app)", null);
            return GetXamlType(fullName);
        }

        if (fullName.StartsWith("WinUI.LiquidGlass", StringComparison.Ordinal))
        {
            IXamlType? glassType = FindType([LiquidGlassProvider.Value], fullName);
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"LiquidGlass GetXamlType(string): {fullName} -> {glassType is not null}", null);
            return glassType!;
        }

        IXamlType? otherType = FindType(OtherProviders.Value, fullName);
        FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"Other GetXamlType(string): {fullName} -> {otherType is not null}", null);
        return otherType!;
    }

    XmlnsDefinition[] IXamlMetadataProvider.GetXmlnsDefinitions()
    {
        return GetXmlnsDefinitions();
    }

    private static IXamlType? FindType(IEnumerable<IXamlMetadataProvider> providers, Type type)
    {
        IXamlType? found = null;
        foreach (IXamlMetadataProvider provider in providers)
        {
            IXamlType? candidate = provider.GetXamlType(type);
            if (candidate is not null)
            {
                if (candidate.IsConstructible)
                {
                    return candidate;
                }

                found = candidate;
            }
        }

        return found;
    }

    private static IXamlType? FindType(IEnumerable<IXamlMetadataProvider> providers, string fullName)
    {
        IXamlType? found = null;
        foreach (IXamlMetadataProvider provider in providers)
        {
            IXamlType? candidate = provider.GetXamlType(fullName);
            if (candidate is not null)
            {
                if (candidate.IsConstructible)
                {
                    return candidate;
                }

                found = candidate;
            }
        }

        return found;
    }

    private static IXamlMetadataProvider[] DiscoverOtherProviders()
    {
        List<IXamlMetadataProvider> providers = [];
        Assembly appAssembly = typeof(App).Assembly;
        string appAssemblyName = appAssembly.GetName().Name!;

        foreach (AssemblyName reference in appAssembly.GetReferencedAssemblies())
        {
            if (reference.Name is null or "Microsoft.WinUI" || reference.Name == appAssemblyName)
            {
                continue;
            }

            Type?[] types;
            try
            {
                Assembly assembly = Assembly.Load(reference);
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types;
            }
            catch
            {
                continue;
            }

            foreach (Type? type in types)
            {
                if (type is null
                    || type.FullName == "WinUI.LiquidGlass.XamlMetaDataProvider"
                    || !typeof(IXamlMetadataProvider).IsAssignableFrom(type)
                    || type.IsAbstract
                    || type.IsInterface
                    || type.GetConstructor(Type.EmptyTypes) is null)
                {
                    continue;
                }

                try
                {
                    if (Activator.CreateInstance(type) is IXamlMetadataProvider provider)
                    {
                        providers.Add(provider);
                    }
                }
                catch
                {
                    // A provider that cannot be constructed cannot participate in the lookup.
                }
            }
        }

        return [.. providers];
    }
}
