// ----------------------------
// 赤い弾挙動で共通利用する出現位置や速度計算をまとめる。
// ----------------------------
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.Core;
using BulletHellFishing.UI;
using StardewValley;

namespace BulletHellFishing.Data;

internal sealed class BhfRedScheduleContext
{
    public double StepIntervalMs { get; init; }
    public double CurrentRhythmMs { get; init; }
    public double BehaviorElapsedMs { get; init; }
    public double MinFutureStepOffset { get; init; }
    public double MaxFutureStepOffset { get; init; }
    public int MinGapMs { get; init; }
    public IReadOnlyList<BhfScheduledRedOrb> ScheduledRedOrbs { get; init; } = Array.Empty<BhfScheduledRedOrb>();
    public IReadOnlyList<BhfFallingOrb> ActiveOrbs { get; init; } = Array.Empty<BhfFallingOrb>();
    public IReadOnlyList<BhfWeightedMotionReference> MotionPool { get; init; } = Array.Empty<BhfWeightedMotionReference>();
    public BhfRedBehaviorArgs Args { get; init; } = new();
    public int SpawnGeneration { get; init; }
}

internal sealed class BhfRedSpawnContext
{
    public double CurrentRhythmMs { get; init; }
    public double BehaviorElapsedMs { get; init; }
    public double StepIntervalMs { get; init; }
    public float SpawnY { get; init; }
    public float HitY { get; init; }
    public Rectangle PlayAreaRect { get; init; }
    public Rectangle PlayerBarTrackRect { get; init; }
    public Vector2 PlayerTargetPosition { get; init; }
    public Vector2 PlayerJumpTargetPosition { get; init; }
    public float FishCenterX { get; init; }
    public float OrbSpeedPxPerSecond { get; init; }
    public int SpawnCount { get; init; }
    public IReadOnlyList<BhfWeightedMotionReference> MotionPool { get; init; } = Array.Empty<BhfWeightedMotionReference>();
    public BhfRedBehaviorArgs Args { get; init; } = new();
    public int SpawnGeneration { get; init; }
}

internal static class RedOrbCommon
{
    public const float DefaultDensity = 1f;
    public const float DefaultOrbSpeed = 1f;
    public const float DefaultBehaviorSpeed = 1f;
    public const float DefaultRate = 1f;

    // ----------------------------
    // 密度を取得する。
    // ----------------------------
    public static float GetDensity(BhfRedBehaviorArgs? args, float fallback = DefaultDensity)
    {
        return MathHelper.Clamp(args?.Density ?? fallback, 0f, 8f);
    }

    // ----------------------------
    // 落下物速度倍率を取得する。
    // ----------------------------
    public static float GetOrbSpeedMultiplier(BhfRedBehaviorArgs? args, float fallback = DefaultOrbSpeed)
    {
        return MathHelper.Clamp(args?.OrbSpeed ?? fallback, 0.1f, 8f);
    }

    // ----------------------------
    // 挙動速度倍率を取得する。
    // ----------------------------
    public static float GetBehaviorSpeedMultiplier(BhfRedBehaviorArgs? args, float fallback = DefaultBehaviorSpeed)
    {
        return MathHelper.Clamp(args?.BehaviorSpeed ?? fallback, 0f, 10f);
    }

    // ----------------------------
    // 発射頻度倍率を取得する。
    // ----------------------------
    public static float GetRateMultiplier(BhfRedBehaviorArgs? args, float fallback = DefaultRate)
    {
        return MathHelper.Clamp(args?.Rate ?? fallback, 0f, 10f);
    }

    // ----------------------------
    // 狙いモードを取得する。
    // ----------------------------
    public static string GetAimMode(BhfRedBehaviorArgs? args)
    {
        string? aim = args?.Aim?.Trim();
        if (string.Equals(aim, "player", StringComparison.OrdinalIgnoreCase))
            return "player";
        if (string.Equals(aim, "random", StringComparison.OrdinalIgnoreCase))
            return "random";
        if (string.Equals(aim, "direction", StringComparison.OrdinalIgnoreCase) || string.Equals(aim, "none", StringComparison.OrdinalIgnoreCase))
            return "direction";
        return "direction";
    }

