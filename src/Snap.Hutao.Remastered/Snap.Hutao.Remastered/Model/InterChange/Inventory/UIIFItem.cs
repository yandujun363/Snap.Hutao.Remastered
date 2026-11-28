// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.


namespace Snap.Hutao.Remastered.Model.InterChange.Inventory;

public sealed class UIIFItem
{
    [JsonPropertyName("itemId")]
    public uint ItemId { get; init; }

    [JsonPropertyName("material")]
    public UIIFItemDetail? Material { get; init; }

    [JsonPropertyName("equip")]
    public UIIFEquip? Equip { get; init; }

    [JsonPropertyName("furniture")]
    public UIIFItemDetail? Furniture { get; init; }


    public static UIIFItem From(uint itemId, uint count)
    {
        return new()
        {
            ItemId = itemId,
            Material = UIIFItemDetail.Create(count),
        };
    }
}