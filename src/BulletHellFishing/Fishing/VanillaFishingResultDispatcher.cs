// ----------------------------
// 必要な初期値を設定してバニラFishingResultDispatcherを初期化する。
// ----------------------------
using BulletHellFishing.Core;
using StardewValley.Tools;
using StardewValley;

namespace BulletHellFishing.Fishing;

internal sealed class VanillaFishingResultDispatcher
{
    private readonly ModEntry mod;

    // ----------------------------
    // 必要な初期値を設定してインスタンスを初期化する。
    // ----------------------------
    public VanillaFishingResultDispatcher(ModEntry mod)
    {
        this.mod = mod;
    }

    // ----------------------------
    // 完了時の処理をまとめて行う。
    // ----------------------------
    public void CompleteSuccess(FishingRod fishingRod, EncounterSnapshot snapshot)
    {
        try
        {
            if (snapshot.WasPerfect && Game1.isFestival())
                Game1.CurrentEvent?.perfectFishing();

            int numCaught = snapshot.ResolveNumCaught();
            fishingRod.pullFishFromWater(
                snapshot.FishId,
                snapshot.FishSize,
                snapshot.FishQuality,
                snapshot.FishDifficulty,
                snapshot.TreasureCaught,
                snapshot.WasPerfect,
                snapshot.FromFishPond,
                snapshot.SetFlagOnCatch,
                snapshot.IsBossFish,
                numCaught);

        }
        catch (Exception ex)
        {
            ModLogger.Error($"Failed to return a successful fishing result: {ex}");
            throw;
        }
        finally
        {
            this.FinalizeMenuExit();
        }
    }

    // ----------------------------
    // 完了時の処理をまとめて行う。
    // ----------------------------
    public void CompleteFailure(FishingRod fishingRod, bool consumeBaitAndTackle = true)
    {
        try
        {
            Game1.player?.completelyStopAnimatingOrDoingAction();
            if (Game1.player is not null)
                fishingRod.doneFishing(Game1.player, consumeBaitAndTackle);

        }
        catch (Exception ex)
        {
            ModLogger.Error($"Failed to return a failed fishing result: {ex}");
            throw;
        }
        finally
        {
            this.FinalizeMenuExit();
        }
    }

    // ----------------------------
    // 結果確定後にメニュー終了処理を行う。
    // ----------------------------
    private void FinalizeMenuExit()
    {
        if (Game1.activeClickableMenu is not null)
            Game1.exitActiveMenu();

        if (Game1.currentLocation is not null)
            Game1.setRichPresence("location", Game1.currentLocation.Name);
    }
}
