// ----------------------------
// コイン・弾・魚移動・鳥の挙動定義を一覧で保持する。
// ----------------------------
using System.Collections.Generic;
using System.Linq;

namespace BulletHellFishing.Data;

internal sealed record BhfBehaviorDescriptor(string Id, string NameKey);

internal static class BhfBehaviorCatalog
{
    public static readonly IReadOnlyList<BhfBehaviorDescriptor> Movement = new List<BhfBehaviorDescriptor>
    {
        new("none", "behavior.movement.none.name"),
        new("patrol", "behavior.movement.patrol.name"),
        new("patrol_pause", "behavior.movement.patrol_pause.name"),
        new("random", "behavior.movement.random.name"),
        new("warp", "behavior.movement.warp.name"),
    };

    public static readonly IReadOnlyList<BhfBehaviorDescriptor> Blue = new List<BhfBehaviorDescriptor>
    {
        new("down", "behavior.blue.down.name"),
        new("random", "behavior.blue.random.name"),
        new("wave", "behavior.blue.wave.name"),
        new("aim", "behavior.blue.aim.name"),
        new("aim_wave", "behavior.blue.aim_wave.name"),
        new("none", "behavior.blue.none.name"),
    };

    public static readonly IReadOnlyList<BhfBehaviorDescriptor> Red = new List<BhfBehaviorDescriptor>
    {
        new("shotgun", "behavior.red.shotgun.name"),
        new("straight", "behavior.red.straight.name"),
        new("sweep", "behavior.red.sweep.name"),
        new("cross_sweep", "behavior.red.cross_sweep.name"),
        new("wave", "behavior.red.wave.name"),
        new("ring_cutter", "behavior.red.ring_cutter.name"),
        new("circle", "behavior.red.circle.name"),
        new("ray", "behavior.red.ray.name"),
        new("spiral", "behavior.red.spiral.name"),
        new("curve_shot", "behavior.red.curve_shot.name"),
        new("split", "behavior.red.split.name"),
        new("wall_bounce", "behavior.red.wall_bounce.name"),
        new("laser_telegraph", "behavior.red.laser_telegraph.name"),
        new("cannon", "behavior.red.cannon.name"),
        new("gate", "behavior.red.gate.name"),
        new("none", "behavior.red.none.name"),
    };

    public static readonly IReadOnlyList<BhfBehaviorDescriptor> Wave = new List<BhfBehaviorDescriptor>
    {
        new("left", "behavior.wave.left.name"),
        new("right", "behavior.wave.right.name"),
        new("both", "behavior.wave.both.name"),
        new("none", "behavior.wave.none.name"),
    };

    // ----------------------------
    // 既知移動かどうかを判定する。
    // ----------------------------
    public static bool IsKnownMovement(string? id) => Contains(Movement, id);
    // ----------------------------
    // 既知コインかどうかを判定する。
    // ----------------------------
    public static bool IsKnownBlue(string? id) => Contains(Blue, id);
    // ----------------------------
    // 既知弾かどうかを判定する。
    // ----------------------------
    public static bool IsKnownRed(string? id) => Contains(Red, id);
    // ----------------------------
    // 既知かどうかを判定する。
    // ----------------------------
    public static bool IsKnownWave(string? id) => Contains(Wave, id);

    // ----------------------------
    // 指定した値が対象の範囲や一覧に含まれているかを調べる。
    // ----------------------------
    private static bool Contains(IReadOnlyList<BhfBehaviorDescriptor> source, string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return false;

        return source.Any(p => string.Equals(p.Id, id, System.StringComparison.OrdinalIgnoreCase));
    }
}
