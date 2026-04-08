// ----------------------------
// BHF の BGM と効果音の再生を管理する。
// 音量設定の反映や再生停止もここで扱う。
// ----------------------------
using System;
using System.IO;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Media;
using BulletHellFishing.Core;
using StardewValley;

namespace BulletHellFishing.Audio;

internal sealed class BhfSoundManager
{
    private readonly ModConfig config;
    private readonly string? modDirectoryPath;
    private bool minigameMusicStarted;
    private string? activeMusicTrack;
    private string? activeMusicAsset;
    private string? pendingMusicTrack;
    private string? pendingMusicAsset;
    private int pendingMusicDelayMs;
    private bool hasPendingMusicStart;
    private Song? customMusicSong;
    private string? customMusicTempPath;
    private ICue? pausedBackgroundCue;
    private bool shouldResumeBackgroundCue;
    private ICue? activeMinigameCue;

    private readonly record struct CustomMusicSource(string FullPath, bool IsEncoded);

    // ----------------------------
    // ミニゲームで使う音声再生用の状態を受け取って初期化する。
    // ----------------------------
    public BhfSoundManager(ModConfig config, string? modDirectoryPath = null)
    {
        this.config = config;
        this.modDirectoryPath = modDirectoryPath;
    }

    public void PlayMenuCancel() => this.TryPlayCue("bigDeSelect");
    public void PlayIntroVsCue() => this.TryPlayCue("smallSelect");
    public void PlayIntroStartCue() => this.TryPlayCue("fishSlap");
    public void PlayOrbCollected(bool isAccent)
    {
        this.TryPlayCue(isAccent ? "bigSelect" : "smallSelect");
    }
    public void PlayOrbMiss() => this.TryPlayCue("cancel");
    public void PlayTreasureCollected() => this.TryPlayCue("coin");
    public void PlayWaveHit() => this.TryPlayCue("cancel");
    public void PlayJump() => this.TryPlayCue("dwop");
    public void PlaySuccess() => this.TryPlayCue("coin");
    public void PlayFailure() => this.TryPlayCue("death");

    // ----------------------------
    // BGMのリトライを初期状態へ戻す。
    // ----------------------------
    public void ResetMinigameMusicForRetry()
    {
        if (!this.minigameMusicStarted)
            return;

        this.StopMinigamePlayback();
        this.activeMusicTrack = null;
        this.activeMusicAsset = null;
        this.pendingMusicTrack = null;
        this.pendingMusicAsset = null;
        this.pendingMusicDelayMs = 0;
        this.hasPendingMusicStart = false;
    }

    // ----------------------------
    // 現在の状態を更新する。
    // ----------------------------
    public void Update()
    {
        if (!this.minigameMusicStarted || !this.hasPendingMusicStart)
            return;

        double elapsedMs = 16d;
        try
        {
            if (Game1.currentGameTime is not null)
                elapsedMs = System.Math.Max(1d, Game1.currentGameTime.ElapsedGameTime.TotalMilliseconds);
        }
        catch
        {
        }

        this.pendingMusicDelayMs -= (int)System.Math.Round(elapsedMs);
        if (this.pendingMusicDelayMs <= 0)
            this.StartPendingMusic();
    }

