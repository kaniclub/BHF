// ----------------------------
// プレイヤーの装備状態を見て、適用する補正内容を決定する。
// ----------------------------
using System.Collections.Generic;
using BulletHellFishing.Debug;
using BulletHellFishing.Fishing;
using StardewValley.Tools;

namespace BulletHellFishing.Data;

internal static class BhfEquipmentEffectResolver
{
    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static BhfEquipmentEffectProfile Resolve(FishingRod? fishingRod, EncounterSnapshot snapshot, BhfResolvedEncounterConfiguration? resolvedConfig, BhfDebugSessionOptions? debugOptions)
    {
        string rodOptionId = debugOptions is not null
            ? BhfEquipmentCatalog.ResolveDebugRodOptionId(debugOptions.DebugRodOptionId)
            : string.Empty;

        string baitQualifiedItemId = debugOptions is not null
            ? BhfEquipmentCatalog.NormalizeQualifiedItemId(debugOptions.DebugBaitQualifiedItemId)
            : BhfEquipmentCatalog.NormalizeQualifiedItemId(snapshot.BaitQualifiedItemId);

        IReadOnlyList<string> tackleQualifiedItemIds = debugOptions is not null
            ? BhfEquipmentCatalog.CreateTackleList(debugOptions.DebugTackle1QualifiedItemId, debugOptions.DebugTackle2QualifiedItemId)
            : snapshot.TackleQualifiedItemIds;

        BhfBarTuning barTuning = BhfBarTuningResolver.Resolve(fishingRod, resolvedConfig?.RodTuning, rodOptionId);
        BhfBarTuningModifier barModifier = new()
        {
            WidthOffsetPx = ResolveAdditionalWidthOffset(baitQualifiedItemId, tackleQualifiedItemIds),
        };

        int trapBobberCount = BhfEquipmentCatalog.CountMatchingTackles(tackleQualifiedItemIds, "694", "TrapBobber");
        int treasureHunterCount = BhfEquipmentCatalog.CountMatchingTackles(tackleQualifiedItemIds, "693", "TreasureHunter");
        int barbedHookCount = BhfEquipmentCatalog.CountMatchingTackles(tackleQualifiedItemIds, "691", "BarbedHook");
        int leadBobberCount = BhfEquipmentCatalog.CountMatchingTackles(tackleQualifiedItemIds, "692", "LeadBobber");
        int sonarBobberCount = BhfEquipmentCatalog.CountMatchingTackles(tackleQualifiedItemIds, "SonarBobber");
        bool hasChallengeBait = BhfEquipmentCatalog.MatchesObjectToken(baitQualifiedItemId, "ChallengeBait");

        return new BhfEquipmentEffectProfile
        {
            BarTuning = barTuning.Apply(barModifier),
            PenaltyScale = ResolvePenaltyScale(trapBobberCount),
            TreasureChestScale = ResolveTreasureChestScale(treasureHunterCount),
            BarbedHookAttractRangePx = ResolveBarbedHookAttractRange(barbedHookCount),
            BarbedHookAttractStrengthPxPerSecond = ResolveBarbedHookAttractStrength(barbedHookCount),
            HasSonarBobber = sonarBobberCount > 0,
            VisualLagScale = ResolveVisualLagScale(leadBobberCount),
            ChallengeBaitStartCount = hasChallengeBait ? System.Math.Max(3, snapshot.ChallengeBaitFishCount) : 0,
        };
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static int ResolveAdditionalWidthOffset(string baitQualifiedItemId, IReadOnlyList<string> tackleQualifiedItemIds)
    {
        int widthOffset = 0;
        if (BhfEquipmentCatalog.MatchesObjectToken(baitQualifiedItemId, "DeluxeBait"))
            widthOffset += 12;

        int corkBobberCount = BhfEquipmentCatalog.CountMatchingTackles(tackleQualifiedItemIds, "695", "CorkBobber");
        widthOffset += corkBobberCount * 24;
        return widthOffset;
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static float ResolvePenaltyScale(int trapBobberCount)
    {
        return trapBobberCount switch
        {
            >= 2 => 0.5f,
            1 => 0.67f,
            _ => 1f,
        };
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static float ResolveTreasureChestScale(int treasureHunterCount)
    {
        if (treasureHunterCount <= 0)
            return 1f;

        return treasureHunterCount >= 2 ? 1.38f : 1.22f;
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static float ResolveBarbedHookAttractRange(int count)
    {
        return count switch
        {
            >= 2 => 132f,
            1 => 96f,
            _ => 0f,
        };
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static float ResolveBarbedHookAttractStrength(int count)
    {
        return count switch
        {
            >= 2 => 320f,
            1 => 200f,
            _ => 0f,
        };
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static float ResolveVisualLagScale(int count)
    {
        return count switch
        {
            >= 2 => 0.4f,
            1 => 0.65f,
            _ => 1f,
        };
    }
}
