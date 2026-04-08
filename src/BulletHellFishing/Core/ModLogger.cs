// ----------------------------
// BHF のログ出力をまとめる。
// 通常ログとデバッグログを用途ごとに呼び分けられるようにする。
// ----------------------------
using StardewModdingAPI;

namespace BulletHellFishing.Core;

internal static class ModLogger
{
    // ----------------------------
    // 最も詳細なログとしてメッセージを出力する。
    // ----------------------------
    public static void Trace(string message)
    {
        Log(message, LogLevel.Trace);
    }

    // ----------------------------
    // デバッグ用のログとしてメッセージを出力する。
    // ----------------------------
    public static void Debug(string message)
    {
        Log(message, LogLevel.Debug);
    }

    // ----------------------------
    // 注意が必要な状態を警告ログとして出力する。
    // ----------------------------
    public static void Warn(string message)
    {
        Log(message, LogLevel.Warn);
    }

    // ----------------------------
    // エラー内容をログとして出力する。
    // ----------------------------
    public static void Error(string message)
    {
        Log(message, LogLevel.Error);
    }

    // ----------------------------
    // 指定したログレベルでメッセージを出力する。
    // ----------------------------
    private static void Log(string message, LogLevel level)
    {
        ModEntry? mod = ModEntry.Instance;
        if (mod is null)
            return;

        mod.Monitor.Log($"{ModConstants.LogPrefix} {message}", level);
    }
}
