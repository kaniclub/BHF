// ----------------------------
// ある時点の入力状態を 1 まとまりで保持する。
// ----------------------------
namespace BulletHellFishing.Input;

internal readonly struct BhfInputSnapshot
{
    // ----------------------------
    // 必要な初期値を設定してBhf入力スナップショットを初期化する。
    // ----------------------------
    public BhfInputSnapshot(
        float horizontalAxis,
        float rawStickX,
        BhfHorizontalIntent horizontalIntent,
        bool moveLeftHeld,
        bool moveRightHeld,
        bool jumpPressed,
        bool jumpHeld,
        bool barrierPressed,
        bool confirmPressed,
        bool cancelPressed)
    {
        this.HorizontalAxis = horizontalAxis;
        this.RawStickX = rawStickX;
        this.HorizontalIntent = horizontalIntent;
        this.MoveLeftHeld = moveLeftHeld;
        this.MoveRightHeld = moveRightHeld;
        this.JumpPressed = jumpPressed;
        this.JumpHeld = jumpHeld;
        this.BarrierPressed = barrierPressed;
        this.ConfirmPressed = confirmPressed;
        this.CancelPressed = cancelPressed;
    }

    public float HorizontalAxis { get; }

    public float RawStickX { get; }

    public BhfHorizontalIntent HorizontalIntent { get; }

    public bool MoveLeftHeld { get; }

    public bool MoveRightHeld { get; }

    public bool JumpPressed { get; }

    public bool JumpHeld { get; }

    public bool BarrierPressed { get; }

    public bool ConfirmPressed { get; }

    public bool CancelPressed { get; }
}
