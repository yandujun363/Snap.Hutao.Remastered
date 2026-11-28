// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

namespace Snap.Hutao.Remastered.Service.Git;

/// <summary>
/// A configured git repository that provides local metadata.
/// </summary>
public sealed class GitRepository
{
    public required string Name { get; init; }

    public required Uri HttpsUrl { get; init; }

    public string Branch { get; init; } = "main";

    public string? Token { get; init; }

    public string? Username { get; init; }
}
