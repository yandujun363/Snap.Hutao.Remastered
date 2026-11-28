// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Model.Primitive;
using System.Collections.Immutable;

namespace Snap.Hutao.Remastered.Model.InterChange.Inventory;

// ReSharper disable once InconsistentNaming
public sealed class UIIFWeapon
{
    [JsonPropertyName("level")]
    public Level Level { get; init; }

    [JsonPropertyName("promoteLevel")]
    public Level PromoteLevel { get; init; }

    [JsonPropertyName("affixMap")]
    public ImmutableDictionary<EquipAffixId, WeaponAffixLevel>? AffixMap { get; init; }

}