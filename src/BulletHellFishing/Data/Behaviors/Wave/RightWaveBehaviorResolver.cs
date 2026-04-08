// ----------------------------
// 鳥が右側から出現する挙動を解決する。
// ----------------------------
using System.Collections.Generic;
using BulletHellFishing.UI;

namespace BulletHellFishing.Data;

internal sealed class RightWaveBehaviorResolver : IBhfWaveBehaviorResolver
{
    public string BehaviorId => "right";

    // ----------------------------
    // この挙動の既定値を、現在の遭遇設定へ反映する。
    // ----------------------------
    public void ApplyInitial(BhfResolvedEncounterConfiguration resolved, BhfWaveBehaviorArgs args)
    {
        resolved.InitialWaveBehaviorId = this.BehaviorId;
        resolved.InitialWaveEnabled = true;
        resolved.InitialWaveSpawnIntervalMs = WaveCommon.ResolveSpawnIntervalMs(args.BehaviorSpeed);
        resolved.InitialWaveMaxActiveCount = WaveCommon.ResolveMaxActiveCount(args.MaxActiveCount);
        resolved.InitialWaveSpeedPxPerSecond = WaveCommon.ResolveConfiguredSpeed(args.Speed);
        resolved.InitialWaveWidth = 96f;
        resolved.InitialWaveHeight = 18f;
        resolved.InitialWaveSpawnSide = "right";
    }

    // ----------------------------
    // 新しい対象を生成して一覧へ追加する。
    // ----------------------------
    public void SpawnWave(BhfWaveSpawnContext context, ICollection<BhfWaveObstacle> output)
    {
        float speed = WaveCommon.ResolveSpawnSpeed(context.SpeedPxPerSecond);
        output.Add(WaveCommon.CreateRightWave(context.WaveLaneRect, speed, Math.Max(24f, context.Width), Math.Max(8f, context.Height)));
    }
}
