// ----------------------------
// 釣り竿や遭遇設定をもとに、プレイヤーバーの最終調整値を決定する。
// ----------------------------
using System;
using System.Reflection;
using StardewValley.Tools;

namespace BulletHellFishing.Data;

internal static class BhfBarTuningResolver
{
    private const string AdvancedIridiumRodId = "AdvancedIridiumRod";

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static BhfBarTuning Resolve(FishingRod? fishingRod, BhfRodTuningSettings? rodTuning = null, string? debugRodOptionId = null)
    {
        BhfBarTuning baseTuning = BhfBarTuning.CreateDefault();
        BhfBarTuningModifier modifier = ResolveModifier(fishingRod, rodTuning, debugRodOptionId);
        return baseTuning.Apply(modifier);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static BhfBarTuningModifier ResolveModifier(FishingRod? fishingRod, BhfRodTuningSettings? rodTuning, string? debugRodOptionId)
    {
        BhfRodTuningSettings tuning = rodTuning ?? BhfRodTuningSettings.CreateDefault();
        string rodOptionId = ResolveRodOptionId(fishingRod, debugRodOptionId);
        return rodOptionId switch
        {
            BhfEquipmentCatalog.RodTraining => CreateModifier(tuning.Training),
            BhfEquipmentCatalog.RodFiberglass => CreateModifier(tuning.Fiberglass),
            BhfEquipmentCatalog.RodIridium => CreateModifier(tuning.Iridium),
            BhfEquipmentCatalog.RodAdvancedIridium => CreateModifier(tuning.AdvancedIridium),
            _ => BhfBarTuningModifier.Identity,
        };
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static string ResolveRodOptionId(FishingRod? fishingRod, string? debugRodOptionId)
    {
        if (!string.IsNullOrWhiteSpace(debugRodOptionId))
            return BhfEquipmentCatalog.ResolveDebugRodOptionId(debugRodOptionId);

        if (fishingRod is null)
            return BhfEquipmentCatalog.RodBamboo;

        if (IsAdvancedIridiumRod(fishingRod))
            return BhfEquipmentCatalog.RodAdvancedIridium;

        int rodType = GetRodType(fishingRod);
        return rodType switch
        {
            1 => BhfEquipmentCatalog.RodTraining,
            2 => BhfEquipmentCatalog.RodFiberglass,
            3 => BhfEquipmentCatalog.RodIridium,
            _ => BhfEquipmentCatalog.RodBamboo,
        };
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static BhfBarTuningModifier CreateModifier(BhfRodBonusDefinition? bonus)
    {
        if (bonus is null)
            return BhfBarTuningModifier.Identity;

        return new BhfBarTuningModifier
        {
            WidthScale = bonus.WidthScale > 0f ? bonus.WidthScale : 1f,
            MoveSpeedScale = bonus.MoveSpeedScale > 0f ? bonus.MoveSpeedScale : 1f,
        };
    }

    // ----------------------------
    // 釣り竿種類を取得する。
    // ----------------------------
    private static int GetRodType(FishingRod fishingRod)
    {
        if (TryGetIntPropertyValue(fishingRod, "UpgradeLevel", out int upgradeLevel))
            return upgradeLevel;

        if (TryGetIntFieldValue(fishingRod, "upgradeLevel", out int upgradeLevelFieldValue))
            return upgradeLevelFieldValue;

        return 0;
    }

    // ----------------------------
    // 高機能イリジウム釣り竿かどうかを判定する。
    // ----------------------------
    private static bool IsAdvancedIridiumRod(FishingRod fishingRod)
    {
        return MatchesRodId(fishingRod, "QualifiedItemId", AdvancedIridiumRodId)
            || MatchesRodId(fishingRod, "ItemId", AdvancedIridiumRodId)
            || MatchesRodId(fishingRod, "Name", AdvancedIridiumRodId)
            || MatchesRodId(fishingRod, "BaseName", AdvancedIridiumRodId);
    }

    // ----------------------------
    // 対象が条件に一致するかを判定する。
    // ----------------------------
    private static bool MatchesRodId(FishingRod fishingRod, string propertyName, string expectedToken)
    {
        if (!TryGetStringPropertyValue(fishingRod, propertyName, out string? value))
            return false;

        return value is not null && value.Contains(expectedToken, StringComparison.OrdinalIgnoreCase);
    }

    // ----------------------------
    // 文字列プロパティ値の取得を試み、成功した時だけ返す。
    // ----------------------------
    private static bool TryGetStringPropertyValue(object instance, string propertyName, out string? value)
    {
        value = null;

        PropertyInfo? property = instance.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        if (property?.GetValue(instance) is string stringValue && !string.IsNullOrWhiteSpace(stringValue))
        {
            value = stringValue;
            return true;
        }

        return false;
    }

    // ----------------------------
    // 整数プロパティ値の取得を試み、成功した時だけ返す。
    // ----------------------------
    private static bool TryGetIntPropertyValue(object instance, string propertyName, out int value)
    {
        value = 0;

        PropertyInfo? property = instance.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        if (property is null)
            return false;

        object? rawValue = property.GetValue(instance);
        return TryConvertInt(rawValue, out value);
    }

    // ----------------------------
    // 整数フィールド値の取得を試み、成功した時だけ返す。
    // ----------------------------
    private static bool TryGetIntFieldValue(object instance, string fieldName, out int value)
    {
        value = 0;

        FieldInfo? field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (field is null)
            return false;

        object? rawValue = field.GetValue(instance);
        return TryConvertInt(rawValue, out value);
    }

    // ----------------------------
    // Intへの変換を試み、成功した時だけ返す。
    // ----------------------------
    private static bool TryConvertInt(object? rawValue, out int value)
    {
        value = 0;

        if (rawValue is null)
            return false;

        if (rawValue is int intValue)
        {
            value = intValue;
            return true;
        }

        try
        {
            value = Convert.ToInt32(rawValue);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
