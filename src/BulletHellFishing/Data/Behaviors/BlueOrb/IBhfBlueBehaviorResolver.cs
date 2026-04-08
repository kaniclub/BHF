// ----------------------------
// コイン挙動を解決するクラスの共通インターフェースを定義する。
// ----------------------------
using BulletHellFishing.Core;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal interface IBhfBlueBehaviorResolver
{
    string BehaviorId { get; }

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfBlueBehaviorArgs args);

    // ----------------------------
    // この挙動で使う拍ごとの出現パターンを組み立てる。
    // ----------------------------
    BhfOrbBeatPattern BuildBeatPattern(BhfBeatGridDivision division);

    // ----------------------------
    // 指定された出現条件から新しいオーブを生成する。
    // ----------------------------
    BhfFallingOrb CreateOrb(BhfBlueSpawnContext context);
}
