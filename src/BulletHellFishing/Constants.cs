// ----------------------------
// BHF 全体で共有する固定値を定義する。
// アセット名や識別子など、複数の機能から参照する値をここに集約する。
// ----------------------------
namespace BulletHellFishing;

internal static class ModConstants
{
    public const string ProjectCode = "BHF";
    public const string ModName = "Bullet-Hell Fishing";
    public const string LogPrefix = "[BHF]";
    public const string I18nDirectory = "i18n";

    public const string DefaultLanguage = "default";
    public const string JapaneseLanguage = "ja";

    public const string AssetsDirectory = "assets";
    public const string DataDirectory = "data";
    public const string AudioDirectory = "audio";
    public const string DebugDirectory = "debug";
    public const string DefinitionsRootDirectory = "Definitions";
    public const string MusicDirectory = "Assets/Music";

    public const string ContentRootKey = "Mods/kaniclub.BulletHellFishing";
}
