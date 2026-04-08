// ----------------------------
// スクリプト定義をもとに、ミニゲーム中の出現スケジュールや進行内容を組み立てる。
// ----------------------------
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.Core;
using BulletHellFishing.Data;
using StardewValley;

namespace BulletHellFishing.UI;

internal sealed partial class BulletHellFishingMenu
{
    private BhfOrbBeatPattern currentBeatPattern = BhfOrbBeatPattern.CreateDefault(PreviewBeatGridDivision);
    private float currentFishMoveSpeedPxPerSecond;
    private bool currentBlueEnabled;
    private string currentBlueSpawnRule = "onePerBeat";
    private float currentBlueLandingRangeRatioMin = 0.24f;
    private float currentBlueLandingRangeRatioMax = 0.76f;
    private int currentBlueMinHitGapFromRedMs = 120;
    private List<BhfWeightedMotionReference> currentBlueMotionPool = new();
    private BhfBlueBehaviorArgs currentBlueArgs = new();
    private bool currentRedEnabled = true;
    private int currentRedSpawnCount = 1;
    private int currentRedMinHitGapFromBlueMs = 140;
    private int currentRedMinHitGapFromRedMs = 70;
    private List<BhfWeightedMotionReference> currentRedMotionPool = new();
    private bool currentWaveEnabled = true;
    private int currentWaveSpawnIntervalMs = WaveSpawnIntervalMs;
    private int currentWaveMaxActiveCount = int.MaxValue;
    private float currentWaveSpeedPxPerSecond = BaseWaveMoveSpeedPxPerSecond;
    private float currentWaveWidth = BaseWaveWidth;
    private float currentWaveHeight = BaseWaveHeight;
    private string currentWaveSpawnSide = "both";
    private string currentMovementBehaviorId = "patrol";
    private BhfMovementBehaviorArgs currentMovementArgs = new();
    private string currentBlueBehaviorId = "down";
    private string currentRedBehaviorId = "shotgun";
    private BhfRedBehaviorArgs currentRedArgs = new();
    private string currentWaveBehaviorId = "both";
    private IBhfMovementBehaviorResolver currentMovementBehaviorResolver = BhfMovementBehaviorResolverRegistry.Resolve("patrol");
    private IBhfBlueBehaviorResolver currentBlueBehaviorResolver = BhfBlueBehaviorResolverRegistry.Resolve("down");
    private IBhfRedBehaviorResolver currentRedBehaviorResolver = BhfRedBehaviorResolverRegistry.Resolve("shotgun");
    private IBhfWaveBehaviorResolver currentWaveBehaviorResolver = BhfWaveBehaviorResolverRegistry.Resolve("both");
    private bool currentRedUsesCannonPreSpawnLead;
    private bool currentRedUsesGatePreSpawnLead;
    private int activeSequenceSetupIndex;
    private int activeSetupStepIndex;
    private double activeStepElapsedSec;
    private bool specialSequenceActive;
    private int activeSpecialTriggerIndex = -1;
    private readonly HashSet<int> triggeredOnceSpecials = new();
    private string? activeRuntimeSetupId;
    private double movementBehaviorElapsedSec;
    private double redBehaviorElapsedMs;
    private double movementStateElapsedSec;
    private float movementAuxiliaryValue;
    private bool isCenteringBeforeStepStart;
    private bool pendingStepResetRhythm;
    private int currentSpawnGeneration;
    private bool specialTriggerEvaluationDirty = true;

    private const float StepStartCenteringSpeedPxPerSecond = 520f;

