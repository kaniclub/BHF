// ----------------------------
// 必要な初期値を設定してBhf内容データベースを初期化する。
// ----------------------------
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StardewModdingAPI;

namespace BulletHellFishing.Data;

internal sealed class BhfContentDatabase
{
    public BhfBehaviorDatabase BehaviorDatabase { get; private set; } = new();

    public BhfModDifficultyDatabase ModDifficultyDatabase { get; private set; } = new();

    public Dictionary<string, BhfBehaviorDefinition> BehaviorDefinitionsById { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, BhfModDifficultyDefinition> ModDifficultyDefinitionsById { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, BhfFishProfileDefinition> FishProfilesByKey { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, string> FishProfileRelativePathsByKey { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, BhfSetupDefinition> SetupsById { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, BhfSetupDefinition> SetupDefinitionsByFileName { get; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, string> SetupRelativePathsByFileName { get; } = new(StringComparer.OrdinalIgnoreCase);

    public List<string> SetupFileNames { get; } = new();

    // ----------------------------
    // 必要なデータを読み込む。
    // ----------------------------
    public static BhfContentDatabase Load(IModHelper helper, IMonitor monitor)
    {
        BhfDefinitionBootstrapper.EnsureDefinitionFilesExist(helper, monitor);

        BhfContentDatabase database = new();
        database.LoadInternal(helper);
        return database;
    }

    // ----------------------------
    // 挙動定義を取得する。
    // ----------------------------
    public BhfBehaviorDefinition? GetBehaviorDefinition(string? behaviorId)
    {
        if (!string.IsNullOrWhiteSpace(behaviorId) && this.BehaviorDefinitionsById.TryGetValue(behaviorId, out BhfBehaviorDefinition? definition))
            return definition;

        if (this.BehaviorDefinitionsById.TryGetValue("mixed", out BhfBehaviorDefinition? fallback))
            return fallback;

        return this.BehaviorDefinitionsById.Values.FirstOrDefault();
    }

    // ----------------------------
    // MOD難易度定義を取得する。
    // ----------------------------
    public BhfModDifficultyDefinition GetModDifficultyDefinition(string? modeId)
    {
        string normalized = BhfDifficultyModeIds.Normalize(modeId);
        if (this.ModDifficultyDefinitionsById.TryGetValue(normalized, out BhfModDifficultyDefinition? definition))
            return definition;

        if (this.ModDifficultyDefinitionsById.TryGetValue(BhfDifficultyModeIds.Normal, out BhfModDifficultyDefinition? normal))
            return normal;

        return CreateDefaultModDifficultyDefinition(normalized);
    }

    // ----------------------------
    // 必要なデータを読み込む。
    // ----------------------------
    private void LoadInternal(IModHelper helper)
    {
        string behaviorPath = NormalizePath($"{ModConstants.DefinitionsRootDirectory}/behavior.json");
        this.BehaviorDatabase = helper.Data.ReadJsonFile<BhfBehaviorDatabase>(behaviorPath) ?? new BhfBehaviorDatabase();
        foreach (BhfBehaviorDefinition definition in this.BehaviorDatabase.Behaviors)
        {
            if (!string.IsNullOrWhiteSpace(definition.Id))
                this.BehaviorDefinitionsById[definition.Id] = definition;
        }

        string modDifficultyPath = NormalizePath($"{ModConstants.DefinitionsRootDirectory}/mod_difficulty_modes.json");
        this.ModDifficultyDatabase = helper.Data.ReadJsonFile<BhfModDifficultyDatabase>(modDifficultyPath) ?? new BhfModDifficultyDatabase();
        foreach (BhfModDifficultyDefinition definition in this.ModDifficultyDatabase.Modes)
        {
            if (!string.IsNullOrWhiteSpace(definition.Id))
                this.ModDifficultyDefinitionsById[BhfDifficultyModeIds.Normalize(definition.Id)] = definition;
        }

        foreach (string modeId in BhfDifficultyModeIds.Ordered)
            this.ModDifficultyDefinitionsById.TryAdd(modeId, CreateDefaultModDifficultyDefinition(modeId));

        foreach (string relativePath in EnumerateJsonPaths(helper, $"{ModConstants.DefinitionsRootDirectory}/fish_profiles"))
        {
            BhfFishProfileDefinition? definition = helper.Data.ReadJsonFile<BhfFishProfileDefinition>(relativePath);
            if (definition is null || string.IsNullOrWhiteSpace(definition.FishKey))
                continue;

            this.FishProfilesByKey[definition.FishKey] = definition;
            this.FishProfileRelativePathsByKey[definition.FishKey] = relativePath;
        }

        foreach (string relativePath in EnumerateJsonPaths(helper, $"{ModConstants.DefinitionsRootDirectory}/setups"))
        {
            BhfSetupDefinition? definition = helper.Data.ReadJsonFile<BhfSetupDefinition>(relativePath);
            if (definition is null || string.IsNullOrWhiteSpace(definition.Id))
                continue;

            string fileName = Path.GetFileName(relativePath);
            this.SetupsById[definition.Id] = definition;
            this.SetupDefinitionsByFileName[fileName] = definition;
            this.SetupRelativePathsByFileName[fileName] = relativePath;
            this.SetupFileNames.Add(fileName);
        }

        this.SetupFileNames.Sort(StringComparer.OrdinalIgnoreCase);
    }

    // ----------------------------
    // 必要な値を使って生成する。
    // ----------------------------
    private static BhfModDifficultyDefinition CreateDefaultModDifficultyDefinition(string modeId)
    {
        string normalizedModeId = BhfDifficultyModeIds.Normalize(modeId);
        return normalizedModeId switch
        {
            BhfDifficultyModeIds.Easy => new BhfModDifficultyDefinition
            {
                Id = normalizedModeId,
                BlueOrbScoreGain = 10,
                DamagePenalty = 14,
                MissedBlueOrbPenalty = 0,
                BarrierDurationMs = 2500,
                BarrierCooldownMs = 7000,
                RodTuning = BhfRodTuningSettings.CreateDefault(),
                Wave = new BhfWaveBehaviorReference
                {
                    BehaviorId = "none",
                    Args = new BhfWaveBehaviorArgs
                    {
                        Speed = 0f,
                        BehaviorSpeed = 0f,
                        MaxActiveCount = 0,
                    },
                },
            },
            BhfDifficultyModeIds.Hard => new BhfModDifficultyDefinition
            {
                Id = normalizedModeId,
                BlueOrbScoreGain = 10,
                DamagePenalty = 14,
                MissedBlueOrbPenalty = 0,
                BarrierDurationMs = 2000,
                BarrierCooldownMs = 10000,
                RodTuning = BhfRodTuningSettings.CreateDefault(),
                Wave = new BhfWaveBehaviorReference
                {
                    BehaviorId = "both",
                    Args = new BhfWaveBehaviorArgs
                    {
                        Speed = 220f,
                        BehaviorSpeed = 0f,
                        MaxActiveCount = 3,
                    },
                },
            },
            BhfDifficultyModeIds.Hell => new BhfModDifficultyDefinition
            {
                Id = normalizedModeId,
                BlueOrbScoreGain = 10,
                DamagePenalty = 14,
                MissedBlueOrbPenalty = 8,
                BarrierDurationMs = 1500,
                BarrierCooldownMs = 12000,
                RodTuning = BhfRodTuningSettings.CreateDefault(),
                Wave = new BhfWaveBehaviorReference
                {
                    BehaviorId = "both",
                    Args = new BhfWaveBehaviorArgs
                    {
                        Speed = 0f,
                        BehaviorSpeed = 0f,
                        MaxActiveCount = 0,
                    },
                },
            },
            _ => new BhfModDifficultyDefinition
            {
                Id = BhfDifficultyModeIds.Normal,
                BlueOrbScoreGain = 10,
                DamagePenalty = 14,
                MissedBlueOrbPenalty = 0,
                BarrierDurationMs = 2000,
                BarrierCooldownMs = 8000,
                RodTuning = BhfRodTuningSettings.CreateDefault(),
                Wave = new BhfWaveBehaviorReference
                {
                    BehaviorId = "left",
                    Args = new BhfWaveBehaviorArgs
                    {
                        Speed = 220f,
                        BehaviorSpeed = 0f,
                        MaxActiveCount = 2,
                    },
                },
            },
        };
    }

    // ----------------------------
    // JSONパス一覧を順に列挙する。
    // ----------------------------
    private static IEnumerable<string> EnumerateJsonPaths(IModHelper helper, string relativeDirectory)
    {
        string absoluteDirectory = Path.Combine(helper.DirectoryPath, NormalizePath(relativeDirectory));
        if (!Directory.Exists(absoluteDirectory))
            return Enumerable.Empty<string>();

        return Directory
            .EnumerateFiles(absoluteDirectory, "*.json", SearchOption.TopDirectoryOnly)
            .Select(path => NormalizePath(Path.GetRelativePath(helper.DirectoryPath, path)));
    }

    // ----------------------------
    // パスの表記ゆれや未指定値を補正する。
    // ----------------------------
    private static string NormalizePath(string path)
    {
        return path.Replace('\\', '/');
    }
}
