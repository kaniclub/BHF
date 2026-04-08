// ----------------------------
// 釣り開始時に確定した遭遇設定をまとめて保持する。
// ----------------------------
using System.Collections.Generic;

namespace BulletHellFishing.Data;

internal sealed class BhfResolvedEncounterConfiguration
{
    public string FishId { get; set; } = string.Empty;

    public string FishKey { get; set; } = string.Empty;

    public string DifficultyModeId { get; set; } = BhfDifficultyModeIds.Normal;

    public int NormalizedDifficultyBand { get; set; } = 50;

    public int DifficultyDeltaBands { get; set; }

    public string VanillaBehaviorId { get; set; } = "mixed";

    public int CatchScore { get; set; } = 100;

    public int EscapeScore { get; set; } = -80;

    public int BlueOrbScoreGain { get; set; } = 10;

    public int DamagePenalty { get; set; } = 14;

    public int MissedBlueOrbPenalty { get; set; }

    public List<string> NormalSetupIds { get; set; } = new();

    public Dictionary<string, BhfResolvedSetupDefinition> SetupsById { get; set; } = new(System.StringComparer.OrdinalIgnoreCase);

    public List<BhfResolvedSpecialTrigger> SpecialTriggers { get; set; } = new();

    public string? InitialSetupId { get; set; }

    public string InitialMovementBehaviorId { get; set; } = "patrol";

    public string InitialBlueBehaviorId { get; set; } = "down";

    public BhfBlueBehaviorArgs InitialBlueArgs { get; set; } = new();

    public string InitialRedBehaviorId { get; set; } = "shotgun";

    public BhfRedBehaviorArgs InitialRedArgs { get; set; } = new();

    public string InitialWaveBehaviorId { get; set; } = "both";

    public float InitialBpm { get; set; } = 90f;

    public bool HasInitialBpmOverride { get; set; }

    public string InitialBeatDivision { get; set; } = "8/8";

    public bool HasInitialBeatDivisionOverride { get; set; }

    public string? InitialMusicTrack { get; set; }

    public string? InitialMusicAsset { get; set; }

    public int InitialMusicDelayMs { get; set; }

    public string PresetId { get; set; } = "night";

    public int BarrierDurationMs { get; set; }

    public int BarrierCooldownMs { get; set; }

    public BhfRodTuningSettings RodTuning { get; set; } = BhfRodTuningSettings.CreateDefault();

    public float InitialFishMoveSpeedPxPerSecond { get; set; } = 170f;

    public bool InitialBlueEnabled { get; set; } = true;

    public string InitialBlueSpawnRule { get; set; } = "onePerBeat";

    public float InitialBlueLandingRangeRatioMin { get; set; } = 0.24f;

    public float InitialBlueLandingRangeRatioMax { get; set; } = 0.76f;

    public int InitialBlueMinHitGapFromRedMs { get; set; } = 120;

    public List<BhfWeightedMotionReference> InitialBlueMotionPool { get; set; } = new();

    public bool InitialRedEnabled { get; set; } = true;

    public int InitialRedSpawnCount { get; set; } = 1;

    public int InitialRedMinHitGapFromBlueMs { get; set; } = 140;

    public int InitialRedMinHitGapFromRedMs { get; set; } = 70;

    public List<BhfWeightedMotionReference> InitialRedMotionPool { get; set; } = new();

    public bool InitialWaveEnabled { get; set; } = true;

    public int InitialWaveSpawnIntervalMs { get; set; } = 1600;

    public int InitialWaveMaxActiveCount { get; set; } = int.MaxValue;

    public float InitialWaveSpeedPxPerSecond { get; set; } = 260f;

    public float InitialWaveWidth { get; set; } = 96f;

    public float InitialWaveHeight { get; set; } = 18f;

    public string InitialWaveSpawnSide { get; set; } = "both";

    public float WaveCoreHitboxMultiplier { get; set; } = 1f;

    public float BarVisualWidthMultiplier { get; set; } = 1f;

    public float BarMoveSpeedMultiplier { get; set; } = 1f;

    public float JumpHeightMultiplier { get; set; } = 1f;

    public float JumpTimeMultiplier { get; set; } = 1f;

    public List<string> Notes { get; set; } = new();
}

internal sealed class BhfResolvedSetupDefinition
{
    public string Id { get; set; } = string.Empty;

    public List<BhfResolvedSetupStep> Steps { get; set; } = new();
}

internal sealed class BhfResolvedSetupStep
{
    public double DurationSec { get; set; } = 8d;

    public float? Bpm { get; set; }

    public string? BeatDivision { get; set; }

    public string? MusicTrack { get; set; }

    public string? MusicAsset { get; set; }

    public BhfMovementBehaviorReference Movement { get; set; } = new() { BehaviorId = "patrol" };

    public BhfBlueBehaviorReference Blue { get; set; } = new() { BehaviorId = "down" };

    public BhfRedBehaviorReference Red { get; set; } = new() { BehaviorId = "shotgun" };

    public BhfWaveBehaviorReference Wave { get; set; } = new() { BehaviorId = "both" };
}

internal sealed class BhfResolvedSpecialTrigger
{
    public string Id { get; set; } = string.Empty;

    public float? PointRatioGte { get; set; }

    public float? PointRatioLte { get; set; }

    public int? RemainingPointsLte { get; set; }

    public List<BhfResolvedSpecialCondition> Conditions { get; set; } = new();

    public List<string> SetupIds { get; set; } = new();

    public string RunMode { get; set; } = "once";

    public bool IsOnce => string.Equals(this.RunMode, "once", System.StringComparison.OrdinalIgnoreCase);

    public bool IsLoop => string.Equals(this.RunMode, "loop", System.StringComparison.OrdinalIgnoreCase);
}

internal sealed class BhfResolvedSpecialCondition
{
    public float? PointRatioGte { get; set; }

    public float? PointRatioLte { get; set; }

    public int? RemainingPointsLte { get; set; }
}
