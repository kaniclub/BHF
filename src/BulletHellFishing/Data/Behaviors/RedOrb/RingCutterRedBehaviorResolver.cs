// ----------------------------
// 輪状の弾幕に切れ目を作る赤い弾挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class RingCutterRedBehaviorResolver : IBhfRedBehaviorResolver
{
    public string BehaviorId => "ring_cutter";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        float density = RedOrbCommon.GetDensity(args, 1f);
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = true;
        resolved.InitialRedSpawnCount = RedOrbCommon.ScaleCount(8, density);
        resolved.InitialRedMinHitGapFromBlueMs = RedOrbCommon.ScaleGapMs(150, density);
        resolved.InitialRedMinHitGapFromRedMs = RedOrbCommon.ScaleGapMs(80, density);
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("ring");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        return RedOrbCommon.TrySchedulePeriodicFutureHit(context, System.Math.Max(580d, context.StepIntervalMs * 1.8d), out scheduled);
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
        int count = System.Math.Max(3, context.SpawnCount);
        float rotationSpeed = MathHelper.Lerp(0f, 360f, MathHelper.Clamp(RedOrbCommon.GetBehaviorSpeedMultiplier(context.Args, 1f) / 10f, 0f, 1f));
        float ringRadius = 44f;
        float phaseOffsetRad = MathHelper.ToRadians(RedOrbCommon.GetPhaseOffsetDeg(context.Args));
        Vector2 center = new(context.FishCenterX, context.SpawnY);
        Vector2 direction = RedOrbCommon.CreateDirectionToTarget(center, RedOrbCommon.ResolvePlayerTarget(center, context));
        for (int i = 0; i < count; i++)
        {
            float angle = phaseOffsetRad + ((MathHelper.TwoPi / count) * i);
            Vector2 localOffset = new(System.MathF.Cos(angle) * ringRadius, System.MathF.Sin(angle) * ringRadius);
            output.Add(RedOrbCommon.CreateDirectedOrb(
                context,
                center,
                direction,
                BhfOrbMotionType.Angled,
                scheduled.HitTimeMs,
                holdDelayMs: 120f,
                localOffset: localOffset,
                rotationSpeedDegPerSecond: rotationSpeed,
                preserveFormation: true,
                homingOriginPosition: center));
        }
    }
}
