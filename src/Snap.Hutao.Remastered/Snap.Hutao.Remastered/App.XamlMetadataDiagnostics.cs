// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.XamlTypeInfo;
using Snap.Hutao.Remastered.Core.Logging;
using System.Collections;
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

    private static readonly object GeneratedProviderSyncRoot = new();
    private static bool generatedProviderSanitized;

    // The generated app metadata provider owns the type table for every type referenced by this
    // app's XAML (including library types such as Microsoft.Xaml.Interactivity.Interaction that no
    // third-party provider exposes). Its fallback chain contains WinUI.LiquidGlass.XamlMetaDataProvider,
    // which faults natively when asked for any type it does not own (for example RevealBrush,
    // AcrylicBrush, Microsoft.Xaml.Interactivity.Interaction or framework type name probes).
    // Query the generated provider first for everything outside the framework and LiquidGlass
    // namespaces, but remove the LiquidGlass provider from its fallback list once so the generated
    // type table and the remaining providers stay usable.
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
            EnsureGeneratedProviderSanitized();
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"GetXamlType(Type): {type.FullName} (app)", null);
            return GetXamlType(type);
        }

        if (type.Namespace is { } ns && ns.StartsWith("WinUI.LiquidGlass", StringComparison.Ordinal))
        {
            IXamlType? glassType = FindType([LiquidGlassProvider.Value], type);
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"LiquidGlass GetXamlType(Type): {type.FullName} -> {glassType is not null}", null);
            return glassType!;
        }

        EnsureGeneratedProviderSanitized();
        IXamlType? generatedType = GetXamlType(type);
        if (generatedType is not null && generatedType.IsConstructible)
        {
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"Generated GetXamlType(Type): {type.FullName} ({type.Assembly.GetName().Name}) -> True", null);
            return generatedType;
        }

        IXamlType? otherType = FindType(OtherProviders.Value, type);
        FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"Other GetXamlType(Type): {type.FullName} ({type.Assembly.GetName().Name}) -> {otherType is not null}", null);
        return otherType ?? generatedType!;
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
            EnsureGeneratedProviderSanitized();
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"GetXamlType(string): {fullName} (app)", null);
            return GetXamlType(fullName);
        }

        if (fullName.StartsWith("WinUI.LiquidGlass", StringComparison.Ordinal))
        {
            IXamlType? glassType = FindType([LiquidGlassProvider.Value], fullName);
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"LiquidGlass GetXamlType(string): {fullName} -> {glassType is not null}", null);
            return glassType!;
        }

        EnsureGeneratedProviderSanitized();
        IXamlType? generatedType = GetXamlType(fullName);
        if (generatedType is not null && generatedType.IsConstructible)
        {
            FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"Generated GetXamlType(string): {fullName} -> True", null);
            return generatedType;
        }

        IXamlType? otherType = FindType(OtherProviders.Value, fullName);
        FileLogSink.Default.Write(LogLevel.Debug, "XamlMetadata", $"Other GetXamlType(string): {fullName} -> {otherType is not null}", null);
        return otherType ?? generatedType!;
    }

    XmlnsDefinition[] IXamlMetadataProvider.GetXmlnsDefinitions()
    {
        return GetXmlnsDefinitions();
    }

    private void EnsureGeneratedProviderSanitized()
    {
        if (generatedProviderSanitized)
        {
            return;
        }

        lock (GeneratedProviderSyncRoot)
        {
            if (generatedProviderSanitized)
            {
                return;
            }

            try
            {
                IXamlMetadataProvider? generatedProvider = FindGeneratedProvider();
                if (generatedProvider is not null)
                {
                    RemoveLiquidGlassProvider(generatedProvider);
                }
            }
            catch (Exception ex)
            {
                FileLogSink.Default.Write(LogLevel.Warning, "XamlMetadata", "Failed to sanitize the generated XAML metadata provider fallback list", ex);
            }

            generatedProviderSanitized = true;
        }
    }

    private IXamlMetadataProvider? FindGeneratedProvider()
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        Type appType = typeof(App);

        if (appType.GetField("__appProvider", Flags)?.GetValue(this) is IXamlMetadataProvider fieldProvider)
        {
            return fieldProvider;
        }

        if (appType.GetProperty("_AppProvider", Flags)?.GetValue(this) is IXamlMetadataProvider propertyProvider)
        {
            return propertyProvider;
        }

        foreach (FieldInfo field in appType.GetFields(Flags))
        {
            if (typeof(IXamlMetadataProvider).IsAssignableFrom(field.FieldType)
                && field.GetValue(this) is IXamlMetadataProvider provider)
            {
                return provider;
            }
        }

        return null;
    }

    private static void RemoveLiquidGlassProvider(IXamlMetadataProvider generatedProvider)
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        object? typeInfoProvider = null;

        foreach (FieldInfo field in generatedProvider.GetType().GetFields(Flags))
        {
            object? value = field.GetValue(generatedProvider);
            if (value is not null && value.GetType().GetField("_otherProviders", Flags) is not null)
            {
                typeInfoProvider = value;
                break;
            }
        }

        if (typeInfoProvider is null)
        {
            return;
        }

        PropertyInfo? otherProvidersProperty = typeInfoProvider.GetType().GetProperty("OtherProviders", Flags);
        if (otherProvidersProperty?.GetValue(typeInfoProvider) is not IList providers)
        {
            return;
        }

        for (int index = providers.Count - 1; index >= 0; index--)
        {
            if (providers[index] is IXamlMetadataProvider provider
                && provider.GetType().FullName == "WinUI.LiquidGlass.XamlMetaDataProvider")
            {
                providers.RemoveAt(index);
            }
        }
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
