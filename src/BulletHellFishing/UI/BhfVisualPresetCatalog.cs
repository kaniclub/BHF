// ----------------------------
// ミニゲーム画面で使う見た目プリセットの一覧を保持する。
// ----------------------------
using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace BulletHellFishing.UI;

internal sealed class BhfVisualPresetDefinition
{
    public string Id { get; init; } = "night";

    public int RedOrbProjectileIndex { get; init; } = 7;

    public int WaveBirdTypeIndex { get; init; } = 11;

    public Color WaveTint { get; init; } = Color.White;

    public Color WaveShadowTint { get; init; } = new(0, 0, 0, 72);

    public Color BackgroundTopColor { get; init; } = new(5, 11, 39);

    public Color BackgroundBottomColor { get; init; } = new(20, 50, 150);

    public Color BackgroundHorizonColor { get; init; } = new(62, 104, 201);

    public Color BackgroundTileTint { get; init; } = Color.White;

    public Color BackgroundShadeColor { get; init; } = new(4, 10, 24, 18);

    public string? BackgroundTextureAssetName { get; init; }

    public int BackgroundSourceX { get; init; } = 320;

    public int BackgroundSourceY { get; init; } = 0;
}

internal static class BhfVisualPresetCatalog
{
    private static readonly string[] OrderedIds =
    {
        "night",
        "day",
    };

    public const string DefaultPresetId = "night";

    private static readonly Dictionary<string, BhfVisualPresetDefinition> Presets = new(StringComparer.OrdinalIgnoreCase)
    {
        ["night"] = new BhfVisualPresetDefinition
        {
            Id = "night",
            RedOrbProjectileIndex = 7,
            WaveBirdTypeIndex = 10,
            WaveTint = Color.White,
            WaveShadowTint = new Color(0, 0, 0, 72),
            BackgroundTopColor = new Color(5, 11, 39),
            BackgroundBottomColor = new Color(16, 48, 154),
            BackgroundHorizonColor = new Color(64, 104, 201),
            BackgroundTileTint = Color.White,
            BackgroundShadeColor = new Color(4, 10, 24, 18),
            BackgroundSourceX = 320,
            BackgroundSourceY = 0,
        },
        ["day"] = new BhfVisualPresetDefinition
        {
            Id = "day",
            RedOrbProjectileIndex = 0,
            WaveBirdTypeIndex = 11,
            WaveTint = Color.White,
            WaveShadowTint = new Color(0, 0, 0, 60),
            BackgroundTopColor = new Color(123, 200, 246),
            BackgroundBottomColor = new Color(62, 119, 212),
            BackgroundHorizonColor = new Color(184, 231, 255),
            BackgroundTileTint = Color.White,
            BackgroundShadeColor = new Color(6, 16, 34, 8),
            BackgroundTextureAssetName = @"LooseSprites\Cloudy_Ocean_BG",
            BackgroundSourceX = 384,
            BackgroundSourceY = 135,
        },
    };

    // ----------------------------
    // OrderedID一覧を取得する。
    // ----------------------------
    public static IReadOnlyList<string> GetOrderedIds()
    {
        return OrderedIds;
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    public static BhfVisualPresetDefinition Resolve(string? presetId)
    {
        if (!string.IsNullOrWhiteSpace(presetId) && Presets.TryGetValue(presetId.Trim(), out BhfVisualPresetDefinition? preset))
            return preset;

        return Presets[DefaultPresetId];
    }
}
