// ----------------------------
// 赤い弾を一定方向へ連続発射する挙動を解決する。
// ----------------------------
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class CannonRedBehaviorResolver : IBhfRedBehaviorResolver
{
    private const float CascadeDurationMs = 500f;
    private const float MinCadenceMs = 420f;
    private const float MaxCadenceMs = 2200f;
    private const float MinTelegraphDelayMs = 120f;
    private const float DefaultTelegraphDelayMs = 650f;
    private const float MaxTelegraphDelayMs = 2000f;

    public string BehaviorId => "cannon";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        float density = RedOrbCommon.GetDensity(args, 1f);
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = true;
        resolved.InitialRedSpawnCount = System.Math.Max(1, RedOrbCommon.ScaleCount(10, density));
        resolved.InitialRedMinHitGapFromBlueMs = RedOrbCommon.ScaleGapMs(150, density);
        resolved.InitialRedMinHitGapFromRedMs = RedOrbCommon.ScaleGapMs(90, density);
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("straight");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        double cadenceMs = GetCadenceMs(context.Args, context.StepIntervalMs);
        return RedOrbCommon.TrySchedulePeriodicFutureHit(context, cadenceMs, out scheduled);
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
        float radius = GetCircleRadiusPx(context.Args);
        Vector2 center = ResolveCannonCenter(context, radius);
        float telegraphDelayMs = GetTelegraphDelayMs(context.Args);
        float spacing = GetOrbSpacingPx(context.Args);
        List<Vector2> localOffsets = CreateFilledCircleOffsets(radius, spacing);
        if (localOffsets.Count == 0)
            return;

        float minY = float.MaxValue;
        float maxY = float.MinValue;
        foreach (Vector2 localOffset in localOffsets)
        {
            minY = System.MathF.Min(minY, localOffset.Y);
            maxY = System.MathF.Max(maxY, localOffset.Y);
        }

        float verticalRange = System.MathF.Max(1f, maxY - minY);
        bool telegraphAssigned = false;
        foreach (Vector2 localOffset in localOffsets)
        {
            float normalizedRow = 1f - ((localOffset.Y - minY) / verticalRange);
            float rowDelayMs = normalizedRow * CascadeDurationMs;
            bool drawTelegraph = !telegraphAssigned;
            output.Add(RedOrbCommon.CreateDirectedOrb(
                context,
                center,
                Vector2.UnitY,
                BhfOrbMotionType.Straight,
                scheduled.HitTimeMs,
                holdDelayMs: telegraphDelayMs + rowDelayMs,
                visibleAfterDelayMs: telegraphDelayMs,
                localOffset: localOffset,
                drawTelegraph: drawTelegraph,
                hideWhileHolding: true,
                telegraphUseCircle: drawTelegraph,
                telegraphCircleCenter: center,
                telegraphCircleRadiusPx: radius,
                telegraphBlinkCount: 3));
            telegraphAssigned = true;
        }
    }

    // ----------------------------
    // 事前出現リード時間(ms)を取得する。
    // ----------------------------
    public static float GetPreSpawnLeadMs(BhfRedBehaviorArgs args)
    {
        return GetTelegraphDelayMs(args);
    }

    // ----------------------------
    // 発射間隔(ms)を取得する。
    // ----------------------------
    private static double GetCadenceMs(BhfRedBehaviorArgs args, double stepIntervalMs)
    {
        float rate = RedOrbCommon.GetRateMultiplier(args, 1f);
        float cadenceMs = MathHelper.Lerp(MaxCadenceMs, MinCadenceMs, MathHelper.Clamp(rate / 10f, 0f, 1f));
        return Math.Max(Math.Max(MinCadenceMs, cadenceMs), stepIntervalMs * 0.5d);
    }

    // ----------------------------
    // 予告待ち時間(ms)を取得する。
    // ----------------------------
    private static float GetTelegraphDelayMs(BhfRedBehaviorArgs args)
    {
        float rawDelay = args.FireDelay ?? DefaultTelegraphDelayMs;
        return MathHelper.Clamp(rawDelay, MinTelegraphDelayMs, MaxTelegraphDelayMs);
    }

    // ----------------------------
    // 円半径(px)を取得する。
    // ----------------------------
    private static float GetCircleRadiusPx(BhfRedBehaviorArgs args)
    {
        float size = RedOrbCommon.GetBehaviorSpeedMultiplier(args, 1f);
        return MathHelper.Lerp(36f, 132f, MathHelper.Clamp(size / 10f, 0f, 1f));
    }

    // ----------------------------
    // 落下物の間隔(px)を取得する。
    // ----------------------------
    private static float GetOrbSpacingPx(BhfRedBehaviorArgs args)
    {
        float density = RedOrbCommon.GetDensity(args, 1f);
        return MathHelper.Lerp(28f, 14f, MathHelper.Clamp(density / 8f, 0f, 1f));
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static Vector2 ResolveCannonCenter(BhfRedSpawnContext context, float radius)
    {
        float targetY = context.PlayerTargetPosition.Y;
        float x = ResolveTargetX(context, targetY);
        Rectangle bounds = context.PlayerBarTrackRect;
        float minX = bounds.Left + Math.Max(0f, radius);
        float maxX = bounds.Right - Math.Max(0f, radius);
        if (maxX < minX)
        {
            minX = bounds.Left;
            maxX = bounds.Right;
        }

        x = MathHelper.Clamp(x, minX, maxX);
        return new Vector2(x, targetY);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static float ResolveTargetX(BhfRedSpawnContext context, float targetY)
    {
        string aimMode = RedOrbCommon.GetAimMode(context.Args);
        if (string.Equals(aimMode, "player", StringComparison.OrdinalIgnoreCase))
            return context.PlayerTargetPosition.X;

        Rectangle bounds = context.PlayerBarTrackRect;
        if (string.Equals(aimMode, "random", StringComparison.OrdinalIgnoreCase))
            return MathHelper.Lerp(bounds.Left, bounds.Right, (float)StardewValley.Game1.random.NextDouble());

        float directionDeg = RedOrbCommon.GetDirectionDeg(context.Args);
        float radians = MathHelper.ToRadians(directionDeg);
        float verticalDistance = Math.Max(0f, targetY - context.SpawnY);
        float horizontalOffset = (float)Math.Tan(radians) * verticalDistance;
        if (float.IsNaN(horizontalOffset) || float.IsInfinity(horizontalOffset))
            horizontalOffset = 0f;

        return context.FishCenterX + horizontalOffset;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static List<Vector2> CreateFilledCircleOffsets(float radius, float spacing)
    {
        List<Vector2> result = new();
        if (radius <= 1f || spacing <= 1f)
            return result;

        for (float y = -radius; y <= radius; y += spacing)
        {
            float horizontal = System.MathF.Sqrt(System.MathF.Max(0f, (radius * radius) - (y * y)));
            for (float x = -horizontal; x <= horizontal; x += spacing)
            {
                result.Add(new Vector2(x, y));
            }
        }

        if (result.Count == 0)
            result.Add(Vector2.Zero);

        return result;
    }
}
