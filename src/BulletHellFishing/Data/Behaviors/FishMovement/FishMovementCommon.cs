// ----------------------------
// 魚の移動挙動で共通利用する座標計算や補助処理をまとめる。
// ----------------------------
using System;
using Microsoft.Xna.Framework;
using StardewValley;

namespace BulletHellFishing.Data;

internal sealed class BhfMovementUpdateContext
{
    public Rectangle FishBandRect { get; init; }
    public float FishCenterX { get; set; }
    public float FishMoveDirection { get; set; }
    public float FishMoveSpeedPxPerSecond { get; init; }
    public BhfMovementBehaviorArgs Args { get; init; } = new();
    public double ElapsedSec { get; set; }
    public double StateElapsedSec { get; set; }
    public float AuxiliaryValue { get; set; }
    public float DeltaSeconds { get; init; }
}

internal static class FishMovementCommon
{
    private const int FishBandHorizontalPadding = 46;

    // ----------------------------
    // 矩形矩形を取得する。
    // ----------------------------
    public static Rectangle GetBoundsRect(Rectangle fishBandRect)
    {
        return new Rectangle(
            fishBandRect.X + FishBandHorizontalPadding,
            fishBandRect.Y + 26,
            fishBandRect.Width - (FishBandHorizontalPadding * 2),
            fishBandRect.Height - 52);
    }

    // ----------------------------
    // 中心Xを取得する。
    // ----------------------------
    public static float GetCenterX(Rectangle fishBandRect)
    {
        Rectangle bounds = GetBoundsRect(fishBandRect);
        return (bounds.Left + bounds.Right) * 0.5f;
    }

    // ----------------------------
    // 値が範囲外に出ないよう補正する。
    // ----------------------------
    public static void ClampToBounds(BhfMovementUpdateContext context)
    {
        Rectangle bounds = GetBoundsRect(context.FishBandRect);
        context.FishCenterX = Math.Clamp(context.FishCenterX, bounds.Left, bounds.Right);
    }

    // ----------------------------
    // 巡回初期化済みが使える状態になるよう準備する。
    // ----------------------------
    public static void EnsurePatrolInitialized(BhfMovementUpdateContext context)
    {
        ClampToBounds(context);
        context.FishMoveDirection = ResolvePatrolDirection(context.FishBandRect, context.FishCenterX, context.FishMoveDirection);
    }

    // ----------------------------
    // 左端付近かどうかを判定する。
    // ----------------------------
    public static bool IsNearLeftEdge(Rectangle fishBandRect, float currentX)
    {
        Rectangle bounds = GetBoundsRect(fishBandRect);
        return currentX <= bounds.Left + 1f;
    }

    // ----------------------------
    // 右端付近かどうかを判定する。
    // ----------------------------
    public static bool IsNearRightEdge(Rectangle fishBandRect, float currentX)
    {
        Rectangle bounds = GetBoundsRect(fishBandRect);
        return currentX >= bounds.Right - 1f;
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static float ResolvePatrolDirection(Rectangle fishBandRect, float currentX, float currentDirection)
    {
        Rectangle bounds = GetBoundsRect(fishBandRect);
        if (currentX <= bounds.Left + 1f)
            return 1f;

        if (currentX >= bounds.Right - 1f)
            return -1f;

        if (Math.Abs(currentDirection) < 0.01f)
            return 1f;

        return currentDirection < 0f ? -1f : 1f;
    }

    // ----------------------------
    // 値が範囲外に出ないよう補正する。
    // ----------------------------
    public static float ClampInsideBounds(Rectangle fishBandRect, float currentX)
    {
        Rectangle bounds = GetBoundsRect(fishBandRect);
        return Math.Clamp(currentX, bounds.Left + 1f, bounds.Right - 1f);
    }

    // ----------------------------
    // 移動と端反転を行う。
    // ----------------------------
    public static void MoveAndBounce(BhfMovementUpdateContext context)
    {
        Rectangle bounds = GetBoundsRect(context.FishBandRect);
        float minX = bounds.Left + 1f;
        float maxX = bounds.Right - 1f;

        float direction = context.FishMoveDirection;
        if (Math.Abs(direction) < 0.01f)
            direction = ResolvePatrolDirection(context.FishBandRect, context.FishCenterX, direction);

        float nextX = context.FishCenterX + (direction * context.FishMoveSpeedPxPerSecond * context.DeltaSeconds);
        if (nextX > maxX)
        {
            float overshoot = nextX - maxX;
            nextX = maxX - overshoot;
            direction = -1f;
        }
        else if (nextX < minX)
        {
            float overshoot = minX - nextX;
            nextX = minX + overshoot;
            direction = 1f;
        }

        context.FishCenterX = Math.Clamp(nextX, minX, maxX);
        context.FishMoveDirection = direction < 0f ? -1f : 1f;
    }

    // ----------------------------
    // 挙動速度を取得する。
    // ----------------------------
    public static float GetBehaviorSpeed(BhfMovementBehaviorArgs args)
    {
        return Math.Clamp(args.BehaviorSpeed ?? 1f, 0.2f, 4f);
    }

    // ----------------------------
    // ランダム判断間隔(秒)を取得する。
    // ----------------------------
    public static float GetRandomDecisionIntervalSec(BhfMovementBehaviorArgs args)
    {
        return Math.Clamp(0.85f / GetBehaviorSpeed(args), 0.14f, 2.4f);
    }

    // ----------------------------
    // ワープ間隔(秒)を取得する。
    // ----------------------------
    public static float GetWarpIntervalSec(BhfMovementBehaviorArgs args)
    {
        return Math.Clamp(1.45f / GetBehaviorSpeed(args), 0.18f, 3.2f);
    }

    // ----------------------------
    // 停止間隔(秒)を取得する。
    // ----------------------------
    public static float GetPauseIntervalSec(BhfMovementBehaviorArgs args)
    {
        return Math.Clamp(1.55f / GetBehaviorSpeed(args), 0.25f, 3.4f);
    }

    // ----------------------------
    // 停止時間(秒)を取得する。
    // ----------------------------
    public static float GetPauseDurationSec(BhfMovementBehaviorArgs args)
    {
        return Math.Clamp(0.28f / MathF.Sqrt(GetBehaviorSpeed(args)), 0.12f, 0.45f);
    }

    // ----------------------------
    // ワープ先X座標を選択する。
    // ----------------------------
    public static float SelectWarpX(Rectangle fishBandRect)
    {
        Rectangle bounds = GetBoundsRect(fishBandRect);
        float ratio = Game1.random.Next(14, 87) / 100f;
        return MathHelper.Lerp(bounds.Left, bounds.Right, ratio);
    }

    // ----------------------------
    // ランダム方向選択を行う。
    // ----------------------------
    public static float ChooseRandomDirection(Rectangle fishBandRect, float currentX)
    {
        Rectangle bounds = GetBoundsRect(fishBandRect);
        bool nearLeft = currentX <= bounds.Left + 18f;
        bool nearRight = currentX >= bounds.Right - 18f;

        if (nearLeft)
            return Game1.random.NextDouble() < 0.75 ? 1f : 0f;

        if (nearRight)
            return Game1.random.NextDouble() < 0.75 ? -1f : 0f;

        int roll = Game1.random.Next(3);
        if (roll == 0)
            return -1f;
        if (roll == 1)
            return 1f;
        return 0f;
    }
}
