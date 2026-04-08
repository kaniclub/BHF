// ----------------------------
// 赤い弾を出現させない挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class DisabledRedBehaviorResolver : IBhfRedBehaviorResolver
{
    public string BehaviorId => "none";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args)
    {
        resolved.InitialRedBehaviorId = this.BehaviorId;
        resolved.InitialRedEnabled = false;
        resolved.InitialRedSpawnCount = 0;
        resolved.InitialRedMinHitGapFromBlueMs = 140;
        resolved.InitialRedMinHitGapFromRedMs = 70;
        resolved.InitialRedMotionPool = BhfBehaviorResolutionCommon.CreateMotionPool("shotgun");
    }

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    public bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled)
    {
        scheduled = null!;
        return false;
    }

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output)
    {
    }
}
