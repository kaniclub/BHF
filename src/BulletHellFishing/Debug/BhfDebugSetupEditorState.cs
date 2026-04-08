// ----------------------------
// デバッグランチャーで編集する設定値を保持し、保存用データへ変換する。
// ----------------------------
using System;
using System.Collections.Generic;
using BulletHellFishing.Data;

namespace BulletHellFishing.Debug;

internal sealed class BhfDebugSetupEditorState
{
    public string LoadedSetupFileName { get; set; } = string.Empty;

    public string TargetFileName { get; set; } = string.Empty;

    public int SelectedSetupFileIndex { get; set; }

    public int SelectedStepIndex { get; set; }

    public int SelectedTabIndex { get; set; }

    public int SelectedDemoDifficultyBand { get; set; } = 50;

    public int SelectedDemoDifficultyModeIndex { get; set; } = 1;

    public int SelectedBarrierDifficultyModeIndex { get; set; } = 1;

    public bool DemoTreasureEnabled { get; set; }

    public int SelectedDifficultySetupSlotIndex { get; set; }

    public int SelectedFishSetupSlotIndex { get; set; }

    public int SelectedBehaviorSpecialTriggerIndex { get; set; }

    public int SelectedFishSpecialTriggerIndex { get; set; }

    public string SelectedBehaviorId { get; set; } = "mixed";

    public string? DemoMusicTrack { get; set; }

    public string? DemoMusicAsset { get; set; }

    public float? DemoBpm { get; set; }

    public string DebugRodOptionId { get; set; } = BulletHellFishing.Data.BhfEquipmentCatalog.RodBamboo;

    public string DebugBaitQualifiedItemId { get; set; } = string.Empty;

    public string DebugTackle1QualifiedItemId { get; set; } = string.Empty;

    public string DebugTackle2QualifiedItemId { get; set; } = string.Empty;

