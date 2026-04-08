// ----------------------------
// 鳥を出現させない挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class DisabledWaveBehaviorResolver : IBhfWaveBehaviorResolver
{
    public string BehaviorId => "none";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfWaveBehaviorArgs args)
    {
        resolved.InitialWaveBehaviorId = this.BehaviorId;
        resolved.InitialWaveEnabled = false;
        resolved.InitialWaveSpawnIntervalMs = WaveCommon.ResolveSpawnIntervalMs(args.BehaviorSpeed);
        resolved.InitialWaveMaxActiveCount = WaveCommon.ResolveMaxActiveCount(args.MaxActiveCount);
        resolved.InitialWaveSpeedPxPerSecond = WaveCommon.ResolveConfiguredSpeed(args.Speed);
        resolved.InitialWaveWidth = 96f;
        resolved.InitialWaveHeight = 18f;
        resolved.InitialWaveSpawnSide = "none";
    }

    // ----------------------------
    // 新しい対象を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnWave(BhfWaveSpawnContext context, ICollection<BhfWaveObstacle> output)
    {
    }
}
