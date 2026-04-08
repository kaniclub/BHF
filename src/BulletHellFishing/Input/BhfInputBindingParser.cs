// ----------------------------
// 必要な初期値を設定してBhf入力キー設定パーサーを初期化する。
// ----------------------------
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI.Utilities;

namespace BulletHellFishing.Input;

internal static class BhfInputBindingParser
{
    public const string NoneName = "None";

    // ----------------------------
    // キー設定の表記ゆれや未指定値を補正する。
    // ----------------------------
    public static KeybindList NormalizeKeybindList(KeybindList? keybindList, string fallback)
    {
        string currentText = NormalizeKeybindText(keybindList?.ToString());
        return !string.IsNullOrWhiteSpace(currentText)
            ? KeybindList.Parse(currentText)
            : KeybindList.Parse(fallback);
    }

    // ----------------------------
    // キー設定を表示用の形式へ整える。
    // ----------------------------
    public static string FormatKeybindList(KeybindList? keybindList, string unassignedLabel)
    {
        List<string> parts = GetDisplayParts(keybindList);
        return parts.Count > 0
            ? string.Join(" / ", parts)
            : unassignedLabel;
    }

    // ----------------------------
    // キー設定を表示用の形式へ整える。
    // ----------------------------
    public static string FormatKeybindList(KeybindList? keybindList, string extraLabel, string unassignedLabel)
    {
        List<string> parts = new();
        if (!string.IsNullOrWhiteSpace(extraLabel))
            parts.Add(extraLabel);

        parts.AddRange(GetDisplayParts(keybindList));

        return parts.Count > 0
            ? string.Join(" / ", parts.Distinct(StringComparer.OrdinalIgnoreCase))
            : unassignedLabel;
    }

    // ----------------------------
    // キーを含むかどうかを判定する。
    // ----------------------------
    public static bool ContainsKey(KeybindList? keybindList, Keys key)
    {
        foreach (string token in EnumerateBindingTokens(keybindList))
        {
            if (TryParseKeyboardToken(token, out Keys parsedKey) && parsedKey == key)
                return true;
        }

        return false;
    }

    // ----------------------------
    // ボタンを含むかどうかを判定する。
    // ----------------------------
    public static bool ContainsButton(KeybindList? keybindList, Buttons button)
    {
        foreach (string token in EnumerateBindingTokens(keybindList))
        {
            if (TryParseControllerToken(token, out Buttons parsedButton) && parsedButton == button)
                return true;
        }

        return false;
    }

    // ----------------------------
    // マウス左を含むかどうかを判定する。
    // ----------------------------
    public static bool ContainsMouseLeft(KeybindList? keybindList)
    {
        return ContainsBindingToken(keybindList, "MouseLeft");
    }

    // ----------------------------
    // キー設定トークンを含むかどうかを判定する。
    // ----------------------------
    private static bool ContainsBindingToken(KeybindList? keybindList, string token)
    {
        return EnumerateBindingTokens(keybindList).Any(part => string.Equals(part, token, StringComparison.OrdinalIgnoreCase));
    }