    // ----------------------------
    // 遭遇開始時の実行状態を初期値で組み立てる。
    // ----------------------------
    private void InitializeEncounterRuntime()
    {
        this.currentFishMoveSpeedPxPerSecond = this.resolvedConfig.InitialFishMoveSpeedPxPerSecond;
        this.currentBlueEnabled = this.resolvedConfig.InitialBlueEnabled;
        this.currentBlueSpawnRule = this.resolvedConfig.InitialBlueSpawnRule;
        this.currentBlueLandingRangeRatioMin = this.resolvedConfig.InitialBlueLandingRangeRatioMin;
        this.currentBlueLandingRangeRatioMax = this.resolvedConfig.InitialBlueLandingRangeRatioMax;
        this.currentBlueMinHitGapFromRedMs = this.resolvedConfig.InitialBlueMinHitGapFromRedMs;
        this.currentBlueMotionPool = BhfBehaviorMotionCommon.CloneMotionPool(this.resolvedConfig.InitialBlueMotionPool);
        this.currentBlueArgs = CloneBlueBehaviorArgs(this.resolvedConfig.InitialBlueArgs);
        this.currentRedEnabled = this.resolvedConfig.InitialRedEnabled;
        this.currentRedSpawnCount = this.resolvedConfig.InitialRedSpawnCount;
        this.currentRedMinHitGapFromBlueMs = this.resolvedConfig.InitialRedMinHitGapFromBlueMs;
        this.currentRedMinHitGapFromRedMs = this.resolvedConfig.InitialRedMinHitGapFromRedMs;
        this.currentRedMotionPool = BhfBehaviorMotionCommon.CloneMotionPool(this.resolvedConfig.InitialRedMotionPool);
        this.currentWaveEnabled = this.resolvedConfig.InitialWaveEnabled;
        this.currentWaveSpawnIntervalMs = this.resolvedConfig.InitialWaveSpawnIntervalMs;
        this.currentWaveMaxActiveCount = this.resolvedConfig.InitialWaveMaxActiveCount;
        this.currentWaveSpeedPxPerSecond = this.resolvedConfig.InitialWaveSpeedPxPerSecond;
        this.currentWaveWidth = this.resolvedConfig.InitialWaveWidth;
        this.currentWaveHeight = this.resolvedConfig.InitialWaveHeight;
        this.currentWaveSpawnSide = this.resolvedConfig.InitialWaveSpawnSide;
        this.currentMovementBehaviorId = this.resolvedConfig.InitialMovementBehaviorId;
        this.currentMovementBehaviorResolver = BhfMovementBehaviorResolverRegistry.Resolve(this.currentMovementBehaviorId);
        this.currentBlueBehaviorId = this.resolvedConfig.InitialBlueBehaviorId;
        this.currentRedBehaviorId = this.resolvedConfig.InitialRedBehaviorId;
        this.currentRedBehaviorResolver = BhfRedBehaviorResolverRegistry.Resolve(this.currentRedBehaviorId);
        this.currentRedArgs = CloneRedBehaviorArgs(this.resolvedConfig.InitialRedArgs);
        this.currentRedUsesCannonPreSpawnLead = string.Equals(this.currentRedBehaviorId, "cannon", StringComparison.OrdinalIgnoreCase);
        this.currentRedUsesGatePreSpawnLead = string.Equals(this.currentRedBehaviorId, "gate", StringComparison.OrdinalIgnoreCase);
        this.currentWaveBehaviorId = this.resolvedConfig.InitialWaveBehaviorId;
        this.currentWaveBehaviorResolver = BhfWaveBehaviorResolverRegistry.Resolve(this.currentWaveBehaviorId);
        this.redBehaviorElapsedMs = 0d;
        this.currentSpawnGeneration = 0;
        this.specialTriggerEvaluationDirty = true;
        this.triggeredOnceSpecials.Clear();
        this.ResetWaveSpawnTimer();
        this.currentMovementArgs = new BhfMovementBehaviorArgs
        {
            Speed = this.currentFishMoveSpeedPxPerSecond,
            BehaviorSpeed = 1f,
        };

        this.currentBlueBehaviorResolver = BhfBlueBehaviorResolverRegistry.Resolve(this.currentBlueBehaviorId);
        this.currentBeatPattern = this.currentBlueBehaviorResolver.BuildBeatPattern(this.beatGridClock.Division);
        this.beatGridClock.Configure(this.resolvedConfig.InitialBpm > 0f ? this.resolvedConfig.InitialBpm : PreviewBeatGridBpm, ParseBeatDivision(this.resolvedConfig.InitialBeatDivision));
        this.currentBeatPattern = this.currentBlueBehaviorResolver.BuildBeatPattern(this.beatGridClock.Division);

        this.EnsureBuiltInFallbackSetup();
        if (this.resolvedConfig.NormalSetupIds.Count > 0 && this.resolvedConfig.SetupsById.Count > 0)
            this.BeginNormalSequence();
    }

