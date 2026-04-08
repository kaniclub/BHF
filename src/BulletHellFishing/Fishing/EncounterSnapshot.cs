// ----------------------------
// 釣り開始時点の魚・宝箱・品質などの遭遇情報を保持する。
// ----------------------------
using StardewValley.Menus;
using StardewValley.Tools;
using StardewValley;

namespace BulletHellFishing.Fishing;

internal sealed class EncounterSnapshot
{
    // ----------------------------
    // BobberBar から必要な釣り情報を抜き出して保持する。
    // ----------------------------
    public EncounterSnapshot(
        string fishId,
        int fishSize,
        int fishQuality,
        int fishDifficulty,
        bool hasTreasure,
        bool treasureCaught,
        bool wasPerfect,
        bool fromFishPond,
        string? setFlagOnCatch,
        bool isBossFish,
        bool isGoldenTreasure,
        bool isBeginnersRod,
        int motionType,
        int minFishSize,
        int maxFishSize,
        float distanceFromCatchPenaltyModifier,
        int challengeBaitFishCount,
        string? baitQualifiedItemId,
        IReadOnlyList<string> tackleQualifiedItemIds)
    {
        this.FishId = fishId;
        this.FishSize = fishSize;
        this.FishQuality = fishQuality;
        this.FishDifficulty = fishDifficulty;
        this.HasTreasure = hasTreasure;
        this.TreasureCaught = treasureCaught;
        this.WasPerfect = wasPerfect;
        this.FromFishPond = fromFishPond;
        this.SetFlagOnCatch = setFlagOnCatch;
        this.IsBossFish = isBossFish;
        this.IsGoldenTreasure = isGoldenTreasure;
        this.IsBeginnersRod = isBeginnersRod;
        this.MotionType = motionType;
        this.VanillaBehaviorId = ResolveVanillaBehaviorId(motionType);
        this.MinFishSize = minFishSize;
        this.MaxFishSize = maxFishSize;
        this.DistanceFromCatchPenaltyModifier = distanceFromCatchPenaltyModifier;
        this.ChallengeBaitFishCount = challengeBaitFishCount;
        this.BaitQualifiedItemId = baitQualifiedItemId;
        this.TackleQualifiedItemIds = tackleQualifiedItemIds;
    }

    public string FishId { get; }

    public int FishSize { get; }

    public int FishQuality { get; }

    public int FishDifficulty { get; }

    public bool HasTreasure { get; }

    public bool TreasureCaught { get; }

    public bool WasPerfect { get; }

    public bool FromFishPond { get; }

    public string? SetFlagOnCatch { get; }

    public bool IsBossFish { get; }

    public bool IsGoldenTreasure { get; }

    public bool IsBeginnersRod { get; }

    public int MotionType { get; }

    public string VanillaBehaviorId { get; }

    public int MinFishSize { get; }

    public int MaxFishSize { get; }

    public float DistanceFromCatchPenaltyModifier { get; }

    public int ChallengeBaitFishCount { get; }

    public string? BaitQualifiedItemId { get; }

    public IReadOnlyList<string> TackleQualifiedItemIds { get; }

    // ----------------------------
    // 一部の値だけ差し替えた新しいデータを返す。
    // ----------------------------
    public EncounterSnapshot WithTreasureCaught(bool treasureCaught)
    {
        return new EncounterSnapshot(
            fishId: this.FishId,
            fishSize: this.FishSize,
            fishQuality: this.FishQuality,
            fishDifficulty: this.FishDifficulty,
            hasTreasure: this.HasTreasure,
            treasureCaught: treasureCaught,
            wasPerfect: this.WasPerfect,
            fromFishPond: this.FromFishPond,
            setFlagOnCatch: this.SetFlagOnCatch,
            isBossFish: this.IsBossFish,
            isGoldenTreasure: this.IsGoldenTreasure,
            isBeginnersRod: this.IsBeginnersRod,
            motionType: this.MotionType,
            minFishSize: this.MinFishSize,
            maxFishSize: this.MaxFishSize,
            distanceFromCatchPenaltyModifier: this.DistanceFromCatchPenaltyModifier,
            challengeBaitFishCount: this.ChallengeBaitFishCount,
            baitQualifiedItemId: this.BaitQualifiedItemId,
            tackleQualifiedItemIds: this.TackleQualifiedItemIds);
    }

