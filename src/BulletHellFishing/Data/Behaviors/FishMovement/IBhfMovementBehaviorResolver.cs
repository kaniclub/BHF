// ----------------------------
// 魚の移動挙動を解決するクラスの共通インターフェースを定義する。
// ----------------------------
using BulletHellFishing.Fishing;

namespace BulletHellFishing.Data;

internal interface IBhfMovementBehaviorResolver
{
    string BehaviorId { get; }

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfMovementBehaviorArgs args, EncounterSnapshot snapshot);

    // ----------------------------
    // 現在の状態を更新する。
    // ----------------------------
    void Update(BhfMovementUpdateContext context);
}
