// ----------------------------
// コインがランダムな位置から落ちる挙動を解決する。
// ----------------------------
using BulletHellFishing.Core;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class RandomBlueBehaviorResolver : IBhfBlueBehaviorResolver
{
    public string BehaviorId => "random";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfBlueBehaviorArgs args)
    {
        int beatCount = BlueOrbCommon.NormalizeBeatCount(args.BeatCount);
        resolved.InitialBlueBehaviorId = this.BehaviorId;
        resolved.InitialBlueArgs = new BhfBlueBehaviorArgs { BehaviorSpeed = args.BehaviorSpeed ?? 1f, BeatCount = beatCount };
        resolved.InitialBlueEnabled = true;
        resolved.InitialBlueSpawnRule = "onePerBeat";
        resolved.InitialBeatDivision = BlueOrbCommon.BeatCountToDivisionLabel(beatCount);
        resolved.HasInitialBeatDivisionOverride = true;
        resolved.InitialBlueLandingRangeRatioMin = BlueOrbCommon.DefaultLandingRangeRatioMin;
        resolved.InitialBlueLandingRangeRatioMax = BlueOrbCommon.DefaultLandingRangeRatioMax;
        resolved.InitialBlueMinHitGapFromRedMs = 120;
        resolved.InitialBlueMotionPool = new();
    }

    // ----------------------------
    // この挙動で使う拍ごとの出現パターンを組み立てる。
    // ----------------------------
    public BhfOrbBeatPattern BuildBeatPattern(BhfBeatGridDivision division) => BlueOrbCommon.BuildFullPattern(BlueOrbCommon.DivisionToBeatCount(division));

    // ----------------------------
    // 指定された出現条件から新しいオーブを生成する。
    // ----------------------------
    public BhfFallingOrb CreateOrb(BhfBlueSpawnContext context)
    {
        float spawnX = context.FishCenterX;
        float targetX = BlueOrbCommon.GetRandomReachableCatchableX(context);
        BhfOrbMotionType motion = System.MathF.Abs(targetX - spawnX) <= 6f ? BhfOrbMotionType.Straight : BhfOrbMotionType.Angled;
        return BlueOrbCommon.CreateOrb(context, spawnX, targetX, motion);
    }
}
