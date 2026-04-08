// ----------------------------
// 秒数や経過時間の変換で使う共通処理をまとめる。
// ----------------------------
namespace BulletHellFishing.Core;

internal static class TimeUtil
{
    public const double TargetFramesPerSecond = 60d;

    // ----------------------------
    // フレーム数を秒へ変換する。
    // ----------------------------
    public static double FramesToSeconds(double frames)
    {
        return frames / TargetFramesPerSecond;
    }

    // ----------------------------
    // 秒数をフレーム数へ変換する。
    // ----------------------------
    public static double SecondsToFrames(double seconds)
    {
        return seconds * TargetFramesPerSecond;
    }

    // ----------------------------
    // ミリ秒を秒へ変換する。
    // ----------------------------
    public static double MillisecondsToSeconds(double milliseconds)
    {
        return milliseconds / 1000d;
    }

    // ----------------------------
    // 秒をミリ秒へ変換する。
    // ----------------------------
    public static double SecondsToMilliseconds(double seconds)
    {
        return seconds * 1000d;
    }

    // ----------------------------
    // BPM から 4 分音符 1 拍の秒数を計算する。
    // ----------------------------
    public static double BpmToQuarterNoteSeconds(double bpm)
    {
        if (bpm <= 0d)
            return 0d;

        return 60d / bpm;
    }

    // ----------------------------
    // BPM と分割数から 1 区切りの秒数を計算する。
    // ----------------------------
    public static double BpmToSubdivisionSeconds(double bpm, int subdivision)
    {
        if (bpm <= 0d || subdivision <= 0)
            return 0d;

        return BpmToQuarterNoteSeconds(bpm) / subdivision;
    }
}
