// ----------------------------
// デバッグランチャー画面の表示、入力、設定保存を扱う。
// ----------------------------
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework;
using BulletHellFishing.Audio;
using BulletHellFishing.Data;
using BulletHellFishing.Debug;
using BulletHellFishing.Fishing;
using StardewModdingAPI;
using StardewValley.Extensions;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Menus;
using StardewValley.Tools;
using StardewValley;

namespace BulletHellFishing.UI;

internal sealed class BhfDebugLauncherMenu : IClickableMenu
{
    private const int ContentLeftPadding = 24;
    private const int ContentTopPadding = 24;
    private const int HeaderControlsOffsetY = 40;
    private const int TabOffsetY = 86;
    private const int RowsOffsetY = 134;
    private const int RowSpacing = 38;
    private const int RowHeight = 26;
    private const int RowHighlightPaddingX = 8;
    private const int RowHighlightPaddingY = 4;
    private const int ValueColumnOffset = 240;
    private const int ArrowButtonWidth = 24;
    private const int ArrowButtonHeight = 24;
    private const int ArrowButtonGap = 6;
    private const int ActionButtonWidth = 140;
    private const int ActionButtonHeight = 32;
    private const int MinTabButtonWidth = 64;
    private const int TabButtonHeight = 36;
    private const int TabButtonGap = 4;
    private const int ConfirmButtonWidth = 140;
    private const int ConfirmButtonHeight = 40;
    private const int MainAreaRightPadding = 12;
    private const int HelpPanelGap = 12;
    private const int HelpPanelPadding = 16;
    private const int HelpPanelTitleOffsetY = 14;
    private const int HelpPanelBodyOffsetY = 54;
    private const int HoldRepeatInitialDelayFrames = 24;
    private const int HoldRepeatIntervalFrames = 4;