    // ----------------------------
    // ホーミング有効を取得する。
    // ----------------------------
    public static bool GetHomingEnabled(BhfRedBehaviorArgs? args)
    {
        return args?.HomingEnabled ?? false;
    }

    // ----------------------------
    // ホーミング強度を取得する。
    // ----------------------------
    public static float GetHomingStrength(BhfRedBehaviorArgs? args)
    {
        return MathHelper.Clamp(args?.HomingStrength ?? 0f, 0f, 100f);
    }

    // ----------------------------
    // Homing持続時間倍率を取得する。
    // ----------------------------
    public static float GetHomingDurationPercent(BhfRedBehaviorArgs? args)
    {
        return MathHelper.Clamp(args?.HomingDuration ?? 0f, 0f, 100f);
    }

    // ----------------------------
    // 角度(度)を取得する。
    // ----------------------------
    public static float GetDirectionDeg(BhfRedBehaviorArgs? args)
    {
        float direction = args?.Direction ?? 0f;
        direction %= 360f;
        if (direction < 0f)
            direction += 360f;
        return direction;
    }

    // ----------------------------
    // 中心角度(度)を取得する。
    // ----------------------------
    public static float GetCenterAngleDeg(BhfRedBehaviorArgs? args)
    {
        return NormalizeAngleDeg(args?.CenterAngle ?? 0f);
    }

    // ----------------------------
    // 開始角度(度)を取得する。
    // ----------------------------
    public static float? GetStartAngleDeg(BhfRedBehaviorArgs? args)
    {
        return args is not null && args.StartAngle.HasValue ? NormalizeAngleDeg(args.StartAngle.Value) : null;
    }

    // ----------------------------
    // 終了角度(度)を取得する。
    // ----------------------------
    public static float? GetEndAngleDeg(BhfRedBehaviorArgs? args)
    {
        return args is not null && args.EndAngle.HasValue ? NormalizeAngleDeg(args.EndAngle.Value) : null;
    }

    // ----------------------------
    // 発射待ち時間(ms)を取得する。
    // ----------------------------
    public static float GetFireDelayMs(BhfRedBehaviorArgs? args)
    {
        return MathHelper.Clamp(args?.FireDelay ?? 0f, 0f, 4000f);
    }

    // ----------------------------
    // 初速倍率を取得する。
    // ----------------------------
    public static float GetInitialSpeedMultiplier(BhfRedBehaviorArgs? args)
    {
        return MathHelper.Clamp(args?.InitialSpeed ?? GetOrbSpeedMultiplier(args), 0f, 8f);
    }

    // ----------------------------
    // 加速度を取得する。
    // ----------------------------
    public static float GetAcceleration(BhfRedBehaviorArgs? args)
    {
        return MathHelper.Clamp(args?.Acceleration ?? 0f, 0f, 2000f);
    }

    // ----------------------------
    // ホーミング無視半径を取得する。
    // ----------------------------
    public static float GetHomingIgnoreRadius(BhfRedBehaviorArgs? args)
    {
        return MathHelper.Clamp(args?.HomingIgnoreRadius ?? 40f, 0f, 600f);
    }

    // ----------------------------
    // ホーミング速度制御を取得する。
    // ----------------------------
    public static float GetHomingSpeedControl(BhfRedBehaviorArgs? args)
    {
        return MathHelper.Clamp(args?.HomingSpeedControl ?? 0f, 0f, 100f);
    }

    // ----------------------------
    // Homing開始待ち時間倍率を取得する。
    // ----------------------------
    public static float GetHomingStartDelayPercent(BhfRedBehaviorArgs? args)
    {
        return MathHelper.Clamp(args?.HomingStartDelay ?? 0f, 0f, 100f);
    }