    // ----------------------------
    // セットアップ進行に応じて遭遇中の実行状態を更新する。
    // ----------------------------
    private void UpdateEncounterRuntime(TimeSpan elapsedTime)
    {
        if (this.state != BulletHellFishingMenuState.Playing)
            return;

        if (this.isCenteringBeforeStepStart)
            return;

        if (this.specialTriggerEvaluationDirty)
            this.EvaluateSpecialTriggerState();

        BhfResolvedSetupStep? activeStep = this.GetActiveSetupStep();
        if (activeStep is null)
            return;

        this.activeStepElapsedSec += Math.Max(0d, elapsedTime.TotalSeconds);
        double durationSec = activeStep.DurationSec > 0d ? activeStep.DurationSec : 8d;
        if (this.activeStepElapsedSec < durationSec)
            return;

        this.activeStepElapsedSec = 0d;
        this.AdvanceEncounterStep();
    }

    // ----------------------------
    // 特殊セットアップへ切り替える条件を評価する。
    // ----------------------------
    private void EvaluateSpecialTriggerState()
    {
        this.specialTriggerEvaluationDirty = false;

        if (this.specialSequenceActive)
        {
            BhfResolvedSpecialTrigger? activeTrigger = this.GetActiveSpecialTrigger();
            if (activeTrigger is not null && activeTrigger.IsLoop && !this.IsTriggerSatisfied(activeTrigger))
            {
                this.BeginNormalSequence();
                this.TryStartSpecialSequence();
            }

            return;
        }

        this.TryStartSpecialSequence();
    }

    // ----------------------------
    // 通常セットアップが空の時に組み込み代替セットアップを補う。
    // ----------------------------
    private void EnsureBuiltInFallbackSetup()
    {
        if (!this.resolvedConfig.NormalSetupIds.Contains("__fallback_default") || this.resolvedConfig.SetupsById.ContainsKey("__fallback_default"))
            return;

        this.resolvedConfig.SetupsById["__fallback_default"] = new BhfResolvedSetupDefinition
        {
            Id = "__fallback_default",
            Steps = new List<BhfResolvedSetupStep>
            {
                new()
                {
                    DurationSec = 8d,
                    Movement = new BhfMovementBehaviorReference
                    {
                        BehaviorId = this.resolvedConfig.InitialMovementBehaviorId,
                        Args = new BhfMovementBehaviorArgs
                        {
                            Speed = this.resolvedConfig.InitialFishMoveSpeedPxPerSecond,
                            BehaviorSpeed = 1f,
                        }
                    },
                    Blue = new BhfBlueBehaviorReference
                    {
                        BehaviorId = this.resolvedConfig.InitialBlueBehaviorId,
                        Args = CloneBlueBehaviorArgs(this.resolvedConfig.InitialBlueArgs)
                    },
                    Red = new BhfRedBehaviorReference
                    {
                        BehaviorId = this.resolvedConfig.InitialRedBehaviorId,
                        Args = CloneRedBehaviorArgs(this.resolvedConfig.InitialRedArgs)
                    },
                    Wave = new BhfWaveBehaviorReference
                    {
                        BehaviorId = this.resolvedConfig.InitialWaveBehaviorId,
                        Args = new BhfWaveBehaviorArgs
                        {
                            Speed = this.resolvedConfig.InitialWaveSpeedPxPerSecond,
                            BehaviorSpeed = this.resolvedConfig.InitialWaveSpawnIntervalMs > 0 ? (this.resolvedConfig.InitialWaveSpawnIntervalMs / 1000f) : 0f,
                            MaxActiveCount = this.resolvedConfig.InitialWaveMaxActiveCount == int.MaxValue ? null : this.resolvedConfig.InitialWaveMaxActiveCount,
                        }
                    }
                }
            }
        };
    }

    // ----------------------------
    // 通常セットアップ列の先頭から進行を開始する。
    // ----------------------------
    private void BeginNormalSequence()
    {
        this.specialSequenceActive = false;
        this.activeSpecialTriggerIndex = -1;
        this.activeSequenceSetupIndex = 0;
        this.activeSetupStepIndex = 0;
        this.specialTriggerEvaluationDirty = true;
        this.ApplyCurrentSetupStep(resetRhythm: true);
    }

