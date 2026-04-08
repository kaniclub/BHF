// ----------------------------
// 赤い弾の挙動を解決するクラスの共通インターフェースを定義する。
// ----------------------------
using System.Collections.Generic;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal interface IBhfRedBehaviorResolver
{
    string BehaviorId { get; }

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfRedBehaviorArgs args);

    // ----------------------------
    // 現在の設定から弾の出現予定を1件作れた場合に結果を返す。
    // ----------------------------
    bool TrySchedule(BhfRedScheduleContext context, out BhfScheduledRedOrb scheduled);

    // ----------------------------
    // スケジュール済みの内容をもとに赤い弾を生成して一覧へ追加する。
    // ----------------------------
    void SpawnOrbs(BhfRedSpawnContext context, BhfScheduledRedOrb scheduled, ICollection<BhfFallingOrb> output);
}