    // ----------------------------
    // ミニゲームBGMを現在の状態へ反映する。
    // ----------------------------
    public void ApplyMinigameMusic(string? trackName, string? assetPath, int delayMs = 0)
    {
        if (this.config.MinigameMusicVolume <= 0)
            return;

        string normalizedTrack = string.IsNullOrWhiteSpace(trackName) ? string.Empty : trackName.Trim();
        string normalizedAsset = string.IsNullOrWhiteSpace(assetPath) ? string.Empty : assetPath.Trim().Replace('\\', '/');

        if (string.IsNullOrWhiteSpace(normalizedTrack) && string.IsNullOrWhiteSpace(normalizedAsset))
            return;

        if (!this.minigameMusicStarted)
        {
            this.PauseBackgroundMusic();
            this.minigameMusicStarted = true;
        }

        bool sameTrack = string.Equals(this.activeMusicTrack, normalizedTrack, StringComparison.OrdinalIgnoreCase);
        bool sameAsset = string.Equals(this.activeMusicAsset, normalizedAsset, StringComparison.OrdinalIgnoreCase);
        if (sameTrack && sameAsset && !this.hasPendingMusicStart)
            return;

        this.StopMinigamePlayback();
        this.activeMusicTrack = null;
        this.activeMusicAsset = null;
        this.pendingMusicTrack = normalizedTrack;
        this.pendingMusicAsset = normalizedAsset;
        this.pendingMusicDelayMs = System.Math.Max(0, delayMs);
        this.hasPendingMusicStart = true;

        if (this.pendingMusicDelayMs == 0)
            this.StartPendingMusic();
    }

    // ----------------------------
    // ミニゲーム終了後に一時的な音声状態を片付ける。
    // ----------------------------
    public void OnMenuClosed()
    {
        if (!this.minigameMusicStarted)
            return;

        this.StopMinigamePlayback();
        this.minigameMusicStarted = false;
        this.activeMusicTrack = null;
        this.activeMusicAsset = null;
        this.pendingMusicTrack = null;
        this.pendingMusicAsset = null;
        this.pendingMusicDelayMs = 0;
        this.hasPendingMusicStart = false;

        bool resumed = false;
        if (this.shouldResumeBackgroundCue && this.pausedBackgroundCue is not null)
        {
            try
            {
                this.pausedBackgroundCue.Resume();
                resumed = true;
            }
            catch (Exception ex)
            {
                ModLogger.Debug($"Failed to resume paused background music: {ex.Message}");
            }
        }

        this.pausedBackgroundCue = null;
        this.shouldResumeBackgroundCue = false;

        if (!resumed)
            this.TryRestoreMusicForCurrentLocation();
    }

    // ----------------------------
    // 進行中の処理を一時停止する。
    // ----------------------------
    private void PauseBackgroundMusic()
    {
        this.pausedBackgroundCue = null;
        this.shouldResumeBackgroundCue = false;

        try
        {
            ICue? currentSong = Game1.currentSong;
            if (currentSong is null)
                return;

            if (currentSong.IsPlaying)
            {
                currentSong.Pause();
                this.pausedBackgroundCue = currentSong;
                this.shouldResumeBackgroundCue = true;
            }
        }
        catch (Exception ex)
        {
            ModLogger.Debug($"Failed to pause background music: {ex.Message}");
            this.pausedBackgroundCue = null;
            this.shouldResumeBackgroundCue = false;
        }
    }

    // ----------------------------
    // 保留中の BGMを開始する。
    // ----------------------------
    private void StartPendingMusic()
    {
        string normalizedTrack = this.pendingMusicTrack ?? string.Empty;
        string normalizedAsset = this.pendingMusicAsset ?? string.Empty;
        this.hasPendingMusicStart = false;
        this.pendingMusicDelayMs = 0;

        if (!string.IsNullOrWhiteSpace(normalizedAsset) && this.TryPlayCustomMusic(normalizedAsset))
        {
            this.activeMusicTrack = normalizedTrack;
            this.activeMusicAsset = normalizedAsset;
            return;
        }

        if (!string.IsNullOrWhiteSpace(normalizedTrack) && this.TryPlayMinigameCue(normalizedTrack))
        {
            this.activeMusicTrack = normalizedTrack;
            this.activeMusicAsset = string.Empty;
            return;
        }
    }

    // ----------------------------
    // プレイミニゲーム cueを試み、成功した時だけ返す。
    // ----------------------------
    private bool TryPlayMinigameCue(string trackName)
    {
        if (!this.SoundExists(trackName))
            return false;

        try
        {
            this.StopActiveCue();
            this.activeMinigameCue = Game1.soundBank.GetCue(trackName);
            this.TryApplyCueVolume(this.activeMinigameCue, this.GetConfiguredVolumePercent(this.config.MinigameMusicVolume, Game1.options.musicVolumeLevel));
            this.activeMinigameCue?.Play();
            return this.activeMinigameCue is not null;
        }
        catch (Exception ex)
        {
            ModLogger.Debug($"Failed to play minigame cue '{trackName}': {ex.Message}");
            this.StopActiveCue();
            return false;
        }
    }

