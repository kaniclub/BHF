// ----------------------------
// SMAPI から呼ばれる BHF の起点処理をまとめる。
// 初期化、イベント登録、アセット登録、外部 MOD 連携の準備をここで行う。
// ----------------------------
using Microsoft.Xna.Framework;
using BulletHellFishing.Compat;
using BulletHellFishing.Input;
using BulletHellFishing.Core;
using BulletHellFishing.Data;
using BulletHellFishing.Fishing;
using BulletHellFishing.UI;
using StardewModdingAPI.Events;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace BulletHellFishing;

public sealed class ModEntry : Mod
{
    internal static ModEntry? Instance { get; private set; }

    internal ModConfig Config { get; private set; } = new();

    internal BobberBarReplacementCoordinator? BobberBarReplacementCoordinator { get; private set; }

    internal VanillaFishingResultDispatcher? FishingResultDispatcher { get; private set; }

    internal BhfContentDatabase? ContentDatabase { get; private set; }

    internal BhfDataResolver? DataResolver { get; private set; }

    internal GmcmIntegration? GmcmIntegration { get; private set; }

    private bool debugLauncherInputSubscribed;

    // ----------------------------
    // MOD 読み込み時の初期化を行う。
    // ----------------------------
    public override void Entry(IModHelper helper)
    {
        Instance = this;
        this.Config = helper.ReadConfig<ModConfig>();
        this.Config.SelectedDifficultyModeId = BhfDifficultyModeIds.Normalize(this.Config.SelectedDifficultyModeId);
        this.Config.NormalizeInputBindings();


        this.ContentDatabase = BhfContentDatabase.Load(helper, this.Monitor);
        this.DataResolver = new BhfDataResolver(this.ContentDatabase, this.Config.SelectedDifficultyModeId);

        this.FishingResultDispatcher = new VanillaFishingResultDispatcher(this);
        this.BobberBarReplacementCoordinator = new BobberBarReplacementCoordinator(this);

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.Display.MenuChanged += this.BobberBarReplacementCoordinator.OnMenuChanged;
        this.RefreshDebugLauncherInputSubscription();

    }

    // ----------------------------
    // 現在の設定を整えて保存し、変更内容を関連サービスへ反映する。
    // ----------------------------
    internal void SaveConfig()
    {
        this.Config.SelectedDifficultyModeId = BhfDifficultyModeIds.Normalize(this.Config.SelectedDifficultyModeId);
        this.Config.NormalizeInputBindings();
        this.Helper.WriteConfig(this.Config);
        this.RefreshDebugLauncherInputSubscription();
        this.DataResolver = new BhfDataResolver(this.ContentDatabase ?? BhfContentDatabase.Load(this.Helper, this.Monitor), this.Config.SelectedDifficultyModeId);
    }

    // ----------------------------
    // config を既定値へ戻す。
    // ----------------------------
    internal void ResetConfigToDefaults()
    {
        this.Config = new ModConfig();
        this.SaveConfig();
    }

    // ----------------------------
    // 定義データベースを読み直して解決済みデータを更新する。
    // ----------------------------
    internal void ReloadContentDatabase()
    {
        this.ContentDatabase = BhfContentDatabase.Load(this.Helper, this.Monitor);
        this.DataResolver = new BhfDataResolver(this.ContentDatabase, this.Config.SelectedDifficultyModeId);
    }

    // ----------------------------
    // デバッグランチャー用の入力イベント購読を、設定に合わせて切り替える。
    // ----------------------------
    private void RefreshDebugLauncherInputSubscription()
    {
        bool shouldSubscribe = this.Config.EnableDebugMode;
        if (shouldSubscribe == this.debugLauncherInputSubscribed)
            return;

        if (shouldSubscribe)
            this.Helper.Events.Input.ButtonsChanged += this.OnButtonsChanged;
        else
            this.Helper.Events.Input.ButtonsChanged -= this.OnButtonsChanged;

        this.debugLauncherInputSubscribed = shouldSubscribe;
    }

    // ----------------------------
    // ゲーム起動完了時に GMCM 登録などの初期化を行う。
    // ----------------------------
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        this.GmcmIntegration = new GmcmIntegration(
            this.Helper,
            this.ModManifest,
            this.Helper.Translation,
            () => this.Config,
            this.ResetConfigToDefaults,
            this.SaveConfig);
        this.GmcmIntegration.RegisterOrReload();
    }

    // ----------------------------
    // デバッグランチャーを開くキーがこのフレームで押されたかを判定する。
    // ----------------------------
    private bool IsDebugLauncherPressed()
    {
        return this.IsKeybindPressed(this.Config.DebugLauncherKey);
    }

    // ----------------------------
    // 指定したキー設定がこのフレームで押されたかを判定する。
    // ----------------------------
    private bool IsKeybindPressed(KeybindList? keybind)
    {
        if (keybind is null)
            return false;

        try
        {
            return keybind.IsBound && keybind.JustPressed();
        }
        catch (System.NullReferenceException)
        {
            return false;
        }
    }

    // ----------------------------
    // デバッグランチャーを開く入力を監視する。
    // ----------------------------
    private void OnButtonsChanged(object? sender, ButtonsChangedEventArgs e)
    {
        if (!Context.IsWorldReady || !this.Config.EnableDebugMode)
            return;

        if (!this.IsDebugLauncherPressed())
            return;

        if (Game1.activeClickableMenu is not null)
            return;

        Game1.activeClickableMenu = new BhfDebugLauncherMenu(this);
    }
}
