// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

namespace Snap.Hutao.Remastered.Service.StaticResource;

/// <summary>
/// Pre-downloads the game icons used by the UI into the local image cache.
/// </summary>
/// <remarks>
/// This replaces the removed "download the project resource archives" step. The URLs come from the
/// same converters the UI uses, so the download always targets the root and layout configured in
/// <c>launcher.json</c>. Nothing is reported to any server.
/// </remarks>
public interface IStaticResourceDownloadService
{
    ValueTask<StaticResourceDownloadResult> DownloadAllAsync(IProgress<StaticResourceDownloadProgress>? progress, CancellationToken token = default);
}
