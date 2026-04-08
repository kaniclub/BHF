// ----------------------------
// 必要な初期値を設定してBhf移動挙動解決オブジェクト 登録表を初期化する。
// ----------------------------
using System;
using System.Collections.Generic;

namespace BulletHellFishing.Data;

internal static class BhfMovementBehaviorResolverRegistry
{
    private static readonly NoneMovementBehaviorResolver None = new();
    private static readonly PatrolMovementBehaviorResolver Patrol = new();
    private static readonly PatrolPauseMovementBehaviorResolver PatrolPause = new();
    private static readonly RandomMovementBehaviorResolver Random = new();
    private static readonly WarpMovementBehaviorResolver Warp = new();

    private static readonly Dictionary<string, IBhfMovementBehaviorResolver> Resolvers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["none"] = None,
        ["patrol"] = Patrol,
        ["patrol_pause"] = PatrolPause,
        ["random"] = Random,
        ["warp"] = Warp,
    };

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static IBhfMovementBehaviorResolver Resolve(string? behaviorId)
    {
        if (!string.IsNullOrWhiteSpace(behaviorId) && Resolvers.TryGetValue(behaviorId, out IBhfMovementBehaviorResolver? resolver))
            return resolver;

        return Patrol;
    }
}