    // ----------------------------
    // キー設定文字列の表記ゆれや未指定値を補正する。
    // ----------------------------
    public static string NormalizeKeybindText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        string trimmed = value.Trim();
        return string.Equals(trimmed, NoneName, StringComparison.OrdinalIgnoreCase)
            ? string.Empty
            : trimmed;
    }

    // ----------------------------
    // 表示用のキー名一覧を取得する。
    // ----------------------------
    private static List<string> GetDisplayParts(KeybindList? keybindList)
    {
        List<string> parts = new();

        foreach (string token in EnumerateBindingTokens(keybindList))
        {
            string display = FormatBindingToken(token);
            if (!string.IsNullOrWhiteSpace(display))
                parts.Add(display);
        }

        return parts.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    // ----------------------------
    // キー設定トークンを順に列挙する。
    // ----------------------------
    private static IEnumerable<string> EnumerateBindingTokens(KeybindList? keybindList)
    {
        if (keybindList is null)
            yield break;

        string text = NormalizeKeybindText(keybindList.ToString());
        if (string.IsNullOrWhiteSpace(text))
            yield break;

        foreach (string keybind in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            foreach (string token in keybind.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (!string.IsNullOrWhiteSpace(token))
                    yield return token;
            }
        }
    }

    // ----------------------------
    // キーボードトークンの解析を試み、成功した時だけ返す。
    // ----------------------------
    private static bool TryParseKeyboardToken(string? value, out Keys key)
    {
        key = default;
        if (string.IsNullOrWhiteSpace(value) || string.Equals(value, NoneName, StringComparison.OrdinalIgnoreCase))
            return false;

        return Enum.TryParse(value, ignoreCase: true, out key);
    }

    // ----------------------------
    // コントローラートークンの解析を試み、成功した時だけ返す。
    // ----------------------------
    private static bool TryParseControllerToken(string? value, out Buttons button)
    {
        button = default;
        if (string.IsNullOrWhiteSpace(value) || string.Equals(value, NoneName, StringComparison.OrdinalIgnoreCase))
            return false;

        return value switch
        {
            "ControllerA" => SetButton(Buttons.A, out button),
            "ControllerB" => SetButton(Buttons.B, out button),
            "ControllerX" => SetButton(Buttons.X, out button),
            "ControllerY" => SetButton(Buttons.Y, out button),
            "ControllerBack" => SetButton(Buttons.Back, out button),
            "ControllerStart" => SetButton(Buttons.Start, out button),
            "ControllerDPadUp" => SetButton(Buttons.DPadUp, out button),
            "ControllerDPadDown" => SetButton(Buttons.DPadDown, out button),
            "ControllerDPadLeft" => SetButton(Buttons.DPadLeft, out button),
            "ControllerDPadRight" => SetButton(Buttons.DPadRight, out button),
            "ControllerLeftShoulder" => SetButton(Buttons.LeftShoulder, out button),
            "ControllerRightShoulder" => SetButton(Buttons.RightShoulder, out button),
            "ControllerLeftStick" => SetButton(Buttons.LeftStick, out button),
            "ControllerRightStick" => SetButton(Buttons.RightStick, out button),
            "ControllerLeftTrigger" => SetButton(Buttons.LeftTrigger, out button),
            "ControllerRightTrigger" => SetButton(Buttons.RightTrigger, out button),
            _ => false,
        };
    }

    // ----------------------------
    // ボタンを設定する。
    // ----------------------------
    private static bool SetButton(Buttons source, out Buttons target)
    {
        target = source;
        return true;
    }

    // ----------------------------
    // キー設定トークンを表示用の形式へ整える。
    // ----------------------------
    private static string FormatBindingToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || string.Equals(token, NoneName, StringComparison.OrdinalIgnoreCase))
            return string.Empty;

        return token switch
        {
            "ControllerA" => "A",
            "ControllerB" => "B",
            "ControllerX" => "X",
            "ControllerY" => "Y",
            "ControllerBack" => "Back",
            "ControllerStart" => "Start",
            "ControllerDPadUp" => "DPadUp",
            "ControllerDPadDown" => "DPadDown",
            "ControllerDPadLeft" => "DPadLeft",
            "ControllerDPadRight" => "DPadRight",
            "ControllerLeftShoulder" => "LB",
            "ControllerRightShoulder" => "RB",
            "ControllerLeftStick" => "LStick",
            "ControllerRightStick" => "RStick",
            "ControllerLeftTrigger" => "LT",
            "ControllerRightTrigger" => "RT",
            "MouseLeft" => "MouseLeft",
            "MouseRight" => "MouseRight",
            "MouseMiddle" => "MouseMiddle",
            _ => token,
        };
    }
}
