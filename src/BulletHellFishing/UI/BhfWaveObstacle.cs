// ----------------------------
// 画面を横切る鳥障害物の状態を保持する。
// ----------------------------
using Microsoft.Xna.Framework;

namespace BulletHellFishing.UI;

internal sealed class BhfWaveObstacle
{
    // ----------------------------
    // 鳥障害物の初期位置・速度・向きを設定して生成する。
    // ----------------------------
    public BhfWaveObstacle(Vector2 position, float width, float height, float speedPxPerSecond, bool movesRight)
    {
        this.Position = position;
        this.Width = width;
        this.Height = height;
        this.SpeedPxPerSecond = speedPxPerSecond;
        this.MovesRight = movesRight;
    }

    public Vector2 Position { get; private set; }

    public float Width { get; }

    public float Height { get; }

    public float SpeedPxPerSecond { get; }

    public bool MovesRight { get; }

    public int SpawnGeneration { get; set; }

    // ----------------------------
    // 現在の状態を更新する。
    // ----------------------------
    public void Update(float deltaSeconds)
    {
        float direction = this.MovesRight ? 1f : -1f;
        this.Position = new Vector2(this.Position.X + (direction * this.SpeedPxPerSecond * deltaSeconds), this.Position.Y);
    }

    // ----------------------------
    // 矩形を取得する。
    // ----------------------------
    public Rectangle GetBounds()
    {
        return new Rectangle(
            (int)System.MathF.Round(this.Position.X - (this.Width * 0.5f)),
            (int)System.MathF.Round(this.Position.Y - (this.Height * 0.5f)),
            (int)System.MathF.Round(this.Width),
            (int)System.MathF.Round(this.Height));
    }

    // ----------------------------
    // 画面外かどうかを判定する。
    // ----------------------------
    public bool IsOffscreen(float leftBound, float rightBound, float padding)
    {
        return this.MovesRight
            ? this.Position.X - (this.Width * 0.5f) > rightBound + padding
            : this.Position.X + (this.Width * 0.5f) < leftBound - padding;
    }
}