    // ----------------------------
    // 条件を満たした特殊セットアップ列への切り替えを試みる。
    // ----------------------------
    private bool TryStartSpecialSequence()
    {
        if (this.specialSequenceActive)
            return false;

        for (int i = 0; i < this.resolvedConfig.SpecialTriggers.Count; i++)
        {
            BhfResolvedSpecialTrigger trigger = this.resolvedConfig.SpecialTriggers[i];
            if (trigger.IsOnce && this.triggeredOnceSpecials.Contains(i))
                continue;

            if (!this.IsTriggerSatisfied(trigger))
                continue;

            bool hasValidSetup = false;
            for (int setupIndex = 0; setupIndex < trigger.SetupIds.Count; setupIndex++)
            {
                if (this.resolvedConfig.SetupsById.ContainsKey(trigger.SetupIds[setupIndex]))
                {
                    hasValidSetup = true;
                    break;
                }
            }

            if (!hasValidSetup)
                continue;

            this.specialSequenceActive = true;
            this.activeSpecialTriggerIndex = i;
            this.activeSequenceSetupIndex = 0;
            this.activeSetupStepIndex = 0;
            this.ApplyCurrentSetupStep(resetRhythm: true);
            return true;
        }

        return false;
    }

    // ----------------------------
    // 特殊発動条件が現在スコアで成立しているかを判定する。
    // ----------------------------
    private bool IsTriggerSatisfied(BhfResolvedSpecialTrigger trigger)
    {
        if (trigger.Conditions is { Count: > 0 })
        {
            for (int i = 0; i < trigger.Conditions.Count && i < 3; i++)
            {
                if (this.IsSpecialConditionSatisfied(trigger.Conditions[i]))
                    return true;
            }

            return false;
        }

        return this.IsSpecialConditionSatisfied(new BhfResolvedSpecialCondition
        {
            PointRatioGte = trigger.PointRatioGte,
            PointRatioLte = trigger.PointRatioLte,
            RemainingPointsLte = trigger.RemainingPointsLte,
        });
    }

    // ----------------------------
    // 特殊セットアップの追加条件が成立しているかを判定する。
    // ----------------------------
    private bool IsSpecialConditionSatisfied(BhfResolvedSpecialCondition condition)
    {
        float ratio = this.GetProgressNormalized();
        if (condition.PointRatioGte.HasValue && ratio < condition.PointRatioGte.Value)
            return false;

        if (condition.PointRatioLte.HasValue && ratio > condition.PointRatioLte.Value)
            return false;

        if (condition.RemainingPointsLte.HasValue && this.GetRemainingCatchPoints() > condition.RemainingPointsLte.Value)
            return false;

        return true;
    }

    // ----------------------------
    // 現在の段階を進め、必要なら次のセットアップへ移る。
    // ----------------------------
    private void AdvanceEncounterStep()
    {
        string? currentSetupId = this.GetCurrentSetupId();
        if (string.IsNullOrWhiteSpace(currentSetupId) || !this.resolvedConfig.SetupsById.TryGetValue(currentSetupId, out BhfResolvedSetupDefinition? currentSetup))
            return;

        this.activeSetupStepIndex++;
        if (this.activeSetupStepIndex < currentSetup.Steps.Count)
        {
            this.ApplyCurrentSetupStep(resetRhythm: true);
            return;
        }

        this.activeSetupStepIndex = 0;
        this.activeSequenceSetupIndex++;
        List<string> sequence = this.GetCurrentSequence();
        if (this.activeSequenceSetupIndex < sequence.Count)
        {
            this.ApplyCurrentSetupStep(resetRhythm: true);
            return;
        }

        if (this.specialSequenceActive)
        {
            BhfResolvedSpecialTrigger? completedTrigger = this.GetActiveSpecialTrigger();
            if (completedTrigger is not null && completedTrigger.IsOnce)
                this.triggeredOnceSpecials.Add(this.activeSpecialTriggerIndex);

            if (completedTrigger is not null && completedTrigger.IsLoop && this.IsTriggerSatisfied(completedTrigger))
            {
                this.activeSequenceSetupIndex = 0;
                this.ApplyCurrentSetupStep(resetRhythm: true);
                return;
            }

            this.BeginNormalSequence();
            this.TryStartSpecialSequence();
            return;
        }

        this.activeSequenceSetupIndex = 0;
        this.ApplyCurrentSetupStep(resetRhythm: true);
    }

