// ----------------------------
// 鳥挙動を解決するクラスの共通インターフェースを定義する。
// ----------------------------
using System.Collections.Generic;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal interface IBhfWaveBehaviorResolver
{
    string BehaviorId { get; }

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfWaveBehaviorArgs args);

    // ----------------------------
    // 新しい対象を生成して一覧へ追加する。
    // ----------------------------
    void SpawnWave(BhfWaveSpawnContext context, ICollection<BhfWaveObstacle> output);
}
