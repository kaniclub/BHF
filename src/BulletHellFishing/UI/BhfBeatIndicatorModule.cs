// ----------------------------
// 必要な初期値を設定してBhf拍拍インジケーターを初期化する。
// ----------------------------
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using BulletHellFishing.Core;
using StardewValley;

namespace BulletHellFishing.UI;

internal static class BhfBeatIndicatorModule
{
    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    public static void Draw(SpriteBatch b, Rectangle playAreaRect, BhfBeatGridClock clock, BhfBeatIndicatorConfig config, string divisionLabel)
    {
        Rectangle panelRect = config.ResolvePanelRect(playAreaRect);
        Rectangle railRect = new(panelRect.X + config.RailInsetX, panelRect.Y + config.RailY, panelRect.Width - (config.RailInsetX * 2), config.RailHeight);
        float travel = clock.MetronomeTravelProgress;
        float emphasis = clock.MetronomeCenterEmphasis;
        float indicatorCenterX = MathHelper.Lerp(railRect.Left, railRect.Right, travel);
        int indicatorSize = config.BaseIndicatorSize + (int)System.MathF.Round(emphasis * config.CenterEmphasisExtraSize);
        Rectangle indicatorRect = new(
            (int)System.MathF.Round(indicatorCenterX - (indicatorSize * 0.5f)),
            railRect.Center.Y - (indicatorSize / 2),
            indicatorSize,
            indicatorSize);

        b.Draw(Game1.staminaRect, panelRect, new Color(27, 47, 71));
        b.Draw(Game1.staminaRect, railRect, new Color(65, 92, 126));
        b.Draw(Game1.staminaRect, new Rectangle(railRect.Center.X - 2, railRect.Y - 8, 4, railRect.Height + 16), new Color(255, 255, 255, 55));
        b.Draw(Game1.staminaRect, indicatorRect, clock.IsAccentStep ? new Color(242, 206, 92) : new Color(88, 156, 231));

        Utility.drawTextWithShadow(
            b,
            $"Beat  {clock.Bpm:0} BPM  {divisionLabel}",
            Game1.smallFont,
            new Vector2(panelRect.X + 14, panelRect.Y + 10),
            new Color(223, 235, 245));

        Utility.drawTextWithShadow(
            b,
            $"Step {clock.CurrentStepOneBased}/{clock.StepsPerBar}  Center {emphasis:0.00}",
            Game1.smallFont,
            new Vector2(panelRect.X + 14, panelRect.Y + 54),
            new Color(216, 229, 240));
    }
}
