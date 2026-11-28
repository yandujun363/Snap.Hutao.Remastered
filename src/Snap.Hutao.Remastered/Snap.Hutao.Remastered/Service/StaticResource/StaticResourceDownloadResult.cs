// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

namespace Snap.Hutao.Remastered.Service.StaticResource;

/// <summary>Outcome of <see cref="IStaticResourceDownloadService.DownloadAllAsync"/>.</summary>
/// <param name="Total">Number of distinct files the run tried to fetch.</param>
/// <param name="Succeeded">Number of files present in the cache after the run.</param>
/// <param name="Failed">Number of files that could not be fetched.</param>
/// <param name="Cancelled">Whether the caller cancelled the run.</param>
public readonly record struct StaticResourceDownloadResult(int Total, int Succeeded, int Failed, bool Cancelled);
