// ----------------------------
// 釣り竿や設定によるプレイヤーバー調整の加算・倍率値を保持する。
// ----------------------------
namespace BulletHellFishing.Data;

internal sealed class BhfBarTuningModifier
{
    public static BhfBarTuningModifier Identity { get; } = new();

    public int TrackInsetXOffset { get; init; } = 0;
    public int TrackBottomOffset { get; init; } = 0;
    public int TrackHeightOffset { get; init; } = 0;
    public float WidthScale { get; init; } = 1f;
    public int WidthOffsetPx { get; init; } = 0;
    public float HeightScale { get; init; } = 1f;
    public int HeightOffsetPx { get; init; } = 0;
    public int BlueCollisionShrinkXOffset { get; init; } = 0;
    public int BlueCollisionShrinkYOffset { get; init; } = 0;
    public int HazardCoreSizeOffset { get; init; } = 0;
    public float MoveSpeedScale { get; init; } = 1f;
    public float MoveSpeedOffsetPxPerSecond { get; init; } = 0f;
    public float JumpPeakScale { get; init; } = 1f;
    public float JumpPeakOffsetPx { get; init; } = 0f;
    public float JumpDurationScale { get; init; } = 1f;
}