    // ----------------------------
    // 交互スイープを取得する。
    // ----------------------------
    public static bool GetAlternateSweep(BhfRedBehaviorArgs? args)
    {
        return args?.AlternateSweep ?? false;
    }

    // ----------------------------
    // 位相オフセット(度)を取得する。
    // ----------------------------
    public static float GetPhaseOffsetDeg(BhfRedBehaviorArgs? args)
    {
        return args?.PhaseOffset ?? 0f;
    }

    // ----------------------------
    // 倍率適用回数を行う。
    // ----------------------------
    public static int ScaleCount(int baseCount, float density, int minimum = 1)
    {
        return Math.Max(minimum, (int)MathF.Round(baseCount * Math.Max(0f, density)));
    }

    // ----------------------------
    // 倍率間隔msを行う。
    // ----------------------------
    public static int ScaleGapMs(int baseGapMs, float density, int minimum = 12)
    {
        return Math.Max(minimum, (int)Math.Round(baseGapMs / Math.Max(0.1f, Math.Max(0.05f, density))));
    }

    // ----------------------------
    // 必要な値を計算して返す。
    // ----------------------------
    public static double CalculateCadenceMs(double stepIntervalMs, double baseStepRatio, double baseMinMs, float rateMultiplier)
    {
        double baseCadenceMs = Math.Max(baseMinMs, stepIntervalMs * baseStepRatio);
        if (rateMultiplier <= 0f)
            return baseCadenceMs;

        return Math.Max(12d, baseCadenceMs / Math.Max(0.1f, rateMultiplier));
    }

    // ----------------------------
    // ランダムな将来命中予約を試み、成功した時だけ返す。
    // ----------------------------
    public static bool TryScheduleRandomFutureHit(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        scheduled = null!;
        if (context.StepIntervalMs <= 0d)
            return false;

        double minFutureMs = context.StepIntervalMs * context.MinFutureStepOffset;
        double maxFutureMs = context.StepIntervalMs * context.MaxFutureStepOffset;
        for (int attempt = 0; attempt < 12; attempt++)
        {
            double candidateHitTimeMs = context.CurrentRhythmMs + Game1.random.NextDouble() * (maxFutureMs - minFutureMs) + minFutureMs;
            if (IsHitTimeTooClose(candidateHitTimeMs, context.StepIntervalMs, context.MinGapMs, context.ScheduledRedOrbs, context.ActiveOrbs))
                continue;

            scheduled = new BhfScheduledRedOrb(candidateHitTimeMs, SelectMotion(context.MotionPool)) { SpawnGeneration = context.SpawnGeneration };
            return true;
        }

        return false;
    }