    // ----------------------------
    // 一部の値だけ差し替えた新しいデータを返す。
    // ----------------------------
    public EncounterSnapshot WithPerfect(bool wasPerfect)
    {
        return new EncounterSnapshot(
            fishId: this.FishId,
            fishSize: this.FishSize,
            fishQuality: this.FishQuality,
            fishDifficulty: this.FishDifficulty,
            hasTreasure: this.HasTreasure,
            treasureCaught: this.TreasureCaught,
            wasPerfect: wasPerfect,
            fromFishPond: this.FromFishPond,
            setFlagOnCatch: this.SetFlagOnCatch,
            isBossFish: this.IsBossFish,
            isGoldenTreasure: this.IsGoldenTreasure,
            isBeginnersRod: this.IsBeginnersRod,
            motionType: this.MotionType,
            minFishSize: this.MinFishSize,
            maxFishSize: this.MaxFishSize,
            distanceFromCatchPenaltyModifier: this.DistanceFromCatchPenaltyModifier,
            challengeBaitFishCount: this.ChallengeBaitFishCount,
            baitQualifiedItemId: this.BaitQualifiedItemId,
            tackleQualifiedItemIds: this.TackleQualifiedItemIds);
    }

    // ----------------------------
    // 一部の値だけ差し替えた新しいデータを返す。
    // ----------------------------
    public EncounterSnapshot WithChallengeBaitFishCount(int challengeBaitFishCount)
    {
        return new EncounterSnapshot(
            fishId: this.FishId,
            fishSize: this.FishSize,
            fishQuality: this.FishQuality,
            fishDifficulty: this.FishDifficulty,
            hasTreasure: this.HasTreasure,
            treasureCaught: this.TreasureCaught,
            wasPerfect: this.WasPerfect,
            fromFishPond: this.FromFishPond,
            setFlagOnCatch: this.SetFlagOnCatch,
            isBossFish: this.IsBossFish,
            isGoldenTreasure: this.IsGoldenTreasure,
            isBeginnersRod: this.IsBeginnersRod,
            motionType: this.MotionType,
            minFishSize: this.MinFishSize,
            maxFishSize: this.MaxFishSize,
            distanceFromCatchPenaltyModifier: this.DistanceFromCatchPenaltyModifier,
            challengeBaitFishCount: System.Math.Max(0, challengeBaitFishCount),
            baitQualifiedItemId: this.BaitQualifiedItemId,
            tackleQualifiedItemIds: this.TackleQualifiedItemIds);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public int ResolveNumCaught()
    {
        if (this.ChallengeBaitFishCount > 0)
            return this.ChallengeBaitFishCount;

        if (this.IsBossFish)
            return 1;

        if (this.BaitQualifiedItemId == "(O)774" && Game1.random.NextDouble() < 0.25 + (Game1.player?.DailyLuck ?? 0f) / 2.0)
            return 2;

        return 1;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static EncounterSnapshot Create(BobberBar bobberBar, FishingRod fishingRod)
    {
        List<string> tackleIds = new();
        foreach (StardewValley.Object? tackle in fishingRod.GetTackle())
        {
            if (tackle is not null)
                tackleIds.Add(tackle.QualifiedItemId);
        }

        return new EncounterSnapshot(
            fishId: bobberBar.whichFish,
            fishSize: bobberBar.fishSize,
            fishQuality: bobberBar.fishQuality,
            fishDifficulty: (int)bobberBar.difficulty,
            hasTreasure: bobberBar.treasure,
            treasureCaught: bobberBar.treasureCaught,
            wasPerfect: bobberBar.perfect,
            fromFishPond: bobberBar.fromFishPond,
            setFlagOnCatch: bobberBar.setFlagOnCatch,
            isBossFish: bobberBar.bossFish,
            isGoldenTreasure: bobberBar.goldenTreasure,
            isBeginnersRod: bobberBar.beginnersRod,
            motionType: bobberBar.motionType,
            minFishSize: bobberBar.minFishSize,
            maxFishSize: bobberBar.maxFishSize,
            distanceFromCatchPenaltyModifier: bobberBar.distanceFromCatchPenaltyModifier,
            challengeBaitFishCount: bobberBar.challengeBaitFishes,
            baitQualifiedItemId: fishingRod.GetBait()?.QualifiedItemId,
            tackleQualifiedItemIds: tackleIds);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static string ResolveVanillaBehaviorId(int motionType)
    {
        return motionType switch
        {
            1 => "dart",
            2 => "smooth",
            3 => "sinker",
            4 => "floater",
            _ => "mixed",
        };
    }
}
