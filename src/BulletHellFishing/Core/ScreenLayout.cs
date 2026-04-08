// ----------------------------
// 必要な初期値を設定して画面レイアウトを初期化する。
// ----------------------------
using Microsoft.Xna.Framework;
using StardewValley;

namespace BulletHellFishing.Core;

internal static class ScreenLayout
{
    public static int ViewportWidth => Game1.uiViewport.Width;

    public static int ViewportHeight => Game1.uiViewport.Height;

    public static Vector2 ViewportCenter => new(ViewportWidth / 2f, ViewportHeight / 2f);

    public static float ScaleX => ViewportWidth / (float)LayoutConstants.LogicalWidth;

    public static float ScaleY => ViewportHeight / (float)LayoutConstants.LogicalHeight;

    public static float UniformScale => MathF.Min(ScaleX, ScaleY);

    // ----------------------------
    // 論理座標を実画面座標へ変換する。
    // ----------------------------
    public static Vector2 ToScreen(float logicalX, float logicalY)
    {
        return new Vector2(logicalX * ScaleX, logicalY * ScaleY);
    }

    // ----------------------------
    // 論理座標の矩形を実画面矩形へ変換する。
    // ----------------------------
    public static Rectangle ToScreenRect(int logicalX, int logicalY, int logicalWidth, int logicalHeight)
    {
        Vector2 pos = ToScreen(logicalX, logicalY);
        return new Rectangle(
            x: (int)MathF.Round(pos.X),
            y: (int)MathF.Round(pos.Y),
            width: (int)MathF.Round(logicalWidth * ScaleX),
            height: (int)MathF.Round(logicalHeight * ScaleY)
        );
    }

    // ----------------------------
    // 指定した大きさの矩形を画面中央基準で作成する。
    // ----------------------------
    public static Rectangle CenteredRect(int logicalWidth, int logicalHeight, int logicalCenterY)
    {
        int x = (LayoutConstants.LogicalWidth - logicalWidth) / 2;
        int y = logicalCenterY - (logicalHeight / 2);
        return ToScreenRect(x, y, logicalWidth, logicalHeight);
    }
}
