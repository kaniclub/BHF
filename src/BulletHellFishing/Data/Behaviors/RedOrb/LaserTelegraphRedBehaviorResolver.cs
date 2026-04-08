// ----------------------------
// 予告線のあとに赤い弾を走らせる挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class LaserTelegraphRedBehaviorResolver : IBhfRedBehaviorResolver
{
    public string BehaviorId => "laser_telegraph";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        float density = RedOrbCommon.GetDensity(args, 1f);
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = true;
        resolved.InitialRedSpawnCount = System.Math.Max(1, RedOrbCommon.ScaleCount(2, density));
        resolved.InitialRedMinHitGapFromBlueMs = RedOrbCommon.ScaleGapMs(160, density);
        resolved.InitialRedMinHitGapFromRedMs = RedOrbCommon.ScaleGapMs(90, density);
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("angle");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        float rate = RedOrbCommon.GetRateMultiplier(context.Args, 1f);
        double cadenceMs = RedOrbCommon.CalculateCadenceMs(context.StepIntervalMs, 1.5d, 340d, rate <= 0f ? 1f : rate);
        return RedOrbCommon.TrySchedulePeriodicFutureHit(context, cadenceMs, out scheduled);
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
        int beamCount = System.Math.Max(1, context.SpawnCount);
        float spread = MathHelper.Lerp(0f, 54f, MathHelper.Clamp(RedOrbCommon.GetBehaviorSpeedMultiplier(context.Args, 1f) / 10f, 0f, 1f));
        float telegraphDelay = MathHelper.Lerp(650f, 120f, MathHelper.Clamp(RedOrbCommon.GetRateMultiplier(context.Args, 1f) / 10f, 0f, 1f));
        Vector2 center = new(context.FishCenterX, context.SpawnY);
        for (int beamIndex = 0; beamIndex < beamCount; beamIndex++)
        {
            float beamAngle = beamCount <= 1 ? 0f : MathHelper.Lerp(-spread, spread, beamIndex / (float)(beamCount - 1));
            Vector2 direction = RedOrbCommon.ResolveDownwardFanDirection(center, context, beamAngle);
            float travelDistance = RedOrbCommon.CalculateTravelDistanceUntilExit(center, direction, context.PlayerBarTrackRect);
            Vector2 lineEnd = center + (direction * travelDistance);
            int orbCount = System.Math.Max(5, (int)System.MathF.Round(travelDistance / 42f));
            for (int i = 0; i < orbCount; i++)
            {
                Vector2 localOffset = -direction * (i * 28f);
                output.Add(RedOrbCommon.CreateDirectedOrb(context, center, direction, BhfOrbMotionType.Angled, scheduled.HitTimeMs, holdDelayMs: telegraphDelay, localOffset: localOffset, drawTelegraph: i == 0, hideWhileHolding: true, telegraphStartPosition: center, telegraphEndPosition: lineEnd));
            }
        }
    }
}
