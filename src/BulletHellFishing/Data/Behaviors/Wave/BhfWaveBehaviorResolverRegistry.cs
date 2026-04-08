// ----------------------------
// 必要な初期値を設定してBhf挙動解決オブジェクト 登録表を初期化する。
// ----------------------------
using System;
using System.Collections.Generic;

namespace BulletHellFishing.Data;

internal static class BhfWaveBehaviorResolverRegistry
{
    private static readonly Dictionary<string, IBhfWaveBehaviorResolver> Resolvers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["left"] = new LeftWaveBehaviorResolver(),
        ["right"] = new RightWaveBehaviorResolver(),
        ["both"] = new BothWaveBehaviorResolver(),
        ["none"] = new DisabledWaveBehaviorResolver(),
    };

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static IBhfWaveBehaviorResolver Resolve(string? behaviorId)
    {
        if (!string.IsNullOrWhiteSpace(behaviorId) && Resolvers.TryGetValue(behaviorId, out IBhfWaveBehaviorResolver? resolver))
            return resolver;

        return Resolvers["both"];
    }
}
