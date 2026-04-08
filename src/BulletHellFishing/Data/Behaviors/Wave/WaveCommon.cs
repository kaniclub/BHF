// ----------------------------
// 鳥挙動で共通利用する出現位置や速度計算をまとめる。
// ----------------------------
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using BulletHellFishing.UI;
using StardewValley;

namespace BulletHellFishing.Data;

internal sealed class BhfWaveSpawnContext
{
    public Rectangle WaveLaneRect { get; init; }
    public float SpeedPxPerSecond { get; init; }
    public float Width { get; init; }
    public float Height { get; init; }
    public string SpawnSide { get; init; } = "both";
    public bool NextWaveSpawnsFromLeft { get; set; }
    public int SpawnGeneration { get; init; }
}

internal static class WaveCommon
{
    private const float DefaultBaseSpeed = 260f;
    private const float RandomSpeedMinMultiplier = 0.72f;
    private const float RandomSpeedMaxMultiplier = 1.28f;
    private const int MinimumSpawnIntervalMs = 250;
    private const int RandomSpawnIntervalMinMs = 900;
    private const int RandomSpawnIntervalMaxMs = 2200;

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static float ResolveConfiguredSpeed(float? speed)
    {
        if (!speed.HasValue || speed.Value <= 0f)
            return 0f;

        return Math.Max(20f, speed.Value);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static float ResolveSpawnSpeed(float configuredSpeed)
    {
        if (configuredSpeed <= 0f)
            return ResolveRandomizedSpeed(DefaultBaseSpeed);

        return Math.Max(20f, configuredSpeed);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static int ResolveSpawnIntervalMs(float? behaviorSpeed)
    {
        if (!behaviorSpeed.HasValue || behaviorSpeed.Value <= 0f)
            return 0;

        return Math.Max(MinimumSpawnIntervalMs, (int)MathF.Round(behaviorSpeed.Value * 1000f));
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static int ResolveMaxActiveCount(int? maxActiveCount)
    {
        return maxActiveCount.HasValue && maxActiveCount.Value > 0
            ? maxActiveCount.Value
            : int.MaxValue;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static int CreateNextSpawnDelayMs(int spawnIntervalMs)
    {
        if (spawnIntervalMs > 0)
            return Math.Max(MinimumSpawnIntervalMs, spawnIntervalMs);

        return Game1.random.Next(RandomSpawnIntervalMinMs, RandomSpawnIntervalMaxMs + 1);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static float ResolveRandomizedSpeed(float baseSpeed)
    {
        float multiplier = RandomSpeedMinMultiplier + ((RandomSpeedMaxMultiplier - RandomSpeedMinMultiplier) * Game1.random.NextSingle());
        return Math.Max(20f, baseSpeed * multiplier);
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfWaveObstacle CreateLeftWave(Rectangle waveLaneRect, float speed, float width, float height)
    {
        return CreateLinearWave(waveLaneRect, true, speed, width, height);
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfWaveObstacle CreateRightWave(Rectangle waveLaneRect, float speed, float width, float height)
    {
        return CreateLinearWave(waveLaneRect, false, speed, width, height);
    }

    // ----------------------------
    // 対象の一覧へ項目を追加する。
    // ----------------------------
    public static void AddBothWaves(Rectangle waveLaneRect, float leftSpeed, float rightSpeed, float width, float height, ICollection<BhfWaveObstacle> output)
    {
        output.Add(CreateLeftWave(waveLaneRect, leftSpeed, width, height));
        output.Add(CreateRightWave(waveLaneRect, rightSpeed, width, height));
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfWaveObstacle CreateLinearWave(Rectangle waveLaneRect, bool fromLeft, float speed, float width, float height)
    {
        float spawnX = fromLeft ? waveLaneRect.Left - (width * 0.5f) - 18f : waveLaneRect.Right + (width * 0.5f) + 18f;
        Vector2 spawnPosition = new(spawnX, waveLaneRect.Center.Y);
        return new BhfWaveObstacle(spawnPosition, width, height, Math.Max(20f, speed), movesRight: fromLeft);
    }

    // ----------------------------
    // sを更新する。
    // ----------------------------
    public static void UpdateWaves(IList<BhfWaveObstacle> activeWaves, float deltaSeconds, Rectangle waveLaneRect)
    {
        for (int i = activeWaves.Count - 1; i >= 0; i--)
        {
            BhfWaveObstacle wave = activeWaves[i];
            wave.Update(deltaSeconds);
            if (wave.IsOffscreen(waveLaneRect.Left, waveLaneRect.Right, 80f))
                activeWaves.RemoveAt(i);
        }
    }
}
