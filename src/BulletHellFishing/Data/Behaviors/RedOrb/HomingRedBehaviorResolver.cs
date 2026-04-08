// ----------------------------
// 赤い弾がプレイヤーを追尾する挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class HomingRedBehaviorResolver : IBhfRedBehaviorResolver
{
    public string BehaviorId => "homing";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        float density = RedOrbCommon.GetDensity(args, 1f);
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = true;
        resolved.InitialRedSpawnCount = RedOrbCommon.ScaleCount(4, density);
        resolved.InitialRedMinHitGapFromBlueMs = RedOrbCommon.ScaleGapMs(120, density);
        resolved.InitialRedMinHitGapFromRedMs = RedOrbCommon.ScaleGapMs(70, density);
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("angle");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        float rate = System.Math.Max(0.1f, RedOrbCommon.GetRateMultiplier(context.Args, 1f));
        double cadenceMs = RedOrbCommon.CalculateCadenceMs(context.StepIntervalMs, 1.0d, 220d, rate);
        return RedOrbCommon.TrySchedulePeriodicFutureHit(context, cadenceMs, out scheduled);
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
        int count = System.Math.Max(1, context.SpawnCount);
        float fanHalfAngle = MathHelper.Lerp(8f, 70f, MathHelper.Clamp(RedOrbCommon.GetBehaviorSpeedMultiplier(context.Args, 1f) / 10f, 0f, 1f));
        Vector2 spawnPosition = new(context.FishCenterX, context.SpawnY);
        float strength = System.MathF.Max(20f, RedOrbCommon.GetHomingStrength(context.Args));
        float duration = System.MathF.Max(25f, RedOrbCommon.GetHomingDurationPercent(context.Args));
        for (int i = 0; i < count; i++)
        {
            float angleDeg = count <= 1 ? 0f : MathHelper.Lerp(-fanHalfAngle, fanHalfAngle, (float)i / (count - 1));
            Vector2 direction = RedOrbCommon.CreateDirectionFromVerticalAngle(angleDeg);
            output.Add(RedOrbCommon.CreateDirectedOrb(context, spawnPosition, direction, BhfOrbMotionType.Angled, scheduled.HitTimeMs, homingEnabledOverride: true, homingStrengthOverride: strength, homingDurationOverride: duration));
        }
    }
}
