// ----------------------------
// 装備効果の定義一覧を保持する。
// ----------------------------
using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Tools;
using StardewValley;

namespace BulletHellFishing.Data;

internal static class BhfEquipmentCatalog
{
    public const string RodBamboo = "bamboo";
    public const string RodTraining = "training";
    public const string RodFiberglass = "fiberglass";
    public const string RodIridium = "iridium";
    public const string RodAdvancedIridium = "advanced_iridium";

    public const string Bait = "(O)685";
    public const string Magnet = "(O)703";
    public const string WildBait = "(O)774";
    public const string MagicBait = "(O)908";
    public const string DeluxeBait = "(O)DeluxeBait";
    public const string ChallengeBait = "(O)ChallengeBait";
    public const string TargetedBait = "(O)SpecificBait";

    public const string Spinner = "(O)686";
    public const string DressedSpinner = "(O)687";
    public const string BarbedHook = "(O)691";
    public const string LeadBobber = "(O)692";
    public const string TreasureHunter = "(O)693";
    public const string TrapBobber = "(O)694";
    public const string CorkBobber = "(O)695";
    public const string CuriosityLure = "(O)856";
    public const string QualityBobber = "(O)877";
    public const string SonarBobber = "(O)SonarBobber";

    public static readonly IReadOnlyList<string> RodOptionIds = new[]
    {
        RodBamboo,
        RodTraining,
        RodFiberglass,
        RodIridium,
        RodAdvancedIridium,
    };

    public static readonly IReadOnlyList<string> BaitOptionIds = new[]
    {
        string.Empty,
        Bait,
        Magnet,
        WildBait,
        MagicBait,
        DeluxeBait,
        ChallengeBait,
        TargetedBait,
    };

    public static readonly IReadOnlyList<string> TackleOptionIds = new[]
    {
        string.Empty,
        Spinner,
        DressedSpinner,
        TrapBobber,
        CorkBobber,
        LeadBobber,
        TreasureHunter,
        BarbedHook,
        CuriosityLure,
        QualityBobber,
        SonarBobber,
    };

    // ----------------------------
    // 修飾付きアイテムIDの表記ゆれや未指定値を補正する。
    // ----------------------------
    public static string NormalizeQualifiedItemId(string? qualifiedItemId)
    {
        return string.IsNullOrWhiteSpace(qualifiedItemId)
            ? string.Empty
            : qualifiedItemId.Trim();
    }

    // ----------------------------
    // オブジェクトトークンを取得する。
    // ----------------------------
    public static string GetObjectToken(string? qualifiedItemId)
    {
        string normalized = NormalizeQualifiedItemId(qualifiedItemId);
        if (normalized.StartsWith("(O)", StringComparison.OrdinalIgnoreCase))
            return normalized[3..];

        return normalized;
    }

    // ----------------------------
    // 対象が条件に一致するかを判定する。
    // ----------------------------
    public static bool MatchesObjectToken(string? qualifiedItemId, params string[] expectedTokens)
    {
        string token = GetObjectToken(qualifiedItemId);
        if (string.IsNullOrWhiteSpace(token))
            return false;

        foreach (string expectedToken in expectedTokens)
        {
            if (string.Equals(token, expectedToken, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    // ----------------------------
    // 条件に合う数を数える。
    // ----------------------------
    public static int CountMatchingTackles(IEnumerable<string>? tackleQualifiedItemIds, params string[] expectedTokens)
    {
        if (tackleQualifiedItemIds is null)
            return 0;

        int count = 0;
        foreach (string qualifiedItemId in tackleQualifiedItemIds)
        {
            if (MatchesObjectToken(qualifiedItemId, expectedTokens))
                count++;
        }

        return count;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static List<string> CreateTackleList(string? tackle1QualifiedItemId, string? tackle2QualifiedItemId)
    {
        List<string> results = new(2);
        if (!string.IsNullOrWhiteSpace(tackle1QualifiedItemId))
            results.Add(tackle1QualifiedItemId);
        if (!string.IsNullOrWhiteSpace(tackle2QualifiedItemId))
            results.Add(tackle2QualifiedItemId);
        return results;
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static string ResolveDisplayName(string? qualifiedItemId, string fallback)
    {
        string normalized = NormalizeQualifiedItemId(qualifiedItemId);
        if (string.IsNullOrWhiteSpace(normalized))
            return fallback;

        ParsedItemData? itemData = ItemRegistry.GetData(normalized);
        if (itemData is not null && !string.IsNullOrWhiteSpace(itemData.DisplayName))
            return itemData.DisplayName;

        return fallback;
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static string ResolveRodDisplayName(string? rodOptionId)
    {
        return ResolveFishingRodDisplayName(rodOptionId switch
        {
            RodTraining => 1,
            RodFiberglass => 2,
            RodIridium => 3,
            RodAdvancedIridium => 4,
            _ => 0,
        }, rodOptionId switch
        {
            RodTraining => "Training Rod",
            RodFiberglass => "Fiberglass Rod",
            RodIridium => "Iridium Rod",
            RodAdvancedIridium => "Advanced Iridium Rod",
            _ => "Bamboo Pole",
        });
    }

    // ----------------------------
    // その釣り竿がエサ装着に対応しているかを判定する。
    // ----------------------------
    public static bool RodAllowsBait(string rodOptionId)
    {
        return string.Equals(rodOptionId, RodFiberglass, StringComparison.OrdinalIgnoreCase)
            || string.Equals(rodOptionId, RodIridium, StringComparison.OrdinalIgnoreCase)
            || string.Equals(rodOptionId, RodAdvancedIridium, StringComparison.OrdinalIgnoreCase);
    }

    // ----------------------------
    // 釣り竿の装備枠数を取得する。
    // ----------------------------
    public static int GetRodTackleSlotCount(string rodOptionId)
    {
        if (string.Equals(rodOptionId, RodAdvancedIridium, StringComparison.OrdinalIgnoreCase))
            return 2;

        if (string.Equals(rodOptionId, RodIridium, StringComparison.OrdinalIgnoreCase))
            return 1;

        return 0;
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static string ResolveDebugRodOptionId(string? rodOptionId)
    {
        return RodOptionIds.Contains(rodOptionId ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            ? rodOptionId!
            : RodBamboo;
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static string ResolveFishingRodDisplayName(int upgradeLevel, string fallback)
    {
        try
        {
            FishingRod rod = new(upgradeLevel);
            if (!string.IsNullOrWhiteSpace(rod.DisplayName))
                return rod.DisplayName;
        }
        catch
        {
        }

        return fallback;
    }
}
