// ----------------------------
// 一直線に伸びる赤い弾列を出す挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class RayRedBehaviorResolver : IBhfRedBehaviorResolver
{
    public string BehaviorId => "ray";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        float density = RedOrbCommon.GetDensity(args, 1f);
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = true;
        resolved.InitialRedSpawnCount = RedOrbCommon.ScaleCount(5, density);
        resolved.InitialRedMinHitGapFromBlueMs = RedOrbCommon.ScaleGapMs(100, density);
        resolved.InitialRedMinHitGapFromRedMs = RedOrbCommon.ScaleGapMs(56, density);
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("straight");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        float rate = System.Math.Max(0.1f, RedOrbCommon.GetRateMultiplier(context.Args, 1f));
        double cadenceMs = RedOrbCommon.CalculateCadenceMs(context.StepIntervalMs, 0.84d, 120d, rate);
        return RedOrbCommon.TrySchedulePeriodicFutureHit(context, cadenceMs, out scheduled);
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
        int count = System.Math.Max(1, context.SpawnCount);
        float accel = MathHelper.Lerp(0f, 2.6f, MathHelper.Clamp(RedOrbCommon.GetBehaviorSpeedMultiplier(context.Args, 1f) / 10f, 0f, 1f));
        double hitBehaviorTimeMs = context.BehaviorElapsedMs + (scheduled.HitTimeMs - context.CurrentRhythmMs);
        float speedScale = 1f + ((float)(hitBehaviorTimeMs / 1000d) * accel * 0.08f);
        BhfRedSpawnContext fasterContext = new()
        {
            CurrentRhythmMs = context.CurrentRhythmMs,
            BehaviorElapsedMs = context.BehaviorElapsedMs,
            StepIntervalMs = context.StepIntervalMs,
            SpawnY = context.SpawnY,
            HitY = context.HitY,
            PlayAreaRect = context.PlayAreaRect,
            PlayerBarTrackRect = context.PlayerBarTrackRect,
            PlayerTargetPosition = context.PlayerTargetPosition,
            FishCenterX = context.FishCenterX,
            OrbSpeedPxPerSecond = context.OrbSpeedPxPerSecond * speedScale,
            SpawnCount = context.SpawnCount,
            MotionPool = context.MotionPool,
            Args = context.Args,
            SpawnGeneration = context.SpawnGeneration,
        };
        float playableLeft = context.PlayerBarTrackRect.Left + 18f;
        float playableRight = context.PlayerBarTrackRect.Right - 18f;
        for (int i = 0; i < count; i++)
        {
            float x = count == 1
                ? (playableLeft + playableRight) * 0.5f
                : MathHelper.Lerp(playableLeft, playableRight, (float)i / (count - 1));
            Vector2 spawnPosition = new(x, context.PlayAreaRect.Top - 12f);
            Vector2 direction = Vector2.UnitY;
            output.Add(RedOrbCommon.CreateDirectedOrb(fasterContext, spawnPosition, direction, BhfOrbMotionType.Straight, scheduled.HitTimeMs));
        }
    }
}
