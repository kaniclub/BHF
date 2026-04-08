// ----------------------------
// 上下に隙間を持つゲート状の赤い弾を出す挙動を解決する。
// ----------------------------
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;
using StardewValley;

namespace BulletHellFishing.Data;

internal sealed class GateRedBehaviorResolver : IBhfRedBehaviorResolver
{
    private const float MinCadenceMs = 480f;
    private const float MaxCadenceMs = 2200f;
    private const float SpawnPaddingX = 42f;
    private const float GateOrbSpacingPx = 22f;
    private const float FixedMoveEpsilon = 0.01f;

    public string BehaviorId => "gate";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = true;
        resolved.InitialRedSpawnCount = 1;
        resolved.InitialRedMinHitGapFromBlueMs = 120;
        resolved.InitialRedMinHitGapFromRedMs = 140;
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
        float groundY = context.PlayerTargetPosition.Y;
        float jumpY = context.PlayerJumpTargetPosition.Y > 0f ? context.PlayerJumpTargetPosition.Y : groundY;
        float midY = (groundY + jumpY) * 0.5f;
        float laneDistance = MathF.Max(1f, MathF.Abs(groundY - jumpY));
        float gapHeight = GetGapHeightPx(context.Args, laneDistance);
        float spawnX = context.PlayAreaRect.Right + SpawnPaddingX;
        float motionSpeed = GetMotionSpeed(context.Args);

        GateMotionMode motionMode = motionSpeed <= FixedMoveEpsilon
            ? (Game1.random.NextDouble() < 0.5d ? GateMotionMode.FixedGround : GateMotionMode.FixedJump)
            : (GateMotionMode)Game1.random.Next(4);

        bool moving = motionMode is GateMotionMode.Up or GateMotionMode.Down or GateMotionMode.OscillateUpStart or GateMotionMode.OscillateDownStart;
        float centerY = motionMode switch
        {
            GateMotionMode.FixedGround => groundY,
            GateMotionMode.FixedJump => jumpY,
            _ => midY,
        };

        float amplitude = moving ? (laneDistance * 0.5f) : 0f;
        float cyclesPerSecond = moving ? GetWaveCyclesPerSecond(motionSpeed, laneDistance, motionMode) : 0f;
        float phaseOffsetDeg = motionMode switch
        {
            GateMotionMode.Up => -90f,
            GateMotionMode.OscillateUpStart => -90f,
            GateMotionMode.Down => 90f,
            GateMotionMode.OscillateDownStart => 90f,
            _ => 0f,
        };

        BhfOrbMotionType motionType = moving ? BhfOrbMotionType.Wavy : BhfOrbMotionType.Straight;
        Vector2 spawnCenter = new(spawnX, centerY);
        List<Vector2> offsets = CreateGateOffsets(context.PlayAreaRect, centerY, gapHeight, amplitude);
        foreach (Vector2 offset in offsets)
        {
            output.Add(RedOrbCommon.CreateDirectedOrb(
                context,
                spawnCenter,
                new Vector2(-1f, 0f),
                motionType,
                scheduled.HitTimeMs,
                waveAmplitudePx: amplitude,
                waveCyclesPerSecond: cyclesPerSecond,
                localOffset: offset,
                wavePhaseOffsetDegOverride: phaseOffsetDeg));
        }
    }

    // ----------------------------
    // 事前出現リード時間(ms)を取得する。
    // ----------------------------
    public static float GetPreSpawnLeadMs(BhfRedSpawnContext context)
    {
        float spawnX = context.PlayAreaRect.Right + SpawnPaddingX;
        float targetX = context.PlayerBarTrackRect.Center.X;
        float distancePx = MathF.Max(1f, spawnX - targetX);
        float speedPxPerSecond = MathF.Max(1f, context.OrbSpeedPxPerSecond * RedOrbCommon.GetOrbSpeedMultiplier(context.Args));
        return (distancePx / speedPxPerSecond) * 1000f;
    }

    // ----------------------------
    // 発射間隔(ms)を取得する。
    // ----------------------------
    private static double GetCadenceMs(BhfRedBehaviorArgs args, double stepIntervalMs)
    {
        float rate = RedOrbCommon.GetRateMultiplier(args, 1f);
        float cadenceMs = MathHelper.Lerp(MaxCadenceMs, MinCadenceMs, MathHelper.Clamp(rate / 10f, 0f, 1f));
        return Math.Max(cadenceMs, stepIntervalMs * 0.5d);
    }

    // ----------------------------
    // 隙間の高さ(px)を取得する。
    // ----------------------------
    private static float GetGapHeightPx(BhfRedBehaviorArgs args, float laneDistance)
    {
        float density = RedOrbCommon.GetDensity(args, 1f);
        float minGap = MathF.Max(26f, laneDistance * 0.75f);
        float maxGap = MathF.Max(minGap + 12f, laneDistance * 1.65f);
        return MathHelper.Lerp(maxGap, minGap, MathHelper.Clamp(density / 8f, 0f, 1f));
    }

    // ----------------------------
    // 軌道速度を取得する。
    // ----------------------------
    private static float GetMotionSpeed(BhfRedBehaviorArgs args)
    {
        return MathHelper.Lerp(0f, 240f, MathHelper.Clamp(RedOrbCommon.GetBehaviorSpeedMultiplier(args, 0f) / 10f, 0f, 1f));
    }

    // ----------------------------
    // 鳥障害物 毎秒往復回数を取得する。
    // ----------------------------
    private static float GetWaveCyclesPerSecond(float motionSpeed, float laneDistance, GateMotionMode mode)
    {
        float range = MathF.Max(1f, laneDistance);
        float baseCycles = MathHelper.Clamp(motionSpeed / (range * 2f), 0.08f, 0.8f);
        return mode is GateMotionMode.Up or GateMotionMode.Down
            ? MathF.Min(baseCycles, 0.28f)
            : baseCycles;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static List<Vector2> CreateGateOffsets(Rectangle playAreaRect, float centerY, float gapHeight, float verticalAmplitude)
    {
        List<Vector2> result = new();
        float halfGap = MathF.Max(8f, gapHeight * 0.5f);
        float padding = 48f + verticalAmplitude;
        float startY = playAreaRect.Top - padding;
        float endY = playAreaRect.Bottom + padding;
        for (float y = startY; y <= endY; y += GateOrbSpacingPx)
        {
            float localY = y - centerY;
            if (MathF.Abs(localY) <= halfGap)
                continue;

            result.Add(new Vector2(0f, localY));
        }

        if (result.Count == 0)
            result.Add(new Vector2(0f, -halfGap - 8f));

        return result;
    }

    private enum GateMotionMode
    {
        Up,
        Down,
        OscillateUpStart,
        OscillateDownStart,
        FixedGround,
        FixedJump,
    }
}
