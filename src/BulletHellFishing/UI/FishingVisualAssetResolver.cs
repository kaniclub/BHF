// ----------------------------
// 魚、鳥、宝箱などの表示に使うテクスチャやスプライトを選択する。
// ----------------------------
using Microsoft.Xna.Framework;
using BulletHellFishing.Fishing;
using StardewValley.ItemTypeDefinitions;
using StardewValley;

namespace BulletHellFishing.UI;

internal static class FishingVisualAssetResolver
{
    private static readonly Rectangle StandardTreasureRect = new(638, 1865, 20, 24);
    private static readonly Rectangle GoldenTreasureRect = new(256, 51, 20, 24);

    // ----------------------------
    // 魚の修飾付きアイテムIDを取得する。
    // ----------------------------
    public static string GetQualifiedFishItemId(string fishId)
    {
        return ItemRegistry.ManuallyQualifyItemId(fishId, ItemRegistry.type_object);
    }

    // ----------------------------
    // 魚データの解決を試み、成功した時だけ返す。
    // ----------------------------
    public static ParsedItemData? TryResolveFishData(EncounterSnapshot snapshot)
    {
        string qualifiedFishId = GetQualifiedFishItemId(snapshot.FishId);
        return ItemRegistry.GetData(qualifiedFishId);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static string ResolveFishDisplayName(EncounterSnapshot snapshot)
    {
        return TryResolveFishData(snapshot)?.DisplayName ?? $"Unknown Fish ({snapshot.FishId})";
    }

    // ----------------------------
    // 魚スプライトの解決を試み、成功した時だけ返す。
    // ----------------------------
    public static ResolvedTextureSprite? TryResolveFishSprite(EncounterSnapshot snapshot)
    {
        ParsedItemData? fishData = TryResolveFishData(snapshot);
        if (fishData is null)
            return null;

        Rectangle sourceRect = fishData.GetSourceRect();
        return new ResolvedTextureSprite(
            fishData.GetTexture(),
            sourceRect,
            new Vector2(sourceRect.Width / 2f, sourceRect.Height / 2f),
            fishData.DisplayName);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static ResolvedTextureSprite ResolveTreasureSprite(bool isGoldenTreasure)
    {
        return isGoldenTreasure
            ? new ResolvedTextureSprite(Game1.mouseCursors_1_6, GoldenTreasureRect, new Vector2(10f, 12f), "Golden Treasure")
            : new ResolvedTextureSprite(Game1.mouseCursors, StandardTreasureRect, new Vector2(10f, 12f), "Treasure Chest");
    }
}
