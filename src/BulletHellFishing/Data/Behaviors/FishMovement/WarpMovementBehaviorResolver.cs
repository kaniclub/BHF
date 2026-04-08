// ----------------------------
// 魚が一定条件で位置を飛び移る挙動を解決する。
// ----------------------------
using BulletHellFishing.Fishing;

namespace BulletHellFishing.Data;

internal sealed class WarpMovementBehaviorResolver : IBhfMovementBehaviorResolver
{
    public string BehaviorId => "warp";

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
        FishMovementCommon.ClampToBounds(context);
        float warpIntervalSec = FishMovementCommon.GetWarpIntervalSec(context.Args);
        context.FishMoveDirection = 0f;
        context.StateElapsedSec += context.DeltaSeconds;
        if (context.StateElapsedSec < warpIntervalSec)
            return;

        context.StateElapsedSec = 0d;
        context.FishCenterX = FishMovementCommon.SelectWarpX(context.FishBandRect);
    }
}
