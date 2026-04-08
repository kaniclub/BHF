// ----------------------------
// ミニゲーム中の当たり判定で使う共通計算をまとめる。
// 円・矩形・線分などの接触判定をここで行う。
// ----------------------------
using Microsoft.Xna.Framework;

namespace BulletHellFishing.Core;

internal static class CollisionUtil
{
    // ----------------------------
    // 2つの矩形の当たり判定が重なっているかを調べる。
    // ----------------------------
    public static bool Intersects(Rectangle a, Rectangle b)
    {
        return a.Intersects(b);
    }

    // ----------------------------
    // 点が矩形の内側に入っているかを調べる。
    // ----------------------------
    public static bool Contains(Rectangle rect, Vector2 point)
    {
        return rect.Contains(point);
    }

    // ----------------------------
    // 円形の当たり判定と矩形の当たり判定が重なっているかを調べる。
    // ----------------------------
    public static bool CircleIntersectsRectangle(Vector2 circleCenter, float radius, Rectangle rect)
    {
        float closestX = Math.Clamp(circleCenter.X, rect.Left, rect.Right);
        float closestY = Math.Clamp(circleCenter.Y, rect.Top, rect.Bottom);

        float dx = circleCenter.X - closestX;
        float dy = circleCenter.Y - closestY;

        return (dx * dx) + (dy * dy) <= radius * radius;
    }

    // ----------------------------
    // 矩形を左右上下に広げた新しい範囲を作る。
    // ----------------------------
    public static Rectangle Inflate(Rectangle rect, int horizontal, int vertical)
    {
        Rectangle copy = rect;
        copy.Inflate(horizontal, vertical);
        return copy;
    }
}
