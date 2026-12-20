// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Model.Intrinsic;
using Snap.Hutao.Remastered.Model.Metadata.Avatar;
using Snap.Hutao.Remastered.Model.Metadata.Item;
using Snap.Hutao.Remastered.Model.Metadata.Weapon;
using Snap.Hutao.Remastered.Model.Primitive;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Snap.Hutao.Remastered.Service.Metadata.ContextAbstraction;

/// <summary>
/// Creates placeholder metadata for a key that the current metadata set does not contain.
/// </summary>
/// <remarks>
/// Metadata arrives from a repository that can lag behind the game. A page must not terminate the
/// process because one id is unknown, so a missing key resolves to a copy of an existing entry with
/// a placeholder name and the requested id. When the metadata set is completely empty the copy is
/// created without running a constructor; the pages that reach this state already failed metadata
/// initialization and show their empty view.
/// </remarks>
internal static class MetadataLookupFallback
{
    private const string UnknownName = "？？？";
    private const string UnknownIcon = "UI_ItemIcon_None";

    private static readonly MethodInfo MemberwiseCloneMethod = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("object.MemberwiseClone is unavailable.");

    public static Avatar CreateAvatar(Avatar? template, AvatarId id)
    {
        Avatar placeholder = Clone(template);
        Set(placeholder, nameof(Avatar.Name), UnknownName);
        Set(placeholder, nameof(Avatar.Id), id);
        return placeholder;
    }

    public static Avatar CreateAvatar(Avatar? template, string name)
    {
        Avatar placeholder = Clone(template);
        Set(placeholder, nameof(Avatar.Name), name);
        return placeholder;
    }

    public static Weapon CreateWeapon(Weapon? template, WeaponId id)
    {
        Weapon placeholder = Clone(template);
        Set(placeholder, nameof(Weapon.Name), UnknownName);
        Set(placeholder, nameof(Weapon.Id), id);
        return placeholder;
    }

    public static Weapon CreateWeapon(Weapon? template, string name)
    {
        Weapon placeholder = Clone(template);
        Set(placeholder, nameof(Weapon.Name), name);
        return placeholder;
    }

    public static Material CreateMaterial()
    {
        return Model.Metadata.Item.Material.Default;
    }

    public static BydMaterial CreateBydMaterial(BydMaterialId id)
    {
        return new()
        {
            Id = id,
            RankLevel = QualityType.QUALITY_NONE,
            Name = UnknownName,
            Icon = UnknownIcon,
        };
    }

    private static T Clone<T>(T? template)
        where T : class
    {
        if (template is not null)
        {
            T clone = (T)MemberwiseCloneMethod.Invoke(template, null)!;
            ClearEventHandlers(clone);
            return clone;
        }

        Trace.WriteLine($"[Metadata] No coordinate template for {typeof(T).Name}; returning an uninitialized placeholder.");
        return (T)RuntimeHelpers.GetUninitializedObject(typeof(T));
    }

    private static void ClearEventHandlers(object instance)
    {
        // A metadata entry may already be bound; the placeholder must not forward its notifications.
        for (Type? type = instance.GetType(); type is not null; type = type.BaseType)
        {
            foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            {
                if (typeof(Delegate).IsAssignableFrom(field.FieldType))
                {
                    try
                    {
                        field.SetValue(instance, null);
                    }
                    catch (FieldAccessException)
                    {
                        // A read-only delegate field keeps the template's handler; harmless.
                    }
                }
            }
        }
    }

    private static void Set(object instance, string propertyName, object? value)
    {
        FieldInfo? field = instance.GetType().GetField($"<{propertyName}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        if (field is null)
        {
            Trace.WriteLine($"[Metadata] {instance.GetType().Name} has no backing field for {propertyName}; placeholder keeps the template value.");
            return;
        }

        try
        {
            field.SetValue(instance, value);
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"[Metadata] Failed to set placeholder {instance.GetType().Name}.{propertyName}: {ex}");
        }
    }
}
