// ----------------------------
// 赤い弾が曲線軌道で流れる挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class CurveShotRedBehaviorResolver : IBhfRedBehaviorResolver
{
    public string BehaviorId => "curve_shot";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        float density = RedOrbCommon.GetDensity(args, 1f);
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = true;
        resolved.InitialRedSpawnCount = RedOrbCommon.ScaleCount(2, density);
        resolved.InitialRedMinHitGapFromBlueMs = RedOrbCommon.ScaleGapMs(120, density);
        resolved.InitialRedMinHitGapFromRedMs = RedOrbCommon.ScaleGapMs(70, density);
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("curve");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        float rate = RedOrbCommon.GetRateMultiplier(context.Args, 1f);
        double cadenceMs = RedOrbCommon.CalculateCadenceMs(context.StepIntervalMs, 0.96d, 180d, rate <= 0f ? 1f : rate);
        return RedOrbCommon.TrySchedulePeriodicFutureHit(context, cadenceMs, out scheduled);
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
        int count = System.Math.Max(1, context.SpawnCount);
        Vector2 spawnPosition = new(context.FishCenterX, context.SpawnY);
        float curveRate = MathHelper.Lerp(20f, 240f, MathHelper.Clamp(RedOrbCommon.GetBehaviorSpeedMultiplier(context.Args, 1f) / 10f, 0f, 1f));
        for (int i = 0; i < count; i++)
        {
            float spread = count <= 1 ? 0f : MathHelper.Lerp(-10f, 10f, i / (float)(count - 1));
            Vector2 direction = RedOrbCommon.ResolveDownwardFanDirection(spawnPosition, context, spread);
            float sign = (((i + (int)System.MathF.Round(RedOrbCommon.GetPhaseOffsetDeg(context.Args) / 90f)) & 1) == 0) ? -1f : 1f;
            output.Add(RedOrbCommon.CreateDirectedOrb(context, spawnPosition, direction, BhfOrbMotionType.Angled, scheduled.HitTimeMs, constantTurnRateDegPerSecond: curveRate * sign));
        }
    }
}
