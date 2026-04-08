// ----------------------------
// ミニゲーム画面のレイアウト計算で共有する固定値を定義する。
// 余白、サイズ、配置基準などの見た目に関わる値をここに集約する。
// ----------------------------
using Microsoft.Xna.Framework;

namespace BulletHellFishing.Core;

internal static class LayoutConstants
{
    public const int LogicalWidth = 1280;
    public const int LogicalHeight = 720;

    public const int HorizontalMargin = 64;
    public const int VerticalMargin = 48;

    public const int PlayAreaTop = 96;
    public const int PlayAreaBottom = 608;

    public const int PlayerBarBaseWidth = 144;
    public const int PlayerBarBaseHeight = 24;
    public const int PlayerBarY = 612;

    public const int ProgressGaugeWidth = 440;
    public const int ProgressGaugeHeight = 20;
    public const int ProgressGaugeTop = 48;

    public const int StartVsCenterY = 236;
    public const int FishTravelBandTop = 124;
    public const int FishTravelBandBottom = 280;

    public static Point LogicalCenter => new(LogicalWidth / 2, LogicalHeight / 2);
}
