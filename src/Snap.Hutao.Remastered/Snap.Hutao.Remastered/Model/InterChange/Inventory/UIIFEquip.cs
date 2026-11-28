// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.


namespace Snap.Hutao.Remastered.Model.InterChange.Inventory;

public class UIIFEquip
{
    [JsonPropertyName("reliquary")]
    public UIIFReliquary? Reliquary { get; init; }

    [JsonPropertyName("weapon")]
    public UIIFWeapon? Weapon { get; init; }

}