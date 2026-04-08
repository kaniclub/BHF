// ----------------------------
// 魚が画面内を往復移動する挙動を解決する。
// ----------------------------
using BulletHellFishing.Fishing;

namespace BulletHellFishing.Data;

internal sealed class PatrolMovementBehaviorResolver : IBhfMovementBehaviorResolver
{
    public string BehaviorId => "patrol";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfMovementBehaviorArgs args, EncounterSnapshot snapshot)
    {
        resolved.InitialMovementBehaviorId = this.BehaviorId;
        resolved.InitialFishMoveSpeedPxPerSecond = args.Speed ?? BhfBehaviorResolutionCommon.CreateDefaultFishSpeed(snapshot);
    }

    // ----------------------------
    // 現在の状態を更新する。
    // ----------------------------
    public void Update(BhfMovementUpdateContext context)
    {
        FishMovementCommon.EnsurePatrolInitialized(context);
        FishMovementCommon.MoveAndBounce(context);
        context.StateElapsedSec += context.DeltaSeconds;
    }
}
