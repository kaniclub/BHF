// ----------------------------
// 現在の遭遇設定から決まるコインや弾の動的な調整値を保持する。
// ----------------------------
using Microsoft.Xna.Framework;

namespace BulletHellFishing.UI;

internal sealed class BhfOrbDynamicConfig
{
    public Vector2 InitialDirection { get; init; } = Vector2.UnitY;

    public float MaxSpeedPxPerSecond { get; init; } = 240f;

    public float InitialSpeedPxPerSecond { get; init; } = -1f;

    public float AccelerationPxPerSecondSquared { get; init; }

    public float HoldDelayMs { get; init; }

    public float VisibleAfterDelayMs { get; init; }

    public float WaveAmplitudePx { get; init; }

    public float WaveCyclesPerSecond { get; init; } = 1f;

    public float WavePhaseOffsetDeg { get; init; }

    public bool HomingEnabled { get; init; }

    public float HomingStrength { get; init; }

    public float HomingDurationPercent { get; init; }

    public float HomingReferenceDistancePx { get; init; }

    public Vector2 HomingOriginPosition { get; init; } = Vector2.Zero;

    public float HomingStartDelayDistancePx { get; init; }

    public float HomingIgnoreRadiusPx { get; init; }

    public float HomingSpeedControl { get; init; }

    public Vector2 LocalOffset { get; init; } = Vector2.Zero;

    public float RotationSpeedDegPerSecond { get; init; }

    public float RotationPhaseOffsetDeg { get; init; }

    public bool PreserveFormation { get; init; }

    public float ConstantTurnRateDegPerSecond { get; init; }

    public bool EnableWallBounce { get; init; }

    public int RemainingWallBounceCount { get; init; }

    public bool DrawTelegraph { get; init; }

    public bool HideWhileHolding { get; init; }

    public Vector2 TelegraphStartPosition { get; init; } = Vector2.Zero;

    public Vector2 TelegraphEndPosition { get; init; } = Vector2.Zero;

    public bool TelegraphUseCircle { get; init; }

    public Vector2 TelegraphCircleCenter { get; init; } = Vector2.Zero;

    public float TelegraphCircleRadiusPx { get; init; }

    public int TelegraphBlinkCount { get; init; } = 3;

    public bool SplitEnabled { get; init; }

    public float SplitDistancePx { get; init; }

    public int SplitChildCount { get; init; }

    public float SplitSpreadDeg { get; init; }

    public float SplitChildSpeedFactor { get; init; } = 1f;

    public float TurnRateDegPerSecond => MathHelper.Lerp(0f, 1080f, MathHelper.Clamp(this.HomingStrength / 100f, 0f, 1f));

    public float MaxHomingTravelDistancePx => MathF.Max(0f, this.HomingReferenceDistancePx) * MathHelper.Clamp(this.HomingDurationPercent / 100f, 0f, 1f);

    public float SpeedControlFactor => MathHelper.Clamp(this.HomingSpeedControl / 100f, 0f, 1f);

    public float MinSpeedFactor => MathHelper.Lerp(1f, 0.2f, this.SpeedControlFactor);

    public float ResolvedInitialSpeedPxPerSecond
    {
        get
        {
            float max = MathF.Max(0f, this.MaxSpeedPxPerSecond);
            if (this.InitialSpeedPxPerSecond < 0f)
                return max;
            return MathHelper.Clamp(this.InitialSpeedPxPerSecond, 0f, max);
        }
    }
}
