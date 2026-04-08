// ----------------------------
// 必要な初期値を設定してBhf挙動Resolution共通処理を初期化する。
// ----------------------------
using System;
using System.Collections.Generic;
using System.Linq;
using BulletHellFishing.Fishing;

namespace BulletHellFishing.Data;

internal static class BhfBehaviorResolutionCommon
{
    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static float CreateDefaultFishSpeed(EncounterSnapshot snapshot)
    {
        return 170f + (snapshot.FishDifficulty * 2.1f);
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static List<BhfWeightedMotionReference> CreateMotionPool(string defaultMotionId)
    {
        return new List<BhfWeightedMotionReference>
        {
            new()
            {
                MotionId = defaultMotionId,
                Weight = 1,
            }
        };
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static List<BhfWeightedMotionReference> CreateMotionPool(List<BhfWeightedMotionReference>? explicitPool, string? explicitMotionId, string defaultMotionId)
    {
        if (explicitPool is not null && explicitPool.Count > 0)
        {
            return explicitPool.Select(p => new BhfWeightedMotionReference
            {
                MotionId = p.MotionId,
                Weight = p.Weight,
            }).ToList();
        }

        string effectiveId = string.IsNullOrWhiteSpace(explicitMotionId) ? defaultMotionId : explicitMotionId;
        return new List<BhfWeightedMotionReference>
        {
            new()
            {
                MotionId = effectiveId,
                Weight = 1,
            }
        };
    }
}