    // ----------------------------
    // 現在のセットアップ段階を現在の状態へ反映する。
    // ----------------------------
    private void ApplyCurrentSetupStep(bool resetRhythm)
    {
        BhfResolvedSetupStep? step = this.GetActiveSetupStep();
        if (step is null)
            return;

        this.activeRuntimeSetupId = this.GetCurrentSetupId();
        if (this.TryBeginCenteringBeforeStepStart(step, resetRhythm))
            return;

        this.StartCurrentSetupStep(step, resetRhythm);
    }

    // ----------------------------
    // 現在のセットアップ段階を開始する。
    // ----------------------------
    private void StartCurrentSetupStep(BhfResolvedSetupStep step, bool resetRhythm)
    {
        this.isCenteringBeforeStepStart = false;
        this.pendingStepResetRhythm = false;
        this.activeStepElapsedSec = 0d;
        this.currentSpawnGeneration++;
        this.ApplyMovementBehavior(step.Movement);
        this.ApplyBlueBehavior(step.Blue, resetRhythm);
        this.ApplyRedBehavior(step.Red);
        this.ApplyWaveBehavior(step.Wave);
        this.TryStartEncounterMusic();
    }

    // ----------------------------
    // 段階開始前に魚を中央へ寄せる演出を始められるか試す。
    // ----------------------------
    private bool TryBeginCenteringBeforeStepStart(BhfResolvedSetupStep step, bool resetRhythm)
    {
        if (this.state != BulletHellFishingMenuState.Playing)
            return false;

        string movementBehaviorId = step.Movement?.BehaviorId ?? string.Empty;
        bool shouldCenterBeforeStart = string.Equals(movementBehaviorId, "none", StringComparison.OrdinalIgnoreCase);
        if (!shouldCenterBeforeStart)
            return false;

        Rectangle playAreaRect = this.GetPlayAreaRect();
        Rectangle fishBandRect = new(playAreaRect.X + 30, playAreaRect.Y + 36, playAreaRect.Width - 60, 170);
        this.EnsureFishMovementInitialized(fishBandRect);

        float centerX = FishMovementCommon.GetCenterX(fishBandRect);
        if (MathF.Abs(this.fishCenterX - centerX) <= 1f)
            return false;

        this.isCenteringBeforeStepStart = true;
        this.pendingStepResetRhythm = resetRhythm;
        this.activeStepElapsedSec = 0d;
        this.movementBehaviorElapsedSec = 0d;
        this.movementStateElapsedSec = 0d;
        this.movementAuxiliaryValue = 0f;
        return true;
    }

    // ----------------------------
    // 移動挙動を現在の状態へ反映する。
    // ----------------------------
    private void ApplyMovementBehavior(BhfMovementBehaviorReference movement)
    {
        this.currentMovementBehaviorId = string.IsNullOrWhiteSpace(movement.BehaviorId) ? "patrol" : movement.BehaviorId;
        this.currentMovementBehaviorResolver = BhfMovementBehaviorResolverRegistry.Resolve(this.currentMovementBehaviorId);
        this.currentMovementArgs = movement.Args ?? new BhfMovementBehaviorArgs();
        this.currentFishMoveSpeedPxPerSecond = this.currentMovementArgs.Speed ?? this.resolvedConfig.InitialFishMoveSpeedPxPerSecond;
        this.movementBehaviorElapsedSec = 0d;
        this.movementStateElapsedSec = 0d;
        this.movementAuxiliaryValue = 0f;
    }

