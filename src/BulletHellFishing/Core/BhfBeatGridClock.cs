// ----------------------------
// BPM と拍分割を受け取り、拍管理の初期状態を作る。
// ----------------------------
using System;

namespace BulletHellFishing.Core;

internal sealed class BhfBeatGridClock
{
    public float Bpm { get; private set; }
    public BhfBeatGridDivision Division { get; private set; }
    public long TotalStepCount { get; private set; }
    public bool DidAdvanceStep { get; private set; }
    public double ElapsedInStepMs { get; private set; }

    // ----------------------------
    // BPM と拍分割を受け取り、拍管理の初期状態を作る。
    // ----------------------------
    public BhfBeatGridClock(float bpm, BhfBeatGridDivision division)
    {
        this.Bpm = MathF.Max(1f, bpm);
        this.Division = division;
        this.Reset();
    }

    public int StepsPerBeat => this.Division switch
    {
        BhfBeatGridDivision.SixteenthBeat => 2,
        _ => 1,
    };

    public int StepsPerBar => this.Division switch
    {
        BhfBeatGridDivision.FourBeat => 4,
        BhfBeatGridDivision.SixteenthBeat => 16,
        _ => 8,
    };

    public double StepIntervalMs => this.Division switch
    {
        BhfBeatGridDivision.FourBeat => 120000d / this.Bpm,
        BhfBeatGridDivision.SixteenthBeat => 30000d / this.Bpm,
        _ => 60000d / this.Bpm,
    };

    public float StepProgress
    {
        get
        {
            double interval = this.StepIntervalMs;
            if (interval <= 0d)
                return 0f;

            return MathUtil.Clamp01((float)(this.ElapsedInStepMs / interval));
        }
    }

    public int CurrentStepInBar => (int)(this.TotalStepCount % this.StepsPerBar);

    public int CurrentStepOneBased => this.CurrentStepInBar + 1;

    public bool IsAccentStep => this.CurrentStepInBar == this.StepsPerBar - 1;

    public float MetronomeTravelProgress
    {
        get
        {
            float progress = this.StepProgress;
            return (this.CurrentStepInBar % 2 == 0)
                ? progress
                : 1f - progress;
        }
    }

    public float MetronomeCenterEmphasis
    {
        get
        {
            float travel = this.MetronomeTravelProgress;
            return 1f - MathF.Abs((travel * 2f) - 1f);
        }
    }

    // ----------------------------
    // BPM と拍分割の設定を現在状態へ反映する。
    // ----------------------------
    public void Configure(float bpm, BhfBeatGridDivision division)
    {
        this.Bpm = MathF.Max(1f, bpm);
        this.Division = division;
        this.Reset();
    }

    // ----------------------------
    // リズムを設定する。
    // ----------------------------
    public void SetRhythm(float bpm, BhfBeatGridDivision division, bool preserveStepPhase = true)
    {
        float preservedPhase = preserveStepPhase ? this.StepProgress : 0f;
        this.Bpm = MathF.Max(1f, bpm);
        this.Division = division;
        this.ElapsedInStepMs = this.StepIntervalMs * preservedPhase;
        this.DidAdvanceStep = false;
        this.TotalStepCount %= this.StepsPerBar;
    }

    // ----------------------------
    // 状態を初期状態へ戻す。
    // ----------------------------
    public void Reset()
    {
        this.TotalStepCount = 0;
        this.DidAdvanceStep = false;
        this.ElapsedInStepMs = 0d;
    }

    // ----------------------------
    // 現在の状態を更新する。
    // ----------------------------
    public void Update(TimeSpan elapsedTime)
    {
        this.DidAdvanceStep = false;
        this.ElapsedInStepMs += Math.Max(0d, elapsedTime.TotalMilliseconds);

        double interval = this.StepIntervalMs;
        if (interval <= 0d)
            return;

        while (this.ElapsedInStepMs >= interval)
        {
            this.ElapsedInStepMs -= interval;
            this.TotalStepCount++;
            this.DidAdvanceStep = true;
        }
    }
}
