// ----------------------------
// Generic Mod Config Menu の API 定義を宣言する。
// MOD から GMCM の機能を安全に呼び出すための互換インターフェースをまとめる。
// ----------------------------
using System;
using StardewModdingAPI;
using StardewModdingAPI.Utilities;

namespace BulletHellFishing.Compat;

public interface IGenericModConfigMenuApi
{
    void Register(IManifest mod, Action reset, Action save, bool titleScreenOnly = false);
    void Unregister(IManifest mod);

    // ----------------------------
    // 対象の一覧へ項目を追加する。
    // ----------------------------
    void AddBoolOption(
        IManifest mod,
        Func<bool> getValue,
        Action<bool> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        string? fieldId = null);

    // ----------------------------
    // 対象の一覧へ項目を追加する。
    // ----------------------------
    void AddNumberOption(
        IManifest mod,
        Func<int> getValue,
        Action<int> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        int? min = null,
        int? max = null,
        int? interval = null,
        Func<int, string>? formatValue = null,
        string? fieldId = null);

    // ----------------------------
    // 対象の一覧へ項目を追加する。
    // ----------------------------
    void AddTextOption(
        IManifest mod,
        Func<string> getValue,
        Action<string> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        string[]? allowedValues = null,
        Func<string, string>? formatAllowedValue = null,
        string? fieldId = null);

    // ----------------------------
    // 対象の一覧へ項目を追加する。
    // ----------------------------
    void AddKeybindList(
        IManifest mod,
        Func<KeybindList> getValue,
        Action<KeybindList> setValue,
        Func<string> name,
        Func<string>? tooltip = null,
        string? fieldId = null);
}
