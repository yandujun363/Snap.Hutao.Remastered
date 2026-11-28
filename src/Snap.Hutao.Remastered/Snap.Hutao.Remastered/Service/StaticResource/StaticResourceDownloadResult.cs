// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

namespace Snap.Hutao.Remastered.Service.StaticResource;

/// <summary>Outcome of <see cref="IStaticResourceDownloadService.DownloadAllAsync"/>.</summary>
/// <param name="Total">Number of distinct files the run tried to fetch.</param>
/// <param name="Succeeded">Number of files present in the cache after the run.</param>
/// <param name="Unavailable">Number of files the static-resource host does not provide (404/410).</param>
/// <param name="Failed">Number of files that could not be fetched for any other reason.</param>
/// <param name="Cancelled">Whether the caller cancelled the run.</param>
/// <param name="MetadataUnavailable">Whether the run never started because the metadata repository is not ready.</param>
public readonly record struct StaticResourceDownloadResult(int Total, int Succeeded, int Unavailable, int Failed, bool Cancelled, bool MetadataUnavailable);
