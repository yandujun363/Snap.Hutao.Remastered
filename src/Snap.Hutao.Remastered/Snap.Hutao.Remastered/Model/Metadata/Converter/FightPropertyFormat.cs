// Copyright (c) DGP Studio. All rights reserved.
// Licensed under the MIT license.

using Snap.Hutao.Remastered.Model.Intrinsic;
using Snap.Hutao.Remastered.Model.Intrinsic.Format;
using Snap.Hutao.Remastered.Web.Hoyolab.Takumi.GameRecord.Avatar;

namespace Snap.Hutao.Remastered.Model.Metadata.Converter;

public static class FightPropertyFormat
{
    public static NameValue<string> ToNameValue(FightProperty property, float value)
    {
        return new(property.GetLocalizedDescription(SH.ResourceManager) ?? string.Empty, FormatValue(property, value));
    }

    public static NameValue<string> ToNameValue(ReliquaryProperty baseProperty)
    {
        return new(baseProperty.PropertyType.GetLocalizedDescription(SH.ResourceManager) ?? string.Empty, baseProperty.Value);
    }

    public static NameStringValue ToNameStringValue(FightProperty property, float value)
    {
        return new(property.GetLocalizedDescription(SH.ResourceManager) ?? string.Empty, FormatValue(property, value));
    }

    public static NameDescription ToNameDescription(FightProperty property, float value)
    {
        return new(property.GetLocalizedDescription(SH.ResourceManager) ?? string.Empty, FormatValue(property, value));
    }

    public static ParameterDescription ToParameterDescription(FightProperty property, float value)
    {
        return new(FormatValue(property, value), property.GetLocalizedDescription(SH.ResourceManager) ?? string.Empty);
    }

    public static string FormatValue(FightProperty property, float value)
    {
        return FormatValue(property.GetFormatMethod(), value);
    }

    public static string FormatValue(FormatMethod method, float value)
    {
        return method switch
        {
            FormatMethod.Integer => $"{MathF.Round(value, MidpointRounding.AwayFromZero)}",
            FormatMethod.Percent => $"{value:P1}",
            _ => $"{value}",
        };
    }
}