    private static readonly string[] FishBehaviorOrder = { "mixed", "dart", "smooth", "floater", "sinker" };
    private static readonly HashSet<string> VanillaMinigameSkipFishIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "73",
        "79",
        "152",
        "153",
        "157",
        "797",
        "820",
        "821",
        "822",
        "823",
        "824",
        "825",
        "826",
        "827",
        "828",
        "842",
        "890",
    };

    private static readonly HashSet<string> VanillaStringFishIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "Goby",
        "SeaJelly",
        "RiverJelly",
        "CaveJelly",
    };

    private readonly ModEntry mod;
    private readonly List<string> fishIds = new();
    private readonly List<string> fishQualifiedIds = new();
    private readonly List<string> fishLabels = new();
    private readonly List<string> fishProfileKeys = new();
    private readonly List<string> fishBehaviorIds = new();
    private readonly List<string> movementIds;
    private readonly List<string> blueIds;
    private readonly List<string> redIds;
    private readonly List<string> waveIds;
    private readonly List<string> modeLabels;
    private readonly List<string> editorTabLabels;
    private readonly List<string> availableSetupFileNames = new();
    private readonly List<string> availableBehaviorIds = new();
    private readonly List<MusicSourceOption> availableMusicOptions = new();
    private readonly List<string> rodOptionIds = new(BhfEquipmentCatalog.RodOptionIds);
    private readonly List<string> baitOptionIds = new(BhfEquipmentCatalog.BaitOptionIds);
    private readonly List<string> tackleOptionIds = new(BhfEquipmentCatalog.TackleOptionIds);

    private int modeIndex;
    private int selectedRow;
    private int fishIndex;
    private int editorTabIndex;
    private int currentStepIndex;
    private int setupFileIndex;
    private int demoFishDifficulty = 50;
    private int demoDifficultyModeIndex = 1;
    private int barrierDifficultyModeIndex = 1;
    private bool demoTreasureEnabled;
    private int difficultySetupSlotIndex;
    private int fishSetupSlotIndex;
    private int behaviorSpecialTriggerIndex;
    private int fishSpecialTriggerIndex;
    private string? demoMusicTrack;
    private string? demoMusicAsset;
    private float? demoBpm;
    private int debugRodOptionIndex;
    private int debugBaitOptionIndex;
    private int debugTackle1OptionIndex;
    private int debugTackle2OptionIndex;
    private bool preventFinish = true;
    private bool editingFileName;
    private bool showOverwriteConfirm;
    private string pendingOverwriteFileName = string.Empty;
    private string loadedSetupFileName = string.Empty;
    private string targetFileName = string.Empty;
    private string selectedBehaviorId = "mixed";
    private string statusMessage = string.Empty;
    private Color statusColor = Color.Black;
    private int statusMessageTimer;
    private int fileNameCaretTimer;
    private readonly Dictionary<string, List<BhfSetupStepDefinition>> draftStepsByDifficulty = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, BhfBehaviorDefinition> draftBehaviorDefinitionsById = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, BhfFishProfileDefinition> draftFishProfilesByKey = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, BhfModDifficultyDefinition> draftDifficultyDefinitionsById = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> debugTranslations = new(StringComparer.OrdinalIgnoreCase);
    private HeldRepeatState heldRepeat = HeldRepeatState.None;
    private int heldRepeatRowIndex = -1;
    private int heldRepeatFrameCount;

    private enum HeldRepeatState
    {
        None = 0,
        Decrease = 1,
        Increase = 2,
        Activate = 3,
    }

    private sealed class MusicSourceOption
    {
        public string DisplayLabel { get; init; } = string.Empty;

        public string? MusicTrack { get; init; }

        public string? MusicAsset { get; init; }
    }

    private sealed class DebugFishPreviewInfo
    {
        public string FishId { get; init; } = string.Empty;

        public string QualifiedItemId { get; init; } = string.Empty;

        public string DisplayName { get; init; } = string.Empty;

        public int BaseDifficulty { get; init; }

        public int MotionType { get; init; }

        public string BehaviorId { get; init; } = "mixed";

        public int MinFishSize { get; init; } = 1;

        public int MaxFishSize { get; init; } = 24;

        public ParsedItemData? ItemData { get; init; }

        public ResolvedTextureSprite? Sprite { get; init; }

        public bool IsVanillaSource { get; init; } = true;


        public string? SourceModName { get; init; }
    }

    private sealed class RowDefinition
    {
        public string Label { get; init; } = string.Empty;

        public Func<string> GetValue { get; init; } = static () => string.Empty;

        public Action<int>? ChangeValue { get; init; }

        public Action? Activate { get; init; }

        public bool IsAction { get; init; }

        public bool IsTextInput { get; init; }

        public bool ShowArrows { get; init; } = true;

        public bool IsSectionHeader { get; init; }

        public bool DividerAbove { get; init; }
    }

    // ----------------------------
    // 必要な値を計算して返す。
    // ----------------------------
    public BhfDebugLauncherMenu(ModEntry mod, BhfDebugSessionOptions? previousOptions = null) : base(0, 0, CalculateMenuWidth(), CalculateMenuHeight(), showUpperRightCloseButton: true)
    {
        this.mod = mod;
        this.LoadDebugTranslations();
        this.modeLabels = new List<string>
        {
            this.T("debug.launcher.mode.demo_play"),
            this.T("debug.launcher.mode.movement"),
            this.T("debug.launcher.mode.blue_orb"),
            this.T("debug.launcher.mode.red_orb"),
        };
        this.editorTabLabels = new List<string>
        {
            this.T("debug.launcher.tab.demo"),
            this.T("debug.launcher.tab.general"),
            this.T("debug.launcher.tab.movement"),
            this.T("debug.launcher.tab.blue"),
            this.T("debug.launcher.tab.red"),
            this.T("debug.launcher.tab.scaling"),
            this.T("debug.launcher.tab.fish"),
            this.T("debug.launcher.tab.wave"),
            this.T("debug.launcher.tab.barrier"),
        };

        this.RefreshFishSelectionOptions();

        this.movementIds = BhfBehaviorCatalog.Movement.Select(p => p.Id).ToList();
        this.blueIds = BhfBehaviorCatalog.Blue.Select(p => p.Id).ToList();
        this.redIds = BhfBehaviorCatalog.Red.Select(p => p.Id).ToList();
        this.waveIds = BhfBehaviorCatalog.Wave.Select(p => p.Id).ToList();

        this.RefreshAvailableSetupFileNames();
        this.RefreshBehaviorDraftDefinitions();
        this.RefreshFishProfileDraftDefinitions();
        this.RefreshDifficultyDraftDefinitions();
        this.RefreshAvailableMusicOptions();
        this.InitializeBlankEditor();
        this.RestorePreviousOptions(previousOptions);
        this.ClampSelectedRowForCurrentTab();
        this.Recenter();
        this.initializeUpperRightCloseButton();
    }

    // ----------------------------
    // 画面サイズが変わった時にレイアウトを作り直す。
    // ----------------------------
    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        base.gameWindowSizeChanged(oldBounds, newBounds);
        this.Recenter();
        this.initializeUpperRightCloseButton();
    }

    // ----------------------------
    // 経過時間と入力に応じて画面の状態を更新する。
    // ----------------------------
    public override void update(GameTime time)
    {
        base.update(time);
        if (this.statusMessageTimer > 0)
            this.statusMessageTimer--;

        this.fileNameCaretTimer = (this.fileNameCaretTimer + 1) % 60;
        this.UpdateHeldRepeat();
    }

    // ----------------------------
    // キー入力を受け取った時の処理を行う。
    // ----------------------------
    public override void receiveKeyPress(Keys key)
    {
        if (this.showOverwriteConfirm)
        {
            if (key == Keys.Enter || key == Keys.Y)
            {
                this.PerformSave(this.pendingOverwriteFileName);
                this.showOverwriteConfirm = false;
                this.pendingOverwriteFileName = string.Empty;
                return;
            }

            if (key == Keys.Escape || key == Keys.N)
            {
                this.showOverwriteConfirm = false;
                this.pendingOverwriteFileName = string.Empty;
                Game1.playSound("bigDeSelect");
                return;
            }

            return;
        }

        if (this.editingFileName)
        {
            if (this.HandleFileNameEditingKey(key))
                return;
        }

        switch (key)
        {
            case Keys.Escape:
                Game1.exitActiveMenu();
                return;

            case Keys.W:
            case Keys.Up:
                this.selectedRow = Math.Max(0, this.selectedRow - 1);
                Game1.playSound("shiny4");
                return;

            case Keys.S:
            case Keys.Down:
                this.selectedRow = Math.Min(this.GetRows().Count - 1, this.selectedRow + 1);
                Game1.playSound("shiny4");
                return;

            case Keys.A:
            case Keys.Left:
                this.ChangeSelectedRowValue(-1);
                return;

            case Keys.D:
            case Keys.Right:
                this.ChangeSelectedRowValue(1);
                return;

            case Keys.Tab:
                this.ChangeEditorTab(1);
                return;

            case Keys.Q:
                this.ChangeEditorTab(-1);
                return;

            case Keys.E:
                this.ChangeEditorTab(1);
                return;

            case Keys.Enter:
            case Keys.Space:
                this.ActivateSelectedRow();
                return;
        }

        base.receiveKeyPress(key);
    }

    // ----------------------------
    // 左クリック入力を受け取った時の処理を行う。
    // ----------------------------
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.showOverwriteConfirm)
        {
            if (this.GetConfirmYesButtonBounds().Contains(x, y))
            {
                this.PerformSave(this.pendingOverwriteFileName);
                this.showOverwriteConfirm = false;
                this.pendingOverwriteFileName = string.Empty;
                return;
            }

            if (this.GetConfirmNoButtonBounds().Contains(x, y))
            {
                this.showOverwriteConfirm = false;
                this.pendingOverwriteFileName = string.Empty;
                Game1.playSound("bigDeSelect");
                return;
            }

            return;
        }

        if (this.upperRightCloseButton is not null && this.upperRightCloseButton.containsPoint(x, y))
        {
            Game1.playSound("bigDeSelect");
            Game1.exitActiveMenu();
            return;
        }

        for (int i = 0; i < this.editorTabLabels.Count; i++)
        {
            if (this.GetTabButtonBounds(i).Contains(x, y))
            {
                this.editorTabIndex = i;
                this.ClampSelectedRowForCurrentTab();
                this.editingFileName = false;
                Game1.playSound("smallSelect");
                return;
            }
        }

        List<RowDefinition> rows = this.GetRows();
        for (int i = 0; i < rows.Count; i++)
        {
            if (this.GetDecreaseButtonBounds(i).Contains(x, y))
            {
                this.selectedRow = i;
                this.ChangeSelectedRowValue(-1);
                return;
            }

            if (this.GetIncreaseButtonBounds(i).Contains(x, y))
            {
                this.selectedRow = i;
                this.ChangeSelectedRowValue(1);
                return;
            }

            if (this.GetRowBounds(i).Contains(x, y))
            {
                this.selectedRow = i;
                Game1.playSound("shiny4");
                this.ActivateSelectedRow();
                return;
            }
        }

        base.receiveLeftClick(x, y, playSound);
    }

    // ----------------------------
    // 復元直前の設定を行う。
    // ----------------------------
    private void RestorePreviousOptions(BhfDebugSessionOptions? previousOptions)
    {
        if (previousOptions is null)
            return;

        this.barrierDifficultyModeIndex = System.Array.FindIndex(BhfDifficultyModeIds.Ordered, id => string.Equals(id, this.mod.Config.SelectedDifficultyModeId, StringComparison.OrdinalIgnoreCase));
        if (this.barrierDifficultyModeIndex < 0)
            this.barrierDifficultyModeIndex = 1;

        this.modeIndex = ClampIndex(previousOptions.LauncherModeIndex, this.modeLabels.Count);
        this.fishIndex = ClampIndex(previousOptions.LauncherFishIndex, this.fishIds.Count);
        this.preventFinish = previousOptions.LauncherPreventFinish;

        if (previousOptions.EditorState is not null)
        {
            BhfDebugSetupEditorState state = previousOptions.EditorState.DeepClone();
            this.loadedSetupFileName = state.LoadedSetupFileName;
            this.targetFileName = state.TargetFileName;
            this.setupFileIndex = ClampIndex(state.SelectedSetupFileIndex, this.availableSetupFileNames.Count);
            this.currentStepIndex = state.SelectedStepIndex;
            this.editorTabIndex = ClampIndex(state.SelectedTabIndex, this.editorTabLabels.Count);
            this.demoFishDifficulty = Math.Clamp(state.SelectedDemoDifficultyBand, 0, 120);
            this.demoDifficultyModeIndex = ClampIndex(state.SelectedDemoDifficultyModeIndex, BhfDifficultyModeIds.Ordered.Length);
            this.barrierDifficultyModeIndex = ClampIndex(state.SelectedBarrierDifficultyModeIndex, BhfDifficultyModeIds.Ordered.Length);
            this.demoTreasureEnabled = state.DemoTreasureEnabled;
            this.difficultySetupSlotIndex = Math.Max(0, state.SelectedDifficultySetupSlotIndex);
            this.fishSetupSlotIndex = Math.Max(0, state.SelectedFishSetupSlotIndex);
            this.behaviorSpecialTriggerIndex = Math.Max(0, state.SelectedBehaviorSpecialTriggerIndex);
            this.fishSpecialTriggerIndex = Math.Max(0, state.SelectedFishSpecialTriggerIndex);
            this.demoMusicTrack = string.IsNullOrWhiteSpace(state.DemoMusicTrack) ? null : state.DemoMusicTrack;
            this.demoMusicAsset = string.IsNullOrWhiteSpace(state.DemoMusicAsset) ? null : state.DemoMusicAsset;
            this.demoBpm = state.DemoBpm.HasValue && state.DemoBpm.Value > 0f ? state.DemoBpm.Value : null;
            this.debugRodOptionIndex = this.FindOptionIndex(this.rodOptionIds, state.DebugRodOptionId, defaultIndex: 0);
            this.debugBaitOptionIndex = this.FindOptionIndex(this.baitOptionIds, state.DebugBaitQualifiedItemId, defaultIndex: 0);
            this.debugTackle1OptionIndex = this.FindOptionIndex(this.tackleOptionIds, state.DebugTackle1QualifiedItemId, defaultIndex: 0);
            this.debugTackle2OptionIndex = this.FindOptionIndex(this.tackleOptionIds, state.DebugTackle2QualifiedItemId, defaultIndex: 0);
            this.SanitizeDebugEquipmentSelection();

            this.draftStepsByDifficulty.Clear();
            if (state.StepsByDifficulty.Count > 0)
            {
                foreach ((string modeId, List<BhfSetupStepDefinition> steps) in state.StepsByDifficulty)
                    this.SetVariantDraftSteps(modeId, steps);
            }
            else
            {
                this.SetVariantDraftSteps(BhfDifficultyModeIds.Normal, new List<BhfSetupStepDefinition> { this.CreateDefaultStep() });
            }

            if (state.BehaviorDefinitionsById.Count > 0)
            {
                this.draftBehaviorDefinitionsById.Clear();
                foreach ((string id, BhfBehaviorDefinition definition) in state.BehaviorDefinitionsById)
                    this.draftBehaviorDefinitionsById[id] = BhfDebugSetupEditorState.CloneBehaviorDefinition(definition);
            }

            if (state.FishProfilesByKey.Count > 0)
            {
                this.draftFishProfilesByKey.Clear();
                foreach ((string key, BhfFishProfileDefinition definition) in state.FishProfilesByKey)
                    this.draftFishProfilesByKey[key] = BhfDebugSetupEditorState.CloneFishProfileDefinition(definition);
            }

            if (state.DifficultyDefinitionsById.Count > 0)
            {
                this.draftDifficultyDefinitionsById.Clear();
                foreach ((string modeId, BhfModDifficultyDefinition definition) in state.DifficultyDefinitionsById)
                    this.draftDifficultyDefinitionsById[modeId] = BhfDebugSetupEditorState.CloneModDifficultyDefinition(definition, modeId);
            }

            this.selectedBehaviorId = this.availableBehaviorIds.Contains(state.SelectedBehaviorId, StringComparer.OrdinalIgnoreCase)
                ? state.SelectedBehaviorId
                : this.availableBehaviorIds.FirstOrDefault() ?? "mixed";
        }
        else
        {
            this.InitializeBlankEditor();
            this.debugRodOptionIndex = this.FindOptionIndex(this.rodOptionIds, previousOptions.DebugRodOptionId, defaultIndex: 0);
            this.debugBaitOptionIndex = this.FindOptionIndex(this.baitOptionIds, previousOptions.DebugBaitQualifiedItemId, defaultIndex: 0);
            this.debugTackle1OptionIndex = this.FindOptionIndex(this.tackleOptionIds, previousOptions.DebugTackle1QualifiedItemId, defaultIndex: 0);
            this.debugTackle2OptionIndex = this.FindOptionIndex(this.tackleOptionIds, previousOptions.DebugTackle2QualifiedItemId, defaultIndex: 0);
            this.SanitizeDebugEquipmentSelection();
        }

        if (!string.IsNullOrWhiteSpace(this.loadedSetupFileName))
        {
            int fileIndex = this.availableSetupFileNames.FindIndex(name => string.Equals(name, this.loadedSetupFileName, StringComparison.OrdinalIgnoreCase));
            if (fileIndex >= 0)
                this.setupFileIndex = fileIndex;
        }

        this.ClampCurrentStepIndex();
        this.selectedRow = previousOptions.LauncherSelectedRow;
    }

    // ----------------------------
    // 空の編集状態を行う。
    // ----------------------------
    private void InitializeBlankEditor(bool preserveCurrentTab = false)
    {
        int currentTabIndex = this.editorTabIndex;

        this.loadedSetupFileName = string.Empty;
        this.targetFileName = string.Empty;
        this.setupFileIndex = 0;
        this.currentStepIndex = 0;
        this.editorTabIndex = preserveCurrentTab ? currentTabIndex : 0;
        this.demoFishDifficulty = this.GetSelectedFishBaseDifficulty();
        this.demoDifficultyModeIndex = System.Array.FindIndex(BhfDifficultyModeIds.Ordered, id => string.Equals(id, this.mod.Config.SelectedDifficultyModeId, StringComparison.OrdinalIgnoreCase));
        if (this.demoDifficultyModeIndex < 0)
            this.demoDifficultyModeIndex = 1;
        this.barrierDifficultyModeIndex = System.Array.FindIndex(BhfDifficultyModeIds.Ordered, id => string.Equals(id, this.mod.Config.SelectedDifficultyModeId, StringComparison.OrdinalIgnoreCase));
        if (this.barrierDifficultyModeIndex < 0)
            this.barrierDifficultyModeIndex = 1;
        this.demoTreasureEnabled = false;
        this.difficultySetupSlotIndex = 0;
        this.fishSetupSlotIndex = 0;
        this.behaviorSpecialTriggerIndex = 0;
        this.fishSpecialTriggerIndex = 0;
        this.demoMusicTrack = null;
        this.demoMusicAsset = null;
        this.demoBpm = null;
        this.debugRodOptionIndex = this.FindOptionIndex(this.rodOptionIds, BhfEquipmentCatalog.RodBamboo, defaultIndex: 0);
        this.debugBaitOptionIndex = 0;
        this.debugTackle1OptionIndex = 0;
        this.debugTackle2OptionIndex = 0;
        this.draftStepsByDifficulty.Clear();
        this.SetVariantDraftSteps(BhfDifficultyModeIds.Normal, new List<BhfSetupStepDefinition> { this.CreateDefaultStep() });
        this.selectedBehaviorId = this.availableBehaviorIds.FirstOrDefault() ?? "mixed";
    }

    // ----------------------------
    // 現在の状態に合わせて内容を更新し直す。
    // ----------------------------
    private void RefreshAvailableSetupFileNames()
    {
        this.availableSetupFileNames.Clear();
        this.availableSetupFileNames.Add(string.Empty);

        foreach (string fileName in this.mod.ContentDatabase?.SetupFileNames ?? Enumerable.Empty<string>())
            this.availableSetupFileNames.Add(fileName);
    }

    // ----------------------------
    // 現在の状態に合わせて内容を更新し直す。
    // ----------------------------
    private void RefreshAvailableMusicOptions()
    {
        this.availableMusicOptions.Clear();
        this.availableMusicOptions.Add(new MusicSourceOption
        {
            DisplayLabel = this.T("debug.launcher.value.none"),
            MusicTrack = string.Empty,
            MusicAsset = string.Empty,
        });

        string musicDirectoryPath = Path.Combine(this.mod.Helper.DirectoryPath, ModConstants.MusicDirectory.Replace('/', Path.DirectorySeparatorChar));
        if (!Directory.Exists(musicDirectoryPath))
            return;

        foreach (string filePath in Directory.EnumerateFiles(musicDirectoryPath, "*.*", SearchOption.AllDirectories)
            .Where(this.IsSupportedCustomMusicPath)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            string relativePath = Path.GetRelativePath(this.mod.Helper.DirectoryPath, filePath).Replace('\\', '/');
            string logicalRelativePath = this.NormalizeMusicAssetSelectionPath(relativePath);
            if (this.availableMusicOptions.Any(option => string.Equals(option.MusicAsset ?? string.Empty, logicalRelativePath, StringComparison.OrdinalIgnoreCase)))
                continue;

            this.availableMusicOptions.Add(new MusicSourceOption
            {
                DisplayLabel = this.FormatMusicOptionLabel(logicalRelativePath, isTrack: false),
                MusicAsset = logicalRelativePath,
            });
        }
    }

    // ----------------------------
    // 対応しているカスタム BGM パスかどうかを判定する。
    // ----------------------------
    private bool IsSupportedCustomMusicPath(string path)
    {
        string extension = Path.GetExtension(path);
        return string.Equals(extension, ".ogg", StringComparison.OrdinalIgnoreCase)
            || path.EndsWith(".ogg" + BhfMusicAssetCodec.EncodedExtension, StringComparison.OrdinalIgnoreCase);
    }

    // ----------------------------
    // BGM アセット選択パスの表記ゆれや未指定値を補正する。
    // ----------------------------
    private string NormalizeMusicAssetSelectionPath(string relativePath)
    {
        string normalized = relativePath.Replace('\\', '/');
        return BhfMusicAssetCodec.ToLogicalRelativePath(normalized);
    }

    // ----------------------------
    // 現在の状態に合わせて内容を更新し直す。
    // ----------------------------
    private void RefreshDifficultyDraftDefinitions()
    {
        this.draftDifficultyDefinitionsById.Clear();

        foreach (string modeId in BhfDifficultyModeIds.Ordered)
        {
            BhfModDifficultyDefinition source = this.mod.ContentDatabase?.GetModDifficultyDefinition(modeId) ?? new BhfModDifficultyDefinition { Id = modeId };
            this.draftDifficultyDefinitionsById[modeId] = CloneModDifficultyDefinition(source, modeId);
        }
    }

    // ----------------------------
    // 現在の状態に合わせて内容を更新し直す。
    // ----------------------------
    private void RefreshBehaviorDraftDefinitions()
    {
        this.availableBehaviorIds.Clear();
        this.draftBehaviorDefinitionsById.Clear();

        IEnumerable<BhfBehaviorDefinition> definitions = this.mod.ContentDatabase?.BehaviorDatabase?.Behaviors ?? Enumerable.Empty<BhfBehaviorDefinition>();
        foreach (BhfBehaviorDefinition definition in definitions)
        {
            if (string.IsNullOrWhiteSpace(definition.Id))
                continue;

            this.availableBehaviorIds.Add(definition.Id);
            this.draftBehaviorDefinitionsById[definition.Id] = CloneBehaviorDefinition(definition);
        }

        if (this.availableBehaviorIds.Count == 0)
        {
            foreach (string id in new[] { "mixed", "smooth", "floater", "sinker", "dart" })
            {
                this.availableBehaviorIds.Add(id);
                this.draftBehaviorDefinitionsById[id] = new BhfBehaviorDefinition
                {
                    Id = id,
                    SetupIds = new List<string> { $"behavior_{id}" },
                    Scaling = new BhfBehaviorScalingDefinition(),
                };
            }
        }

        this.selectedBehaviorId = this.availableBehaviorIds.Contains(this.selectedBehaviorId, StringComparer.OrdinalIgnoreCase)
            ? this.selectedBehaviorId
            : this.availableBehaviorIds.FirstOrDefault() ?? "mixed";
    }

    // ----------------------------
    // 現在の状態に合わせて内容を更新し直す。
    // ----------------------------
    private void RefreshFishProfileDraftDefinitions()
    {
        this.draftFishProfilesByKey.Clear();
        foreach (BhfFishProfileDefinition definition in this.mod.ContentDatabase?.FishProfilesByKey.Values ?? Enumerable.Empty<BhfFishProfileDefinition>())
        {
            if (string.IsNullOrWhiteSpace(definition.FishKey))
                continue;

            this.draftFishProfilesByKey[definition.FishKey] = CloneFishProfileDefinition(definition);
        }
    }

    // ----------------------------
    // 魚プロフィール定義の複製を作る。
    // ----------------------------
    private static BhfFishProfileDefinition CloneFishProfileDefinition(BhfFishProfileDefinition source)
    {
        return BhfDebugSetupEditorState.CloneFishProfileDefinition(source);
    }

    // ----------------------------
    // 挙動定義の複製を作る。
    // ----------------------------
    private static BhfBehaviorDefinition CloneBehaviorDefinition(BhfBehaviorDefinition source)
    {
        return BhfDebugSetupEditorState.CloneBehaviorDefinition(source);
    }

    // ----------------------------
    // MOD 難易度定義の複製を作る。
    // ----------------------------
    private static BhfModDifficultyDefinition CloneModDifficultyDefinition(BhfModDifficultyDefinition source, string modeId)
    {
        return BhfDebugSetupEditorState.CloneModDifficultyDefinition(source, BhfDifficultyModeIds.Normalize(modeId));
    }

    // ----------------------------
    // 現在編集中の挙動ドラフトを取得する。
    // ----------------------------
    private BhfBehaviorDefinition GetCurrentBehaviorDraft()
    {
        if (!this.draftBehaviorDefinitionsById.TryGetValue(this.selectedBehaviorId, out BhfBehaviorDefinition? definition))
        {
            definition = new BhfBehaviorDefinition
            {
                Id = this.selectedBehaviorId,
                SetupIds = new List<string> { $"behavior_{this.selectedBehaviorId}" },
                Scaling = new BhfBehaviorScalingDefinition(),
            };
            this.draftBehaviorDefinitionsById[this.selectedBehaviorId] = definition;
            if (!this.availableBehaviorIds.Contains(this.selectedBehaviorId, StringComparer.OrdinalIgnoreCase))
                this.availableBehaviorIds.Add(this.selectedBehaviorId);
        }

        definition.SetupIds ??= new List<string>();
        definition.SpecialTriggers ??= new List<BhfSpecialTriggerDefinition>();
        definition.Scaling ??= new BhfBehaviorScalingDefinition();
        return definition;
    }

    // ----------------------------
    // 選択中の挙動名を取得する。
    // ----------------------------
    private string GetSelectedBehaviorLabel()
    {
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase((this.selectedBehaviorId ?? "mixed").ToLowerInvariant());
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeSelectedBehavior(int direction)
    {
        if (this.availableBehaviorIds.Count == 0)
            return;

        int currentIndex = this.availableBehaviorIds.FindIndex(id => string.Equals(id, this.selectedBehaviorId, StringComparison.OrdinalIgnoreCase));
        if (currentIndex < 0)
            currentIndex = 0;

        this.selectedBehaviorId = this.availableBehaviorIds[Wrap(currentIndex + direction, this.availableBehaviorIds.Count)];
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeSignedIntValue(Action<int> setter, int currentValue, int direction, int step, int min, int max)
    {
        int next = currentValue + (direction * step);
        setter(Math.Clamp(next, min, max));
    }

    // ----------------------------
    // 現在の内容を保存する。
    // ----------------------------
    private void SaveBehaviorSettingsRequested()
    {
        try
        {
            BhfBehaviorDatabase database = new()
            {
                Format = this.mod.ContentDatabase?.BehaviorDatabase?.Format ?? 1,
                Behaviors = this.availableBehaviorIds
                    .Where(id => this.draftBehaviorDefinitionsById.ContainsKey(id))
                    .Select(id =>
                    {
                        BhfBehaviorDefinition clone = CloneBehaviorDefinition(this.draftBehaviorDefinitionsById[id]);
                        clone.SetupIds = SanitizeSetupIds(clone.SetupIds);
                        clone.SpecialTriggers = SanitizeSpecialTriggers(clone.SpecialTriggers);
                        if (clone.SetupIds.Count == 0)
                            clone.SetupIds = null!;
                        if (clone.SpecialTriggers.Count == 0)
                            clone.SpecialTriggers = null!;
                        return clone;
                    })
                    .ToList(),
            };

            string relativePath = $"{ModConstants.DefinitionsRootDirectory}/behavior.json";
            this.mod.Helper.Data.WriteJsonFile(relativePath, database);
            this.mod.ReloadContentDatabase();
            this.RefreshAvailableSetupFileNames();
            this.RefreshBehaviorDraftDefinitions();
            this.RefreshFishProfileDraftDefinitions();
            this.RefreshFishSelectionOptions(this.GetSelectedFishItemId());
            this.selectedBehaviorId = this.availableBehaviorIds.Contains(this.selectedBehaviorId, StringComparer.OrdinalIgnoreCase)
                ? this.selectedBehaviorId
                : this.availableBehaviorIds.FirstOrDefault() ?? "mixed";
            this.SetStatus(string.Format(this.T("debug.launcher.status.behavior_save_success"), this.GetSelectedBehaviorLabel()), new Color(32, 96, 32));
            Game1.playSound("newArtifact");
        }
        catch (Exception ex)
        {
            this.SetStatus(string.Format(this.T("debug.launcher.status.behavior_save_failed"), ex.Message), new Color(148, 32, 32));
            Game1.playSound("cancel");
        }
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfSetupStepDefinition CreateDefaultStep()
    {
        return new BhfSetupStepDefinition
        {
            DurationSec = 5d,
            Movement = new BhfMovementBehaviorReference
            {
                BehaviorId = "none",
                Args = new BhfMovementBehaviorArgs
                {
                    Speed = 150f,
                    BehaviorSpeed = 1f,
                }
            },
            Blue = new BhfBlueBehaviorReference
            {
                BehaviorId = "none",
                Args = new BhfBlueBehaviorArgs
                {
                    BehaviorSpeed = 1f,
                    BeatCount = 8,
                }
            },
            Red = new BhfRedBehaviorReference
            {
                BehaviorId = "none",
                Args = new BhfRedBehaviorArgs
                {
                    Density = 1f,
                    OrbSpeed = 1f,
                    BehaviorSpeed = 1f,
                    Aim = "direction",
                    Direction = 0f,
                    CenterAngle = 0f,
                    StartAngle = null,
                    EndAngle = null,
                    Rate = 1f,
                    FireDelay = 0f,
                    InitialSpeed = 1f,
                    Acceleration = 0f,
                    HomingEnabled = false,
                    HomingStrength = 0f,
                    HomingDuration = 0f,
                    HomingStartDelay = 0f,
                    HomingIgnoreRadius = 40f,
                    HomingSpeedControl = 0f,
                    AlternateSweep = false,
                    PhaseOffset = 0f,
                }
            }
        };
    }

    private int SelectedDemoFishDifficulty => Math.Clamp(this.demoFishDifficulty, 0, 120);

    // ----------------------------
    // sを取得する。
    // ----------------------------
    private List<BhfSetupStepDefinition> GetCurrentDraftSteps()
    {
        return this.GetVariantDraftSteps(BhfDifficultyModeIds.Normal);
    }

    // ----------------------------
    // 難易度別の編集中段階一覧を取得する。
    // ----------------------------
    private List<BhfSetupStepDefinition> GetVariantDraftSteps(string difficultyModeId)
    {
        string normalizedModeId = BhfDifficultyModeIds.Normalize(difficultyModeId);
        if (!this.draftStepsByDifficulty.TryGetValue(normalizedModeId, out List<BhfSetupStepDefinition>? steps) || steps.Count == 0)
        {
            steps = new List<BhfSetupStepDefinition> { this.CreateDefaultStep() };
            this.draftStepsByDifficulty[normalizedModeId] = steps;
        }

        return steps;
    }

    // ----------------------------
    // 難易度別の編集中段階一覧を設定する。
    // ----------------------------
    private void SetVariantDraftSteps(string difficultyModeId, IEnumerable<BhfSetupStepDefinition> steps)
    {
        string normalizedModeId = BhfDifficultyModeIds.Normalize(difficultyModeId);
        List<BhfSetupStepDefinition> cloned = steps.Select(BhfDebugSetupEditorState.CloneStep).ToList();
        if (cloned.Count == 0)
            cloned.Add(this.CreateDefaultStep());

        this.draftStepsByDifficulty[normalizedModeId] = cloned;
    }

    // ----------------------------
    // 編集中の段階一覧が使える状態になるよう準備する。
    // ----------------------------
    private void EnsureDraftSteps()
    {
        _ = this.GetCurrentDraftSteps();
        this.ClampCurrentStepIndex();
    }

    // ----------------------------
    // 値が範囲外に出ないよう補正する。
    // ----------------------------
    private void ClampCurrentStepIndex()
    {
        this.currentStepIndex = ClampIndex(this.currentStepIndex, this.GetCurrentDraftSteps().Count);
    }

    // ----------------------------
    // 現在編集中の段階を取得する。
    // ----------------------------
    private BhfSetupStepDefinition GetCurrentDraftStep()
    {
        this.EnsureDraftSteps();
        List<BhfSetupStepDefinition> currentSteps = this.GetCurrentDraftSteps();
        return currentSteps[this.currentStepIndex];
    }

    // ----------------------------
    // 現在編集中の魚移動参照を取得する。
    // ----------------------------
    private BhfMovementBehaviorReference GetCurrentMovementReference()
    {
        return EnsureMovementReference(this.GetCurrentDraftStep());
    }

    // ----------------------------
    // 現在編集中のコイン参照を取得する。
    // ----------------------------
    private BhfBlueBehaviorReference GetCurrentBlueReference()
    {
        return EnsureBlueReference(this.GetCurrentDraftStep());
    }

    // ----------------------------
    // 現在編集中の弾参照を取得する。
    // ----------------------------
    private BhfRedBehaviorReference GetCurrentRedReference()
    {
        return EnsureRedReference(this.GetCurrentDraftStep());
    }

    // ----------------------------
    // 移動参照設定が使える状態になるよう準備する。
    // ----------------------------
    private static BhfMovementBehaviorReference EnsureMovementReference(BhfSetupStepDefinition step)
    {
        step.Movement ??= new BhfMovementBehaviorReference();
        step.Movement.Args ??= new BhfMovementBehaviorArgs();
        return step.Movement;
    }

    // ----------------------------
    // コイン参照設定が使える状態になるよう準備する。
    // ----------------------------
    private static BhfBlueBehaviorReference EnsureBlueReference(BhfSetupStepDefinition step)
    {
        step.Blue ??= new BhfBlueBehaviorReference();
        step.Blue.Args ??= new BhfBlueBehaviorArgs();
        return step.Blue;
    }

    // ----------------------------
    // 弾参照設定が使える状態になるよう準備する。
    // ----------------------------
    private static BhfRedBehaviorReference EnsureRedReference(BhfSetupStepDefinition step)
    {
        step.Red ??= new BhfRedBehaviorReference();
        step.Red.Args ??= new BhfRedBehaviorArgs();
        return step.Red;
    }

    // ----------------------------
    // 表示行一覧を取得する。
    // ----------------------------
    private List<RowDefinition> GetRows()
    {
        return this.editorTabIndex switch
        {
            0 => this.GetDemoPlayRows(),
            1 => this.GetGeneralRows(),
            2 => this.GetMovementRows(),
            3 => this.GetBlueRows(),
            4 => this.GetRedRows(),
            5 => this.GetScalingRows(),
            6 => this.GetFishRows(),
            7 => this.GetWaveRows(),
            8 => this.GetBarrierRows(),
            _ => this.GetDemoPlayRows(),
        };
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private RowDefinition CreateSectionHeaderRow(string label)
    {
        return new RowDefinition
        {
            Label = label,
            ShowArrows = false,
            IsSectionHeader = true,
        };
    }

    // ----------------------------
    // デモプレイ用の表示行一覧を取得する。
    // ----------------------------
    private List<RowDefinition> GetDemoPlayRows()
    {
        return new List<RowDefinition>
        {
            new()
            {
                Label = this.T("debug.launcher.row.fish"),
                GetValue = this.GetSelectedFishDisplayName,
                ChangeValue = this.ChangeSelectedFish,
            },
            new()
            {
                Label = this.T("debug.launcher.row.difficulty"),
                GetValue = this.GetDemoFishDifficultyDisplay,
                ChangeValue = this.ChangeDemoFishDifficulty,
            },
            new()
            {
                Label = this.T("debug.launcher.row.demo_mod_difficulty"),
                GetValue = this.GetDemoDifficultyModeLabel,
                ChangeValue = this.ChangeDemoDifficultyMode,
            },
            new()
            {
                Label = this.T("debug.launcher.row.demo_treasure"),
                GetValue = () => this.demoTreasureEnabled ? this.T("debug.launcher.value.on") : this.T("debug.launcher.value.off"),
                ChangeValue = _ => this.demoTreasureEnabled = !this.demoTreasureEnabled,
            },
            this.CreateSectionHeaderRow(this.T("debug.launcher.section.equipment")),
            new()
            {
                Label = this.T("debug.launcher.row.debug_rod"),
                GetValue = this.GetSelectedDebugRodDisplay,
                ChangeValue = this.ChangeDebugRodSelection,
            },
            new()
            {
                Label = this.T("debug.launcher.row.debug_bait"),
                GetValue = this.GetSelectedDebugBaitDisplay,
                ChangeValue = this.ChangeDebugBaitSelection,
            },
            new()
            {
                Label = this.T("debug.launcher.row.debug_tackle_1"),
                GetValue = this.GetSelectedDebugTackle1Display,
                ChangeValue = this.ChangeDebugTackle1Selection,
            },
            new()
            {
                Label = this.T("debug.launcher.row.debug_tackle_2"),
                GetValue = this.GetSelectedDebugTackle2Display,
                ChangeValue = this.ChangeDebugTackle2Selection,
            },
            new()
            {
                Label = this.T("debug.launcher.row.start"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.StartSelectedFishDemoRequested,
                IsAction = true,
                ShowArrows = false,
            },
        };
    }

    // ----------------------------
    // 全般タブの表示行一覧を取得する。
    // ----------------------------
    private List<RowDefinition> GetGeneralRows()
    {
        return new List<RowDefinition>
        {
            new()
            {
                Label = this.T("debug.launcher.row.mode"),
                GetValue = () => this.modeLabels[this.modeIndex],
                ChangeValue = direction => this.modeIndex = Wrap(this.modeIndex + direction, this.modeLabels.Count),
            },
            new()
            {
                Label = this.T("debug.launcher.row.setup_file"),
                GetValue = this.GetSelectedSetupFileDisplay,
                ChangeValue = this.ChangeSetupFileSelection,
            },
            new()
            {
                Label = this.T("debug.launcher.row.file_name"),
                GetValue = this.GetEditableFileNameDisplay,
                Activate = this.BeginFileNameEditing,
                IsTextInput = true,
                ShowArrows = false,
            },
            new()
            {
                Label = this.T("debug.launcher.row.step_page"),
                GetValue = this.GetStepPageDisplay,
                ChangeValue = this.ChangeStepPage,
            },
            new()
            {
                Label = this.T("debug.launcher.row.add_page"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.AddStepPage,
                IsAction = true,
                ShowArrows = false,
            },
            new()
            {
                Label = this.T("debug.launcher.row.remove_page"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.RemoveCurrentStepPage,
                IsAction = true,
                ShowArrows = false,
            },
            new()
            {
                Label = this.T("debug.launcher.row.prevent_finish"),
                GetValue = () => this.preventFinish ? this.T("debug.launcher.value.on") : this.T("debug.launcher.value.off"),
                ChangeValue = _ => this.preventFinish = !this.preventFinish,
            },
            new()
            {
                Label = this.T("debug.launcher.row.save_setup"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.SaveSetupRequested,
                IsAction = true,
                ShowArrows = false,
            },
            new()
            {
                Label = this.T("debug.launcher.row.start"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.StartSession,
                IsAction = true,
                ShowArrows = false,
            },
        };
    }

    // ----------------------------
    // 移動を取得する。
    // ----------------------------
    private List<RowDefinition> GetMovementRows()
    {
        return new List<RowDefinition>
        {
            new()
            {
                Label = this.T("debug.launcher.row.duration_sec"),
                GetValue = () => this.FormatFloat((float)this.GetCurrentDraftStep().DurationSec, 2),
                ChangeValue = direction => this.ChangeStepDuration(direction),
            },
            new()
            {
                Label = this.T("debug.launcher.row.movement"),
                GetValue = () => this.GetBehaviorLabel(BhfBehaviorCatalog.Movement, this.GetCurrentMovementReference().BehaviorId),
                ChangeValue = direction => this.ChangeBehaviorId(this.GetCurrentMovementReference(), this.movementIds, direction),
            },
            new()
            {
                Label = this.T("debug.launcher.row.movement_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentMovementReference().Args.Speed ?? 0f, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentMovementReference().Args.Speed = value, this.GetCurrentMovementReference().Args.Speed, direction, 5f, 0f, 600f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.movement_behavior_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentMovementReference().Args.BehaviorSpeed ?? 0f, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentMovementReference().Args.BehaviorSpeed = value, this.GetCurrentMovementReference().Args.BehaviorSpeed, direction, 0.05f, 0f, 10f),
            },
        };
    }

    // ----------------------------
    // コインを取得する。
    // ----------------------------
    private List<RowDefinition> GetBlueRows()
    {
        return new List<RowDefinition>
        {
            new()
            {
                Label = this.T("debug.launcher.row.blue_orb"),
                GetValue = () => this.GetBehaviorLabel(BhfBehaviorCatalog.Blue, this.GetCurrentBlueReference().BehaviorId),
                ChangeValue = direction => this.ChangeBehaviorId(this.GetCurrentBlueReference(), this.blueIds, direction),
            },
            new()
            {
                Label = this.T("debug.launcher.row.blue_behavior_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentBlueReference().Args.BehaviorSpeed ?? 0f, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentBlueReference().Args.BehaviorSpeed = value, this.GetCurrentBlueReference().Args.BehaviorSpeed, direction, 0.05f, 0f, 10f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.blue_beat_count"),
                GetValue = () => System.Math.Max(4, BlueOrbCommon.NormalizeBeatCount(this.GetCurrentBlueReference().Args.BeatCount)).ToString(CultureInfo.InvariantCulture),
                ChangeValue = direction => this.ChangeBlueBeatCount(direction),
            },
        };
    }

    // ----------------------------
    // 弾を取得する。
    // ----------------------------
    private List<RowDefinition> GetRedRows()
    {
        return new List<RowDefinition>
        {
            new()
            {
                Label = this.T("debug.launcher.row.red_orb"),
                GetValue = () => this.GetBehaviorLabel(BhfBehaviorCatalog.Red, this.GetCurrentRedReference().BehaviorId),
                ChangeValue = direction => this.ChangeBehaviorId(this.GetCurrentRedReference(), this.redIds, direction),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_density"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.Density ?? 0f, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.Density = value, this.GetCurrentRedReference().Args.Density, direction, 0.05f, 0f, 8f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_orb_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.OrbSpeed ?? 0f, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.OrbSpeed = value, this.GetCurrentRedReference().Args.OrbSpeed, direction, 0.05f, 0f, 8f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_behavior_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.BehaviorSpeed ?? 0f, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.BehaviorSpeed = value, this.GetCurrentRedReference().Args.BehaviorSpeed, direction, 0.05f, 0f, 10f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_aim"),
                GetValue = this.GetRedAimDisplay,
                ChangeValue = this.ChangeRedAim,
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_direction"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.Direction ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.Direction = NormalizeDirectionValue(value ?? 0f), this.GetCurrentRedReference().Args.Direction, direction, 5f, 0f, 360f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_center_angle"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.CenterAngle ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.CenterAngle = NormalizeDirectionValue(value ?? 0f), this.GetCurrentRedReference().Args.CenterAngle, direction, 5f, 0f, 360f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_start_angle"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.StartAngle ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.StartAngle = NormalizeDirectionValue(value ?? 0f), this.GetCurrentRedReference().Args.StartAngle, direction, 5f, 0f, 360f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_end_angle"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.EndAngle ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.EndAngle = NormalizeDirectionValue(value ?? 0f), this.GetCurrentRedReference().Args.EndAngle, direction, 5f, 0f, 360f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_rate"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.Rate ?? 0f, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.Rate = value, this.GetCurrentRedReference().Args.Rate, direction, 0.05f, 0f, 10f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_fire_delay"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.FireDelay ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.FireDelay = value, this.GetCurrentRedReference().Args.FireDelay, direction, 25f, 0f, 4000f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_initial_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.InitialSpeed ?? 1f, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.InitialSpeed = value, this.GetCurrentRedReference().Args.InitialSpeed, direction, 0.05f, 0f, 8f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_acceleration"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.Acceleration ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.Acceleration = value, this.GetCurrentRedReference().Args.Acceleration, direction, 25f, 0f, 2000f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_homing_enabled"),
                GetValue = () => this.FormatToggle(this.GetCurrentRedReference().Args.HomingEnabled ?? false),
                ChangeValue = _ => this.GetCurrentRedReference().Args.HomingEnabled = !(this.GetCurrentRedReference().Args.HomingEnabled ?? false),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_homing_strength"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.HomingStrength ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.HomingStrength = value, this.GetCurrentRedReference().Args.HomingStrength, direction, 5f, 0f, 100f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_homing_duration"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.HomingDuration ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.HomingDuration = value, this.GetCurrentRedReference().Args.HomingDuration, direction, 5f, 0f, 100f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_homing_start_delay"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.HomingStartDelay ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.HomingStartDelay = value, this.GetCurrentRedReference().Args.HomingStartDelay, direction, 5f, 0f, 100f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_homing_ignore_radius"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.HomingIgnoreRadius ?? 40f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.HomingIgnoreRadius = value, this.GetCurrentRedReference().Args.HomingIgnoreRadius, direction, 10f, 0f, 600f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_homing_speed_control"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.HomingSpeedControl ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.HomingSpeedControl = value, this.GetCurrentRedReference().Args.HomingSpeedControl, direction, 5f, 0f, 100f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_alternate_sweep"),
                GetValue = () => this.FormatToggle(this.GetCurrentRedReference().Args.AlternateSweep ?? false),
                ChangeValue = _ => this.GetCurrentRedReference().Args.AlternateSweep = !(this.GetCurrentRedReference().Args.AlternateSweep ?? false),
            },
            new()
            {
                Label = this.T("debug.launcher.row.red_phase_offset"),
                GetValue = () => this.FormatFloat(this.GetCurrentRedReference().Args.PhaseOffset ?? 0f, 0),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentRedReference().Args.PhaseOffset = NormalizeDirectionValue(value ?? 0f), this.GetCurrentRedReference().Args.PhaseOffset, direction, 5f, 0f, 360f),
            },
        };
    }

    // ----------------------------
    // 鳥障害物 表示行一覧を取得する。
    // ----------------------------
    private List<RowDefinition> GetWaveRows()
    {
        return new List<RowDefinition>
        {
            new()
            {
                Label = this.T("debug.launcher.row.barrier_difficulty_mode"),
                GetValue = this.GetBarrierDifficultyModeLabel,
                ChangeValue = this.ChangeBarrierDifficultyMode,
            },
            new()
            {
                Label = this.T("debug.launcher.row.wave"),
                GetValue = () => this.GetBehaviorLabel(BhfBehaviorCatalog.Wave, this.GetCurrentDifficultyWaveReference().BehaviorId),
                ChangeValue = direction => this.ChangeBehaviorId(this.GetCurrentDifficultyWaveReference(), this.waveIds, direction),
            },
            new()
            {
                Label = this.T("debug.launcher.row.wave_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentDifficultyWaveReference().Args.Speed ?? 0f, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentDifficultyWaveReference().Args.Speed = value, this.GetCurrentDifficultyWaveReference().Args.Speed, direction, 5f, 0f, 800f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.wave_behavior_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentDifficultyWaveReference().Args.BehaviorSpeed ?? 0f, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentDifficultyWaveReference().Args.BehaviorSpeed = value, this.GetCurrentDifficultyWaveReference().Args.BehaviorSpeed, direction, 0.05f, 0f, 10f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.wave_max_active_count"),
                GetValue = this.GetWaveMaxActiveCountDisplay,
                ChangeValue = direction => this.ChangeIntValue(value => this.GetCurrentDifficultyWaveReference().Args.MaxActiveCount = value, this.GetCurrentDifficultyWaveReference().Args.MaxActiveCount, direction, 1, 0, 16),
            },
            this.CreateSectionHeaderRow(this.T("debug.launcher.section.point_tuning")),
            new()
            {
                Label = this.T("debug.launcher.row.blue_orb_score_gain"),
                GetValue = () => this.GetCurrentDifficultyDraft().BlueOrbScoreGain.ToString(CultureInfo.InvariantCulture),
                ChangeValue = direction => this.ChangeSignedIntValue(value => this.GetCurrentDifficultyDraft().BlueOrbScoreGain = value, this.GetCurrentDifficultyDraft().BlueOrbScoreGain, direction, 1, 0, 999),
            },
            new()
            {
                Label = this.T("debug.launcher.row.damage_penalty"),
                GetValue = () => this.GetCurrentDifficultyDraft().DamagePenalty.ToString(CultureInfo.InvariantCulture),
                ChangeValue = direction => this.ChangeSignedIntValue(value => this.GetCurrentDifficultyDraft().DamagePenalty = value, this.GetCurrentDifficultyDraft().DamagePenalty, direction, 1, 0, 999),
            },
            new()
            {
                Label = this.T("debug.launcher.row.save_difficulty"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.SaveDifficultySettingsRequested,
                IsAction = true,
                ShowArrows = false,
            },
        };
    }

    // ----------------------------
    // バリアタブの表示行一覧を取得する。
    // ----------------------------
    private List<RowDefinition> GetBarrierRows()
    {
        return new List<RowDefinition>
        {
            new()
            {
                Label = this.T("debug.launcher.row.barrier_difficulty_mode"),
                GetValue = this.GetBarrierDifficultyModeLabel,
                ChangeValue = this.ChangeBarrierDifficultyMode,
            },
            new()
            {
                Label = this.T("debug.launcher.row.barrier_duration_ms"),
                GetValue = () => this.GetBarrierDurationMsDisplay(),
                ChangeValue = direction => this.ChangeBarrierDurationMs(direction),
            },
            new()
            {
                Label = this.T("debug.launcher.row.barrier_cooldown_ms"),
                GetValue = () => this.GetBarrierCooldownMsDisplay(),
                ChangeValue = direction => this.ChangeBarrierCooldownMs(direction),
            },
            this.CreateSectionHeaderRow(this.T("debug.launcher.section.rod_tuning")),
            new()
            {
                Label = this.GetRodWidthBonusLabel(BhfEquipmentCatalog.RodTraining),
                GetValue = this.GetTrainingRodWidthBonusDisplay,
                ChangeValue = direction => this.ChangeRodWidthBonus(this.GetCurrentDifficultyRodTuning().Training, direction),
            },
            new()
            {
                Label = this.GetRodMoveSpeedBonusLabel(BhfEquipmentCatalog.RodTraining),
                GetValue = this.GetTrainingRodSpeedBonusDisplay,
                ChangeValue = direction => this.ChangeRodMoveSpeedBonus(this.GetCurrentDifficultyRodTuning().Training, direction),
            },
            new()
            {
                Label = this.GetRodWidthBonusLabel(BhfEquipmentCatalog.RodFiberglass),
                GetValue = this.GetFiberglassRodWidthBonusDisplay,
                ChangeValue = direction => this.ChangeRodWidthBonus(this.GetCurrentDifficultyRodTuning().Fiberglass, direction),
            },
            new()
            {
                Label = this.GetRodMoveSpeedBonusLabel(BhfEquipmentCatalog.RodFiberglass),
                GetValue = this.GetFiberglassRodSpeedBonusDisplay,
                ChangeValue = direction => this.ChangeRodMoveSpeedBonus(this.GetCurrentDifficultyRodTuning().Fiberglass, direction),
            },
            new()
            {
                Label = this.GetRodWidthBonusLabel(BhfEquipmentCatalog.RodIridium),
                GetValue = this.GetIridiumRodWidthBonusDisplay,
                ChangeValue = direction => this.ChangeRodWidthBonus(this.GetCurrentDifficultyRodTuning().Iridium, direction),
            },
            new()
            {
                Label = this.GetRodMoveSpeedBonusLabel(BhfEquipmentCatalog.RodIridium),
                GetValue = this.GetIridiumRodSpeedBonusDisplay,
                ChangeValue = direction => this.ChangeRodMoveSpeedBonus(this.GetCurrentDifficultyRodTuning().Iridium, direction),
            },
            new()
            {
                Label = this.GetRodWidthBonusLabel(BhfEquipmentCatalog.RodAdvancedIridium),
                GetValue = this.GetAdvancedIridiumRodWidthBonusDisplay,
                ChangeValue = direction => this.ChangeRodWidthBonus(this.GetCurrentDifficultyRodTuning().AdvancedIridium, direction),
            },
            new()
            {
                Label = this.GetRodMoveSpeedBonusLabel(BhfEquipmentCatalog.RodAdvancedIridium),
                GetValue = this.GetAdvancedIridiumRodSpeedBonusDisplay,
                ChangeValue = direction => this.ChangeRodMoveSpeedBonus(this.GetCurrentDifficultyRodTuning().AdvancedIridium, direction),
            },
            new()
            {
                Label = this.T("debug.launcher.row.save_difficulty"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.SaveDifficultySettingsRequested,
                IsAction = true,
                ShowArrows = false,
            },
        };
    }

    // ----------------------------
    // 魚タブの表示行一覧を取得する。
    // ----------------------------
    private List<RowDefinition> GetFishRows()
    {
        return new List<RowDefinition>
        {
            new()
            {
                Label = this.T("debug.launcher.row.fish_target"),
                GetValue = this.GetSelectedFishDisplayName,
                ChangeValue = this.ChangeSelectedFish,
            },
            new()
            {
                Label = this.T("debug.launcher.row.catch_score"),
                GetValue = this.GetCurrentFishCatchScoreDisplay,
                ChangeValue = this.ChangeCurrentFishCatchScore,
            },
            new()
            {
                Label = this.T("debug.launcher.row.failure_score"),
                GetValue = this.GetCurrentFishFailureScoreDisplay,
                ChangeValue = this.ChangeCurrentFishFailureScore,
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_bpm"),
                GetValue = this.GetCurrentFishBpmDisplay,
                ChangeValue = this.ChangeCurrentFishBpm,
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_music_source"),
                GetValue = this.GetCurrentFishMusicSourceDisplay,
                ChangeValue = this.ChangeCurrentFishMusicSource,
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_preset"),
                GetValue = this.GetCurrentFishPresetDisplay,
                ChangeValue = this.ChangeCurrentFishPreset,
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_setup_slot"),
                GetValue = this.GetFishSetupSlotDisplay,
                ChangeValue = direction => this.fishSetupSlotIndex = Wrap(this.fishSetupSlotIndex + direction, 3),
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_setup"),
                GetValue = this.GetCurrentFishSetupDisplay,
                ChangeValue = this.ChangeCurrentFishSetup,
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_special_slot"),
                GetValue = this.GetFishSpecialSlotDisplay,
                ChangeValue = this.ChangeFishSpecialSlot,
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_special_setup"),
                GetValue = this.GetCurrentFishSpecialSetupDisplay,
                ChangeValue = this.ChangeCurrentFishSpecialSetup,
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_special_mode"),
                GetValue = this.GetCurrentFishSpecialModeDisplay,
                ChangeValue = this.ChangeCurrentFishSpecialMode,
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_special_condition"),
                GetValue = this.GetCurrentFishSpecialConditionDisplay,
                ChangeValue = this.ChangeCurrentFishSpecialCondition,
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_special_add"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.AddFishSpecialTrigger,
                IsAction = true,
                ShowArrows = false,
            },
            new()
            {
                Label = this.T("debug.launcher.row.fish_special_remove"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.RemoveFishSpecialTrigger,
                IsAction = true,
                ShowArrows = false,
            },
            new()
            {
                Label = this.T("debug.launcher.row.save_fish"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.SaveFishSettingsRequested,
                IsAction = true,
                ShowArrows = false,
            },
            new()
            {
                Label = this.T("debug.launcher.row.demo_play"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.StartCurrentFishProfileDemoRequested,
                IsAction = true,
                ShowArrows = false,
            },
        };
    }

    // ----------------------------
    // 倍率タブの表示行一覧を取得する。
    // ----------------------------
    private List<RowDefinition> GetScalingRows()
    {
        return new List<RowDefinition>
        {
            new()
            {
                Label = this.T("debug.launcher.row.behavior_target"),
                GetValue = this.GetSelectedBehaviorLabel,
                ChangeValue = this.ChangeSelectedBehavior,
            },
            new()
            {
                Label = this.T("debug.launcher.row.catch_score"),
                GetValue = () => this.GetCurrentBehaviorDraft().SuccessScore.ToString(CultureInfo.InvariantCulture),
                ChangeValue = direction => this.ChangeSignedIntValue(value => this.GetCurrentBehaviorDraft().SuccessScore = value, this.GetCurrentBehaviorDraft().SuccessScore, direction, 5, 0, 999),
            },
            new()
            {
                Label = this.T("debug.launcher.row.failure_score"),
                GetValue = () => this.GetCurrentBehaviorDraft().FailureScore.ToString(CultureInfo.InvariantCulture),
                ChangeValue = direction => this.ChangeSignedIntValue(value => this.GetCurrentBehaviorDraft().FailureScore = value, this.GetCurrentBehaviorDraft().FailureScore, direction, 5, -999, 0),
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_bpm"),
                GetValue = this.GetCurrentBehaviorBpmDisplay,
                ChangeValue = this.ChangeCurrentBehaviorBpm,
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_music_source"),
                GetValue = this.GetCurrentBehaviorMusicSourceDisplay,
                ChangeValue = this.ChangeCurrentBehaviorMusicSource,
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_music_delay_ms"),
                GetValue = this.GetCurrentBehaviorMusicDelayDisplay,
                ChangeValue = this.ChangeCurrentBehaviorMusicDelay,
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_preset"),
                GetValue = this.GetCurrentBehaviorPresetDisplay,
                ChangeValue = this.ChangeCurrentBehaviorPreset,
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_setup_slot"),
                GetValue = this.GetDifficultySetupSlotDisplay,
                ChangeValue = direction => this.difficultySetupSlotIndex = Wrap(this.difficultySetupSlotIndex + direction, 3),
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_setup"),
                GetValue = this.GetCurrentBehaviorSetupDisplay,
                ChangeValue = this.ChangeCurrentBehaviorSetup,
            },
            new()
            {
                Label = this.T("debug.launcher.row.scaling_movement_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentBehaviorDraft().Scaling.MovementSpeedPerBand, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentBehaviorDraft().Scaling.MovementSpeedPerBand = value ?? 0f, this.GetCurrentBehaviorDraft().Scaling.MovementSpeedPerBand, direction, 1f, 0f, 50f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.scaling_movement_behavior_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentBehaviorDraft().Scaling.MovementBehaviorSpeedPerBand, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentBehaviorDraft().Scaling.MovementBehaviorSpeedPerBand = value ?? 0f, this.GetCurrentBehaviorDraft().Scaling.MovementBehaviorSpeedPerBand, direction, 0.01f, 0f, 5f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.scaling_blue_behavior_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentBehaviorDraft().Scaling.BlueBehaviorSpeedPerBand, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentBehaviorDraft().Scaling.BlueBehaviorSpeedPerBand = value ?? 0f, this.GetCurrentBehaviorDraft().Scaling.BlueBehaviorSpeedPerBand, direction, 0.01f, 0f, 5f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.scaling_red_density"),
                GetValue = () => this.FormatFloat(this.GetCurrentBehaviorDraft().Scaling.RedDensityPerBand, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentBehaviorDraft().Scaling.RedDensityPerBand = value ?? 0f, this.GetCurrentBehaviorDraft().Scaling.RedDensityPerBand, direction, 0.01f, 0f, 5f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.scaling_red_orb_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentBehaviorDraft().Scaling.RedOrbSpeedPerBand, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentBehaviorDraft().Scaling.RedOrbSpeedPerBand = value ?? 0f, this.GetCurrentBehaviorDraft().Scaling.RedOrbSpeedPerBand, direction, 0.01f, 0f, 5f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.scaling_red_behavior_speed"),
                GetValue = () => this.FormatFloat(this.GetCurrentBehaviorDraft().Scaling.RedBehaviorSpeedPerBand, 2),
                ChangeValue = direction => this.ChangeFloatValue(value => this.GetCurrentBehaviorDraft().Scaling.RedBehaviorSpeedPerBand = value ?? 0f, this.GetCurrentBehaviorDraft().Scaling.RedBehaviorSpeedPerBand, direction, 0.01f, 0f, 5f),
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_special_slot"),
                GetValue = this.GetBehaviorSpecialSlotDisplay,
                ChangeValue = this.ChangeBehaviorSpecialSlot,
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_special_setup"),
                GetValue = this.GetCurrentBehaviorSpecialSetupDisplay,
                ChangeValue = this.ChangeCurrentBehaviorSpecialSetup,
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_special_mode"),
                GetValue = this.GetCurrentBehaviorSpecialModeDisplay,
                ChangeValue = this.ChangeCurrentBehaviorSpecialMode,
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_special_condition"),
                GetValue = this.GetCurrentBehaviorSpecialConditionDisplay,
                ChangeValue = this.ChangeCurrentBehaviorSpecialCondition,
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_special_add"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.AddBehaviorSpecialTrigger,
                IsAction = true,
                ShowArrows = false,
            },
            new()
            {
                Label = this.T("debug.launcher.row.behavior_special_remove"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.RemoveBehaviorSpecialTrigger,
                IsAction = true,
                ShowArrows = false,
            },
            new()
            {
                Label = this.T("debug.launcher.row.save_behavior"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.SaveBehaviorSettingsRequested,
                IsAction = true,
                ShowArrows = false,
            },
            new()
            {
                Label = this.T("debug.launcher.row.demo_play"),
                GetValue = () => this.T("debug.launcher.value.press_enter"),
                Activate = this.StartDifficultyDemoRequested,
                IsAction = true,
                ShowArrows = false,
            },
        };
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeSelectedRowValue(int direction)
    {
        List<RowDefinition> rows = this.GetRows();
        if (this.selectedRow < 0 || this.selectedRow >= rows.Count)
            return;

        if (rows[this.selectedRow].ChangeValue is null)
            return;

        rows[this.selectedRow].ChangeValue!(direction);
        Game1.playSound("shiny4");
    }

    // ----------------------------
    // 選択中の行の操作を行う。
    // ----------------------------
    private void ActivateSelectedRow()
    {
        List<RowDefinition> rows = this.GetRows();
        if (this.selectedRow < 0 || this.selectedRow >= rows.Count)
            return;

        RowDefinition row = rows[this.selectedRow];
        if (row.IsTextInput)
        {
            this.BeginFileNameEditing();
            return;
        }

        if (row.Activate is not null)
        {
            row.Activate();
            return;
        }

        if (row.ChangeValue is not null)
        {
            row.ChangeValue(1);
            Game1.playSound("shiny4");
        }
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeEditorTab(int direction)
    {
        this.editorTabIndex = Wrap(this.editorTabIndex + direction, this.editorTabLabels.Count);
        this.editingFileName = false;
        this.ClampSelectedRowForCurrentTab();
        Game1.playSound("smallSelect");
    }

    // ----------------------------
    // 値が範囲外に出ないよう補正する。
    // ----------------------------
    private void ClampSelectedRowForCurrentTab()
    {
        this.selectedRow = ClampIndex(this.selectedRow, this.GetRows().Count);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeStepDuration(int direction)
    {
        BhfSetupStepDefinition step = this.GetCurrentDraftStep();
        double next = step.DurationSec + (direction * 0.5d);
        step.DurationSec = Math.Clamp(next, 0.5d, 600d);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeDemoFishDifficulty(int direction)
    {
        this.demoFishDifficulty = Math.Clamp(this.demoFishDifficulty + (direction * 5), 0, 120);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeDemoDifficultyMode(int direction)
    {
        this.demoDifficultyModeIndex = Wrap(this.demoDifficultyModeIndex + direction, BhfDifficultyModeIds.Ordered.Length);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeBehaviorId(BhfMovementBehaviorReference reference, List<string> ids, int direction)
    {
        int currentIndex = FindBehaviorIndex(ids, reference.BehaviorId);
        reference.BehaviorId = ids[Wrap(currentIndex + direction, ids.Count)];
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeBehaviorId(BhfBlueBehaviorReference reference, List<string> ids, int direction)
    {
        int currentIndex = FindBehaviorIndex(ids, reference.BehaviorId);
        reference.BehaviorId = ids[Wrap(currentIndex + direction, ids.Count)];
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeBehaviorId(BhfRedBehaviorReference reference, List<string> ids, int direction)
    {
        int currentIndex = FindBehaviorIndex(ids, reference.BehaviorId);
        reference.BehaviorId = ids[Wrap(currentIndex + direction, ids.Count)];
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeBehaviorId(BhfWaveBehaviorReference reference, List<string> ids, int direction)
    {
        int currentIndex = FindBehaviorIndex(ids, reference.BehaviorId);
        reference.BehaviorId = ids[Wrap(currentIndex + direction, ids.Count)];
    }

    // ----------------------------
    // 弾の狙い表示を取得する。
    // ----------------------------
    private string GetRedAimDisplay()
    {
        string? aim = this.GetCurrentRedReference().Args.Aim;
        if (string.Equals(aim, "player", StringComparison.OrdinalIgnoreCase))
            return this.T("debug.launcher.value.red_aim_player");
        if (string.Equals(aim, "random", StringComparison.OrdinalIgnoreCase))
            return this.T("debug.launcher.value.red_aim_random");
        return this.T("debug.launcher.value.red_aim_direction");
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeRedAim(int direction)
    {
        string[] values = new[] { "direction", "player", "random" };
        string? current = this.GetCurrentRedReference().Args.Aim;
        int index = 0;
        for (int i = 0; i < values.Length; i++)
        {
            if (string.Equals(values[i], current, StringComparison.OrdinalIgnoreCase) || (string.Equals(values[i], "direction", StringComparison.OrdinalIgnoreCase) && string.Equals(current, "none", StringComparison.OrdinalIgnoreCase)))
            {
                index = i;
                break;
            }
        }

        this.GetCurrentRedReference().Args.Aim = values[Wrap(index + direction, values.Length)];
    }

    // ----------------------------
    // 方向設定値の表記ゆれや未指定値を補正する。
    // ----------------------------
    private static float NormalizeDirectionValue(float value)
    {
        value %= 360f;
        if (value < 0f)
            value += 360f;
        return value;
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeSetupFileSelection(int direction)
    {
        this.setupFileIndex = Wrap(this.setupFileIndex + direction, this.availableSetupFileNames.Count);
        this.LoadSelectedSetupFile();
    }

    // ----------------------------
    // 必要なデータを読み込む。
    // ----------------------------
    private void LoadSelectedSetupFile()
    {
        string selectedFileName = this.availableSetupFileNames[this.setupFileIndex];
        if (string.IsNullOrWhiteSpace(selectedFileName))
        {
            this.InitializeBlankEditor(preserveCurrentTab: true);
            this.ClampSelectedRowForCurrentTab();
            this.SetStatus(this.T("debug.launcher.status.setup_cleared"), new Color(32, 96, 32));
            return;
        }

        if (this.mod.ContentDatabase is null || !this.mod.ContentDatabase.SetupDefinitionsByFileName.TryGetValue(selectedFileName, out BhfSetupDefinition? definition))
        {
            this.SetStatus(this.T("debug.launcher.status.setup_load_failed"), new Color(148, 32, 32));
            return;
        }

        this.SetVariantDraftSteps(BhfDifficultyModeIds.Normal, this.LoadSetupSteps(definition));

        this.loadedSetupFileName = selectedFileName;
        this.targetFileName = selectedFileName;
        string inferredBehaviorId = Path.GetFileNameWithoutExtension(selectedFileName);
        if (inferredBehaviorId.StartsWith("behavior_", StringComparison.OrdinalIgnoreCase))
            inferredBehaviorId = inferredBehaviorId["behavior_".Length..];

        if (this.availableBehaviorIds.Contains(inferredBehaviorId, StringComparer.OrdinalIgnoreCase))
            this.selectedBehaviorId = this.availableBehaviorIds.First(id => string.Equals(id, inferredBehaviorId, StringComparison.OrdinalIgnoreCase));

        this.currentStepIndex = 0;
        this.ClampCurrentStepIndex();
        this.SetStatus(string.Format(this.T("debug.launcher.status.setup_loaded"), selectedFileName), new Color(32, 96, 32));
    }

    // ----------------------------
    // 必要なデータを読み込む。
    // ----------------------------
    private List<BhfSetupStepDefinition> LoadSetupSteps(BhfSetupDefinition definition)
    {
        if (definition.Steps.Count == 0)
            return new List<BhfSetupStepDefinition> { this.CreateDefaultStep() };

        return definition.Steps.Select(BhfDebugSetupEditorState.CloneStep).ToList();
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeStepPage(int direction)
    {
        this.EnsureDraftSteps();
        this.currentStepIndex = Wrap(this.currentStepIndex + direction, this.GetCurrentDraftSteps().Count);
    }

    // ----------------------------
    // 対象の一覧へ項目を追加する。
    // ----------------------------
    private void AddStepPage()
    {
        this.EnsureDraftSteps();
        BhfSetupStepDefinition template = BhfDebugSetupEditorState.CloneStep(this.GetCurrentDraftStep());
        this.currentStepIndex++;
        this.GetCurrentDraftSteps().Insert(this.currentStepIndex, template);
        Game1.playSound("smallSelect");
    }

    // ----------------------------
    // 対象の一覧から項目を取り除く。
    // ----------------------------
    private void RemoveCurrentStepPage()
    {
        this.EnsureDraftSteps();
        if (this.GetCurrentDraftSteps().Count <= 1)
        {
            this.SetStatus(this.T("debug.launcher.status.page_remove_blocked"), new Color(148, 96, 32));
            return;
        }

        this.GetCurrentDraftSteps().RemoveAt(this.currentStepIndex);
        this.ClampCurrentStepIndex();
        Game1.playSound("trashcan");
    }

    // ----------------------------
    // ファイル名前編集を開始する。
    // ----------------------------
    private void BeginFileNameEditing()
    {
        this.editingFileName = true;
        this.fileNameCaretTimer = 0;
        Game1.playSound("smallSelect");
    }

    // ----------------------------
    // 受け取った入力やイベントに応じて処理する。
    // ----------------------------
    private bool HandleFileNameEditingKey(Keys key)
    {
        switch (key)
        {
            case Keys.Enter:
            case Keys.Tab:
                this.editingFileName = false;
                Game1.playSound("smallSelect");
                return true;

            case Keys.Escape:
                this.editingFileName = false;
                Game1.playSound("bigDeSelect");
                return true;

            case Keys.Back:
                if (this.targetFileName.Length > 0)
                    this.targetFileName = this.targetFileName[..^1];
                Game1.playSound("toolSwap");
                return true;
        }

        if (TryMapFileNameCharacter(key, out char mappedChar))
        {
            if (this.targetFileName.Length < 64)
                this.targetFileName += mappedChar;
            Game1.playSound("toolSwap");
            return true;
        }

        return false;
    }

    // ----------------------------
    // 現在の内容を保存する。
    // ----------------------------
    private void SaveSetupRequested()
    {
        string normalizedFileName = NormalizeFileName(this.targetFileName);
        if (string.IsNullOrWhiteSpace(normalizedFileName))
        {
            this.SetStatus(this.T("debug.launcher.status.file_name_required"), new Color(148, 32, 32));
            return;
        }

        this.targetFileName = normalizedFileName;
        string relativePath = $"{ModConstants.DefinitionsRootDirectory}/setups/{normalizedFileName}";
        string absolutePath = Path.Combine(this.mod.Helper.DirectoryPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(absolutePath))
        {
            this.pendingOverwriteFileName = normalizedFileName;
            this.showOverwriteConfirm = true;
            Game1.playSound("bigSelect");
            return;
        }

        this.PerformSave(normalizedFileName);
    }

    // ----------------------------
    // 必要な一連の処理をまとめて実行する。
    // ----------------------------
    private void PerformSave(string normalizedFileName)
    {
        try
        {
            string relativePath = $"{ModConstants.DefinitionsRootDirectory}/setups/{normalizedFileName}";
            BhfSetupDefinition definition = this.mod.Helper.Data.ReadJsonFile<BhfSetupDefinition>(relativePath) ?? new BhfSetupDefinition();
            definition.Id = Path.GetFileNameWithoutExtension(normalizedFileName);
            definition.Steps = this.GetCurrentDraftSteps().Select(BhfDebugSetupEditorState.CloneStep).ToList();
            this.mod.Helper.Data.WriteJsonFile(relativePath, definition);
            this.mod.ReloadContentDatabase();
            this.RefreshAvailableSetupFileNames();
            this.RefreshBehaviorDraftDefinitions();
            this.RefreshFishProfileDraftDefinitions();
            this.RefreshFishSelectionOptions(this.GetSelectedFishItemId());

            this.loadedSetupFileName = normalizedFileName;
            this.targetFileName = normalizedFileName;
            int savedIndex = this.availableSetupFileNames.FindIndex(name => string.Equals(name, normalizedFileName, StringComparison.OrdinalIgnoreCase));
            this.setupFileIndex = savedIndex >= 0 ? savedIndex : 0;
            this.SetStatus(string.Format(this.T("debug.launcher.status.save_success"), normalizedFileName), new Color(32, 96, 32));
            Game1.playSound("newArtifact");
        }
        catch (Exception ex)
        {
            this.SetStatus(string.Format(this.T("debug.launcher.status.save_failed"), ex.Message), new Color(148, 32, 32));
            Game1.playSound("cancel");
        }
    }

    // ----------------------------
    // 状態表示を設定する。
    // ----------------------------
    private void SetStatus(string message, Color color)
    {
        this.statusMessage = message;
        this.statusColor = color;
        this.statusMessageTimer = 360;
    }

    // ----------------------------
    // セッションを開始する。
    // ----------------------------
    private void StartSession()
    {
        if (this.editorTabIndex == 0)
        {
            this.StartSelectedFishDemoRequested();
            return;
        }

        if (this.editorTabIndex == 6)
        {
            this.StartCurrentFishProfileDemoRequested();
            return;
        }

        if (this.editorTabIndex == 5)
        {
            this.StartDifficultyDemoRequested();
            return;
        }

        if (this.mod.FishingResultDispatcher is null)
            return;

        string fishId = this.fishIds[this.fishIndex];
        EncounterSnapshot snapshot = CreateDebugSnapshot(fishId, this.SelectedDemoFishDifficulty, this.selectedBehaviorId, this.demoTreasureEnabled, this.GetSelectedDebugBaitQualifiedItemId(), this.GetSelectedDebugTackleQualifiedItemIds());
        BhfResolvedEncounterConfiguration resolved = this.CreateResolvedConfig(snapshot);
        BhfDebugLaunchMode mode = (BhfDebugLaunchMode)this.modeIndex;
        bool suppressCompletion = mode == BhfDebugLaunchMode.DemoPlay;
        this.LaunchResolvedSession(snapshot, resolved, mode, preventCompletionOverride: suppressCompletion ? true : null, disableScoreChangesOverride: suppressCompletion ? false : null);
    }

    // ----------------------------
    // 選択中の魚デモ要求を開始する。
    // ----------------------------
    private void StartSelectedFishDemoRequested()
    {
        if (this.mod.FishingResultDispatcher is null)
            return;

        string fishId = this.GetSelectedFishItemId();
        string behaviorId = this.GetSelectedFishBehaviorId();
        EncounterSnapshot snapshot = CreateDebugSnapshot(fishId, this.SelectedDemoFishDifficulty, behaviorId, this.demoTreasureEnabled, this.GetSelectedDebugBaitQualifiedItemId(), this.GetSelectedDebugTackleQualifiedItemIds());
        BhfResolvedEncounterConfiguration resolved = this.CreateResolvedFishOrDifficultyDemoConfig(snapshot, this.GetSelectedDemoDifficultyModeId(), fishId, includeFishDraft: true);
        this.LaunchResolvedSession(snapshot, resolved, BhfDebugLaunchMode.DemoPlay);
    }

    // ----------------------------
    // 現在の魚要求を開始する。
    // ----------------------------
    private void StartCurrentFishProfileDemoRequested()
    {
        if (this.mod.FishingResultDispatcher is null)
            return;

        string fishId = this.GetSelectedFishItemId();
        string behaviorId = this.GetSelectedFishBehaviorId();
        string difficultyModeId = this.GetSelectedDemoDifficultyModeId();
        EncounterSnapshot snapshot = CreateDebugSnapshot(fishId, this.SelectedDemoFishDifficulty, behaviorId, this.demoTreasureEnabled, this.GetSelectedDebugBaitQualifiedItemId(), this.GetSelectedDebugTackleQualifiedItemIds());
        BhfResolvedEncounterConfiguration resolved = this.CreateResolvedFishOrDifficultyDemoConfig(snapshot, difficultyModeId, fishId, includeFishDraft: true);
        this.LaunchResolvedSession(snapshot, resolved, BhfDebugLaunchMode.DemoPlay, preventCompletionOverride: true, disableScoreChangesOverride: false);
    }

    // ----------------------------
    // 難易度デモ要求を開始する。
    // ----------------------------
    private void StartDifficultyDemoRequested()
    {
        if (this.mod.FishingResultDispatcher is null)
            return;

        int fishIndex = this.FindFirstFishIndexForBehavior(this.selectedBehaviorId);
        if (fishIndex >= 0)
            this.fishIndex = fishIndex;

        string fishId = this.GetSelectedFishItemId();
        string behaviorId = this.GetSelectedFishBehaviorId();
        string difficultyModeId = this.GetSelectedBarrierDifficultyModeId();
        EncounterSnapshot snapshot = CreateDebugSnapshot(fishId, this.SelectedDemoFishDifficulty, behaviorId, this.demoTreasureEnabled, this.GetSelectedDebugBaitQualifiedItemId(), this.GetSelectedDebugTackleQualifiedItemIds());
        BhfResolvedEncounterConfiguration resolved = this.CreateResolvedFishOrDifficultyDemoConfig(snapshot, difficultyModeId, fishId, includeFishDraft: false);
        this.LaunchResolvedSession(snapshot, resolved, BhfDebugLaunchMode.DemoPlay, preventCompletionOverride: true, disableScoreChangesOverride: false);
    }

    // ----------------------------
    // 必要な準備を行って起動する。
    // ----------------------------
    private void LaunchResolvedSession(EncounterSnapshot snapshot, BhfResolvedEncounterConfiguration resolved, BhfDebugLaunchMode mode, bool? preventCompletionOverride = null, bool? disableScoreChangesOverride = null)
    {
        if (this.mod.FishingResultDispatcher is null)
            return;

        this.ApplyDemoPlaybackOverrides(resolved);
        BhfDebugSessionOptions options = this.CreateDebugOptions(mode);
        if (preventCompletionOverride.HasValue)
            options.PreventCompletion = preventCompletionOverride.Value;
        if (disableScoreChangesOverride.HasValue)
            options.DisableScoreChanges = disableScoreChangesOverride.Value;
        FishingRod rod = this.CreateDebugFishingRod();

        Game1.playSound("smallSelect");
        Game1.activeClickableMenu = new BulletHellFishingMenu(rod, snapshot, this.mod.FishingResultDispatcher, "DebugLauncher", resolved, options);
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfResolvedEncounterConfiguration CreateResolvedFishOrDifficultyDemoConfig(EncounterSnapshot snapshot, string difficultyModeId, string fishId, bool includeFishDraft)
    {
        if (this.mod.ContentDatabase is null)
            return this.CreateResolvedConfig(snapshot);

        BhfContentDatabase database = this.CreateWorkingContentDatabase(fishId, includeFishDraft);
        BhfDataResolver resolver = new(database, difficultyModeId);
        return resolver.ResolveEncounter(snapshot);
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfContentDatabase CreateWorkingContentDatabase(string fishId, bool includeFishDraft)
    {
        BhfContentDatabase working = new();
        BhfContentDatabase? source = this.mod.ContentDatabase;

        if (source is not null)
        {
            foreach ((string id, BhfBehaviorDefinition definition) in source.BehaviorDefinitionsById)
                working.BehaviorDefinitionsById[id] = CloneBehaviorDefinition(definition);

            foreach ((string id, BhfFishProfileDefinition definition) in source.FishProfilesByKey)
                working.FishProfilesByKey[id] = CloneFishProfileDefinition(definition);

            foreach ((string id, BhfSetupDefinition definition) in source.SetupsById)
                working.SetupsById[id] = CloneSetupDefinition(definition);
        }

        this.TryApplyLoadedSetupDraftToWorkingDatabase(working, source);

        foreach (string modeId in BhfDifficultyModeIds.Ordered)
        {
            BhfModDifficultyDefinition clone = CloneModDifficultyDefinition(this.GetDraftDifficultyDefinition(modeId), modeId);
            clone.SetupIds = SanitizeSetupIds(clone.SetupIds);
            working.ModDifficultyDefinitionsById[modeId] = clone;
        }

        BhfBehaviorDefinition behaviorDraft = CloneBehaviorDefinition(this.GetCurrentBehaviorDraft());
        behaviorDraft.SetupIds = SanitizeSetupIds(behaviorDraft.SetupIds);
        behaviorDraft.SpecialTriggers = SanitizeSpecialTriggers(behaviorDraft.SpecialTriggers);
        working.BehaviorDefinitionsById[behaviorDraft.Id] = behaviorDraft;

        if (includeFishDraft)
        {
            string fishKey = this.ResolveFishProfileKey(fishId, ItemRegistry.ManuallyQualifyItemId(fishId, ItemRegistry.type_object));
            BhfFishProfileDefinition fishDraft = CloneFishProfileDefinition(this.GetCurrentFishProfileDraft());
            fishDraft.FishKey = fishKey;
            fishDraft.Match = this.CreateSelectedFishMatchDefinition();
            fishDraft.SetupIds = SanitizeSetupIds(fishDraft.SetupIds);
            fishDraft.SpecialTriggers = SanitizeSpecialTriggers(fishDraft.SpecialTriggers);
            working.FishProfilesByKey[fishKey] = fishDraft;
        }

        return working;
    }

    // ----------------------------
    // 適用へを試み、成功した時だけ返す。
    // ----------------------------
    private void TryApplyLoadedSetupDraftToWorkingDatabase(BhfContentDatabase working, BhfContentDatabase? source)
    {
        if (source is null || string.IsNullOrWhiteSpace(this.loadedSetupFileName))
            return;

        if (!source.SetupDefinitionsByFileName.TryGetValue(this.loadedSetupFileName, out BhfSetupDefinition? loadedDefinition))
            return;

        BhfSetupDefinition clone = CloneSetupDefinition(loadedDefinition);
        clone.Steps = this.GetCurrentDraftSteps().Select(BhfDebugSetupEditorState.CloneStep).ToList();
        if (clone.Steps.Count == 0)
            clone.Steps.Add(this.CreateDefaultStep());

        if (!string.IsNullOrWhiteSpace(clone.Id))
            working.SetupsById[clone.Id] = clone;
    }

    // ----------------------------
    // セットアップ定義の複製を作る。
    // ----------------------------
    private static BhfSetupDefinition CloneSetupDefinition(BhfSetupDefinition source)
    {
        return new BhfSetupDefinition
        {
            Id = source.Id,
            Steps = source.Steps.Select(BhfDebugSetupEditorState.CloneStep).ToList(),
        };
    }

    // ----------------------------
    // 条件に合う要素を探して返す。
    // ----------------------------
    private int FindFirstFishIndexForBehavior(string behaviorId)
    {
        for (int i = 0; i < this.fishBehaviorIds.Count; i++)
        {
            if (string.Equals(this.fishBehaviorIds[i], behaviorId, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return this.fishIds.Count > 0 ? ClampIndex(this.fishIndex, this.fishIds.Count) : -1;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfResolvedEncounterConfiguration CreateResolvedConfig(EncounterSnapshot snapshot)
    {
        BhfDebugLaunchMode mode = (BhfDebugLaunchMode)this.modeIndex;
        string selectedDifficultyModeId = this.GetSelectedDemoDifficultyModeId();
        List<BhfSetupStepDefinition> launchSteps = new();
        foreach (BhfSetupStepDefinition draftStep in this.GetLaunchSourceSteps(mode))
            launchSteps.Add(this.ApplyModeFilter(draftStep, mode));

        if (launchSteps.Count == 0)
            launchSteps.Add(this.CreateDefaultStep());

        BhfSetupDefinition tempSetupDefinition = this.CreateDebugSetupDefinition(launchSteps);

        if (this.mod.ContentDatabase is not null)
        {
            BhfDataResolver resolver = new(this.mod.ContentDatabase, selectedDifficultyModeId);
            BhfResolvedEncounterConfiguration resolvedWithOverride = resolver.ResolveEncounterWithSetupOverride(snapshot, "__debug_manual", tempSetupDefinition);
            this.ApplyDraftDifficultyOverrides(resolvedWithOverride, mode, selectedDifficultyModeId);
            this.ApplyDraftRhythmAndMusicOverrides(resolvedWithOverride);
            return resolvedWithOverride;
        }

        BhfResolvedEncounterConfiguration resolved = new BhfResolvedEncounterConfiguration
        {
            FishId = snapshot.FishId,
            FishKey = $"debug:{snapshot.FishId}",
            DifficultyModeId = selectedDifficultyModeId,
            CatchScore = 100,
            EscapeScore = -80,
            BlueOrbScoreGain = System.Math.Max(0, this.GetDraftDifficultyDefinition(selectedDifficultyModeId).BlueOrbScoreGain),
            DamagePenalty = System.Math.Max(0, this.GetDraftDifficultyDefinition(selectedDifficultyModeId).DamagePenalty),
            RodTuning = BhfDebugSetupEditorState.CloneRodTuning(this.GetDraftDifficultyDefinition(selectedDifficultyModeId).RodTuning),
        };

        List<BhfResolvedSetupStep> resolvedSteps = new();
        foreach (BhfSetupStepDefinition launchStep in launchSteps)
            resolvedSteps.Add(this.CreateResolvedStep(launchStep, mode));

        resolved.NormalSetupIds = new List<string> { "__debug_manual" };
        resolved.SpecialTriggers = new List<BhfResolvedSpecialTrigger>();
        resolved.SetupsById["__debug_manual"] = new BhfResolvedSetupDefinition
        {
            Id = "__debug_manual",
            Steps = resolvedSteps,
        };
        resolved.InitialSetupId = "__debug_manual";
        this.ApplyInitialValues(resolved, resolvedSteps[0], snapshot);
        this.ApplyDraftRhythmAndMusicOverrides(resolved);

        return resolved;
    }

    // ----------------------------
    // デモ再生上書き設定を現在の状態へ反映する。
    // ----------------------------
    private void ApplyDemoPlaybackOverrides(BhfResolvedEncounterConfiguration resolved)
    {
    }

    // ----------------------------
    // ドラフトリズムとBGM上書き設定を現在の状態へ反映する。
    // ----------------------------
    private void ApplyDraftRhythmAndMusicOverrides(BhfResolvedEncounterConfiguration resolved)
    {
        BhfBehaviorDefinition behavior = this.GetCurrentBehaviorDraft();
        if (behavior.Bpm.HasValue)
        {
            resolved.InitialBpm = behavior.Bpm.Value;
            resolved.HasInitialBpmOverride = true;
        }

        if (!string.IsNullOrWhiteSpace(behavior.MusicTrack))
            resolved.InitialMusicTrack = behavior.MusicTrack;

        if (!string.IsNullOrWhiteSpace(behavior.MusicAsset))
            resolved.InitialMusicAsset = behavior.MusicAsset;

        if (behavior.MusicDelayMs.HasValue)
            resolved.InitialMusicDelayMs = System.Math.Max(0, behavior.MusicDelayMs.Value);

        BhfFishProfileDefinition fishProfile = this.GetCurrentFishProfileDraft();
        if (fishProfile.Bpm.HasValue)
        {
            resolved.InitialBpm = fishProfile.Bpm.Value;
            resolved.HasInitialBpmOverride = true;
        }

        if (!string.IsNullOrWhiteSpace(fishProfile.MusicTrack))
            resolved.InitialMusicTrack = fishProfile.MusicTrack;

        if (!string.IsNullOrWhiteSpace(fishProfile.MusicAsset))
            resolved.InitialMusicAsset = fishProfile.MusicAsset;

        if (fishProfile.MusicDelayMs.HasValue)
            resolved.InitialMusicDelayMs = System.Math.Max(0, fishProfile.MusicDelayMs.Value);

        if (!string.IsNullOrWhiteSpace(this.demoMusicTrack) || !string.IsNullOrWhiteSpace(this.demoMusicAsset))
        {
            resolved.InitialMusicTrack = string.IsNullOrWhiteSpace(this.demoMusicTrack) ? null : this.demoMusicTrack;
            resolved.InitialMusicAsset = string.IsNullOrWhiteSpace(this.demoMusicAsset) ? null : this.demoMusicAsset;
            resolved.InitialMusicDelayMs = 0;
        }
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfSetupDefinition CreateDebugSetupDefinition(List<BhfSetupStepDefinition> selectedLaunchSteps)
    {
        return new BhfSetupDefinition
        {
            Id = "__debug_manual",
            Steps = selectedLaunchSteps.Select(BhfDebugSetupEditorState.CloneStep).ToList(),
        };
    }

    // ----------------------------
    // 起動元セットアップの段階一覧を取得する。
    // ----------------------------
    private IEnumerable<BhfSetupStepDefinition> GetLaunchSourceSteps(BhfDebugLaunchMode mode)
    {
        List<BhfSetupStepDefinition> steps = this.GetCurrentDraftSteps();
        if (mode == BhfDebugLaunchMode.DemoPlay)
            return steps.Count > 0 ? steps : new List<BhfSetupStepDefinition> { this.CreateDefaultStep() };

        return new List<BhfSetupStepDefinition> { BhfDebugSetupEditorState.CloneStep(this.GetCurrentDraftStep()) };
    }

    // ----------------------------
    // モード絞り込みを現在の状態へ反映する。
    // ----------------------------
    private BhfSetupStepDefinition ApplyModeFilter(BhfSetupStepDefinition source, BhfDebugLaunchMode mode)
    {
        BhfSetupStepDefinition clone = BhfDebugSetupEditorState.CloneStep(source);
        switch (mode)
        {
            case BhfDebugLaunchMode.RedOrb:
                clone.Blue = new BhfBlueBehaviorReference { BehaviorId = "none", Args = new BhfBlueBehaviorArgs() };
                break;

            case BhfDebugLaunchMode.BlueOrb:
                clone.Red = new BhfRedBehaviorReference { BehaviorId = "none", Args = new BhfRedBehaviorArgs() };
                break;

            case BhfDebugLaunchMode.Movement:
                clone.Blue = new BhfBlueBehaviorReference { BehaviorId = "none", Args = new BhfBlueBehaviorArgs() };
                clone.Red = new BhfRedBehaviorReference { BehaviorId = "none", Args = new BhfRedBehaviorArgs() };
                break;
        }

        return clone;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfResolvedSetupStep CreateResolvedStep(BhfSetupStepDefinition source, BhfDebugLaunchMode mode)
    {
        BhfMovementBehaviorReference movement = EnsureMovementReference(source);
        BhfBlueBehaviorReference blue = EnsureBlueReference(source);
        BhfRedBehaviorReference red = EnsureRedReference(source);
        BhfWaveBehaviorReference wave = this.CloneWaveReference(this.GetSessionDifficultyDefinition().Wave);
        if (mode == BhfDebugLaunchMode.RedOrb || mode == BhfDebugLaunchMode.BlueOrb || mode == BhfDebugLaunchMode.Movement)
            wave = new BhfWaveBehaviorReference { BehaviorId = "none", Args = new BhfWaveBehaviorArgs() };

        return new BhfResolvedSetupStep
        {
            DurationSec = source.DurationSec,
            Bpm = source.Bpm,
            BeatDivision = source.BeatDivision,
            MusicTrack = source.MusicTrack,
            MusicAsset = source.MusicAsset,
            Movement = new BhfMovementBehaviorReference
            {
                BehaviorId = movement.BehaviorId,
                Args = new BhfMovementBehaviorArgs
                {
                    Speed = movement.Args.Speed,
                    BehaviorSpeed = movement.Args.BehaviorSpeed,
                }
            },
            Blue = new BhfBlueBehaviorReference
            {
                BehaviorId = blue.BehaviorId,
                Args = new BhfBlueBehaviorArgs
                {
                    BehaviorSpeed = blue.Args.BehaviorSpeed,
                    BeatCount = blue.Args.BeatCount,
                }
            },
            Red = new BhfRedBehaviorReference
            {
                BehaviorId = red.BehaviorId,
                Args = new BhfRedBehaviorArgs
                {
                    Density = red.Args.Density,
                    OrbSpeed = red.Args.OrbSpeed,
                    BehaviorSpeed = red.Args.BehaviorSpeed,
                    Aim = red.Args.Aim,
                    Direction = red.Args.Direction,
                    Rate = red.Args.Rate,
                    HomingEnabled = red.Args.HomingEnabled,
                    HomingStrength = red.Args.HomingStrength,
                    HomingDuration = red.Args.HomingDuration,
                    HomingIgnoreRadius = red.Args.HomingIgnoreRadius,
                    HomingSpeedControl = red.Args.HomingSpeedControl,
                }
            },
            Wave = new BhfWaveBehaviorReference
            {
                BehaviorId = wave.BehaviorId,
                Args = new BhfWaveBehaviorArgs
                {
                    Speed = wave.Args.Speed,
                    BehaviorSpeed = wave.Args.BehaviorSpeed,
                    MaxActiveCount = wave.Args.MaxActiveCount,
                }
            }
        };
    }

    // ----------------------------
    // 初期値を現在の状態へ反映する。
    // ----------------------------
    private void ApplyInitialValues(BhfResolvedEncounterConfiguration resolved, BhfResolvedSetupStep step, EncounterSnapshot snapshot)
    {
        resolved.InitialMovementBehaviorId = step.Movement.BehaviorId;
        resolved.InitialBlueBehaviorId = step.Blue.BehaviorId;
        resolved.InitialBlueArgs = new BhfBlueBehaviorArgs { BehaviorSpeed = step.Blue.Args.BehaviorSpeed, BeatCount = step.Blue.Args.BeatCount };
        resolved.InitialRedBehaviorId = step.Red.BehaviorId;
        resolved.InitialWaveBehaviorId = step.Wave.BehaviorId;
        resolved.InitialFishMoveSpeedPxPerSecond = step.Movement.Args.Speed ?? (170f + (snapshot.FishDifficulty * 2.1f));
        BhfBlueBehaviorResolverRegistry.Resolve(step.Blue.BehaviorId).ApplyInitial(resolved, step.Blue.Args);

        resolved.InitialRedArgs = new BhfRedBehaviorArgs
        {
            Density = step.Red.Args.Density,
            OrbSpeed = step.Red.Args.OrbSpeed,
            BehaviorSpeed = step.Red.Args.BehaviorSpeed,
            Aim = step.Red.Args.Aim,
            Direction = step.Red.Args.Direction,
            Rate = step.Red.Args.Rate,
            HomingEnabled = step.Red.Args.HomingEnabled,
            HomingStrength = step.Red.Args.HomingStrength,
            HomingDuration = step.Red.Args.HomingDuration,
            HomingIgnoreRadius = step.Red.Args.HomingIgnoreRadius,
            HomingSpeedControl = step.Red.Args.HomingSpeedControl,
        };
        BhfRedBehaviorResolverRegistry.Resolve(step.Red.BehaviorId).ApplyInitial(resolved, step.Red.Args);
        BhfWaveBehaviorResolverRegistry.Resolve(step.Wave.BehaviorId).ApplyInitial(resolved, step.Wave.Args);
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfDebugSessionOptions CreateDebugOptions(BhfDebugLaunchMode? launchModeOverride = null)
    {
        BhfDebugLaunchMode mode = launchModeOverride ?? (BhfDebugLaunchMode)this.modeIndex;
        bool preview = mode != BhfDebugLaunchMode.DemoPlay;
        return new BhfDebugSessionOptions
        {
            IsEnabled = true,
            LaunchMode = mode,
            PreventCompletion = preview,
            DisableScoreChanges = preview,
            DisableWaveSpawning = mode == BhfDebugLaunchMode.RedOrb || mode == BhfDebugLaunchMode.BlueOrb || mode == BhfDebugLaunchMode.Movement,
            SessionLabel = this.modeLabels[(int)mode],
            LauncherModeIndex = this.modeIndex,
            LauncherSelectedRow = this.selectedRow,
            LauncherFishIndex = this.fishIndex,
            LauncherMovementIndex = 0,
            LauncherBlueOrbIndex = 0,
            LauncherRedOrbIndex = 0,
            LauncherWaveIndex = 0,
            LauncherPreventFinish = this.preventFinish,
            DebugRodOptionId = this.GetSelectedDebugRodOptionId(),
            DebugBaitQualifiedItemId = this.GetSelectedDebugBaitQualifiedItemId(),
            DebugTackle1QualifiedItemId = this.GetSelectedDebugTackle1QualifiedItemId(),
            DebugTackle2QualifiedItemId = this.GetSelectedDebugTackle2QualifiedItemId(),
            EditorState = this.CreateEditorState(),
        };
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfDebugSetupEditorState CreateEditorState()
    {
        BhfDebugSetupEditorState state = new()
        {
            LoadedSetupFileName = this.loadedSetupFileName,
            TargetFileName = this.targetFileName,
            SelectedSetupFileIndex = this.setupFileIndex,
            SelectedStepIndex = this.currentStepIndex,
            SelectedTabIndex = this.editorTabIndex,
            SelectedDemoDifficultyBand = this.SelectedDemoFishDifficulty,
            SelectedDemoDifficultyModeIndex = this.demoDifficultyModeIndex,
            SelectedBarrierDifficultyModeIndex = this.barrierDifficultyModeIndex,
            DemoTreasureEnabled = this.demoTreasureEnabled,
            SelectedDifficultySetupSlotIndex = this.difficultySetupSlotIndex,
            SelectedFishSetupSlotIndex = this.fishSetupSlotIndex,
            SelectedBehaviorSpecialTriggerIndex = this.behaviorSpecialTriggerIndex,
            SelectedFishSpecialTriggerIndex = this.fishSpecialTriggerIndex,
            SelectedBehaviorId = this.selectedBehaviorId,
            DemoMusicTrack = this.demoMusicTrack,
            DemoMusicAsset = this.demoMusicAsset,
            DemoBpm = this.demoBpm,
            DebugRodOptionId = this.GetSelectedDebugRodOptionId(),
            DebugBaitQualifiedItemId = this.GetSelectedDebugBaitQualifiedItemId(),
            DebugTackle1QualifiedItemId = this.GetSelectedDebugTackle1QualifiedItemId(),
            DebugTackle2QualifiedItemId = this.GetSelectedDebugTackle2QualifiedItemId(),
        };

        foreach ((string modeId, List<BhfSetupStepDefinition> steps) in this.draftStepsByDifficulty)
            state.StepsByDifficulty[modeId] = BhfDebugSetupEditorState.CloneSteps(steps);

        foreach ((string id, BhfBehaviorDefinition definition) in this.draftBehaviorDefinitionsById)
            state.BehaviorDefinitionsById[id] = BhfDebugSetupEditorState.CloneBehaviorDefinition(definition);

        foreach ((string key, BhfFishProfileDefinition definition) in this.draftFishProfilesByKey)
            state.FishProfilesByKey[key] = BhfDebugSetupEditorState.CloneFishProfileDefinition(definition);

        foreach ((string modeId, BhfModDifficultyDefinition definition) in this.draftDifficultyDefinitionsById)
            state.DifficultyDefinitionsById[modeId] = BhfDebugSetupEditorState.CloneModDifficultyDefinition(definition, modeId);

        return state;
    }

    // ----------------------------
    // デバッグ魚プレビュー情報の解決を試み、成功した時だけ返す。
    // ----------------------------
    private static DebugFishPreviewInfo? TryResolveDebugFishPreviewInfo(string fishId)
    {
        Dictionary<string, string> fishDataById = DataLoader.Fish(Game1.content);
        if (!fishDataById.TryGetValue(fishId, out string? rawData) || string.IsNullOrWhiteSpace(rawData))
            return null;

        string[] fields = rawData.Split('/');
        int baseDifficulty = TryParseFishField(fields, 1, 50);
        string behaviorId = GetFishBehaviorIdFromRawData(fields);
        int motionType = behaviorId switch
        {
            "dart" => 1,
            "smooth" => 2,
            "sinker" => 3,
            "floater" => 4,
            _ => 0,
        };

        string qualifiedItemId = ItemRegistry.ManuallyQualifyItemId(fishId, ItemRegistry.type_object);
        ParsedItemData? itemData = ItemRegistry.GetData(qualifiedItemId);
        string displayName = itemData?.DisplayName ?? fishId;
        ResolvedTextureSprite? sprite = null;
        if (itemData is not null)
        {
            Rectangle sourceRect = itemData.GetSourceRect();
            sprite = new ResolvedTextureSprite(itemData.GetTexture(), sourceRect, new Vector2(sourceRect.Width / 2f, sourceRect.Height / 2f), displayName);
        }

        (bool isVanillaSource, string? sourceModName) = ResolveFishSourceInfo(fishId, itemData);

        return new DebugFishPreviewInfo
        {
            FishId = fishId,
            QualifiedItemId = qualifiedItemId,
            DisplayName = displayName,
            BaseDifficulty = baseDifficulty,
            MotionType = motionType,
            BehaviorId = behaviorId,
            MinFishSize = TryParseFishField(fields, 3, 1),
            MaxFishSize = TryParseFishField(fields, 4, 24),
            ItemData = itemData,
            Sprite = sprite,
            IsVanillaSource = isVanillaSource,
            SourceModName = sourceModName,
        };
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static DebugFishPreviewInfo CreateFallbackDebugFishPreviewInfo(string fishId, string behaviorId)
    {
        string qualifiedItemId = ItemRegistry.ManuallyQualifyItemId(fishId, ItemRegistry.type_object);
        ParsedItemData? itemData = ItemRegistry.GetData(qualifiedItemId);
        string displayName = itemData?.DisplayName ?? fishId;
        ResolvedTextureSprite? sprite = null;
        if (itemData is not null)
        {
            Rectangle sourceRect = itemData.GetSourceRect();
            sprite = new ResolvedTextureSprite(itemData.GetTexture(), sourceRect, new Vector2(sourceRect.Width / 2f, sourceRect.Height / 2f), displayName);
        }

        (bool isVanillaSource, string? sourceModName) = ResolveFishSourceInfo(fishId, itemData);

        return new DebugFishPreviewInfo
        {
            FishId = fishId,
            QualifiedItemId = qualifiedItemId,
            DisplayName = displayName,
            BaseDifficulty = 50,
            MotionType = behaviorId.ToLowerInvariant() switch
            {
                "dart" => 1,
                "smooth" => 2,
                "sinker" => 3,
                "floater" => 4,
                _ => 0,
            },
            BehaviorId = string.IsNullOrWhiteSpace(behaviorId) ? "mixed" : behaviorId,
            MinFishSize = 1,
            MaxFishSize = 24,
            ItemData = itemData,
            Sprite = sprite,
            IsVanillaSource = isVanillaSource,
            SourceModName = sourceModName,
        };
    }

    // ----------------------------
    // 魚項目の解析を試み、成功した時だけ返す。
    // ----------------------------
    private static int TryParseFishField(string[] fields, int index, int fallback)
    {
        if (index < 0 || index >= fields.Length)
            return fallback;

        return int.TryParse(fields[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : fallback;
    }

    // ----------------------------
    // 生データから魚挙動IDを取得する。
    // ----------------------------
    private static string GetFishBehaviorIdFromRawData(string[] fields)
    {
        if (fields.Length <= 2)
            return "mixed";

        return fields[2].Trim().ToLowerInvariant() switch
        {
            "dart" => "dart",
            "smooth" => "smooth",
            "floater" => "floater",
            "sinker" => "sinker",
            _ => "mixed",
        };
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private static (bool IsVanillaSource, string? SourceModName) ResolveFishSourceInfo(string fishId, ParsedItemData? itemData)
    {
        string textureName = itemData?.TextureName ?? string.Empty;
        string? resolvedModName = TryResolveFishSourceModName(fishId, textureName);
        if (!string.IsNullOrWhiteSpace(resolvedModName))
            return (false, resolvedModName);

        if (IsLikelyVanillaFishId(fishId))
            return (true, null);

        if (IsLikelyVanillaFishTexture(textureName))
            return (true, null);

        string? fallbackModName = TryInferModNameFromFishId(fishId) ?? TryInferModNameFromTexture(textureName);
        if (!string.IsNullOrWhiteSpace(fallbackModName))
            return (false, fallbackModName);

        return (false, null);
    }

    // ----------------------------
    // バニラ魚IDらしいかを判定する。
    // ----------------------------
    private static bool IsLikelyVanillaFishId(string fishId)
    {
        return int.TryParse(fishId, NumberStyles.Integer, CultureInfo.InvariantCulture, out _)
            || VanillaStringFishIds.Contains(fishId);
    }

    // ----------------------------
    // らしいバニラ魚テクスチャかどうかを判定する。
    // ----------------------------
    private static bool IsLikelyVanillaFishTexture(string? textureName)
    {
        if (string.IsNullOrWhiteSpace(textureName))
            return true;

        return textureName.Equals("Maps\\springobjects", StringComparison.OrdinalIgnoreCase)
            || textureName.Equals("Maps/springobjects", StringComparison.OrdinalIgnoreCase);
    }

    // ----------------------------
    // 魚の参照元 MOD 名の解決を試み、成功した時だけ返す。
    // ----------------------------
    private static string? TryResolveFishSourceModName(string fishId, string? textureName)
    {
        IModRegistry? modRegistry = ModEntry.Instance?.Helper?.ModRegistry;
        if (modRegistry is null)
            return null;

        string normalizedTexture = (textureName ?? string.Empty).Replace('\\', '/');
        foreach (IModInfo mod in modRegistry.GetAll())
        {
            string uniqueId = mod.Manifest.UniqueID;
            if (string.IsNullOrWhiteSpace(uniqueId))
                continue;

            if (!string.IsNullOrWhiteSpace(normalizedTexture)
                && (normalizedTexture.StartsWith($"Mods/{uniqueId}/", StringComparison.OrdinalIgnoreCase)
                    || normalizedTexture.Contains(uniqueId, StringComparison.OrdinalIgnoreCase)))
            {
                return mod.Manifest.Name;
            }

            if (fishId.StartsWith(uniqueId + "_", StringComparison.OrdinalIgnoreCase)
                || fishId.StartsWith(uniqueId + ".", StringComparison.OrdinalIgnoreCase)
                || fishId.StartsWith(uniqueId + "/", StringComparison.OrdinalIgnoreCase)
                || fishId.Equals(uniqueId, StringComparison.OrdinalIgnoreCase))
            {
                return mod.Manifest.Name;
            }
        }

        return null;
    }

    // ----------------------------
    // 魚IDから参照元 MOD 名の推定を試み、成功した時だけ返す。
    // ----------------------------
    private static string? TryInferModNameFromFishId(string fishId)
    {
        if (string.IsNullOrWhiteSpace(fishId) || IsLikelyVanillaFishId(fishId))
            return null;

        string[] separators = new[] { "__", "_", ".", "/" };
        foreach (string separator in separators)
        {
            int index = fishId.IndexOf(separator, StringComparison.Ordinal);
            if (index > 0)
                return fishId[..index];
        }

        return null;
    }

    // ----------------------------
    // テクスチャから参照元 MOD 名の推定を試み、成功した時だけ返す。
    // ----------------------------
    private static string? TryInferModNameFromTexture(string? textureName)
    {
        if (string.IsNullOrWhiteSpace(textureName))
            return null;

        string normalized = textureName.Replace('\\', '/');
        if (normalized.StartsWith("Mods/", StringComparison.OrdinalIgnoreCase))
        {
            string remainder = normalized[5..];
            int slashIndex = remainder.IndexOf('/');
            return slashIndex > 0 ? remainder[..slashIndex] : remainder;
        }

        if (IsLikelyVanillaFishTexture(normalized))
            return null;

        int rootSeparator = normalized.IndexOf('/');
        return rootSeparator > 0 ? normalized[..rootSeparator] : normalized;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static EncounterSnapshot CreateDebugSnapshot(string fishId, int fishDifficulty, string behaviorId, bool hasTreasure, string? baitQualifiedItemId, IReadOnlyList<string> tackleQualifiedItemIds)
    {
        DebugFishPreviewInfo info = TryResolveDebugFishPreviewInfo(fishId) ?? CreateFallbackDebugFishPreviewInfo(fishId, behaviorId);
        int resolvedDifficulty = Math.Clamp(fishDifficulty, 0, 120);
        bool hasChallengeBait = BhfEquipmentCatalog.MatchesObjectToken(baitQualifiedItemId, "ChallengeBait");

        return new EncounterSnapshot(
            fishId,
            8,
            0,
            resolvedDifficulty,
            hasTreasure,
            false,
            false,
            false,
            null,
            false,
            false,
            false,
            info.MotionType,
            info.MinFishSize,
            info.MaxFishSize,
            1f,
            hasChallengeBait ? 3 : 0,
            baitQualifiedItemId,
            tackleQualifiedItemIds);
    }

    // ----------------------------
    // 現在のを取得する。
    // ----------------------------
    private BhfModDifficultyDefinition GetCurrentDifficultyDraft()
    {
        string modeId = this.GetSelectedBarrierDifficultyModeId();
        if (!this.draftDifficultyDefinitionsById.TryGetValue(modeId, out BhfModDifficultyDefinition? definition))
        {
            definition = new BhfModDifficultyDefinition { Id = modeId };
            this.draftDifficultyDefinitionsById[modeId] = definition;
        }

        definition.Id = BhfDifficultyModeIds.Normalize(definition.Id);
        definition.Wave ??= new BhfWaveBehaviorReference { BehaviorId = "none", Args = new BhfWaveBehaviorArgs() };
        definition.Wave.Args ??= new BhfWaveBehaviorArgs();
        return definition;
    }

    // ----------------------------
    // 現在の難易度参照設定を取得する。
    // ----------------------------
    private BhfWaveBehaviorReference GetCurrentDifficultyWaveReference()
    {
        BhfModDifficultyDefinition definition = this.GetCurrentDifficultyDraft();
        definition.Wave ??= new BhfWaveBehaviorReference { BehaviorId = "none", Args = new BhfWaveBehaviorArgs() };
        definition.Wave.Args ??= new BhfWaveBehaviorArgs();
        return definition.Wave;
    }

    // ----------------------------
    // 選択中のバリア難易度モード IDを取得する。
    // ----------------------------
    private string GetSelectedBarrierDifficultyModeId()
    {
        return BhfDifficultyModeIds.Ordered[ClampIndex(this.barrierDifficultyModeIndex, BhfDifficultyModeIds.Ordered.Length)];
    }

    // ----------------------------
    // バリア難易度モード表示文言を取得する。
    // ----------------------------
    private string GetBarrierDifficultyModeLabel()
    {
        return this.T($"config.difficulty_mode.value.{this.GetSelectedBarrierDifficultyModeId()}");
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeBarrierDifficultyMode(int direction)
    {
        this.barrierDifficultyModeIndex = Wrap(this.barrierDifficultyModeIndex + direction, BhfDifficultyModeIds.Ordered.Length);
    }

    // ----------------------------
    // バリア持続時間ms表示を取得する。
    // ----------------------------
    private string GetBarrierDurationMsDisplay()
    {
        return System.Math.Max(0, this.GetCurrentDifficultyDraft().BarrierDurationMs ?? 0).ToString(CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // バリアクールダウンms表示を取得する。
    // ----------------------------
    private string GetBarrierCooldownMsDisplay()
    {
        return System.Math.Max(0, this.GetCurrentDifficultyDraft().BarrierCooldownMs ?? 0).ToString(CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeBarrierDurationMs(int direction)
    {
        BhfModDifficultyDefinition definition = this.GetCurrentDifficultyDraft();
        int current = System.Math.Max(0, definition.BarrierDurationMs ?? 0);
        definition.BarrierDurationMs = System.Math.Clamp(current + (direction * 50), 0, 60000);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeBarrierCooldownMs(int direction)
    {
        BhfModDifficultyDefinition definition = this.GetCurrentDifficultyDraft();
        int current = System.Math.Max(0, definition.BarrierCooldownMs ?? 0);
        definition.BarrierCooldownMs = System.Math.Clamp(current + (direction * 100), 0, 60000);
    }

    // ----------------------------
    // 難易度セットアップ枠表示を取得する。
    // ----------------------------
    private string GetDifficultySetupSlotDisplay()
    {
        return (this.difficultySetupSlotIndex + 1).ToString(CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // 現在の挙動セットアップ表示を取得する。
    // ----------------------------
    private string GetCurrentBehaviorSetupDisplay()
    {
        return this.GetSetupDisplay(this.GetSetupIdAtSlot(this.GetCurrentBehaviorDraft().SetupIds, this.difficultySetupSlotIndex));
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentBehaviorSetup(int direction)
    {
        this.ChangeSetupSlot(this.GetCurrentBehaviorDraft().SetupIds, this.difficultySetupSlotIndex, direction);
    }

    // ----------------------------
    // 現在の難易度セットアップ表示を取得する。
    // ----------------------------
    private string GetCurrentDifficultySetupDisplay()
    {
        return this.GetSetupDisplay(this.GetSetupIdAtSlot(this.GetCurrentDifficultyDraft().SetupIds, this.difficultySetupSlotIndex));
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentDifficultySetup(int direction)
    {
        this.ChangeSetupSlot(this.GetCurrentDifficultyDraft().SetupIds, this.difficultySetupSlotIndex, direction);
    }

    // ----------------------------
    // 魚セットアップスロット表示を取得する。
    // ----------------------------
    private string GetFishSetupSlotDisplay()
    {
        return (this.fishSetupSlotIndex + 1).ToString(CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // 現在魚セットアップ表示を取得する。
    // ----------------------------
    private string GetCurrentFishSetupDisplay()
    {
        return this.GetSetupDisplay(this.GetSetupIdAtSlot(this.GetCurrentFishProfileDraft().SetupIds, this.fishSetupSlotIndex));
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentFishSetup(int direction)
    {
        this.ChangeSetupSlot(this.GetCurrentFishProfileDraft().SetupIds, this.fishSetupSlotIndex, direction);
    }

    // ----------------------------
    // 挙動特殊枠表示を取得する。
    // ----------------------------
    private string GetBehaviorSpecialSlotDisplay()
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetBehaviorSpecialTriggers();
        if (triggers.Count == 0)
            return this.T("debug.launcher.value.none");

        this.behaviorSpecialTriggerIndex = ClampIndex(this.behaviorSpecialTriggerIndex, triggers.Count);
        return string.Format(this.T("debug.launcher.value.page"), this.behaviorSpecialTriggerIndex + 1, triggers.Count);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeBehaviorSpecialSlot(int direction)
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetBehaviorSpecialTriggers();
        if (triggers.Count == 0)
            return;

        this.behaviorSpecialTriggerIndex = Wrap(this.behaviorSpecialTriggerIndex + direction, triggers.Count);
    }

    // ----------------------------
    // 挙動特殊見出し表示文言を取得する。
    // ----------------------------
    private string GetBehaviorSpecialSectionLabel()
    {
        return string.Format("{0} {1}", this.T("debug.launcher.row.behavior_special_slot"), this.GetBehaviorSpecialSlotDisplay());
    }

    // ----------------------------
    // 現在の挙動特殊セットアップ表示を取得する。
    // ----------------------------
    private string GetCurrentBehaviorSpecialSetupDisplay()
    {
        BhfSpecialTriggerDefinition? trigger = this.TryGetCurrentBehaviorSpecialTrigger();
        return this.GetSetupDisplay(this.GetSetupIdAtSlot(trigger?.SetupIds, 0));
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentBehaviorSpecialSetup(int direction)
    {
        BhfSpecialTriggerDefinition trigger = this.EnsureCurrentBehaviorSpecialTrigger();
        this.ChangeSetupSlot(trigger.SetupIds, 0, direction);
    }

    // ----------------------------
    // 現在の挙動特殊モード表示を取得する。
    // ----------------------------
    private string GetCurrentBehaviorSpecialModeDisplay()
    {
        BhfSpecialTriggerDefinition? trigger = this.TryGetCurrentBehaviorSpecialTrigger();
        return string.Equals(trigger?.RunMode, "loop", StringComparison.OrdinalIgnoreCase)
            ? this.T("debug.launcher.value.loop")
            : this.T("debug.launcher.value.once");
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentBehaviorSpecialMode(int direction)
    {
        _ = direction;
        BhfSpecialTriggerDefinition trigger = this.EnsureCurrentBehaviorSpecialTrigger();
        trigger.RunMode = string.Equals(trigger.RunMode, "loop", StringComparison.OrdinalIgnoreCase) ? "once" : "loop";
    }

    // ----------------------------
    // 現在の挙動特殊条件表示を取得する。
    // ----------------------------
    private string GetCurrentBehaviorSpecialConditionDisplay()
    {
        BhfSpecialTriggerDefinition? trigger = this.TryGetCurrentBehaviorSpecialTrigger();
        if (trigger is null)
            return this.T("debug.launcher.value.none");

        BhfSpecialConditionDefinition condition = this.GetSpecialConditionDraft(trigger);
        return condition.RemainingPointsLte.HasValue
            ? condition.RemainingPointsLte.Value.ToString(CultureInfo.InvariantCulture)
            : this.T("debug.launcher.value.none");
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentBehaviorSpecialCondition(int direction)
    {
        BhfSpecialTriggerDefinition trigger = this.EnsureCurrentBehaviorSpecialTrigger();
        this.ChangeSpecialConditionValue(this.GetSpecialConditionDraft(trigger), direction);
    }

    // ----------------------------
    // 対象の一覧へ項目を追加する。
    // ----------------------------
    private void AddBehaviorSpecialTrigger()
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetBehaviorSpecialTriggers();
        triggers.Add(this.CreateNewSpecialTrigger(triggers.Count));
        this.behaviorSpecialTriggerIndex = triggers.Count - 1;
        Game1.playSound("smallSelect");
    }

    // ----------------------------
    // 対象の一覧から項目を取り除く。
    // ----------------------------
    private void RemoveBehaviorSpecialTrigger()
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetBehaviorSpecialTriggers();
        if (triggers.Count == 0)
        {
            Game1.playSound("cancel");
            return;
        }

        this.behaviorSpecialTriggerIndex = ClampIndex(this.behaviorSpecialTriggerIndex, triggers.Count);
        triggers.RemoveAt(this.behaviorSpecialTriggerIndex);
        if (triggers.Count > 0)
            this.behaviorSpecialTriggerIndex = System.Math.Min(this.behaviorSpecialTriggerIndex, triggers.Count - 1);
        else
            this.behaviorSpecialTriggerIndex = 0;

        Game1.playSound("trashcan");
    }

    // ----------------------------
    // 魚特殊枠表示を取得する。
    // ----------------------------
    private string GetFishSpecialSlotDisplay()
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetFishSpecialTriggers();
        if (triggers.Count == 0)
            return this.T("debug.launcher.value.none");

        this.fishSpecialTriggerIndex = ClampIndex(this.fishSpecialTriggerIndex, triggers.Count);
        return string.Format(this.T("debug.launcher.value.page"), this.fishSpecialTriggerIndex + 1, triggers.Count);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeFishSpecialSlot(int direction)
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetFishSpecialTriggers();
        if (triggers.Count == 0)
            return;

        this.fishSpecialTriggerIndex = Wrap(this.fishSpecialTriggerIndex + direction, triggers.Count);
    }

    // ----------------------------
    // 魚特殊見出し表示文言を取得する。
    // ----------------------------
    private string GetFishSpecialSectionLabel()
    {
        return string.Format("{0} {1}", this.T("debug.launcher.row.fish_special_slot"), this.GetFishSpecialSlotDisplay());
    }

    // ----------------------------
    // 現在の魚特殊セットアップ表示を取得する。
    // ----------------------------
    private string GetCurrentFishSpecialSetupDisplay()
    {
        BhfSpecialTriggerDefinition? trigger = this.TryGetCurrentFishSpecialTrigger();
        return this.GetSetupDisplay(this.GetSetupIdAtSlot(trigger?.SetupIds, 0));
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentFishSpecialSetup(int direction)
    {
        BhfSpecialTriggerDefinition trigger = this.EnsureCurrentFishSpecialTrigger();
        this.ChangeSetupSlot(trigger.SetupIds, 0, direction);
    }

    // ----------------------------
    // 現在の魚特殊モード表示を取得する。
    // ----------------------------
    private string GetCurrentFishSpecialModeDisplay()
    {
        BhfSpecialTriggerDefinition? trigger = this.TryGetCurrentFishSpecialTrigger();
        return string.Equals(trigger?.RunMode, "loop", StringComparison.OrdinalIgnoreCase)
            ? this.T("debug.launcher.value.loop")
            : this.T("debug.launcher.value.once");
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentFishSpecialMode(int direction)
    {
        _ = direction;
        BhfSpecialTriggerDefinition trigger = this.EnsureCurrentFishSpecialTrigger();
        trigger.RunMode = string.Equals(trigger.RunMode, "loop", StringComparison.OrdinalIgnoreCase) ? "once" : "loop";
    }

    // ----------------------------
    // 現在の魚特殊条件表示を取得する。
    // ----------------------------
    private string GetCurrentFishSpecialConditionDisplay()
    {
        BhfSpecialTriggerDefinition? trigger = this.TryGetCurrentFishSpecialTrigger();
        if (trigger is null)
            return this.T("debug.launcher.value.none");

        BhfSpecialConditionDefinition condition = this.GetSpecialConditionDraft(trigger);
        return condition.RemainingPointsLte.HasValue
            ? condition.RemainingPointsLte.Value.ToString(CultureInfo.InvariantCulture)
            : this.T("debug.launcher.value.none");
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentFishSpecialCondition(int direction)
    {
        BhfSpecialTriggerDefinition trigger = this.EnsureCurrentFishSpecialTrigger();
        this.ChangeSpecialConditionValue(this.GetSpecialConditionDraft(trigger), direction);
    }

    // ----------------------------
    // 対象の一覧へ項目を追加する。
    // ----------------------------
    private void AddFishSpecialTrigger()
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetFishSpecialTriggers();
        triggers.Add(this.CreateNewSpecialTrigger(triggers.Count));
        this.fishSpecialTriggerIndex = triggers.Count - 1;
        Game1.playSound("smallSelect");
    }

    // ----------------------------
    // 対象の一覧から項目を取り除く。
    // ----------------------------
    private void RemoveFishSpecialTrigger()
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetFishSpecialTriggers();
        if (triggers.Count == 0)
        {
            Game1.playSound("cancel");
            return;
        }

        this.fishSpecialTriggerIndex = ClampIndex(this.fishSpecialTriggerIndex, triggers.Count);
        triggers.RemoveAt(this.fishSpecialTriggerIndex);
        if (triggers.Count > 0)
            this.fishSpecialTriggerIndex = System.Math.Min(this.fishSpecialTriggerIndex, triggers.Count - 1);
        else
            this.fishSpecialTriggerIndex = 0;

        Game1.playSound("trashcan");
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeSpecialConditionValue(BhfSpecialConditionDefinition condition, int direction)
    {
        int? currentValue = condition.RemainingPointsLte;
        if (!currentValue.HasValue)
        {
            if (direction > 0)
                condition.RemainingPointsLte = 5;
            return;
        }

        int next = currentValue.Value + (direction * 5);
        if (next < 0)
        {
            condition.RemainingPointsLte = null;
            return;
        }

        condition.RemainingPointsLte = System.Math.Clamp(next, 0, 999);
    }

    // ----------------------------
    // 挙動特殊発動条件一覧を取得する。
    // ----------------------------
    private List<BhfSpecialTriggerDefinition> GetBehaviorSpecialTriggers()
    {
        BhfBehaviorDefinition behavior = this.GetCurrentBehaviorDraft();
        behavior.SpecialTriggers ??= new List<BhfSpecialTriggerDefinition>();
        return behavior.SpecialTriggers;
    }

    // ----------------------------
    // 魚特殊発動条件一覧を取得する。
    // ----------------------------
    private List<BhfSpecialTriggerDefinition> GetFishSpecialTriggers()
    {
        BhfFishProfileDefinition fish = this.GetCurrentFishProfileDraft();
        fish.SpecialTriggers ??= new List<BhfSpecialTriggerDefinition>();
        return fish.SpecialTriggers;
    }

    // ----------------------------
    // 現在の挙動特殊発動条件の取得を試み、成功した時だけ返す。
    // ----------------------------
    private BhfSpecialTriggerDefinition? TryGetCurrentBehaviorSpecialTrigger()
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetBehaviorSpecialTriggers();
        if (triggers.Count == 0)
            return null;

        this.behaviorSpecialTriggerIndex = ClampIndex(this.behaviorSpecialTriggerIndex, triggers.Count);
        return this.PrepareSpecialTrigger(triggers[this.behaviorSpecialTriggerIndex], this.behaviorSpecialTriggerIndex);
    }

    // ----------------------------
    // 現在の挙動特殊発動条件が使える状態になるよう準備する。
    // ----------------------------
    private BhfSpecialTriggerDefinition EnsureCurrentBehaviorSpecialTrigger()
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetBehaviorSpecialTriggers();
        if (triggers.Count == 0)
        {
            triggers.Add(this.CreateNewSpecialTrigger(0));
            this.behaviorSpecialTriggerIndex = 0;
        }

        this.behaviorSpecialTriggerIndex = ClampIndex(this.behaviorSpecialTriggerIndex, triggers.Count);
        return this.PrepareSpecialTrigger(triggers[this.behaviorSpecialTriggerIndex], this.behaviorSpecialTriggerIndex);
    }

    // ----------------------------
    // 現在の魚特殊発動条件の取得を試み、成功した時だけ返す。
    // ----------------------------
    private BhfSpecialTriggerDefinition? TryGetCurrentFishSpecialTrigger()
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetFishSpecialTriggers();
        if (triggers.Count == 0)
            return null;

        this.fishSpecialTriggerIndex = ClampIndex(this.fishSpecialTriggerIndex, triggers.Count);
        return this.PrepareSpecialTrigger(triggers[this.fishSpecialTriggerIndex], this.fishSpecialTriggerIndex);
    }

    // ----------------------------
    // 現在の魚特殊発動条件が使える状態になるよう準備する。
    // ----------------------------
    private BhfSpecialTriggerDefinition EnsureCurrentFishSpecialTrigger()
    {
        List<BhfSpecialTriggerDefinition> triggers = this.GetFishSpecialTriggers();
        if (triggers.Count == 0)
        {
            triggers.Add(this.CreateNewSpecialTrigger(0));
            this.fishSpecialTriggerIndex = 0;
        }

        this.fishSpecialTriggerIndex = ClampIndex(this.fishSpecialTriggerIndex, triggers.Count);
        return this.PrepareSpecialTrigger(triggers[this.fishSpecialTriggerIndex], this.fishSpecialTriggerIndex);
    }

    // ----------------------------
    // 準備特殊発動条件を行う。
    // ----------------------------
    private BhfSpecialTriggerDefinition PrepareSpecialTrigger(BhfSpecialTriggerDefinition trigger, int specialIndex)
    {
        trigger.Id = string.IsNullOrWhiteSpace(trigger.Id) ? $"special_{specialIndex + 1}" : trigger.Id;
        trigger.RunMode = string.Equals(trigger.RunMode, "loop", StringComparison.OrdinalIgnoreCase) ? "loop" : "once";
        trigger.SetupIds ??= new List<string>();
        trigger.Conditions ??= new List<BhfSpecialConditionDefinition>();
        if (trigger.Conditions.Count == 0)
            trigger.Conditions.Add(new BhfSpecialConditionDefinition());
        else if (trigger.Conditions.Count > 1)
            trigger.Conditions = trigger.Conditions.Take(1).ToList();

        return trigger;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfSpecialTriggerDefinition CreateNewSpecialTrigger(int specialIndex)
    {
        return new BhfSpecialTriggerDefinition
        {
            Id = $"special_{specialIndex + 1}",
            RunMode = "once",
            Conditions = new List<BhfSpecialConditionDefinition>(),
            SetupIds = new List<string>(),
        };
    }

    // ----------------------------
    // 特殊条件ドラフトを取得する。
    // ----------------------------
    private BhfSpecialConditionDefinition GetSpecialConditionDraft(BhfSpecialTriggerDefinition trigger)
    {
        trigger = this.PrepareSpecialTrigger(trigger, 0);
        return trigger.Conditions[0];
    }

    // ----------------------------
    // セットアップ表示を取得する。
    // ----------------------------
    private string GetSetupDisplay(string? setupId)
    {
        if (string.IsNullOrWhiteSpace(setupId))
            return this.T("debug.launcher.value.none");

        return setupId!;
    }

    // ----------------------------
    // セットアップIDの枠を取得する。
    // ----------------------------
    private string? GetSetupIdAtSlot(List<string>? setupIds, int slotIndex)
    {
        if (setupIds is null || slotIndex < 0 || slotIndex >= setupIds.Count)
            return null;

        return string.IsNullOrWhiteSpace(setupIds[slotIndex]) ? null : setupIds[slotIndex];
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeSetupSlot(List<string>? setupIds, int slotIndex, int direction)
    {
        if (setupIds is null || slotIndex < 0)
            return;

        while (setupIds.Count <= slotIndex)
            setupIds.Add(string.Empty);

        List<string> options = new() { string.Empty };
        foreach (string setupId in this.GetSelectableSetupIds())
            options.Add(setupId);

        string currentValue = setupIds[slotIndex] ?? string.Empty;
        int currentIndex = options.FindIndex(id => string.Equals(id, currentValue, StringComparison.OrdinalIgnoreCase));
        if (currentIndex < 0)
            currentIndex = 0;

        setupIds[slotIndex] = options[Wrap(currentIndex + direction, options.Count)];
    }

    // ----------------------------
    // SelectableセットアップID一覧を取得する。
    // ----------------------------
    private List<string> GetSelectableSetupIds()
    {
        IEnumerable<string> sourceIds = this.mod.ContentDatabase?.SetupsById.Keys ?? Enumerable.Empty<string>();
        return sourceIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    // ----------------------------
    // セットアップ ID 一覧から空要素と重複を除去する。
    // ----------------------------
    private static List<string> SanitizeSetupIds(IEnumerable<string>? setupIds)
    {
        if (setupIds is null)
            return new List<string>();

        return setupIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(3)
            .ToList();
    }

    // ----------------------------
    // 特殊発動条件一覧から空要素と重複を除去する。
    // ----------------------------
    private static List<BhfSpecialTriggerDefinition> SanitizeSpecialTriggers(IEnumerable<BhfSpecialTriggerDefinition>? triggers)
    {
        List<BhfSpecialTriggerDefinition> sanitized = new();
        if (triggers is null)
            return sanitized;

        int index = 0;
        foreach (BhfSpecialTriggerDefinition trigger in triggers)
        {
            List<string> setupIds = SanitizeSetupIds(trigger.SetupIds).Take(1).ToList();
            List<BhfSpecialConditionDefinition> conditions = (trigger.Conditions ?? new List<BhfSpecialConditionDefinition>())
                .Where(condition => condition is not null && condition.RemainingPointsLte.HasValue)
                .Select(condition => new BhfSpecialConditionDefinition
                {
                    RemainingPointsLte = condition.RemainingPointsLte,
                })
                .OrderByDescending(condition => condition.RemainingPointsLte ?? int.MinValue)
                .Take(1)
                .ToList();

            if (setupIds.Count == 0 || conditions.Count == 0)
            {
                index++;
                continue;
            }

            sanitized.Add(new BhfSpecialTriggerDefinition
            {
                Id = string.IsNullOrWhiteSpace(trigger.Id) ? $"special_{index + 1}" : trigger.Id,
                SetupIds = setupIds,
                RunMode = string.Equals(trigger.RunMode, "loop", StringComparison.OrdinalIgnoreCase) ? "loop" : "once",
                Conditions = conditions,
            });
            index++;
        }

        return sanitized
            .OrderByDescending(trigger => trigger.Conditions.Max(condition => condition.RemainingPointsLte ?? int.MinValue))
            .ToList();
    }

    // ----------------------------
    // 現在の内容を保存する。
    // ----------------------------
    private void SaveDifficultySettingsRequested()
    {
        try
        {
            BhfModDifficultyDatabase database = new()
            {
                Format = this.mod.ContentDatabase?.ModDifficultyDatabase?.Format ?? 1,
                Modes = BhfDifficultyModeIds.Ordered
                    .Select(modeId =>
                    {
                        BhfModDifficultyDefinition clone = CloneModDifficultyDefinition(this.GetDraftDifficultyDefinition(modeId), modeId);
                        clone.SetupIds = SanitizeSetupIds(clone.SetupIds);
                        return clone;
                    })
                    .ToList(),
            };

            string relativePath = $"{ModConstants.DefinitionsRootDirectory}/mod_difficulty_modes.json";
            this.mod.Helper.Data.WriteJsonFile(relativePath, database);
            this.mod.ReloadContentDatabase();
            this.RefreshDifficultyDraftDefinitions();
            this.RefreshFishSelectionOptions(this.GetSelectedFishItemId());
            this.SetStatus(string.Format(this.T("debug.launcher.status.difficulty_save_success"), this.GetBarrierDifficultyModeLabel()), new Color(32, 96, 32));
            Game1.playSound("newArtifact");
        }
        catch (Exception ex)
        {
            this.SetStatus(string.Format(this.T("debug.launcher.status.difficulty_save_failed"), ex.Message), new Color(148, 32, 32));
            Game1.playSound("cancel");
        }
    }

    // ----------------------------
    // ドラフト難易度定義を取得する。
    // ----------------------------
    private BhfModDifficultyDefinition GetDraftDifficultyDefinition(string modeId)
    {
        string normalizedModeId = BhfDifficultyModeIds.Normalize(modeId);
        if (!this.draftDifficultyDefinitionsById.TryGetValue(normalizedModeId, out BhfModDifficultyDefinition? definition))
        {
            definition = new BhfModDifficultyDefinition { Id = normalizedModeId };
            this.draftDifficultyDefinitionsById[normalizedModeId] = definition;
        }

        definition.Id = normalizedModeId;
        definition.SetupIds ??= new List<string>();
        definition.Wave ??= new BhfWaveBehaviorReference { BehaviorId = "none", Args = new BhfWaveBehaviorArgs() };
        definition.Wave.Args ??= new BhfWaveBehaviorArgs();
        definition.RodTuning ??= BhfRodTuningSettings.CreateDefault();
        return definition;
    }

    // ----------------------------
    // セッション難易度定義を取得する。
    // ----------------------------
    private BhfModDifficultyDefinition GetSessionDifficultyDefinition()
    {
        return this.GetDraftDifficultyDefinition(this.mod.Config.SelectedDifficultyModeId);
    }

    // ----------------------------
    // 参照設定の複製を作る。
    // ----------------------------
    private BhfWaveBehaviorReference CloneWaveReference(BhfWaveBehaviorReference? source)
    {
        return new BhfWaveBehaviorReference
        {
            BehaviorId = string.IsNullOrWhiteSpace(source?.BehaviorId) ? "none" : source!.BehaviorId,
            Args = new BhfWaveBehaviorArgs
            {
                Speed = source?.Args?.Speed,
                BehaviorSpeed = source?.Args?.BehaviorSpeed,
                MaxActiveCount = source?.Args?.MaxActiveCount,
            }
        };
    }

    // ----------------------------
    // ドラフト難易度上書き設定を現在の状態へ反映する。
    // ----------------------------
    private void ApplyDraftDifficultyOverrides(BhfResolvedEncounterConfiguration resolved, BhfDebugLaunchMode mode, string difficultyModeId)
    {
        BhfModDifficultyDefinition definition = this.GetDraftDifficultyDefinition(difficultyModeId);
        resolved.BlueOrbScoreGain = System.Math.Max(0, definition.BlueOrbScoreGain);
        resolved.DamagePenalty = System.Math.Max(0, definition.DamagePenalty);
        resolved.BarrierDurationMs = System.Math.Max(0, definition.BarrierDurationMs ?? 0);
        resolved.BarrierCooldownMs = System.Math.Max(0, definition.BarrierCooldownMs ?? 0);
        resolved.RodTuning = BhfDebugSetupEditorState.CloneRodTuning(definition.RodTuning);

        BhfWaveBehaviorReference wave = this.CloneWaveReference(definition.Wave);
        if (mode == BhfDebugLaunchMode.RedOrb || mode == BhfDebugLaunchMode.BlueOrb || mode == BhfDebugLaunchMode.Movement)
            wave = new BhfWaveBehaviorReference { BehaviorId = "none", Args = new BhfWaveBehaviorArgs() };

        foreach (BhfResolvedSetupDefinition setup in resolved.SetupsById.Values)
        {
            foreach (BhfResolvedSetupStep step in setup.Steps)
                step.Wave = this.CloneWaveReference(wave);
        }

        BhfResolvedEncounterConfiguration tempResolved = new();
        BhfWaveBehaviorResolverRegistry.Resolve(wave.BehaviorId).ApplyInitial(tempResolved, wave.Args);
        resolved.InitialWaveBehaviorId = string.IsNullOrWhiteSpace(wave.BehaviorId) ? "none" : wave.BehaviorId;
        resolved.InitialWaveEnabled = tempResolved.InitialWaveEnabled;
        resolved.InitialWaveSpawnIntervalMs = tempResolved.InitialWaveSpawnIntervalMs;
        resolved.InitialWaveMaxActiveCount = tempResolved.InitialWaveMaxActiveCount;
        resolved.InitialWaveSpeedPxPerSecond = tempResolved.InitialWaveSpeedPxPerSecond;
        resolved.InitialWaveWidth = tempResolved.InitialWaveWidth;
        resolved.InitialWaveHeight = tempResolved.InitialWaveHeight;
        resolved.InitialWaveSpawnSide = tempResolved.InitialWaveSpawnSide;
    }

    // ----------------------------
    // 必要なデータを読み込む。
    // ----------------------------
    private void LoadDebugTranslations()
    {
        this.debugTranslations.Clear();
        this.MergeDebugTranslations("i18n/debug_launcher.default.json");

        string? localizedPath = LocalizedContentManager.CurrentLanguageCode switch
        {
            LocalizedContentManager.LanguageCode.ja => "i18n/debug_launcher.ja.json",
            _ => null,
        };

        if (!string.IsNullOrWhiteSpace(localizedPath))
            this.MergeDebugTranslations(localizedPath);
    }

    // ----------------------------
    // デバッグ用翻訳辞書を通常翻訳へ統合する。
    // ----------------------------
    private void MergeDebugTranslations(string relativePath)
    {
        Dictionary<string, string>? data = this.mod.Helper.Data.ReadJsonFile<Dictionary<string, string>>(relativePath);
        if (data is null)
            return;

        foreach ((string key, string value) in data)
        {
            if (!string.IsNullOrWhiteSpace(key))
                this.debugTranslations[key] = value ?? string.Empty;
        }
    }

    // ----------------------------
    // 翻訳キーから現在の言語で使う表示文言を取得する。
    // ----------------------------
    private string T(string key)
    {
        if (this.debugTranslations.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value))
            return value;

        return this.mod.Helper.Translation.Get(key).ToString();
    }

    // ----------------------------
    // 翻訳キーと引数から現在の言語で使う表示文言を取得する。
    // ----------------------------
    private string Tf(string key, params object[] args)
    {
        string format = this.T(key);
        return args.Length == 0 ? format : string.Format(CultureInfo.InvariantCulture, format, args);
    }

    // ----------------------------
    // 複数行翻訳を行単位へ分けて取得する。
    // ----------------------------
    private IEnumerable<string> TLines(string key, params object[] args)
    {
        return this.Tf(key, args).Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
    }

    // ----------------------------
    // 魚の参照元表示文言を取得する。
    // ----------------------------
    private string GetFishSourceLabel(bool isVanillaSource, string? sourceModName)
    {
        if (isVanillaSource)
            return this.T("debug.launcher.value.source.vanilla");

        return string.IsNullOrWhiteSpace(sourceModName)
            ? this.T("debug.launcher.value.source.mod")
            : this.Tf("debug.launcher.value.source.mod_named", sourceModName);
    }

    // ----------------------------
    // 魚一覧の参照元グループ表示文言を取得する。
    // ----------------------------
    private string GetFishSourceGroupPrefix(bool isModded, string behaviorId)
    {
        string behaviorLabel = this.GetFishBehaviorGroupLabel(behaviorId);
        return isModded
            ? this.Tf("debug.launcher.value.fish_group_prefix.mod", behaviorLabel)
            : this.Tf("debug.launcher.value.fish_group_prefix.vanilla", behaviorLabel);
    }

    // ----------------------------
    // BGMオプション表示文言を表示用の形式へ整える。
    // ----------------------------
    private string FormatMusicOptionLabel(string value, bool isTrack)
    {
        if (string.IsNullOrWhiteSpace(value))
            return this.T("debug.launcher.value.none");

        if (isTrack)
            return this.Tf("debug.launcher.value.music_track", value);

        string normalized = value.Replace('\\', '/');
        string[] parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2)
            return this.Tf("debug.launcher.value.music_asset", $"{parts[^2]}/{parts[^1]}");

        return this.Tf("debug.launcher.value.music_asset", normalized);
    }

    // ----------------------------
    // 長い文字列を省略表示に整える。
    // ----------------------------
    private string EllipsizeText(string text, SpriteFont font, int maxWidth)
    {
        if (string.IsNullOrEmpty(text) || font.MeasureString(text).X <= maxWidth)
            return text;

        const string suffix = "...";
        float suffixWidth = font.MeasureString(suffix).X;
        if (suffixWidth >= maxWidth)
            return suffix;

        int length = text.Length;
        while (length > 0)
        {
            string candidate = text[..length] + suffix;
            if (font.MeasureString(candidate).X <= maxWidth)
                return candidate;

            length--;
        }

        return suffix;
    }

    // ----------------------------
    // 値が範囲内へ収まるよう折り返す。
    // ----------------------------
    private List<string> WrapTextLines(string text, SpriteFont font, int maxWidth)
    {
        if (string.IsNullOrWhiteSpace(text))
            return new List<string>();

        string wrapped = Game1.parseText(text, font, maxWidth);
        return wrapped
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();
    }

    // ----------------------------
    // 折り返し済みヘルプ文一覧を取得する。
    // ----------------------------
    private IEnumerable<string> GetWrappedHelpLines(int maxWidth)
    {
        foreach (string line in this.GetHelpLines())
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                yield return string.Empty;
                continue;
            }

            foreach (string wrapped in this.WrapTextLines(line, Game1.smallFont, maxWidth))
                yield return wrapped;
        }
    }

    // ----------------------------
    // 必要な値を計算して返す。
    // ----------------------------
    private static int CalculateMenuWidth()
    {
        int availableWidth = Game1.uiViewport.Width - 40;
        return availableWidth >= 960 ? availableWidth : Math.Max(720, Game1.uiViewport.Width - 16);
    }

    // ----------------------------
    // 必要な値を計算して返す。
    // ----------------------------
    private static int CalculateMenuHeight()
    {
        int availableHeight = Game1.uiViewport.Height - 40;
        return availableHeight >= 760 ? availableHeight : Math.Max(620, Game1.uiViewport.Height - 16);
    }

    // ----------------------------
    // Tabボタン幅を取得する。
    // ----------------------------
    private int GetTabButtonWidth()
    {
        int count = Math.Max(1, this.editorTabLabels.Count);
        int availableWidth = this.GetMainContentWidth() - ((count - 1) * TabButtonGap);
        return Math.Max(MinTabButtonWidth, availableWidth / count);
    }

    // ----------------------------
    // 中央再配置を行う。
    // ----------------------------
    private void Recenter()
    {
        this.xPositionOnScreen = (Game1.uiViewport.Width - this.width) / 2;
        this.yPositionOnScreen = (Game1.uiViewport.Height - this.height) / 2;
    }

    // ----------------------------
    // 内容左を取得する。
    // ----------------------------
    private int GetContentLeft() => this.xPositionOnScreen + ContentLeftPadding;

    // ----------------------------
    // コンテンツ上端を取得する。
    // ----------------------------
    private int GetContentTop() => this.yPositionOnScreen + ContentTopPadding;

    // ----------------------------
    // ヘルプパネル幅を取得する。
    // ----------------------------
    private int GetHelpPanelWidth()
    {
        int innerWidth = this.width - (ContentLeftPadding * 2);
        int minHelpWidth = 320;
        int maxHelpWidth = Math.Max(minHelpWidth, innerWidth - 500);
        int preferredWidth = (int)(innerWidth * 0.46f);
        return Math.Clamp(preferredWidth, minHelpWidth, maxHelpWidth);
    }

    // ----------------------------
    // ヘルプパネル矩形を取得する。
    // ----------------------------
    private Rectangle GetHelpPanelBounds()
    {
        int helpWidth = this.GetHelpPanelWidth();
        int left = this.xPositionOnScreen + this.width - ContentLeftPadding - helpWidth;
        int top = this.GetContentTop() + TabOffsetY;
        int height = this.height - (top - this.yPositionOnScreen) - 22;
        return new Rectangle(left, top, helpWidth, height);
    }

    // ----------------------------
    // メインコンテンツ右端を取得する。
    // ----------------------------
    private int GetMainContentRight() => this.GetHelpPanelBounds().Left - HelpPanelGap;

    // ----------------------------
    // メインコンテンツ幅を取得する。
    // ----------------------------
    private int GetMainContentWidth() => this.GetMainContentRight() - this.GetContentLeft();

    // ----------------------------
    // Row間隔を取得する。
    // ----------------------------
    private int GetRowSpacing()
    {
        int rowCount = Math.Max(1, this.GetRows().Count);
        int top = this.GetContentTop() + RowsOffsetY;
        int bottom = this.height + this.yPositionOnScreen - 28;
        int available = Math.Max(24, bottom - top);
        int spacing = available / rowCount;
        return Math.Clamp(spacing, 24, RowSpacing);
    }

    // ----------------------------
    // RowTextYを取得する。
    // ----------------------------
    private int GetRowTextY(int rowIndex) => this.GetContentTop() + RowsOffsetY + (rowIndex * this.GetRowSpacing());

    // ----------------------------
    // Row矩形を取得する。
    // ----------------------------
    private Rectangle GetRowBounds(int rowIndex)
    {
        int rowSpacing = this.GetRowSpacing();
        return new Rectangle(
            this.GetContentLeft() - RowHighlightPaddingX,
            this.GetRowTextY(rowIndex) - RowHighlightPaddingY,
            this.GetMainContentWidth() + RowHighlightPaddingX,
            Math.Max(RowHeight, rowSpacing));
    }

    // ----------------------------
    // Tabボタン矩形を取得する。
    // ----------------------------
    private Rectangle GetTabButtonBounds(int tabIndex)
    {
        int tabButtonWidth = this.GetTabButtonWidth();
        int left = this.GetContentLeft() + (tabIndex * (tabButtonWidth + TabButtonGap));
        int top = this.GetContentTop() + TabOffsetY;
        return new Rectangle(left, top, tabButtonWidth, TabButtonHeight);
    }

    // ----------------------------
    // Decreaseボタン矩形を取得する。
    // ----------------------------
    private Rectangle GetDecreaseButtonBounds(int rowIndex)
    {
        List<RowDefinition> rows = this.GetRows();
        if (rowIndex < 0 || rowIndex >= rows.Count || !rows[rowIndex].ShowArrows || rows[rowIndex].IsAction || rows[rowIndex].IsTextInput || rows[rowIndex].ChangeValue is null)
            return Rectangle.Empty;

        int top = this.GetRowTextY(rowIndex) - 2;
        int right = this.GetMainContentRight() - MainAreaRightPadding;
        return new Rectangle(right - ((ArrowButtonWidth * 2) + ArrowButtonGap), top, ArrowButtonWidth, ArrowButtonHeight);
    }

    // ----------------------------
    // Increaseボタン矩形を取得する。
    // ----------------------------
    private Rectangle GetIncreaseButtonBounds(int rowIndex)
    {
        List<RowDefinition> rows = this.GetRows();
        if (rowIndex < 0 || rowIndex >= rows.Count || !rows[rowIndex].ShowArrows || rows[rowIndex].IsAction || rows[rowIndex].IsTextInput || rows[rowIndex].ChangeValue is null)
            return Rectangle.Empty;

        int top = this.GetRowTextY(rowIndex) - 2;
        int right = this.GetMainContentRight() - MainAreaRightPadding;
        return new Rectangle(right - ArrowButtonWidth, top, ArrowButtonWidth, ArrowButtonHeight);
    }

    // ----------------------------
    // Actionボタン矩形を取得する。
    // ----------------------------
    private Rectangle GetActionButtonBounds(int rowIndex)
    {
        int top = this.GetRowTextY(rowIndex) - 1;
        int left = this.GetMainContentRight() - MainAreaRightPadding - ActionButtonWidth;
        return new Rectangle(left, top, ActionButtonWidth, ActionButtonHeight);
    }

    // ----------------------------
    // 確認パネル矩形を取得する。
    // ----------------------------
    private Rectangle GetConfirmPanelBounds()
    {
        int panelWidth = 640;
        int panelHeight = 220;
        return new Rectangle(
            this.xPositionOnScreen + ((this.width - panelWidth) / 2),
            this.yPositionOnScreen + ((this.height - panelHeight) / 2),
            panelWidth,
            panelHeight);
    }

    // ----------------------------
    // Confirmはいボタン矩形を取得する。
    // ----------------------------
    private Rectangle GetConfirmYesButtonBounds()
    {
        Rectangle panel = this.GetConfirmPanelBounds();
        return new Rectangle(panel.X + 110, panel.Bottom - 72, ConfirmButtonWidth, ConfirmButtonHeight);
    }

    // ----------------------------
    // Confirmいいえボタン矩形を取得する。
    // ----------------------------
    private Rectangle GetConfirmNoButtonBounds()
    {
        Rectangle panel = this.GetConfirmPanelBounds();
        return new Rectangle(panel.Right - 110 - ConfirmButtonWidth, panel.Bottom - 72, ConfirmButtonWidth, ConfirmButtonHeight);
    }

    // ----------------------------
    // 条件に合う要素を探して返す。
    // ----------------------------
    private int FindOptionIndex(List<string> options, string? selectedValue, int defaultIndex = 0)
    {
        if (options.Count == 0)
            return 0;

        int index = options.FindIndex(value => string.Equals(value, selectedValue ?? string.Empty, StringComparison.OrdinalIgnoreCase));
        return index >= 0 ? index : ClampIndex(defaultIndex, options.Count);
    }

    // ----------------------------
    // 現在の難易度に対応する釣り竿調整値を取得する。
    // ----------------------------
    private BhfRodTuningSettings GetCurrentDifficultyRodTuning()
    {
        BhfModDifficultyDefinition definition = this.GetCurrentDifficultyDraft();
        definition.RodTuning ??= BhfRodTuningSettings.CreateDefault();
        definition.RodTuning.Training ??= BhfRodTuningSettings.CreateTrainingDefault();
        definition.RodTuning.Fiberglass ??= BhfRodTuningSettings.CreateFiberglassDefault();
        definition.RodTuning.Iridium ??= BhfRodTuningSettings.CreateIridiumDefault();
        definition.RodTuning.AdvancedIridium ??= BhfRodTuningSettings.CreateAdvancedIridiumDefault();
        return definition.RodTuning;
    }

    // ----------------------------
    // 選択中のデバッグ釣り竿オプションIDを取得する。
    // ----------------------------
    private string GetSelectedDebugRodOptionId()
    {
        return this.rodOptionIds[ClampIndex(this.debugRodOptionIndex, this.rodOptionIds.Count)];
    }

    // ----------------------------
    // 選択中のデバッグエサIDを取得する。
    // ----------------------------
    private string GetSelectedDebugBaitQualifiedItemId()
    {
        return this.baitOptionIds[ClampIndex(this.debugBaitOptionIndex, this.baitOptionIds.Count)];
    }

    // ----------------------------
    // 選択中のデバッグ装備1IDを取得する。
    // ----------------------------
    private string GetSelectedDebugTackle1QualifiedItemId()
    {
        return this.tackleOptionIds[ClampIndex(this.debugTackle1OptionIndex, this.tackleOptionIds.Count)];
    }

    // ----------------------------
    // 選択中のデバッグ装備2IDを取得する。
    // ----------------------------
    private string GetSelectedDebugTackle2QualifiedItemId()
    {
        return this.tackleOptionIds[ClampIndex(this.debugTackle2OptionIndex, this.tackleOptionIds.Count)];
    }

    // ----------------------------
    // 選択中のを取得する。
    // ----------------------------
    private IReadOnlyList<string> GetSelectedDebugTackleQualifiedItemIds()
    {
        return BhfEquipmentCatalog.CreateTackleList(this.GetSelectedDebugTackle1QualifiedItemId(), this.GetSelectedDebugTackle2QualifiedItemId());
    }

    // ----------------------------
    // 不要値の除去デバッグEquipment選択を行う。
    // ----------------------------
    private void SanitizeDebugEquipmentSelection()
    {
        string rodOptionId = this.GetSelectedDebugRodOptionId();
        if (!BhfEquipmentCatalog.RodAllowsBait(rodOptionId))
            this.debugBaitOptionIndex = 0;

        int tackleSlots = BhfEquipmentCatalog.GetRodTackleSlotCount(rodOptionId);
        if (tackleSlots <= 0)
        {
            this.debugTackle1OptionIndex = 0;
            this.debugTackle2OptionIndex = 0;
        }
        else if (tackleSlots == 1)
        {
            if (this.debugTackle1OptionIndex == 0 && this.debugTackle2OptionIndex > 0)
                this.debugTackle1OptionIndex = this.debugTackle2OptionIndex;

            this.debugTackle2OptionIndex = 0;
        }
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private FishingRod CreateDebugFishingRod()
    {
        int upgradeLevel = this.GetSelectedDebugRodOptionId() switch
        {
            BhfEquipmentCatalog.RodTraining => 1,
            BhfEquipmentCatalog.RodFiberglass => 2,
            BhfEquipmentCatalog.RodIridium => 3,
            BhfEquipmentCatalog.RodAdvancedIridium => 4,
            _ => 0,
        };

        return new FishingRod(upgradeLevel);
    }

    // ----------------------------
    // 選択中のデバッグ釣り竿表示を取得する。
    // ----------------------------
    private string GetSelectedDebugRodDisplay()
    {
        return this.GetDebugRodLabel(this.GetSelectedDebugRodOptionId());
    }

    // ----------------------------
    // デバッグ釣り竿文言を取得する。
    // ----------------------------
    private string GetDebugRodLabel(string rodOptionId)
    {
        return BhfEquipmentCatalog.ResolveRodDisplayName(rodOptionId);
    }

    // ----------------------------
    // 釣り竿幅ボーナス表示文言を取得する。
    // ----------------------------
    private string GetRodWidthBonusLabel(string rodOptionId)
    {
        return $"{this.GetDebugRodLabel(rodOptionId)} {this.T("debug.launcher.label.rod_width_bonus")}";
    }

    // ----------------------------
    // 釣り竿移動速度ボーナス表示文言を取得する。
    // ----------------------------
    private string GetRodMoveSpeedBonusLabel(string rodOptionId)
    {
        return $"{this.GetDebugRodLabel(rodOptionId)} {this.T("debug.launcher.label.rod_move_speed_bonus")}";
    }

    // ----------------------------
    // 選択中のデバッグエサ表示を取得する。
    // ----------------------------
    private string GetSelectedDebugBaitDisplay()
    {
        string qualifiedItemId = this.GetSelectedDebugBaitQualifiedItemId();
        return string.IsNullOrWhiteSpace(qualifiedItemId)
            ? this.T("debug.launcher.value.none")
            : BhfEquipmentCatalog.ResolveDisplayName(qualifiedItemId, qualifiedItemId);
    }

    // ----------------------------
    // 選択中のデバッグ装備1表示を取得する。
    // ----------------------------
    private string GetSelectedDebugTackle1Display()
    {
        return this.GetDebugTackleDisplay(this.GetSelectedDebugTackle1QualifiedItemId());
    }

    // ----------------------------
    // 選択中のデバッグ装備2表示を取得する。
    // ----------------------------
    private string GetSelectedDebugTackle2Display()
    {
        return this.GetDebugTackleDisplay(this.GetSelectedDebugTackle2QualifiedItemId());
    }

    // ----------------------------
    // デバッグ装備表示を取得する。
    // ----------------------------
    private string GetDebugTackleDisplay(string qualifiedItemId)
    {
        return string.IsNullOrWhiteSpace(qualifiedItemId)
            ? this.T("debug.launcher.value.none")
            : BhfEquipmentCatalog.ResolveDisplayName(qualifiedItemId, qualifiedItemId);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeDebugRodSelection(int direction)
    {
        this.debugRodOptionIndex = Wrap(this.debugRodOptionIndex + direction, this.rodOptionIds.Count);
        this.SanitizeDebugEquipmentSelection();
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeDebugBaitSelection(int direction)
    {
        this.debugBaitOptionIndex = Wrap(this.debugBaitOptionIndex + direction, this.baitOptionIds.Count);
        this.SanitizeDebugEquipmentSelection();
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeDebugTackle1Selection(int direction)
    {
        this.debugTackle1OptionIndex = Wrap(this.debugTackle1OptionIndex + direction, this.tackleOptionIds.Count);
        this.SanitizeDebugEquipmentSelection();
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeDebugTackle2Selection(int direction)
    {
        this.debugTackle2OptionIndex = Wrap(this.debugTackle2OptionIndex + direction, this.tackleOptionIds.Count);
        this.SanitizeDebugEquipmentSelection();
    }

    // ----------------------------
    // 倍率ボーナスを表示用の形式へ整える。
    // ----------------------------
    private static string FormatPercentBonus(float scale)
    {
        int percent = (int)System.MathF.Round((scale - 1f) * 100f);
        return string.Format(CultureInfo.InvariantCulture, "{0:+0;-0;0}%", percent);
    }

    // ----------------------------
    // トレーニングロッド幅ボーナス表示を取得する。
    // ----------------------------
    private string GetTrainingRodWidthBonusDisplay() => FormatPercentBonus(this.GetCurrentDifficultyRodTuning().Training.WidthScale);

    // ----------------------------
    // トレーニングロッド速度ボーナスの表示文言を取得する。
    // ----------------------------
    private string GetTrainingRodSpeedBonusDisplay() => FormatPercentBonus(this.GetCurrentDifficultyRodTuning().Training.MoveSpeedScale);

    // ----------------------------
    // グラスファイバーロッド幅ボーナス表示を取得する。
    // ----------------------------
    private string GetFiberglassRodWidthBonusDisplay() => FormatPercentBonus(this.GetCurrentDifficultyRodTuning().Fiberglass.WidthScale);

    // ----------------------------
    // グラスファイバーロッド速度ボーナスの表示文言を取得する。
    // ----------------------------
    private string GetFiberglassRodSpeedBonusDisplay() => FormatPercentBonus(this.GetCurrentDifficultyRodTuning().Fiberglass.MoveSpeedScale);

    // ----------------------------
    // イリジウムロッド幅ボーナス表示を取得する。
    // ----------------------------
    private string GetIridiumRodWidthBonusDisplay() => FormatPercentBonus(this.GetCurrentDifficultyRodTuning().Iridium.WidthScale);

    // ----------------------------
    // イリジウムロッド速度ボーナスの表示文言を取得する。
    // ----------------------------
    private string GetIridiumRodSpeedBonusDisplay() => FormatPercentBonus(this.GetCurrentDifficultyRodTuning().Iridium.MoveSpeedScale);

    // ----------------------------
    // 幅ボーナス表示を取得する。
    // ----------------------------
    private string GetAdvancedIridiumRodWidthBonusDisplay() => FormatPercentBonus(this.GetCurrentDifficultyRodTuning().AdvancedIridium.WidthScale);

    // ----------------------------
    // 速度ボーナスの表示文言を取得する。
    // ----------------------------
    private string GetAdvancedIridiumRodSpeedBonusDisplay() => FormatPercentBonus(this.GetCurrentDifficultyRodTuning().AdvancedIridium.MoveSpeedScale);

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeRodWidthBonus(BhfRodBonusDefinition bonus, int direction)
    {
        float currentPercent = System.MathF.Round((bonus.WidthScale - 1f) * 100f);
        float nextPercent = System.Math.Clamp(currentPercent + direction, -90f, 300f);
        bonus.WidthScale = 1f + (nextPercent / 100f);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeRodMoveSpeedBonus(BhfRodBonusDefinition bonus, int direction)
    {
        float currentPercent = System.MathF.Round((bonus.MoveSpeedScale - 1f) * 100f);
        float nextPercent = System.Math.Clamp(currentPercent + direction, -90f, 300f);
        bonus.MoveSpeedScale = 1f + (nextPercent / 100f);
    }

    // ----------------------------
    // 値が範囲外に出ないよう補正する。
    // ----------------------------
    private static int ClampIndex(int value, int count)
    {
        if (count <= 0)
            return 0;

        if (value < 0)
            return 0;

        if (value >= count)
            return count - 1;

        return value;
    }

    // ----------------------------
    // 値が範囲内へ収まるよう折り返す。
    // ----------------------------
    private static int Wrap(int value, int count)
    {
        if (count <= 0)
            return 0;

        while (value < 0)
            value += count;

        while (value >= count)
            value -= count;

        return value;
    }

    // ----------------------------
    // 条件に合う要素を探して返す。
    // ----------------------------
    private static int FindBehaviorIndex(List<string> ids, string behaviorId)
    {
        int index = ids.FindIndex(id => string.Equals(id, behaviorId, StringComparison.OrdinalIgnoreCase));
        return index >= 0 ? index : 0;
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeFloatValue(Action<float?> setter, float? currentValue, int direction, float step, float min, float max)
    {
        float next = (currentValue ?? 0f) + (direction * step);
        setter(Math.Clamp(next, min, max));
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeIntValue(Action<int?> setter, int? currentValue, int direction, int step, int min, int max)
    {
        int next = (currentValue ?? 0) + (direction * step);
        setter(Math.Clamp(next, min, max));
    }

    // ----------------------------
    // 現在の状態に合わせて内容を更新し直す。
    // ----------------------------
    private void RefreshFishSelectionOptions(string? preferredFishId = null)
    {
        string? selectedFishId = string.IsNullOrWhiteSpace(preferredFishId) ? this.GetSelectedFishItemIdOrNull() : preferredFishId;

        this.fishIds.Clear();
        this.fishQualifiedIds.Clear();
        this.fishLabels.Clear();
        this.fishProfileKeys.Clear();
        this.fishBehaviorIds.Clear();

        Dictionary<string, string> fishDataById = DataLoader.Fish(Game1.content);
        List<FishSelectionEntry> entries = new();
        foreach ((string itemId, string rawFishData) in fishDataById)
        {
            if (!this.ShouldIncludeFishForMinigameSelection(itemId, rawFishData))
                continue;

            string qualifiedItemId = ItemRegistry.ManuallyQualifyItemId(itemId, ItemRegistry.type_object);
            ParsedItemData? itemData = ItemRegistry.GetData(qualifiedItemId);
            string displayName = itemData?.DisplayName ?? itemId;
            if (string.IsNullOrWhiteSpace(displayName))
                displayName = itemId;

            string behaviorId = this.GetFishBehaviorId(rawFishData);
            (bool isVanillaSource, _) = ResolveFishSourceInfo(itemId, itemData);
            entries.Add(new FishSelectionEntry(itemId, qualifiedItemId, displayName, behaviorId, !isVanillaSource));
        }

        if (entries.Count == 0)
        {
            this.fishIds.Add("145");
            this.fishQualifiedIds.Add("(O)145");
            this.fishLabels.Add(ItemRegistry.GetData("(O)145")?.DisplayName ?? "145");
            this.fishProfileKeys.Add("sdv:145");
            this.fishBehaviorIds.Add("mixed");
        }
        else
        {
            Dictionary<string, int> displayNameCounts = entries
                .GroupBy(entry => entry.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ToDictionary(group => group.Key, group => group.Count(), StringComparer.CurrentCultureIgnoreCase);

            foreach (FishSelectionEntry entry in entries
                .OrderBy(entry => entry.IsModded ? 1 : 0)
                .ThenBy(entry => this.GetFishBehaviorSortIndex(entry.BehaviorId))
                .ThenBy(entry => entry.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(entry => entry.ItemId, StringComparer.OrdinalIgnoreCase))
            {
                string fishKey = this.ResolveFishProfileKey(entry.ItemId, entry.QualifiedItemId);
                string displayName = entry.DisplayName;
                if (displayNameCounts.TryGetValue(entry.DisplayName, out int duplicateCount) && duplicateCount > 1)
                    displayName = $"{displayName} ({entry.ItemId})";

                string groupPrefix = this.GetFishSourceGroupPrefix(entry.IsModded, entry.BehaviorId);

                this.fishIds.Add(entry.ItemId);
                this.fishQualifiedIds.Add(entry.QualifiedItemId);
                this.fishLabels.Add($"[{groupPrefix}] {displayName}");
                this.fishProfileKeys.Add(fishKey);
                this.fishBehaviorIds.Add(entry.BehaviorId);
            }
        }

        int selectedIndex = string.IsNullOrWhiteSpace(selectedFishId)
            ? -1
            : this.fishIds.FindIndex(id => string.Equals(id, selectedFishId, StringComparison.OrdinalIgnoreCase));
        this.fishIndex = selectedIndex >= 0 ? selectedIndex : ClampIndex(this.fishIndex, this.fishIds.Count);
    }

    // ----------------------------
    // 現在の状態で必要かどうかを判定する。
    // ----------------------------
    private bool ShouldIncludeFishForMinigameSelection(string itemId, string rawFishData)
    {
        if (string.IsNullOrWhiteSpace(itemId) || string.IsNullOrWhiteSpace(rawFishData))
            return false;

        string[] fields = rawFishData.Split('/');
        if (fields.Length < 3)
            return false;

        if (!int.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out _))
            return false;

        if (VanillaMinigameSkipFishIds.Contains(itemId))
            return false;

        string qualifiedItemId = ItemRegistry.ManuallyQualifyItemId(itemId, ItemRegistry.type_object);
        ParsedItemData? itemData = ItemRegistry.GetData(qualifiedItemId);
        if (itemData is null)
            return false;

        return itemData.Category == StardewValley.Object.FishCategory;
    }

    // ----------------------------
    // 魚挙動IDを取得する。
    // ----------------------------
    private string GetFishBehaviorId(string rawFishData)
    {
        string[] fields = rawFishData.Split('/');
        if (fields.Length < 3 || string.IsNullOrWhiteSpace(fields[2]))
            return "other";

        return fields[2].Trim().ToLowerInvariant();
    }

    // ----------------------------
    // 魚挙動並び順を取得する。
    // ----------------------------
    private int GetFishBehaviorSortIndex(string behaviorId)
    {
        for (int i = 0; i < FishBehaviorOrder.Length; i++)
        {
            if (string.Equals(FishBehaviorOrder[i], behaviorId, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return FishBehaviorOrder.Length;
    }

    // ----------------------------
    // 魚挙動グループ表示文言を取得する。
    // ----------------------------
    private string GetFishBehaviorGroupLabel(string behaviorId)
    {
        string key = string.IsNullOrWhiteSpace(behaviorId)
            ? "debug.launcher.value.fish_behavior.other"
            : $"debug.launcher.value.fish_behavior.{behaviorId.Trim().ToLowerInvariant()}";

        string value = this.T(key);
        return string.Equals(value, key, StringComparison.Ordinal)
            ? CultureInfo.InvariantCulture.TextInfo.ToTitleCase((behaviorId ?? "other").ToLowerInvariant())
            : value;
    }

    private readonly record struct FishSelectionEntry(string ItemId, string QualifiedItemId, string DisplayName, string BehaviorId, bool IsModded);

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private string ResolveFishProfileKey(string itemId, string qualifiedItemId)
    {
        foreach (BhfFishProfileDefinition definition in this.mod.ContentDatabase?.FishProfilesByKey.Values ?? Enumerable.Empty<BhfFishProfileDefinition>())
        {
            if (this.DoesFishProfileMatch(definition, itemId, qualifiedItemId))
                return definition.FishKey;
        }

        return $"fish:{itemId}";
    }

    // ----------------------------
    // 魚プロフィール一致かどうかを判定する。
    // ----------------------------
    private bool DoesFishProfileMatch(BhfFishProfileDefinition definition, string itemId, string qualifiedItemId)
    {
        if (definition.Match is null)
            return false;

        if (string.Equals(definition.Match.FishId, itemId, StringComparison.OrdinalIgnoreCase))
            return true;

        return definition.Match.Aliases?.Any(alias =>
            string.Equals(alias, itemId, StringComparison.OrdinalIgnoreCase)
            || string.Equals(alias, qualifiedItemId, StringComparison.OrdinalIgnoreCase)) == true;
    }

    // ----------------------------
    // 選択中の魚アイテムIDまたは nullを取得する。
    // ----------------------------
    private string? GetSelectedFishItemIdOrNull()
    {
        if (this.fishIds.Count == 0)
            return null;

        return this.fishIds[ClampIndex(this.fishIndex, this.fishIds.Count)];
    }

    // ----------------------------
    // 選択中の魚アイテムIDを取得する。
    // ----------------------------
    private string GetSelectedFishItemId()
    {
        return this.GetSelectedFishItemIdOrNull() ?? "145";
    }

    // ----------------------------
    // 選択中の魚IDを取得する。
    // ----------------------------
    private string GetSelectedFishQualifiedItemId()
    {
        if (this.fishQualifiedIds.Count == 0)
            return "(O)145";

        return this.fishQualifiedIds[ClampIndex(this.fishIndex, this.fishQualifiedIds.Count)];
    }

    // ----------------------------
    // 選択中の魚表示名前を取得する。
    // ----------------------------
    private string GetSelectedFishDisplayName()
    {
        if (this.fishLabels.Count == 0)
            return this.T("debug.launcher.value.none");

        return this.fishLabels[ClampIndex(this.fishIndex, this.fishLabels.Count)];
    }

    // ----------------------------
    // 選択中の魚挙動IDを取得する。
    // ----------------------------
    private string GetSelectedFishBehaviorId()
    {
        if (this.fishBehaviorIds.Count == 0)
            return this.selectedBehaviorId;

        return this.fishBehaviorIds[ClampIndex(this.fishIndex, this.fishBehaviorIds.Count)];
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeSelectedFish(int direction)
    {
        if (this.fishIds.Count == 0)
            return;

        this.fishIndex = Wrap(this.fishIndex + direction, this.fishIds.Count);
        this.SyncDemoFishDifficultyToSelectedFish();
    }

    // ----------------------------
    // 同期デモ魚難易度へ選択中の魚を行う。
    // ----------------------------
    private void SyncDemoFishDifficultyToSelectedFish()
    {
        this.demoFishDifficulty = this.GetSelectedFishBaseDifficulty();
    }

    // ----------------------------
    // 選択中の魚Base難易度を取得する。
    // ----------------------------
    private int GetSelectedFishBaseDifficulty()
    {
        return TryResolveDebugFishPreviewInfo(this.GetSelectedFishItemId())?.BaseDifficulty ?? 50;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private BhfFishMatchDefinition CreateSelectedFishMatchDefinition()
    {
        string itemId = this.GetSelectedFishItemId();
        string qualifiedItemId = this.GetSelectedFishQualifiedItemId();
        List<string> aliases = new();
        if (!string.IsNullOrWhiteSpace(qualifiedItemId))
            aliases.Add(qualifiedItemId);

        return new BhfFishMatchDefinition
        {
            FishId = itemId,
            Aliases = aliases,
        };
    }

    // ----------------------------
    // 選択中の魚プロフィールキーを取得する。
    // ----------------------------
    private string GetSelectedFishProfileKey()
    {
        if (this.fishProfileKeys.Count == 0)
            return string.Empty;

        return this.fishProfileKeys[ClampIndex(this.fishIndex, this.fishProfileKeys.Count)];
    }

    // ----------------------------
    // 現在の魚プロフィールドラフトを取得する。
    // ----------------------------
    private BhfFishProfileDefinition GetCurrentFishProfileDraft()
    {
        string fishKey = this.GetSelectedFishProfileKey();
        if (!this.draftFishProfilesByKey.TryGetValue(fishKey, out BhfFishProfileDefinition? definition))
        {
            definition = new BhfFishProfileDefinition
            {
                FishKey = fishKey,
                Match = this.CreateSelectedFishMatchDefinition(),
            };
            this.draftFishProfilesByKey[fishKey] = definition;
        }

        definition.Match ??= this.CreateSelectedFishMatchDefinition();
        definition.Match.FishId ??= this.GetSelectedFishItemId();
        definition.Match.Aliases ??= new List<string>();
        string qualifiedItemId = this.GetSelectedFishQualifiedItemId();
        if (!string.IsNullOrWhiteSpace(qualifiedItemId) && !definition.Match.Aliases.Contains(qualifiedItemId, StringComparer.OrdinalIgnoreCase))
            definition.Match.Aliases.Add(qualifiedItemId);

        definition.SetupIds ??= new List<string>();
        definition.SpecialTriggers ??= new List<BhfSpecialTriggerDefinition>();
        return definition;
    }

    // ----------------------------
    // 現在魚捕獲スコア表示を取得する。
    // ----------------------------
    private string GetCurrentFishCatchScoreDisplay()
    {
        int value = this.GetCurrentFishProfileDraft().SuccessScore ?? 100;
        return value.ToString(CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentFishCatchScore(int direction)
    {
        BhfFishProfileDefinition fish = this.GetCurrentFishProfileDraft();
        int current = fish.SuccessScore ?? 100;
        fish.SuccessScore = System.Math.Clamp(current + (direction * 5), 0, 999);
    }

    // ----------------------------
    // 現在魚失敗スコア表示を取得する。
    // ----------------------------
    private string GetCurrentFishFailureScoreDisplay()
    {
        int value = this.GetCurrentFishProfileDraft().FailureScore ?? -80;
        return value.ToString(CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentFishFailureScore(int direction)
    {
        BhfFishProfileDefinition fish = this.GetCurrentFishProfileDraft();
        int current = fish.FailureScore ?? -80;
        fish.FailureScore = System.Math.Clamp(current + (direction * 5), -999, 0);
    }

    // ----------------------------
    // 現在魚プリセット表示を取得する。
    // ----------------------------
    private string GetCurrentFishPresetDisplay()
    {
        return this.GetPresetDisplay(this.GetCurrentFishProfileDraft().Preset);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentFishPreset(int direction)
    {
        BhfFishProfileDefinition fish = this.GetCurrentFishProfileDraft();
        fish.Preset = this.GetShiftedPresetId(fish.Preset, direction);
    }

    // ----------------------------
    // 現在の挙動プリセット表示を取得する。
    // ----------------------------
    private string GetCurrentBehaviorPresetDisplay()
    {
        return this.GetPresetDisplay(this.GetCurrentBehaviorDraft().Preset);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentBehaviorPreset(int direction)
    {
        BhfBehaviorDefinition behavior = this.GetCurrentBehaviorDraft();
        behavior.Preset = this.GetShiftedPresetId(behavior.Preset, direction);
    }

    // ----------------------------
    // プリセット表示を取得する。
    // ----------------------------
    private string GetPresetDisplay(string? presetId)
    {
        string normalized = string.IsNullOrWhiteSpace(presetId)
            ? BhfVisualPresetCatalog.DefaultPresetId
            : presetId!.Trim();

        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(normalized.Replace('_', ' '));
    }

    // ----------------------------
    // シフト後のプリセットIDを取得する。
    // ----------------------------
    private string GetShiftedPresetId(string? currentPresetId, int direction)
    {
        IReadOnlyList<string> presetIds = BhfVisualPresetCatalog.GetOrderedIds();
        if (presetIds.Count == 0)
            return BhfVisualPresetCatalog.DefaultPresetId;

        string normalized = string.IsNullOrWhiteSpace(currentPresetId)
            ? BhfVisualPresetCatalog.DefaultPresetId
            : currentPresetId!.Trim();
        int selectedIndex = presetIds
            .Select((id, index) => new { id, index })
            .FirstOrDefault(entry => string.Equals(entry.id, normalized, StringComparison.OrdinalIgnoreCase))?.index ?? 0;

        return presetIds[Wrap(selectedIndex + direction, presetIds.Count)];
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeBlueBeatCount(int direction)
    {
        BhfBlueBehaviorReference blue = this.GetCurrentBlueReference();
        int[] allowed = new[] { 4, 8, 16 };
        int current = BlueOrbCommon.NormalizeBeatCount(blue.Args.BeatCount);
        int index = System.Array.IndexOf(allowed, current);
        if (index < 0)
            index = 1;
        blue.Args.BeatCount = allowed[Wrap(index + direction, allowed.Length)];
    }

    // ----------------------------
    // 現在の魚BPM表示を取得する。
    // ----------------------------
    private string GetCurrentFishBpmDisplay()
    {
        float bpm = this.GetCurrentFishProfileDraft().Bpm ?? 0f;
        return bpm > 0f ? this.FormatFloat(bpm, 1) : this.T("debug.launcher.value.none");
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentFishBpm(int direction)
    {
        BhfFishProfileDefinition fish = this.GetCurrentFishProfileDraft();
        float currentValue = fish.Bpm ?? 90f;
        fish.Bpm = Math.Clamp(currentValue + direction, 30f, 300f);
    }

    // ----------------------------
    // 現在の魚BGM参照元表示を取得する。
    // ----------------------------
    private string GetCurrentFishMusicSourceDisplay()
    {
        BhfFishProfileDefinition fish = this.GetCurrentFishProfileDraft();
        return this.GetMusicSourceDisplay(fish.MusicTrack, fish.MusicAsset);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentFishMusicSource(int direction)
    {
        BhfFishProfileDefinition fish = this.GetCurrentFishProfileDraft();
        MusicSourceOption option = this.GetShiftedMusicSourceOption(fish.MusicTrack, fish.MusicAsset, direction);
        fish.MusicTrack = string.IsNullOrWhiteSpace(option.MusicTrack) ? null : option.MusicTrack;
        fish.MusicAsset = string.IsNullOrWhiteSpace(option.MusicAsset) ? null : option.MusicAsset;
    }

    // ----------------------------
    // 現在の魚BGM待ち時間表示を取得する。
    // ----------------------------
    private string GetCurrentFishMusicDelayDisplay()
    {
        int delayMs = System.Math.Max(0, this.GetCurrentFishProfileDraft().MusicDelayMs ?? 0);
        return delayMs.ToString(CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentFishMusicDelay(int direction)
    {
        BhfFishProfileDefinition fish = this.GetCurrentFishProfileDraft();
        int currentValue = System.Math.Max(0, fish.MusicDelayMs ?? 0);
        fish.MusicDelayMs = System.Math.Clamp(currentValue + (direction * 10), 0, 5000);
    }

    // ----------------------------
    // デモBPM表示を取得する。
    // ----------------------------
    private string GetDemoBpmDisplay()
    {
        return this.demoBpm.HasValue && this.demoBpm.Value > 0f
            ? this.FormatFloat(this.demoBpm.Value, 1)
            : this.T("debug.launcher.value.none");
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeDemoBpm(int direction)
    {
        if (!this.demoBpm.HasValue)
        {
            if (direction > 0)
                this.demoBpm = 90f;

            return;
        }

        float next = this.demoBpm.Value + direction;
        this.demoBpm = next < 30f ? null : Math.Clamp(next, 30f, 300f);
    }

    // ----------------------------
    // デモBGM参照元表示を取得する。
    // ----------------------------
    private string GetDemoMusicSourceDisplay()
    {
        return this.GetMusicSourceDisplay(this.demoMusicTrack, this.demoMusicAsset);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeDemoMusicSource(int direction)
    {
        MusicSourceOption option = this.GetShiftedMusicSourceOption(this.demoMusicTrack, this.demoMusicAsset, direction);
        this.demoMusicTrack = string.IsNullOrWhiteSpace(option.MusicTrack) ? null : option.MusicTrack;
        this.demoMusicAsset = string.IsNullOrWhiteSpace(option.MusicAsset) ? null : option.MusicAsset;
    }

    // ----------------------------
    // 現在の挙動BPM表示を取得する。
    // ----------------------------
    private string GetCurrentBehaviorBpmDisplay()
    {
        float bpm = this.GetCurrentBehaviorDraft().Bpm ?? 0f;
        return bpm > 0f ? this.FormatFloat(bpm, 1) : this.T("debug.launcher.value.none");
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentBehaviorBpm(int direction)
    {
        BhfBehaviorDefinition behavior = this.GetCurrentBehaviorDraft();
        float currentValue = behavior.Bpm ?? 90f;
        behavior.Bpm = Math.Clamp(currentValue + direction, 30f, 300f);
    }

    // ----------------------------
    // 現在の挙動BGM参照元表示を取得する。
    // ----------------------------
    private string GetCurrentBehaviorMusicSourceDisplay()
    {
        BhfBehaviorDefinition behavior = this.GetCurrentBehaviorDraft();
        return this.GetMusicSourceDisplay(behavior.MusicTrack, behavior.MusicAsset);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentBehaviorMusicSource(int direction)
    {
        BhfBehaviorDefinition behavior = this.GetCurrentBehaviorDraft();
        MusicSourceOption option = this.GetShiftedMusicSourceOption(behavior.MusicTrack, behavior.MusicAsset, direction);
        behavior.MusicTrack = string.IsNullOrWhiteSpace(option.MusicTrack) ? null : option.MusicTrack;
        behavior.MusicAsset = string.IsNullOrWhiteSpace(option.MusicAsset) ? null : option.MusicAsset;
    }

    // ----------------------------
    // 現在の挙動BGM待ち時間表示を取得する。
    // ----------------------------
    private string GetCurrentBehaviorMusicDelayDisplay()
    {
        int delayMs = System.Math.Max(0, this.GetCurrentBehaviorDraft().MusicDelayMs ?? 0);
        return delayMs.ToString(CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // 指定した方向や量に合わせて現在の値を変更する。
    // ----------------------------
    private void ChangeCurrentBehaviorMusicDelay(int direction)
    {
        BhfBehaviorDefinition behavior = this.GetCurrentBehaviorDraft();
        int currentValue = System.Math.Max(0, behavior.MusicDelayMs ?? 0);
        behavior.MusicDelayMs = System.Math.Clamp(currentValue + (direction * 10), 0, 5000);
    }

    // ----------------------------
    // BGM参照元表示を取得する。
    // ----------------------------
    private string GetMusicSourceDisplay(string? currentTrack, string? currentAsset)
    {
        return this.GetSelectedMusicSourceOption(currentTrack, currentAsset).DisplayLabel;
    }

    // ----------------------------
    // シフト後のBGM参照元オプションを取得する。
    // ----------------------------
    private MusicSourceOption GetShiftedMusicSourceOption(string? currentTrack, string? currentAsset, int direction)
    {
        this.EnsureCurrentMusicSourceOption(currentTrack, currentAsset);
        int selectedIndex = this.GetSelectedMusicSourceOptionIndex(currentTrack, currentAsset);
        return this.availableMusicOptions[Wrap(selectedIndex + direction, this.availableMusicOptions.Count)];
    }

    // ----------------------------
    // 選択中のBGM参照元オプションを取得する。
    // ----------------------------
    private MusicSourceOption GetSelectedMusicSourceOption(string? currentTrack, string? currentAsset)
    {
        this.EnsureCurrentMusicSourceOption(currentTrack, currentAsset);
        int selectedIndex = this.GetSelectedMusicSourceOptionIndex(currentTrack, currentAsset);
        return this.availableMusicOptions[selectedIndex];
    }

    // ----------------------------
    // 選択中のBGM参照元オプション番号を取得する。
    // ----------------------------
    private int GetSelectedMusicSourceOptionIndex(string? currentTrack, string? currentAsset)
    {
        string normalizedTrack = currentTrack ?? string.Empty;
        string normalizedAsset = currentAsset ?? string.Empty;
        int selectedIndex = this.availableMusicOptions.FindIndex(option =>
            string.Equals(option.MusicTrack ?? string.Empty, normalizedTrack, StringComparison.OrdinalIgnoreCase)
            && string.Equals(option.MusicAsset ?? string.Empty, normalizedAsset, StringComparison.OrdinalIgnoreCase));

        return selectedIndex >= 0 ? selectedIndex : 0;
    }

    // ----------------------------
    // 現在のBGM参照元オプションが使える状態になるよう準備する。
    // ----------------------------
    private void EnsureCurrentMusicSourceOption(string? currentTrack, string? currentAsset)
    {
        string normalizedTrack = currentTrack ?? string.Empty;
        string normalizedAsset = currentAsset ?? string.Empty;
        bool exists = this.availableMusicOptions.Any(option =>
            string.Equals(option.MusicTrack ?? string.Empty, normalizedTrack, StringComparison.OrdinalIgnoreCase)
            && string.Equals(option.MusicAsset ?? string.Empty, normalizedAsset, StringComparison.OrdinalIgnoreCase));

        if (exists)
            return;

        if (!string.IsNullOrWhiteSpace(normalizedAsset))
        {
            this.availableMusicOptions.Add(new MusicSourceOption
            {
                DisplayLabel = this.FormatMusicOptionLabel(normalizedAsset, isTrack: false),
                MusicAsset = normalizedAsset,
                MusicTrack = normalizedTrack,
            });
            return;
        }

        if (!string.IsNullOrWhiteSpace(normalizedTrack))
        {
            this.availableMusicOptions.Add(new MusicSourceOption
            {
                DisplayLabel = this.FormatMusicOptionLabel(normalizedTrack, isTrack: true),
                MusicTrack = normalizedTrack,
                MusicAsset = normalizedAsset,
            });
        }
    }

    // ----------------------------
    // 現在の内容を保存する。
    // ----------------------------
    private void SaveFishSettingsRequested()
    {
        try
        {
            BhfFishProfileDefinition fish = CloneFishProfileDefinition(this.GetCurrentFishProfileDraft());
            fish.SetupIds = SanitizeSetupIds(fish.SetupIds);
            fish.SpecialTriggers = SanitizeSpecialTriggers(fish.SpecialTriggers);
            if (fish.SetupIds.Count == 0)
                fish.SetupIds = null!;
            if (fish.SpecialTriggers.Count == 0)
                fish.SpecialTriggers = null!;
            string fishKey = fish.FishKey;
            string? existingRelativePath = null;
            if (this.mod.ContentDatabase is not null)
                this.mod.ContentDatabase.FishProfileRelativePathsByKey.TryGetValue(fishKey, out existingRelativePath);

            string relativePath = !string.IsNullOrWhiteSpace(existingRelativePath)
                ? existingRelativePath
                : $"{ModConstants.DefinitionsRootDirectory}/fish_profiles/{fishKey.Replace(':', '_').Replace('/', '_')}.json";

            this.mod.Helper.Data.WriteJsonFile(relativePath, fish);
            this.mod.ReloadContentDatabase();
            this.RefreshAvailableSetupFileNames();
            this.RefreshBehaviorDraftDefinitions();
            this.RefreshFishProfileDraftDefinitions();
            this.RefreshFishSelectionOptions(this.GetSelectedFishItemId());
            this.SetStatus(string.Format(this.T("debug.launcher.status.fish_save_success"), this.GetSelectedFishDisplayName()), new Color(32, 96, 32));
            Game1.playSound("newArtifact");
        }
        catch (Exception ex)
        {
            this.SetStatus(string.Format(this.T("debug.launcher.status.fish_save_failed"), ex.Message), new Color(148, 32, 32));
            Game1.playSound("cancel");
        }
    }

    // ----------------------------
    // 挙動表示文言を取得する。
    // ----------------------------
    private string GetBehaviorLabel(IReadOnlyList<BhfBehaviorDescriptor> descriptors, string behaviorId)
    {
        BhfBehaviorDescriptor? descriptor = descriptors.FirstOrDefault(p => string.Equals(p.Id, behaviorId, StringComparison.OrdinalIgnoreCase));
        return descriptor is null ? behaviorId : this.T(descriptor.NameKey);
    }

    // ----------------------------
    // デモ魚難易度表示を取得する。
    // ----------------------------
    private string GetDemoFishDifficultyDisplay()
    {
        return this.SelectedDemoFishDifficulty.ToString(CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // デモ難易度モード表示文言を取得する。
    // ----------------------------
    private string GetDemoDifficultyModeLabel()
    {
        return this.GetDifficultyModeDisplay(this.demoDifficultyModeIndex);
    }

    // ----------------------------
    // 選択中のデモ難易度モード IDを取得する。
    // ----------------------------
    private string GetSelectedDemoDifficultyModeId()
    {
        return BhfDifficultyModeIds.Ordered[ClampIndex(this.demoDifficultyModeIndex, BhfDifficultyModeIds.Ordered.Length)];
    }

    // ----------------------------
    // 難易度モード表示を取得する。
    // ----------------------------
    private string GetDifficultyModeDisplay(int index)
    {
        string modeId = BhfDifficultyModeIds.Ordered[ClampIndex(index, BhfDifficultyModeIds.Ordered.Length)];
        return this.T($"config.difficulty_mode.value.{modeId}");
    }

    // ----------------------------
    // 選択中のセットアップファイル表示を取得する。
    // ----------------------------
    private string GetSelectedSetupFileDisplay()
    {
        string value = this.availableSetupFileNames[this.setupFileIndex];
        return string.IsNullOrWhiteSpace(value) ? this.T("debug.launcher.value.not_selected") : value;
    }

    // ----------------------------
    // Editableファイル名前表示を取得する。
    // ----------------------------
    private string GetEditableFileNameDisplay()
    {
        string value = string.IsNullOrWhiteSpace(this.targetFileName) ? this.T("debug.launcher.value.empty") : this.targetFileName;
        if (this.editingFileName && this.fileNameCaretTimer < 30)
            value += "_";

        return value;
    }

    // ----------------------------
    // 段階ページ表示を取得する。
    // ----------------------------
    private string GetStepPageDisplay()
    {
        this.EnsureDraftSteps();
        return string.Format(this.T("debug.launcher.value.page"), this.currentStepIndex + 1, this.GetCurrentDraftSteps().Count);
    }

    // ----------------------------
    // 最大同時数表示を取得する。
    // ----------------------------
    private string GetWaveMaxActiveCountDisplay()
    {
        int value = this.GetCurrentDifficultyWaveReference().Args.MaxActiveCount ?? 0;
        return value <= 0 ? this.T("debug.launcher.value.unlimited") : value.ToString(CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // 小数値を表示用の形式へ整える。
    // ----------------------------
    private string FormatFloat(float value, int digits)
    {
        return value.ToString($"F{digits}", CultureInfo.InvariantCulture);
    }

    // ----------------------------
    // オンオフを表示用の形式へ整える。
    // ----------------------------
    private string FormatToggle(bool value)
    {
        return value ? this.T("debug.launcher.value.on") : this.T("debug.launcher.value.off");
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawFlatButton(SpriteBatch b, Rectangle bounds, Color fillColor, Color borderColor)
    {
        b.Draw(Game1.staminaRect, bounds, fillColor);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Y, bounds.Width, 2), borderColor);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Bottom - 2, bounds.Width, 2), borderColor);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.X, bounds.Y, 2, bounds.Height), borderColor);
        b.Draw(Game1.staminaRect, new Rectangle(bounds.Right - 2, bounds.Y, 2, bounds.Height), borderColor);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawArrowButton(SpriteBatch b, Rectangle bounds, string text, bool selected)
    {
        Color fillColor = selected ? new Color(255, 224, 120, 180) : new Color(232, 232, 232, 220);
        Color borderColor = selected ? new Color(96, 72, 24) : new Color(64, 64, 64);
        this.DrawFlatButton(b, bounds, fillColor, borderColor);

        Vector2 size = Game1.smallFont.MeasureString(text);
        Vector2 textPos = new(
            bounds.X + ((bounds.Width - size.X) / 2f),
            bounds.Y + ((bounds.Height - size.Y) / 2f) - 2f);
        Utility.drawTextWithShadow(b, text, Game1.smallFont, textPos, Color.Black);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawActionButton(SpriteBatch b, Rectangle bounds, string text, bool selected)
    {
        Color fillColor = selected ? new Color(255, 224, 120, 180) : new Color(230, 230, 230, 220);
        Color borderColor = selected ? new Color(96, 72, 24) : new Color(64, 64, 64);
        this.DrawFlatButton(b, bounds, fillColor, borderColor);

        string drawText = this.EllipsizeText(text, Game1.smallFont, bounds.Width - 12);
        Vector2 size = Game1.smallFont.MeasureString(drawText);
        Vector2 textPos = new(
            bounds.X + ((bounds.Width - size.X) / 2f),
            bounds.Y + ((bounds.Height - size.Y) / 2f) - 2f);
        Utility.drawTextWithShadow(b, drawText, Game1.smallFont, textPos, Color.Black);
    }

    // ----------------------------
    // 現在の画面状態を描画する。
    // ----------------------------
    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.viewport.Width, Game1.viewport.Height), Color.Black * 0.75f);
        IClickableMenu.drawTextureBox(b, this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height, Color.White);
        this.upperRightCloseButton?.draw(b);

        int left = this.GetContentLeft();
        int top = this.GetContentTop();
        int mainWidth = this.GetMainContentWidth();
        Rectangle helpPanel = this.GetHelpPanelBounds();
        int valueX = left + ValueColumnOffset;
        int controlTextWidth = Math.Max(120, mainWidth - 12);

        Utility.drawTextWithShadow(b, this.T("debug.launcher.title"), Game1.dialogueFont, new Vector2(left, top), Color.Black);

        List<string> controlLines = this.WrapTextLines(this.T("debug.launcher.controls"), Game1.smallFont, controlTextWidth);
        for (int i = 0; i < controlLines.Count; i++)
            Utility.drawTextWithShadow(b, controlLines[i], Game1.smallFont, new Vector2(left, top + HeaderControlsOffsetY + (i * 22)), Color.Black);

        for (int i = 0; i < this.editorTabLabels.Count; i++)
        {
            bool selected = i == this.editorTabIndex;
            Rectangle bounds = this.GetTabButtonBounds(i);
            this.DrawActionButton(b, bounds, this.editorTabLabels[i], selected);
        }

        List<RowDefinition> rows = this.GetRows();
        for (int i = 0; i < rows.Count; i++)
        {
            Rectangle rowBounds = this.GetRowBounds(i);
            int currentRowY = this.GetRowTextY(i);

            if (rows[i].IsSectionHeader)
            {
                b.Draw(Game1.staminaRect, new Rectangle(left, currentRowY + 10, Math.Max(120, this.GetMainContentRight() - left - 12), 2), new Color(120, 80, 32, 180));
                Utility.drawTextWithShadow(b, rows[i].Label, Game1.smallFont, new Vector2(left + 8, currentRowY - 12), new Color(96, 56, 24));
                continue;
            }

            if (rows[i].DividerAbove)
                b.Draw(Game1.staminaRect, new Rectangle(left, rowBounds.Y - 14, Math.Max(120, this.GetMainContentRight() - left - 12), 2), new Color(120, 80, 32, 180));

            if (i == this.selectedRow)
                b.Draw(Game1.staminaRect, rowBounds, new Color(255, 224, 120, 72));

            int labelMaxWidth = Math.Max(120, valueX - left - 20);
            string labelText = this.EllipsizeText(rows[i].Label, Game1.smallFont, labelMaxWidth);
            Utility.drawTextWithShadow(b, labelText, Game1.smallFont, new Vector2(left, currentRowY), Color.Black);

            if (rows[i].IsAction)
            {
                this.DrawActionButton(b, this.GetActionButtonBounds(i), rows[i].Label, i == this.selectedRow);
            }
            else
            {
                int rowValueWidth = rows[i].ShowArrows && rows[i].ChangeValue is not null && !rows[i].IsTextInput
                    ? Math.Max(72, this.GetDecreaseButtonBounds(i).Left - valueX - 10)
                    : Math.Max(72, this.GetActionButtonBounds(i).Left - valueX - 10);
                string valueText = this.EllipsizeText(rows[i].GetValue(), Game1.smallFont, rowValueWidth);
                Utility.drawTextWithShadow(b, valueText, Game1.smallFont, new Vector2(valueX, currentRowY), this.editingFileName && rows[i].IsTextInput ? new Color(24, 80, 144) : Color.Black);
                if (rows[i].ShowArrows && rows[i].ChangeValue is not null && !rows[i].IsTextInput)
                {
                    this.DrawArrowButton(b, this.GetDecreaseButtonBounds(i), "<", i == this.selectedRow);
                    this.DrawArrowButton(b, this.GetIncreaseButtonBounds(i), ">", i == this.selectedRow);
                }
            }
        }

        IClickableMenu.drawTextureBox(b, helpPanel.X, helpPanel.Y, helpPanel.Width, helpPanel.Height, Color.White);
        Utility.drawTextWithShadow(b, this.T("debug.launcher.help.title"), Game1.smallFont, new Vector2(helpPanel.X + HelpPanelPadding, helpPanel.Y + HelpPanelTitleOffsetY), Color.Black);

        int helpTextWidth = helpPanel.Width - (HelpPanelPadding * 2);
        int helpLineY = helpPanel.Y + HelpPanelBodyOffsetY;
        if (this.editorTabIndex == 0)
            helpLineY = this.DrawDemoFishPreview(b, helpPanel, helpLineY);

        foreach (string line in this.GetWrappedHelpLines(helpTextWidth))
        {
            if (!string.IsNullOrWhiteSpace(line))
                Utility.drawTextWithShadow(b, line, Game1.smallFont, new Vector2(helpPanel.X + HelpPanelPadding, helpLineY), Color.Black);

            helpLineY += string.IsNullOrWhiteSpace(line) ? 12 : 24;
        }

        if (this.statusMessageTimer > 0 && !string.IsNullOrWhiteSpace(this.statusMessage))
        {
            int statusTop = helpPanel.Bottom - 74;
            b.Draw(Game1.staminaRect, new Rectangle(helpPanel.X + HelpPanelPadding, statusTop - 8, helpPanel.Width - (HelpPanelPadding * 2), 52), new Color(255, 248, 220, 160));
            foreach (string line in this.WrapTextLines(this.statusMessage, Game1.smallFont, helpTextWidth))
            {
                Utility.drawTextWithShadow(b, line, Game1.smallFont, new Vector2(helpPanel.X + HelpPanelPadding, statusTop), this.statusColor);
                statusTop += 22;
            }
        }

        if (this.showOverwriteConfirm)
            this.DrawOverwriteConfirmation(b);

        this.drawMouse(b, false);
    }

    // ----------------------------
    // ヘルプ文一覧を取得する。
    // ----------------------------
    private IEnumerable<string> GetHelpLines()
    {
        switch (this.editorTabIndex)
        {
            case 0:
                foreach (string line in this.GetDemoPlayHelpLines())
                    yield return line;
                break;

            case 1:
                yield return this.T("debug.launcher.help.general_1");
                yield return this.T("debug.launcher.help.general_2");
                yield return this.T("debug.launcher.help.general_3");
                break;

            case 2:
                yield return this.T("debug.launcher.help.movement_1");
                yield return this.T("debug.launcher.help.movement_2");
                break;

            case 3:
                yield return this.T("debug.launcher.help.blue_1");
                yield return this.T("debug.launcher.help.blue_2");
                break;

            case 4:
                yield return this.T("debug.launcher.help.red_1");
                yield return this.T("debug.launcher.help.red_2");
                foreach (string line in this.GetCurrentRedBehaviorHelpLines())
                    yield return line;
                break;

            case 5:
                yield return this.T("debug.launcher.help.scaling_1");
                yield return this.T("debug.launcher.help.scaling_2");
                foreach (string line in this.GetBehaviorPreviewLines())
                    yield return line;
                break;

            case 6:
                yield return this.T("debug.launcher.help.fish_1");
                yield return string.Format(this.T("debug.launcher.help.fish_2"), this.GetSelectedFishDisplayName());
                break;

            case 7:
                yield return this.T("debug.launcher.help.wave_1");
                yield return string.Format(this.T("debug.launcher.help.wave_2"), this.GetBarrierDifficultyModeLabel());
                break;

            case 8:
                yield return this.T("debug.launcher.help.barrier_1");
                yield return string.Format(this.T("debug.launcher.help.barrier_2"), this.GetBarrierDifficultyModeLabel());
                break;

            default:
                foreach (string line in this.GetDemoPlayHelpLines())
                    yield return line;
                break;
        }
    }

    // ----------------------------
    // デモプレイヘルプ文一覧を取得する。
    // ----------------------------
    private IEnumerable<string> GetDemoPlayHelpLines()
    {
        DebugFishPreviewInfo info = TryResolveDebugFishPreviewInfo(this.GetSelectedFishItemId()) ?? CreateFallbackDebugFishPreviewInfo(this.GetSelectedFishItemId(), this.GetSelectedFishBehaviorId());
        EncounterSnapshot snapshot = CreateDebugSnapshot(info.FishId, this.SelectedDemoFishDifficulty, info.BehaviorId, this.demoTreasureEnabled, this.GetSelectedDebugBaitQualifiedItemId(), this.GetSelectedDebugTackleQualifiedItemIds());
        BhfResolvedEncounterConfiguration resolved = this.CreateResolvedFishOrDifficultyDemoConfig(snapshot, this.GetSelectedDemoDifficultyModeId(), info.FishId, includeFishDraft: true);
        string setupId = resolved.InitialSetupId ?? resolved.NormalSetupIds.FirstOrDefault() ?? this.T("debug.launcher.value.none");
        string bpmText = resolved.HasInitialBpmOverride ? this.FormatFloat(resolved.InitialBpm, 1) : this.T("debug.launcher.value.none");
        string musicText = this.GetMusicSummary(resolved.InitialMusicTrack, resolved.InitialMusicAsset);
        string sourceLabel = this.GetFishSourceLabel(info.IsVanillaSource, info.SourceModName);
        string behaviorLabel = this.GetFishBehaviorGroupLabel(info.BehaviorId);

        yield return this.T("debug.launcher.help.demo_1");
        yield return this.T("debug.launcher.help.demo_2");
        yield return this.T("debug.launcher.help.demo_3");
        yield return string.Empty;
        foreach (string line in this.TLines("debug.launcher.help.demo.equipment_block", this.GetSelectedDebugRodDisplay(), this.GetSelectedDebugBaitDisplay(), this.GetSelectedDebugTackle1Display(), this.GetSelectedDebugTackle2Display()))
            yield return line;
        yield return string.Empty;
        foreach (string line in this.TLines("debug.launcher.help.demo.fish_info_block", info.DisplayName, info.FishId, sourceLabel, info.BaseDifficulty, behaviorLabel, info.MinFishSize, info.MaxFishSize))
            yield return line;
        yield return string.Empty;
        foreach (string line in this.TLines("debug.launcher.help.demo.settings_block", this.SelectedDemoFishDifficulty, this.GetDemoDifficultyModeLabel()))
            yield return line;
        yield return string.Empty;
        foreach (string line in this.TLines("debug.launcher.help.demo.resolved_block", setupId, bpmText, musicText))
            yield return line;
    }

    // ----------------------------
    // BGM概要を取得する。
    // ----------------------------
    private string GetMusicSummary(string? musicTrack, string? musicAsset)
    {
        if (!string.IsNullOrWhiteSpace(musicAsset))
            return musicAsset!;

        if (!string.IsNullOrWhiteSpace(musicTrack))
            return musicTrack!;

        return this.T("debug.launcher.value.none");
    }

    // ----------------------------
    // 現在の弾挙動ヘルプ文一覧を取得する。
    // ----------------------------
    private IEnumerable<string> GetCurrentRedBehaviorHelpLines()
    {
        BhfRedBehaviorReference red = this.GetCurrentRedReference();
        string id = (red.BehaviorId ?? string.Empty).Trim().ToLowerInvariant();

        foreach (string line in this.TLines("debug.launcher.help.red.common_block"))
            yield return line;
        yield return string.Empty;

        string behaviorKey = id switch
        {
            "shotgun" => "debug.launcher.help.red.behavior.shotgun",
            "straight" => "debug.launcher.help.red.behavior.straight",
            "sweep" => "debug.launcher.help.red.behavior.sweep",
            "cross_sweep" => "debug.launcher.help.red.behavior.cross_sweep",
            "wave" => "debug.launcher.help.red.behavior.wave",
            "ring_cutter" => "debug.launcher.help.red.behavior.ring_cutter",
            "circle" => "debug.launcher.help.red.behavior.circle",
            "ray" => "debug.launcher.help.red.behavior.ray",
            "spiral" => "debug.launcher.help.red.behavior.spiral",
            "curve_shot" => "debug.launcher.help.red.behavior.curve_shot",
            "split" => "debug.launcher.help.red.behavior.split",
            "wall_bounce" => "debug.launcher.help.red.behavior.wall_bounce",
            "laser_telegraph" => "debug.launcher.help.red.behavior.laser_telegraph",
            "cannon" => "debug.launcher.help.red.behavior.cannon",
            "gate" => "debug.launcher.help.red.behavior.gate",
            _ => "debug.launcher.help.red.behavior.none",
        };

        foreach (string line in this.TLines(behaviorKey))
            yield return line;
    }

    // ----------------------------
    // 挙動プレビュー文一覧を取得する。
    // ----------------------------
    private IEnumerable<string> GetBehaviorPreviewLines()
    {
        if (this.mod.ContentDatabase is null)
            yield break;

        BhfDataResolver resolver = new(this.mod.ContentDatabase, this.mod.Config.SelectedDifficultyModeId);
        BhfResolvedEncounterConfiguration preview = resolver.ResolveBehaviorPreview(this.selectedBehaviorId, this.SelectedDemoFishDifficulty);
        string setupId = preview.InitialSetupId ?? preview.NormalSetupIds.FirstOrDefault() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(setupId) || !preview.SetupsById.TryGetValue(setupId, out BhfResolvedSetupDefinition? setup) || setup.Steps.Count == 0)
            yield break;

        BhfResolvedSetupStep step = setup.Steps[0];
        yield return string.Format(this.T("debug.launcher.help.preview_1"), this.GetSelectedBehaviorLabel(), preview.NormalizedDifficultyBand, preview.DifficultyDeltaBands, preview.CatchScore, preview.EscapeScore);
        yield return string.Format(this.T("debug.launcher.help.preview_2"), step.Movement.Args.Speed ?? 0f, step.Movement.Args.BehaviorSpeed ?? 0f, step.Blue.Args.BehaviorSpeed ?? 0f, step.Red.Args.Density ?? 0f, step.Red.Args.OrbSpeed ?? 0f, step.Red.Args.BehaviorSpeed ?? 0f);
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private int DrawDemoFishPreview(SpriteBatch b, Rectangle helpPanel, int startY)
    {
        DebugFishPreviewInfo? info = TryResolveDebugFishPreviewInfo(this.GetSelectedFishItemId());
        if (info?.Sprite is null)
            return startY;

        int previewSize = 72;
        Rectangle previewBounds = new(helpPanel.X + HelpPanelPadding, startY, previewSize, previewSize);
        b.Draw(Game1.staminaRect, previewBounds, new Color(255, 248, 220, 96));

        float scale = Math.Min((float)previewBounds.Width / info.Sprite.SourceRect.Width, (float)previewBounds.Height / info.Sprite.SourceRect.Height);
        Vector2 drawPos = new(previewBounds.Center.X, previewBounds.Center.Y);
        b.Draw(info.Sprite.Texture, drawPos, info.Sprite.SourceRect, Color.White, 0f, info.Sprite.Origin, scale, SpriteEffects.None, 1f);

        Vector2 textPos = new(previewBounds.Right + 12, startY + 4);
        Utility.drawTextWithShadow(b, this.EllipsizeText(info.DisplayName, Game1.smallFont, helpPanel.Width - (previewBounds.Width + HelpPanelPadding * 2 + 20)), Game1.smallFont, textPos, Color.Black);
        Utility.drawTextWithShadow(b, this.Tf("debug.launcher.help.demo.preview_meta", this.GetFishSourceLabel(info.IsVanillaSource, info.SourceModName), info.BaseDifficulty), Game1.smallFont, new Vector2(textPos.X, textPos.Y + 24), Color.Black);
        Utility.drawTextWithShadow(b, this.Tf("debug.launcher.help.demo.preview_behavior", this.GetFishBehaviorGroupLabel(info.BehaviorId), info.FishId), Game1.smallFont, new Vector2(textPos.X, textPos.Y + 48), Color.Black);

        return startY + previewSize + 12;
    }

    // ----------------------------
    // 現在の状態を描画する。
    // ----------------------------
    private void DrawOverwriteConfirmation(SpriteBatch b)
    {
        Rectangle panel = this.GetConfirmPanelBounds();
        b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, Game1.viewport.Width, Game1.viewport.Height), Color.Black * 0.45f);
        IClickableMenu.drawTextureBox(b, panel.X, panel.Y, panel.Width, panel.Height, Color.White);

        Utility.drawTextWithShadow(b, this.T("debug.launcher.confirm_overwrite.title"), Game1.dialogueFont, new Vector2(panel.X + 28, panel.Y + 28), Color.Black);
        Utility.drawTextWithShadow(b, string.Format(this.T("debug.launcher.confirm_overwrite.body"), this.pendingOverwriteFileName), Game1.smallFont, new Vector2(panel.X + 28, panel.Y + 88), Color.Black);

        this.DrawActionButton(b, this.GetConfirmYesButtonBounds(), this.T("debug.launcher.confirm_overwrite.yes"), false);
        this.DrawActionButton(b, this.GetConfirmNoButtonBounds(), this.T("debug.launcher.confirm_overwrite.no"), false);
    }

    // ----------------------------
    // マップファイル名前Characterを試み、成功した時だけ返す。
    // ----------------------------
    private static bool TryMapFileNameCharacter(Keys key, out char value)
    {
        if (key >= Keys.A && key <= Keys.Z)
        {
            value = char.ToLowerInvariant((char)('A' + (key - Keys.A)));
            return true;
        }

        if (key >= Keys.D0 && key <= Keys.D9)
        {
            value = (char)('0' + (key - Keys.D0));
            return true;
        }

        if (key >= Keys.NumPad0 && key <= Keys.NumPad9)
        {
            value = (char)('0' + (key - Keys.NumPad0));
            return true;
        }

        switch (key)
        {
            case Keys.OemMinus:
            case Keys.Subtract:
                value = '-';
                return true;
            case Keys.OemPeriod:
            case Keys.Decimal:
                value = '.';
                return true;
            case Keys.Space:
                value = '_';
                return true;
        }

        value = '\0';
        return false;
    }

    // ----------------------------
    // 長押しリピートを更新する。
    // ----------------------------
    private void UpdateHeldRepeat()
    {
        if (this.showOverwriteConfirm || this.editingFileName)
        {
            this.ResetHeldRepeat();
            return;
        }

        HeldRepeatState nextState = HeldRepeatState.None;
        int nextRowIndex = -1;

        MouseState mouseState = Mouse.GetState();
        Point mousePosition = new(mouseState.X, mouseState.Y);
        if (mouseState.LeftButton == ButtonState.Pressed)
        {
            List<RowDefinition> rows = this.GetRows();
            for (int i = 0; i < rows.Count; i++)
            {
                if (this.GetDecreaseButtonBounds(i).Contains(mousePosition))
                {
                    nextState = HeldRepeatState.Decrease;
                    nextRowIndex = i;
                    break;
                }

                if (this.GetIncreaseButtonBounds(i).Contains(mousePosition))
                {
                    nextState = HeldRepeatState.Increase;
                    nextRowIndex = i;
                    break;
                }

                if (this.GetRowBounds(i).Contains(mousePosition) && this.IsRowRepeatableActivation(rows[i]))
                {
                    nextState = HeldRepeatState.Activate;
                    nextRowIndex = i;
                    break;
                }
            }
        }
        else
        {
            KeyboardState keyboardState = Keyboard.GetState();
            if (keyboardState.IsKeyDown(Keys.A) || keyboardState.IsKeyDown(Keys.Left))
            {
                nextState = HeldRepeatState.Decrease;
                nextRowIndex = this.selectedRow;
            }
            else if (keyboardState.IsKeyDown(Keys.D) || keyboardState.IsKeyDown(Keys.Right))
            {
                nextState = HeldRepeatState.Increase;
                nextRowIndex = this.selectedRow;
            }
            else if (keyboardState.IsKeyDown(Keys.Enter) || keyboardState.IsKeyDown(Keys.Space))
            {
                nextState = HeldRepeatState.Activate;
                nextRowIndex = this.selectedRow;
            }
        }

        if (nextState == HeldRepeatState.None || !this.IsRepeatTargetValid(nextState, nextRowIndex))
        {
            this.ResetHeldRepeat();
            return;
        }

        if (this.heldRepeat != nextState || this.heldRepeatRowIndex != nextRowIndex)
        {
            this.heldRepeat = nextState;
            this.heldRepeatRowIndex = nextRowIndex;
            this.heldRepeatFrameCount = 0;
            return;
        }

        this.heldRepeatFrameCount++;
        if (this.heldRepeatFrameCount < HoldRepeatInitialDelayFrames)
            return;

        if ((this.heldRepeatFrameCount - HoldRepeatInitialDelayFrames) % HoldRepeatIntervalFrames != 0)
            return;

        this.ExecuteHeldRepeat(nextState, nextRowIndex);
    }

    // ----------------------------
    // 長押しリピートの実行を行う。
    // ----------------------------
    private void ExecuteHeldRepeat(HeldRepeatState state, int rowIndex)
    {
        if (rowIndex < 0)
            return;

        this.selectedRow = rowIndex;
        switch (state)
        {
            case HeldRepeatState.Decrease:
                this.ChangeSelectedRowValue(-1);
                break;
            case HeldRepeatState.Increase:
                this.ChangeSelectedRowValue(1);
                break;
            case HeldRepeatState.Activate:
                this.ActivateSelectedRow();
                break;
        }
    }

    // ----------------------------
    // Repeat目標値有効かどうかを判定する。
    // ----------------------------
    private bool IsRepeatTargetValid(HeldRepeatState state, int rowIndex)
    {
        List<RowDefinition> rows = this.GetRows();
        if (rowIndex < 0 || rowIndex >= rows.Count)
            return false;

        RowDefinition row = rows[rowIndex];
        return state switch
        {
            HeldRepeatState.Decrease or HeldRepeatState.Increase => row.ChangeValue is not null && !row.IsAction && !row.IsTextInput,
            HeldRepeatState.Activate => this.IsRowRepeatableActivation(row),
            _ => false,
        };
    }

    // ----------------------------
    // その行が長押し連続実行に対応しているかを判定する。
    // ----------------------------
    private bool IsRowRepeatableActivation(RowDefinition row)
    {
        return row.ChangeValue is not null && !row.IsAction && !row.IsTextInput;
    }

    // ----------------------------
    // 長押しリピートを初期状態へ戻す。
    // ----------------------------
    private void ResetHeldRepeat()
    {
        this.heldRepeat = HeldRepeatState.None;
        this.heldRepeatRowIndex = -1;
        this.heldRepeatFrameCount = 0;
    }

    // ----------------------------
    // ファイル名の表記ゆれや未指定値を補正する。
    // ----------------------------
    private static string NormalizeFileName(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        string fileName = Path.GetFileName(input.Trim());
        char[] invalid = Path.GetInvalidFileNameChars();
        foreach (char ch in invalid)
            fileName = fileName.Replace(ch.ToString(), string.Empty);

        fileName = fileName.Replace(' ', '_');
        if (!fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            fileName += ".json";

        return fileName;
    }

}
