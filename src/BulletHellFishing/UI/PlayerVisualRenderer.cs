// ----------------------------
// プレイヤー見た目をミニゲーム画面用に描画する。
// ----------------------------
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using StardewValley;

namespace BulletHellFishing.UI;

internal static class PlayerVisualRenderer
{
    private static readonly int[] IntroFrames = new int[] { 0, 1, 2, 3 };
    private const int RenderPadding = 10;
    private const int VanillaKnockoutPoseFrame = 5;

    private static RenderTarget2D? cachedIntroTexture;
    private static long cachedIntroFarmerId = -1;
    private static int cachedIntroFrame = -1;
    private static RenderTarget2D? cachedKnockoutTexture;
    private static long cachedKnockoutFarmerId = -1;

    // ----------------------------
    // 乱数生成器 導入演出フレームを取得する。
    // ----------------------------
    public static int GetRandomIntroFrame(System.Random random)
    {
        random ??= Game1.random;
        return IntroFrames[random.Next(IntroFrames.Length)];
    }

    // ----------------------------
    // 後で使うデータを事前に読み込む。
    // ----------------------------
    public static void PrimeIntroTexture(Farmer farmer, int frameIndex)
    {
        EnsureIntroTexture(farmer, frameIndex);
    }

    // ----------------------------
    // プレイヤー見た目のキャッシュを破棄する。
    // ----------------------------
    public static void InvalidateCache()
    {
        cachedIntroTexture?.Dispose();
        cachedIntroTexture = null;
        cachedIntroFarmerId = -1;
        cachedIntroFrame = -1;

        cachedKnockoutTexture?.Dispose();
        cachedKnockoutTexture = null;
        cachedKnockoutFarmerId = -1;
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    public static void DrawCurrentPlayerFullBody(SpriteBatch spriteBatch, Farmer farmer, Rectangle bounds, float layerDepth, int frameIndex, bool emphasize = false)
    {
        if (farmer is null)
        {
            DrawFallbackFarmer(spriteBatch, bounds, layerDepth, emphasize);
            return;
        }

        Texture2D? texture = EnsureIntroTexture(farmer, frameIndex);
        if (texture is null)
        {
            DrawFallbackFarmer(spriteBatch, bounds, layerDepth, emphasize);
            return;
        }

        Rectangle destination = FitInside(texture.Bounds.Size, bounds);
        if (emphasize)
        {
            Rectangle shadowRect = new(destination.X + 8, destination.Y + 8, destination.Width, destination.Height);
            spriteBatch.Draw(texture, shadowRect, null, Color.Black * 0.30f, 0f, Vector2.Zero, SpriteEffects.None, layerDepth - 0.002f);
        }

        spriteBatch.Draw(texture, destination, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    public static void DrawCollapsedPlayerFullBody(SpriteBatch spriteBatch, Farmer farmer, Rectangle bounds, float layerDepth, int frameIndex, bool emphasize = false)
    {
        if (farmer is null)
        {
            DrawFallbackCollapsedFarmer(spriteBatch, bounds, layerDepth, emphasize);
            return;
        }

        Texture2D? texture = EnsureKnockoutTexture(farmer);
        if (texture is null)
        {
            DrawFallbackCollapsedFarmer(spriteBatch, bounds, layerDepth, emphasize);
            return;
        }

        Rectangle destination = FitInside(texture.Bounds.Size, bounds);
        destination = new Rectangle(destination.X, destination.Y - 4, destination.Width, destination.Height);

        if (emphasize)
        {
            Rectangle shadowRect = new(destination.X + 8, destination.Y + 8, destination.Width, destination.Height);
            spriteBatch.Draw(texture, shadowRect, null, Color.Black * 0.30f, 0f, Vector2.Zero, SpriteEffects.None, layerDepth - 0.002f);
        }

        spriteBatch.Draw(texture, destination, null, Color.White, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
    }

    // ----------------------------
    // 導入演出テクスチャが使える状態になるよう準備する。
    // ----------------------------
    private static Texture2D? EnsureIntroTexture(Farmer farmer, int frameIndex)
    {
        int clampedFrame = System.Math.Clamp(frameIndex, 0, 3);
        long farmerId = farmer.UniqueMultiplayerID;
        if (cachedIntroTexture is not null && cachedIntroFarmerId == farmerId && cachedIntroFrame == clampedFrame)
            return cachedIntroTexture;

        Texture2D? texture = CreateFarmerTexture(farmer, displayFarmer =>
        {
            displayFarmer.faceDirection(2);
            displayFarmer.FarmerSprite.StopAnimation();
            displayFarmer.completelyStopAnimatingOrDoingAction();
            displayFarmer.FarmerSprite.setCurrentSingleFrame(clampedFrame, 32000, secondaryArm: false, flip: false);
        });

        if (texture is null)
            return null;

        cachedIntroTexture?.Dispose();
        cachedIntroTexture = texture as RenderTarget2D;
        cachedIntroFarmerId = farmerId;
        cachedIntroFrame = clampedFrame;
        return cachedIntroTexture;
    }

    // ----------------------------
    // ノックアウト演出テクスチャが使える状態になるよう準備する。
    // ----------------------------
    private static Texture2D? EnsureKnockoutTexture(Farmer farmer)
    {
        long farmerId = farmer.UniqueMultiplayerID;
        if (cachedKnockoutTexture is not null && cachedKnockoutFarmerId == farmerId)
            return cachedKnockoutTexture;

        Texture2D? texture = CreateFarmerTexture(farmer, displayFarmer =>
        {
            displayFarmer.faceDirection(2);
            displayFarmer.FarmerSprite.StopAnimation();
            displayFarmer.completelyStopAnimatingOrDoingAction();
            displayFarmer.FarmerSprite.setCurrentFrame(VanillaKnockoutPoseFrame);
        });

        if (texture is null)
            return null;

        cachedKnockoutTexture?.Dispose();
        cachedKnockoutTexture = texture as RenderTarget2D;
        cachedKnockoutFarmerId = farmerId;
        return cachedKnockoutTexture;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static Texture2D? CreateFarmerTexture(Farmer farmer, System.Action<Farmer> prepareDisplayFarmer)
    {
        GraphicsDevice? graphicsDevice = Game1.graphics?.GraphicsDevice;
        if (graphicsDevice is null)
            return null;

        try
        {
            Farmer displayFarmer = farmer.CreateFakeEventFarmer();
            prepareDisplayFarmer(displayFarmer);

            Rectangle sourceRect = displayFarmer.FarmerSprite.SourceRect;
            int nativeWidth = sourceRect.Width * 4;
            int nativeHeight = sourceRect.Height * 4;
            int renderWidth = nativeWidth + (RenderPadding * 2);
            int renderHeight = nativeHeight + (RenderPadding * 2);

            RenderTarget2D renderTarget = new(graphicsDevice, renderWidth, renderHeight, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);

            using SpriteBatch captureBatch = new(graphicsDevice);
            graphicsDevice.SetRenderTarget(renderTarget);
            graphicsDevice.Clear(Color.Transparent);

            captureBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
            displayFarmer.FarmerRenderer.draw(
                captureBatch,
                displayFarmer.FarmerSprite.CurrentAnimationFrame,
                displayFarmer.FarmerSprite.CurrentFrame,
                displayFarmer.FarmerSprite.SourceRect,
                new Vector2(RenderPadding, RenderPadding),
                Vector2.Zero,
                1f,
                2,
                Color.White,
                0f,
                1f,
                displayFarmer);
            captureBatch.End();

            graphicsDevice.SetRenderTarget(null);
            return renderTarget;
        }
        catch
        {
            try
            {
                graphicsDevice.SetRenderTarget(null);
            }
            catch
            {
            }

            return null;
        }
    }

    // ----------------------------
    // 元画像を指定矩形へ収まるサイズに調整する。
    // ----------------------------
    private static Rectangle FitInside(Point nativeSize, Rectangle bounds)
    {
        if (nativeSize.X <= 0 || nativeSize.Y <= 0)
            return bounds;

        float scaleX = (float)bounds.Width / nativeSize.X;
        float scaleY = (float)bounds.Height / nativeSize.Y;
        float scale = System.MathF.Min(scaleX, scaleY);
        int width = System.Math.Max(1, (int)System.MathF.Round(nativeSize.X * scale));
        int height = System.Math.Max(1, (int)System.MathF.Round(nativeSize.Y * scale));
        return new Rectangle(bounds.Center.X - (width / 2), bounds.Bottom - height, width, height);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private static void DrawFallbackCollapsedFarmer(SpriteBatch spriteBatch, Rectangle bounds, float layerDepth, bool emphasize)
    {
        Color outline = emphasize ? new Color(255, 244, 179) : new Color(42, 28, 20);
        Color skin = new(233, 198, 154);
        Color shirt = emphasize ? new Color(111, 190, 255) : new Color(91, 156, 220);
        Color pants = new(73, 101, 160);
        Color hat = new(181, 132, 66);

        Rectangle body = new(bounds.X + 52, bounds.Center.Y - 18, 72, 36);
        Rectangle head = new(body.Right - 10, body.Y + 2, 28, 32);
        Rectangle hatBrim = new(head.X - 1, head.Y - 4, head.Width + 2, 6);
        Rectangle hatTop = new(head.X + 4, head.Y - 12, head.Width - 8, 10);
        Rectangle leftLeg = new(body.X - 16, body.Y + 3, 18, 12);
        Rectangle rightLeg = new(body.X - 16, body.Bottom - 15, 18, 12);
        Rectangle leftArm = new(body.X + 14, body.Y - 12, 38, 12);
        Rectangle rightArm = new(body.X + 20, body.Bottom, 34, 12);

        DrawRect(spriteBatch, new Rectangle(head.X - 2, head.Y - 2, head.Width + 4, head.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(body.X - 2, body.Y - 2, body.Width + 4, body.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(leftLeg.X - 2, leftLeg.Y - 2, leftLeg.Width + 4, leftLeg.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(rightLeg.X - 2, rightLeg.Y - 2, rightLeg.Width + 4, rightLeg.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(leftArm.X - 2, leftArm.Y - 2, leftArm.Width + 4, leftArm.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(rightArm.X - 2, rightArm.Y - 2, rightArm.Width + 4, rightArm.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(hatBrim.X - 2, hatBrim.Y - 2, hatBrim.Width + 4, hatBrim.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(hatTop.X - 2, hatTop.Y - 2, hatTop.Width + 4, hatTop.Height + 4), outline, layerDepth);

        DrawRect(spriteBatch, head, skin, layerDepth + 0.0001f);
        DrawRect(spriteBatch, body, shirt, layerDepth + 0.0001f);
        DrawRect(spriteBatch, leftLeg, pants, layerDepth + 0.0001f);
        DrawRect(spriteBatch, rightLeg, pants, layerDepth + 0.0001f);
        DrawRect(spriteBatch, leftArm, shirt, layerDepth + 0.0001f);
        DrawRect(spriteBatch, rightArm, shirt, layerDepth + 0.0001f);
        DrawRect(spriteBatch, hatBrim, hat, layerDepth + 0.0001f);
        DrawRect(spriteBatch, hatTop, hat, layerDepth + 0.0001f);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private static void DrawFallbackFarmer(SpriteBatch spriteBatch, Rectangle bounds, float layerDepth, bool emphasize)
    {
        Color outline = emphasize ? new Color(255, 244, 179) : new Color(42, 28, 20);
        Color skin = new(233, 198, 154);
        Color shirt = emphasize ? new Color(111, 190, 255) : new Color(91, 156, 220);
        Color pants = new(73, 101, 160);
        Color hat = new(181, 132, 66);

        Rectangle body = new(bounds.X + (bounds.Width / 2) - 18, bounds.Y + 44, 36, 52);
        Rectangle head = new(bounds.X + (bounds.Width / 2) - 16, bounds.Y + 12, 32, 28);
        Rectangle hatBrim = new(head.X - 4, head.Y + 2, head.Width + 8, 6);
        Rectangle hatTop = new(head.X + 3, head.Y - 6, head.Width - 6, 10);
        Rectangle leftLeg = new(body.X + 5, body.Bottom, 10, 26);
        Rectangle rightLeg = new(body.Right - 15, body.Bottom, 10, 26);
        Rectangle leftArm = new(body.X - 10, body.Y + 8, 10, 34);
        Rectangle rightArm = new(body.Right, body.Y + 8, 10, 34);

        DrawRect(spriteBatch, new Rectangle(head.X - 2, head.Y - 2, head.Width + 4, head.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(body.X - 2, body.Y - 2, body.Width + 4, body.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(leftLeg.X - 2, leftLeg.Y - 2, leftLeg.Width + 4, leftLeg.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(rightLeg.X - 2, rightLeg.Y - 2, rightLeg.Width + 4, rightLeg.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(leftArm.X - 2, leftArm.Y - 2, leftArm.Width + 4, leftArm.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(rightArm.X - 2, rightArm.Y - 2, rightArm.Width + 4, rightArm.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(hatBrim.X - 2, hatBrim.Y - 2, hatBrim.Width + 4, hatBrim.Height + 4), outline, layerDepth);
        DrawRect(spriteBatch, new Rectangle(hatTop.X - 2, hatTop.Y - 2, hatTop.Width + 4, hatTop.Height + 4), outline, layerDepth);

        DrawRect(spriteBatch, head, skin, layerDepth + 0.0001f);
        DrawRect(spriteBatch, body, shirt, layerDepth + 0.0001f);
        DrawRect(spriteBatch, leftLeg, pants, layerDepth + 0.0001f);
        DrawRect(spriteBatch, rightLeg, pants, layerDepth + 0.0001f);
        DrawRect(spriteBatch, leftArm, shirt, layerDepth + 0.0001f);
        DrawRect(spriteBatch, rightArm, shirt, layerDepth + 0.0001f);
        DrawRect(spriteBatch, hatBrim, hat, layerDepth + 0.0001f);
        DrawRect(spriteBatch, hatTop, hat, layerDepth + 0.0001f);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private static void DrawRect(SpriteBatch spriteBatch, Rectangle rectangle, Color color, float layerDepth)
    {
        spriteBatch.Draw(Game1.staminaRect, rectangle, null, color, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
    }
}
