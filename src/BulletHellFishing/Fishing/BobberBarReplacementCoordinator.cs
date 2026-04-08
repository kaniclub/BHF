// ----------------------------
// メニュー差し替えに必要な依存オブジェクトを受け取り初期化する。
// ----------------------------
using BulletHellFishing.Core;
using BulletHellFishing.Data;
using BulletHellFishing.UI;
using StardewModdingAPI.Events;
using StardewModdingAPI;
using StardewValley.Menus;
using StardewValley.Tools;
using StardewValley;

namespace BulletHellFishing.Fishing;

internal sealed class BobberBarReplacementCoordinator
{
    private readonly ModEntry mod;

    private BobberBar? lastInterceptedBobberBar;
    private bool isReplacingMenu;
    private int replacementCount;

    // ----------------------------
    // メニュー差し替えに必要な依存オブジェクトを受け取り初期化する。
    // ----------------------------
    public BobberBarReplacementCoordinator(ModEntry mod)
    {
        this.mod = mod;
    }

    // ----------------------------
    // メニュー変更イベント発生時の処理を行う。
    // ----------------------------
    public void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        if (!this.ShouldInterceptMenus())
            return;

        if (e.NewMenu is BobberBar bobberBar)
            this.TryReplace(bobberBar, source: "MenuChanged");
    }

    // ----------------------------
    // 現在の状態で必要かどうかを判定する。
    // ----------------------------
    private bool ShouldInterceptMenus()
    {
        if (!this.mod.Config.EnableMod)
            return false;

        if (!Context.IsWorldReady)
            return false;

        return true;
    }

    // ----------------------------
    // BobberBar を BHF ミニゲームへ差し替えられる時だけ実行する。
    // ----------------------------
    private void TryReplace(BobberBar bobberBar, string source)
    {
        if (this.isReplacingMenu)
            return;

        if (ReferenceEquals(bobberBar, this.lastInterceptedBobberBar))
            return;

        if (Game1.player?.CurrentTool is not FishingRod fishingRod)
        {
            ModLogger.Debug($"Skipped BobberBar interception from {source} because current tool is not FishingRod.");
            return;
        }

        if (this.mod.FishingResultDispatcher is null)
        {
            ModLogger.Error($"Skipped BobberBar interception from {source} because FishingResultDispatcher is not initialized.");
            return;
        }

        this.isReplacingMenu = true;

        try
        {
            EncounterSnapshot snapshot = EncounterSnapshot.Create(bobberBar, fishingRod);

            if (this.TryCompleteWithoutMinigame(fishingRod, bobberBar, snapshot, source))
                return;

            BhfResolvedEncounterConfiguration? resolvedConfig = this.mod.DataResolver?.ResolveEncounter(snapshot);
            if (resolvedConfig is not null)
            {
            }

            Game1.activeClickableMenu = new BulletHellFishingMenu(fishingRod, snapshot, this.mod.FishingResultDispatcher, source, resolvedConfig);
            this.lastInterceptedBobberBar = bobberBar;
            this.replacementCount++;

        }
        catch (System.Exception ex)
        {
            ModLogger.Error($"Failed to replace BobberBar via {source}: {ex}");
        }
        finally
        {
            this.isReplacingMenu = false;
        }
    }

    // ----------------------------
    // ミニゲームを開かずに釣果を確定できる場合だけ処理する。
    // ----------------------------
    private bool TryCompleteWithoutMinigame(FishingRod fishingRod, BobberBar bobberBar, EncounterSnapshot snapshot, string source)
    {
        if (!this.mod.Config.SkipMinigameForPreviouslyCaughtFish)
            return false;

        if (!this.HasPreviouslyCaughtFish(snapshot.FishId))
            return false;

        EncounterSnapshot resolvedSnapshot = snapshot.WithTreasureCaught(snapshot.HasTreasure || snapshot.TreasureCaught);
        this.lastInterceptedBobberBar = bobberBar;


        this.mod.FishingResultDispatcher!.CompleteSuccess(fishingRod, resolvedSnapshot);
        return true;
    }

    // ----------------------------
    // 対象の魚を過去に釣ったことがあるかを判定する。
    // ----------------------------
    private bool HasPreviouslyCaughtFish(string fishId)
    {
        if (Game1.player is null || string.IsNullOrWhiteSpace(fishId))
            return false;

        string qualifiedFishId = ItemRegistry.ManuallyQualifyItemId(fishId, ItemRegistry.type_object);
        return Game1.player.fishCaught.ContainsKey(qualifiedFishId);
    }

}
