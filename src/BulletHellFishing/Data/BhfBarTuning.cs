// ----------------------------
// プレイヤーバーの幅や挙動に関する調整値を保持する。
// ----------------------------
namespace BulletHellFishing.Data;

internal sealed record BhfBarTuning(
    int TrackInsetX,
    int TrackBottomOffset,
    int TrackHeight,
    int VisualWidth,
    int VisualHeight,
    int BlueCollisionShrinkX,
    int BlueCollisionShrinkY,
    int HazardCoreSize,
    float MoveSpeedPxPerSecond,
    int JumpRiseDurationMs,
    int JumpAirborneDurationMs,
    int JumpFallDurationMs,
    float JumpPeakOffsetPx)
{
    public int JumpTotalDurationMs => this.JumpRiseDurationMs + this.JumpAirborneDurationMs + this.JumpFallDurationMs;

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfBarTuning CreateDefault()
    {
        return new BhfBarTuning(
            TrackInsetX: 36,
            TrackBottomOffset: 68,
            TrackHeight: 26,
            VisualWidth: 144,
            VisualHeight: 12,
            BlueCollisionShrinkX: 10,
            BlueCollisionShrinkY: 1,
            HazardCoreSize: 22,
            MoveSpeedPxPerSecond: 580f,
            JumpRiseDurationMs: 150,
            JumpAirborneDurationMs: 160,
            JumpFallDurationMs: 250,
            JumpPeakOffsetPx: 62f);
    }

    // ----------------------------
    // を現在の状態へ反映する。
    // ----------------------------
    public BhfBarTuning Apply(BhfBarTuningModifier modifier)
    {
        return this with
        {
            TrackInsetX = this.TrackInsetX + modifier.TrackInsetXOffset,
            TrackBottomOffset = this.TrackBottomOffset + modifier.TrackBottomOffset,
            TrackHeight = System.Math.Max(10, this.TrackHeight + modifier.TrackHeightOffset),
            VisualWidth = System.Math.Max(24, (int)System.MathF.Round(this.VisualWidth * modifier.WidthScale) + modifier.WidthOffsetPx),
            VisualHeight = System.Math.Max(4, (int)System.MathF.Round(this.VisualHeight * modifier.HeightScale) + modifier.HeightOffsetPx),
            BlueCollisionShrinkX = System.Math.Max(0, this.BlueCollisionShrinkX + modifier.BlueCollisionShrinkXOffset),
            BlueCollisionShrinkY = System.Math.Max(0, this.BlueCollisionShrinkY + modifier.BlueCollisionShrinkYOffset),
            HazardCoreSize = System.Math.Max(8, this.HazardCoreSize + modifier.HazardCoreSizeOffset),
            MoveSpeedPxPerSecond = System.MathF.Max(40f, (this.MoveSpeedPxPerSecond * modifier.MoveSpeedScale) + modifier.MoveSpeedOffsetPxPerSecond),
            JumpRiseDurationMs = System.Math.Max(10, (int)System.MathF.Round(this.JumpRiseDurationMs * modifier.JumpDurationScale)),
            JumpAirborneDurationMs = System.Math.Max(0, (int)System.MathF.Round(this.JumpAirborneDurationMs * modifier.JumpDurationScale)),
            JumpFallDurationMs = System.Math.Max(10, (int)System.MathF.Round(this.JumpFallDurationMs * modifier.JumpDurationScale)),
            JumpPeakOffsetPx = System.MathF.Max(4f, (this.JumpPeakOffsetPx * modifier.JumpPeakScale) + modifier.JumpPeakOffsetPx)
        };
    }
}
