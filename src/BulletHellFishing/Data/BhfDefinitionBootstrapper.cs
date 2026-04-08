// ----------------------------
// 必要な初期値を設定してBhf定義初期化処理を初期化する。
// ----------------------------
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using StardewModdingAPI;

namespace BulletHellFishing.Data;

internal static class BhfDefinitionBootstrapper
{
    private const string EmbeddedDefinitionsPrefix = "Definitions.";

    // ----------------------------
    // 不足している定義 JSON を組み込みリソースから補う。
    // ----------------------------
    public static void EnsureDefinitionFilesExist(IModHelper helper, IMonitor monitor)
    {
        string definitionsDirectory = Path.Combine(helper.DirectoryPath, ModConstants.DefinitionsRootDirectory);
        Directory.CreateDirectory(definitionsDirectory);

        Assembly assembly = typeof(BhfDefinitionBootstrapper).Assembly;
        foreach ((string relativePath, string resourceName) in GetDefinitionResources(assembly))
        {
            string absolutePath = Path.Combine(helper.DirectoryPath, NormalizePath(relativePath));
            if (File.Exists(absolutePath))
                continue;

            using Stream? resourceStream = assembly.GetManifestResourceStream(resourceName);
            if (resourceStream is null)
            {
                monitor.Log($"Failed to open embedded definition resource '{resourceName}' for '{relativePath}'.", LogLevel.Warn);
                continue;
            }

            string? parentDirectory = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrWhiteSpace(parentDirectory))
                Directory.CreateDirectory(parentDirectory);

            using FileStream outputStream = File.Create(absolutePath);
            resourceStream.CopyTo(outputStream);
        }
    }

    // ----------------------------
    // 埋め込み定義リソースを取得する。
    // ----------------------------
    private static IEnumerable<(string RelativePath, string ResourceName)> GetDefinitionResources(Assembly assembly)
    {
        return assembly
            .GetManifestResourceNames()
            .Where(name => name.Contains(EmbeddedDefinitionsPrefix, StringComparison.OrdinalIgnoreCase))
            .Select(name => (RelativePath: TryConvertResourceNameToRelativePath(name), ResourceName: name))
            .Where(entry => !string.IsNullOrWhiteSpace(entry.RelativePath))
            .Select(entry => (RelativePath: entry.RelativePath!, entry.ResourceName))
            .DistinctBy(entry => entry.RelativePath, StringComparer.OrdinalIgnoreCase)
            .OrderBy(entry => entry.RelativePath, StringComparer.OrdinalIgnoreCase);
    }

    // ----------------------------
    // 埋め込みリソース名を定義用の相対パスへ変換できる時だけ返す。
    // ----------------------------
    private static string? TryConvertResourceNameToRelativePath(string resourceName)
    {
        int prefixIndex = resourceName.IndexOf(EmbeddedDefinitionsPrefix, StringComparison.OrdinalIgnoreCase);
        if (prefixIndex < 0)
            return null;

        string suffix = resourceName[(prefixIndex + EmbeddedDefinitionsPrefix.Length)..];
        if (!suffix.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            return null;

        string withoutExtension = suffix[..^".json".Length];
        string[] segments = withoutExtension
            .Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (segments.Length == 0)
            return null;

        return string.Join('/', new[] { ModConstants.DefinitionsRootDirectory }.Concat(segments)) + ".json";
    }

    // ----------------------------
    // パスの表記ゆれや未指定値を補正する。
    // ----------------------------
    private static string NormalizePath(string path)
    {
        return path.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
    }
}