    // ----------------------------
    // コイン挙動を現在の状態へ反映する。
    // ----------------------------
    private void ApplyBlueBehavior(BhfBlueBehaviorReference blue, bool resetRhythm)
    {
        string nextBehaviorId = string.IsNullOrWhiteSpace(blue.BehaviorId) ? "down" : blue.BehaviorId;
        BhfBlueBehaviorArgs nextArgs = CloneBlueBehaviorArgs(blue.Args);

        this.currentBlueBehaviorResolver = BhfBlueBehaviorResolverRegistry.Resolve(nextBehaviorId);
        BhfResolvedEncounterConfiguration tempResolved = new();
        this.currentBlueBehaviorResolver.ApplyInitial(tempResolved, nextArgs);

        this.currentBlueBehaviorId = nextBehaviorId;
        this.currentBlueArgs = nextArgs;
        this.currentBlueEnabled = tempResolved.InitialBlueEnabled;
        this.currentBlueSpawnRule = tempResolved.InitialBlueSpawnRule;
        this.currentBlueLandingRangeRatioMin = tempResolved.InitialBlueLandingRangeRatioMin;
        this.currentBlueLandingRangeRatioMax = tempResolved.InitialBlueLandingRangeRatioMax;
        this.currentBlueMinHitGapFromRedMs = tempResolved.InitialBlueMinHitGapFromRedMs;
        this.currentBlueMotionPool = BhfBehaviorMotionCommon.CloneMotionPool(tempResolved.InitialBlueMotionPool);

        BhfBeatGridDivision division = ParseBeatDivision(tempResolved.InitialBeatDivision);
        float bpm = this.GetEncounterFixedBpm();
        if (resetRhythm)
            this.beatGridClock.Configure(bpm, division);
        else
            this.beatGridClock.SetRhythm(bpm, division, preserveStepPhase: false);

        this.currentBeatPattern = this.currentBlueBehaviorResolver.BuildBeatPattern(division);
        this.spawnedOrbHitSteps.Clear();
        this.scheduledRedOrbs.Clear();
    }

    // ----------------------------
    // 遭遇固定BPMを取得する。
    // ----------------------------
    private float GetEncounterFixedBpm()
    {
        if (this.resolvedConfig.InitialBpm > 0f)
            return MathF.Max(1f, this.resolvedConfig.InitialBpm);

        if (this.beatGridClock.Bpm > 0f)
            return MathF.Max(1f, this.beatGridClock.Bpm);

        return PreviewBeatGridBpm;
    }

