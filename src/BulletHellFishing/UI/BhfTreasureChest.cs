// ----------------------------
// ミニゲーム中に表示する宝箱の状態を保持する。
// ----------------------------
using Microsoft.Xna.Framework;

namespace BulletHellFishing.UI;

internal sealed class BhfTreasureChest
{
    private const float SizeScaleMultiplier = 1.5f;
    private static readonly int DefaultWidth = (int)System.MathF.Round(34f * SizeScaleMultiplier);
    private static readonly int DefaultHeight = (int)System.MathF.Round(34f * SizeScaleMultiplier);

    // ----------------------------
    // 宝箱の初期位置と移動速度を設定して生成する。
    // ----------------------------
    public BhfTreasureChest(Vector2 position, long hitStep, float scale = 1f)
    {
        this.Position = position;
        this.HitStep = hitStep;
        this.Scale = System.MathF.Max(0.5f, scale);
    }

    public Vector2 Position { get; private set; }

    public long HitStep { get; }

    public float Scale { get; }

    // ----------------------------
    // 現在の状態を更新する。
    // ----------------------------
    public void Update(float deltaSeconds, float fallSpeedPxPerSecond)
    {
        this.Position = new Vector2(this.Position.X, this.Position.Y + (fallSpeedPxPerSecond * deltaSeconds));
    }

    // ----------------------------
    // 矩形を取得する。
    // ----------------------------
    public Rectangle GetBounds()
    {
        int width = (int)System.MathF.Round(DefaultWidth * this.Scale);
        int height = (int)System.MathF.Round(DefaultHeight * this.Scale);
        return new Rectangle(
            (int)System.MathF.Round(this.Position.X - (width * 0.5f)),
            (int)System.MathF.Round(this.Position.Y - (height * 0.5f)),
            width,
            height);
    }

    // ----------------------------
    // 画面外かどうかを判定する。
    // ----------------------------
    public bool IsOffscreen(float bottomY)
    {
        return this.Position.Y - ((DefaultHeight * this.Scale) * 0.5f) > bottomY;
    }
}
