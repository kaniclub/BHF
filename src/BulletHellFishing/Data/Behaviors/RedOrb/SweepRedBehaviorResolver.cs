// ----------------------------
// 赤い弾が横方向へ掃くように流れる挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class SweepRedBehaviorResolver : IBhfRedBehaviorResolver
{
    public string BehaviorId => "sweep";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        float density = System.Math.Max(0.2f, RedOrbCommon.GetDensity(args, 1f));
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = true;
        resolved.InitialRedSpawnCount = 1;
        resolved.InitialRedMinHitGapFromBlueMs = RedOrbCommon.ScaleGapMs(80, density);
        resolved.InitialRedMinHitGapFromRedMs = RedOrbCommon.ScaleGapMs(54, density);
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("angle");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        float fireRate = System.Math.Max(0.2f, RedOrbCommon.GetDensity(context.Args, 1f));
        double cadenceMs = RedOrbCommon.CalculateCadenceMs(context.StepIntervalMs, 0.72d, 92d, fireRate);
        return RedOrbCommon.TrySchedulePeriodicFutureHit(context, cadenceMs, out scheduled);
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
        float range = MathHelper.Lerp(10f, 80f, MathHelper.Clamp(RedOrbCommon.GetBehaviorSpeedMultiplier(context.Args, 1f) / 10f, 0f, 1f));
        float rate = System.Math.Max(0.1f, RedOrbCommon.GetRateMultiplier(context.Args, 1f));
        int sweepStepCount = System.Math.Max(2, (int)System.MathF.Round(MathHelper.Lerp(12f, 3f, MathHelper.Clamp(rate / 10f, 0f, 1f))));
        float phase = GetPhase01(context, scheduled, sweepStepCount);
        if (RedOrbCommon.GetAlternateSweep(context.Args))
        {
            int shotIndex = GetShotIndex(context, scheduled);
            if (((shotIndex / sweepStepCount) & 1) == 1)
                phase = 1f - phase;
        }
        (float startDeg, float endDeg) = RedOrbCommon.ResolveSweepAngles(context, range);
        float angleDeg = RedOrbCommon.LerpAngleDeg(startDeg, endDeg, phase);
        Vector2 spawnPosition = new(context.FishCenterX, context.SpawnY);
        output.Add(RedOrbCommon.CreateDirectedOrb(context, spawnPosition, RedOrbCommon.CreateDirectionFromVerticalAngle(angleDeg), BhfOrbMotionType.Angled, scheduled.HitTimeMs));
    }

    // ----------------------------
    // 発射番号を取得する。
    // ----------------------------
    private static int GetShotIndex(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled)
    {
        float fireRate = System.Math.Max(0.2f, RedOrbCommon.GetDensity(context.Args, 1f));
        double cadenceMs = RedOrbCommon.CalculateCadenceMs(context.StepIntervalMs, 0.72d, 92d, fireRate);
        if (cadenceMs <= 0d)
            return 0;
        double hitBehaviorTimeMs = context.BehaviorElapsedMs + (scheduled.HitTimeMs - context.CurrentRhythmMs);
        return (int)System.Math.Max(0d, System.Math.Round(hitBehaviorTimeMs / cadenceMs));
    }

    // ----------------------------
    // 0〜1 の位相値を取得する。
    // ----------------------------
    private static float GetPhase01(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, int sweepStepCount)
    {
        if (sweepStepCount <= 0)
            return 0f;
        int shotIndex = GetShotIndex(context, scheduled);
        int wrappedIndex = shotIndex % (sweepStepCount + 1);
        return MathHelper.Clamp(wrappedIndex / (float)sweepStepCount, 0f, 1f);
    }
}
