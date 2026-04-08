// ----------------------------
// 装備がミニゲームへ与える補正内容を保持する。
// ----------------------------
namespace BulletHellFishing.Data;

internal sealed class BhfEquipmentEffectProfile
{
    public BhfBarTuning BarTuning { get; init; } = BhfBarTuning.CreateDefault();

    public float PenaltyScale { get; init; } = 1f;

    public float TreasureChestScale { get; init; } = 1f;

    public float BarbedHookAttractRangePx { get; init; }

    public float BarbedHookAttractStrengthPxPerSecond { get; init; }

    public bool HasSonarBobber { get; init; }

    public float VisualLagScale { get; init; } = 1f;

    public int ChallengeBaitStartCount { get; init; }
}
