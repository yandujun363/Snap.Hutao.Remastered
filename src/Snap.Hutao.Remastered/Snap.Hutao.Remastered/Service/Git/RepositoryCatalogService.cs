// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Core.Configuration;
using System.Collections.Immutable;

namespace Snap.Hutao.Remastered.Service.Git;

/// <summary>
/// Serves the locally configured metadata repository.
/// </summary>
/// <remarks>
/// The previous implementation asked the project server for a repository list, which let the
/// server choose arbitrary git URLs. This fork has no server; <c>launcher.json</c> is the only
/// source and the repository URL is a user decision.
/// </remarks>
[Service(ServiceLifetime.Singleton)]
public sealed class RepositoryCatalogService
{
    public const string MetadataRepositoryName = "Snap.Metadata";

    public ImmutableArray<GitRepository> GetRepositories(string name)
    {
        if (!string.Equals(name, MetadataRepositoryName, StringComparison.Ordinal))
        {
            return [];
        }

        LauncherConfiguration configuration = LauncherConfiguration.Current;
        if (!Uri.TryCreate(configuration.MetadataRepositoryUrl, UriKind.Absolute, out Uri? url))
        {
            return [];
        }

        return
        [
            new GitRepository
            {
                Name = name,
                HttpsUrl = url,
                Branch = string.IsNullOrWhiteSpace(configuration.MetadataRepositoryBranch) ? "main" : configuration.MetadataRepositoryBranch,
            },
        ];
    }
}
