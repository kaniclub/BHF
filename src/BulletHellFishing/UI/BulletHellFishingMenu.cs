// ----------------------------
// 釣り竿・釣果情報・解決済み設定を受け取り、ミニゲーム本体を初期化する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework;
using BulletHellFishing.Audio;
using BulletHellFishing.Core;
using BulletHellFishing.Data;
using BulletHellFishing.Debug;
using BulletHellFishing.Fishing;
using BulletHellFishing.Input;
using StardewValley.Menus;
using StardewValley.Tools;
using StardewValley;

namespace BulletHellFishing.UI;

internal sealed partial class BulletHellFishingMenu : IClickableMenu
{
    private const int LogicalMenuWidth = 1080;
    private const int LogicalMenuHeight = 600;
    private const int IntroDurationMs = 1800;
    private const int IntroTravelDurationMs = 1200;
    private const int IntroVsStartDelayMs = 980;
    private const int SuccessHoldDurationMs = 250;
    private const int FailureHoldDurationMs = 250;
    private const int SuccessCelebrationDurationMs = 1050;
    private const int SuccessCelebrationDurationWithTreasureMs = 1250;
    private const int PanelPadding = 32;
    private const int FishBandHorizontalPadding = 46;
    private const float FishBaseMoveSpeedPxPerSecond = 170f;
    private const float FishDifficultySpeedFactor = 2.1f;
    private const float PreviewBeatGridBpm = 90f;
    private const BhfBeatGridDivision PreviewBeatGridDivision = BhfBeatGridDivision.EightBeat;
    private const int WaveSpawnIntervalMs = 1600;
    private const float BaseWaveMoveSpeedPxPerSecond = 260f;
    private const int BaseWaveWidth = 144;
    private const int BaseWaveHeight = 27;
    private const int WaveCrowFrameWidth = 16;
    private const int WaveCrowFrameHeight = 16;
    private const int DefaultWaveBirdTypeIndex = 11;
    private const float WaveCrowScale = 4.125f;
    private const int MineCartCoinSourceY = 273;
    private const int MineCartCoinFrameWidth = 9;
    private const int MineCartCoinFrameHeight = 9;
    private const int MineCartCoinFrameCount = 12;
    private const int MineCartCoinSpinDurationMs = 900;
    private const int MineCartBackgroundSourceX = 320;
    private const int MineCartBackgroundSourceY = 0;
    private const int MineCartBackgroundSourceWidth = 96;
    private const int MineCartBackgroundSourceHeight = 135;
    private const int MineCartBackgroundScale = 4;
    private const int BlueOrbLandingHorizontalInset = 132;
    private const int HazardLaneVerticalOffset = 54;
    private const float BlueOrbCollisionRadiusPx = 15f;
    private const float BarrierRadiusPx = 54f;
    private const int TitleJunimoSourceX = 264;
    private const int TitleJunimoSourceY = 464;
    private const int TitleJunimoFrameWidth = 16;
    private const int TitleJunimoFrameHeight = 16;
    private const int TitleJunimoFrameCount = 8;
    private const int TitleJunimoFrameDurationMs = 80;
    private const int JunimoMarkerSourceX = 0;
    private const int JunimoMarkerSourceY = 0;
    private const int JunimoMarkerSourceWidth = 16;
    private const int JunimoMarkerSourceHeight = 16;
    private const float JunimoMarkerScale = 3f;
    private const float JunimoBarJunimoScale = 1.8f;
    private const float FairyBarSpriteScale = 2.025f;
    private const float BarVisualSpringStiffness = 34f;
    private const float BarVisualSpringDamping = 11f;
    private const float BarVisualMaxLagPx = 22f;
    private static readonly bool ShowFishMovementLabel = false;
    private static readonly bool ShowFishCenterGuide = false;
    private static readonly bool ShowInfoPanelDebugOverlay = false;
    private static readonly bool ShowInputDebugOverlay = false;
    private static readonly bool ShowBeatGridDebugOverlay = false;
    private static readonly bool ShowBeatIndicatorOverlay = false;
    private static readonly bool ShowOrbDebugLabel = false;
    private static readonly bool ShowWaveDebugLabel = false;
    private static readonly Rectangle TemporaryBlueOrbSourceRect = new(5, 196, 13, 13);
    private static readonly Rectangle[] TemporaryFairySourceRects = new[]
    {
        new Rectangle(2, 129, 18, 16),
        new Rectangle(24, 128, 12, 16),
        new Rectangle(46, 127, 6, 16),
        new Rectangle(62, 128, 12, 16)
    };

    private static readonly Rectangle[] TemporarySparkleSourceRects = new[]
    {
        new Rectangle(22, 150, 3, 3),
        new Rectangle(37, 149, 5, 5),
        new Rectangle(52, 148, 7, 7),
        new Rectangle(66, 147, 11, 9),
        new Rectangle(82, 147, 11, 9),
        new Rectangle(66, 147, 11, 9),
        new Rectangle(52, 148, 7, 7),
        new Rectangle(37, 149, 5, 5)
    };
    private const int MaxBufferedRedOrbSchedules = 2;
    private const double MinRedFutureStepOffset = 1.6d;
    private const double MaxRedFutureStepOffset = 4.8d;

    private readonly FishingRod fishingRod;
    private readonly EncounterSnapshot snapshot;
    private readonly VanillaFishingResultDispatcher resultDispatcher;
    private readonly string replaceSource;
    private readonly BhfResolvedEncounterConfiguration resolvedConfig;
    private readonly BhfBarTuning barTuning;
    private readonly ResolvedTextureSprite? resolvedFishSprite;
    private readonly ResolvedTextureSprite? resolvedTreasureSprite;
    private readonly Texture2D? junimoTexture;
    private readonly Texture2D? fireballTexture;
    private readonly Texture2D? projectileTexture;
    private readonly Texture2D? mineCartTexture;
    private readonly Texture2D? backgroundTexture;
    private readonly Texture2D? temporarySprites1Texture;
    private readonly Texture2D? birdsTexture;
    private readonly Texture2D? titleButtonsTexture;
    private readonly string resolvedFishDisplayName;
    private readonly BhfVisualPresetDefinition visualPreset;
    private readonly BhfInputManager inputManager;
    private readonly BhfSoundManager soundManager;
    private readonly string jumpBindingDisplayText;
    private readonly string barrierBindingDisplayText;
    private readonly string giveUpBindingDisplayText;
    private readonly string footerIntroText;
    private readonly string footerIntroDebugText;
    private readonly string footerPlayingText;
    private readonly string footerPlayingDebugText;
    private readonly string footerSuccessText;
    private readonly string footerFailureText;
    private readonly string footerFailureRetryText;
    private readonly string retryPromptTitleText;
    private readonly string retryPromptRetryText;
    private readonly string retryPromptGiveUpText;
    private readonly bool enableRetryOnFailure;
    private readonly int maxMinigameUiWidth;
    private readonly int maxMinigameUiHeight;
    private readonly BhfBeatGridClock beatGridClock;
    private readonly BhfBeatIndicatorConfig beatIndicatorConfig;
    private readonly List<BhfFallingOrb> activeOrbs;
    private readonly HashSet<long> spawnedOrbHitSteps;
    private readonly List<BhfScheduledRedOrb> scheduledRedOrbs;
    private readonly List<BhfWaveObstacle> activeWaves;
    private readonly List<BhfScheduledRedOrb> redScheduleBuffer;
    private readonly List<BhfFallingOrb> redActiveOrbBuffer;
    private readonly List<BhfWaveObstacle> waveSpawnBuffer;
    private BhfTreasureChest? activeTreasureChest;
    private long? scheduledTreasureHitStep;
    private bool treasureResolvedCollected;
    private bool treasureResolutionLocked;
    private bool perfectCatchActive;
    private bool successPerfectCelebration;
    private bool successTreasureCelebration;
    private bool successTreasureAutoAwardedBeforeSpawn;
    private int successHoldDurationMs;

    private BulletHellFishingMenuState state;
    private int stateElapsedMs;
    private bool completionQueued;
    private bool retryPromptSelectRetry;
    private bool introVsCuePlayed;
    private bool introStartCuePlayed;
    private int jumpPreviewFlashMs;
    private float playerBarCenterX;
    private float playerBarVisualCenterX;
    private float playerBarVisualVelocityX;
    private bool playerBarInitialized;
    private BhfJumpState jumpState;
    private int jumpElapsedMs;
    private float currentJumpOffsetPx;
    private float fishCenterX;
    private float fishMoveDirection;
    private bool fishMovementInitialized;
    private int currentScore;
    private int collectedOrbCount;
    private int missedOrbCount;
    private int redCollectedOrbCount;
    private int waveHitCount;
    private int waveSpawnElapsedMs;
    private int nextWaveSpawnDelayMs;
    private bool nextWaveSpawnsFromLeft;
    private float currentFishRenderCenterY;
    private bool fishRenderYInitialized;
    private int introPlayerFrame;
    private readonly BhfDebugSessionOptions? debugOptions;
    private readonly BhfEquipmentEffectProfile equipmentEffects;
    private int challengeBaitRemainingFishCount;
    private int barrierActiveRemainingMs;
    private int barrierCooldownRemainingMs;
    private readonly int barrierDurationMs;
    private readonly int barrierCooldownMs;
    private bool encounterMusicStarted;
    private Rectangle cachedPlayAreaRect;
    private Rectangle cachedFooterRect;
    private Rectangle cachedFishBandRect;
    private Rectangle cachedFishMovementBoundsRect;
    private Rectangle cachedPlayerBarTrackRect;
    private Rectangle cachedIntroStageRect;
    private Rectangle cachedInfoPanelRect;

    // ----------------------------
    // 釣り竿・釣果情報・解決済み設定を受け取り、ミニゲーム本体を初期化する。
    // ----------------------------
    public BulletHellFishingMenu(FishingRod fishingRod, EncounterSnapshot snapshot, VanillaFishingResultDispatcher resultDispatcher, string replaceSource, BhfResolvedEncounterConfiguration? resolvedConfig = null, BhfDebugSessionOptions? debugOptions = null)
        : base(0, 0, 0, 0, showUpperRightCloseButton: true)
    {
        this.fishingRod = fishingRod;
        this.snapshot = snapshot;
        this.resultDispatcher = resultDispatcher;
        this.replaceSource = replaceSource;
        this.resolvedConfig = resolvedConfig ?? CreateFallbackResolvedConfig(snapshot);
        this.debugOptions = debugOptions;
        this.equipmentEffects = BhfEquipmentEffectResolver.Resolve(fishingRod, snapshot, this.resolvedConfig, debugOptions);
        this.barTuning = ApplyDifficultyToBarTuning(this.equipmentEffects.BarTuning, this.resolvedConfig);
        this.state = BulletHellFishingMenuState.Intro;
        this.resolvedFishSprite = FishingVisualAssetResolver.TryResolveFishSprite(snapshot);
        this.resolvedTreasureSprite = snapshot.HasTreasure ? FishingVisualAssetResolver.ResolveTreasureSprite(snapshot.IsGoldenTreasure) : null;
        this.resolvedFishDisplayName = FishingVisualAssetResolver.ResolveFishDisplayName(snapshot);
        this.junimoTexture = this.TryLoadJunimoTexture();
        this.fireballTexture = this.TryLoadFireballTexture();
        this.projectileTexture = this.TryLoadProjectileTexture();
        this.mineCartTexture = this.TryLoadMineCartTexture();
        this.visualPreset = BhfVisualPresetCatalog.Resolve(this.resolvedConfig.PresetId);
        this.backgroundTexture = this.TryLoadBackgroundTexture(this.visualPreset.BackgroundTextureAssetName);
        this.temporarySprites1Texture = this.TryLoadTemporarySprites1Texture();
        this.birdsTexture = this.TryLoadBirdsTexture();
        this.titleButtonsTexture = this.TryLoadTitleButtonsTexture();
        ModConfig runtimeConfig = ModEntry.Instance?.Config ?? new ModConfig();
        runtimeConfig.NormalizeInputBindings();
        this.inputManager = new BhfInputManager(runtimeConfig);
        this.enableRetryOnFailure = runtimeConfig.EnableRetryOnFailure;
        this.maxMinigameUiWidth = runtimeConfig.MaxMinigameUiWidth;
        this.maxMinigameUiHeight = runtimeConfig.MaxMinigameUiHeight;
        this.soundManager = new BhfSoundManager(runtimeConfig, ModEntry.Instance?.Helper.DirectoryPath);
        string unassignedLabel = this.Translate("ui.input.unassigned");
        this.jumpBindingDisplayText = this.inputManager.GetJumpBindingDisplay(unassignedLabel);
        this.barrierBindingDisplayText = this.inputManager.GetBarrierBindingDisplay(this.Translate("ui.input.mouse_left"), unassignedLabel);
        this.giveUpBindingDisplayText = this.inputManager.GetGiveUpBindingDisplay(unassignedLabel);
        this.footerIntroText = this.Translate("ui.footer.intro", new { giveUp = this.giveUpBindingDisplayText });
        this.footerIntroDebugText = this.Translate("ui.footer.intro.debug", new { giveUp = this.giveUpBindingDisplayText });
        this.footerPlayingText = this.Translate("ui.footer.playing", new { barrier = this.barrierBindingDisplayText, jump = this.jumpBindingDisplayText, giveUp = this.giveUpBindingDisplayText });
        this.footerPlayingDebugText = this.Translate("ui.footer.playing.debug", new { barrier = this.barrierBindingDisplayText, jump = this.jumpBindingDisplayText, giveUp = this.giveUpBindingDisplayText });
        this.footerSuccessText = this.Translate("ui.footer.success");
        this.footerFailureText = this.Translate("ui.footer.failure");
        this.footerFailureRetryText = this.Translate("ui.footer.failure.retry", new { giveUp = this.giveUpBindingDisplayText });
        this.retryPromptTitleText = this.Translate("ui.retry_prompt.title");
        this.retryPromptRetryText = this.Translate("ui.retry_prompt.retry");
        this.retryPromptGiveUpText = this.Translate("ui.retry_prompt.give_up");
        this.barrierDurationMs = System.Math.Max(0, this.resolvedConfig.BarrierDurationMs);
        this.barrierCooldownMs = System.Math.Max(0, this.resolvedConfig.BarrierCooldownMs);
        BhfBeatGridDivision resolvedDivision = ParseBeatDivision(this.resolvedConfig.InitialBeatDivision);
        this.beatGridClock = new BhfBeatGridClock(this.resolvedConfig.InitialBpm > 0f ? this.resolvedConfig.InitialBpm : PreviewBeatGridBpm, resolvedDivision);
        this.beatIndicatorConfig = BhfBeatIndicatorConfig.DefaultTopRight();
        this.playerBarCenterX = 0f;
        this.playerBarVisualCenterX = 0f;
        this.playerBarVisualVelocityX = 0f;
        this.playerBarInitialized = false;
        this.jumpState = BhfJumpState.Grounded;
        this.jumpElapsedMs = 0;
        this.currentJumpOffsetPx = 0f;
        this.fishCenterX = 0f;
        this.fishMoveDirection = 1f;
        this.fishMovementInitialized = false;
        this.activeOrbs = new List<BhfFallingOrb>();
        this.spawnedOrbHitSteps = new HashSet<long>();
        this.scheduledRedOrbs = new List<BhfScheduledRedOrb>();
        this.activeWaves = new List<BhfWaveObstacle>();
        this.redScheduleBuffer = new List<BhfScheduledRedOrb>(MaxBufferedRedOrbSchedules);
        this.redActiveOrbBuffer = new List<BhfFallingOrb>(12);
        this.waveSpawnBuffer = new List<BhfWaveObstacle>(4);
        this.waveSpawnElapsedMs = 0;
        this.nextWaveSpawnDelayMs = WaveSpawnIntervalMs;
        this.nextWaveSpawnsFromLeft = true;
        this.currentFishRenderCenterY = 0f;
        this.fishRenderYInitialized = false;
        this.introPlayerFrame = PlayerVisualRenderer.GetRandomIntroFrame(Game1.random);
        PlayerVisualRenderer.PrimeIntroTexture(Game1.player, this.introPlayerFrame);
        this.activeTreasureChest = null;
        this.scheduledTreasureHitStep = null;
        this.treasureResolvedCollected = false;
        this.treasureResolutionLocked = false;
        this.challengeBaitRemainingFishCount = this.equipmentEffects.ChallengeBaitStartCount;
        this.perfectCatchActive = true;
        this.successPerfectCelebration = false;
        this.successTreasureCelebration = false;
        this.successTreasureAutoAwardedBeforeSpawn = false;
        this.successHoldDurationMs = SuccessHoldDurationMs;
        this.RecalculateBounds();
        this.initializeUpperRightCloseButton();
        this.InitializeEncounterRuntime();
        if (this.IsDebugPreviewMode)
            this.ChangeState(BulletHellFishingMenuState.Playing);
    }

    private bool IsDebugSession => this.debugOptions?.IsEnabled == true;

    private bool IsDebugDemoPlaySession => this.IsDebugSession && this.debugOptions?.LaunchMode == BhfDebugLaunchMode.DemoPlay;

    private bool IsDebugCompletionSuppressed => this.IsDebugSession && this.debugOptions?.PreventCompletion == true;

    private bool IsDebugPreviewMode => this.IsDebugSession && this.debugOptions?.LaunchMode != BhfDebugLaunchMode.DemoPlay;

