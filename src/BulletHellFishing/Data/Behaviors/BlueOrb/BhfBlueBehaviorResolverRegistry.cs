// ----------------------------
// 必要な初期値を設定してBhfコイン挙動解決オブジェクト 登録表を初期化する。
// ----------------------------
using System;
using System.Collections.Generic;

namespace BulletHellFishing.Data;

internal static class BhfBlueBehaviorResolverRegistry
{
    private static readonly DownBlueBehaviorResolver Down = new();
    private static readonly RandomBlueBehaviorResolver Random = new();
    private static readonly WaveBlueBehaviorResolver Wave = new();
    private static readonly AimBlueBehaviorResolver Aim = new();
    private static readonly AimWaveBlueBehaviorResolver AimWave = new();
    private static readonly NoneBlueBehaviorResolver None = new();

    private static readonly Dictionary<string, IBhfBlueBehaviorResolver> Resolvers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["down"] = Down,
        ["random"] = Random,
        ["wave"] = Wave,
        ["aim"] = Aim,
        ["aim_wave"] = AimWave,
        ["none"] = None,
        ["silent"] = None,
    };

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static IBhfBlueBehaviorResolver Resolve(string? behaviorId)
    {
        if (!string.IsNullOrWhiteSpace(behaviorId) && Resolvers.TryGetValue(behaviorId, out IBhfBlueBehaviorResolver? resolver))
            return resolver;

        return Down;
    }
}
