// ----------------------------
// コインや弾をどの拍で出すかを表すパターン種別を定義する。
// ----------------------------
namespace BulletHellFishing.Core;

internal sealed class BhfOrbBeatPattern
{
    private readonly bool[] spawnSteps;

    // ----------------------------
    // 各拍で出現させるかどうかの配列からパターンを作る。
    // ----------------------------
    private BhfOrbBeatPattern(bool[] spawnSteps)
    {
        this.spawnSteps = spawnSteps;
    }

    public int StepCount => this.spawnSteps.Length;

    public float AccentCollectionSeVolumeScale => 1f;

    // ----------------------------
    // 現在の状態で必要かどうかを判定する。
    // ----------------------------
    public bool ShouldSpawnOnStep(int zeroBasedStep)
    {
        return zeroBasedStep >= 0
            && zeroBasedStep < this.spawnSteps.Length
            && this.spawnSteps[zeroBasedStep];
    }

    // ----------------------------
    // 指定した拍が強調表示する拍かどうかを判定する。
    // ----------------------------
    public bool IsAccentStep(int zeroBasedStep)
    {
        _ = zeroBasedStep;
        return false;
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfOrbBeatPattern CreateCustom(bool[] spawnSteps)
    {
        return new BhfOrbBeatPattern(spawnSteps);
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfOrbBeatPattern CreateDefault(BhfBeatGridDivision division)
    {
        int stepCount = division switch
        {
            BhfBeatGridDivision.FourBeat => 4,
            BhfBeatGridDivision.SixteenthBeat => 16,
            _ => 8,
        };

        bool[] spawn = new bool[stepCount];
        for (int i = 0; i < stepCount; i++)
            spawn[i] = true;

        return new BhfOrbBeatPattern(spawn);
    }
}
