// ----------------------------
// 釣り竿の種類や強化段階ごとの補正設定を保持する。
// ----------------------------
namespace BulletHellFishing.Data;

internal sealed class BhfRodBonusDefinition
{
    public float WidthScale { get; set; } = 1f;

    public float MoveSpeedScale { get; set; } = 1f;
}

internal sealed class BhfRodTuningSettings
{
    public BhfRodBonusDefinition Training { get; set; } = CreateTrainingDefault();

    public BhfRodBonusDefinition Fiberglass { get; set; } = CreateFiberglassDefault();

    public BhfRodBonusDefinition Iridium { get; set; } = CreateIridiumDefault();

    public BhfRodBonusDefinition AdvancedIridium { get; set; } = CreateAdvancedIridiumDefault();

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfRodTuningSettings CreateDefault()
    {
        return new BhfRodTuningSettings
        {
            Training = CreateTrainingDefault(),
            Fiberglass = CreateFiberglassDefault(),
            Iridium = CreateIridiumDefault(),
            AdvancedIridium = CreateAdvancedIridiumDefault(),
        };
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfRodBonusDefinition CreateTrainingDefault()
    {
        return new BhfRodBonusDefinition
        {
            WidthScale = 1.10f,
            MoveSpeedScale = 0.96f,
        };
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfRodBonusDefinition CreateFiberglassDefault()
    {
        return new BhfRodBonusDefinition
        {
            WidthScale = 1.06f,
            MoveSpeedScale = 1.05f,
        };
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfRodBonusDefinition CreateIridiumDefault()
    {
        return new BhfRodBonusDefinition
        {
            WidthScale = 1.12f,
            MoveSpeedScale = 1.10f,
        };
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    public static BhfRodBonusDefinition CreateAdvancedIridiumDefault()
    {
        return new BhfRodBonusDefinition
        {
            WidthScale = 1.18f,
            MoveSpeedScale = 1.14f,
        };
    }
}
