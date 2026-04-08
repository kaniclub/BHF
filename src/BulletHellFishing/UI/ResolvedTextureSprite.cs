// ----------------------------
// 描画に使うテクスチャと切り出し範囲を 1 組で保持する。
// ----------------------------
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;

namespace BulletHellFishing.UI;

internal sealed class ResolvedTextureSprite
{
    // ----------------------------
    // 描画に使うテクスチャと切り出し範囲を設定して生成する。
    // ----------------------------
    public ResolvedTextureSprite(Texture2D texture, Rectangle sourceRect, Vector2 origin, string debugName)
    {
        this.Texture = texture;
        this.SourceRect = sourceRect;
        this.Origin = origin;
        this.DebugName = debugName;
    }

    public Texture2D Texture { get; }

    public Rectangle SourceRect { get; }

    public Vector2 Origin { get; }

    public string DebugName { get; }
}
