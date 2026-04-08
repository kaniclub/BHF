// ----------------------------
// 扇状に拡散する赤い弾の挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class ShotgunRedBehaviorResolver : IBhfRedBehaviorResolver
{
    public string BehaviorId => "shotgun";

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
        resolved.InitialRedMinHitGapFromRedMs = RedOrbCommon.ScaleGapMs(72, density);
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("shotgun");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        float rate = RedOrbCommon.GetRateMultiplier(context.Args, 1f);
        double cadenceMs = RedOrbCommon.CalculateCadenceMs(context.StepIntervalMs, 1.05d, 260d, rate <= 0f ? 1f : rate);
        return RedOrbCommon.TrySchedulePeriodicFutureHit(context, cadenceMs, out scheduled);
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
        int count = System.Math.Max(1, context.SpawnCount);
        float fanHalfAngle = MathHelper.Lerp(8f, 65f, MathHelper.Clamp(RedOrbCommon.GetBehaviorSpeedMultiplier(context.Args, 1f) / 10f, 0f, 1f));
        Vector2 spawnPosition = new(context.FishCenterX, context.SpawnY);
        for (int i = 0; i < count; i++)
        {
            float angleDeg = count <= 1 ? 0f : MathHelper.Lerp(-fanHalfAngle, fanHalfAngle, (float)i / (count - 1));
            if (RedOrbCommon.GetAimMode(context.Args) == "random")
                angleDeg = MathHelper.Lerp(-fanHalfAngle, fanHalfAngle, (float)StardewValley.Game1.random.NextDouble());

            Vector2 direction = RedOrbCommon.ResolveDownwardFanDirection(spawnPosition, context, angleDeg);
            output.Add(RedOrbCommon.CreateDirectedOrb(context, spawnPosition, direction, BhfOrbMotionType.Angled, scheduled.HitTimeMs));
        }
    }
}
