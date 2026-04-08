// ----------------------------
// 必要な初期値を設定してBhf弾挙動解決オブジェクト 登録表を初期化する。
// ----------------------------
using System;
using System.Collections.Generic;

namespace BulletHellFishing.Data;

internal static class BhfRedBehaviorResolverRegistry
{
    private static readonly Dictionary<string, IBhfRedBehaviorResolver> Resolvers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["shotgun"] = new ShotgunRedBehaviorResolver(),
        ["straight"] = new StraightRedBehaviorResolver(),
        ["sweep"] = new SweepRedBehaviorResolver(),
        ["cross_sweep"] = new CrossSweepRedBehaviorResolver(),
        ["wave"] = new WaveRedBehaviorResolver(),
        ["ring_cutter"] = new RingCutterRedBehaviorResolver(),
        ["circle"] = new CircleRedBehaviorResolver(),
        ["ray"] = new RayRedBehaviorResolver(),
        ["spiral"] = new SpiralRedBehaviorResolver(),
        ["curve_shot"] = new CurveShotRedBehaviorResolver(),
        ["split"] = new SplitRedBehaviorResolver(),
        ["wall_bounce"] = new WallBounceRedBehaviorResolver(),
        ["laser_telegraph"] = new LaserTelegraphRedBehaviorResolver(),
        ["cannon"] = new CannonRedBehaviorResolver(),
        ["gate"] = new GateRedBehaviorResolver(),
        ["none"] = new DisabledRedBehaviorResolver(),
        ["disabled"] = new DisabledRedBehaviorResolver(),
    };

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static IBhfRedBehaviorResolver Resolve(string? behaviorId)
    {
        if (!string.IsNullOrWhiteSpace(behaviorId) && Resolvers.TryGetValue(behaviorId, out IBhfRedBehaviorResolver? resolver))
            return resolver;

        return Resolvers["shotgun"];
    }
}