    // ----------------------------
    // 弾挙動を現在の状態へ反映する。
    // ----------------------------
    private void ApplyRedBehavior(BhfRedBehaviorReference red)
    {
        string nextBehaviorId = string.IsNullOrWhiteSpace(red.BehaviorId) ? "shotgun" : red.BehaviorId;
        BhfRedBehaviorArgs nextArgs = CloneRedBehaviorArgs(red.Args);
        bool behaviorChanged = !string.Equals(this.currentRedBehaviorId, nextBehaviorId, StringComparison.OrdinalIgnoreCase) || !AreEquivalentRedArgs(this.currentRedArgs, nextArgs);

        this.currentRedBehaviorResolver = BhfRedBehaviorResolverRegistry.Resolve(nextBehaviorId);
        BhfResolvedEncounterConfiguration tempResolved = new();
        this.currentRedBehaviorResolver.ApplyInitial(tempResolved, nextArgs);

        this.currentRedBehaviorId = nextBehaviorId;
        this.currentRedEnabled = tempResolved.InitialRedEnabled;
        this.currentRedSpawnCount = tempResolved.InitialRedSpawnCount;
        this.currentRedMinHitGapFromBlueMs = tempResolved.InitialRedMinHitGapFromBlueMs;
        this.currentRedMinHitGapFromRedMs = tempResolved.InitialRedMinHitGapFromRedMs;
        this.currentRedArgs = nextArgs;
        this.currentRedMotionPool = BhfBehaviorMotionCommon.CloneMotionPool(tempResolved.InitialRedMotionPool);
        this.currentRedUsesCannonPreSpawnLead = string.Equals(nextBehaviorId, "cannon", StringComparison.OrdinalIgnoreCase);
        this.currentRedUsesGatePreSpawnLead = string.Equals(nextBehaviorId, "gate", StringComparison.OrdinalIgnoreCase);

        if (behaviorChanged)
            this.redBehaviorElapsedMs = 0d;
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
    // 挙動引数の複製を作る。
    // ----------------------------
    private static BhfWaveBehaviorArgs CloneWaveBehaviorArgs(BhfWaveBehaviorArgs args)
    {
        return new BhfWaveBehaviorArgs
        {
            Speed = args.Speed,
            BehaviorSpeed = args.BehaviorSpeed,
            MaxActiveCount = args.MaxActiveCount,
        };
    }

    // ----------------------------
    // 弾挙動の引数が同じ内容かを判定する。
    // ----------------------------
    private static bool AreEquivalentRedArgs(BhfRedBehaviorArgs left, BhfRedBehaviorArgs right)
    {
        return left.Density == right.Density
            && left.OrbSpeed == right.OrbSpeed
            && left.BehaviorSpeed == right.BehaviorSpeed
            && string.Equals(left.Aim, right.Aim, System.StringComparison.OrdinalIgnoreCase)
            && left.Direction == right.Direction
            && left.CenterAngle == right.CenterAngle
            && left.StartAngle == right.StartAngle
            && left.EndAngle == right.EndAngle
            && left.Rate == right.Rate
            && left.FireDelay == right.FireDelay
            && left.InitialSpeed == right.InitialSpeed
            && left.Acceleration == right.Acceleration
            && left.HomingEnabled == right.HomingEnabled
            && left.HomingStrength == right.HomingStrength
            && left.HomingDuration == right.HomingDuration
            && left.HomingStartDelay == right.HomingStartDelay
            && left.HomingIgnoreRadius == right.HomingIgnoreRadius
            && left.HomingSpeedControl == right.HomingSpeedControl
            && left.AlternateSweep == right.AlternateSweep
            && left.PhaseOffset == right.PhaseOffset;
    }

    // ----------------------------
    // 挙動を現在の状態へ反映する。
    // ----------------------------
    private void ApplyWaveBehavior(BhfWaveBehaviorReference wave)
    {
        string nextBehaviorId = string.IsNullOrWhiteSpace(wave.BehaviorId) ? "both" : wave.BehaviorId;
        BhfWaveBehaviorArgs nextArgs = CloneWaveBehaviorArgs(wave.Args);

        this.currentWaveBehaviorResolver = BhfWaveBehaviorResolverRegistry.Resolve(nextBehaviorId);
        BhfResolvedEncounterConfiguration tempResolved = new();
        this.currentWaveBehaviorResolver.ApplyInitial(tempResolved, nextArgs);

        this.currentWaveBehaviorId = nextBehaviorId;
        this.currentWaveEnabled = tempResolved.InitialWaveEnabled;
        this.currentWaveSpawnIntervalMs = tempResolved.InitialWaveSpawnIntervalMs;
        this.currentWaveMaxActiveCount = tempResolved.InitialWaveMaxActiveCount;
        this.currentWaveSpeedPxPerSecond = tempResolved.InitialWaveSpeedPxPerSecond;
        this.currentWaveWidth = tempResolved.InitialWaveWidth;
        this.currentWaveHeight = tempResolved.InitialWaveHeight;
        this.currentWaveSpawnSide = tempResolved.InitialWaveSpawnSide;
        this.ResetWaveSpawnTimer();
    }

    // ----------------------------
    // 現在の魚移動挙動 resolver を取得する。
    // ----------------------------
    private IBhfMovementBehaviorResolver GetCurrentMovementBehaviorResolver()
    {
        return this.currentMovementBehaviorResolver;
    }

    // ----------------------------
    // 現在のコイン挙動 resolver を取得する。
    // ----------------------------
    private IBhfBlueBehaviorResolver GetCurrentBlueBehaviorResolver()
    {
        return this.currentBlueBehaviorResolver;
    }

    // ----------------------------
    // 現在の弾挙動 resolver を取得する。
    // ----------------------------
    private IBhfRedBehaviorResolver GetCurrentRedBehaviorResolver()
    {
        return this.currentRedBehaviorResolver;
    }

    // ----------------------------
    // 現在の鳥挙動 resolver を取得する。
    // ----------------------------
    private IBhfWaveBehaviorResolver GetCurrentWaveBehaviorResolver()
    {
        return this.currentWaveBehaviorResolver;
    }

    // ----------------------------
    // 現在進行中のセットアップ列を取得する。
    // ----------------------------
    private List<string> GetCurrentSequence()
    {
        if (this.specialSequenceActive)
            return this.GetActiveSpecialTrigger()?.SetupIds ?? this.resolvedConfig.NormalSetupIds;

        return this.resolvedConfig.NormalSetupIds;
    }

    // ----------------------------
    // 現在のセットアップIDを取得する。
    // ----------------------------
    private string? GetCurrentSetupId()
    {
        List<string> sequence = this.GetCurrentSequence();
        if (sequence.Count == 0)
            return null;

        if (this.activeSequenceSetupIndex < 0 || this.activeSequenceSetupIndex >= sequence.Count)
            return null;

        return sequence[this.activeSequenceSetupIndex];
    }

    // ----------------------------
    // 現在有効なセットアップ段階を取得する。
    // ----------------------------
    private BhfResolvedSetupStep? GetActiveSetupStep()
    {
        string? setupId = this.GetCurrentSetupId();
        if (string.IsNullOrWhiteSpace(setupId) || !this.resolvedConfig.SetupsById.TryGetValue(setupId, out BhfResolvedSetupDefinition? setup))
            return null;

        if (this.activeSetupStepIndex < 0 || this.activeSetupStepIndex >= setup.Steps.Count)
            return null;

        return setup.Steps[this.activeSetupStepIndex];
    }

    // ----------------------------
    // 現在有効な特殊発動条件を取得する。
    // ----------------------------
    private BhfResolvedSpecialTrigger? GetActiveSpecialTrigger()
    {
        if (!this.specialSequenceActive)
            return null;

        if (this.activeSpecialTriggerIndex < 0 || this.activeSpecialTriggerIndex >= this.resolvedConfig.SpecialTriggers.Count)
            return null;

        return this.resolvedConfig.SpecialTriggers[this.activeSpecialTriggerIndex];
    }

    // ----------------------------
    // 挙動を更新する。
    // ----------------------------
    private void UpdateFishMovementBehavior(TimeSpan elapsedTime, Rectangle fishBandRect)
    {
        this.EnsureFishMovementInitialized(fishBandRect);
        if (this.isCenteringBeforeStepStart)
        {
            this.UpdateFishCenteringBeforeStepStart(elapsedTime, fishBandRect);
            return;
        }

        BhfMovementUpdateContext context = new()
        {
            FishBandRect = fishBandRect,
            FishCenterX = this.fishCenterX,
            FishMoveDirection = this.fishMoveDirection,
            FishMoveSpeedPxPerSecond = this.GetFishMoveSpeedPxPerSecond(),
            Args = this.currentMovementArgs,
            ElapsedSec = this.movementBehaviorElapsedSec + System.Math.Max(0d, elapsedTime.TotalSeconds),
            StateElapsedSec = this.movementStateElapsedSec,
            AuxiliaryValue = this.movementAuxiliaryValue,
            DeltaSeconds = (float)elapsedTime.TotalSeconds,
        };

        this.GetCurrentMovementBehaviorResolver().Update(context);
        this.fishCenterX = context.FishCenterX;
        this.fishMoveDirection = context.FishMoveDirection;
        this.movementBehaviorElapsedSec = context.ElapsedSec;
        this.movementStateElapsedSec = context.StateElapsedSec;
        this.movementAuxiliaryValue = context.AuxiliaryValue;
    }

    // ----------------------------
    // 段階開始前の魚中央寄せ演出を更新する。
    // ----------------------------
    private void UpdateFishCenteringBeforeStepStart(TimeSpan elapsedTime, Rectangle fishBandRect)
    {
        float centerX = FishMovementCommon.GetCenterX(fishBandRect);
        float delta = centerX - this.fishCenterX;
        float maxMove = StepStartCenteringSpeedPxPerSecond * (float)Math.Max(0d, elapsedTime.TotalSeconds);

        if (MathF.Abs(delta) <= MathF.Max(1f, maxMove))
        {
            this.fishCenterX = centerX;
            this.fishMoveDirection = 0f;
            this.isCenteringBeforeStepStart = false;

            BhfResolvedSetupStep? step = this.GetActiveSetupStep();
            if (step is not null)
                this.StartCurrentSetupStep(step, this.pendingStepResetRhythm);

            return;
        }

        float direction = MathF.Sign(delta);
        this.fishCenterX += direction * maxMove;
        this.fishMoveDirection = direction;
    }
}