    // ----------------------------
    // プレイカスタムBGMを試み、成功した時だけ返す。
    // ----------------------------
    private bool TryPlayCustomMusic(string assetPath)
    {
        if (string.IsNullOrWhiteSpace(this.modDirectoryPath))
            return false;

        CustomMusicSource? source = this.ResolveMusicSource(assetPath);
        if (source is null)
        {
            ModLogger.Debug($"Custom minigame music asset was not found: {assetPath}");
            return false;
        }

        try
        {
            string playbackPath;
            if (source.Value.IsEncoded)
            {
                byte[] rawBytes = File.ReadAllBytes(source.Value.FullPath);
                byte[] playableBytes = BhfMusicAssetCodec.Decode(rawBytes);
                playbackPath = this.WriteDecodedMusicToTempFile(assetPath, playableBytes);
                this.customMusicTempPath = playbackPath;
            }
            else
            {
                this.customMusicTempPath = null;
                playbackPath = source.Value.FullPath;
            }

            this.customMusicSong = Song.FromUri(Path.GetFileNameWithoutExtension(playbackPath), new Uri(playbackPath, UriKind.Absolute));
            MediaPlayer.IsRepeating = true;
            MediaPlayer.Volume = this.GetCustomMusicPlaybackVolume();
            MediaPlayer.Play(this.customMusicSong);
            return true;
        }
        catch (Exception ex)
        {
            ModLogger.Debug($"Failed to play custom minigame music '{source.Value.FullPath}': {ex.Message}");
            this.StopCustomMusic();
            return false;
        }
    }

