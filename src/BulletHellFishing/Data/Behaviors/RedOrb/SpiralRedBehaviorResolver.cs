// ----------------------------
// 渦巻き状に広がる赤い弾の挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class SpiralRedBehaviorResolver : IBhfRedBehaviorResolver
{
    public string BehaviorId => "spiral";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        float density = RedOrbCommon.GetDensity(args, 1f);
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = true;
        resolved.InitialRedSpawnCount = System.Math.Max(1, (int)System.MathF.Round(System.Math.Max(0.1f, density)));
        resolved.InitialRedMinHitGapFromBlueMs = RedOrbCommon.ScaleGapMs(110, density);
        resolved.InitialRedMinHitGapFromRedMs = RedOrbCommon.ScaleGapMs(66, density);
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("angle");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        return RedOrbCommon.TrySchedulePeriodicFutureHit(context, System.Math.Max(300d, context.StepIntervalMs * 1.05d), out scheduled);
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
        int burstPerAngle = System.Math.Max(1, context.SpawnCount);
        int angleCount = System.Math.Max(2, (int)System.MathF.Round(MathHelper.Lerp(2f, 16f, MathHelper.Clamp(RedOrbCommon.GetBehaviorSpeedMultiplier(context.Args, 1f) / 10f, 0f, 1f))));
        float rotationSpeed = MathHelper.Lerp(0f, 720f, MathHelper.Clamp(RedOrbCommon.GetRateMultiplier(context.Args, 1f) / 10f, 0f, 1f));
        double hitBehaviorTimeMs = context.BehaviorElapsedMs + (scheduled.HitTimeMs - context.CurrentRhythmMs);
        float baseRotationDeg = RedOrbCommon.GetPhaseOffsetDeg(context.Args) + ((float)(hitBehaviorTimeMs / 1000d) * rotationSpeed);
        Vector2 spawnPosition = new(context.FishCenterX, context.SpawnY);
        for (int angleIndex = 0; angleIndex < angleCount; angleIndex++)
        {
            float angleDeg = baseRotationDeg + ((360f / angleCount) * angleIndex);
            Vector2 direction = new(System.MathF.Cos(MathHelper.ToRadians(angleDeg)), System.MathF.Sin(MathHelper.ToRadians(angleDeg)));
            for (int burstIndex = 0; burstIndex < burstPerAngle; burstIndex++)
            {
                output.Add(RedOrbCommon.CreateDirectedOrb(context, spawnPosition, direction, BhfOrbMotionType.Angled, scheduled.HitTimeMs, holdDelayMs: burstIndex * 32f));
            }
        }
    }
}
