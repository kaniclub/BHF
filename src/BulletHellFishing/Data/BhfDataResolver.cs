// ----------------------------
// 読み込んだ定義データを検索し、現在の釣りに使う設定を解決する。
// ----------------------------
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BulletHellFishing.Fishing;

namespace BulletHellFishing.Data;

internal sealed class BhfDataResolver
{
    private readonly BhfContentDatabase database;
    private readonly string selectedModeId;

    // ----------------------------
    // 必要な初期値を設定してインスタンスを初期化する。
    // ----------------------------
    public BhfDataResolver(BhfContentDatabase database, string selectedModeId)
    {
        this.database = database;
        this.selectedModeId = BhfDifficultyModeIds.Normalize(selectedModeId);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public BhfResolvedEncounterConfiguration ResolveEncounter(EncounterSnapshot snapshot)
    {
        string vanillaBehaviorId = NormalizeBehaviorId(snapshot.VanillaBehaviorId);
        BhfBehaviorDefinition? behavior = this.database.GetBehaviorDefinition(vanillaBehaviorId);
        BhfModDifficultyDefinition modeDefinition = this.database.GetModDifficultyDefinition(this.selectedModeId);

        int normalizedDifficultyBand = NormalizeDifficultyBand(snapshot.FishDifficulty);
        int difficultyDeltaBands = GetDifficultyDeltaBands(normalizedDifficultyBand);

        BhfResolvedEncounterConfiguration resolved = new()
        {
            FishId = snapshot.FishId,
            DifficultyModeId = this.selectedModeId,
            NormalizedDifficultyBand = normalizedDifficultyBand,
            DifficultyDeltaBands = difficultyDeltaBands,
            VanillaBehaviorId = vanillaBehaviorId,
            BlueOrbScoreGain = Math.Max(0, modeDefinition.BlueOrbScoreGain),
            DamagePenalty = Math.Max(0, modeDefinition.DamagePenalty),
            MissedBlueOrbPenalty = Math.Max(0, modeDefinition.MissedBlueOrbPenalty),
            BarrierDurationMs = modeDefinition.BarrierDurationMs.HasValue ? Math.Max(0, modeDefinition.BarrierDurationMs.Value) : 0,
            BarrierCooldownMs = modeDefinition.BarrierCooldownMs.HasValue ? Math.Max(0, modeDefinition.BarrierCooldownMs.Value) : 0,
            RodTuning = CloneRodTuning(modeDefinition.RodTuning),
        };

        BhfFishProfileDefinition? profile = this.FindMatchingFishProfile(snapshot);
        resolved.FishKey = profile?.FishKey ?? $"vanilla:{snapshot.FishId}";
        resolved.CatchScore = profile?.SuccessScore ?? behavior?.SuccessScore ?? 100;
        resolved.EscapeScore = profile?.FailureScore ?? behavior?.FailureScore ?? -80;

        ApplyBehaviorRhythmAndMusicDefaults(resolved, behavior);
        ApplyBehaviorPresetDefaults(resolved, behavior);

        resolved.NormalSetupIds = this.ResolveNormalSetupIds(profile, modeDefinition, behavior);
        if (resolved.NormalSetupIds.Count > 0)
        {
            foreach (string setupId in resolved.NormalSetupIds)
                this.TryResolveSetupInto(resolved, setupId, behavior, snapshot, modeDefinition);
        }
        else
        {
            resolved.NormalSetupIds = new List<string> { "__fallback_default" };
            this.AddFallbackSetup(resolved, snapshot, behavior, modeDefinition);
        }

        this.AddResolvedSpecialTriggers(resolved, profile?.SpecialTriggers, behavior, snapshot, modeDefinition, "fish");
        this.AddResolvedSpecialTriggers(resolved, behavior?.SpecialTriggers, behavior, snapshot, modeDefinition, "behavior");

        if (!resolved.NormalSetupIds.Any(id => resolved.SetupsById.ContainsKey(id)))
        {
            resolved.Notes.Add("No valid setup was resolved. Using built-in fallback setup.");
            this.AddFallbackSetup(resolved, snapshot, behavior, modeDefinition);
            resolved.NormalSetupIds = new List<string> { "__fallback_default" };
        }

        string? initialSetupId = resolved.NormalSetupIds.FirstOrDefault(id => resolved.SetupsById.ContainsKey(id));
        if (!string.IsNullOrWhiteSpace(initialSetupId) && resolved.SetupsById.TryGetValue(initialSetupId, out BhfResolvedSetupDefinition? initialSetup) && initialSetup.Steps.Count > 0)
        {
            resolved.InitialSetupId = initialSetupId;
            ApplyInitialStep(resolved, initialSetup.Steps[0], snapshot);
        }
        else
        {
            this.AddFallbackSetup(resolved, snapshot, behavior, modeDefinition);
            resolved.InitialSetupId = "__fallback_default";
            ApplyInitialStep(resolved, resolved.SetupsById["__fallback_default"].Steps[0], snapshot);
        }

        ApplyFishProfileRhythmAndMusicOverrides(resolved, profile);
        ApplyFishProfilePresetOverrides(resolved, profile);
        return resolved;
    }

    // ----------------------------
    // 釣り竿調整値の複製を作る。
    // ----------------------------
    private static BhfRodTuningSettings CloneRodTuning(BhfRodTuningSettings? source)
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
    // 現在の条件から解決して返す。
    // ----------------------------
    public BhfResolvedEncounterConfiguration ResolveBehaviorPreview(string behaviorId, int fishDifficulty)
    {
        return this.ResolveEncounter(CreateBehaviorPreviewSnapshot(behaviorId, fishDifficulty));
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public BhfResolvedEncounterConfiguration ResolveEncounterWithSetupOverride(EncounterSnapshot snapshot, string setupId, BhfSetupDefinition setupDefinition)
    {
        BhfResolvedEncounterConfiguration resolved = this.ResolveEncounter(snapshot);
        BhfBehaviorDefinition? behavior = this.database.GetBehaviorDefinition(snapshot.VanillaBehaviorId);
        BhfModDifficultyDefinition modeDefinition = this.database.GetModDifficultyDefinition(this.selectedModeId);

        resolved.NormalSetupIds = new List<string> { setupId };
        resolved.SpecialTriggers.Clear();
        resolved.SetupsById.Clear();

        if (this.TryResolveSetupDefinitionInto(resolved, setupId, setupDefinition, behavior, snapshot, modeDefinition))
        {
            resolved.InitialSetupId = setupId;
            ApplyInitialStep(resolved, resolved.SetupsById[setupId].Steps[0], snapshot);
            ApplyFishProfileRhythmAndMusicOverrides(resolved, this.FindMatchingFishProfile(snapshot));
            return resolved;
        }

        resolved.Notes.Add($"Debug setup override '{setupId}' could not be resolved. Falling back to built-in setup.");
        this.AddFallbackSetup(resolved, snapshot, behavior, modeDefinition);
        resolved.NormalSetupIds = new List<string> { "__fallback_default" };
        resolved.InitialSetupId = "__fallback_default";
        ApplyInitialStep(resolved, resolved.SetupsById["__fallback_default"].Steps[0], snapshot);
        return resolved;
    }

    // ----------------------------
    // 条件に合う要素を探して返す。
    // ----------------------------
    private BhfFishProfileDefinition? FindMatchingFishProfile(EncounterSnapshot snapshot)
    {
        foreach (BhfFishProfileDefinition profile in this.database.FishProfilesByKey.Values)
        {
            if (MatchesFishProfile(profile, snapshot))
                return profile;
        }

        return null;
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private List<string> ResolveNormalSetupIds(BhfFishProfileDefinition? profile, BhfModDifficultyDefinition modeDefinition, BhfBehaviorDefinition? behavior)
    {
        if ((profile?.SetupIds?.Count ?? 0) > 0)
            return new List<string>(profile?.SetupIds ?? Enumerable.Empty<string>());

        if ((modeDefinition.SetupIds?.Count ?? 0) > 0)
            return new List<string>(modeDefinition.SetupIds ?? Enumerable.Empty<string>());

        if (behavior?.SetupIds is { Count: > 0 } behaviorSetupIds)
            return new List<string>(behaviorSetupIds);

        return new List<string>();
    }

    // ----------------------------
    // 対象の一覧へ項目を追加する。
    // ----------------------------
    private void AddResolvedSpecialTriggers(BhfResolvedEncounterConfiguration resolved, IEnumerable<BhfSpecialTriggerDefinition>? triggers, BhfBehaviorDefinition? behavior, EncounterSnapshot snapshot, BhfModDifficultyDefinition modeDefinition, string idPrefix)
    {
        if (triggers is null)
            return;

        int index = 0;
        foreach (BhfSpecialTriggerDefinition trigger in triggers)
        {
            if (trigger is null)
                continue;

            List<string> setupIds = (trigger.SetupIds ?? new List<string>())
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (setupIds.Count == 0)
            {
                index++;
                continue;
            }

            BhfResolvedSpecialTrigger resolvedTrigger = new()
            {
                Id = string.IsNullOrWhiteSpace(trigger.Id) ? $"{idPrefix}_trigger_{index}" : trigger.Id,
                PointRatioGte = trigger.PointRatioGte,
                PointRatioLte = trigger.PointRatioLte,
                RemainingPointsLte = trigger.RemainingPointsLte,
                Conditions = this.ResolveSpecialConditions(trigger),
                SetupIds = setupIds,
                RunMode = string.IsNullOrWhiteSpace(trigger.RunMode) ? "once" : trigger.RunMode,
            };

            if (resolvedTrigger.Conditions.Count == 0)
            {
                index++;
                continue;
            }

            resolved.SpecialTriggers.Add(resolvedTrigger);
            foreach (string setupId in resolvedTrigger.SetupIds)
                this.TryResolveSetupInto(resolved, setupId, behavior, snapshot, modeDefinition);

            index++;
        }
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private List<BhfResolvedSpecialCondition> ResolveSpecialConditions(BhfSpecialTriggerDefinition trigger)
    {
        List<BhfResolvedSpecialCondition> resolved = new();
        if (trigger.Conditions is { Count: > 0 })
        {
            int maxCount = Math.Min(3, trigger.Conditions.Count);
            for (int i = 0; i < maxCount; i++)
            {
                BhfSpecialConditionDefinition condition = trigger.Conditions[i] ?? new BhfSpecialConditionDefinition();
                if (!condition.PointRatioGte.HasValue && !condition.PointRatioLte.HasValue && !condition.RemainingPointsLte.HasValue)
                    continue;

                resolved.Add(new BhfResolvedSpecialCondition
                {
                    PointRatioGte = condition.PointRatioGte,
                    PointRatioLte = condition.PointRatioLte,
                    RemainingPointsLte = condition.RemainingPointsLte,
                });
            }
        }

        if (resolved.Count == 0)
        {
            resolved.Add(new BhfResolvedSpecialCondition
            {
                PointRatioGte = trigger.PointRatioGte,
                PointRatioLte = trigger.PointRatioLte,
                RemainingPointsLte = trigger.RemainingPointsLte,
            });
        }

        return resolved;
    }

    // ----------------------------
    // 対象が条件に一致するかを判定する。
    // ----------------------------
    private static bool MatchesFishProfile(BhfFishProfileDefinition profile, EncounterSnapshot snapshot)
    {
        if (string.Equals(profile.FishKey, snapshot.FishId, StringComparison.OrdinalIgnoreCase))
            return true;

        if (!string.IsNullOrWhiteSpace(profile.Match.FishId) && string.Equals(profile.Match.FishId, snapshot.FishId, StringComparison.OrdinalIgnoreCase))
            return true;

        if (!string.IsNullOrWhiteSpace(profile.Match.QualifiedItemId) && string.Equals(profile.Match.QualifiedItemId, snapshot.FishId, StringComparison.OrdinalIgnoreCase))
            return true;

        foreach (string alias in profile.Match.Aliases)
        {
            if (string.Equals(alias, snapshot.FishId, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    // ----------------------------
    // セットアップIntoの解決を試み、成功した時だけ返す。
    // ----------------------------
    private void TryResolveSetupInto(BhfResolvedEncounterConfiguration resolved, string setupId, BhfBehaviorDefinition? behavior, EncounterSnapshot snapshot, BhfModDifficultyDefinition modeDefinition)
    {
        if (string.IsNullOrWhiteSpace(setupId) || resolved.SetupsById.ContainsKey(setupId))
            return;

        if (!this.database.SetupsById.TryGetValue(setupId, out BhfSetupDefinition? definition))
        {
            resolved.Notes.Add($"Setup '{setupId}' was not found.");
            return;
        }

        this.TryResolveSetupDefinitionInto(resolved, setupId, definition, behavior, snapshot, modeDefinition);
    }

    // ----------------------------
    // セットアップ定義Intoの解決を試み、成功した時だけ返す。
    // ----------------------------
    private bool TryResolveSetupDefinitionInto(BhfResolvedEncounterConfiguration resolved, string setupId, BhfSetupDefinition definition, BhfBehaviorDefinition? behavior, EncounterSnapshot snapshot, BhfModDifficultyDefinition modeDefinition)
    {
        if (string.IsNullOrWhiteSpace(setupId) || resolved.SetupsById.ContainsKey(setupId))
            return false;

        if (definition.Steps.Count == 0)
        {
            resolved.Notes.Add($"Setup '{setupId}' has no steps.");
            return false;
        }

        resolved.SetupsById[setupId] = this.CreateResolvedSetupDefinition(setupId, definition.Steps, behavior, snapshot, modeDefinition);
        return true;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfResolvedSetupDefinition CreateResolvedSetupDefinition(string setupId, IEnumerable<BhfSetupStepDefinition> sourceSteps, BhfBehaviorDefinition? behavior, EncounterSnapshot snapshot, BhfModDifficultyDefinition modeDefinition)
    {
        BhfResolvedSetupDefinition resolvedSetup = new() { Id = setupId };
        foreach (BhfSetupStepDefinition sourceStep in sourceSteps)
            resolvedSetup.Steps.Add(this.CreateResolvedSetupStep(sourceStep, behavior, snapshot, modeDefinition));

        if (resolvedSetup.Steps.Count == 0)
            resolvedSetup.Steps.Add(this.CreateResolvedSetupStep(CreateGenericFallbackStep(snapshot), behavior, snapshot, modeDefinition));

        return resolvedSetup;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfResolvedSetupStep CreateResolvedSetupStep(BhfSetupStepDefinition sourceStep, BhfBehaviorDefinition? behavior, EncounterSnapshot snapshot, BhfModDifficultyDefinition modeDefinition)
    {
        int difficultyBand = NormalizeDifficultyBand(snapshot.FishDifficulty);
        int deltaBands = (difficultyBand - 50) / 10;
        BhfBehaviorScalingDefinition scaling = behavior?.Scaling ?? new BhfBehaviorScalingDefinition();

        BhfMovementBehaviorReference movement = CloneMovementReference(sourceStep.Movement ?? new BhfMovementBehaviorReference { BehaviorId = "random", Args = new BhfMovementBehaviorArgs { Speed = 150f, BehaviorSpeed = 1f } });
        BhfBlueBehaviorReference blue = CloneBlueReference(sourceStep.Blue ?? new BhfBlueBehaviorReference { BehaviorId = "down", Args = new BhfBlueBehaviorArgs { BehaviorSpeed = 1f, BeatCount = 8 } });
        BhfRedBehaviorReference red = CloneRedReference(sourceStep.Red ?? new BhfRedBehaviorReference { BehaviorId = "shotgun", Args = new BhfRedBehaviorArgs { Density = 1f, OrbSpeed = 1f, BehaviorSpeed = 1f, Aim = "direction", Direction = 0f, Rate = 1f, HomingEnabled = false, HomingStrength = 0f, HomingDuration = 0f, HomingStartDelay = 0f, HomingIgnoreRadius = 40f, HomingSpeedControl = 0f, AlternateSweep = false, PhaseOffset = 0f, CenterAngle = 0f, StartAngle = null, EndAngle = null, FireDelay = 0f, InitialSpeed = 1f, Acceleration = 0f } });

        movement.Args.Speed = ScaleNullable(movement.Args.Speed, scaling.MovementSpeedPerBand, deltaBands);
        movement.Args.BehaviorSpeed = ScaleNullable(movement.Args.BehaviorSpeed, scaling.MovementBehaviorSpeedPerBand, deltaBands);
        blue.Args.BehaviorSpeed = ScaleNullable(blue.Args.BehaviorSpeed, scaling.BlueBehaviorSpeedPerBand, deltaBands);
        red.Args.Density = ScaleNullable(red.Args.Density, scaling.RedDensityPerBand, deltaBands);
        red.Args.OrbSpeed = ScaleNullable(red.Args.OrbSpeed, scaling.RedOrbSpeedPerBand, deltaBands);
        red.Args.BehaviorSpeed = ScaleNullable(red.Args.BehaviorSpeed, scaling.RedBehaviorSpeedPerBand, deltaBands);

        return new BhfResolvedSetupStep
        {
            DurationSec = sourceStep.DurationSec > 0d ? sourceStep.DurationSec : 8d,
            Movement = movement,
            Blue = blue,
            Red = red,
            Wave = CreateWaveReference(modeDefinition),
        };
    }

    // ----------------------------
    // 対象の一覧へ項目を追加する。
    // ----------------------------
    private void AddFallbackSetup(BhfResolvedEncounterConfiguration resolved, EncounterSnapshot snapshot, BhfBehaviorDefinition? behavior, BhfModDifficultyDefinition modeDefinition)
    {
        IEnumerable<BhfSetupStepDefinition> sourceSteps = new List<BhfSetupStepDefinition> { CreateGenericFallbackStep(snapshot) };
        resolved.SetupsById["__fallback_default"] = this.CreateResolvedSetupDefinition("__fallback_default", sourceSteps, behavior, snapshot, modeDefinition);
    }

    // ----------------------------
    // 初期段階を現在の状態へ反映する。
    // ----------------------------
    private static void ApplyInitialStep(BhfResolvedEncounterConfiguration resolved, BhfResolvedSetupStep step, EncounterSnapshot snapshot)
    {
        BhfMovementBehaviorReference movement = step.Movement ?? new BhfMovementBehaviorReference { BehaviorId = "patrol" };
        BhfBlueBehaviorReference blue = step.Blue ?? new BhfBlueBehaviorReference { BehaviorId = "down" };
        BhfRedBehaviorReference red = step.Red ?? new BhfRedBehaviorReference { BehaviorId = "shotgun" };
        resolved.InitialBlueArgs = CloneBlueBehaviorArgs(blue.Args);
        resolved.InitialRedArgs = CloneRedBehaviorArgs(red.Args);
        BhfWaveBehaviorReference wave = step.Wave ?? new BhfWaveBehaviorReference { BehaviorId = "both" };

        BhfMovementBehaviorResolverRegistry.Resolve(movement.BehaviorId).ApplyInitial(resolved, movement.Args, snapshot);
        BhfBlueBehaviorResolverRegistry.Resolve(blue.BehaviorId).ApplyInitial(resolved, blue.Args);
        BhfRedBehaviorResolverRegistry.Resolve(red.BehaviorId).ApplyInitial(resolved, red.Args);
        BhfWaveBehaviorResolverRegistry.Resolve(wave.BehaviorId).ApplyInitial(resolved, wave.Args);

    }

    // ----------------------------
    // 挙動リズムとBGM既定値を現在の状態へ反映する。
    // ----------------------------
    private static void ApplyBehaviorRhythmAndMusicDefaults(BhfResolvedEncounterConfiguration resolved, BhfBehaviorDefinition? behavior)
    {
        if (behavior is null)
            return;

        if (behavior.Bpm.HasValue)
        {
            resolved.InitialBpm = behavior.Bpm.Value;
            resolved.HasInitialBpmOverride = true;
        }

        if (!string.IsNullOrWhiteSpace(behavior.MusicTrack))
            resolved.InitialMusicTrack = behavior.MusicTrack;

        if (!string.IsNullOrWhiteSpace(behavior.MusicAsset))
            resolved.InitialMusicAsset = behavior.MusicAsset;

        if (behavior.MusicDelayMs.HasValue)
            resolved.InitialMusicDelayMs = System.Math.Max(0, behavior.MusicDelayMs.Value);
    }

    // ----------------------------
    // 魚プロフィールリズムとBGM上書き設定を現在の状態へ反映する。
    // ----------------------------
    private static void ApplyFishProfileRhythmAndMusicOverrides(BhfResolvedEncounterConfiguration resolved, BhfFishProfileDefinition? profile)
    {
        if (profile is null)
            return;

        if (profile.Bpm.HasValue)
        {
            resolved.InitialBpm = profile.Bpm.Value;
            resolved.HasInitialBpmOverride = true;
        }

        if (!string.IsNullOrWhiteSpace(profile.BeatDivision))
        {
            resolved.InitialBeatDivision = profile.BeatDivision!;
            resolved.HasInitialBeatDivisionOverride = true;
        }

        if (!string.IsNullOrWhiteSpace(profile.MusicTrack))
            resolved.InitialMusicTrack = profile.MusicTrack;

        if (!string.IsNullOrWhiteSpace(profile.MusicAsset))
            resolved.InitialMusicAsset = profile.MusicAsset;

        if (profile.MusicDelayMs.HasValue)
            resolved.InitialMusicDelayMs = System.Math.Max(0, profile.MusicDelayMs.Value);
    }

    // ----------------------------
    // 挙動プリセット既定値を現在の状態へ反映する。
    // ----------------------------
    private static void ApplyBehaviorPresetDefaults(BhfResolvedEncounterConfiguration resolved, BhfBehaviorDefinition? behavior)
    {
        if (behavior is null)
            return;

        if (!string.IsNullOrWhiteSpace(behavior.Preset))
            resolved.PresetId = NormalizePresetId(behavior.Preset);
    }

    // ----------------------------
    // 魚プロフィールプリセット上書き設定を現在の状態へ反映する。
    // ----------------------------
    private static void ApplyFishProfilePresetOverrides(BhfResolvedEncounterConfiguration resolved, BhfFishProfileDefinition? profile)
    {
        if (profile is null)
            return;

        if (!string.IsNullOrWhiteSpace(profile.Preset))
            resolved.PresetId = NormalizePresetId(profile.Preset);
    }

    // ----------------------------
    // プリセットIDの表記ゆれや未指定値を補正する。
    // ----------------------------
    private static string NormalizePresetId(string? presetId)
    {
        return string.IsNullOrWhiteSpace(presetId)
            ? "night"
            : presetId.Trim().ToLowerInvariant();
    }

    // ----------------------------
    // コイン挙動引数の複製を作る。
    // ----------------------------
    private static BhfBlueBehaviorArgs CloneBlueBehaviorArgs(BhfBlueBehaviorArgs args)
    {
        return new BhfBlueBehaviorArgs
        {
            BehaviorSpeed = args.BehaviorSpeed,
            BeatCount = args.BeatCount,
        };
    }

    // ----------------------------
    // 弾挙動引数の複製を作る。
    // ----------------------------
    private static BhfRedBehaviorArgs CloneRedBehaviorArgs(BhfRedBehaviorArgs args)
    {
        return new BhfRedBehaviorArgs
        {
            Density = args.Density,
            OrbSpeed = args.OrbSpeed,
            BehaviorSpeed = args.BehaviorSpeed,
            Aim = args.Aim,
            Direction = args.Direction,
            CenterAngle = args.CenterAngle,
            StartAngle = args.StartAngle,
            EndAngle = args.EndAngle,
            Rate = args.Rate,
            FireDelay = args.FireDelay,
            InitialSpeed = args.InitialSpeed,
            Acceleration = args.Acceleration,
            HomingEnabled = args.HomingEnabled,
            HomingStrength = args.HomingStrength,
            HomingDuration = args.HomingDuration,
            HomingStartDelay = args.HomingStartDelay,
            HomingIgnoreRadius = args.HomingIgnoreRadius,
            HomingSpeedControl = args.HomingSpeedControl,
            AlternateSweep = args.AlternateSweep,
            PhaseOffset = args.PhaseOffset,
        };
    }

    // ----------------------------
    // 移動参照設定の複製を作る。
    // ----------------------------
    private static BhfMovementBehaviorReference CloneMovementReference(BhfMovementBehaviorReference source)
    {
        source.Args ??= new BhfMovementBehaviorArgs();
        return new BhfMovementBehaviorReference
        {
            BehaviorId = string.IsNullOrWhiteSpace(source.BehaviorId) ? "random" : source.BehaviorId,
            Args = new BhfMovementBehaviorArgs
            {
                Speed = source.Args.Speed,
                BehaviorSpeed = source.Args.BehaviorSpeed,
            }
        };
    }

    // ----------------------------
    // コイン参照設定の複製を作る。
    // ----------------------------
    private static BhfBlueBehaviorReference CloneBlueReference(BhfBlueBehaviorReference source)
    {
        source.Args ??= new BhfBlueBehaviorArgs();
        return new BhfBlueBehaviorReference
        {
            BehaviorId = string.IsNullOrWhiteSpace(source.BehaviorId) ? "down" : source.BehaviorId,
            Args = new BhfBlueBehaviorArgs
            {
                BehaviorSpeed = source.Args.BehaviorSpeed,
                BeatCount = source.Args.BeatCount,
            }
        };
    }

    // ----------------------------
    // 弾参照設定の複製を作る。
    // ----------------------------
    private static BhfRedBehaviorReference CloneRedReference(BhfRedBehaviorReference source)
    {
        source.Args ??= new BhfRedBehaviorArgs();
        return new BhfRedBehaviorReference
        {
            BehaviorId = string.IsNullOrWhiteSpace(source.BehaviorId) || string.Equals(source.BehaviorId, "homing", System.StringComparison.OrdinalIgnoreCase) ? "shotgun" : source.BehaviorId,
            Args = new BhfRedBehaviorArgs
            {
                Density = source.Args.Density,
                OrbSpeed = source.Args.OrbSpeed,
                BehaviorSpeed = source.Args.BehaviorSpeed,
                Aim = source.Args.Aim,
                Direction = source.Args.Direction,
                CenterAngle = source.Args.CenterAngle,
                StartAngle = source.Args.StartAngle,
                EndAngle = source.Args.EndAngle,
                Rate = source.Args.Rate,
                FireDelay = source.Args.FireDelay,
                InitialSpeed = source.Args.InitialSpeed,
                Acceleration = source.Args.Acceleration,
                HomingEnabled = source.Args.HomingEnabled,
                HomingStrength = source.Args.HomingStrength,
                HomingDuration = source.Args.HomingDuration,
                HomingStartDelay = source.Args.HomingStartDelay,
                HomingIgnoreRadius = source.Args.HomingIgnoreRadius,
                HomingSpeedControl = source.Args.HomingSpeedControl,
                AlternateSweep = source.Args.AlternateSweep,
                PhaseOffset = source.Args.PhaseOffset,
            }
        };
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static BhfWaveBehaviorReference CreateWaveReference(BhfModDifficultyDefinition modeDefinition)
    {
        modeDefinition.Wave ??= new BhfWaveBehaviorReference();
        modeDefinition.Wave.Args ??= new BhfWaveBehaviorArgs();
        return new BhfWaveBehaviorReference
        {
            BehaviorId = string.IsNullOrWhiteSpace(modeDefinition.Wave.BehaviorId) ? "none" : modeDefinition.Wave.BehaviorId,
            Args = new BhfWaveBehaviorArgs
            {
                Speed = modeDefinition.Wave.Args.Speed,
                BehaviorSpeed = modeDefinition.Wave.Args.BehaviorSpeed,
                MaxActiveCount = modeDefinition.Wave.Args.MaxActiveCount,
            }
        };
    }

    // ----------------------------
    // null を許容する倍率値を元の値へ適用する。
    // ----------------------------
    private static float? ScaleNullable(float? baseValue, float perBand, int deltaBands)
    {
        if (!baseValue.HasValue)
            return null;

        float value = baseValue.Value + (perBand * deltaBands);
        return MathF.Max(0f, value);
    }

    // ----------------------------
    // 難易度帯の表記ゆれや未指定値を補正する。
    // ----------------------------
    public static int NormalizeDifficultyBand(int vanillaDifficulty)
    {
        int band = (vanillaDifficulty / 10) * 10;
        return Math.Clamp(band, 10, 100);
    }

    // ----------------------------
    // 難易度差分帯を取得する。
    // ----------------------------
    public static int GetDifficultyDeltaBands(int normalizedDifficultyBand)
    {
        return (NormalizeDifficultyBand(normalizedDifficultyBand) - 50) / 10;
    }

    // ----------------------------
    // 挙動IDの表記ゆれや未指定値を補正する。
    // ----------------------------
    private static string NormalizeBehaviorId(string? behaviorId)
    {
        if (string.Equals(behaviorId, "smooth", StringComparison.OrdinalIgnoreCase))
            return "smooth";

        if (string.Equals(behaviorId, "floater", StringComparison.OrdinalIgnoreCase))
            return "floater";

        if (string.Equals(behaviorId, "sinker", StringComparison.OrdinalIgnoreCase))
            return "sinker";

        if (string.Equals(behaviorId, "dart", StringComparison.OrdinalIgnoreCase))
            return "dart";

        return "mixed";
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static EncounterSnapshot CreateBehaviorPreviewSnapshot(string behaviorId, int fishDifficulty)
    {
        int motionType = NormalizeBehaviorId(behaviorId) switch
        {
            "dart" => 1,
            "smooth" => 2,
            "sinker" => 3,
            "floater" => 4,
            _ => 0,
        };

        return new EncounterSnapshot(
            fishId: $"debug_behavior:{NormalizeBehaviorId(behaviorId)}",
            fishSize: 8,
            fishQuality: 0,
            fishDifficulty: fishDifficulty,
            hasTreasure: false,
            treasureCaught: false,
            wasPerfect: false,
            fromFishPond: false,
            setFlagOnCatch: null,
            isBossFish: false,
            isGoldenTreasure: false,
            isBeginnersRod: false,
            motionType: motionType,
            minFishSize: 1,
            maxFishSize: 24,
            distanceFromCatchPenaltyModifier: 1f,
            challengeBaitFishCount: 0,
            baitQualifiedItemId: null,
            tackleQualifiedItemIds: Array.Empty<string>());
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static BhfSetupStepDefinition CreateGenericFallbackStep(EncounterSnapshot snapshot)
    {
        string behaviorId = NormalizeBehaviorId(snapshot.VanillaBehaviorId);
        return behaviorId switch
        {
            "smooth" => new BhfSetupStepDefinition
            {
                DurationSec = 8d,
                Movement = new BhfMovementBehaviorReference { BehaviorId = "patrol", Args = new BhfMovementBehaviorArgs { Speed = 150f, BehaviorSpeed = 1f } },
                Blue = new BhfBlueBehaviorReference { BehaviorId = "wave", Args = new BhfBlueBehaviorArgs { BehaviorSpeed = 1f, BeatCount = 8 } },
                Red = new BhfRedBehaviorReference { BehaviorId = "wave", Args = new BhfRedBehaviorArgs { Density = 1f, OrbSpeed = 1f, BehaviorSpeed = 1f, Aim = "player", Direction = 0f, Rate = 1f, HomingEnabled = false, HomingStrength = 0f, HomingDuration = 0f, HomingStartDelay = 0f, HomingIgnoreRadius = 40f, HomingSpeedControl = 0f, AlternateSweep = false, PhaseOffset = 0f, CenterAngle = 0f, StartAngle = null, EndAngle = null, FireDelay = 0f, InitialSpeed = 1f, Acceleration = 0f } },
            },
            "floater" => new BhfSetupStepDefinition
            {
                DurationSec = 8d,
                Movement = new BhfMovementBehaviorReference { BehaviorId = "patrol_pause", Args = new BhfMovementBehaviorArgs { Speed = 145f, BehaviorSpeed = 1f } },
                Blue = new BhfBlueBehaviorReference { BehaviorId = "aim", Args = new BhfBlueBehaviorArgs { BehaviorSpeed = 1f, BeatCount = 8 } },
                Red = new BhfRedBehaviorReference { BehaviorId = "straight", Args = new BhfRedBehaviorArgs { Density = 1f, OrbSpeed = 1f, BehaviorSpeed = 0f, Aim = "player", Direction = 0f, Rate = 1f, HomingEnabled = false, HomingStrength = 0f, HomingDuration = 0f, HomingStartDelay = 0f, HomingIgnoreRadius = 40f, HomingSpeedControl = 0f, AlternateSweep = false, PhaseOffset = 0f, CenterAngle = 0f, StartAngle = null, EndAngle = null, FireDelay = 0f, InitialSpeed = 1f, Acceleration = 0f } },
            },
            "sinker" => new BhfSetupStepDefinition
            {
                DurationSec = 8d,
                Movement = new BhfMovementBehaviorReference { BehaviorId = "patrol_pause", Args = new BhfMovementBehaviorArgs { Speed = 145f, BehaviorSpeed = 1f } },
                Blue = new BhfBlueBehaviorReference { BehaviorId = "aim_wave", Args = new BhfBlueBehaviorArgs { BehaviorSpeed = 1f, BeatCount = 16 } },
                Red = new BhfRedBehaviorReference { BehaviorId = "circle", Args = new BhfRedBehaviorArgs { Density = 1f, OrbSpeed = 1f, BehaviorSpeed = 0f, Aim = "direction", Direction = 0f, Rate = 1f, HomingEnabled = false, HomingStrength = 0f, HomingDuration = 0f, HomingStartDelay = 0f, HomingIgnoreRadius = 40f, HomingSpeedControl = 0f, AlternateSweep = false, PhaseOffset = 0f, CenterAngle = 0f, StartAngle = null, EndAngle = null, FireDelay = 0f, InitialSpeed = 1f, Acceleration = 0f } },
            },
            "dart" => new BhfSetupStepDefinition
            {
                DurationSec = 8d,
                Movement = new BhfMovementBehaviorReference { BehaviorId = "warp", Args = new BhfMovementBehaviorArgs { Speed = 150f, BehaviorSpeed = 1f } },
                Blue = new BhfBlueBehaviorReference { BehaviorId = "down", Args = new BhfBlueBehaviorArgs { BehaviorSpeed = 1f, BeatCount = 8 } },
                Red = new BhfRedBehaviorReference { BehaviorId = "shotgun", Args = new BhfRedBehaviorArgs { Density = 1f, OrbSpeed = 1f, BehaviorSpeed = 1f, Aim = "direction", Direction = 0f, Rate = 1f, HomingEnabled = false, HomingStrength = 0f, HomingDuration = 0f, HomingStartDelay = 0f, HomingIgnoreRadius = 40f, HomingSpeedControl = 0f, AlternateSweep = false, PhaseOffset = 0f, CenterAngle = 0f, StartAngle = null, EndAngle = null, FireDelay = 0f, InitialSpeed = 1f, Acceleration = 0f } },
            },
            _ => new BhfSetupStepDefinition
            {
                DurationSec = 8d,
                Movement = new BhfMovementBehaviorReference { BehaviorId = "random", Args = new BhfMovementBehaviorArgs { Speed = 150f, BehaviorSpeed = 1f } },
                Blue = new BhfBlueBehaviorReference { BehaviorId = "random", Args = new BhfBlueBehaviorArgs { BehaviorSpeed = 1f, BeatCount = 8 } },
                Red = new BhfRedBehaviorReference { BehaviorId = "shotgun", Args = new BhfRedBehaviorArgs { Density = 1f, OrbSpeed = 1f, BehaviorSpeed = 1f, Aim = "direction", Direction = 0f, Rate = 1f, HomingEnabled = false, HomingStrength = 0f, HomingDuration = 0f, HomingStartDelay = 0f, HomingIgnoreRadius = 40f, HomingSpeedControl = 0f, AlternateSweep = false, PhaseOffset = 0f, CenterAngle = 0f, StartAngle = null, EndAngle = null, FireDelay = 0f, InitialSpeed = 1f, Acceleration = 0f } },
            },
        };
    }
}
