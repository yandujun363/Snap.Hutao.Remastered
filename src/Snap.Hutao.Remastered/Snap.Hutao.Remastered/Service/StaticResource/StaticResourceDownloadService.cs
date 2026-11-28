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
using System.Diagnostics;

namespace Snap.Hutao.Remastered.Service.StaticResource;

/// <summary>
/// Downloads every icon the metadata describes through <see cref="IImageCache"/>, so the cache is warm
/// before the user opens a page (or works at all when the machine is offline later).
/// </summary>
/// <remarks>
/// Public mirrors such as enka.network only serve a subset of the game assets (monster icons are not
/// served at all, roughly a third of the item icons are missing). A 404 is therefore reported as
/// "unavailable" instead of a failure, and a category whose requests keep missing is abandoned early so
/// the prefetch does not spend minutes on files the host never provides.
/// </remarks>
[Service(ServiceLifetime.Singleton, typeof(IStaticResourceDownloadService))]
public sealed partial class StaticResourceDownloadService : IStaticResourceDownloadService
{
    private const int MaxDegreeOfParallelism = 8;
    private const int MissingAbortThreshold = 25;

    private readonly IMetadataService metadataService;
    private readonly IImageCache imageCache;
    private readonly ILogger<StaticResourceDownloadService> logger;

    [GeneratedConstructor]
    public partial StaticResourceDownloadService(IServiceProvider serviceProvider);

    public async ValueTask<StaticResourceDownloadResult> DownloadAllAsync(IProgress<StaticResourceDownloadProgress>? progress, CancellationToken token = default)
    {
        // The metadata clone is a fire-and-forget background startup task, so the first-run guide can ask
        // for icons before it finished. Initialize here (idempotent, serialized by the service) instead of
        // failing on MetadataService.FromCacheOrFileAsync's "not initialized" guard.
        if (!await metadataService.InitializeInternalAsync(token).ConfigureAwait(false))
        {
            logger.LogWarning("Static resource prefetch skipped: the metadata repository is not ready");
            return new(0, 0, 0, 0, false, MetadataUnavailable: true);
        }

        ImmutableArray<StaticResourceCategory> categories = await CollectCategoriesAsync(token).ConfigureAwait(false);
        int total = categories.Sum(static category => category.Uris.Count);

        int completed = 0;
        int succeeded = 0;
        int unavailable = 0;
        int failed = 0;

        progress?.Report(new(0, total, 0));
        Stopwatch stopwatch = Stopwatch.StartNew();

        try
        {
            foreach (StaticResourceCategory category in categories)
            {
                token.ThrowIfCancellationRequested();

                int processedInCategory = 0;
                int missingStreak = 0;
                bool categoryAborted = false;

                using CancellationTokenSource categoryCts = CancellationTokenSource.CreateLinkedTokenSource(token);

                try
                {
                    await Parallel.ForEachAsync(category.Uris, new ParallelOptions { MaxDegreeOfParallelism = MaxDegreeOfParallelism, CancellationToken = categoryCts.Token }, async (uri, cancellationToken) =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();

                        try
                        {
                            // The cache resolves bundled snapshots first and only hits the network for missing files.
                            await imageCache.GetFileFromCacheAsync(uri, ElementTheme.Default).ConfigureAwait(false);
                            Interlocked.Increment(ref succeeded);
                            Interlocked.Exchange(ref missingStreak, 0);
                        }
                        catch (InternalImageCacheException ex) when (ex.IsResourceUnavailable)
                        {
                            Interlocked.Increment(ref unavailable);
                            if (Interlocked.Increment(ref missingStreak) >= MissingAbortThreshold)
                            {
                                categoryAborted = true;
                                await categoryCts.CancelAsync().ConfigureAwait(false);
                            }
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
                            Interlocked.Increment(ref processedInCategory);
                            int done = Interlocked.Increment(ref completed);
                            progress?.Report(new(done, total, Volatile.Read(ref failed)));
                        }
                    }).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (categoryAborted && !token.IsCancellationRequested)
                {
                    // The host does not serve this category; count the untouched files as unavailable.
                    int skipped = category.Uris.Count - Volatile.Read(ref processedInCategory);
                    if (skipped > 0)
                    {
                        Interlocked.Add(ref unavailable, skipped);
                        Interlocked.Add(ref completed, skipped);
                        progress?.Report(new(Volatile.Read(ref completed), total, Volatile.Read(ref failed)));
                    }

                    logger.LogInformation("Static resource category '{Category}' is not served by the host; skipped {Skipped} files", category.Name, skipped);
                }
            }
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            logger.LogInformation("Static resource prefetch cancelled after {Seconds:F1}s: {Succeeded} cached, {Unavailable} unavailable, {Failed} failed", stopwatch.Elapsed.TotalSeconds, Volatile.Read(ref succeeded), Volatile.Read(ref unavailable), Volatile.Read(ref failed));
            return new(total, Volatile.Read(ref succeeded), Volatile.Read(ref unavailable), Volatile.Read(ref failed), true, false);
        }

        stopwatch.Stop();
        logger.LogInformation("Static resource prefetch finished in {Seconds:F1}s: {Succeeded} cached, {Unavailable} unavailable, {Failed} failed", stopwatch.Elapsed.TotalSeconds, succeeded, unavailable, failed);
        return new(total, succeeded, unavailable, failed, false, false);
    }

