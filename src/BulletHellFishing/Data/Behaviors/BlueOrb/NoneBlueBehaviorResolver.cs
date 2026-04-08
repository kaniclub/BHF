// ----------------------------
// コインを出現させない挙動を解決する。
// ----------------------------
using BulletHellFishing.Core;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class NoneBlueBehaviorResolver : IBhfBlueBehaviorResolver
{
    public string BehaviorId => "none";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfBlueBehaviorArgs args)
    {
        resolved.InitialBlueBehaviorId = this.BehaviorId;
        resolved.InitialBlueArgs = new BhfBlueBehaviorArgs { BehaviorSpeed = args.BehaviorSpeed ?? 1f };
        resolved.InitialBlueEnabled = false;
        resolved.InitialBlueSpawnRule = "none";
        resolved.InitialBpm = 90f;
        resolved.InitialBeatDivision = "8/8";
        resolved.InitialBlueLandingRangeRatioMin = BlueOrbCommon.DefaultLandingRangeRatioMin;
        resolved.InitialBlueLandingRangeRatioMax = BlueOrbCommon.DefaultLandingRangeRatioMax;
        resolved.InitialBlueMinHitGapFromRedMs = 120;
        resolved.InitialBlueMotionPool = new();
    }

    // ----------------------------
    // この挙動で使う拍ごとの出現パターンを組み立てる。
    // ----------------------------
    public BhfOrbBeatPattern BuildBeatPattern(BhfBeatGridDivision division)
    {
        bool[] spawn = new bool[division == BhfBeatGridDivision.SixteenthBeat ? 16 : 8];
        return BhfOrbBeatPattern.CreateCustom(spawn);
    }

    // ----------------------------
    // 指定された出現条件から新しいオーブを生成する。
    // ----------------------------
    public BhfFallingOrb CreateOrb(BhfBlueSpawnContext context)
    {
        throw new System.InvalidOperationException("None blue behavior does not create orbs.");
    }
}