    // ----------------------------
    // 周期的な将来命中予約を試み、成功した時だけ返す。
    // ----------------------------
    public static bool TrySchedulePeriodicFutureHit(BhfRedScheduleContext context, double cadenceMs, out BhfScheduledRedOrb scheduled)
    {
        scheduled = null!;
        if (context.StepIntervalMs <= 0d)
            return false;

        double minLeadMs = Math.Max(context.StepIntervalMs * context.MinFutureStepOffset, cadenceMs);
        double candidateHitTimeMs = context.CurrentRhythmMs + minLeadMs;

        if (context.ScheduledRedOrbs.Count > 0)
        {
            double latestScheduledHitTimeMs = double.MinValue;
            foreach (BhfScheduledRedOrb existing in context.ScheduledRedOrbs)
                latestScheduledHitTimeMs = Math.Max(latestScheduledHitTimeMs, existing.HitTimeMs);
            candidateHitTimeMs = Math.Max(candidateHitTimeMs, latestScheduledHitTimeMs + cadenceMs);
        }

        if (context.ActiveOrbs.Count > 0)
        {
            double latestActiveHitTimeMs = double.MinValue;
            foreach (BhfFallingOrb orb in context.ActiveOrbs)
            {
                if (!orb.IsRed)
                    continue;
                latestActiveHitTimeMs = Math.Max(latestActiveHitTimeMs, orb.ScheduledHitTimeMs);
            }

            if (latestActiveHitTimeMs > double.MinValue)
            {
                double continuityWindowMs = Math.Max(1200d, context.StepIntervalMs * 12d);
                if ((latestActiveHitTimeMs >= context.CurrentRhythmMs) && ((latestActiveHitTimeMs - context.CurrentRhythmMs) <= continuityWindowMs))
                    candidateHitTimeMs = Math.Max(candidateHitTimeMs, latestActiveHitTimeMs + cadenceMs);
            }
        }

        for (int attempt = 0; attempt < 24; attempt++)
        {
            if (!IsHitTimeTooClose(candidateHitTimeMs, context.StepIntervalMs, context.MinGapMs, context.ScheduledRedOrbs, context.ActiveOrbs))
            {
                scheduled = new BhfScheduledRedOrb(candidateHitTimeMs, SelectMotion(context.MotionPool)) { SpawnGeneration = context.SpawnGeneration };
                return true;
            }

            candidateHitTimeMs += cadenceMs;
        }

        return false;
    }

    // ----------------------------
    // 命中時刻が近すぎるかどうかを判定する。
    // ----------------------------
    public static bool IsHitTimeTooClose(double candidateHitTimeMs, double stepIntervalMs, double minGapMs, IReadOnlyList<BhfScheduledRedOrb> scheduledRedOrbs, IReadOnlyList<BhfFallingOrb> activeOrbs)
    {
        if (stepIntervalMs > 0d)
        {
            long nearbyStep = (long)Math.Round(candidateHitTimeMs / stepIntervalMs);
            for (long step = nearbyStep - 3; step <= nearbyStep + 3; step++)
            {
                if (step < 0)
                    continue;

                double blueHitTimeMs = step * stepIntervalMs;
                if (Math.Abs(blueHitTimeMs - candidateHitTimeMs) < minGapMs)
                    return true;
            }
        }

        foreach (BhfScheduledRedOrb scheduled in scheduledRedOrbs)
        {
            if (Math.Abs(scheduled.HitTimeMs - candidateHitTimeMs) < minGapMs)
                return true;
        }

        foreach (BhfFallingOrb orb in activeOrbs)
        {
            if (!orb.IsRed)
                continue;

            if (Math.Abs(orb.ScheduledHitTimeMs - candidateHitTimeMs) < minGapMs)
                return true;
        }

        return false;
    }

    // ----------------------------
    // 軌道を選択する。
    // ----------------------------
    public static BhfOrbMotionType SelectMotion(IReadOnlyList<BhfWeightedMotionReference> motionPool)
    {
        BhfOrbMotionType? weighted = BhfBehaviorMotionCommon.TrySelectWeightedMotion(motionPool);
        if (weighted.HasValue)
            return weighted.Value;

        int roll = Game1.random.Next(4);
        return roll switch
        {
            0 => BhfOrbMotionType.Straight,
            1 => BhfOrbMotionType.Angled,
            2 => BhfOrbMotionType.Wavy,
            _ => BhfOrbMotionType.Curved,
        };
    }

    // ----------------------------
    // 着地点判定の矩形を取得する。
    // ----------------------------
    public static Rectangle GetLandingBoundsRect(Rectangle playerBarTrackRect)
    {
        return CollisionUtil.Inflate(playerBarTrackRect, 18, 0);
    }

