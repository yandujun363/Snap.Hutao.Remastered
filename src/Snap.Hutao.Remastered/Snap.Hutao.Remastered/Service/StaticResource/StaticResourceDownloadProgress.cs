// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

namespace Snap.Hutao.Remastered.Service.StaticResource;

/// <summary>Progress of <see cref="IStaticResourceDownloadService.DownloadAllAsync"/>.</summary>
/// <param name="Completed">Number of files the downloader has finished with.</param>
/// <param name="Total">Number of files to download.</param>
/// <param name="Failed">Number of files that failed so far.</param>
public readonly record struct StaticResourceDownloadProgress(int Completed, int Total, int Failed);
