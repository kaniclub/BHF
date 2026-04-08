// ----------------------------
// 魚が往復移動の途中で停止を挟む挙動を解決する。
// ----------------------------
using System;
using Microsoft.Xna.Framework;
using BulletHellFishing.Fishing;

namespace BulletHellFishing.Data;

internal sealed class PatrolPauseMovementBehaviorResolver : IBhfMovementBehaviorResolver
{
    public string BehaviorId => "patrol_pause";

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
        float pauseIntervalSec = FishMovementCommon.GetPauseIntervalSec(context.Args);
        float pauseDurationSec = FishMovementCommon.GetPauseDurationSec(context.Args);

        if (Math.Abs(context.AuxiliaryValue) > 0.01f)
        {
            context.StateElapsedSec += context.DeltaSeconds;
            context.FishMoveDirection = 0f;
            if (context.StateElapsedSec >= pauseDurationSec)
            {
                context.FishMoveDirection = FishMovementCommon.ResolvePatrolDirection(context.FishBandRect, context.FishCenterX, context.AuxiliaryValue);
                context.AuxiliaryValue = 0f;
                context.StateElapsedSec = 0d;
            }

            return;
        }

        context.FishMoveDirection = FishMovementCommon.ResolvePatrolDirection(context.FishBandRect, context.FishCenterX, context.FishMoveDirection);
        FishMovementCommon.MoveAndBounce(context);
        context.StateElapsedSec += context.DeltaSeconds;
        if (context.StateElapsedSec >= pauseIntervalSec)
        {
            context.AuxiliaryValue = FishMovementCommon.ResolvePatrolDirection(context.FishBandRect, context.FishCenterX, context.FishMoveDirection);
            context.FishMoveDirection = 0f;
            context.StateElapsedSec = 0d;
        }
    }
}
