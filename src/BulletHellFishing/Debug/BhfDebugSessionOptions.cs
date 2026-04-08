// ----------------------------
// デバッグ起動時に使うセッション設定を保持する。
// ----------------------------
using System.Collections.Generic;

namespace BulletHellFishing.Debug;

internal sealed class BhfDebugSessionOptions
{
    public bool IsEnabled { get; set; }
    public BhfDebugLaunchMode LaunchMode { get; set; } = BhfDebugLaunchMode.DemoPlay;
    public bool PreventCompletion { get; set; }
    public bool DisableScoreChanges { get; set; }
    public bool DisableWaveSpawning { get; set; }
    public string SessionLabel { get; set; } = string.Empty;

    public int LauncherModeIndex { get; set; }
    public int LauncherSelectedRow { get; set; }
    public int LauncherFishIndex { get; set; }
    public int LauncherMovementIndex { get; set; }
    public int LauncherBlueOrbIndex { get; set; }
    public int LauncherRedOrbIndex { get; set; }
    public int LauncherWaveIndex { get; set; }
    public bool LauncherPreventFinish { get; set; } = true;

    public string DebugRodOptionId { get; set; } = BulletHellFishing.Data.BhfEquipmentCatalog.RodBamboo;
    public string DebugBaitQualifiedItemId { get; set; } = string.Empty;
    public string DebugTackle1QualifiedItemId { get; set; } = string.Empty;
    public string DebugTackle2QualifiedItemId { get; set; } = string.Empty;

    // ----------------------------
    // デバッグ用装備の修飾付きアイテムID一覧を取得する。
    // ----------------------------
    public IReadOnlyList<string> GetDebugTackleQualifiedItemIds()
    {
        return BulletHellFishing.Data.BhfEquipmentCatalog.CreateTackleList(this.DebugTackle1QualifiedItemId, this.DebugTackle2QualifiedItemId);
    }

    public BhfDebugSetupEditorState? EditorState { get; set; }
}
