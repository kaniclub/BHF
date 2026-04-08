// ----------------------------
// コイン挙動で共通利用する出現位置や速度計算をまとめる。
// ----------------------------
using System;
using Microsoft.Xna.Framework;
using BulletHellFishing.Core;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class BhfBlueSpawnContext
{
    public long AbsoluteHitStep { get; init; }
    public int SpawnGeneration { get; init; }
    public double HitTimeMs { get; init; }
    public float SpawnY { get; init; }
    public float HitY { get; init; }
    public Rectangle PlayerBarTrackRect { get; init; }
    public float PlayerBarCenterX { get; init; }
    public float FishCenterX { get; init; }
    public float OrbSpeedPxPerSecond { get; init; }
    public float BarMoveSpeedPxPerSecond { get; init; }
    public float BehaviorSpeed { get; init; } = 1f;
}

internal static class BlueOrbCommon
{
    public const float DefaultLandingRangeRatioMin = 0.24f;
    public const float DefaultLandingRangeRatioMax = 0.76f;

    // ----------------------------
    // 拍数の表記ゆれや未指定値を補正する。
    // ----------------------------
    public static int NormalizeBeatCount(int? beatCount)
    {
        return beatCount switch
        {
            <= 4 => 4,
            >= 16 => 16,
            _ => 8,
        };
    }

    // ----------------------------
    // 拍数を拍分割の列挙値へ変換する。
    // ----------------------------
    public static BhfBeatGridDivision BeatCountToDivision(int? beatCount)
    {
        return NormalizeBeatCount(beatCount) switch
        {
            4 => BhfBeatGridDivision.FourBeat,
            16 => BhfBeatGridDivision.SixteenthBeat,
            _ => BhfBeatGridDivision.EightBeat,
        };
    }

    // ----------------------------
    // 拍数を拍分割の表示文言へ変換する。
    // ----------------------------
    public static string BeatCountToDivisionLabel(int? beatCount)
    {
        return NormalizeBeatCount(beatCount) switch
        {
            4 => "4/4",
            16 => "16/16",
            _ => "8/8",
        };
    }

    // ----------------------------
    // 分割を行う。
    // ----------------------------
    public static int DivisionToBeatCount(BhfBeatGridDivision division)
    {
        return division switch
        {
            BhfBeatGridDivision.FourBeat => 4,
            BhfBeatGridDivision.SixteenthBeat => 16,
            _ => 8,
        };
    }

    // ----------------------------
    // 着地点判定の矩形を取得する。
    // ----------------------------
    public static Rectangle GetLandingBoundsRect(Rectangle playerBarTrackRect)
    {
        int left = playerBarTrackRect.X + (int)MathF.Round(playerBarTrackRect.Width * DefaultLandingRangeRatioMin);
        int right = playerBarTrackRect.X + (int)MathF.Round(playerBarTrackRect.Width * DefaultLandingRangeRatioMax);
        int width = Math.Max(16, right - left);
        return new Rectangle(left, playerBarTrackRect.Y, width, playerBarTrackRect.Height);
    }

    // ----------------------------
    // 値が範囲外に出ないよう補正する。
    // ----------------------------
    public static float ClampCatchableX(Rectangle playerBarTrackRect, float x)
    {
        Rectangle bounds = GetLandingBoundsRect(playerBarTrackRect);
        return MathHelper.Clamp(x, bounds.Left + 16f, bounds.Right - 16f);
    }

    // ----------------------------
    // ランダムな取得可能X座標を取得する。
    // ----------------------------
    public static float GetRandomCatchableX(Rectangle playerBarTrackRect)
    {
        Rectangle bounds = GetLandingBoundsRect(playerBarTrackRect);
        return StardewValley.Game1.random.Next(bounds.Left + 16, bounds.Right - 16);
    }

    // ----------------------------
    // 狙い付き取得可能X座標を取得する。
    // ----------------------------
    public static float GetAimedCatchableX(BhfBlueSpawnContext context)
    {
        return ClampCatchableX(context.PlayerBarTrackRect, context.PlayerBarCenterX);
    }

    // ----------------------------
    // 必要な初期値を設定して共通処理を初期化する。
    // ----------------------------
    public static (float MinX, float MaxX) GetReachableCatchableXRange(BhfBlueSpawnContext context)
    {
        Rectangle bounds = GetLandingBoundsRect(context.PlayerBarTrackRect);
        float minX = bounds.Left + 16f;
        float maxX = bounds.Right - 16f;

        float travelDurationMs = (float)BhfOrbTimingCalculator.GetTravelTimeMs(MathF.Max(0f, context.HitY - context.SpawnY), context.OrbSpeedPxPerSecond);
        float travelDurationSec = travelDurationMs / 1000f;
        float reachableDistance = MathF.Max(0f, context.BarMoveSpeedPxPerSecond * travelDurationSec);

        float reachableMin = ClampCatchableX(context.PlayerBarTrackRect, context.PlayerBarCenterX - reachableDistance);
        float reachableMax = ClampCatchableX(context.PlayerBarTrackRect, context.PlayerBarCenterX + reachableDistance);

        if (reachableMin > reachableMax)
            (reachableMin, reachableMax) = (reachableMax, reachableMin);

        return (MathF.Max(minX, reachableMin), MathF.Min(maxX, reachableMax));
    }

    // ----------------------------
    // 到達可能なランダム取得X座標を取得する。
    // ----------------------------
    public static float GetRandomReachableCatchableX(BhfBlueSpawnContext context)
    {
        (float minX, float maxX) = GetReachableCatchableXRange(context);
        if (maxX <= minX + 1f)
            return ClampCatchableX(context.PlayerBarTrackRect, context.PlayerBarCenterX);

        return minX + ((float)StardewValley.Game1.random.NextDouble() * (maxX - minX));
    }

    // ----------------------------
    // 鳥障害物 周期数を取得する。
    // ----------------------------
    public static float GetWaveCycles(float behaviorSpeed, float baseCycles)
    {
        float safe = MathF.Max(0.25f, behaviorSpeed);
        return baseCycles * safe;
    }

    // ----------------------------
    // 指定された出現条件から新しいオーブを生成する。
    // ----------------------------
    public static BhfFallingOrb CreateOrb(BhfBlueSpawnContext context, float spawnX, float targetX, BhfOrbMotionType motionType, float? waveCyclesOverride = null)
    {
        float travelDurationMs = (float)BhfOrbTimingCalculator.GetTravelTimeMs(MathF.Max(0f, context.HitY - context.SpawnY), context.OrbSpeedPxPerSecond);
        return new BhfFallingOrb(
            new Vector2(spawnX, context.SpawnY),
            new Vector2(targetX, context.HitY),
            travelDurationMs,
            BhfOrbKind.Blue,
            motionType,
            context.HitTimeMs,
            context.AbsoluteHitStep,
            waveCyclesOverride)
        {
            SpawnGeneration = context.SpawnGeneration,
        };
    }

    // ----------------------------
    // 必要なデータを組み立てる。
    // ----------------------------
    public static BhfOrbBeatPattern BuildFullPattern(int beatCount)
    {
        int count = NormalizeBeatCount(beatCount);
        bool[] spawn = new bool[count];
        Array.Fill(spawn, true);
        return BhfOrbBeatPattern.CreateCustom(spawn);
    }
}
