// ----------------------------
// 赤い弾をどのタイミングと条件で出すかを保持する。
// ----------------------------
namespace BulletHellFishing.UI;

internal sealed class BhfScheduledRedOrb
{
    // ----------------------------
    // 弾の予約時刻と生成情報を設定して保持する。
    // ----------------------------
    public BhfScheduledRedOrb(double hitTimeMs, BhfOrbMotionType motionType)
    {
        this.HitTimeMs = hitTimeMs;
        this.MotionType = motionType;
    }

    public double HitTimeMs { get; }

    public BhfOrbMotionType MotionType { get; }

    public int SpawnGeneration { get; set; }
}
