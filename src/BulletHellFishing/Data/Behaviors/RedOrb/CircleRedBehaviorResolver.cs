// ----------------------------
// 赤い弾が円状に広がる挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class CircleRedBehaviorResolver : IBhfRedBehaviorResolver
{
    public string BehaviorId => "circle";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        float density = RedOrbCommon.GetDensity(args, 1f);
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = true;
        resolved.InitialRedSpawnCount = RedOrbCommon.ScaleCount(8, density);
        resolved.InitialRedMinHitGapFromBlueMs = RedOrbCommon.ScaleGapMs(140, density);
        resolved.InitialRedMinHitGapFromRedMs = RedOrbCommon.ScaleGapMs(76, density);
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("ring");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        double cadenceMs = System.Math.Max(520d, context.StepIntervalMs * 1.65d);
        return RedOrbCommon.TrySchedulePeriodicFutureHit(context, cadenceMs, out scheduled);
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
        int bulletsPerCircle = System.Math.Max(3, context.SpawnCount);
        int circleCount = System.Math.Max(1, (int)System.MathF.Round(System.Math.Max(0f, RedOrbCommon.GetRateMultiplier(context.Args, 1f))));
        float sequentialSpeed = RedOrbCommon.GetBehaviorSpeedMultiplier(context.Args, 0f);
        float delayStepMs = sequentialSpeed <= 0f ? 0f : MathHelper.Lerp(180f, 16f, MathHelper.Clamp(sequentialSpeed / 10f, 0f, 1f));
        float phaseOffsetRad = MathHelper.ToRadians(RedOrbCommon.GetPhaseOffsetDeg(context.Args));
        Vector2 center = new(context.FishCenterX, context.SpawnY);
        for (int circleIndex = 0; circleIndex < circleCount; circleIndex++)
        {
            float radius = 26f + (circleIndex * 18f);
            float circleAngleOffset = (MathHelper.TwoPi / (bulletsPerCircle * circleCount)) * circleIndex;
            for (int i = 0; i < bulletsPerCircle; i++)
            {
                float angle = phaseOffsetRad + circleAngleOffset + ((MathHelper.TwoPi / bulletsPerCircle) * i);
                Vector2 localOffset = new(System.MathF.Cos(angle) * radius, System.MathF.Sin(angle) * radius);
                Vector2 spawnPosition = center + localOffset;
                Vector2 direction = RedOrbCommon.CreateDirectionToTarget(center, spawnPosition);
                output.Add(RedOrbCommon.CreateDirectedOrb(context, spawnPosition, direction, BhfOrbMotionType.Angled, scheduled.HitTimeMs, holdDelayMs: delayStepMs * i, homingOriginPosition: center));
            }
        }
    }
}
