// ----------------------------
// 必要な初期値を設定してBhfMOD難易度データモードlsを初期化する。
// ----------------------------
namespace BulletHellFishing.Data;

internal static class BhfDifficultyModeIds
{
    public const string Easy = "easy";
    public const string Normal = "normal";
    public const string Hard = "hard";
    public const string Hell = "hell";

    public static readonly string[] Ordered =
    {
        Easy,
        Normal,
        Hard,
        Hell,
    };

    // ----------------------------
    // の表記ゆれや未指定値を補正する。
    // ----------------------------
    public static string Normalize(string? value)
    {
        if (string.Equals(value, Easy, System.StringComparison.OrdinalIgnoreCase))
            return Easy;

        if (string.Equals(value, Hard, System.StringComparison.OrdinalIgnoreCase))
            return Hard;

        if (string.Equals(value, Hell, System.StringComparison.OrdinalIgnoreCase))
            return Hell;

        return Normal;
    }
}
