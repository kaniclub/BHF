// ----------------------------
// 各挙動で共通利用する移動計算をまとめる。
// ----------------------------
using System;
using System.Collections.Generic;
using BulletHellFishing.UI;
using StardewValley;

namespace BulletHellFishing.Data;

internal static class BhfBehaviorMotionCommon
{
    // ----------------------------
    // 軌道一覧の複製を作る。
    // ----------------------------
    public static List<BhfWeightedMotionReference> CloneMotionPool(IReadOnlyList<BhfWeightedMotionReference>? source)
    {
        List<BhfWeightedMotionReference> list = new();
        if (source is null)
            return list;

        foreach (BhfWeightedMotionReference item in source)
        {
            list.Add(new BhfWeightedMotionReference
            {
                MotionId = item.MotionId,
                Weight = item.Weight,
            });
        }

        return list;
    }

    // ----------------------------
    // 重み付き候補の中から使用する移動パターンを選ぶ。
    // ----------------------------
    public static BhfOrbMotionType? TrySelectWeightedMotion(IReadOnlyList<BhfWeightedMotionReference>? motionPool)
    {
        if (motionPool is null || motionPool.Count == 0)
            return null;

        int totalWeight = 0;
        foreach (BhfWeightedMotionReference reference in motionPool)
            totalWeight += Math.Max(0, reference.Weight);

        if (totalWeight <= 0)
            return null;

        int roll = Game1.random.Next(totalWeight);
        int cursor = 0;
        foreach (BhfWeightedMotionReference reference in motionPool)
        {
            int weight = Math.Max(0, reference.Weight);
            cursor += weight;
            if (roll >= cursor)
                continue;

            if (TryMapMotionIdToOrbMotionType(reference.MotionId, out BhfOrbMotionType mapped))
                return mapped;

            return null;
        }

        return null;
    }

    // ----------------------------
    // マップ軌道IDへ落下物軌道種類を試み、成功した時だけ返す。
    // ----------------------------
    public static bool TryMapMotionIdToOrbMotionType(string? motionId, out BhfOrbMotionType motionType)
    {
        motionType = BhfOrbMotionType.Straight;
        if (string.IsNullOrWhiteSpace(motionId))
            return false;

        string normalized = motionId.Trim().ToLowerInvariant();
        if (normalized.Contains("wave"))
        {
            motionType = BhfOrbMotionType.Wavy;
            return true;
        }

        if (normalized.Contains("curve"))
        {
            motionType = BhfOrbMotionType.Curved;
            return true;
        }

        if (normalized.Contains("angle") || normalized.Contains("aim") || normalized.Contains("fan") || normalized.Contains("shotgun"))
        {
            motionType = BhfOrbMotionType.Angled;
            return true;
        }

        if (normalized.Contains("straight"))
        {
            motionType = BhfOrbMotionType.Straight;
            return true;
        }

        return false;
    }
}
