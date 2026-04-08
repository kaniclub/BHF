// ----------------------------
// BHF の設定値を保持する。
// 読み込み後の補正や、範囲チェックが必要な値の正規化もここで行う。
// ----------------------------
using System;
using StardewModdingAPI.Utilities;
using BulletHellFishing.Input;

namespace BulletHellFishing;

public sealed class ModConfig
{
    public bool EnableMod { get; set; } = true;

    public string SelectedDifficultyModeId { get; set; } = "normal";

    public int MinigameMusicVolume { get; set; } = 50;

    public int SoundEffectsVolume { get; set; } = 50;

    public const int MaxMinigameUiWidthLimit = 3840;

    public const int MaxMinigameUiHeightLimit = 2160;

    public int MaxMinigameUiWidth { get; set; } = 1280;

    public int MaxMinigameUiHeight { get; set; } = 720;

    public bool EnableRetryOnFailure { get; set; } = true;

    public bool SkipMinigameForPreviouslyCaughtFish { get; set; } = false;

    public bool EnableDebugMode { get; set; } = false;

    public KeybindList? DebugLauncherKey { get; set; } = KeybindList.Parse("F8");

    public KeybindList? JumpKey { get; set; } = KeybindList.Parse("Space, ControllerX");

    public KeybindList? BarrierKey { get; set; } = KeybindList.Parse("MouseLeft, ControllerY");

    public KeybindList? GiveUpKey { get; set; } = KeybindList.Parse("Escape, ControllerB, ControllerBack");

    // ----------------------------
    // 入力設定の未指定値や不正値を既定の形へ整える。
    // ----------------------------
    public void NormalizeInputBindings()
    {
        this.DebugLauncherKey = BhfInputBindingParser.NormalizeKeybindList(this.DebugLauncherKey, "F8");
        this.JumpKey = BhfInputBindingParser.NormalizeKeybindList(this.JumpKey, "Space, ControllerX");
        this.BarrierKey = BhfInputBindingParser.NormalizeKeybindList(this.BarrierKey, "MouseLeft, ControllerY");
        this.GiveUpKey = BhfInputBindingParser.NormalizeKeybindList(this.GiveUpKey, "Escape, ControllerB, ControllerBack");
        this.MinigameMusicVolume = Math.Clamp(this.MinigameMusicVolume, 0, 100);
        this.SoundEffectsVolume = Math.Clamp(this.SoundEffectsVolume, 0, 100);
        this.MaxMinigameUiWidth = NormalizeUiSizeLimit(this.MaxMinigameUiWidth, MaxMinigameUiWidthLimit);
        this.MaxMinigameUiHeight = NormalizeUiSizeLimit(this.MaxMinigameUiHeight, MaxMinigameUiHeightLimit);
    }

    // ----------------------------
    // ミニゲーム UI の最大サイズ設定を 10px 単位の有効値へ整える。
    // 0 は上限なしとしてそのまま残す。
    // ----------------------------
    private static int NormalizeUiSizeLimit(int value, int maxValue)
    {
        int clamped = Math.Clamp(value, 0, maxValue);
        if (clamped == 0)
            return 0;

        return Math.Clamp((int)Math.Round(clamped / 10d) * 10, 10, maxValue);
    }
}