    // ----------------------------
    // 現在の条件から解決して返す。
    // ----------------------------
    private CustomMusicSource? ResolveMusicSource(string assetPath)
    {
        if (string.IsNullOrWhiteSpace(this.modDirectoryPath))
            return null;

        string normalizedAsset = BhfMusicAssetCodec.ToLogicalRelativePath(assetPath.Trim().Replace('\\', '/'));

        string encodedRelativePath = BhfMusicAssetCodec.ToEncodedRelativePath(normalizedAsset);
        string encodedPath = Path.Combine(this.modDirectoryPath, encodedRelativePath.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(encodedPath))
            return new CustomMusicSource(encodedPath, IsEncoded: true);

        string rawPath = Path.Combine(this.modDirectoryPath, normalizedAsset.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(rawPath) && rawPath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
            return new CustomMusicSource(rawPath, IsEncoded: false);

        return null;
    }

    // ----------------------------
    // 再生可能な音楽データを一時ファイルへ書き出す。
    // ----------------------------
    private string WriteDecodedMusicToTempFile(string assetPath, byte[] playableBytes)
    {
        string tempDirectory = Path.Combine(Path.GetTempPath(), "BulletHellFishing", "MusicCache");
        Directory.CreateDirectory(tempDirectory);

        string fileName = Path.GetFileName(BhfMusicAssetCodec.ToLogicalRelativePath(assetPath));
        if (string.IsNullOrWhiteSpace(fileName))
            fileName = "rbfi_track.ogg";

        string baseName = Path.GetFileNameWithoutExtension(fileName);
        if (string.IsNullOrWhiteSpace(baseName))
            baseName = "rbfi_track";

        string uniqueFileName = $"{baseName}_{Guid.NewGuid():N}.ogg";
        string tempPath = Path.Combine(tempDirectory, uniqueFileName);
        File.WriteAllBytes(tempPath, playableBytes);
        return tempPath;
    }

    // ----------------------------
    // 進行中の処理や再生を停止する。
    // ----------------------------
    private void StopMinigamePlayback()
    {
        this.StopActiveCue();
        this.StopCustomMusic();
    }

    // ----------------------------
    // 進行中の処理や再生を停止する。
    // ----------------------------
    private void StopActiveCue()
    {
        try
        {
            this.activeMinigameCue?.Stop(AudioStopOptions.Immediate);
        }
        catch
        {
        }

        try
        {
            this.activeMinigameCue?.Dispose();
        }
        catch
        {
        }

        this.activeMinigameCue = null;
    }

    // ----------------------------
    // 進行中の処理や再生を停止する。
    // ----------------------------
    private void StopCustomMusic()
    {
        try
        {
            MediaPlayer.Stop();
        }
        catch
        {
        }

        try
        {
            this.customMusicSong?.Dispose();
        }
        catch
        {
        }

        this.customMusicSong = null;

        if (!string.IsNullOrWhiteSpace(this.customMusicTempPath))
        {
            try
            {
                if (File.Exists(this.customMusicTempPath))
                    File.Delete(this.customMusicTempPath);
            }
            catch
            {
            }
        }

        this.customMusicTempPath = null;
    }

    // ----------------------------
    // 指定した効果音を再生できる場合だけ再生する。
    // ----------------------------
    private void TryPlayCue(string cueName)
    {
        if (this.config.SoundEffectsVolume <= 0)
            return;

        if (!this.SoundExists(cueName))
        {
            ModLogger.Debug($"Skipped missing cue '{cueName}'.");
            return;
        }

        try
        {
            if (Game1.playSound(cueName, out ICue cue))
            {
                this.TryApplyCueVolume(cue, this.GetConfiguredVolumePercent(this.config.SoundEffectsVolume, Game1.options.soundVolumeLevel));
            }
        }
        catch (Exception ex)
        {
            ModLogger.Debug($"Failed to play cue '{cueName}': {ex.Message}");
        }
    }

    // ----------------------------
    // 設定値から計算した音量倍率を取得する。
    // ----------------------------
    private float GetConfiguredVolumePercent(int configuredValue, float baseVolume)
    {
        float normalizedBase = Math.Clamp(baseVolume, 0f, 1f);
        float multiplier = Math.Clamp(configuredValue, 0, 100) / 50f;
        return normalizedBase * multiplier * 100f;
    }

    // ----------------------------
    // カスタムBGMの再生音量を取得する。
    // ----------------------------
    private float GetCustomMusicPlaybackVolume()
    {
        float multiplier = Math.Clamp(this.config.MinigameMusicVolume, 0, 100) / 50f;
        return Math.Clamp(Game1.options.musicVolumeLevel * multiplier, 0f, 1f);
    }

    // ----------------------------
    // 再生中のキューに現在の音量設定を反映できる場合だけ適用する。
    // ----------------------------
    private void TryApplyCueVolume(ICue? cue, float volumePercent)
    {
        if (cue is null)
            return;

        try
        {
            cue.SetVariable("Volume", volumePercent);
        }
        catch (Exception ex)
        {
            ModLogger.Debug($"Failed to apply cue volume: {ex.Message}");
        }
    }

    // ----------------------------
    // 復元BGMの現在のロケーションを試み、成功した時だけ返す。
    // ----------------------------
    private void TryRestoreMusicForCurrentLocation()
    {
        try
        {
            if (Game1.currentLocation is not null)
            {
                Game1.currentLocation.checkForMusic(Game1.currentGameTime ?? new Microsoft.Xna.Framework.GameTime());
                return;
            }
        }
        catch (Exception ex)
        {
            ModLogger.Debug($"Failed to restore location music: {ex.Message}");
        }

        try
        {
            Game1.changeMusicTrack("none");
        }
        catch
        {
        }
    }

    // ----------------------------
    // 指定した効果音名がゲーム内で再生可能かどうかを調べる。
    // ----------------------------
    private bool SoundExists(string cueName)
    {
        try
        {
            return Game1.soundBank != null && Game1.soundBank.Exists(cueName);
        }
        catch
        {
            return false;
        }
    }
}
