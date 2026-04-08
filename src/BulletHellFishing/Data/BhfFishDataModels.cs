// ----------------------------
// 魚ごとの遭遇設定や勝敗条件を読み込むためのデータ形式を定義する。
// ----------------------------
using System.Collections.Generic;

namespace BulletHellFishing.Data;

internal sealed class BhfBehaviorDatabase
{
    public int Format { get; set; } = 1;

    public List<BhfBehaviorDefinition> Behaviors { get; set; } = new();
}

internal sealed class BhfBehaviorDefinition
{
    public string Id { get; set; } = string.Empty;

    public int SuccessScore { get; set; } = 100;

    public int FailureScore { get; set; } = -80;

    public float? Bpm { get; set; }

    public string? MusicTrack { get; set; }

    public string? MusicAsset { get; set; }

    public int? MusicDelayMs { get; set; }

    public string? Preset { get; set; }

    public List<string> SetupIds { get; set; } = new();

    public List<BhfSpecialTriggerDefinition> SpecialTriggers { get; set; } = new();

    public BhfBehaviorScalingDefinition Scaling { get; set; } = new();
}

internal sealed class BhfBehaviorScalingDefinition
{
    public float MovementSpeedPerBand { get; set; }

    public float MovementBehaviorSpeedPerBand { get; set; }

    public float BlueBehaviorSpeedPerBand { get; set; }

    public float RedDensityPerBand { get; set; }

    public float RedOrbSpeedPerBand { get; set; }

    public float RedBehaviorSpeedPerBand { get; set; }
}

internal sealed class BhfModDifficultyDatabase
{
    public int Format { get; set; } = 1;

    public List<BhfModDifficultyDefinition> Modes { get; set; } = new();
}

internal sealed class BhfModDifficultyDefinition
{
    public string Id { get; set; } = BhfDifficultyModeIds.Normal;

    public int BlueOrbScoreGain { get; set; } = 10;

    public int DamagePenalty { get; set; } = 14;

    public int MissedBlueOrbPenalty { get; set; }

    public int? BarrierDurationMs { get; set; }

    public int? BarrierCooldownMs { get; set; }

    public List<string> SetupIds { get; set; } = new();

    public BhfWaveBehaviorReference Wave { get; set; } = new()
    {
        BehaviorId = "none",
        Args = new BhfWaveBehaviorArgs(),
    };

    public BhfRodTuningSettings RodTuning { get; set; } = BhfRodTuningSettings.CreateDefault();
}

internal sealed class BhfFishProfileDefinition
{
    public string FishKey { get; set; } = string.Empty;

    public BhfFishMatchDefinition Match { get; set; } = new();

    public int? SuccessScore { get; set; }

    public int? FailureScore { get; set; }

    public float? Bpm { get; set; }

    public string? BeatDivision { get; set; }

    public string? MusicTrack { get; set; }

    public string? MusicAsset { get; set; }

    public int? MusicDelayMs { get; set; }

    public string? Preset { get; set; }

    public List<string> SetupIds { get; set; } = new();

    public List<BhfSpecialTriggerDefinition> SpecialTriggers { get; set; } = new();
}

internal sealed class BhfFishMatchDefinition
{
    public string? FishId { get; set; }

    public string? QualifiedItemId { get; set; }

    public List<string> Aliases { get; set; } = new();
}

internal sealed class BhfSpecialTriggerDefinition
{
    public string Id { get; set; } = string.Empty;

    public float? PointRatioGte { get; set; }

    public float? PointRatioLte { get; set; }

    public int? RemainingPointsLte { get; set; }

    public List<BhfSpecialConditionDefinition> Conditions { get; set; } = new();

    public List<string> SetupIds { get; set; } = new();

    public string RunMode { get; set; } = "once";
}

internal sealed class BhfSpecialConditionDefinition
{
    public float? PointRatioGte { get; set; }

    public float? PointRatioLte { get; set; }

    public int? RemainingPointsLte { get; set; }
}

internal sealed class BhfSetupDefinition
{
    public string Id { get; set; } = string.Empty;

    public List<BhfSetupStepDefinition> Steps { get; set; } = new();
}

internal sealed class BhfSetupStepDefinition
{
    public double DurationSec { get; set; } = 8d;

    public float? Bpm { get; set; }

    public string? BeatDivision { get; set; }

    public string? MusicTrack { get; set; }

    public string? MusicAsset { get; set; }

    public BhfMovementBehaviorReference? Movement { get; set; }

    public BhfBlueBehaviorReference? Blue { get; set; }

    public BhfRedBehaviorReference? Red { get; set; }

    public BhfWaveBehaviorReference? Wave { get; set; }
}

internal sealed class BhfMovementBehaviorReference
{
    public string BehaviorId { get; set; } = string.Empty;

    public BhfMovementBehaviorArgs Args { get; set; } = new();
}

internal sealed class BhfBlueBehaviorReference
{
    public string BehaviorId { get; set; } = string.Empty;

    public BhfBlueBehaviorArgs Args { get; set; } = new();
}

internal sealed class BhfRedBehaviorReference
{
    public string BehaviorId { get; set; } = string.Empty;

    public BhfRedBehaviorArgs Args { get; set; } = new();
}

internal sealed class BhfWaveBehaviorReference
{
    public string BehaviorId { get; set; } = string.Empty;

    public BhfWaveBehaviorArgs Args { get; set; } = new();
}

internal sealed class BhfMovementBehaviorArgs
{
    public float? Speed { get; set; }

    public float? BehaviorSpeed { get; set; }
}

internal sealed class BhfBlueBehaviorArgs
{
    public float? BehaviorSpeed { get; set; }

    public int? BeatCount { get; set; }
}

internal sealed class BhfRedBehaviorArgs
{
    public float? Density { get; set; }

    public float? OrbSpeed { get; set; }

    public float? BehaviorSpeed { get; set; }

    public string? Aim { get; set; }

    public float? Direction { get; set; }

    public float? CenterAngle { get; set; }

    public float? StartAngle { get; set; }

    public float? EndAngle { get; set; }

    public float? Rate { get; set; }

    public float? FireDelay { get; set; }

    public float? InitialSpeed { get; set; }

    public float? Acceleration { get; set; }

    public bool? HomingEnabled { get; set; }

    public float? HomingStrength { get; set; }

    public float? HomingDuration { get; set; }

    public float? HomingStartDelay { get; set; }

    public float? HomingIgnoreRadius { get; set; }

    public float? HomingSpeedControl { get; set; }

    public bool? AlternateSweep { get; set; }

    public float? PhaseOffset { get; set; }
}

internal sealed class BhfWaveBehaviorArgs
{
    public float? Speed { get; set; }

    public float? BehaviorSpeed { get; set; }

    public int? MaxActiveCount { get; set; }
}
