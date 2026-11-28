// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace Snap.Hutao.Remastered.Core.Configuration;

/// <summary>
/// User-editable launcher configuration. The file lives next to the application database at
/// <c>{data directory}/launcher.json</c> and is created with the defaults on first read.
/// </summary>
/// <remarks>
/// The previous build received both the metadata repository list and the static resource root from
/// the project server. This fork has no project server, so both values are read from this local file
/// instead. An existing file is never overwritten; delete it to regenerate the defaults.
/// </remarks>
public sealed class LauncherConfiguration
{
    public const string DefaultMetadataRepositoryUrl = "https://github.com/SnapHutaoRemasteringProject/Snap.Metadata.git";
    public const string DefaultStaticResourceRoot = "https://enka.network";

    private const string FileName = "launcher.json";

    private static readonly Lazy<LauncherConfiguration> LazyCurrent = new(Load);

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>Gets the metadata repository to clone. Must be an absolute https/http or file URL.</summary>
    public string MetadataRepositoryUrl { get; init; } = DefaultMetadataRepositoryUrl;

    /// <summary>Gets the branch or tag fetched from <see cref="MetadataRepositoryUrl"/>.</summary>
    public string MetadataRepositoryBranch { get; init; } = "main";

    /// <summary>
    /// Gets the root that serves game static resources. The default layout is flat
    /// (<c>{root}/ui/{fileName}</c>), which matches the Enka asset mirror. Set an empty value to
    /// disable remote images entirely.
    /// </summary>
    public string StaticResourceRoot { get; init; } = DefaultStaticResourceRoot;

    /// <summary>
    /// Gets the static resource URL layout. <c>Flat</c> resolves
    /// <c>{root}/ui/{fileName}</c>; <c>Category</c> keeps the historical
    /// <c>{root}/static/raw/{category}/{fileName}</c> layout.
    /// </summary>
    public string StaticResourceLayout { get; init; } = "Flat";

    public static LauncherConfiguration Current => LazyCurrent.Value;

    public static string ConfigurationFile => Path.Combine(HutaoRuntime.DataDirectory, FileName);

    private static LauncherConfiguration Load()
    {
        string path = ConfigurationFile;
        try
        {
            if (File.Exists(path))
            {
                LauncherConfiguration? configuration = JsonSerializer.Deserialize<LauncherConfiguration>(File.ReadAllText(path), SerializerOptions);
                if (configuration is not null)
                {
                    return configuration;
                }
            }

            LauncherConfiguration defaults = new();
            File.WriteAllText(path, JsonSerializer.Serialize(defaults, SerializerOptions));
            return defaults;
        }
        catch (Exception ex)
        {
            // Configuration must never prevent the application from starting.
            Trace.WriteLine($"[LauncherConfiguration] Failed to load '{path}', using defaults: {ex}");
            return new();
        }
    }
}