    private async ValueTask<ImmutableArray<StaticResourceCategory>> CollectCategoriesAsync(CancellationToken token)
    {
        HashSet<string> seen = new(StringComparer.Ordinal);
        List<StaticResourceCategory> categories = [];

        void Add(string name, IEnumerable<Uri?> uris)
        {
            List<Uri> unique = [];
            foreach (Uri? uri in uris)
            {
                if (uri is not null && uri.IsAbsoluteUri && seen.Add(uri.AbsoluteUri))
                {
                    unique.Add(uri);
                }
            }

            categories.Add(new(name, unique));
        }

        static Uri? ToUri(Func<string, Uri> converter, string? name)
        {
            return string.IsNullOrEmpty(name) ? null : converter(name);
        }

        List<Uri?> avatarUris = [];
        foreach (Avatar avatar in await metadataService.GetAvatarArrayAsync(token).ConfigureAwait(false))
        {
            avatarUris.Add(ToUri(AvatarIconConverter.IconNameToUri, avatar.Icon));
            avatarUris.Add(ToUri(AvatarSideIconConverter.IconNameToUri, avatar.SideIcon));
        }

        Add("AvatarIcon", avatarUris);

        List<Uri?> equipUris = [];
        foreach (Weapon weapon in await metadataService.GetWeaponArrayAsync(token).ConfigureAwait(false))
        {
            equipUris.Add(ToUri(EquipIconConverter.IconNameToUri, weapon.Icon));
            equipUris.Add(ToUri(EquipIconConverter.IconNameToUri, weapon.AwakenIcon));
        }

        Add("EquipIcon", equipUris);

        List<Uri?> itemUris = [];
        foreach (Material material in await metadataService.GetMaterialArrayAsync(token).ConfigureAwait(false))
        {
            itemUris.Add(ToUri(ItemIconConverter.IconNameToUri, material.Icon));
        }

        Add("ItemIcon", itemUris);

        List<Uri?> monsterUris = [];
        foreach (Monster monster in await metadataService.GetMonsterArrayAsync(token).ConfigureAwait(false))
        {
            monsterUris.Add(ToUri(MonsterIconConverter.IconNameToUri, monster.Icon));
        }

        Add("MonsterIcon", monsterUris);

        List<Uri?> reliquaryUris = [];
        foreach (Reliquary reliquary in await metadataService.GetReliquaryArrayAsync(token).ConfigureAwait(false))
        {
            reliquaryUris.Add(ToUri(RelicIconConverter.IconNameToUri, reliquary.Icon));
        }

        Add("RelicIcon", reliquaryUris);

        List<Uri?> achievementUris = [];
        // "Achievement" would bind to the sibling Service.Achievement namespace, so the type is fully qualified.
        foreach (Snap.Hutao.Remastered.Model.Metadata.Achievement.Achievement achievement in await metadataService.GetAchievementArrayAsync(token).ConfigureAwait(false))
        {
            achievementUris.Add(ToUri(AchievementIconConverter.IconNameToUri, achievement.Icon));
        }

        Add("AchievementIcon", achievementUris);

        return [.. categories];
    }

    private sealed record StaticResourceCategory(string Name, List<Uri> Uris);
}
