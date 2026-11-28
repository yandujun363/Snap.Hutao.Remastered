// Copyright (c) Snap Hutao RP. All rights reserved.
// Licensed under the MIT license.

using Microsoft.UI.Xaml;
using Snap.Hutao.Remastered.Core.Caching;
using Snap.Hutao.Remastered.Model.Metadata.Avatar;
using Snap.Hutao.Remastered.Model.Metadata.Converter;
using Snap.Hutao.Remastered.Model.Metadata.Item;
using Snap.Hutao.Remastered.Model.Metadata.Monster;
using Snap.Hutao.Remastered.Model.Metadata.Reliquary;
using Snap.Hutao.Remastered.Model.Metadata.Weapon;
using Snap.Hutao.Remastered.Service.Metadata;
using System.Collections.Immutable;

namespace Snap.Hutao.Remastered.Service.StaticResource;

/// <summary>
/// Downloads every icon the metadata describes through <see cref="IImageCache"/>, so the cache is warm
/// before the user opens a page (or works at all when the machine is offline later).
/// </summary>
[Service(ServiceLifetime.Singleton, typeof(IStaticResourceDownloadService))]
public sealed partial class StaticResourceDownloadService : IStaticResourceDownloadService
{
    private const int MaxDegreeOfParallelism = 4;

    private readonly IMetadataService metadataService;
    private readonly IImageCache imageCache;
    private readonly ILogger<StaticResourceDownloadService> logger;

    [GeneratedConstructor]
    public partial StaticResourceDownloadService(IServiceProvider serviceProvider);

    public async ValueTask<StaticResourceDownloadResult> DownloadAllAsync(IProgress<StaticResourceDownloadProgress>? progress, CancellationToken token = default)
    {
        ImmutableArray<Uri> uris = await CollectUrisAsync(token).ConfigureAwait(false);
        int total = uris.Length;
        int completed = 0;
        int failed = 0;

        progress?.Report(new(0, total, 0));

        try
        {
            await Parallel.ForEachAsync(uris, new ParallelOptions { MaxDegreeOfParallelism = MaxDegreeOfParallelism, CancellationToken = token }, async (uri, cancellationToken) =>
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    // The cache resolves bundled snapshots first and only hits the network for missing files.
                    await imageCache.GetFileFromCacheAsync(uri, ElementTheme.Default).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref failed);
                    logger.LogDebug(ex, "Static resource '{Uri}' could not be downloaded", uri);
                }
                finally
                {
                    int current = Interlocked.Increment(ref completed);
                    progress?.Report(new(current, total, Volatile.Read(ref failed)));
                }
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return new(total, Volatile.Read(ref completed) - Volatile.Read(ref failed), Volatile.Read(ref failed), true);
        }

        int failedCount = Volatile.Read(ref failed);
        return new(total, total - failedCount, failedCount, false);
    }

    private async ValueTask<ImmutableArray<Uri>> CollectUrisAsync(CancellationToken token)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        ImmutableArray<Uri>.Builder builder = ImmutableArray.CreateBuilder<Uri>();

        void Add(Func<string, Uri> converter, string? name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return;
            }

            Uri uri = converter(name);
            if (uri is null || !uri.IsAbsoluteUri || !seen.Add(uri.AbsoluteUri))
            {
                return;
            }

            builder.Add(uri);
        }

        foreach (Avatar avatar in await metadataService.GetAvatarArrayAsync(token).ConfigureAwait(false))
        {
            Add(AvatarIconConverter.IconNameToUri, avatar.Icon);
            Add(AvatarSideIconConverter.IconNameToUri, avatar.SideIcon);
        }

        foreach (Weapon weapon in await metadataService.GetWeaponArrayAsync(token).ConfigureAwait(false))
        {
            Add(EquipIconConverter.IconNameToUri, weapon.Icon);
            Add(EquipIconConverter.IconNameToUri, weapon.AwakenIcon);
        }

        foreach (Material material in await metadataService.GetMaterialArrayAsync(token).ConfigureAwait(false))
        {
            Add(ItemIconConverter.IconNameToUri, material.Icon);
        }

        foreach (Monster monster in await metadataService.GetMonsterArrayAsync(token).ConfigureAwait(false))
        {
            Add(MonsterIconConverter.IconNameToUri, monster.Icon);
        }

        foreach (Reliquary reliquary in await metadataService.GetReliquaryArrayAsync(token).ConfigureAwait(false))
        {
            Add(RelicIconConverter.IconNameToUri, reliquary.Icon);
        }

        // "Achievement" would bind to the sibling Service.Achievement namespace, so the type is fully qualified.
        foreach (Snap.Hutao.Remastered.Model.Metadata.Achievement.Achievement achievement in await metadataService.GetAchievementArrayAsync(token).ConfigureAwait(false))
        {
            Add(AchievementIconConverter.IconNameToUri, achievement.Icon);
        }

        return builder.ToImmutable();
    }
}