    public Dictionary<string, List<BhfSetupStepDefinition>> StepsByDifficulty { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, BhfBehaviorDefinition> BehaviorDefinitionsById { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, BhfFishProfileDefinition> FishProfilesByKey { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, BhfModDifficultyDefinition> DifficultyDefinitionsById { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    // ----------------------------
    // を深く複製する。
    // ----------------------------
    public BhfDebugSetupEditorState DeepClone()
    {
        BhfDebugSetupEditorState clone = new()
        {
            LoadedSetupFileName = this.LoadedSetupFileName,
            TargetFileName = this.TargetFileName,
            SelectedSetupFileIndex = this.SelectedSetupFileIndex,
            SelectedStepIndex = this.SelectedStepIndex,
            SelectedTabIndex = this.SelectedTabIndex,
            SelectedDemoDifficultyBand = this.SelectedDemoDifficultyBand,
            SelectedDemoDifficultyModeIndex = this.SelectedDemoDifficultyModeIndex,
            SelectedBarrierDifficultyModeIndex = this.SelectedBarrierDifficultyModeIndex,
            DemoTreasureEnabled = this.DemoTreasureEnabled,
            SelectedDifficultySetupSlotIndex = this.SelectedDifficultySetupSlotIndex,
            SelectedFishSetupSlotIndex = this.SelectedFishSetupSlotIndex,
            SelectedBehaviorSpecialTriggerIndex = this.SelectedBehaviorSpecialTriggerIndex,
            SelectedFishSpecialTriggerIndex = this.SelectedFishSpecialTriggerIndex,
            SelectedBehaviorId = this.SelectedBehaviorId,
            DemoMusicTrack = this.DemoMusicTrack,
            DemoMusicAsset = this.DemoMusicAsset,
            DemoBpm = this.DemoBpm,
            DebugRodOptionId = this.DebugRodOptionId,
            DebugBaitQualifiedItemId = this.DebugBaitQualifiedItemId,
            DebugTackle1QualifiedItemId = this.DebugTackle1QualifiedItemId,
            DebugTackle2QualifiedItemId = this.DebugTackle2QualifiedItemId,
        };

        foreach ((string modeId, List<BhfSetupStepDefinition> steps) in this.StepsByDifficulty)
            clone.StepsByDifficulty[modeId] = CloneSteps(steps);

        foreach ((string id, BhfBehaviorDefinition definition) in this.BehaviorDefinitionsById)
            clone.BehaviorDefinitionsById[id] = CloneBehaviorDefinition(definition);

        foreach ((string key, BhfFishProfileDefinition definition) in this.FishProfilesByKey)
            clone.FishProfilesByKey[key] = CloneFishProfileDefinition(definition);

        foreach ((string modeId, BhfModDifficultyDefinition definition) in this.DifficultyDefinitionsById)
            clone.DifficultyDefinitionsById[modeId] = CloneModDifficultyDefinition(definition, modeId);

        return clone;
    }

    // ----------------------------
    // 段階一覧の複製を作る。
    // ----------------------------
    public static List<BhfSetupStepDefinition> CloneSteps(IEnumerable<BhfSetupStepDefinition> source)
    {
        List<BhfSetupStepDefinition> destination = new();
        foreach (BhfSetupStepDefinition step in source)
            destination.Add(CloneStep(step));

        return destination;
    }

    // ----------------------------
    // 段階の複製を作る。
    // ----------------------------
    public static BhfSetupStepDefinition CloneStep(BhfSetupStepDefinition source)
    {
        return new BhfSetupStepDefinition
        {
            DurationSec = source.DurationSec,
            Bpm = source.Bpm,
            BeatDivision = source.BeatDivision,
            MusicTrack = source.MusicTrack,
            MusicAsset = source.MusicAsset,
            Movement = new BhfMovementBehaviorReference
            {
                BehaviorId = source.Movement?.BehaviorId ?? string.Empty,
                Args = new BhfMovementBehaviorArgs
                {
                    Speed = source.Movement?.Args?.Speed,
                    BehaviorSpeed = source.Movement?.Args?.BehaviorSpeed,
                }
            },
            Blue = new BhfBlueBehaviorReference
            {
                BehaviorId = source.Blue?.BehaviorId ?? string.Empty,
                Args = new BhfBlueBehaviorArgs
                {
                    BehaviorSpeed = source.Blue?.Args?.BehaviorSpeed,
                    BeatCount = source.Blue?.Args?.BeatCount,
                }
            },
            Red = new BhfRedBehaviorReference
            {
                BehaviorId = source.Red?.BehaviorId ?? string.Empty,
                Args = new BhfRedBehaviorArgs
                {
                    Density = source.Red?.Args?.Density,
                    OrbSpeed = source.Red?.Args?.OrbSpeed,
                    BehaviorSpeed = source.Red?.Args?.BehaviorSpeed,
                    Aim = source.Red?.Args?.Aim,
                    Direction = source.Red?.Args?.Direction,
                    CenterAngle = source.Red?.Args?.CenterAngle,
                    StartAngle = source.Red?.Args?.StartAngle,
                    EndAngle = source.Red?.Args?.EndAngle,
                    Rate = source.Red?.Args?.Rate,
                    FireDelay = source.Red?.Args?.FireDelay,
                    InitialSpeed = source.Red?.Args?.InitialSpeed,
                    Acceleration = source.Red?.Args?.Acceleration,
                    HomingEnabled = source.Red?.Args?.HomingEnabled,
                    HomingStrength = source.Red?.Args?.HomingStrength,
                    HomingDuration = source.Red?.Args?.HomingDuration,
                    HomingStartDelay = source.Red?.Args?.HomingStartDelay,
                    HomingIgnoreRadius = source.Red?.Args?.HomingIgnoreRadius,
                    HomingSpeedControl = source.Red?.Args?.HomingSpeedControl,
                    AlternateSweep = source.Red?.Args?.AlternateSweep,
                    PhaseOffset = source.Red?.Args?.PhaseOffset,
                }
            },
            Wave = new BhfWaveBehaviorReference
            {
                BehaviorId = source.Wave?.BehaviorId ?? string.Empty,
                Args = new BhfWaveBehaviorArgs
                {
                    Speed = source.Wave?.Args?.Speed,
                    BehaviorSpeed = source.Wave?.Args?.BehaviorSpeed,
                    MaxActiveCount = source.Wave?.Args?.MaxActiveCount,
                }
            }
        };
    }

    // ----------------------------
    // 挙動定義の複製を作る。
    // ----------------------------
    public static BhfBehaviorDefinition CloneBehaviorDefinition(BhfBehaviorDefinition source)
    {
        return new BhfBehaviorDefinition
        {
            Id = source.Id,
            SuccessScore = source.SuccessScore,
            FailureScore = source.FailureScore,
            Bpm = source.Bpm,
            MusicTrack = source.MusicTrack,
            MusicAsset = source.MusicAsset,
            MusicDelayMs = source.MusicDelayMs,
            Preset = source.Preset,
            SetupIds = new List<string>(source.SetupIds ?? new List<string>()),
            SpecialTriggers = CloneSpecialTriggers(source.SpecialTriggers),
            Scaling = new BhfBehaviorScalingDefinition
            {
                MovementSpeedPerBand = source.Scaling?.MovementSpeedPerBand ?? 0f,
                MovementBehaviorSpeedPerBand = source.Scaling?.MovementBehaviorSpeedPerBand ?? 0f,
                BlueBehaviorSpeedPerBand = source.Scaling?.BlueBehaviorSpeedPerBand ?? 0f,
                RedDensityPerBand = source.Scaling?.RedDensityPerBand ?? 0f,
                RedOrbSpeedPerBand = source.Scaling?.RedOrbSpeedPerBand ?? 0f,
                RedBehaviorSpeedPerBand = source.Scaling?.RedBehaviorSpeedPerBand ?? 0f,
            },
        };
    }

    // ----------------------------
    // 魚プロフィール定義の複製を作る。
    // ----------------------------
    public static BhfFishProfileDefinition CloneFishProfileDefinition(BhfFishProfileDefinition source)
    {
        return new BhfFishProfileDefinition
        {
            FishKey = source.FishKey,
            Match = new BhfFishMatchDefinition
            {
                FishId = source.Match?.FishId,
                QualifiedItemId = source.Match?.QualifiedItemId,
                Aliases = new List<string>(source.Match?.Aliases ?? new List<string>()),
            },
            SuccessScore = source.SuccessScore,
            FailureScore = source.FailureScore,
            Bpm = source.Bpm,
            BeatDivision = source.BeatDivision,
            MusicTrack = source.MusicTrack,
            MusicAsset = source.MusicAsset,
            MusicDelayMs = source.MusicDelayMs,
            Preset = source.Preset,
            SetupIds = new List<string>(source.SetupIds ?? new List<string>()),
            SpecialTriggers = CloneSpecialTriggers(source.SpecialTriggers),
        };
    }

    // ----------------------------
    // MOD 難易度定義の複製を作る。
    // ----------------------------
    public static BhfModDifficultyDefinition CloneModDifficultyDefinition(BhfModDifficultyDefinition source, string modeId)
    {
        return new BhfModDifficultyDefinition
        {
            Id = string.IsNullOrWhiteSpace(source.Id) ? modeId : source.Id,
            BlueOrbScoreGain = source.BlueOrbScoreGain,
            DamagePenalty = source.DamagePenalty,
            MissedBlueOrbPenalty = source.MissedBlueOrbPenalty,
            BarrierDurationMs = source.BarrierDurationMs,
            BarrierCooldownMs = source.BarrierCooldownMs,
            SetupIds = new List<string>(source.SetupIds ?? new List<string>()),
            Wave = new BhfWaveBehaviorReference
            {
                BehaviorId = source.Wave?.BehaviorId ?? "none",
                Args = new BhfWaveBehaviorArgs
                {
                    Speed = source.Wave?.Args?.Speed,
                    BehaviorSpeed = source.Wave?.Args?.BehaviorSpeed,
                    MaxActiveCount = source.Wave?.Args?.MaxActiveCount,
                }
            },
            RodTuning = CloneRodTuning(source.RodTuning)
        };
    }

    // ----------------------------
    // 釣り竿調整値の複製を作る。
    // ----------------------------
    public static BhfRodTuningSettings CloneRodTuning(BhfRodTuningSettings? source)
    {
        BhfRodTuningSettings defaults = BhfRodTuningSettings.CreateDefault();
        return new BhfRodTuningSettings
        {
            Training = CloneRodBonus(source?.Training, defaults.Training),
            Fiberglass = CloneRodBonus(source?.Fiberglass, defaults.Fiberglass),
            Iridium = CloneRodBonus(source?.Iridium, defaults.Iridium),
            AdvancedIridium = CloneRodBonus(source?.AdvancedIridium, defaults.AdvancedIridium),
        };
    }

    // ----------------------------
    // 釣り竿ボーナスの複製を作る。
    // ----------------------------
    private static BhfRodBonusDefinition CloneRodBonus(BhfRodBonusDefinition? source, BhfRodBonusDefinition fallback)
    {
        return new BhfRodBonusDefinition
        {
            WidthScale = source?.WidthScale > 0f ? source.WidthScale : fallback.WidthScale,
            MoveSpeedScale = source?.MoveSpeedScale > 0f ? source.MoveSpeedScale : fallback.MoveSpeedScale,
        };
    }

    // ----------------------------
    // 特殊発動条件一覧の複製を作る。
    // ----------------------------
    private static List<BhfSpecialTriggerDefinition> CloneSpecialTriggers(IEnumerable<BhfSpecialTriggerDefinition>? source)
    {
        List<BhfSpecialTriggerDefinition> destination = new();
        if (source is null)
            return destination;

        foreach (BhfSpecialTriggerDefinition trigger in source)
        {
            destination.Add(new BhfSpecialTriggerDefinition
            {
                Id = trigger.Id,
                PointRatioGte = trigger.PointRatioGte,
                PointRatioLte = trigger.PointRatioLte,
                RemainingPointsLte = trigger.RemainingPointsLte,
                Conditions = CloneSpecialConditions(trigger.Conditions),
                SetupIds = new List<string>(trigger.SetupIds ?? new List<string>()),
                RunMode = trigger.RunMode,
            });
        }

        return destination;
    }

    // ----------------------------
    // 特殊条件一覧の複製を作る。
    // ----------------------------
    private static List<BhfSpecialConditionDefinition> CloneSpecialConditions(IEnumerable<BhfSpecialConditionDefinition>? source)
    {
        List<BhfSpecialConditionDefinition> destination = new();
        if (source is null)
            return destination;

        foreach (BhfSpecialConditionDefinition condition in source)
        {
            destination.Add(new BhfSpecialConditionDefinition
            {
                PointRatioGte = condition.PointRatioGte,
                PointRatioLte = condition.PointRatioLte,
                RemainingPointsLte = condition.RemainingPointsLte,
            });
        }

        return destination;
    }
}
