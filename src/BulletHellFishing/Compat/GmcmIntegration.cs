// ----------------------------
// Generic Mod Config Menu に BHF の設定項目を登録する。
// 設定値の表示名や説明文、入力欄の構成もここで組み立てる。
// ----------------------------
using System;
using StardewModdingAPI;

namespace BulletHellFishing.Compat;

internal sealed class GmcmIntegration
{
    private const string GmcmId = "spacechase0.GenericModConfigMenu";

    private readonly IModHelper helper;
    private readonly IManifest manifest;
    private readonly ITranslationHelper translation;
    private readonly Func<ModConfig> getConfig;
    private readonly Action resetAllSettings;
    private readonly Action saveAllSettings;

    // ----------------------------
    // 必要な初期値を設定してインスタンスを初期化する。
    // ----------------------------
    public GmcmIntegration(
        IModHelper helper,
        IManifest manifest,
        ITranslationHelper translation,
        Func<ModConfig> getConfig,
        Action resetAllSettings,
        Action saveAllSettings)
    {
        this.helper = helper;
        this.manifest = manifest;
        this.translation = translation;
        this.getConfig = getConfig;
        this.resetAllSettings = resetAllSettings;
        this.saveAllSettings = saveAllSettings;
    }

    // ----------------------------
    // 設定項目の登録または再登録を行う。
    // ----------------------------
    public void RegisterOrReload()
    {
        if (!this.helper.ModRegistry.IsLoaded(GmcmId))
            return;

        IGenericModConfigMenuApi? api = this.helper.ModRegistry.GetApi<IGenericModConfigMenuApi>(GmcmId);
        if (api is null)
            return;

        api.Unregister(this.manifest);
        api.Register(this.manifest, reset: this.resetAllSettings, save: this.saveAllSettings);

        api.AddBoolOption(this.manifest, () => this.getConfig().EnableMod, value => this.getConfig().EnableMod = value, () => this.T("config.enable_mod.name"), () => this.T("config.enable_mod.description"));

        string[] allowedModes = { Data.BhfDifficultyModeIds.Easy, Data.BhfDifficultyModeIds.Normal, Data.BhfDifficultyModeIds.Hard, Data.BhfDifficultyModeIds.Hell };
        api.AddTextOption(this.manifest, () => this.getConfig().SelectedDifficultyModeId, value => this.getConfig().SelectedDifficultyModeId = Data.BhfDifficultyModeIds.Normalize(value), () => this.T("config.difficulty_mode.name"), () => this.T("config.difficulty_mode.description"), allowedModes, value => this.T($"config.difficulty_mode.value.{Data.BhfDifficultyModeIds.Normalize(value)}"));

        api.AddNumberOption(this.manifest, () => this.getConfig().SoundEffectsVolume, value => this.getConfig().SoundEffectsVolume = value, () => this.T("config.sound_effects_volume.name"), () => this.T("config.sound_effects_volume.description"), 0, 100, 1);
        api.AddNumberOption(this.manifest, () => this.getConfig().MinigameMusicVolume, value => this.getConfig().MinigameMusicVolume = value, () => this.T("config.minigame_music_volume.name"), () => this.T("config.minigame_music_volume.description"), 0, 100, 1);
        api.AddNumberOption(this.manifest, () => this.getConfig().MaxMinigameUiWidth, value => this.getConfig().MaxMinigameUiWidth = value, () => this.T("config.max_minigame_ui_width.name"), () => this.T("config.max_minigame_ui_width.description"), 0, ModConfig.MaxMinigameUiWidthLimit, 10, this.FormatOptionalPixelLimit);
        api.AddNumberOption(this.manifest, () => this.getConfig().MaxMinigameUiHeight, value => this.getConfig().MaxMinigameUiHeight = value, () => this.T("config.max_minigame_ui_height.name"), () => this.T("config.max_minigame_ui_height.description"), 0, ModConfig.MaxMinigameUiHeightLimit, 10, this.FormatOptionalPixelLimit);
        api.AddBoolOption(this.manifest, () => this.getConfig().EnableRetryOnFailure, value => this.getConfig().EnableRetryOnFailure = value, () => this.T("config.retry_on_failure.name"), () => this.T("config.retry_on_failure.description"));
        api.AddBoolOption(this.manifest, () => this.getConfig().SkipMinigameForPreviouslyCaughtFish, value => this.getConfig().SkipMinigameForPreviouslyCaughtFish = value, () => this.T("config.skip_previously_caught_fish.name"), () => this.T("config.skip_previously_caught_fish.description"));

        api.AddBoolOption(this.manifest, () => this.getConfig().EnableDebugMode, value => this.getConfig().EnableDebugMode = value, () => this.T("config.debug_mode.name"), () => this.T("config.debug_mode.description"));
        api.AddKeybindList(this.manifest, () => this.getConfig().DebugLauncherKey ?? StardewModdingAPI.Utilities.KeybindList.Parse("F8"), value => this.getConfig().DebugLauncherKey = value, () => this.T("config.debug_launcher_key.name"), () => this.T("config.debug_launcher_key.description"));
        api.AddKeybindList(this.manifest, () => this.getConfig().JumpKey ?? StardewModdingAPI.Utilities.KeybindList.Parse("Space, ControllerX"), value => this.getConfig().JumpKey = value, () => this.T("config.jump_key.name"), () => this.T("config.jump_key.description"));
        api.AddKeybindList(this.manifest, () => this.getConfig().BarrierKey ?? StardewModdingAPI.Utilities.KeybindList.Parse("ControllerY"), value => this.getConfig().BarrierKey = value, () => this.T("config.barrier_key.name"), () => this.T("config.barrier_key.description"));
        api.AddKeybindList(this.manifest, () => this.getConfig().GiveUpKey ?? StardewModdingAPI.Utilities.KeybindList.Parse("Escape, ControllerB, ControllerBack"), value => this.getConfig().GiveUpKey = value, () => this.T("config.give_up_key.name"), () => this.T("config.give_up_key.description"));
    }

    // ----------------------------
    // UI サイズ上限の設定値を GMCM に表示する文字列へ変換する。
    // ----------------------------
    private string FormatOptionalPixelLimit(int value)
    {
        return value <= 0
            ? this.T("config.value.unlimited")
            : $"{value}px";
    }

    // ----------------------------
    // 翻訳キーから現在の言語で使う表示文言を取得する。
    // ----------------------------
    private string T(string key)
    {
        return this.translation.Get(key).ToString();
    }
}
