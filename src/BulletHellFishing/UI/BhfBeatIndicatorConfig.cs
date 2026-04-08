// ----------------------------
// 拍インジケーターの見た目や動きに使う設定値を保持する。
// ----------------------------
using Microsoft.Xna.Framework;

namespace BulletHellFishing.UI;

internal enum BhfUiAnchor
{
    TopLeft,
    TopCenter,
    TopRight,
    BottomLeft,
    BottomCenter,
    BottomRight,
}

internal sealed class BhfBeatIndicatorConfig
{
    public BhfUiAnchor Anchor { get; init; } = BhfUiAnchor.TopRight;
    public Point Offset { get; init; } = new(-18, 10);
    public int PanelWidth { get; init; } = 320;
    public int PanelHeight { get; init; } = 76;
    public int RailInsetX { get; init; } = 18;
    public int RailY { get; init; } = 40;
    public int RailHeight { get; init; } = 6;
    public int BaseIndicatorSize { get; init; } = 12;
    public int CenterEmphasisExtraSize { get; init; } = 8;

    // ----------------------------
    // 既定を行う。
    // ----------------------------
    public static BhfBeatIndicatorConfig DefaultTopRight()
    {
        return new BhfBeatIndicatorConfig();
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public Rectangle ResolvePanelRect(Rectangle hostRect)
    {
        int x = hostRect.X;
        int y = hostRect.Y;

        switch (this.Anchor)
        {
            case BhfUiAnchor.TopLeft:
                x = hostRect.Left + this.Offset.X;
                y = hostRect.Top + this.Offset.Y;
                break;
            case BhfUiAnchor.TopCenter:
                x = hostRect.Center.X - (this.PanelWidth / 2) + this.Offset.X;
                y = hostRect.Top + this.Offset.Y;
                break;
            case BhfUiAnchor.TopRight:
                x = hostRect.Right - this.PanelWidth + this.Offset.X;
                y = hostRect.Top + this.Offset.Y;
                break;
            case BhfUiAnchor.BottomLeft:
                x = hostRect.Left + this.Offset.X;
                y = hostRect.Bottom - this.PanelHeight + this.Offset.Y;
                break;
            case BhfUiAnchor.BottomCenter:
                x = hostRect.Center.X - (this.PanelWidth / 2) + this.Offset.X;
                y = hostRect.Bottom - this.PanelHeight + this.Offset.Y;
                break;
            default:
                x = hostRect.Right - this.PanelWidth + this.Offset.X;
                y = hostRect.Bottom - this.PanelHeight + this.Offset.Y;
                break;
        }

        return new Rectangle(x, y, this.PanelWidth, this.PanelHeight);
    }
}
