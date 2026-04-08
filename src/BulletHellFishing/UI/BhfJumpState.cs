// ----------------------------
// ジャンプ中の高さや残り時間など、ジャンプ状態を保持する。
// ----------------------------
namespace BulletHellFishing.UI;

internal enum BhfJumpState
{
    Grounded = 0,
    Rising = 1,
    Airborne = 2,
    Falling = 3,
}
