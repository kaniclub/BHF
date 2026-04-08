// ----------------------------
// 魚がランダム方向へ移動する挙動を解決する。
// ----------------------------
using Microsoft.Xna.Framework;
using BulletHellFishing.Fishing;

namespace BulletHellFishing.Data;

internal sealed class RandomMovementBehaviorResolver : IBhfMovementBehaviorResolver
{
    public string BehaviorId => "random";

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
        float retargetSec = FishMovementCommon.GetRandomDecisionIntervalSec(context.Args);

        context.StateElapsedSec += context.DeltaSeconds;
        if (context.StateElapsedSec >= retargetSec || context.ElapsedSec <= context.DeltaSeconds)
        {
            context.StateElapsedSec = 0d;
            context.FishMoveDirection = FishMovementCommon.ChooseRandomDirection(context.FishBandRect, context.FishCenterX);
        }

        context.FishCenterX += context.FishMoveDirection * context.FishMoveSpeedPxPerSecond * context.DeltaSeconds;
        context.FishCenterX = FishMovementCommon.ClampInsideBounds(context.FishBandRect, context.FishCenterX);

        if (FishMovementCommon.IsNearLeftEdge(context.FishBandRect, context.FishCenterX)
            || FishMovementCommon.IsNearRightEdge(context.FishBandRect, context.FishCenterX))
        {
            context.FishMoveDirection = FishMovementCommon.ChooseRandomDirection(context.FishBandRect, context.FishCenterX);
        }
    }
}