    // ----------------------------
    // 画面サイズが変わった時にレイアウトを作り直す。
    // ----------------------------
    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        this.RecalculateBounds();
        this.initializeUpperRightCloseButton();
        this.InitializeEncounterRuntime();
        if (this.IsDebugPreviewMode)
            this.ChangeState(BulletHellFishingMenuState.Playing);
    }

    // ----------------------------
    // 経過時間と入力に応じて画面の状態を更新する。
    // ----------------------------
    public override void update(GameTime time)
    {
        base.update(time);

        if (this.state is BulletHellFishingMenuState.Closed)
            return;

        this.inputManager.Update();
        this.soundManager.Update();
        if (this.jumpPreviewFlashMs > 0)
            this.jumpPreviewFlashMs = Math.Max(0, this.jumpPreviewFlashMs - time.ElapsedGameTime.Milliseconds);

        if (this.barrierActiveRemainingMs > 0)
            this.barrierActiveRemainingMs = Math.Max(0, this.barrierActiveRemainingMs - time.ElapsedGameTime.Milliseconds);
        if (this.barrierCooldownRemainingMs > 0)
            this.barrierCooldownRemainingMs = Math.Max(0, this.barrierCooldownRemainingMs - time.ElapsedGameTime.Milliseconds);

        this.stateElapsedMs += time.ElapsedGameTime.Milliseconds;
        this.UpdateJumpState(time.ElapsedGameTime);

        this.HandleReservedInput();

        switch (this.state)
        {
            case BulletHellFishingMenuState.Intro:
                this.UpdateIntroState();
                break;

            case BulletHellFishingMenuState.Playing:
                this.UpdateEncounterRuntime(time.ElapsedGameTime);
                if (!this.isCenteringBeforeStepStart)
                    this.beatGridClock.Update(time.ElapsedGameTime);
                this.UpdatePlayerBar(time.ElapsedGameTime);
                this.UpdateFishMovement(time.ElapsedGameTime);
                this.UpdateOrbSpawningAndMovement(time.ElapsedGameTime);
                this.UpdateWaveSpawningAndMovement(time.ElapsedGameTime);
                this.UpdateWaveCollisions();
                this.UpdateTreasureChest(time.ElapsedGameTime);
                this.UpdateDebugPreviewLooping();
                break;

            case BulletHellFishingMenuState.Success:
                if (this.stateElapsedMs >= this.successHoldDurationMs)
                    this.FinishSuccess();
                break;

            case BulletHellFishingMenuState.Failure:
                if (!this.IsRetryPromptVisible && this.stateElapsedMs >= FailureHoldDurationMs)
                    this.FinishFailure();
                break;
        }
    }

    // ----------------------------
    // 左クリック入力を受け取った時の処理を行う。
    // ----------------------------
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.IsRetryPromptVisible)
        {
            if (this.upperRightCloseButton is not null && this.upperRightCloseButton.containsPoint(x, y))
            {
                this.ConfirmFailureSelection(retry: false);
                return;
            }

            if (this.GetRetryButtonBounds().Contains(x, y))
            {
                this.retryPromptSelectRetry = true;
                this.ConfirmFailureSelection(retry: true);
                return;
            }

            if (this.GetGiveUpButtonBounds().Contains(x, y))
            {
                this.retryPromptSelectRetry = false;
                this.ConfirmFailureSelection(retry: false);
                return;
            }

            return;
        }

        if (this.upperRightCloseButton is not null && this.upperRightCloseButton.containsPoint(x, y))
        {
            Game1.playSound("bigDeSelect");
            this.QueueFailure();
            return;
        }

        if (this.state == BulletHellFishingMenuState.Playing && this.inputManager.CanTriggerBarrierWithLeftClick())
        {
            this.TryActivateBarrier();
            return;
        }

        base.receiveLeftClick(x, y, playSound);
    }

    // ----------------------------
    // キー入力を受け取った時の処理を行う。
    // ----------------------------
    public override void receiveKeyPress(Keys key)
    {
        if (this.IsRetryPromptVisible)
        {
            if (this.HandleRetryPromptKeyPress(key))
                return;
        }

        if (key == Keys.E)
            return;

        if (this.IsDebugSession && key == Keys.Back)
        {
            Game1.playSound("bigDeSelect");
            this.TryReturnToDebugLauncher();
            return;
        }

        if (this.inputManager.IsGiveUpKey(key))
        {
            this.HandleCancelButtonPress();
            return;
        }

        if (this.inputManager.IsReservedKey(key))
            return;

        base.receiveKeyPress(key);
    }

    // ----------------------------
    // ゲームパッド入力に応じて導入・プレイ中・リトライ確認の操作を処理する。
    // ----------------------------
    public override void receiveGamePadButton(Buttons button)
    {
        if (this.IsRetryPromptVisible)
        {
            if (this.HandleRetryPromptGamePadButton(button))
                return;
        }

        if (this.inputManager.IsGiveUpButton(button))
        {
            this.HandleCancelButtonPress();
            return;
        }

        if (this.inputManager.IsReservedButton(button))
            return;

        base.receiveGamePadButton(button);
    }

    // ----------------------------
    // 受け取った入力やイベントに応じて処理する。
    // ----------------------------
    private void HandleCancelButtonPress()
    {
        if (this.state is BulletHellFishingMenuState.Closed or BulletHellFishingMenuState.Success or BulletHellFishingMenuState.Failure)
            return;

        Game1.playSound("bigDeSelect");
        this.QueueFailure();
    }

    // ----------------------------
    // 現在の画面状態を描画する。
    // ----------------------------
    public override void draw(SpriteBatch b)
    {
        IClickableMenu.drawTextureBox(
            b,
            this.xPositionOnScreen,
            this.yPositionOnScreen,
            this.width,
            this.height,
            Color.White);

        Rectangle playAreaRect = this.GetPlayAreaRect();
        Rectangle footerRect = this.cachedFooterRect;

        b.Draw(Game1.staminaRect, playAreaRect, new Color(10, 20, 31));
        b.Draw(Game1.staminaRect, footerRect, new Color(36, 73, 118));

        this.DrawPlayArea(b, playAreaRect);
        this.DrawFooter(b, footerRect);
        this.DrawFailureRetryPrompt(b);

        this.upperRightCloseButton?.draw(b);
        this.drawMouse(b);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawPlayArea(SpriteBatch b, Rectangle playAreaRect)
    {
        Rectangle fishBandRect = this.cachedFishBandRect;
        Rectangle playerBarTrackRect = this.GetPlayerBarTrackRect(playAreaRect);
        Rectangle playerBarRect = this.GetPlayerBarRect(playAreaRect);
        Rectangle playerBarVisualRect = this.GetPlayerBarVisualRect(playAreaRect);
        Rectangle fishMovementBounds = this.GetFishMovementBoundsRect(fishBandRect);
        Rectangle introStageRect = this.cachedIntroStageRect;
        Rectangle infoPanelRect = this.cachedInfoPanelRect;
        this.DrawPlayAreaBackground(b, playAreaRect);
        this.DrawPlayerCatchBar(b, playerBarTrackRect, playerBarVisualRect);
        this.DrawProgressIndicator(b, playAreaRect);

        BhfInputSnapshot inputSnapshot = this.inputManager.CurrentSnapshot;

        this.DrawIntroOverlay(b, introStageRect, infoPanelRect);
        this.DrawSuccessCelebrationOverlay(b, playAreaRect);

        if (ShowInfoPanelDebugOverlay)
        {
            float previewOrbSpeed = this.GetPreviewOrbSpeedPxPerSecond();
            double previewSpawnLeadMs = this.GetPreviewSpawnLeadMs(playAreaRect, fishBandRect, playerBarTrackRect);
            string snapshotText = $@"Fish: {this.resolvedFishDisplayName}
Fish ID: {this.snapshot.FishId}
Size: {this.snapshot.FishSize}  Quality: {this.snapshot.FishQuality}
Difficulty: {this.snapshot.FishDifficulty}
Treasure: {this.snapshot.HasTreasure}  Perfect: {this.snapshot.WasPerfect}
Resolved NumCaught: {this.snapshot.ResolveNumCaught()}
Challenge Count: {this.GetChallengeBaitDebugLabel()}

Input Axis: {inputSnapshot.HorizontalAxis:0.00}
Intent: {inputSnapshot.HorizontalIntent}
Jump Held: {inputSnapshot.JumpHeld}
Jump Pressed: {inputSnapshot.JumpPressed}
Beat BPM: {this.beatGridClock.Bpm:0}
Beat Div: {this.FormatBeatDivisionLabel(this.beatGridClock.Division)}
Setup: {this.activeRuntimeSetupId ?? this.resolvedConfig.InitialSetupId ?? "(none)"}
Beat Step: {this.beatGridClock.CurrentStepOneBased}/{this.beatGridClock.StepsPerBar}
Coin Speed: {previewOrbSpeed:0.0}px/s
Hit Timing Lead: {previewSpawnLeadMs:0}ms
Coin Landing Width: {this.GetBlueOrbLandingBoundsRect(playerBarTrackRect).Width}px
Coin Hit Width: {this.GetPlayerBarCollisionRect(playerBarRect).Width}px  Bullet Core: {this.GetPlayerBarHazardCollisionRect(playerBarRect).Width}px
Active Orbs: {this.activeOrbs.Count}
Treasure State: {this.GetTreasureStateLabel()}
Score: {this.currentScore}
Coins Collected: {this.collectedOrbCount}  Coins Missed: {this.missedOrbCount}
Bullet Hits: {this.redCollectedOrbCount}  Bird Hits: {this.waveHitCount}
Catch Score: {this.GetCatchScoreTarget()}  Escape Score: {this.GetEscapeScoreTarget()}
Fish Height: Fixed
Jump State: {this.jumpState}
Bird Immune: {this.IsWaveCollisionSuppressed}
Orb Collect: {this.CanCollectOrbDuringJump}";

            b.Draw(Game1.staminaRect, infoPanelRect, new Color(29, 46, 66));
            Utility.drawTextWithShadow(
                b,
                Game1.parseText(snapshotText, Game1.smallFont, infoPanelRect.Width - 20),
                Game1.smallFont,
                new Vector2(infoPanelRect.X + 10, infoPanelRect.Y + 10),
                new Color(216, 229, 240));
        }

        if (this.state == BulletHellFishingMenuState.Playing)
        {
            this.DrawFishMovementPreview(b, playAreaRect, fishBandRect, fishMovementBounds, playerBarTrackRect);
            this.DrawOrbPreview(b, fishBandRect, playerBarTrackRect, playerBarRect);
            this.DrawSonarPreview(b, playerBarTrackRect);
            this.DrawTreasureChestPreview(b, playerBarTrackRect);
            this.DrawWavePreview(b, playerBarTrackRect);
            this.DrawInputFoundationPreview(b, playAreaRect, inputSnapshot, playerBarRect, playerBarTrackRect);
            if (ShowBeatGridDebugOverlay)
                this.DrawBeatGridPreview(b, playAreaRect, fishBandRect, playerBarTrackRect);
            if (ShowBeatIndicatorOverlay)
                this.DrawBeatIndicator(b, playAreaRect);
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawProgressIndicator(SpriteBatch b, Rectangle playAreaRect)
    {
        Rectangle frameRect = new(playAreaRect.X + 36, playAreaRect.Y + 10, playAreaRect.Width - 72, 22);
        Rectangle innerRect = new(frameRect.X + 3, frameRect.Y + 3, frameRect.Width - 6, frameRect.Height - 6);
        Rectangle centerLine = new(innerRect.Center.X - 1, innerRect.Y, 2, innerRect.Height);
        float normalized = this.GetProgressNormalized();
        int markerX = innerRect.X + (int)System.MathF.Round(normalized * innerRect.Width);

        b.Draw(Game1.staminaRect, frameRect, new Color(19, 34, 52));
        b.Draw(Game1.staminaRect, innerRect, new Color(33, 52, 74));
        b.Draw(Game1.staminaRect, new Rectangle(innerRect.X, innerRect.Y, innerRect.Width / 2, innerRect.Height), new Color(116, 51, 51, 120));
        b.Draw(Game1.staminaRect, new Rectangle(innerRect.Center.X, innerRect.Y, innerRect.Width / 2, innerRect.Height), new Color(51, 95, 133, 120));
        b.Draw(Game1.staminaRect, centerLine, new Color(255, 255, 255, 70));

        if (markerX > innerRect.Center.X)
        {
            Rectangle positiveFill = new(innerRect.Center.X, innerRect.Y + 2, System.Math.Max(1, markerX - innerRect.Center.X), System.Math.Max(4, innerRect.Height - 4));
            b.Draw(Game1.staminaRect, positiveFill, new Color(88, 156, 231));
        }
        else if (markerX < innerRect.Center.X)
        {
            Rectangle negativeFill = new(markerX, innerRect.Y + 2, System.Math.Max(1, innerRect.Center.X - markerX), System.Math.Max(4, innerRect.Height - 4));
            b.Draw(Game1.staminaRect, negativeFill, new Color(214, 86, 86));
        }

        Rectangle markerRect = new(markerX - 3, frameRect.Y - 2, 6, frameRect.Height + 4);
        b.Draw(Game1.staminaRect, markerRect, new Color(247, 236, 191));
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawSuccessCelebrationOverlay(SpriteBatch b, Rectangle playAreaRect)
    {
        if (this.state != BulletHellFishingMenuState.Success)
            return;

        float totalDuration = System.Math.Max(1, this.successHoldDurationMs);
        float progress = MathHelper.Clamp(this.stateElapsedMs / totalDuration, 0f, 1f);
        float fadeIn = MathUtil.EaseOutCubic(System.Math.Min(1f, progress / 0.18f));
        float fadeOut = progress <= 0.84f ? 1f : 1f - MathUtil.EaseOutCubic((progress - 0.84f) / 0.16f);
        float alpha = MathHelper.Clamp(fadeIn * fadeOut, 0f, 1f);
        if (alpha <= 0.01f)
            return;

        float pulse = 1f + (0.035f * System.MathF.Sin((float)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 85d)));
        Rectangle overlayRect = new(playAreaRect.X + 18, playAreaRect.Y + 52, playAreaRect.Width - 36, playAreaRect.Height - 104);
        b.Draw(Game1.staminaRect, overlayRect, new Color(7, 18, 36) * (0.32f * alpha));

        List<(string Text, Color Fill, Color Border, Color TextColor, bool DrawTreasureIcon, bool DrawAutoLabel)> banners = new();
        if (this.successPerfectCelebration)
        {
            banners.Add((
                this.Translate("ui.result.perfect"),
                new Color(79, 132, 221),
                new Color(228, 243, 255),
                new Color(255, 250, 214),
                false,
                false));
        }

        if (this.successTreasureCelebration)
        {
            banners.Add((
                this.Translate(this.successTreasureAutoAwardedBeforeSpawn ? "ui.result.treasure.early" : "ui.result.treasure"),
                new Color(187, 132, 28),
                new Color(255, 241, 167),
                new Color(255, 250, 214),
                true,
                this.successTreasureAutoAwardedBeforeSpawn));
        }

        if (banners.Count == 0)
            banners.Add((
                this.Translate("ui.result.catch"),
                new Color(72, 138, 88),
                new Color(209, 244, 208),
                Color.White,
                false,
                false));

        int bannerWidth = System.Math.Min(playAreaRect.Width - 180, 520);
        int bannerHeight = 76;
        int spacing = 18;
        int totalHeight = (bannerHeight * banners.Count) + (spacing * (banners.Count - 1));
        int startY = playAreaRect.Center.Y - (totalHeight / 2);

        for (int i = 0; i < banners.Count; i++)
        {
            var banner = banners[i];
            Rectangle bannerRect = new(playAreaRect.Center.X - (bannerWidth / 2), startY + (i * (bannerHeight + spacing)), bannerWidth, bannerHeight);
            this.DrawCelebrationBanner(b, bannerRect, banner.Text, banner.Fill, banner.Border, banner.TextColor, alpha, pulse, banner.DrawTreasureIcon, banner.DrawAutoLabel);
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawCelebrationBanner(SpriteBatch b, Rectangle bannerRect, string text, Color fillColor, Color borderColor, Color textColor, float alpha, float pulse, bool drawTreasureIcon, bool drawAutoLabel)
    {
        Rectangle shadowRect = new(bannerRect.X, bannerRect.Y + 4, bannerRect.Width, bannerRect.Height);
        b.Draw(Game1.staminaRect, shadowRect, new Color(0, 0, 0) * (0.20f * alpha));
        b.Draw(Game1.staminaRect, bannerRect, fillColor * (0.88f * alpha));
        b.Draw(Game1.staminaRect, new Rectangle(bannerRect.X, bannerRect.Y, bannerRect.Width, 3), borderColor * alpha);
        b.Draw(Game1.staminaRect, new Rectangle(bannerRect.X, bannerRect.Bottom - 3, bannerRect.Width, 3), borderColor * (0.75f * alpha));
        b.Draw(Game1.staminaRect, new Rectangle(bannerRect.X, bannerRect.Y, 3, bannerRect.Height), borderColor * (0.65f * alpha));
        b.Draw(Game1.staminaRect, new Rectangle(bannerRect.Right - 3, bannerRect.Y, 3, bannerRect.Height), borderColor * (0.65f * alpha));

        if (drawTreasureIcon && this.resolvedTreasureSprite is not null)
        {
            Vector2 iconPosition = new(bannerRect.X + 54, bannerRect.Center.Y + (drawAutoLabel ? -4f : 0f));
            b.Draw(
                this.resolvedTreasureSprite.Texture,
                iconPosition + new Vector2(0f, 2f),
                this.resolvedTreasureSprite.SourceRect,
                new Color(0, 0, 0, (int)(70 * alpha)),
                0f,
                this.resolvedTreasureSprite.Origin,
                2.2f * pulse,
                SpriteEffects.None,
                0.92f);

            b.Draw(
                this.resolvedTreasureSprite.Texture,
                iconPosition,
                this.resolvedTreasureSprite.SourceRect,
                Color.White * alpha,
                0f,
                this.resolvedTreasureSprite.Origin,
                2.2f * pulse,
                SpriteEffects.None,
                0.93f);
        }

        if (drawTreasureIcon)
        {
            Utility.drawTextWithShadow(
                b,
                text,
                Game1.dialogueFont,
                new Vector2(bannerRect.X + 98, bannerRect.Y + 12),
                textColor * alpha);
        }
        else
        {
            Vector2 textSize = Game1.dialogueFont.MeasureString(text);
            Utility.drawTextWithShadow(
                b,
                text,
                Game1.dialogueFont,
                new Vector2(bannerRect.Center.X - (textSize.X / 2f), bannerRect.Center.Y - (textSize.Y / 2f)),
                textColor * alpha);
        }

        if (!drawTreasureIcon)
            this.DrawCelebrationSparkles(b, bannerRect, alpha);

        if (drawAutoLabel)
        {
            string subText = this.Translate("ui.result.treasure.early.sub");
            Utility.drawTextWithShadow(
                b,
                subText,
                Game1.smallFont,
                new Vector2(bannerRect.X + 98, bannerRect.Y + 44),
                new Color(255, 245, 210) * alpha);
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawCelebrationSparkles(SpriteBatch b, Rectangle bannerRect, float alpha)
    {
        if (this.temporarySprites1Texture is null)
            return;

        int frameIndex = (int)((Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 75d) % TemporarySparkleSourceRects.Length);
        Rectangle sourceRect = TemporarySparkleSourceRects[frameIndex];
        Vector2 leftPosition = new(bannerRect.X + 36, bannerRect.Center.Y);
        Vector2 rightPosition = new(bannerRect.Right - 36, bannerRect.Center.Y);

        this.DrawCelebrationSparkle(b, leftPosition, sourceRect, alpha);
        this.DrawCelebrationSparkle(b, rightPosition, sourceRect, alpha);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawCelebrationSparkle(SpriteBatch b, Vector2 position, Rectangle sourceRect, float alpha)
    {
        if (this.temporarySprites1Texture is null)
            return;

        b.Draw(
            this.temporarySprites1Texture,
            position,
            sourceRect,
            new Color(255, 242, 170) * alpha,
            0f,
            new Vector2(sourceRect.Width / 2f, sourceRect.Height / 2f),
            2.1f,
            SpriteEffects.None,
            0.94f);
    }

    // ----------------------------
    // 再生を開始する。
    // ----------------------------
    private void PlayPerfectCelebrationCue()
    {
        try
        {
            Game1.playSound("discoverMineral");
        }
        catch
        {
            Game1.playSound("coin");
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawPlayAreaBackground(SpriteBatch b, Rectangle playAreaRect)
    {
        int horizonY = playAreaRect.Y + (playAreaRect.Height / 2) - 6;
        Rectangle upperRect = new(playAreaRect.X, playAreaRect.Y, playAreaRect.Width, System.Math.Max(0, horizonY - playAreaRect.Y));
        Rectangle lowerRect = new(playAreaRect.X, horizonY, playAreaRect.Width, System.Math.Max(0, playAreaRect.Bottom - horizonY));

        if (upperRect.Width > 0 && upperRect.Height > 0)
            b.Draw(Game1.staminaRect, upperRect, this.visualPreset.BackgroundTopColor);

        if (lowerRect.Width > 0 && lowerRect.Height > 0)
            b.Draw(Game1.staminaRect, lowerRect, this.visualPreset.BackgroundBottomColor);

        Rectangle horizonBandRect = new(playAreaRect.X, horizonY - 2, playAreaRect.Width, 4);
        if (horizonBandRect.Width > 0 && horizonBandRect.Height > 0)
            b.Draw(Game1.staminaRect, horizonBandRect, this.visualPreset.BackgroundHorizonColor);

        if (this.backgroundTexture is not null)
        {
            Rectangle sourceRect = GetCoverSourceRect(this.backgroundTexture, new Point(playAreaRect.Width, playAreaRect.Height));
            b.Draw(this.backgroundTexture, playAreaRect, sourceRect, this.visualPreset.BackgroundTileTint);
        }
        else if (this.mineCartTexture is not null)
        {
            Rectangle sourceRect = new(
                this.visualPreset.BackgroundSourceX,
                this.visualPreset.BackgroundSourceY,
                MineCartBackgroundSourceWidth,
                MineCartBackgroundSourceHeight);

            int tileWidth = MineCartBackgroundSourceWidth * MineCartBackgroundScale;
            int tileHeight = MineCartBackgroundSourceHeight * MineCartBackgroundScale;
            int drawY = playAreaRect.Bottom - tileHeight;
            double totalMs = Game1.currentGameTime.TotalGameTime.TotalMilliseconds;
            int scrollOffset = (int)(totalMs / 60d) % tileWidth;

            for (int drawX = playAreaRect.X - tileWidth - scrollOffset; drawX < playAreaRect.Right + tileWidth; drawX += tileWidth)
            {
                Rectangle destRect = new(drawX, drawY, tileWidth, tileHeight);
                Rectangle visibleDestRect = Rectangle.Intersect(destRect, playAreaRect);
                if (visibleDestRect.Width <= 0 || visibleDestRect.Height <= 0)
                    continue;

                int cropLeft = visibleDestRect.X - destRect.X;
                int cropTop = visibleDestRect.Y - destRect.Y;
                int cropRight = destRect.Right - visibleDestRect.Right;
                int cropBottom = destRect.Bottom - visibleDestRect.Bottom;

                Rectangle visibleSourceRect = new(
                    sourceRect.X + cropLeft / MineCartBackgroundScale,
                    sourceRect.Y + cropTop / MineCartBackgroundScale,
                    sourceRect.Width - (cropLeft / MineCartBackgroundScale) - (cropRight / MineCartBackgroundScale),
                    sourceRect.Height - (cropTop / MineCartBackgroundScale) - (cropBottom / MineCartBackgroundScale));

                if (visibleSourceRect.Width <= 0 || visibleSourceRect.Height <= 0)
                    continue;

                b.Draw(this.mineCartTexture, visibleDestRect, visibleSourceRect, this.visualPreset.BackgroundTileTint);
            }
        }

        b.Draw(Game1.staminaRect, playAreaRect, this.visualPreset.BackgroundShadeColor);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawIntroOverlay(SpriteBatch b, Rectangle introStageRect, Rectangle infoPanelRect)
    {
        if (this.state == BulletHellFishingMenuState.Intro)
        {
            this.DrawIntroBackdropBand(b, introStageRect);
            this.DrawIntroPlayerAnimation(b, introStageRect);
            this.DrawIntroFishAnimation(b, introStageRect);
            this.DrawIntroVsOverlay(b, introStageRect);
        }

        if (this.resolvedTreasureSprite is not null)
        {
            Vector2 treasurePosition = new(infoPanelRect.Right - 30, infoPanelRect.Y + 24);
            b.Draw(
                this.resolvedTreasureSprite.Texture,
                treasurePosition,
                this.resolvedTreasureSprite.SourceRect,
                Color.White,
                0f,
                this.resolvedTreasureSprite.Origin,
                2.5f,
                SpriteEffects.None,
                0.87f);
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawIntroBackdropBand(SpriteBatch b, Rectangle introStageRect)
    {
        Rectangle bandRect = new(
            introStageRect.X + 4,
            introStageRect.Y + 40,
            introStageRect.Width - 8,
            introStageRect.Height - 40);

        b.Draw(Game1.staminaRect, bandRect, new Color(0, 0, 0, 170));
        b.Draw(Game1.staminaRect, new Rectangle(bandRect.X, bandRect.Y, bandRect.Width, 2), new Color(255, 255, 255, 26));
        b.Draw(Game1.staminaRect, new Rectangle(bandRect.X, bandRect.Bottom - 2, bandRect.Width, 2), new Color(255, 255, 255, 20));
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawIntroPlayerAnimation(SpriteBatch b, Rectangle introStageRect)
    {
        float progress = MathHelper.Clamp((float)this.stateElapsedMs / IntroTravelDurationMs, 0f, 1f);
        float eased = MathUtil.EaseOutCubic(progress);

        Rectangle destinationBounds = new(introStageRect.Center.X - 390, introStageRect.Y - 54, 360, 436);
        Rectangle animatedBounds = new(
            (int)MathHelper.Lerp(introStageRect.X - 320, destinationBounds.X, eased),
            destinationBounds.Y,
            destinationBounds.Width,
            destinationBounds.Height);

        PlayerVisualRenderer.DrawCurrentPlayerFullBody(b, Game1.player, animatedBounds, 0.885f, this.introPlayerFrame, emphasize: true);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawIntroFishAnimation(SpriteBatch b, Rectangle introStageRect)
    {
        float progress = MathHelper.Clamp((float)this.stateElapsedMs / IntroTravelDurationMs, 0f, 1f);
        float eased = MathUtil.EaseOutCubic(progress);

        float fishSizeMultiplier = this.GetIntroFishSizeMultiplier();
        int fishWidth = (int)System.MathF.Round(224f * fishSizeMultiplier);
        int fishHeight = (int)System.MathF.Round(224f * fishSizeMultiplier);
        Rectangle destinationBounds = new(introStageRect.Center.X + 86, introStageRect.Y + 42, fishWidth, fishHeight);
        Rectangle animatedBounds = new(
            (int)MathHelper.Lerp(introStageRect.Right + 180, destinationBounds.X, eased),
            destinationBounds.Y,
            destinationBounds.Width,
            destinationBounds.Height);

        if (this.resolvedFishSprite is not null)
        {
            Vector2 fishPosition = new(animatedBounds.Center.X, animatedBounds.Center.Y);
            float scaleX = (float)animatedBounds.Width / this.resolvedFishSprite.SourceRect.Width;
            float scaleY = (float)animatedBounds.Height / this.resolvedFishSprite.SourceRect.Height;
            float scale = MathF.Min(scaleX, scaleY);

            b.Draw(
                this.resolvedFishSprite.Texture,
                fishPosition + new Vector2(0f, 8f),
                this.resolvedFishSprite.SourceRect,
                new Color(0, 0, 0, 70),
                0f,
                this.resolvedFishSprite.Origin,
                scale,
                SpriteEffects.None,
                0.864f);

            b.Draw(
                this.resolvedFishSprite.Texture,
                fishPosition,
                this.resolvedFishSprite.SourceRect,
                Color.White,
                0f,
                this.resolvedFishSprite.Origin,
                scale,
                SpriteEffects.None,
                0.865f);
        }
        else
        {
            Rectangle fallbackRect = new(animatedBounds.X + 14, animatedBounds.Y + 18, animatedBounds.Width - 28, animatedBounds.Height - 36);
            b.Draw(Game1.staminaRect, fallbackRect, new Color(208, 86, 86));
        }

        if (this.snapshot.HasTreasure)
            this.DrawIntroTreasureAnimation(b, introStageRect, eased);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawIntroTreasureAnimation(SpriteBatch b, Rectangle introStageRect, float eased)
    {
        float fishSizeMultiplier = this.GetIntroFishSizeMultiplier();
        int treasureSize = (int)System.MathF.Round(88f * System.MathF.Max(0.9f, System.MathF.Min(1.2f, fishSizeMultiplier)));
        Rectangle destinationBounds = new(introStageRect.Center.X + 306, introStageRect.Y + 112, treasureSize, treasureSize);
        Rectangle animatedBounds = new(
            (int)MathHelper.Lerp(introStageRect.Right + 260, destinationBounds.X, eased),
            destinationBounds.Y,
            destinationBounds.Width,
            destinationBounds.Height);

        if (this.resolvedTreasureSprite is not null)
        {
            Vector2 treasurePosition = new(animatedBounds.Center.X, animatedBounds.Center.Y);
            float scaleX = (float)animatedBounds.Width / this.resolvedTreasureSprite.SourceRect.Width;
            float scaleY = (float)animatedBounds.Height / this.resolvedTreasureSprite.SourceRect.Height;
            float scale = MathF.Min(scaleX, scaleY);

            b.Draw(
                this.resolvedTreasureSprite.Texture,
                treasurePosition,
                this.resolvedTreasureSprite.SourceRect,
                Color.White,
                0f,
                this.resolvedTreasureSprite.Origin,
                scale,
                SpriteEffects.None,
                0.866f);
        }
        else
        {
            b.Draw(Game1.staminaRect, animatedBounds, new Color(179, 123, 44));
        }
    }

    // ----------------------------
    // 導入演出の進行と開始待ち入力を更新する。
    // ----------------------------
    private void UpdateIntroState()
    {
        if (this.stateElapsedMs >= IntroVsStartDelayMs && !this.introVsCuePlayed)
        {
            this.introVsCuePlayed = true;
            Game1.playSound("smallSelect");
        }

        if (this.stateElapsedMs >= IntroDurationMs)
        {
            this.PlayIntroStartCueIfNeeded();
            this.ChangeState(BulletHellFishingMenuState.Playing);
        }
    }

    // ----------------------------
    // 再生を開始する。
    // ----------------------------
    private void PlayIntroStartCueIfNeeded()
    {
        if (this.introStartCuePlayed)
            return;

        this.introStartCuePlayed = true;
        Game1.playSound("fishSlap");
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawIntroVsOverlay(SpriteBatch b, Rectangle introStageRect)
    {
        if (this.stateElapsedMs < IntroVsStartDelayMs)
            return;

        float localProgress = MathHelper.Clamp((float)(this.stateElapsedMs - IntroVsStartDelayMs) / (IntroDurationMs - IntroVsStartDelayMs), 0f, 1f);
        float eased = MathUtil.EaseOutCubic(localProgress);
        float pulse = 1f + (0.05f * MathF.Sin(localProgress * MathF.PI * 3f));

        Vector2 center = new(introStageRect.Center.X, introStageRect.Y + 88);
        string vsText = "VS";
        Vector2 textSize = Game1.dialogueFont.MeasureString(vsText);
        Vector2 textPosition = new(center.X - (textSize.X * 0.5f * pulse), center.Y - (textSize.Y * 0.5f * pulse));

        Rectangle backdrop = new(
            (int)(center.X - 92),
            (int)(center.Y - 42),
            184,
            84);

        b.Draw(Game1.staminaRect, backdrop, new Color(12, 18, 30) * (0.45f + (0.35f * eased)));
        b.Draw(Game1.staminaRect, new Rectangle(backdrop.X - 2, backdrop.Y - 2, backdrop.Width + 4, backdrop.Height + 4), new Color(255, 222, 130) * (0.14f + (0.18f * eased)));

        b.DrawString(
            Game1.dialogueFont,
            vsText,
            textPosition + new Vector2(3f, 3f),
            Color.Black * (0.55f + (0.2f * eased)),
            0f,
            Vector2.Zero,
            pulse,
            SpriteEffects.None,
            0.89f);

        b.DrawString(
            Game1.dialogueFont,
            vsText,
            textPosition,
            Color.Lerp(new Color(255, 239, 168), Color.White, eased),
            0f,
            Vector2.Zero,
            pulse,
            SpriteEffects.None,
            0.9f);

        Utility.drawTextWithShadow(
            b,
            "Get ready!",
            Game1.smallFont,
            new Vector2(center.X - 44, center.Y + 34),
            new Color(233, 242, 250));
    }

    // ----------------------------
    // 受け取った入力やイベントに応じて処理する。
    // ----------------------------
    private void HandleReservedInput()
    {
        BhfInputSnapshot inputSnapshot = this.inputManager.CurrentSnapshot;

        if (this.state == BulletHellFishingMenuState.Intro)
        {
            if (inputSnapshot.CancelPressed)
            {
                Game1.playSound("bigDeSelect");
                this.QueueFailure();
                return;
            }

            if (inputSnapshot.ConfirmPressed)
            {
                this.PlayIntroStartCueIfNeeded();
                this.ChangeState(BulletHellFishingMenuState.Playing);
                return;
            }

            return;
        }

        if (this.state != BulletHellFishingMenuState.Playing)
            return;

        if (inputSnapshot.CancelPressed)
        {
            Game1.playSound("bigDeSelect");
            this.QueueFailure();
            return;
        }

        if (inputSnapshot.BarrierPressed)
        {
            this.TryActivateBarrier();
        }

        if (inputSnapshot.JumpPressed)
        {
            this.BeginJump();
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawFishMovementPreview(SpriteBatch b, Rectangle playAreaRect, Rectangle fishBandRect, Rectangle fishMovementBounds, Rectangle playerBarTrackRect)
    {
        this.EnsureFishMovementInitialized(fishBandRect);

        if (ShowFishMovementLabel)
        {
            Utility.drawTextWithShadow(
                b,
                "Fish movement preview band",
                Game1.smallFont,
                new Vector2(fishBandRect.X + 8, fishBandRect.Y + 8),
                new Color(223, 235, 245));
        }

        if (ShowFishCenterGuide)
        {
            Rectangle fishCenterGuideRect = new(fishBandRect.Center.X - 1, fishBandRect.Y + 6, 2, fishBandRect.Height - 12);
            b.Draw(Game1.staminaRect, fishCenterGuideRect, new Color(255, 255, 255, 90));
        }

        float renderY = this.GetCurrentFishRenderCenterY(playAreaRect);

        if (this.resolvedFishSprite is not null)
        {
            Vector2 fishPosition = new(this.fishCenterX, renderY);
            float scaleX = 84f / this.resolvedFishSprite.SourceRect.Width;
            float scaleY = 84f / this.resolvedFishSprite.SourceRect.Height;
            float scale = MathF.Min(scaleX, scaleY);

            Vector2 shadowPosition = fishPosition + new Vector2(0f, 10f);
            b.Draw(
                this.resolvedFishSprite.Texture,
                shadowPosition,
                this.resolvedFishSprite.SourceRect,
                new Color(0, 0, 0, 70),
                0f,
                this.resolvedFishSprite.Origin,
                scale,
                SpriteEffects.None,
                0.86f);

            b.Draw(
                this.resolvedFishSprite.Texture,
                fishPosition,
                this.resolvedFishSprite.SourceRect,
                Color.White,
                0f,
                this.resolvedFishSprite.Origin,
                scale,
                SpriteEffects.None,
                0.861f);
        }
        else
        {
            Rectangle fallbackRect = new((int)this.fishCenterX - 26, (int)renderY - 18, 52, 36);
            b.Draw(Game1.staminaRect, fallbackRect, new Color(208, 86, 86));
        }

        if (ShowFishMovementLabel)
        {
            Utility.drawTextWithShadow(
                b,
                $"Fish X {this.fishCenterX:0.0}  Speed {this.GetFishMoveSpeedPxPerSecond():0.0}  Fixed Y {this.GetCurrentFishRenderCenterY(playAreaRect):0}",
                Game1.smallFont,
                new Vector2(fishBandRect.Right - 520, fishBandRect.Y + 8),
                new Color(223, 235, 245));
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawInputFoundationPreview(SpriteBatch b, Rectangle playAreaRect, BhfInputSnapshot inputSnapshot, Rectangle playerBarRect, Rectangle playerBarTrackRect)
    {
        Rectangle hazardCollisionPreviewRect = this.GetPlayerBarHazardCollisionRect(playerBarRect);
        this.DrawJunimoMarker(b, hazardCollisionPreviewRect, 0.868f);

        if (!ShowInputDebugOverlay)
            return;

        Rectangle axisTrackRect = new(playAreaRect.X + 240, playAreaRect.Bottom - 112, 240, 10);
        Rectangle axisCenterRect = new(axisTrackRect.Center.X - 1, axisTrackRect.Y - 6, 2, axisTrackRect.Height + 12);
        Rectangle axisCursorRect = new(
            axisTrackRect.Center.X - 6 + (int)(inputSnapshot.HorizontalAxis * (axisTrackRect.Width * 0.5f - 6)),
            axisTrackRect.Y - 4,
            12,
            axisTrackRect.Height + 8);

        b.Draw(Game1.staminaRect, axisTrackRect, new Color(55, 76, 102));
        b.Draw(Game1.staminaRect, axisCenterRect, new Color(255, 255, 255, 90));
        b.Draw(Game1.staminaRect, axisCursorRect, new Color(255, 215, 118));

        Utility.drawTextWithShadow(
            b,
            "Input + player bar preview: A/D, ←/→, D-pad, Left Stick, Space/X Jump",
            Game1.smallFont,
            new Vector2(axisTrackRect.X, axisTrackRect.Y - 24),
            new Color(223, 235, 245));

        Rectangle blueCollisionPreviewRect = this.GetPlayerBarCollisionRect(playerBarRect);
        b.Draw(Game1.staminaRect, blueCollisionPreviewRect, new Color(88, 156, 231, 56));

        Utility.drawTextWithShadow(
            b,
            $"BAR {playerBarRect.X},{playerBarRect.Y}  BLUE {blueCollisionPreviewRect.Width}x{blueCollisionPreviewRect.Height}  HAZARD {hazardCollisionPreviewRect.Width}x{hazardCollisionPreviewRect.Height}  JUMP {this.jumpState}",
            Game1.smallFont,
            new Vector2(axisTrackRect.X, axisTrackRect.Bottom + 10),
            new Color(223, 235, 245));

        if (this.jumpPreviewFlashMs > 0 || this.jumpState != BhfJumpState.Grounded)
        {
            Rectangle jumpBadgeRect = new(playAreaRect.Right - 232, playAreaRect.Bottom - 136, 174, 38);
            b.Draw(Game1.staminaRect, jumpBadgeRect, this.IsWaveCollisionSuppressed ? new Color(111, 185, 121) : new Color(95, 141, 197));
            Utility.drawTextWithShadow(
                b,
                this.IsWaveCollisionSuppressed ? "JUMP: BIRD IMMUNE" : $"JUMP: {this.jumpState}",
                Game1.smallFont,
                new Vector2(jumpBadgeRect.X + 12, jumpBadgeRect.Y + 10),
                Color.White);
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawBeatGridPreview(SpriteBatch b, Rectangle playAreaRect, Rectangle fishBandRect, Rectangle playerBarTrackRect)
    {
        Rectangle panelRect = new(playAreaRect.X + 34, fishBandRect.Bottom + 18, 360, 92);
        Rectangle gridRect = new(panelRect.X + 14, panelRect.Y + 38, panelRect.Width - 28, 18);
        int stepCount = this.beatGridClock.StepsPerBar;
        float cellWidth = gridRect.Width / (float)stepCount;

        b.Draw(Game1.staminaRect, panelRect, new Color(27, 47, 71));
        b.Draw(Game1.staminaRect, gridRect, new Color(47, 73, 103));

        for (int i = 0; i < stepCount; i++)
        {
            Rectangle cellRect = new(
                (int)MathF.Round(gridRect.X + (i * cellWidth)),
                gridRect.Y,
                Math.Max(1, (int)MathF.Ceiling(cellWidth) - 1),
                gridRect.Height);

            bool active = i == this.beatGridClock.CurrentStepInBar;

            Color baseColor = new Color(88, 156, 231);
            Color inactiveColor = new Color(61, 103, 156);
            Color cellColor = active ? baseColor : inactiveColor;

            if (active)
            {
                float pulse = 0.45f + (0.55f * (1f - this.beatGridClock.StepProgress));
                cellColor = Color.Lerp(new Color(255, 245, 206), cellColor, 1f - pulse);
            }

            b.Draw(Game1.staminaRect, cellRect, cellColor);

            string label = (i + 1).ToString();
            Vector2 labelSize = Game1.tinyFont.MeasureString(label);
            Vector2 labelPosition = new(
                cellRect.Center.X - (labelSize.X * 0.5f),
                cellRect.Bottom + 4f);

            b.DrawString(Game1.tinyFont, label, labelPosition, Color.White);
        }

        Utility.drawTextWithShadow(
            b,
            $"Beat Grid  BPM {this.beatGridClock.Bpm:0}  Division {this.FormatBeatDivisionLabel(this.beatGridClock.Division)}",
            Game1.smallFont,
            new Vector2(panelRect.X + 14, panelRect.Y + 10),
            new Color(223, 235, 245));

        float previewOrbSpeed = this.GetPreviewOrbSpeedPxPerSecond();
        double previewSpawnLeadMs = this.GetPreviewSpawnLeadMs(playAreaRect, fishBandRect, playerBarTrackRect);

        Utility.drawTextWithShadow(
            b,
            $"Coins hit on beat  Speed {previewOrbSpeed:0}px/s  Lead {previewSpawnLeadMs:0}ms",
            Game1.smallFont,
            new Vector2(panelRect.X + 14, panelRect.Y + 66),
            new Color(216, 229, 240));
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawBeatIndicator(SpriteBatch b, Rectangle playAreaRect)
    {
        BhfBeatIndicatorModule.Draw(
            b,
            playAreaRect,
            this.beatGridClock,
            this.beatIndicatorConfig,
            this.FormatBeatDivisionLabel(this.beatGridClock.Division));
    }

    // ----------------------------
    // 文言を表示用の形式へ整える。
    // ----------------------------
    private string FormatBeatDivisionLabel(BhfBeatGridDivision division)
    {
        return division switch
        {
            BhfBeatGridDivision.FourBeat => "4/4",
            BhfBeatGridDivision.SixteenthBeat => "16/16",
            _ => "8/8",
        };
    }

    // ----------------------------
    // プレビュー用の落下物速度を取得する。
    // ----------------------------
    private float GetPreviewOrbSpeedPxPerSecond()
    {
        return this.GetOrbSpeedPxPerSecond(BhfOrbKind.Blue);
    }

    // ----------------------------
    // 落下物の移動速度を取得する。
    // ----------------------------
    private float GetOrbSpeedPxPerSecond(BhfOrbKind kind)
    {
        float baseSpeed = BhfOrbTimingCalculator.GetOrbSpeedPxPerSecond(this.beatGridClock.Bpm);
        float multiplier = kind == BhfOrbKind.Red ? 1f : 1f;
        return baseSpeed * multiplier;
    }

    // ----------------------------
    // プレビュー表示用の出現先行時間(ms)を計算する。
    // ----------------------------
    private double GetPreviewSpawnLeadMs(Rectangle playAreaRect, Rectangle fishBandRect, Rectangle playerBarTrackRect)
    {
        float travelDistance = playerBarTrackRect.Center.Y - this.GetCurrentFishRenderCenterY(playAreaRect);
        return BhfOrbTimingCalculator.GetSpawnLeadTimeMsForHitTiming(travelDistance, this.beatGridClock.Bpm);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawOrbPreview(SpriteBatch b, Rectangle fishBandRect, Rectangle playerBarTrackRect, Rectangle playerBarRect)
    {
        foreach (BhfFallingOrb orb in this.activeOrbs)
        {
            if (orb.ShouldDrawTelegraph)
                this.DrawOrbTelegraph(b, orb);
            if (!orb.ShouldDrawSprite)
                continue;
            Rectangle orbRect = orb.GetBounds();
            if (orb.IsRed)
                this.DrawRedOrbSprite(b, orbRect);
            else
                this.DrawBlueOrbSprite(b, orbRect);
        }

        if (ShowOrbDebugLabel)
        {
            Utility.drawTextWithShadow(
                b,
                $"Coins + Bullets  Count {this.activeOrbs.Count}  Score {this.currentScore}",
                Game1.smallFont,
                new Vector2(fishBandRect.X + 8, playerBarTrackRect.Y - 28),
                new Color(223, 235, 245));
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawOrbTelegraph(SpriteBatch b, BhfFallingOrb orb)
    {
        if (orb.TryGetTelegraphCircle(out Vector2 circleCenter, out float circleRadius, out float circleAlpha))
        {
            this.DrawCircularOrbTelegraph(b, circleCenter, circleRadius, circleAlpha);
            return;
        }

        if (!orb.TryGetTelegraphLine(out Vector2 start, out Vector2 end, out float lineAlpha))
            return;

        Vector2 delta = end - start;
        float length = delta.Length();
        if (length <= 1f)
            return;

        float rotation = System.MathF.Atan2(delta.Y, delta.X);
        Color outer = new((byte)214, (byte)86, (byte)86, (byte)System.Math.Clamp((int)System.MathF.Round(56f * lineAlpha), 0, 255));
        Color inner = new((byte)255, (byte)232, (byte)180, (byte)System.Math.Clamp((int)System.MathF.Round(120f * lineAlpha), 0, 255));
        b.Draw(Game1.staminaRect, start, null, outer, rotation, new Vector2(0f, 0.5f), new Vector2(length, 5f), SpriteEffects.None, 0.862f);
        b.Draw(Game1.staminaRect, start, null, inner, rotation, new Vector2(0f, 0.5f), new Vector2(length, 2f), SpriteEffects.None, 0.863f);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawCircularOrbTelegraph(SpriteBatch b, Vector2 center, float radius, float alpha)
    {
        if (radius <= 1f || alpha <= 0f)
            return;

        byte outerAlpha = (byte)System.Math.Clamp((int)System.MathF.Round(72f * alpha), 0, 255);
        byte innerAlpha = (byte)System.Math.Clamp((int)System.MathF.Round(38f * alpha), 0, 255);
        byte coreAlpha = (byte)System.Math.Clamp((int)System.MathF.Round(124f * alpha), 0, 255);
        Color borderColor = new((byte)255, (byte)102, (byte)102, outerAlpha);
        Color fillColor = new((byte)196, (byte)32, (byte)32, innerAlpha);
        Color coreColor = new((byte)255, (byte)210, (byte)190, coreAlpha);

        int minY = (int)System.MathF.Floor(center.Y - radius);
        int maxY = (int)System.MathF.Ceiling(center.Y + radius);
        float innerRadius = System.MathF.Max(0f, radius - 4f);
        float innerRadiusSq = innerRadius * innerRadius;
        float radiusSq = radius * radius;

        for (int y = minY; y <= maxY; y += 2)
        {
            float dy = y - center.Y;
            float outerDxSq = radiusSq - (dy * dy);
            if (outerDxSq <= 0f)
                continue;

            float outerDx = System.MathF.Sqrt(outerDxSq);
            int left = (int)System.MathF.Round(center.X - outerDx);
            int width = System.Math.Max(1, (int)System.MathF.Round(outerDx * 2f));
            b.Draw(Game1.staminaRect, new Rectangle(left, y, width, 2), fillColor);

            float innerDxSq = innerRadiusSq - (dy * dy);
            if (innerDxSq > 0f)
            {
                float innerDx = System.MathF.Sqrt(innerDxSq);
                int innerLeft = (int)System.MathF.Round(center.X - innerDx);
                int innerWidth = System.Math.Max(1, (int)System.MathF.Round(innerDx * 2f));
                b.Draw(Game1.staminaRect, new Rectangle(innerLeft, y, innerWidth, 1), new Color(coreColor.R, coreColor.G, coreColor.B, (byte)(coreAlpha / 2)));
            }
        }

        for (int angleDeg = 0; angleDeg < 360; angleDeg += 8)
        {
            float radians = MathHelper.ToRadians(angleDeg);
            Vector2 point = center + new Vector2(System.MathF.Cos(radians), System.MathF.Sin(radians)) * radius;
            b.Draw(Game1.staminaRect, new Rectangle((int)System.MathF.Round(point.X) - 2, (int)System.MathF.Round(point.Y) - 2, 4, 4), borderColor);
        }
    }
    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawBlueOrbSprite(SpriteBatch b, Rectangle orbRect)
    {
        if (this.mineCartTexture is not null)
        {
            Rectangle sourceRect = this.GetAnimatedMineCartCoinSourceRect();
            if (sourceRect.Width > 0 && sourceRect.Height > 0)
            {
                Vector2 position = new(orbRect.Center.X, orbRect.Center.Y);
                Vector2 origin = new(sourceRect.Width / 2f, sourceRect.Height / 2f);
                float scaleX = (float)orbRect.Width / sourceRect.Width;
                float scaleY = (float)orbRect.Height / sourceRect.Height;
                float scale = System.MathF.Min(scaleX, scaleY) * 1.05f;

                b.Draw(
                    this.mineCartTexture,
                    position + new Vector2(0f, 2f),
                    sourceRect,
                    new Color((byte)0, (byte)0, (byte)0, (byte)72),
                    0f,
                    origin,
                    scale,
                    SpriteEffects.None,
                    0.862f);

                b.Draw(
                    this.mineCartTexture,
                    position,
                    sourceRect,
                    Color.White,
                    0f,
                    origin,
                    scale,
                    SpriteEffects.None,
                    0.863f);

                return;
            }
        }

        if (this.temporarySprites1Texture is not null)
        {
            Rectangle sourceRect = TemporaryBlueOrbSourceRect;
            Vector2 position = new(orbRect.Center.X, orbRect.Center.Y);
            Vector2 origin = new(sourceRect.Width / 2f, sourceRect.Height / 2f);
            float scaleX = (float)orbRect.Width / sourceRect.Width;
            float scaleY = (float)orbRect.Height / sourceRect.Height;
            float scale = System.MathF.Min(scaleX, scaleY) * 1.08f;
            float pulse = 1f + 0.04f * System.MathF.Sin((float)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 140d));

            b.Draw(
                this.temporarySprites1Texture,
                position + new Vector2(0f, 2f),
                sourceRect,
                new Color((byte)0, (byte)0, (byte)0, (byte)72),
                0f,
                origin,
                scale * pulse,
                SpriteEffects.None,
                0.862f);

            b.Draw(
                this.temporarySprites1Texture,
                position,
                sourceRect,
                Color.White,
                0f,
                origin,
                scale * pulse,
                SpriteEffects.None,
                0.863f);

            return;
        }

        b.Draw(Game1.staminaRect, orbRect, new Color(88, 156, 231));

        Rectangle coreRect = new Rectangle(orbRect.X + 4, orbRect.Y + 4, System.Math.Max(0, orbRect.Width - 8), System.Math.Max(0, orbRect.Height - 8));
        if (coreRect.Width > 0 && coreRect.Height > 0)
            b.Draw(Game1.staminaRect, coreRect, new Color(205, 231, 255));
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawRedOrbSprite(SpriteBatch b, Rectangle orbRect)
    {
        Rectangle sourceRect;
        Texture2D? texture = this.TryGetAnimatedFireballFrame(out sourceRect);
        if (texture is not null)
        {
            Vector2 position = new(orbRect.Center.X, orbRect.Center.Y);
            Vector2 origin = new(sourceRect.Width / 2f, sourceRect.Height / 2f);
            float scaleX = (float)orbRect.Width / sourceRect.Width;
            float scaleY = (float)orbRect.Height / sourceRect.Height;
            float scale = System.MathF.Min(scaleX, scaleY);
            if (sourceRect.Width <= 8 || sourceRect.Height <= 8)
                scale *= 1.15f;

            b.Draw(
                texture,
                position + new Vector2(0f, 2f),
                sourceRect,
                new Color(0, 0, 0, 70),
                0f,
                origin,
                scale,
                SpriteEffects.None,
                0.862f);

            b.Draw(
                texture,
                position,
                sourceRect,
                Color.White,
                0f,
                origin,
                scale,
                SpriteEffects.None,
                0.863f);

            return;
        }

        b.Draw(Game1.staminaRect, orbRect, new Color(214, 86, 86));
        Rectangle coreRect = new Rectangle(orbRect.X + 4, orbRect.Y + 4, System.Math.Max(0, orbRect.Width - 8), System.Math.Max(0, orbRect.Height - 8));
        if (coreRect.Width > 0 && coreRect.Height > 0)
            b.Draw(Game1.staminaRect, coreRect, new Color(255, 205, 205));
    }

    // ----------------------------
    // 火球アニメーションのフレームの取得を試み、成功した時だけ返す。
    // ----------------------------
    private Texture2D? TryGetAnimatedFireballFrame(out Rectangle sourceRect)
    {
        if (this.projectileTexture is not null)
        {
            int hazardProjectileIndex = this.visualPreset.RedOrbProjectileIndex;
            sourceRect = Game1.getSourceRectForStandardTileSheet(this.projectileTexture, hazardProjectileIndex, 16, 16);
            return this.projectileTexture;
        }

        if (this.fireballTexture is not null)
        {
            sourceRect = new Rectangle(0, 0, System.Math.Min(16, this.fireballTexture.Width), System.Math.Min(16, this.fireballTexture.Height));
            return this.fireballTexture;
        }

        sourceRect = Rectangle.Empty;
        return null;
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawTreasureChestPreview(SpriteBatch b, Rectangle playerBarTrackRect)
    {
        if (!this.snapshot.HasTreasure)
            return;

        if (this.activeTreasureChest is not null)
        {
            Rectangle chestRect = this.activeTreasureChest.GetBounds();
            if (this.resolvedTreasureSprite is not null)
            {
                Vector2 chestPosition = new(chestRect.Center.X, chestRect.Center.Y);
                float scaleX = (float)chestRect.Width / this.resolvedTreasureSprite.SourceRect.Width;
                float scaleY = (float)chestRect.Height / this.resolvedTreasureSprite.SourceRect.Height;
                float scale = System.MathF.Min(scaleX, scaleY);

                b.Draw(
                    this.resolvedTreasureSprite.Texture,
                    chestPosition,
                    this.resolvedTreasureSprite.SourceRect,
                    Color.White,
                    0f,
                    this.resolvedTreasureSprite.Origin,
                    scale,
                    SpriteEffects.None,
                    0.863f);
            }
            else
            {
                b.Draw(Game1.staminaRect, chestRect, new Color(179, 123, 44));
                Rectangle innerRect = new Rectangle(chestRect.X + 4, chestRect.Y + 6, System.Math.Max(0, chestRect.Width - 8), System.Math.Max(0, chestRect.Height - 10));
                if (innerRect.Width > 0 && innerRect.Height > 0)
                    b.Draw(Game1.staminaRect, innerRect, new Color(232, 192, 92));
            }
        }

        Utility.drawTextWithShadow(
            b,
            $"Treasure {this.GetTreasureStateLabel()}",
            Game1.smallFont,
            new Vector2(playerBarTrackRect.X + 8, playerBarTrackRect.Y - 48),
            new Color(239, 223, 151));
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawSonarPreview(SpriteBatch b, Rectangle playerBarTrackRect)
    {
        if (!this.equipmentEffects.HasSonarBobber)
            return;

        BhfFallingOrb? nextBlueOrb = this.GetNextSonarBlueOrb();
        if (nextBlueOrb is null || !nextBlueOrb.TryGetProjectedLandingX(out float landingX))
            return;

        int markerWidth = 10;
        int markerHeight = 18;
        Rectangle lineRect = new((int)System.MathF.Round(landingX) - 1, playerBarTrackRect.Y - 40, 2, 30);
        Rectangle markerRect = new((int)System.MathF.Round(landingX) - (markerWidth / 2), playerBarTrackRect.Y - 12, markerWidth, markerHeight);
        b.Draw(Game1.staminaRect, lineRect, new Color(240, 228, 120, 180));
        b.Draw(Game1.staminaRect, markerRect, new Color(247, 236, 166, 220));
    }

    // ----------------------------
    // ソナー表示対象になる次のコインを取得する。
    // ----------------------------
    private BhfFallingOrb? GetNextSonarBlueOrb()
    {
        BhfFallingOrb? selected = null;
        foreach (BhfFallingOrb orb in this.activeOrbs)
        {
            if (!orb.IsBlue || orb.IsConsumed)
                continue;

            if (selected is null)
            {
                selected = orb;
                continue;
            }

            long currentHitStep = orb.HitStep ?? long.MaxValue;
            long selectedHitStep = selected.HitStep ?? long.MaxValue;
            if (currentHitStep < selectedHitStep)
                selected = orb;
        }

        return selected;
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawWavePreview(SpriteBatch b, Rectangle playerBarTrackRect)
    {
        Rectangle waveLaneRect = this.GetWaveLaneRect(playerBarTrackRect);

        foreach (BhfWaveObstacle wave in this.activeWaves)
        {
            Rectangle waveRect = wave.GetBounds();
            if (!this.DrawWaveCrowSprite(b, wave, waveRect))
            {
                b.Draw(Game1.staminaRect, waveRect, new Color(118, 211, 231));

                Rectangle crestRect = new Rectangle(waveRect.X, waveRect.Y, waveRect.Width, System.Math.Max(4, waveRect.Height / 3));
                b.Draw(Game1.staminaRect, crestRect, new Color(210, 244, 255));
            }
        }

        if (ShowWaveDebugLabel)
        {
            Utility.drawTextWithShadow(
                b,
                $"Birds {this.activeWaves.Count}",
                Game1.smallFont,
                new Vector2(waveLaneRect.X + 8, waveLaneRect.Y - 24),
                new Color(210, 239, 247));
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private bool DrawWaveCrowSprite(SpriteBatch b, BhfWaveObstacle wave, Rectangle waveRect)
    {
        if (this.birdsTexture is null)
            return false;

        Rectangle sourceRect = this.GetAnimatedWaveBirdSourceRect();
        if (sourceRect.Width <= 0 || sourceRect.Height <= 0)
            return false;

        Vector2 position = new(waveRect.Center.X, waveRect.Center.Y);
        Vector2 origin = new(sourceRect.Width / 2f, sourceRect.Height / 2f);
        float scaleX = (float)waveRect.Width / sourceRect.Width;
        float scaleY = (float)waveRect.Height / sourceRect.Height;
        float scale = System.MathF.Min(scaleX, scaleY);
        SpriteEffects effects = wave.MovesRight ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        b.Draw(
            this.birdsTexture,
            position + new Vector2(0f, 2f),
            sourceRect,
            this.visualPreset.WaveShadowTint,
            0f,
            origin,
            scale,
            effects,
            0.864f);

        b.Draw(
            this.birdsTexture,
            position,
            sourceRect,
            this.visualPreset.WaveTint,
            0f,
            origin,
            scale,
            effects,
            0.865f);

        return true;
    }

    // ----------------------------
    // 鳥アニメーションの切り出し範囲を取得する。
    // ----------------------------
    private Rectangle GetAnimatedWaveBirdSourceRect()
    {
        if (this.birdsTexture is null)
            return Rectangle.Empty;

        int birdTypeIndex = this.visualPreset.WaveBirdTypeIndex >= 0 ? this.visualPreset.WaveBirdTypeIndex : DefaultWaveBirdTypeIndex;
        if (this.birdsTexture.Width < WaveCrowFrameWidth * 4 || this.birdsTexture.Height < WaveCrowFrameHeight * (birdTypeIndex + 1))
        {
            birdTypeIndex = DefaultWaveBirdTypeIndex;
            if (this.birdsTexture.Width < WaveCrowFrameWidth * 4 || this.birdsTexture.Height < WaveCrowFrameHeight * (birdTypeIndex + 1))
                return Rectangle.Empty;
        }

        int[] sequence = new[] { 2, 3, 2, 3 };
        int seqIndex = (int)((Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 90d) % sequence.Length);
        int frameIndex = sequence[seqIndex];
        return new Rectangle(frameIndex * WaveCrowFrameWidth, birdTypeIndex * WaveCrowFrameHeight, WaveCrowFrameWidth, WaveCrowFrameHeight);
    }

    // ----------------------------
    // 背景カバーの切り出し範囲を取得する。
    // ----------------------------
    private static Rectangle GetCoverSourceRect(Texture2D texture, Point destinationSize)
    {
        if (destinationSize.X <= 0 || destinationSize.Y <= 0)
            return new Rectangle(0, 0, texture.Width, texture.Height);

        float textureAspect = texture.Width / (float)texture.Height;
        float destinationAspect = destinationSize.X / (float)destinationSize.Y;

        if (textureAspect > destinationAspect)
        {
            int sourceWidth = System.Math.Max(1, (int)System.Math.Round(texture.Height * destinationAspect));
            int sourceX = System.Math.Max(0, (texture.Width - sourceWidth) / 2);
            return new Rectangle(sourceX, 0, sourceWidth, texture.Height);
        }

        int sourceHeight = System.Math.Max(1, (int)System.Math.Round(texture.Width / destinationAspect));
        int sourceY = System.Math.Max(0, (texture.Height - sourceHeight) / 2);
        return new Rectangle(0, sourceY, texture.Width, sourceHeight);
    }

    // ----------------------------
    // トロッココインの切り出し範囲を取得する。
    // ----------------------------
    private Rectangle GetAnimatedMineCartCoinSourceRect()
    {
        if (this.mineCartTexture is null)
            return Rectangle.Empty;

        int frameDurationMs = System.Math.Max(1, MineCartCoinSpinDurationMs / MineCartCoinFrameCount);
        int frameIndex = (int)((Game1.currentGameTime.TotalGameTime.TotalMilliseconds % MineCartCoinSpinDurationMs) / frameDurationMs);
        frameIndex = System.Math.Clamp(frameIndex, 0, MineCartCoinFrameCount - 1);
        return new Rectangle(
            frameIndex * MineCartCoinFrameWidth,
            MineCartCoinSourceY,
            MineCartCoinFrameWidth,
            MineCartCoinFrameHeight);
    }

    // ----------------------------
    // コインと弾の出現予約・移動・削除をまとめて更新する。
    // ----------------------------
    private void UpdateOrbSpawningAndMovement(TimeSpan elapsedTime)
    {
        Rectangle playAreaRect = this.GetPlayAreaRect();
        Rectangle fishBandRect = this.cachedFishBandRect;
        Rectangle fishMovementBounds = this.GetFishMovementBoundsRect(fishBandRect);
        Rectangle playerBarRect = this.GetPlayerBarRect(playAreaRect);
        Rectangle playerBarTrackRect = this.GetPlayerBarTrackRect(playAreaRect);
        Rectangle playerCollisionRect = this.GetPlayerBarCollisionRect(playerBarRect);
        Rectangle playerHazardCollisionRect = this.GetPlayerBarHazardCollisionRect(playerBarRect);

        if (!this.isCenteringBeforeStepStart)
        {
            this.redBehaviorElapsedMs += System.Math.Max(0d, elapsedTime.TotalMilliseconds);
            this.WrapRedBehaviorElapsedMsWithinCurrentStep();

            this.ScheduleUpcomingBlueOrbs(playAreaRect, fishMovementBounds, playerBarRect, playerBarTrackRect);
            this.ScheduleUpcomingRedOrbHits(playAreaRect, playerBarTrackRect);
        }

        float deltaSeconds = (float)elapsedTime.TotalSeconds;

        for (int i = this.activeOrbs.Count - 1; i >= 0; i--)
        {
            BhfFallingOrb orb = this.activeOrbs[i];
            orb.Update(deltaSeconds, orb.IsRed ? new Vector2(this.playerBarCenterX, playerHazardCollisionRect.Center.Y) : null, orb.IsRed ? playAreaRect : null);
            if (orb.IsBlue)
                this.ApplyBarbedHookAttraction(orb, playerCollisionRect, deltaSeconds);
            List<BhfFallingOrb>? spawnedChildren = orb.ConsumeSpawnedChildren();
            if (spawnedChildren is not null && spawnedChildren.Count > 0)
                this.activeOrbs.AddRange(spawnedChildren);
            if (orb.IsConsumed)
            {
                this.activeOrbs.RemoveAt(i);
                continue;
            }

            if (orb.IsRed && this.IsBarrierActive && this.DoesBarrierIntersectOrb(orb))
            {
                this.activeOrbs.RemoveAt(i);
                continue;
            }

            if (orb.IsBlue && this.ShouldCollectBlueOrb(orb, playerCollisionRect))
            {
                this.CollectBlueOrb();
                this.activeOrbs.RemoveAt(i);
                continue;
            }

            if (orb.IsRed && this.ShouldHitRedOrb(orb, playerHazardCollisionRect))
            {
                this.HitRedOrb();
                this.activeOrbs.RemoveAt(i);
                continue;
            }

            if (orb.IsBlue && this.ShouldMissBlueOrbAtBottom(orb, playerCollisionRect, playAreaRect))
            {
                this.MissBlueOrb();
                this.activeOrbs.RemoveAt(i);
                continue;
            }

            if (orb.IsOffscreen(playAreaRect, 24f))
                this.activeOrbs.RemoveAt(i);
        }
    }

    // ----------------------------
    // 値が範囲内へ収まるよう折り返す。
    // ----------------------------
    private void WrapRedBehaviorElapsedMsWithinCurrentStep()
    {
        BhfResolvedSetupStep? activeStep = this.GetActiveSetupStep();
        if (activeStep is null)
            return;

        double durationSec = activeStep.DurationSec > 0d ? activeStep.DurationSec : 8d;
        double durationMs = durationSec * 1000d;
        if (durationMs <= 0d || this.redBehaviorElapsedMs < durationMs)
            return;

        this.redBehaviorElapsedMs %= durationMs;
    }

    // ----------------------------
    // 現在の拍位置に合わせて次に出すコインを予約する。
    // ----------------------------
    private void ScheduleUpcomingBlueOrbs(Rectangle playAreaRect, Rectangle fishMovementBounds, Rectangle playerBarRect, Rectangle playerBarTrackRect)
    {
        if (!this.currentBlueEnabled || string.Equals(this.currentBlueSpawnRule, "none", System.StringComparison.OrdinalIgnoreCase))
            return;

        double stepIntervalMs = this.beatGridClock.StepIntervalMs;
        if (stepIntervalMs <= 0d)
            return;

        float hitY = this.GetFixedOrbHitY(playAreaRect);
        float spawnY = this.GetCurrentFishRenderCenterY(playAreaRect);
        float travelDistancePx = MathF.Max(0f, hitY - spawnY);
        double leadMs = BhfOrbTimingCalculator.GetSpawnLeadTimeMsForHitTiming(travelDistancePx, this.beatGridClock.Bpm);
        double currentRhythmMs = this.GetCurrentRhythmTimeMs();

        long currentStep = this.beatGridClock.TotalStepCount;
        int horizonSteps = this.beatGridClock.StepsPerBar * 2;

        for (long absoluteHitStep = currentStep + 1; absoluteHitStep <= currentStep + horizonSteps; absoluteHitStep++)
        {
            int zeroBasedStep = (int)(absoluteHitStep % this.beatGridClock.StepsPerBar);
            if (!this.currentBeatPattern.ShouldSpawnOnStep(zeroBasedStep))
                continue;

            if (this.spawnedOrbHitSteps.Contains(absoluteHitStep))
                continue;

            double hitTimeMs = absoluteHitStep * stepIntervalMs;
            double spawnTimeMs = hitTimeMs - leadMs;
            if (spawnTimeMs < 0d)
                continue;

            if (currentRhythmMs < spawnTimeMs)
                continue;

            this.SpawnBlueOrbForHitStep(absoluteHitStep, spawnY, hitY, playerBarTrackRect);
        }

        this.spawnedOrbHitSteps.RemoveWhere(step => step < currentStep - 2);
    }

    // ----------------------------
    // 現在の拍位置に合わせて次に出す弾を予約する。
    // ----------------------------
    private void ScheduleUpcomingRedOrbHits(Rectangle playAreaRect, Rectangle playerBarTrackRect)
    {
        if (!this.currentRedEnabled)
            return;

        while (this.scheduledRedOrbs.Count < MaxBufferedRedOrbSchedules)
        {
            if (!this.TryScheduleRedOrbHit())
                break;
        }

        double currentRhythmMs = this.GetCurrentRhythmTimeMs();

        float spawnY = this.GetCurrentFishRenderCenterY(playAreaRect);
        float hitY = this.GetFixedHazardHitY(playAreaRect);
        float travelDistancePx = MathF.Max(0f, hitY - spawnY);
        double leadMs = BhfOrbTimingCalculator.GetSpawnLeadTimeMsForHitTiming(travelDistancePx, this.beatGridClock.Bpm);
        if (this.currentRedUsesCannonPreSpawnLead)
            leadMs += CannonRedBehaviorResolver.GetPreSpawnLeadMs(this.currentRedArgs);
        else if (this.currentRedUsesGatePreSpawnLead)
        {
            BhfRedSpawnContext gateLeadContext = new()
            {
                PlayAreaRect = playAreaRect,
                PlayerBarTrackRect = playerBarTrackRect,
                PlayerTargetPosition = new Vector2(this.playerBarCenterX, hitY),
                PlayerJumpTargetPosition = new Vector2(this.playerBarCenterX, hitY - this.barTuning.JumpPeakOffsetPx),
                OrbSpeedPxPerSecond = this.GetOrbSpeedPxPerSecond(BhfOrbKind.Red),
                Args = this.currentRedArgs,
            };
            leadMs = GateRedBehaviorResolver.GetPreSpawnLeadMs(gateLeadContext);
        }

        for (int i = this.scheduledRedOrbs.Count - 1; i >= 0; i--)
        {
            BhfScheduledRedOrb scheduled = this.scheduledRedOrbs[i];
            if (currentRhythmMs < scheduled.HitTimeMs - leadMs)
                continue;

            this.SpawnRedOrbForHitTime(scheduled, spawnY, hitY, playerBarTrackRect);
            this.scheduledRedOrbs.RemoveAt(i);
        }
    }

    // ----------------------------
    // 現在の条件で弾を 1 発予約できるか試す。
    // ----------------------------
    private bool TryScheduleRedOrbHit()
    {
        IBhfRedBehaviorResolver resolver = this.GetCurrentRedBehaviorResolver();
        BhfRedScheduleContext context = new()
        {
            StepIntervalMs = this.beatGridClock.StepIntervalMs,
            CurrentRhythmMs = this.GetCurrentRhythmTimeMs(),
            BehaviorElapsedMs = this.redBehaviorElapsedMs,
            MinFutureStepOffset = MinRedFutureStepOffset,
            MaxFutureStepOffset = MaxRedFutureStepOffset,
            MinGapMs = this.GetRedOrbMinGapMs(),
            ScheduledRedOrbs = this.GetScheduledRedOrbsForCurrentGeneration(),
            ActiveOrbs = this.GetRedOrbsForCurrentGeneration(),
            MotionPool = this.currentRedMotionPool,
            Args = this.currentRedArgs,
            SpawnGeneration = this.currentSpawnGeneration,
        };

        if (!resolver.TrySchedule(context, out BhfScheduledRedOrb scheduled))
            return false;

        this.InsertScheduledRedOrbSorted(scheduled);
        return true;
    }

    // ----------------------------
    // 新しい対象を生成して一覧へ追加する。
    // ----------------------------
    private void SpawnBlueOrbForHitStep(long absoluteHitStep, float spawnY, float hitY, Rectangle playerBarTrackRect)
    {
        double stepIntervalMs = this.beatGridClock.StepIntervalMs;
        double hitTimeMs = absoluteHitStep * stepIntervalMs;
        BhfFallingOrb orb = this.CreateBlueOrb(absoluteHitStep, hitTimeMs, spawnY, hitY, playerBarTrackRect);
        this.activeOrbs.Add(orb);
        this.spawnedOrbHitSteps.Add(absoluteHitStep);
    }

    // ----------------------------
    // 新しい対象を生成して一覧へ追加する。
    // ----------------------------
    private void SpawnRedOrbForHitTime(BhfScheduledRedOrb scheduled, float spawnY, float hitY, Rectangle playerBarTrackRect)
    {
        IBhfRedBehaviorResolver resolver = this.GetCurrentRedBehaviorResolver();
        BhfRedSpawnContext context = new()
        {
            CurrentRhythmMs = this.GetCurrentRhythmTimeMs(),
            SpawnGeneration = this.currentSpawnGeneration,
            BehaviorElapsedMs = this.redBehaviorElapsedMs,
            StepIntervalMs = this.beatGridClock.StepIntervalMs,
            SpawnY = spawnY,
            HitY = hitY,
            PlayAreaRect = this.GetPlayAreaRect(),
            PlayerBarTrackRect = playerBarTrackRect,
            PlayerTargetPosition = new Vector2(this.playerBarCenterX, hitY),
            PlayerJumpTargetPosition = new Vector2(this.playerBarCenterX, hitY - this.barTuning.JumpPeakOffsetPx),
            FishCenterX = this.fishCenterX,
            OrbSpeedPxPerSecond = this.GetOrbSpeedPxPerSecond(BhfOrbKind.Red),
            SpawnCount = this.currentRedSpawnCount,
            MotionPool = this.currentRedMotionPool,
            Args = this.currentRedArgs,
        };

        resolver.SpawnOrbs(context, scheduled, this.activeOrbs);
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfFallingOrb CreateBlueOrb(long absoluteHitStep, double hitTimeMs, float spawnY, float hitY, Rectangle playerBarTrackRect)
    {
        IBhfBlueBehaviorResolver resolver = this.GetCurrentBlueBehaviorResolver();
        BhfBlueSpawnContext context = new()
        {
            AbsoluteHitStep = absoluteHitStep,
            SpawnGeneration = this.currentSpawnGeneration,
            HitTimeMs = hitTimeMs,
            SpawnY = spawnY,
            HitY = hitY,
            PlayerBarTrackRect = playerBarTrackRect,
            PlayerBarCenterX = this.playerBarCenterX,
            FishCenterX = this.fishCenterX,
            OrbSpeedPxPerSecond = this.GetOrbSpeedPxPerSecond(BhfOrbKind.Blue),
            BarMoveSpeedPxPerSecond = this.barTuning.MoveSpeedPxPerSecond,
            BehaviorSpeed = this.currentBlueArgs?.BehaviorSpeed ?? 1f,
        };

        return resolver.CreateOrb(context);
    }

    // ----------------------------
    // コインの着地点判定矩形を取得する。
    // ----------------------------
    private Rectangle GetBlueOrbLandingBoundsRect(Rectangle playerBarTrackRect)
    {
        float minRatio = this.currentBlueLandingRangeRatioMin;
        float maxRatio = this.currentBlueLandingRangeRatioMax;
        if (maxRatio > minRatio && minRatio >= 0f && maxRatio <= 1f)
        {
            int left = playerBarTrackRect.X + (int)System.MathF.Round(playerBarTrackRect.Width * minRatio);
            int right = playerBarTrackRect.X + (int)System.MathF.Round(playerBarTrackRect.Width * maxRatio);
            int width = System.Math.Max(16, right - left);
            return new Rectangle(left, playerBarTrackRect.Y, width, playerBarTrackRect.Height);
        }

        int inset = System.Math.Min(BlueOrbLandingHorizontalInset, System.Math.Max(0, (playerBarTrackRect.Width / 2) - 80));
        return CollisionUtil.Inflate(playerBarTrackRect, -inset, 0);
    }

    // ----------------------------
    // 軌道を選択する。
    // ----------------------------
    private BhfOrbMotionType SelectBlueOrbMotion(float spawnX, float targetX)
    {
        BhfOrbMotionType? weighted = this.TrySelectWeightedMotion(this.currentBlueMotionPool);
        if (weighted.HasValue)
            return weighted.Value;

        if (System.MathF.Abs(targetX - spawnX) <= 6f)
        {
            int roll = Game1.random.Next(3);
            return roll switch
            {
                0 => BhfOrbMotionType.Straight,
                1 => BhfOrbMotionType.Wavy,
                _ => BhfOrbMotionType.Curved,
            };
        }

        int angledRoll = Game1.random.Next(3);
        return angledRoll switch
        {
            0 => BhfOrbMotionType.Angled,
            1 => BhfOrbMotionType.Wavy,
            _ => BhfOrbMotionType.Curved,
        };
    }

    // ----------------------------
    // 落下物命中Yを取得する。
    // ----------------------------
    private float GetOrbHitY(Rectangle playerBarRect)
    {
        Rectangle collisionRect = this.GetPlayerBarCollisionRect(playerBarRect);
        return collisionRect.Top - BlueOrbCollisionRadiusPx;
    }

    // ----------------------------
    // 固定落下物命中Yを取得する。
    // ----------------------------
    private float GetFixedOrbHitY(Rectangle playAreaRect)
    {
        Rectangle trackRect = this.GetPlayerBarTrackRect(playAreaRect);
        int barY = trackRect.Y + ((trackRect.Height - this.barTuning.VisualHeight) / 2);
        return barY - BlueOrbCollisionRadiusPx;
    }

    // ----------------------------
    // 固定被弾命中Yを取得する。
    // ----------------------------
    private float GetFixedHazardHitY(Rectangle playAreaRect)
    {
        Rectangle trackRect = this.GetPlayerBarTrackRect(playAreaRect);
        return trackRect.Center.Y - HazardLaneVerticalOffset;
    }

    // ----------------------------
    // 現在の状態で必要かどうかを判定する。
    // ----------------------------
    private bool ShouldCollectBlueOrb(BhfFallingOrb orb, Rectangle playerCollisionRect)
    {
        if (this.jumpState != BhfJumpState.Grounded && !this.CanCollectOrbDuringJump)
            return false;

        return CollisionUtil.CircleIntersectsRectangle(orb.Position, orb.Radius, playerCollisionRect);
    }

    // ----------------------------
    // 現在の状態で必要かどうかを判定する。
    // ----------------------------
    private bool ShouldHitRedOrb(BhfFallingOrb orb, Rectangle playerCollisionRect)
    {
        if (!orb.CanHitPlayer)
            return false;

        return CollisionUtil.CircleIntersectsRectangle(orb.Position, orb.Radius, playerCollisionRect);
    }

    // ----------------------------
    // 現在の状態で必要かどうかを判定する。
    // ----------------------------
    private bool ShouldMissBlueOrbAtBottom(BhfFallingOrb orb, Rectangle playerCollisionRect, Rectangle playAreaRect)
    {
        if (orb.Position.Y - orb.Radius > playerCollisionRect.Bottom)
            return true;

        return orb.Position.Y - orb.Radius > playAreaRect.Bottom + 6f;
    }

    // ----------------------------
    // コイン取得時の得点・演出・実績用カウントを反映する。
    // ----------------------------
    private void CollectBlueOrb()
    {
        this.collectedOrbCount++;
        this.ApplyScoreDelta(this.GetBlueOrbScoreGain());
        this.PlayBlueOrbCollectSound();
    }

    // ----------------------------
    // 再生を開始する。
    // ----------------------------
    private void PlayBlueOrbCollectSound()
    {
        try
        {
            Game1.playSound("junimoKart_coin");
        }
        catch
        {
            Game1.playSound("coin");
        }
    }

    // ----------------------------
    // 弾被弾時の減点・演出・実績用カウントを反映する。
    // ----------------------------
    private void HitRedOrb()
    {
        this.redCollectedOrbCount++;
        this.perfectCatchActive = false;
        this.ApplyPenaltyDelta(this.GetDamagePenalty());
        this.ConsumeChallengeBaitCharge();
        Game1.playSound("cancel");
    }

    // ----------------------------
    // コインを取り逃した時の減点と魚位置変化を反映する。
    // ----------------------------
    private void MissBlueOrb()
    {
        this.missedOrbCount++;
        if (this.resolvedConfig.MissedBlueOrbPenalty > 0)
        {
            this.ApplyPenaltyDelta(this.resolvedConfig.MissedBlueOrbPenalty);
            Game1.playSound("cancel");
        }
    }

    // ----------------------------
    // 装備補正込みの失点を現在スコアへ反映する。
    // ----------------------------
    private void ApplyPenaltyDelta(int basePenalty)
    {
        int adjustedPenalty = System.Math.Max(0, (int)System.MathF.Round(basePenalty * this.equipmentEffects.PenaltyScale));
        if (adjustedPenalty > 0)
            this.ApplyScoreDelta(-adjustedPenalty);
    }

    // ----------------------------
    // チャレンジエサの残り回数を 1 回分消費する。
    // ----------------------------
    private void ConsumeChallengeBaitCharge()
    {
        if (this.challengeBaitRemainingFishCount <= 0)
            return;

        this.challengeBaitRemainingFishCount = System.Math.Max(0, this.challengeBaitRemainingFishCount - 1);
        if (this.challengeBaitRemainingFishCount <= 0 && !this.IsDebugCompletionSuppressed)
            this.QueueFailure();
    }

    // ----------------------------
    // チャレンジエサのデバッグ表示文言を取得する。
    // ----------------------------
    private string GetChallengeBaitDebugLabel()
    {
        return this.challengeBaitRemainingFishCount > 0
            ? this.challengeBaitRemainingFishCount.ToString(System.Globalization.CultureInfo.InvariantCulture)
            : "-";
    }

    // ----------------------------
    // トゲ付きフックの吸着効果で落下物をバー側へ寄せる。
    // ----------------------------
    private void ApplyBarbedHookAttraction(BhfFallingOrb orb, Rectangle playerCollisionRect, float deltaSeconds)
    {
        if (this.equipmentEffects.BarbedHookAttractStrengthPxPerSecond <= 0f || this.equipmentEffects.BarbedHookAttractRangePx <= 0f)
            return;

        if (orb.Position.Y < playerCollisionRect.Top - 96f)
            return;

        float deltaX = this.playerBarCenterX - orb.Position.X;
        float distance = System.MathF.Abs(deltaX);
        if (distance <= 0.001f || distance > this.equipmentEffects.BarbedHookAttractRangePx)
            return;

        float strengthRatio = 1f - (distance / this.equipmentEffects.BarbedHookAttractRangePx);
        float offset = System.MathF.Sign(deltaX) * this.equipmentEffects.BarbedHookAttractStrengthPxPerSecond * strengthRatio * deltaSeconds;
        if (System.MathF.Abs(offset) > distance)
            offset = deltaX;

        orb.ApplyHorizontalAssist(offset);
    }

    // ----------------------------
    // 宝箱の移動と取得判定を更新する。
    // ----------------------------
    private void UpdateTreasureChest(TimeSpan elapsedTime)
    {
        if (!this.snapshot.HasTreasure || this.treasureResolutionLocked)
            return;

        Rectangle playAreaRect = this.GetPlayAreaRect();
        Rectangle playerBarRect = this.GetPlayerBarRect(playAreaRect);
        Rectangle playerCollisionRect = this.GetPlayerBarCollisionRect(playerBarRect);
        Rectangle fishBandRect = this.cachedFishBandRect;
        Rectangle fishMovementBounds = this.GetFishMovementBoundsRect(fishBandRect);

        this.TrySpawnTreasureChest(playAreaRect, fishMovementBounds, playerBarRect);

        if (this.activeTreasureChest is null)
            return;

        float deltaSeconds = (float)elapsedTime.TotalSeconds;
        float chestSpeed = this.GetPreviewOrbSpeedPxPerSecond() * 0.92f;
        this.activeTreasureChest.Update(deltaSeconds, chestSpeed);

        Rectangle chestRect = this.activeTreasureChest.GetBounds();
        if (chestRect.Intersects(playerCollisionRect))
        {
            this.treasureResolvedCollected = true;
            this.treasureResolutionLocked = true;
            this.activeTreasureChest = null;
            this.soundManager.PlayTreasureCollected();
            return;
        }

        if (this.activeTreasureChest.IsOffscreen(playAreaRect.Bottom + 32f))
        {
            this.treasureResolutionLocked = true;
            this.activeTreasureChest = null;
        }
    }

    // ----------------------------
    // 現在の条件で宝箱を出現させる。
    // ----------------------------
    private void TrySpawnTreasureChest(Rectangle playAreaRect, Rectangle fishMovementBounds, Rectangle playerBarRect)
    {
        if (this.activeTreasureChest is not null || this.treasureResolutionLocked)
            return;

        if (this.scheduledTreasureHitStep is null)
            this.scheduledTreasureHitStep = this.ResolveTreasureHitStep();

        if (this.scheduledTreasureHitStep is null)
            return;

        long absoluteHitStep = this.scheduledTreasureHitStep.Value;
        double stepIntervalMs = this.beatGridClock.StepIntervalMs;
        if (stepIntervalMs <= 0d)
            return;

        float hitY = this.GetFixedOrbHitY(playAreaRect);
        float spawnY = fishMovementBounds.Top + 8f;
        float travelDistancePx = System.MathF.Max(0f, hitY - spawnY);
        double leadMs = BhfOrbTimingCalculator.GetSpawnLeadTimeMsForHitTiming(travelDistancePx, this.beatGridClock.Bpm);
        double currentRhythmMs = this.GetCurrentRhythmTimeMs();
        double hitTimeMs = absoluteHitStep * stepIntervalMs;
        double spawnTimeMs = hitTimeMs - leadMs;

        if (spawnTimeMs < 0d || currentRhythmMs < spawnTimeMs)
            return;

        float spawnX = MathHelper.Clamp(this.fishCenterX, fishMovementBounds.Left + 22f, fishMovementBounds.Right - 22f);
        this.activeTreasureChest = new BhfTreasureChest(new Vector2(spawnX, spawnY), absoluteHitStep, this.equipmentEffects.TreasureChestScale);
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private long? ResolveTreasureHitStep()
    {
        long currentStep = this.beatGridClock.TotalStepCount;
        long stepsPerBar = this.beatGridClock.StepsPerBar;
        long leadSteps = System.Math.Max(1L, (long)System.MathF.Ceiling(stepsPerBar * 1.5f));
        return currentStep + leadSteps;
    }

    // ----------------------------
    // 宝箱状態の表示文言を取得する。
    // ----------------------------
    private string GetTreasureStateLabel()
    {
        if (!this.snapshot.HasTreasure)
            return "None";

        if (this.treasureResolvedCollected || this.snapshot.TreasureCaught)
            return "Collected";

        if (this.treasureResolutionLocked)
            return "Missed";

        if (this.activeTreasureChest is not null)
            return "Active";

        return "Pending";
    }

    // ----------------------------
    // 鳥障害物の出現タイミングと移動を更新する。
    // ----------------------------
    private void UpdateWaveSpawningAndMovement(TimeSpan elapsedTime)
    {
        if (this.IsDebugSession && this.debugOptions?.DisableWaveSpawning == true)
        {
            this.activeWaves.Clear();
            this.ResetWaveSpawnTimer();
            return;
        }

        Rectangle playAreaRect = this.GetPlayAreaRect();
        Rectangle playerBarTrackRect = this.GetPlayerBarTrackRect(playAreaRect);
        Rectangle waveLaneRect = this.GetWaveLaneRect(playerBarTrackRect);

        if (this.currentWaveEnabled && !this.isCenteringBeforeStepStart)
        {
            this.waveSpawnElapsedMs += elapsedTime.Milliseconds;
            while (this.waveSpawnElapsedMs >= this.nextWaveSpawnDelayMs)
            {
                this.waveSpawnElapsedMs -= this.nextWaveSpawnDelayMs;
                this.SpawnWave(waveLaneRect);
                this.nextWaveSpawnDelayMs = this.GetNextWaveSpawnDelayMs();
            }
        }
        else
        {
            this.ResetWaveSpawnTimer();
        }

        float deltaSeconds = (float)elapsedTime.TotalSeconds;
        WaveCommon.UpdateWaves(this.activeWaves, deltaSeconds, waveLaneRect);
    }

    // ----------------------------
    // 鳥障害物との接触判定を行い、被弾時の処理を反映する。
    // ----------------------------
    private void UpdateWaveCollisions()
    {
        if (this.activeWaves.Count == 0 || this.IsWaveCollisionSuppressed)
            return;

        Rectangle playAreaRect = this.GetPlayAreaRect();
        Rectangle playerBarRect = this.GetPlayerBarRect(playAreaRect);
        Rectangle playerCollisionRect = this.GetPlayerBarHazardCollisionRect(playerBarRect);

        for (int i = this.activeWaves.Count - 1; i >= 0; i--)
        {
            BhfWaveObstacle wave = this.activeWaves[i];
            Rectangle waveRect = wave.GetBounds();

            if (this.IsBarrierActive && this.DoesBarrierIntersectWave(waveRect))
            {
                this.activeWaves.RemoveAt(i);
                continue;
            }

            if (!waveRect.Intersects(playerCollisionRect))
                continue;

            this.activeWaves.RemoveAt(i);
            this.waveHitCount++;
            this.perfectCatchActive = false;
            this.ApplyPenaltyDelta(this.GetDamagePenalty());
            this.ConsumeChallengeBaitCharge();
            this.soundManager.PlayWaveHit();
        }
    }

    // ----------------------------
    // 増減後のスコアを制限範囲内に収めて反映する。
    // ----------------------------
    private void ApplyScoreDelta(int delta)
    {
        if (this.IsDebugSession && this.debugOptions?.DisableScoreChanges == true)
            return;

        int nextScore = System.Math.Clamp(this.currentScore + delta, this.GetEscapeScoreTarget(), this.GetCatchScoreTarget());
        if (nextScore == this.currentScore)
            return;

        this.currentScore = nextScore;
        this.specialTriggerEvaluationDirty = true;
        this.EvaluateScoreOutcome();

        if (this.state == BulletHellFishingMenuState.Playing && this.specialTriggerEvaluationDirty)
            this.EvaluateSpecialTriggerState();
    }

    // ----------------------------
    // 現在スコアが成功条件か失敗条件に達したかを判定する。
    // ----------------------------
    private void EvaluateScoreOutcome()
    {
        if (this.state != BulletHellFishingMenuState.Playing)
            return;

        if (this.IsDebugSession && this.debugOptions?.PreventCompletion == true)
            return;

        if (this.currentScore >= this.GetCatchScoreTarget())
        {
            this.QueueSuccess();
            return;
        }

        if (this.currentScore <= this.GetEscapeScoreTarget())
            this.QueueFailure();
    }

    // ----------------------------
    // 現在スコアの進行率を 0〜1 で取得する。
    // ----------------------------
    private float GetProgressNormalized()
    {
        int escapeScore = this.GetEscapeScoreTarget();
        int catchScore = this.GetCatchScoreTarget();
        float range = catchScore - escapeScore;
        if (range <= 0f)
            return 0.5f;

        return MathHelper.Clamp((this.currentScore - escapeScore) / range, 0f, 1f);
    }

    // ----------------------------
    // 成功に必要なポイントを取得する。
    // ----------------------------
    private int GetCatchScoreTarget()
    {
        return this.resolvedConfig.CatchScore > 0 ? this.resolvedConfig.CatchScore : 100;
    }

    // ----------------------------
    // スコア増加量を取得する。
    // ----------------------------
    private int GetBlueOrbScoreGain()
    {
        return this.resolvedConfig.BlueOrbScoreGain >= 0 ? this.resolvedConfig.BlueOrbScoreGain : 10;
    }

    // ----------------------------
    // 被ダメージ減点を取得する。
    // ----------------------------
    private int GetDamagePenalty()
    {
        return this.resolvedConfig.DamagePenalty >= 0 ? this.resolvedConfig.DamagePenalty : 14;
    }

    // ----------------------------
    // 失敗になるポイントを取得する。
    // ----------------------------
    private int GetEscapeScoreTarget()
    {
        return this.resolvedConfig.EscapeScore < 0 ? this.resolvedConfig.EscapeScore : -80;
    }

    // ----------------------------
    // 現在の魚描画中心Y座標を取得する。
    // ----------------------------
    private float GetCurrentFishRenderCenterY(Rectangle playAreaRect)
    {
        if (!this.fishRenderYInitialized)
        {
            this.currentFishRenderCenterY = this.GetFixedFishCenterY(playAreaRect);
            this.fishRenderYInitialized = true;
        }

        return this.currentFishRenderCenterY;
    }

    // ----------------------------
    // 固定演出時の魚中心Y座標を取得する。
    // ----------------------------
    private float GetFixedFishCenterY(Rectangle playAreaRect)
    {
        Rectangle fishBandRect = this.cachedFishBandRect;
        return fishBandRect.Y + 96f;
    }

    // ----------------------------
    // 魚スプライトの描画位置を現在の魚位置へ追従させる。
    // ----------------------------
    private void UpdateFishRenderPosition(TimeSpan elapsedTime)
    {
        _ = elapsedTime;
        if (this.fishRenderYInitialized)
            return;

        Rectangle playAreaRect = this.GetPlayAreaRect();
        this.currentFishRenderCenterY = this.GetFixedFishCenterY(playAreaRect);
        this.fishRenderYInitialized = true;
    }

    // ----------------------------
    // 次の鳥出現までの待ち時間(ms)を取得する。
    // ----------------------------
    private int GetNextWaveSpawnDelayMs()
    {
        return WaveCommon.CreateNextSpawnDelayMs(this.currentWaveSpawnIntervalMs);
    }

    // ----------------------------
    // 次の鳥出現待ち時間を初期状態へ戻す。
    // ----------------------------
    private void ResetWaveSpawnTimer()
    {
        this.waveSpawnElapsedMs = 0;
        this.nextWaveSpawnDelayMs = this.GetNextWaveSpawnDelayMs();
    }

    // ----------------------------
    // 同時表示上限まであと何羽出せるかを取得する。
    // ----------------------------
    private int GetRemainingWaveSpawnSlots()
    {
        if (this.currentWaveMaxActiveCount == int.MaxValue)
            return int.MaxValue;

        return System.Math.Max(0, this.currentWaveMaxActiveCount - this.CountActiveWavesForCurrentGeneration());
    }

    // ----------------------------
    // 条件に合う数を数える。
    // ----------------------------
    private int CountActiveWavesForCurrentGeneration()
    {
        int count = 0;
        foreach (BhfWaveObstacle wave in this.activeWaves)
        {
            if (wave.SpawnGeneration == this.currentSpawnGeneration)
                count++;
        }

        return count;
    }

    // ----------------------------
    // 現在世代の予約済み弾だけを取得する。
    // ----------------------------
    private List<BhfScheduledRedOrb> GetScheduledRedOrbsForCurrentGeneration()
    {
        this.redScheduleBuffer.Clear();
        foreach (BhfScheduledRedOrb scheduled in this.scheduledRedOrbs)
        {
            if (scheduled.SpawnGeneration == this.currentSpawnGeneration)
                this.redScheduleBuffer.Add(scheduled);
        }

        return this.redScheduleBuffer;
    }

    // ----------------------------
    // 現在世代で画面上にある弾だけを取得する。
    // ----------------------------
    private List<BhfFallingOrb> GetRedOrbsForCurrentGeneration()
    {
        this.redActiveOrbBuffer.Clear();
        foreach (BhfFallingOrb orb in this.activeOrbs)
        {
            if (orb.IsRed && orb.SpawnGeneration == this.currentSpawnGeneration)
                this.redActiveOrbBuffer.Add(orb);
        }

        return this.redActiveOrbBuffer;
    }

    // ----------------------------
    // 弾同士の最小出現間隔(ms)を取得する。
    // ----------------------------
    private int GetRedOrbMinGapMs()
    {
        return System.Math.Max(20, System.Math.Max(this.currentRedMinHitGapFromBlueMs, this.currentRedMinHitGapFromRedMs));
    }

    // ----------------------------
    // 予約済みの弾を出現時刻順に挿入する。
    // ----------------------------
    private void InsertScheduledRedOrbSorted(BhfScheduledRedOrb scheduled)
    {
        int insertIndex = this.scheduledRedOrbs.Count;
        while (insertIndex > 0 && this.scheduledRedOrbs[insertIndex - 1].HitTimeMs > scheduled.HitTimeMs)
            insertIndex--;

        this.scheduledRedOrbs.Insert(insertIndex, scheduled);
    }

    // ----------------------------
    // 成功までに必要な残りポイントを取得する。
    // ----------------------------
    private int GetRemainingCatchPoints()
    {
        return System.Math.Max(0, this.GetCatchScoreTarget() - this.currentScore);
    }

    // ----------------------------
    // 重み付き候補の中から使用する移動パターンを選ぶ。
    // ----------------------------
    private BhfOrbMotionType? TrySelectWeightedMotion(System.Collections.Generic.IReadOnlyList<BhfWeightedMotionReference> motionPool)
    {
        if (motionPool is null || motionPool.Count == 0)
            return null;

        int totalWeight = 0;
        foreach (BhfWeightedMotionReference reference in motionPool)
            totalWeight += System.Math.Max(0, reference.Weight);

        if (totalWeight <= 0)
            return null;

        int roll = Game1.random.Next(totalWeight);
        int cursor = 0;
        foreach (BhfWeightedMotionReference reference in motionPool)
        {
            int weight = System.Math.Max(0, reference.Weight);
            cursor += weight;
            if (roll >= cursor)
                continue;

            if (TryMapMotionIdToOrbMotionType(reference.MotionId, out BhfOrbMotionType mapped))
                return mapped;

            return null;
        }

        return null;
    }

    // ----------------------------
    // マップ軌道IDへ落下物軌道種類を試み、成功した時だけ返す。
    // ----------------------------
    private static bool TryMapMotionIdToOrbMotionType(string? motionId, out BhfOrbMotionType motionType)
    {
        motionType = BhfOrbMotionType.Straight;
        if (string.IsNullOrWhiteSpace(motionId))
            return false;

        string normalized = motionId.Trim().ToLowerInvariant();
        if (normalized.Contains("wave"))
        {
            motionType = BhfOrbMotionType.Wavy;
            return true;
        }

        if (normalized.Contains("curve"))
        {
            motionType = BhfOrbMotionType.Curved;
            return true;
        }

        if (normalized.Contains("angle") || normalized.Contains("aim") || normalized.Contains("fan") || normalized.Contains("shotgun"))
        {
            motionType = BhfOrbMotionType.Angled;
            return true;
        }

        if (normalized.Contains("straight"))
        {
            motionType = BhfOrbMotionType.Straight;
            return true;
        }

        return false;
    }

    // ----------------------------
    // 拍分割を解析する。
    // ----------------------------
    private static BhfBeatGridDivision ParseBeatDivision(string? beatDivision)
    {
        if (string.Equals(beatDivision, "4/4", System.StringComparison.OrdinalIgnoreCase))
            return BhfBeatGridDivision.FourBeat;

        return string.Equals(beatDivision, "16/16", System.StringComparison.OrdinalIgnoreCase)
            ? BhfBeatGridDivision.SixteenthBeat
            : BhfBeatGridDivision.EightBeat;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static BhfResolvedEncounterConfiguration CreateFallbackResolvedConfig(EncounterSnapshot snapshot)
    {
        return new BhfResolvedEncounterConfiguration
        {
            FishId = snapshot.FishId,
            FishKey = $"fallback:{snapshot.FishId}",
            DifficultyModeId = "normal",
            NormalizedDifficultyBand = Data.BhfDataResolver.NormalizeDifficultyBand(snapshot.FishDifficulty),
            CatchScore = 100,
            EscapeScore = -80,
            BlueOrbScoreGain = 10,
            DamagePenalty = 14,
            MissedBlueOrbPenalty = 0,
            NormalSetupIds = new System.Collections.Generic.List<string> { "__fallback_default" },
            InitialBpm = PreviewBeatGridBpm,
            InitialBeatDivision = "8/8",
            InitialFishMoveSpeedPxPerSecond = FishBaseMoveSpeedPxPerSecond + (snapshot.FishDifficulty * FishDifficultySpeedFactor),
            InitialBlueEnabled = true,
            InitialBlueBehaviorId = "random",
            InitialBlueArgs = new BhfBlueBehaviorArgs { BehaviorSpeed = 1f, BeatCount = 8 },
            InitialBlueSpawnRule = "onePerBeat",
            InitialBlueLandingRangeRatioMin = 0.24f,
            InitialBlueLandingRangeRatioMax = 0.76f,
            InitialBlueMinHitGapFromRedMs = 120,
            InitialRedEnabled = true,
            InitialRedBehaviorId = "shotgun",
            InitialRedArgs = new BhfRedBehaviorArgs { Density = 1f, OrbSpeed = 1f, BehaviorSpeed = 1f, Aim = "direction", Direction = 0f, Rate = 1f, HomingEnabled = false, HomingStrength = 0f, HomingDuration = 0f, HomingStartDelay = 0f, HomingIgnoreRadius = 40f, HomingSpeedControl = 0f, AlternateSweep = false, PhaseOffset = 0f, CenterAngle = 0f, StartAngle = null, EndAngle = null, FireDelay = 0f, InitialSpeed = 1f, Acceleration = 0f },
            InitialRedSpawnCount = 1,
            InitialRedMinHitGapFromBlueMs = 140,
            InitialRedMinHitGapFromRedMs = 70,
            InitialWaveBehaviorId = "left",
            InitialWaveEnabled = true,
            InitialWaveSpawnIntervalMs = 0,
            InitialWaveMaxActiveCount = 2,
            InitialWaveSpeedPxPerSecond = 220f,
            InitialWaveWidth = BaseWaveWidth,
            InitialWaveHeight = BaseWaveHeight,
            InitialWaveSpawnSide = "left",
            PresetId = "night"
        };
    }

    // ----------------------------
    // 難易度補正を釣りバー設定へ反映する。
    // ----------------------------
    private static BhfBarTuning ApplyDifficultyToBarTuning(BhfBarTuning baseTuning, BhfResolvedEncounterConfiguration resolvedConfig)
    {
        BhfBarTuningModifier modifier = new()
        {
            WidthScale = resolvedConfig.BarVisualWidthMultiplier,
            MoveSpeedScale = resolvedConfig.BarMoveSpeedMultiplier,
            JumpPeakScale = resolvedConfig.JumpHeightMultiplier,
            JumpDurationScale = resolvedConfig.JumpTimeMultiplier
        };

        return baseTuning.Apply(modifier);
    }

    // ----------------------------
    // 現在のリズム経過時間(ms)を取得する。
    // ----------------------------
    private double GetCurrentRhythmTimeMs()
    {
        return (this.beatGridClock.TotalStepCount * this.beatGridClock.StepIntervalMs) + this.beatGridClock.ElapsedInStepMs;
    }

    // ----------------------------
    // 新しい対象を生成して一覧へ追加する。
    // ----------------------------
    private void SpawnWave(Rectangle waveLaneRect)
    {
        this.SpawnWaveForCurrentBehavior(waveLaneRect);
    }

    // ----------------------------
    // 新しい対象を生成して一覧へ追加する。
    // ----------------------------
    private void SpawnWaveForCurrentBehavior(Rectangle waveLaneRect)
    {
        int remainingSlots = this.GetRemainingWaveSpawnSlots();
        if (remainingSlots <= 0)
            return;

        IBhfWaveBehaviorResolver resolver = this.GetCurrentWaveBehaviorResolver();
        BhfWaveSpawnContext context = new()
        {
            WaveLaneRect = waveLaneRect,
            SpawnGeneration = this.currentSpawnGeneration,
            SpeedPxPerSecond = this.currentWaveSpeedPxPerSecond,
            Width = this.GetConfiguredWaveWidth(),
            Height = this.GetConfiguredWaveHeight(),
            SpawnSide = this.currentWaveSpawnSide,
            NextWaveSpawnsFromLeft = this.nextWaveSpawnsFromLeft
        };

        this.waveSpawnBuffer.Clear();
        resolver.SpawnWave(context, this.waveSpawnBuffer);
        this.nextWaveSpawnsFromLeft = context.NextWaveSpawnsFromLeft;

        foreach (BhfWaveObstacle wave in this.waveSpawnBuffer)
        {
            if (remainingSlots <= 0)
                break;

            wave.SpawnGeneration = this.currentSpawnGeneration;
            this.activeWaves.Add(wave);
            remainingSlots--;
        }
    }

    // ----------------------------
    // 鳥障害物が通る帯の矩形を取得する。
    // ----------------------------
    private Rectangle GetWaveLaneRect(Rectangle playerBarTrackRect)
    {
        int laneHeight = System.Math.Max(48, (int)System.MathF.Ceiling(this.GetConfiguredWaveHeight() + 10f));
        int laneCenterY = playerBarTrackRect.Center.Y - HazardLaneVerticalOffset;
        return new Rectangle(
            playerBarTrackRect.X,
            laneCenterY - (laneHeight / 2),
            playerBarTrackRect.Width,
            laneHeight);
    }

    // ----------------------------
    // 設定済みの鳥の幅を取得する。
    // ----------------------------
    private float GetConfiguredWaveWidth()
    {
        if (this.birdsTexture is null)
            return this.currentWaveWidth;

        return WaveCrowFrameWidth * WaveCrowScale;
    }

    // ----------------------------
    // 設定済みの鳥の高さを取得する。
    // ----------------------------
    private float GetConfiguredWaveHeight()
    {
        if (this.birdsTexture is null)
            return this.currentWaveHeight;

        return WaveCrowFrameHeight * WaveCrowScale;
    }

    // ----------------------------
    // 設定中の魚移動挙動に従って魚位置を更新する。
    // ----------------------------
    private void UpdateFishMovement(TimeSpan elapsedTime)
    {
        Rectangle playAreaRect = this.GetPlayAreaRect();
        Rectangle fishBandRect = this.cachedFishBandRect;
        this.UpdateFishMovementBehavior(elapsedTime, fishBandRect);
    }

    // ----------------------------
    // 魚の移動速度を取得する。
    // ----------------------------
    private float GetFishMoveSpeedPxPerSecond()
    {
        if (this.currentFishMoveSpeedPxPerSecond > 0f)
            return this.currentFishMoveSpeedPxPerSecond;

        return FishBaseMoveSpeedPxPerSecond + (this.snapshot.FishDifficulty * FishDifficultySpeedFactor);
    }

    // ----------------------------
    // 魚が移動できる範囲の矩形を取得する。
    // ----------------------------
    private Rectangle GetFishMovementBoundsRect(Rectangle fishBandRect)
    {
        return this.cachedFishMovementBoundsRect;
    }

    // ----------------------------
    // 魚移動の初期位置と境界をまだ未設定なら確定する。
    // ----------------------------
    private void EnsureFishMovementInitialized(Rectangle fishBandRect)
    {
        Rectangle bounds = this.GetFishMovementBoundsRect(fishBandRect);
        float minCenter = bounds.Left;
        float maxCenter = bounds.Right;

        if (!this.fishMovementInitialized)
        {
            this.fishCenterX = bounds.Center.X;
            this.fishMoveDirection = 1f;
            this.fishMovementInitialized = true;
            return;
        }

        this.fishCenterX = Math.Clamp(this.fishCenterX, minCenter, maxCenter);
    }

    // ----------------------------
    // 入力と慣性に応じてプレイヤーバー位置を更新する。
    // ----------------------------
    private void UpdatePlayerBar(TimeSpan elapsedTime)
    {
        Rectangle playAreaRect = this.GetPlayAreaRect();
        this.EnsurePlayerBarInitialized(playAreaRect);

        float deltaSeconds = (float)elapsedTime.TotalSeconds;

        BhfInputSnapshot inputSnapshot = this.inputManager.CurrentSnapshot;
        this.playerBarCenterX += inputSnapshot.HorizontalAxis * this.barTuning.MoveSpeedPxPerSecond * deltaSeconds;

        Rectangle trackRect = this.GetPlayerBarTrackRect(playAreaRect);
        float minCenter = trackRect.Left + (this.barTuning.VisualWidth * 0.5f);
        float maxCenter = trackRect.Right - (this.barTuning.VisualWidth * 0.5f);
        this.playerBarCenterX = Math.Clamp(this.playerBarCenterX, minCenter, maxCenter);

        float visualTarget = Math.Clamp(this.playerBarCenterX, minCenter, maxCenter);
        float displacement = visualTarget - this.playerBarVisualCenterX;
        this.playerBarVisualVelocityX += displacement * BarVisualSpringStiffness * deltaSeconds;
        this.playerBarVisualVelocityX *= System.MathF.Exp(-BarVisualSpringDamping * deltaSeconds);
        this.playerBarVisualCenterX += this.playerBarVisualVelocityX * deltaSeconds;
        float visualLagPx = BarVisualMaxLagPx * this.equipmentEffects.VisualLagScale;
        this.playerBarVisualCenterX = Math.Clamp(this.playerBarVisualCenterX, visualTarget - visualLagPx, visualTarget + visualLagPx);
        this.playerBarVisualCenterX = Math.Clamp(this.playerBarVisualCenterX, minCenter, maxCenter);
    }

    // ----------------------------
    // 矩形を取得する。
    // ----------------------------
    private Rectangle GetPlayAreaRect()
    {
        return this.cachedPlayAreaRect;
    }

    // ----------------------------
    // プレイヤーバーの移動範囲の矩形を取得する。
    // ----------------------------
    private Rectangle GetPlayerBarTrackRect(Rectangle playAreaRect)
    {
        return this.cachedPlayerBarTrackRect;
    }

    // ----------------------------
    // プレイヤーバーの矩形を取得する。
    // ----------------------------
    private Rectangle GetPlayerBarRect(Rectangle playAreaRect)
    {
        this.EnsurePlayerBarInitialized(playAreaRect);
        Rectangle trackRect = this.GetPlayerBarTrackRect(playAreaRect);
        int barX = (int)MathF.Round(this.playerBarCenterX - (this.barTuning.VisualWidth * 0.5f));
        int barY = trackRect.Y + ((trackRect.Height - this.barTuning.VisualHeight) / 2);
        return new Rectangle(barX, barY, this.barTuning.VisualWidth, this.barTuning.VisualHeight);
    }

    // ----------------------------
    // プレイヤーバーの描画矩形を取得する。
    // ----------------------------
    private Rectangle GetPlayerBarVisualRect(Rectangle playAreaRect)
    {
        this.EnsurePlayerBarInitialized(playAreaRect);
        Rectangle trackRect = this.GetPlayerBarTrackRect(playAreaRect);
        int barX = (int)MathF.Round(this.playerBarVisualCenterX - (this.barTuning.VisualWidth * 0.5f));
        int barY = trackRect.Y + ((trackRect.Height - this.barTuning.VisualHeight) / 2);
        return new Rectangle(barX, barY, this.barTuning.VisualWidth, this.barTuning.VisualHeight);
    }

    // ----------------------------
    // プレイヤーバーの初期位置をまだ未設定なら中央に確定する。
    // ----------------------------
    private void EnsurePlayerBarInitialized(Rectangle playAreaRect)
    {
        Rectangle trackRect = this.GetPlayerBarTrackRect(playAreaRect);

        if (!this.playerBarInitialized)
        {
            this.playerBarCenterX = trackRect.Center.X;
            this.playerBarVisualCenterX = this.playerBarCenterX;
            this.playerBarVisualVelocityX = 0f;
            this.playerBarInitialized = true;
            return;
        }

        float minCenter = trackRect.Left + (this.barTuning.VisualWidth * 0.5f);
        float maxCenter = trackRect.Right - (this.barTuning.VisualWidth * 0.5f);
        this.playerBarCenterX = Math.Clamp(this.playerBarCenterX, minCenter, maxCenter);
        this.playerBarVisualCenterX = Math.Clamp(this.playerBarVisualCenterX, minCenter, maxCenter);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawFooter(SpriteBatch b, Rectangle footerRect)
    {
        string helpText = this.state switch
        {
            BulletHellFishingMenuState.Intro => this.IsDebugSession ? this.footerIntroDebugText : this.footerIntroText,
            BulletHellFishingMenuState.Playing => this.IsDebugSession ? this.footerPlayingDebugText : this.footerPlayingText,
            BulletHellFishingMenuState.Success => this.footerSuccessText,
            BulletHellFishingMenuState.Failure => this.IsRetryPromptVisible ? this.footerFailureRetryText : this.footerFailureText,
            _ => string.Empty,
        };

        Utility.drawTextWithShadow(
            b,
            helpText,
            Game1.smallFont,
            new Vector2(footerRect.X + 20, footerRect.Y + 12),
            Color.White);
    }

    private bool IsRetryPromptVisible => this.enableRetryOnFailure && (!this.IsDebugSession || this.IsDebugDemoPlaySession) && this.state == BulletHellFishingMenuState.Failure && this.stateElapsedMs >= FailureHoldDurationMs;

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawFailureRetryPrompt(SpriteBatch b)
    {
        if (!this.IsRetryPromptVisible)
            return;

        Rectangle overlayRect = new(this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height);
        Rectangle panelRect = this.GetRetryPromptPanelBounds();
        Rectangle retryButtonBounds = this.GetRetryButtonBounds();
        Rectangle giveUpButtonBounds = this.GetGiveUpButtonBounds();
        Rectangle playerBounds = new(panelRect.X + 180, panelRect.Y + 76, panelRect.Width - 360, 116);

        b.Draw(Game1.staminaRect, overlayRect, new Color(0, 0, 0, 160));
        IClickableMenu.drawTextureBox(b, panelRect.X, panelRect.Y, panelRect.Width, panelRect.Height, Color.White);

        string title = this.retryPromptTitleText;
        Vector2 titleSize = Game1.dialogueFont.MeasureString(title);
        Vector2 titlePosition = new(
            panelRect.Center.X - (titleSize.X * 0.5f),
            panelRect.Y + 30);

        Utility.drawTextWithShadow(
            b,
            title,
            Game1.dialogueFont,
            titlePosition,
            Game1.textColor);

        PlayerVisualRenderer.DrawCollapsedPlayerFullBody(b, Game1.player, playerBounds, 0.901f, this.introPlayerFrame, emphasize: true);

        this.DrawRetryPromptButton(b, retryButtonBounds, this.retryPromptRetryText, this.retryPromptSelectRetry);
        this.DrawRetryPromptButton(b, giveUpButtonBounds, this.retryPromptGiveUpText, !this.retryPromptSelectRetry);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawRetryPromptButton(SpriteBatch b, Rectangle bounds, string label, bool selected)
    {
        Color fillColor = selected ? new Color(88, 156, 231) : new Color(48, 72, 102);
        Color borderColor = selected ? new Color(247, 236, 166) : new Color(188, 206, 226);
        Color textColor = selected ? Color.White : new Color(232, 240, 250);

        b.Draw(Game1.staminaRect, bounds, fillColor);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Y, bounds.Width, 3), borderColor);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Bottom - 3, bounds.Width, 3), borderColor);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Y, 3, bounds.Height), borderColor);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.Right - 3, bounds.Y, 3, bounds.Height), borderColor);

        Vector2 textSize = Game1.smallFont.MeasureString(label);
        Vector2 textPosition = new(
            bounds.Center.X - (textSize.X * 0.5f),
            bounds.Center.Y - (textSize.Y * 0.5f));

        Utility.drawTextWithShadow(b, label, Game1.smallFont, textPosition, textColor);
    }

    // ----------------------------
    // リトライ確認パネルの矩形を取得する。
    // ----------------------------
    private Rectangle GetRetryPromptPanelBounds()
    {
        int width = 560;
        int height = 300;
        return new Rectangle(
            this.xPositionOnScreen + ((this.width - width) / 2),
            this.yPositionOnScreen + ((this.height - height) / 2) - 8,
            width,
            height);
    }

    // ----------------------------
    // リトライボタンの矩形を取得する。
    // ----------------------------
    private Rectangle GetRetryButtonBounds()
    {
        Rectangle panelRect = this.GetRetryPromptPanelBounds();
        int buttonWidth = 200;
        int buttonHeight = 54;
        int gap = 18;
        int totalWidth = (buttonWidth * 2) + gap;
        int startX = panelRect.X + ((panelRect.Width - totalWidth) / 2);
        int y = panelRect.Bottom - buttonHeight - 26;
        return new Rectangle(startX, y, buttonWidth, buttonHeight);
    }

    // ----------------------------
    // 諦めるボタンの矩形を取得する。
    // ----------------------------
    private Rectangle GetGiveUpButtonBounds()
    {
        Rectangle retryButtonBounds = this.GetRetryButtonBounds();
        return new Rectangle(retryButtonBounds.Right + 18, retryButtonBounds.Y, retryButtonBounds.Width, retryButtonBounds.Height);
    }

    // ----------------------------
    // 受け取った入力やイベントに応じて処理する。
    // ----------------------------
    private bool HandleRetryPromptKeyPress(Keys key)
    {
        switch (key)
        {
            case Keys.Left:
            case Keys.A:
                this.retryPromptSelectRetry = true;
                Game1.playSound("smallSelect");
                return true;

            case Keys.Right:
            case Keys.D:
                this.retryPromptSelectRetry = false;
                Game1.playSound("smallSelect");
                return true;

            case Keys.Enter:
                this.ConfirmFailureSelection(this.retryPromptSelectRetry);
                return true;

        }

        if (this.inputManager.IsGiveUpKey(key))
        {
            this.ConfirmFailureSelection(retry: false);
            return true;
        }

        return false;
    }

    // ----------------------------
    // 受け取った入力やイベントに応じて処理する。
    // ----------------------------
    private bool HandleRetryPromptGamePadButton(Buttons button)
    {
        switch (button)
        {
            case Buttons.DPadLeft:
                this.retryPromptSelectRetry = true;
                Game1.playSound("smallSelect");
                return true;

            case Buttons.DPadRight:
                this.retryPromptSelectRetry = false;
                Game1.playSound("smallSelect");
                return true;

            case Buttons.A:
            case Buttons.Start:
                this.ConfirmFailureSelection(this.retryPromptSelectRetry);
                return true;

        }

        if (this.inputManager.IsGiveUpButton(button))
        {
            this.ConfirmFailureSelection(retry: false);
            return true;
        }

        return false;
    }

    // ----------------------------
    // リトライ確認で選ばれた項目を確定する。
    // ----------------------------
    private void ConfirmFailureSelection(bool retry)
    {
        if (retry)
        {
            Game1.playSound("smallSelect");
            this.RestartEncounterFromBeginning();
            return;
        }

        Game1.playSound("bigDeSelect");
        this.FinishFailure();
    }

    // ----------------------------
    // 同じ設定のまま遭遇を最初からやり直す。
    // ----------------------------
    private void RestartEncounterFromBeginning()
    {
        this.completionQueued = false;
        this.retryPromptSelectRetry = true;
        this.challengeBaitRemainingFishCount = this.equipmentEffects.ChallengeBaitStartCount;
        this.jumpPreviewFlashMs = 0;
        this.playerBarCenterX = 0f;
        this.playerBarVisualCenterX = 0f;
        this.playerBarVisualVelocityX = 0f;
        this.playerBarInitialized = false;
        this.jumpState = BhfJumpState.Grounded;
        this.jumpElapsedMs = 0;
        this.currentJumpOffsetPx = 0f;
        this.fishCenterX = 0f;
        this.fishMoveDirection = 1f;
        this.fishMovementInitialized = false;
        this.currentScore = 0;
        this.collectedOrbCount = 0;
        this.missedOrbCount = 0;
        this.redCollectedOrbCount = 0;
        this.waveHitCount = 0;
        this.activeOrbs.Clear();
        this.spawnedOrbHitSteps.Clear();
        this.scheduledRedOrbs.Clear();
        this.activeWaves.Clear();
        this.activeTreasureChest = null;
        this.scheduledTreasureHitStep = null;
        this.treasureResolvedCollected = false;
        this.treasureResolutionLocked = false;
        this.perfectCatchActive = true;
        this.successPerfectCelebration = false;
        this.successTreasureCelebration = false;
        this.successTreasureAutoAwardedBeforeSpawn = false;
        this.currentFishRenderCenterY = 0f;
        this.fishRenderYInitialized = false;
        this.barrierActiveRemainingMs = 0;
        this.barrierCooldownRemainingMs = 0;
        this.encounterMusicStarted = false;
        this.soundManager.ResetMinigameMusicForRetry();
        this.InitializeEncounterRuntime();
        this.ChangeState(BulletHellFishingMenuState.Intro);
    }

    // ----------------------------
    // プレイヤーバーの当たり判定矩形を取得する。
    // ----------------------------
    private Rectangle GetPlayerBarCollisionRect(Rectangle playerBarRect)
    {
        return playerBarRect;
    }

    // ----------------------------
    // プレイヤーバーの被弾判定矩形を取得する。
    // ----------------------------
    private Rectangle GetPlayerBarHazardCollisionRect(Rectangle playerBarRect)
    {
        Rectangle fullCollisionRect = this.GetPlayerBarCollisionRect(playerBarRect);
        int size = System.Math.Max(27, (int)System.MathF.Round(this.barTuning.HazardCoreSize * this.resolvedConfig.WaveCoreHitboxMultiplier * 1.5f));
        int centerY = fullCollisionRect.Center.Y - HazardLaneVerticalOffset - (int)System.MathF.Round(this.currentJumpOffsetPx);
        return new Rectangle(
            fullCollisionRect.Center.X - (size / 2),
            centerY - (size / 2),
            size,
            size);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawPlayerCatchBar(SpriteBatch b, Rectangle playerBarTrackRect, Rectangle playerBarRect)
    {
        if (this.temporarySprites1Texture is not null)
        {
            int sparkleEndPadding = 18;
            Rectangle sparkleShadowRect = new(
                playerBarRect.X + sparkleEndPadding,
                playerBarRect.Center.Y + 2,
                System.Math.Max(10, playerBarRect.Width - (sparkleEndPadding * 2)),
                4);
            Rectangle sparkleGlowRect = new(
                sparkleShadowRect.X,
                sparkleShadowRect.Y - 2,
                sparkleShadowRect.Width,
                4);
            Rectangle sparkleCoreRect = new(
                sparkleGlowRect.X,
                sparkleGlowRect.Y + 1,
                sparkleGlowRect.Width,
                2);

            b.Draw(Game1.staminaRect, sparkleShadowRect, new Color(18, 30, 42, 90));
            b.Draw(Game1.staminaRect, sparkleGlowRect, new Color(90, 180, 225, 72));
            b.Draw(Game1.staminaRect, sparkleCoreRect, new Color(214, 244, 255, 110));
            this.DrawSparkleRibbon(b, sparkleGlowRect, 0.884f);

            Vector2 leftFairyPosition = new(playerBarRect.Left + 6, playerBarRect.Center.Y - 2);
            Vector2 rightFairyPosition = new(playerBarRect.Right - 6, playerBarRect.Center.Y - 2);
            this.DrawBarFairySprite(b, leftFairyPosition, FairyBarSpriteScale, 0.885f);
            this.DrawBarFairySprite(b, rightFairyPosition, FairyBarSpriteScale, 0.885f, SpriteEffects.FlipHorizontally);
            return;
        }

        int endPadding = 14;
        Rectangle vineShadowRect = new(
            playerBarRect.X + endPadding,
            playerBarRect.Center.Y + 2,
            System.Math.Max(8, playerBarRect.Width - (endPadding * 2)),
            2);
        Rectangle vineRect = new(
            vineShadowRect.X,
            vineShadowRect.Y - 1,
            vineShadowRect.Width,
            2);
        Rectangle vineHighlightRect = new(
            vineRect.X,
            vineRect.Y,
            vineRect.Width,
            1);

        b.Draw(Game1.staminaRect, vineShadowRect, new Color(28, 48, 20, 95));
        b.Draw(Game1.staminaRect, vineRect, new Color(73, 128, 74));
        b.Draw(Game1.staminaRect, vineHighlightRect, new Color(176, 228, 150));

        Vector2 leftJunimoPosition = new(playerBarRect.Left + 6, playerBarRect.Center.Y - 2);
        Vector2 rightJunimoPosition = new(playerBarRect.Right - 6, playerBarRect.Center.Y - 2);

        this.DrawJunimoSprite(b, leftJunimoPosition, JunimoBarJunimoScale, Color.LimeGreen, 0.885f);
        this.DrawJunimoSprite(b, rightJunimoPosition, JunimoBarJunimoScale, Color.LimeGreen, 0.885f, SpriteEffects.FlipHorizontally);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawSparkleRibbon(SpriteBatch b, Rectangle ribbonRect, float layerDepth)
    {
        if (this.temporarySprites1Texture is null || ribbonRect.Width <= 0 || ribbonRect.Height <= 0)
            return;

        double totalMs = Game1.currentGameTime.TotalGameTime.TotalMilliseconds;
        int sparkleCount = System.Math.Max(6, ribbonRect.Width / 20);
        float step = sparkleCount > 1 ? (float)(ribbonRect.Width - 8) / (sparkleCount - 1) : 0f;

        for (int i = 0; i < sparkleCount; i++)
        {
            int frameIndex = (int)((totalMs / 80d) + i) % TemporarySparkleSourceRects.Length;
            Rectangle sourceRect = TemporarySparkleSourceRects[frameIndex];
            Vector2 origin = new(sourceRect.Width / 2f, sourceRect.Height / 2f);
            float bob = System.MathF.Sin((float)(totalMs / 180d) + (i * 0.8f)) * 1.2f;
            Vector2 position = new(ribbonRect.X + 4 + (step * i), ribbonRect.Center.Y + bob);
            float scale = sourceRect.Width <= 5 ? 1.8f : 1.55f;

            b.Draw(
                this.temporarySprites1Texture,
                position + new Vector2(0f, 1f),
                sourceRect,
                new Color(0, 0, 0, 55),
                0f,
                origin,
                scale,
                SpriteEffects.None,
                layerDepth - 0.001f);

            b.Draw(
                this.temporarySprites1Texture,
                position,
                sourceRect,
                Color.White,
                0f,
                origin,
                scale,
                SpriteEffects.None,
                layerDepth);
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawBarFairySprite(SpriteBatch b, Vector2 position, float scale, float layerDepth, SpriteEffects effects = SpriteEffects.None)
    {
        if (this.temporarySprites1Texture is null)
            return;

        int frameIndex = (int)((Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 90d) % TemporaryFairySourceRects.Length);
        Rectangle sourceRect = TemporaryFairySourceRects[frameIndex];
        Vector2 origin = new(sourceRect.Width / 2f, sourceRect.Height / 2f);
        float bob = System.MathF.Sin((float)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 190d) + (effects == SpriteEffects.None ? 0f : 0.8f)) * 1.2f;

        b.Draw(
            this.temporarySprites1Texture,
            position + new Vector2(0f, 2f + bob),
            sourceRect,
            new Color(0, 0, 0, 60),
            0f,
            origin,
            scale,
            effects,
            layerDepth - 0.001f);

        b.Draw(
            this.temporarySprites1Texture,
            position + new Vector2(0f, bob),
            sourceRect,
            Color.White,
            0f,
            origin,
            scale,
            effects,
            layerDepth);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawJunimoMarker(SpriteBatch b, Rectangle anchorRect, float layerDepth)
    {
        Vector2 position = new(anchorRect.Center.X, anchorRect.Center.Y);
        Color tint = this.IsBarrierActive
            ? new Color(120, 240, 255)
            : (this.IsBarrierReady ? Color.LimeGreen : Color.Gray);

        if (this.IsBarrierActive)
            this.DrawBarrierAura(b, position, layerDepth - 0.002f);

        bool animateTitleJunimo = this.IsBarrierReady && !this.IsBarrierActive;
        this.DrawJunimoSprite(b, position, JunimoMarkerScale, tint, layerDepth, SpriteEffects.None, animateTitleJunimo);
    }

    private bool IsBarrierReady => this.barrierCooldownRemainingMs <= 0;

    private bool IsBarrierActive => this.barrierActiveRemainingMs > 0;

    // ----------------------------
    // バリア中心座標を取得する。
    // ----------------------------
    private Vector2 GetBarrierCenter()
    {
        Rectangle playAreaRect = this.GetPlayAreaRect();
        Rectangle playerBarRect = this.GetPlayerBarRect(playAreaRect);
        Rectangle anchorRect = this.GetPlayerBarHazardCollisionRect(playerBarRect);
        return new Vector2(anchorRect.Center.X, anchorRect.Center.Y);
    }

    // ----------------------------
    // バリアの円形範囲が落下物に当たっているかを判定する。
    // ----------------------------
    private bool DoesBarrierIntersectOrb(BhfFallingOrb orb)
    {
        if (!this.IsBarrierActive)
            return false;

        Vector2 center = this.GetBarrierCenter();
        float dx = orb.Position.X - center.X;
        float dy = orb.Position.Y - center.Y;
        float radius = BarrierRadiusPx + orb.Radius;
        return (dx * dx) + (dy * dy) <= radius * radius;
    }

    // ----------------------------
    // バリアの円形範囲が鳥障害物に当たっているかを判定する。
    // ----------------------------
    private bool DoesBarrierIntersectWave(Rectangle waveRect)
    {
        if (!this.IsBarrierActive)
            return false;

        return CollisionUtil.CircleIntersectsRectangle(this.GetBarrierCenter(), BarrierRadiusPx, waveRect);
    }

    // ----------------------------
    // バリアを発動できる状態なら有効化する。
    // ----------------------------
    private void TryActivateBarrier()
    {
        if (this.state != BulletHellFishingMenuState.Playing)
            return;

        if (!this.IsBarrierReady)
            return;

        this.barrierActiveRemainingMs = this.barrierDurationMs;
        this.barrierCooldownRemainingMs = this.barrierDurationMs + this.barrierCooldownMs;
        Game1.playSound("wand");
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawBarrierAura(SpriteBatch b, Vector2 center, float layerDepth)
    {
        float pulse = 1f + (0.06f * System.MathF.Sin((float)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / 90d)));
        float outerRadius = BarrierRadiusPx * pulse;
        float innerRadius = System.Math.Max(0f, outerRadius - 8f);
        this.DrawCircleFill(b, center, outerRadius, new Color(120, 240, 255, 52), layerDepth);
        this.DrawCircleFill(b, center, innerRadius, new Color(10, 30, 42, 120), layerDepth + 0.0001f);
        this.DrawCircleRing(b, center, outerRadius, 2f, new Color(180, 250, 255, 180), layerDepth + 0.0002f);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawCircleFill(SpriteBatch b, Vector2 center, float radius, Color color, float layerDepth)
    {
        int intRadius = (int)System.MathF.Ceiling(radius);
        float radiusSq = radius * radius;
        for (int y = -intRadius; y <= intRadius; y++)
        {
            float ySq = y * y;
            if (ySq > radiusSq)
                continue;

            int halfWidth = (int)System.MathF.Sqrt(radiusSq - ySq);
            Rectangle rowRect = new((int)center.X - halfWidth, (int)center.Y + y, (halfWidth * 2) + 1, 1);
            b.Draw(Game1.staminaRect, rowRect, null, color, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawCircleRing(SpriteBatch b, Vector2 center, float radius, float thickness, Color color, float layerDepth)
    {
        float outerRadiusSq = radius * radius;
        float innerRadius = System.Math.Max(0f, radius - thickness);
        float innerRadiusSq = innerRadius * innerRadius;
        int intRadius = (int)System.MathF.Ceiling(radius);
        for (int y = -intRadius; y <= intRadius; y++)
        {
            float ySq = y * y;
            if (ySq > outerRadiusSq)
                continue;

            int outerHalfWidth = (int)System.MathF.Sqrt(outerRadiusSq - ySq);
            int innerHalfWidth = ySq < innerRadiusSq ? (int)System.MathF.Sqrt(innerRadiusSq - ySq) : -1;

            if (innerHalfWidth < 0)
            {
                Rectangle fullRowRect = new((int)center.X - outerHalfWidth, (int)center.Y + y, (outerHalfWidth * 2) + 1, 1);
                b.Draw(Game1.staminaRect, fullRowRect, null, color, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
                continue;
            }

            Rectangle leftRowRect = new((int)center.X - outerHalfWidth, (int)center.Y + y, System.Math.Max(0, outerHalfWidth - innerHalfWidth), 1);
            Rectangle rightRowRect = new((int)center.X + innerHalfWidth + 1, (int)center.Y + y, System.Math.Max(0, outerHalfWidth - innerHalfWidth), 1);
            if (leftRowRect.Width > 0)
                b.Draw(Game1.staminaRect, leftRowRect, null, color, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
            if (rightRowRect.Width > 0)
                b.Draw(Game1.staminaRect, rightRowRect, null, color, 0f, Vector2.Zero, SpriteEffects.None, layerDepth);
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawJunimoSprite(SpriteBatch b, Vector2 position, float scale, Color tint, float layerDepth, SpriteEffects effects = SpriteEffects.None, bool animateTitleJunimo = false)
    {
        Texture2D texture = this.junimoTexture ?? Game1.mouseCursors;
        Rectangle sourceRect = new(JunimoMarkerSourceX, JunimoMarkerSourceY, JunimoMarkerSourceWidth, JunimoMarkerSourceHeight);

        if (animateTitleJunimo && this.titleButtonsTexture is not null)
        {
            int frame = (int)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds / TitleJunimoFrameDurationMs) % TitleJunimoFrameCount;
            texture = this.titleButtonsTexture;
            sourceRect = new Rectangle(TitleJunimoSourceX + (frame * TitleJunimoFrameWidth), TitleJunimoSourceY, TitleJunimoFrameWidth, TitleJunimoFrameHeight);
        }

        Vector2 origin = new(sourceRect.Width / 2f, sourceRect.Height / 2f);

        b.Draw(
            texture,
            position + new Vector2(0f, 2f),
            sourceRect,
            new Color(0, 0, 0, 70),
            0f,
            origin,
            scale,
            effects,
            layerDepth - 0.001f);

        b.Draw(
            texture,
            position,
            sourceRect,
            tint,
            0f,
            origin,
            scale,
            effects,
            layerDepth);
    }

    // ----------------------------
    // タイトルボタンテクスチャの読み込みを試み、成功した時だけ返す。
    // ----------------------------
    private Texture2D? TryLoadTitleButtonsTexture()
    {
        try
        {
            return Game1.content.Load<Texture2D>(@"Minigames\TitleButtons");
        }
        catch
        {
            return null;
        }
    }

    // ----------------------------
    // ジュニモテクスチャの読み込みを試み、成功した時だけ返す。
    // ----------------------------
    private Texture2D? TryLoadJunimoTexture()
    {
        try
        {
            return Game1.content.Load<Texture2D>(@"Characters\Junimo");
        }
        catch
        {
            return null;
        }
    }

    // ----------------------------
    // 火球テクスチャの読み込みを試み、成功した時だけ返す。
    // ----------------------------
    private Texture2D? TryLoadFireballTexture()
    {
        try
        {
            return Game1.content.Load<Texture2D>(@"Characters\Monsters\Fireball");
        }
        catch
        {
            return null;
        }
    }

    // ----------------------------
    // 飛び道具テクスチャの読み込みを試み、成功した時だけ返す。
    // ----------------------------
    private Texture2D? TryLoadProjectileTexture()
    {
        try
        {
            return Game1.content.Load<Texture2D>(@"TileSheets\Projectiles");
        }
        catch
        {
            return null;
        }
    }

    // ----------------------------
    // テクスチャの読み込みを試み、成功した時だけ返す。
    // ----------------------------
    private Texture2D? TryLoadMineCartTexture()
    {
        try
        {
            return Game1.content.Load<Texture2D>(@"Minigames\MineCart");
        }
        catch
        {
            return null;
        }
    }

    // ----------------------------
    // 背景テクスチャの読み込みを試み、成功した時だけ返す。
    // ----------------------------
    private Texture2D? TryLoadBackgroundTexture(string? assetName)
    {
        if (string.IsNullOrWhiteSpace(assetName))
            return null;

        try
        {
            return Game1.content.Load<Texture2D>(assetName.Trim());
        }
        catch
        {
            return null;
        }
    }

    // ----------------------------
    // テクスチャの読み込みを試み、成功した時だけ返す。
    // ----------------------------
    private Texture2D? TryLoadBirdsTexture()
    {
        try
        {
            return Game1.birdsSpriteSheet ?? Game1.content.Load<Texture2D>(@"LooseSprites\birds");
        }
        catch
        {
            return null;
        }
    }

    // ----------------------------
    // temporary_sprites_1テクスチャの読み込みを試み、成功した時だけ返す。
    // ----------------------------
    private Texture2D? TryLoadTemporarySprites1Texture()
    {
        try
        {
            return Game1.temporaryContent.Load<Texture2D>(@"LooseSprites\temporary_sprites_1");
        }
        catch
        {
            return null;
        }
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawHazardArrowTip(SpriteBatch b, Rectangle hazardCoreRect)
    {
        this.DrawJunimoMarker(b, hazardCoreRect, 0.868f);
    }

    // ----------------------------
    // 指定キーの翻訳文を取得し、必要なら置換トークンを適用する。
    // ----------------------------
    private string Translate(string key, object? tokens = null)
    {
        return ModEntry.Instance?.Helper.Translation.Get(key, tokens).ToString() ?? key;
    }

    // ----------------------------
    // 現在の状態で実行できるかを判定する。
    // ----------------------------
    private bool CanStartJump()
    {
        return this.state == BulletHellFishingMenuState.Playing && this.jumpState == BhfJumpState.Grounded;
    }

    private bool IsWaveCollisionSuppressed => this.jumpState != BhfJumpState.Grounded;

    private bool CanCollectOrbDuringJump => true;

    // ----------------------------
    // ジャンプを開始し、残り時間と演出用状態を初期化する。
    // ----------------------------
    private void BeginJump()
    {
        if (!this.CanStartJump())
            return;

        this.jumpState = BhfJumpState.Rising;
        this.jumpElapsedMs = 0;
        this.currentJumpOffsetPx = 0f;
        this.jumpPreviewFlashMs = 160;
        Game1.playSound("dwop");
    }

    // ----------------------------
    // ジャンプの経過時間と現在の高さを更新する。
    // ----------------------------
    private void UpdateJumpState(TimeSpan elapsedTime)
    {
        if (this.state != BulletHellFishingMenuState.Playing)
        {
            this.jumpState = BhfJumpState.Grounded;
            this.jumpElapsedMs = 0;
            this.currentJumpOffsetPx = 0f;
            return;
        }

        if (this.jumpState == BhfJumpState.Grounded)
        {
            this.currentJumpOffsetPx = 0f;
            return;
        }

        this.jumpElapsedMs += elapsedTime.Milliseconds;

        if (this.jumpElapsedMs < this.barTuning.JumpRiseDurationMs)
        {
            this.jumpState = BhfJumpState.Rising;
            float progress = MathHelper.Clamp((float)this.jumpElapsedMs / this.barTuning.JumpRiseDurationMs, 0f, 1f);
            this.currentJumpOffsetPx = MathUtil.EaseOutCubic(progress) * this.barTuning.JumpPeakOffsetPx;
            return;
        }

        if (this.jumpElapsedMs < this.barTuning.JumpRiseDurationMs + this.barTuning.JumpAirborneDurationMs)
        {
            this.jumpState = BhfJumpState.Airborne;
            this.currentJumpOffsetPx = this.barTuning.JumpPeakOffsetPx;
            return;
        }

        if (this.jumpElapsedMs < this.barTuning.JumpTotalDurationMs)
        {
            this.jumpState = BhfJumpState.Falling;
            float fallElapsed = this.jumpElapsedMs - this.barTuning.JumpRiseDurationMs - this.barTuning.JumpAirborneDurationMs;
            float progress = MathHelper.Clamp(fallElapsed / this.barTuning.JumpFallDurationMs, 0f, 1f);
            this.currentJumpOffsetPx = (1f - MathUtil.EaseOutCubic(progress)) * this.barTuning.JumpPeakOffsetPx;
            return;
        }

        this.jumpState = BhfJumpState.Grounded;
        this.jumpElapsedMs = 0;
        this.currentJumpOffsetPx = 0f;
    }

    // ----------------------------
    // デバッグプレビュー中のループ再生状態を更新する。
    // ----------------------------
    private void UpdateDebugPreviewLooping()
    {
    }

    // ----------------------------
    // 成功終了演出を予約し、結果確定待ち状態へ切り替える。
    // ----------------------------
    private void QueueSuccess()
    {
        if (this.completionQueued)
            return;

        if (this.snapshot.HasTreasure && !this.treasureResolutionLocked && this.activeTreasureChest is null)
        {
            this.treasureResolvedCollected = true;
            this.treasureResolutionLocked = true;
            this.successTreasureAutoAwardedBeforeSpawn = true;
        }

        bool finalTreasureCaught = this.snapshot.HasTreasure && (this.snapshot.TreasureCaught || this.treasureResolvedCollected);
        bool finalPerfect = this.perfectCatchActive;

        this.successPerfectCelebration = finalPerfect;
        this.successTreasureCelebration = finalTreasureCaught;
        this.successHoldDurationMs = this.successPerfectCelebration || this.successTreasureCelebration
            ? (this.successTreasureCelebration ? SuccessCelebrationDurationWithTreasureMs : SuccessCelebrationDurationMs)
            : SuccessHoldDurationMs;

        this.completionQueued = true;
        this.soundManager.PlaySuccess();
        if (this.successTreasureCelebration)
            this.soundManager.PlayTreasureCollected();
        if (this.successPerfectCelebration)
            this.PlayPerfectCelebrationCue();
        this.ChangeState(BulletHellFishingMenuState.Success);
    }

    // ----------------------------
    // 失敗終了演出を予約し、結果確定待ち状態へ切り替える。
    // ----------------------------
    private void QueueFailure()
    {
        if (this.completionQueued)
            return;

        this.completionQueued = true;
        this.retryPromptSelectRetry = true;
        this.soundManager.ResetMinigameMusicForRetry();
        this.soundManager.PlayFailure();
        this.ChangeState(BulletHellFishingMenuState.Failure);
    }

    // ----------------------------
    // 成功時の釣果と報酬を確定してメニューを閉じる。
    // ----------------------------
    private void FinishSuccess()
    {
        if (this.state == BulletHellFishingMenuState.Closed)
            return;

        this.soundManager.OnMenuClosed();
        this.state = BulletHellFishingMenuState.Closed;
        if (this.ShouldReturnToDebugLauncherOnCompletion())
        {
            this.TryReturnToDebugLauncher();
            return;
        }

        if (this.IsDebugSession)
        {
            Game1.exitActiveMenu();
            return;
        }

        EncounterSnapshot resultSnapshot = this.snapshot
            .WithPerfect(this.perfectCatchActive)
            .WithChallengeBaitFishCount(this.challengeBaitRemainingFishCount);

        if (this.snapshot.HasTreasure)
            resultSnapshot = resultSnapshot.WithTreasureCaught(this.snapshot.TreasureCaught || this.treasureResolvedCollected);

        this.resultDispatcher.CompleteSuccess(this.fishingRod, resultSnapshot);
    }

    // ----------------------------
    // 失敗時の後始末を行い、必要ならリトライ確認へ進む。
    // ----------------------------
    private void FinishFailure()
    {
        if (this.state == BulletHellFishingMenuState.Closed)
            return;

        this.soundManager.OnMenuClosed();
        this.state = BulletHellFishingMenuState.Closed;
        if (this.ShouldReturnToDebugLauncherOnCompletion())
        {
            this.TryReturnToDebugLauncher();
            return;
        }

        if (this.IsDebugSession)
        {
            Game1.exitActiveMenu();
            return;
        }

        this.resultDispatcher.CompleteFailure(this.fishingRod, consumeBaitAndTackle: true);
    }

    // ----------------------------
    // 現在の状態で必要かどうかを判定する。
    // ----------------------------
    private bool ShouldReturnToDebugLauncherOnCompletion()
    {
        return this.IsDebugDemoPlaySession;
    }

    // ----------------------------
    // デバッグ起動時ならランチャーへ戻る。
    // ----------------------------
    private bool TryReturnToDebugLauncher()
    {
        if (!this.IsDebugSession || this.debugOptions is null || ModEntry.Instance is null)
            return false;

        if (this.state != BulletHellFishingMenuState.Closed)
        {
            this.soundManager.OnMenuClosed();
            this.state = BulletHellFishingMenuState.Closed;
        }

        Game1.activeClickableMenu = new BhfDebugLauncherMenu(ModEntry.Instance, this.debugOptions);
        return true;
    }

    // ----------------------------
    // デバッグ表示用のイベント履歴へ 1 件追加する。
    // ----------------------------
    private void RecordDebugEvent(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        ModLogger.Debug(message);
    }

    // ----------------------------
    // 遭遇専用BGMをまだ再生していなければ開始する。
    // ----------------------------
    private void TryStartEncounterMusic()
    {
        if (this.state != BulletHellFishingMenuState.Playing)
            return;

        if (this.encounterMusicStarted)
            return;

        this.encounterMusicStarted = true;
        this.soundManager.ApplyMinigameMusic(this.resolvedConfig.InitialMusicTrack, this.resolvedConfig.InitialMusicAsset, this.resolvedConfig.InitialMusicDelayMs);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeState(BulletHellFishingMenuState nextState)
    {
        this.state = nextState;
        this.stateElapsedMs = 0;

        if (nextState == BulletHellFishingMenuState.Intro)
        {
            this.retryPromptSelectRetry = true;
            this.introVsCuePlayed = false;
            this.introStartCuePlayed = false;
            this.introPlayerFrame = PlayerVisualRenderer.GetRandomIntroFrame(Game1.random);
            PlayerVisualRenderer.PrimeIntroTexture(Game1.player, this.introPlayerFrame);
        }

        if (nextState == BulletHellFishingMenuState.Playing)
        {
            this.beatGridClock.Reset();
            this.activeOrbs.Clear();
            this.spawnedOrbHitSteps.Clear();
            this.scheduledRedOrbs.Clear();
            this.activeWaves.Clear();
            this.waveSpawnElapsedMs = 0;
            this.nextWaveSpawnsFromLeft = true;
            this.currentFishRenderCenterY = 0f;
            this.fishRenderYInitialized = false;
            this.barrierActiveRemainingMs = 0;
            this.barrierCooldownRemainingMs = 0;
            this.encounterMusicStarted = false;
            this.currentScore = 0;
            this.collectedOrbCount = 0;
            this.missedOrbCount = 0;
            this.redCollectedOrbCount = 0;
            this.waveHitCount = 0;
            this.activeTreasureChest = null;
            this.scheduledTreasureHitStep = null;
            this.treasureResolvedCollected = false;
            this.treasureResolutionLocked = false;
            this.perfectCatchActive = true;
            this.successPerfectCelebration = false;
            this.successTreasureCelebration = false;
            this.successTreasureAutoAwardedBeforeSpawn = false;
            this.successHoldDurationMs = SuccessHoldDurationMs;
            Rectangle playAreaRect = this.GetPlayAreaRect();
            this.EnsurePlayerBarInitialized(playAreaRect);
            Rectangle fishBandRect = this.cachedFishBandRect;
            this.EnsureFishMovementInitialized(fishBandRect);
            if (!this.isCenteringBeforeStepStart)
                this.TryStartEncounterMusic();
        }
    }

    // ----------------------------
    // 導入演出用の魚サイズ倍率を取得する。
    // ----------------------------
    private float GetIntroFishSizeMultiplier()
    {
        float normalized = MathHelper.Clamp((this.snapshot.FishSize - 1f) / 23f, 0f, 1f);
        return 0.82f + (normalized * 0.46f);
    }

    // ----------------------------
    // 自動計算した UI サイズへ設定上限を適用する。
    // 0 以下の値は上限なしとして扱う。
    // ----------------------------
    private static int ApplyUiSizeLimit(int autoSize, int maxSize)
    {
        return maxSize > 0 ? System.Math.Min(autoSize, maxSize) : autoSize;
    }

    // ----------------------------
    // 画面サイズに合わせて各 UI 矩形を再計算する。
    // 設定で UI の最大横幅と最大縦幅を指定している場合は、その上限を適用する。
    // ----------------------------
    private void RecalculateBounds()
    {
        Rectangle bounds = ScreenLayout.CenteredRect(LogicalMenuWidth, LogicalMenuHeight, LayoutConstants.LogicalCenter.Y);
        int viewportWidth = Game1.uiViewport.Width;
        int viewportHeight = Game1.uiViewport.Height;
        int autoWidth = System.Math.Min(bounds.Width, viewportWidth);
        int autoHeight = System.Math.Min(bounds.Height, viewportHeight);

        this.width = System.Math.Min(ApplyUiSizeLimit(autoWidth, this.maxMinigameUiWidth), viewportWidth);
        this.height = System.Math.Min(ApplyUiSizeLimit(autoHeight, this.maxMinigameUiHeight), viewportHeight);
        this.xPositionOnScreen = System.Math.Max(0, (viewportWidth - this.width) / 2);
        this.yPositionOnScreen = System.Math.Max(0, (viewportHeight - this.height) / 2);
        this.cachedPlayAreaRect = new Rectangle(this.xPositionOnScreen + 20, this.yPositionOnScreen + 20, this.width - 40, this.height - 120);
        this.cachedFooterRect = new Rectangle(this.xPositionOnScreen + 20, this.yPositionOnScreen + this.height - 84, this.width - 40, 48);
        this.cachedFishBandRect = new Rectangle(this.cachedPlayAreaRect.X + 30, this.cachedPlayAreaRect.Y + 36, this.cachedPlayAreaRect.Width - 60, 170);
        this.cachedFishMovementBoundsRect = FishMovementCommon.GetBoundsRect(this.cachedFishBandRect);
        int insetX = this.barTuning.TrackInsetX;
        this.cachedPlayerBarTrackRect = new Rectangle(this.cachedPlayAreaRect.X + insetX, this.cachedPlayAreaRect.Bottom - this.barTuning.TrackBottomOffset, this.cachedPlayAreaRect.Width - (insetX * 2), this.barTuning.TrackHeight);
        this.cachedIntroStageRect = new Rectangle(this.cachedPlayAreaRect.X + 24, this.cachedPlayAreaRect.Y + 64, this.cachedPlayAreaRect.Width - 48, 184);
        this.cachedInfoPanelRect = new Rectangle(this.cachedPlayAreaRect.Right - 300, this.cachedPlayAreaRect.Y + 238, 260, 148);
    }
}
