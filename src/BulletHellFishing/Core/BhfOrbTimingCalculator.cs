// ----------------------------
// 必要な初期値を設定してBhf落下物タイミング計算を初期化する。
// ----------------------------
using System;

namespace BulletHellFishing.Core;

internal static class BhfOrbTimingCalculator
{
    public const float BaseBpm = 90f;
    public const float BaseOrbSpeedPxPerSecond = 250f;

    // ----------------------------
    // 落下物の移動速度を取得する。
    // ----------------------------
    public static float GetOrbSpeedPxPerSecond(float bpm)
    {
        float safeBpm = MathF.Max(1f, bpm);
        return BaseOrbSpeedPxPerSecond * (safeBpm / BaseBpm);
    }

    // ----------------------------
    // 移動時間(ms)を取得する。
    // ----------------------------
    public static double GetTravelTimeMs(float travelDistancePx, float speedPxPerSecond)
    {
        float safeSpeed = MathF.Max(1f, speedPxPerSecond);
        float safeDistance = MathF.Max(0f, travelDistancePx);
        return (safeDistance / safeSpeed) * 1000d;
    }

    // ----------------------------
    // 拍に合わせて命中させるための出現先行時間(ms)を計算する。
    // ----------------------------
    public static double GetSpawnLeadTimeMsForHitTiming(float travelDistancePx, float bpm)
    {
        return GetTravelTimeMs(travelDistancePx, GetOrbSpeedPxPerSecond(bpm));
    }
}