    // ----------------------------
    // 必要な値を計算して返す。
    // ----------------------------
    public static float CalculateAngleDegFromPoints(float spawnX, float spawnY, float targetX, float targetY)
    {
        float dx = targetX - spawnX;
        float dy = targetY - spawnY;
        if (MathF.Abs(dx) < 0.0001f && MathF.Abs(dy) < 0.0001f)
            return 0f;

        return MathHelper.ToDegrees(MathF.Atan2(dx, MathF.Max(0.0001f, dy)));
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static Vector2 CreateDirectionFromVerticalAngle(float angleDeg)
    {
        float radians = MathHelper.ToRadians(angleDeg);
        return Vector2.Normalize(new Vector2(MathF.Sin(radians), MathF.Cos(radians)));
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static Vector2 CreateDirectionToTarget(Vector2 spawnPosition, Vector2 targetPosition)
    {
        Vector2 delta = targetPosition - spawnPosition;
        if (delta.LengthSquared() <= 0.000001f)
            return Vector2.UnitY;

        delta.Normalize();
        return delta;
    }

    // ----------------------------
    // 必要な値を計算して返す。
    // ----------------------------
    public static float CalculateTravelDistanceUntilExit(Vector2 spawnPosition, Vector2 direction, Rectangle playerBarTrackRect, float padding = 160f)
    {
        float left = playerBarTrackRect.Left - padding;
        float right = playerBarTrackRect.Right + padding;
        float top = playerBarTrackRect.Top - padding;
        float bottom = playerBarTrackRect.Bottom + padding;

        float bestDistance = 0f;

        if (direction.X < -0.0001f)
        {
            float distance = (left - spawnPosition.X) / direction.X;
            if (distance > 0f)
                bestDistance = bestDistance <= 0f ? distance : MathF.Min(bestDistance, distance);
        }
        else if (direction.X > 0.0001f)
        {
            float distance = (right - spawnPosition.X) / direction.X;
            if (distance > 0f)
                bestDistance = bestDistance <= 0f ? distance : MathF.Min(bestDistance, distance);
        }

        if (direction.Y < -0.0001f)
        {
            float distance = (top - spawnPosition.Y) / direction.Y;
            if (distance > 0f)
                bestDistance = bestDistance <= 0f ? distance : MathF.Min(bestDistance, distance);
        }
        else if (direction.Y > 0.0001f)
        {
            float distance = (bottom - spawnPosition.Y) / direction.Y;
            if (distance > 0f)
                bestDistance = bestDistance <= 0f ? distance : MathF.Min(bestDistance, distance);
        }

        return bestDistance > 0f ? bestDistance : 1200f;
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static Vector2 ResolvePlayerTarget(Vector2 spawnPosition, BhfRedSpawnContext context)
    {
        Rectangle bounds = GetLandingBoundsRect(context.PlayerBarTrackRect);
        float baseAngle = ResolveAimCenterAngleDeg(spawnPosition, context);
        Vector2 resolvedDirection = CreateDirectionFromVerticalAngle(baseAngle);
        float travelDistance = CalculateTravelDistanceUntilExit(spawnPosition, resolvedDirection, context.PlayerBarTrackRect);
        if (travelDistance <= 0f)
            return new Vector2(bounds.Center.X, context.PlayerTargetPosition.Y);

        return spawnPosition + (resolvedDirection * MathF.Min(travelDistance, MathF.Max(140f, context.PlayAreaRect.Height * 0.75f)));
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static Vector2 ResolveDownwardFanDirection(Vector2 spawnPosition, BhfRedSpawnContext context, float angleDeg)
    {
        return CreateDirectionFromVerticalAngle(ResolveAimCenterAngleDeg(spawnPosition, context) + angleDeg);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static float ResolveAimCenterAngleDeg(Vector2 spawnPosition, BhfRedSpawnContext context)
    {
        string aimMode = GetAimMode(context.Args);
        float offset = GetCenterAngleDeg(context.Args);
        if (string.Equals(aimMode, "player", StringComparison.OrdinalIgnoreCase))
        {
            Vector2 playerDirection = CreateDirectionToTarget(spawnPosition, context.PlayerTargetPosition);
            float baseAngle = MathHelper.ToDegrees(MathF.Atan2(playerDirection.X, playerDirection.Y));
            return NormalizeAngleDeg(baseAngle + offset);
        }

        if (string.Equals(aimMode, "random", StringComparison.OrdinalIgnoreCase))
        {
            float randomCenter = MathHelper.Lerp(-60f, 60f, (float)Game1.random.NextDouble());
            return NormalizeAngleDeg(randomCenter + offset);
        }

        return NormalizeAngleDeg(GetDirectionDeg(context.Args) + offset);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static (float StartDeg, float EndDeg) ResolveSweepAngles(BhfRedSpawnContext context, float fallbackHalfAngleDeg)
    {
        float? explicitStart = GetStartAngleDeg(context.Args);
        float? explicitEnd = GetEndAngleDeg(context.Args);
        if (explicitStart.HasValue && explicitEnd.HasValue)
            return (explicitStart.Value, explicitEnd.Value);

        float center = ResolveAimCenterAngleDeg(new Vector2(context.FishCenterX, context.SpawnY), context);
        return (NormalizeAngleDeg(center - fallbackHalfAngleDeg), NormalizeAngleDeg(center + fallbackHalfAngleDeg));
    }

    // ----------------------------
    // 角度補間を行う。
    // ----------------------------
    public static float LerpAngleDeg(float startDeg, float endDeg, float t)
    {
        float start = MathHelper.ToRadians(startDeg);
        float end = MathHelper.ToRadians(endDeg);
        float delta = MathHelper.WrapAngle(end - start);
        return NormalizeAngleDeg(MathHelper.ToDegrees(start + (delta * MathHelper.Clamp(t, 0f, 1f))));
    }

    // ----------------------------
    // 角度(度)の表記ゆれや未指定値を補正する。
    // ----------------------------
    public static float NormalizeAngleDeg(float value)
    {
        value %= 360f;
        if (value < 0f)
            value += 360f;
        return value;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfFallingOrb CreateDirectedOrb(
        BhfRedSpawnContext context,
        Vector2 spawnPosition,
        Vector2 direction,
        BhfOrbMotionType motionType,
        double scheduledHitTimeMs,
        float waveAmplitudePx = 0f,
        float waveCyclesPerSecond = 1f,
        float holdDelayMs = 0f,
        float? visibleAfterDelayMs = null,
        Vector2? localOffset = null,
        float rotationSpeedDegPerSecond = 0f,
        bool preserveFormation = false,
        Vector2? homingOriginPosition = null,
        bool? homingEnabledOverride = null,
        float? homingStrengthOverride = null,
        float? homingDurationOverride = null,
        float constantTurnRateDegPerSecond = 0f,
        bool enableWallBounce = false,
        int wallBounceCount = 0,
        bool drawTelegraph = false,
        bool hideWhileHolding = false,
        Vector2? telegraphStartPosition = null,
        Vector2? telegraphEndPosition = null,
        bool telegraphUseCircle = false,
        Vector2? telegraphCircleCenter = null,
        float telegraphCircleRadiusPx = 0f,
        int telegraphBlinkCount = 3,
        bool splitEnabled = false,
        float splitDistancePx = 0f,
        int splitChildCount = 0,
        float splitSpreadDeg = 0f,
        float splitChildSpeedFactor = 1f,
        float? wavePhaseOffsetDegOverride = null,
        float? rotationPhaseOffsetDegOverride = null)
    {
        Vector2 normalizedDirection = direction.LengthSquared() <= 0.000001f ? Vector2.UnitY : Vector2.Normalize(direction);
        Vector2 resolvedHomingOriginPosition = homingOriginPosition ?? spawnPosition;
        float referenceDistance = Vector2.Distance(resolvedHomingOriginPosition, context.PlayerTargetPosition);
        float maxSpeed = context.OrbSpeedPxPerSecond * GetOrbSpeedMultiplier(context.Args);
        float initialSpeed = context.OrbSpeedPxPerSecond * GetInitialSpeedMultiplier(context.Args);
        float totalHoldDelayMs = Math.Max(0f, holdDelayMs + GetFireDelayMs(context.Args));
        float totalVisibleAfterDelayMs = visibleAfterDelayMs.HasValue
            ? MathHelper.Clamp(visibleAfterDelayMs.Value + GetFireDelayMs(context.Args), 0f, totalHoldDelayMs)
            : (hideWhileHolding ? totalHoldDelayMs : 0f);
        BhfOrbDynamicConfig config = new()
        {
            InitialDirection = normalizedDirection,
            MaxSpeedPxPerSecond = maxSpeed,
            InitialSpeedPxPerSecond = Math.Min(initialSpeed, maxSpeed),
            AccelerationPxPerSecondSquared = GetAcceleration(context.Args),
            HoldDelayMs = totalHoldDelayMs,
            VisibleAfterDelayMs = totalVisibleAfterDelayMs,
            WaveAmplitudePx = Math.Max(0f, waveAmplitudePx),
            WaveCyclesPerSecond = Math.Max(0f, waveCyclesPerSecond),
            WavePhaseOffsetDeg = wavePhaseOffsetDegOverride ?? GetPhaseOffsetDeg(context.Args),
            HomingEnabled = homingEnabledOverride ?? GetHomingEnabled(context.Args),
            HomingStrength = homingStrengthOverride ?? GetHomingStrength(context.Args),
            HomingDurationPercent = homingDurationOverride ?? GetHomingDurationPercent(context.Args),
            HomingReferenceDistancePx = Math.Max(1f, referenceDistance),
            HomingOriginPosition = resolvedHomingOriginPosition,
            HomingStartDelayDistancePx = Math.Max(0f, referenceDistance * (GetHomingStartDelayPercent(context.Args) / 100f)),
            HomingIgnoreRadiusPx = GetHomingIgnoreRadius(context.Args),
            HomingSpeedControl = GetHomingSpeedControl(context.Args),
            LocalOffset = localOffset ?? Vector2.Zero,
            RotationSpeedDegPerSecond = rotationSpeedDegPerSecond,
            RotationPhaseOffsetDeg = rotationPhaseOffsetDegOverride ?? GetPhaseOffsetDeg(context.Args),
            PreserveFormation = preserveFormation,
            ConstantTurnRateDegPerSecond = constantTurnRateDegPerSecond,
            EnableWallBounce = enableWallBounce,
            RemainingWallBounceCount = wallBounceCount,
            DrawTelegraph = drawTelegraph,
            HideWhileHolding = hideWhileHolding,
            TelegraphStartPosition = telegraphStartPosition ?? spawnPosition,
            TelegraphEndPosition = telegraphEndPosition ?? (spawnPosition + (normalizedDirection * CalculateTravelDistanceUntilExit(spawnPosition, normalizedDirection, context.PlayerBarTrackRect))),
            TelegraphUseCircle = telegraphUseCircle,
            TelegraphCircleCenter = telegraphCircleCenter ?? spawnPosition,
            TelegraphCircleRadiusPx = Math.Max(0f, telegraphCircleRadiusPx),
            TelegraphBlinkCount = Math.Max(0, telegraphBlinkCount),
            SplitEnabled = splitEnabled,
            SplitDistancePx = splitDistancePx,
            SplitChildCount = splitChildCount,
            SplitSpreadDeg = splitSpreadDeg,
            SplitChildSpeedFactor = splitChildSpeedFactor,
        };

        return new BhfFallingOrb(spawnPosition, BhfOrbKind.Red, motionType, scheduledHitTimeMs, config)
        {
            SpawnGeneration = context.SpawnGeneration,
        };
    }

    // ----------------------------
    // 中央基準オフセットを取得する。
    // ----------------------------
    public static float GetCenteredOffset(int index, int count)
    {
        if (count <= 1)
            return 0f;

        return index - ((count - 1) * 0.5f);
    }
}
