// ----------------------------
// 画面上を落下するコインや弾の状態を保持する。
// ----------------------------
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace BulletHellFishing.UI;

internal sealed class BhfFallingOrb
{
    private const float SizeScaleMultiplier = 1.5f;

    private readonly Vector2 spawnPosition;
    private readonly Vector2 targetPosition;
    private readonly float travelDurationMs;
    private readonly float waveAmplitudePx;
    private readonly float curveAmplitudePx;
    private readonly float waveCycles;
    private readonly float curveDirection;
    private readonly Vector2 velocityPerMs;
    private readonly BhfOrbDynamicConfig? dynamicConfig;

    private float assistedHorizontalOffsetPx;
    private Vector2 dynamicCenterPosition;
    private Vector2 dynamicDirection;
    private float dynamicTravelDistancePx;
    private float dynamicHomingTravelDistancePx;
    private float dynamicCurrentSpeedPxPerSecond;
    private float elapsedMs;
    private int dynamicRemainingWallBounces;
    private bool dynamicSplitConsumed;
    private List<BhfFallingOrb>? pendingSpawnedChildren;

    // ----------------------------
    // 落下物の初期位置・速度・見た目を設定して生成する。
    // ----------------------------
    public BhfFallingOrb(Vector2 spawnPosition, Vector2 targetPosition, float travelDurationMs, BhfOrbKind kind, BhfOrbMotionType motionType, double scheduledHitTimeMs, long? hitStep = null, float? waveCyclesOverride = null)
    {
        this.spawnPosition = spawnPosition;
        this.targetPosition = targetPosition;
        this.travelDurationMs = System.MathF.Max(1f, travelDurationMs);
        this.Kind = kind;
        this.MotionType = motionType;
        this.ScheduledHitTimeMs = scheduledHitTimeMs;
        this.HitStep = hitStep;
        this.Radius = (kind == BhfOrbKind.Red ? 11f : 10f) * SizeScaleMultiplier;
        this.waveAmplitudePx = kind == BhfOrbKind.Red ? 28f : 18f;
        this.curveAmplitudePx = kind == BhfOrbKind.Red ? 54f : 26f;
        this.waveCycles = waveCyclesOverride ?? (kind == BhfOrbKind.Red ? 1.45f : 1.0f);
        float horizontalDelta = targetPosition.X - spawnPosition.X;
        this.curveDirection = horizontalDelta >= 0f ? 1f : -1f;
        this.velocityPerMs = (targetPosition - spawnPosition) / this.travelDurationMs;
        this.Position = spawnPosition;
        this.UpdatePosition(0f);
    }

    // ----------------------------
    // 落下物の初期位置・速度・見た目を設定して生成する。
    // ----------------------------
    public BhfFallingOrb(Vector2 spawnPosition, BhfOrbKind kind, BhfOrbMotionType motionType, double scheduledHitTimeMs, BhfOrbDynamicConfig dynamicConfig, long? hitStep = null)
    {
        this.spawnPosition = spawnPosition;
        this.targetPosition = spawnPosition;
        this.travelDurationMs = 1f;
        this.Kind = kind;
        this.MotionType = motionType;
        this.ScheduledHitTimeMs = scheduledHitTimeMs;
        this.HitStep = hitStep;
        this.Radius = (kind == BhfOrbKind.Red ? 11f : 10f) * SizeScaleMultiplier;
        this.waveAmplitudePx = dynamicConfig.WaveAmplitudePx;
        this.curveAmplitudePx = 0f;
        this.waveCycles = 1f;
        this.curveDirection = 1f;
        this.velocityPerMs = Vector2.Zero;
        this.dynamicConfig = dynamicConfig;
        this.dynamicCenterPosition = spawnPosition;
        this.dynamicDirection = NormalizeOrDefault(dynamicConfig.InitialDirection, Vector2.UnitY);
        this.dynamicCurrentSpeedPxPerSecond = dynamicConfig.ResolvedInitialSpeedPxPerSecond;
        this.dynamicRemainingWallBounces = dynamicConfig.RemainingWallBounceCount;
        this.Position = spawnPosition + dynamicConfig.LocalOffset;
    }

    public Vector2 Position { get; private set; }

    public BhfOrbKind Kind { get; }

    public BhfOrbMotionType MotionType { get; }

    public double ScheduledHitTimeMs { get; }

    public long? HitStep { get; }

    public float Radius { get; }

    public int SpawnGeneration { get; set; }

    public bool IsBlue => this.Kind == BhfOrbKind.Blue;

    public bool IsRed => this.Kind == BhfOrbKind.Red;

    public bool IsConsumed => this.dynamicSplitConsumed;

    public bool CanHitPlayer
    {
        get
        {
            if (this.dynamicConfig is null)
                return true;

            return this.elapsedMs >= this.dynamicConfig.HoldDelayMs;
        }
    }

    public bool ShouldDrawSprite
    {
        get
        {
            if (this.dynamicConfig is null)
                return true;

            if (!this.dynamicConfig.HideWhileHolding)
                return true;

            return this.elapsedMs >= this.dynamicConfig.VisibleAfterDelayMs;
        }
    }

    public bool ShouldDrawTelegraph => this.dynamicConfig is not null && this.dynamicConfig.DrawTelegraph && this.elapsedMs < this.dynamicConfig.VisibleAfterDelayMs;

    // ----------------------------
    // 予告線の描画情報を取得できる時だけ返す。
    // ----------------------------
    public bool TryGetTelegraphLine(out Vector2 start, out Vector2 end, out float alpha)
    {
        if (this.dynamicConfig is not null && this.ShouldDrawTelegraph && !this.dynamicConfig.TelegraphUseCircle)
        {
            start = this.dynamicConfig.TelegraphStartPosition;
            end = this.dynamicConfig.TelegraphEndPosition;
            alpha = this.GetTelegraphAlpha();
            return alpha > 0f;
        }

        start = Vector2.Zero;
        end = Vector2.Zero;
        alpha = 0f;
        return false;
    }

    // ----------------------------
    // 予告円の描画情報を取得できる時だけ返す。
    // ----------------------------
    public bool TryGetTelegraphCircle(out Vector2 center, out float radius, out float alpha)
    {
        if (this.dynamicConfig is not null && this.ShouldDrawTelegraph && this.dynamicConfig.TelegraphUseCircle)
        {
            center = this.dynamicConfig.TelegraphCircleCenter;
            radius = this.dynamicConfig.TelegraphCircleRadiusPx;
            alpha = this.GetTelegraphAlpha();
            return radius > 1f && alpha > 0f;
        }

        center = Vector2.Zero;
        radius = 0f;
        alpha = 0f;
        return false;
    }

    // ----------------------------
    // 分裂で生成した子弾一覧を取り出して内部状態を空にする。
    // ----------------------------
    public List<BhfFallingOrb>? ConsumeSpawnedChildren()
    {
        List<BhfFallingOrb>? children = this.pendingSpawnedChildren;
        this.pendingSpawnedChildren = null;
        return children;
    }

    // ----------------------------
    // 画面外かどうかを判定する。
    // ----------------------------
    public bool IsOffscreen(Rectangle bounds, float padding = 24f)
    {
        return this.Position.X + this.Radius < bounds.Left - padding
            || this.Position.X - this.Radius > bounds.Right + padding
            || this.Position.Y + this.Radius < bounds.Top - padding
            || this.Position.Y - this.Radius > bounds.Bottom + padding;
    }

    // ----------------------------
    // 現在の状態を更新する。
    // ----------------------------
    public void Update(float deltaSeconds, Vector2? homingTarget = null, Rectangle? playAreaBounds = null)
    {
        if (this.dynamicConfig is null)
        {
            this.elapsedMs += deltaSeconds * 1000f;
            this.UpdatePosition(MathHelper.Clamp(this.elapsedMs / this.travelDurationMs, 0f, 1f));
            return;
        }

        this.UpdateDynamic(deltaSeconds, homingTarget, playAreaBounds);
    }

    // ----------------------------
    // 命中予定地点まで到達したかを判定する。
    // ----------------------------
    public bool HasReachedHitPoint(float graceMs = 0f)
    {
        if (this.dynamicConfig is not null)
            return false;

        return this.elapsedMs >= this.travelDurationMs + System.MathF.Max(0f, graceMs);
    }

    // ----------------------------
    // 矩形を取得する。
    // ----------------------------
    public Rectangle GetBounds()
    {
        int diameter = (int)System.MathF.Round(this.Radius * 2f);
        return new Rectangle((int)System.MathF.Round(this.Position.X - this.Radius), (int)System.MathF.Round(this.Position.Y - this.Radius), diameter, diameter);
    }

    // ----------------------------
    // バー追従用の横方向補正を速度へ反映する。
    // ----------------------------
    public void ApplyHorizontalAssist(float offsetPx)
    {
        if (offsetPx == 0f)
            return;

        if (this.dynamicConfig is not null)
        {
            this.dynamicCenterPosition = new Vector2(this.dynamicCenterPosition.X + offsetPx, this.dynamicCenterPosition.Y);
            this.Position = new Vector2(this.Position.X + offsetPx, this.Position.Y);
            return;
        }

        this.assistedHorizontalOffsetPx += offsetPx;
        this.Position = new Vector2(this.Position.X + offsetPx, this.Position.Y);
    }

    // ----------------------------
    // 現在の軌道から予想到達X座標を計算できる時だけ返す。
    // ----------------------------
    public bool TryGetProjectedLandingX(out float x)
    {
        if (this.dynamicConfig is not null)
        {
            x = this.Position.X;
            return true;
        }

        x = this.targetPosition.X + this.assistedHorizontalOffsetPx;
        return true;
    }

    // ----------------------------
    // 予告表示に使う透明度を取得する。
    // ----------------------------
    private float GetTelegraphAlpha()
    {
        if (this.dynamicConfig is null || !this.dynamicConfig.DrawTelegraph)
            return 0f;

        float telegraphDurationMs = System.MathF.Max(1f, this.dynamicConfig.VisibleAfterDelayMs);
        if (this.elapsedMs >= telegraphDurationMs)
            return 0f;

        int blinkCount = System.Math.Max(0, this.dynamicConfig.TelegraphBlinkCount);
        if (blinkCount <= 0)
            return 1f;

        float blinkWindowMs = System.MathF.Min(telegraphDurationMs * 0.5f, 300f);
        if (blinkWindowMs <= 1f || this.elapsedMs >= blinkWindowMs)
            return 1f;

        int segmentCount = blinkCount * 2;
        float segmentDurationMs = blinkWindowMs / segmentCount;
        int segmentIndex = System.Math.Min(segmentCount - 1, (int)System.MathF.Floor(this.elapsedMs / System.MathF.Max(1f, segmentDurationMs)));
        return segmentIndex % 2 == 0 ? 1f : 0f;
    }

    // ----------------------------
    // 動的挙動の経過時間に応じて位置と速度を更新する。
    // ----------------------------
    private void UpdateDynamic(float deltaSeconds, Vector2? homingTarget, Rectangle? playAreaBounds)
    {
        BhfOrbDynamicConfig config = this.dynamicConfig!;
        float deltaMs = System.MathF.Max(0f, deltaSeconds * 1000f);
        float previousElapsedMs = this.elapsedMs;
        this.elapsedMs += deltaMs;

        float previousMovingMs = System.MathF.Max(0f, previousElapsedMs - config.HoldDelayMs);
        float currentMovingMs = System.MathF.Max(0f, this.elapsedMs - config.HoldDelayMs);
        float movingDeltaMs = currentMovingMs - previousMovingMs;

        if (movingDeltaMs > 0f)
        {
            float movingDeltaSeconds = movingDeltaMs / 1000f;
            float turnRatio = this.UpdateDynamicDirection(movingDeltaSeconds, homingTarget, out bool homingActive);
            this.UpdateDynamicSpeed(movingDeltaSeconds, turnRatio);

            float moveDistance = this.dynamicCurrentSpeedPxPerSecond * movingDeltaSeconds;
            this.dynamicCenterPosition += this.dynamicDirection * moveDistance;
            this.dynamicTravelDistancePx += moveDistance;
            if (homingActive)
                this.dynamicHomingTravelDistancePx += moveDistance;

            if (config.EnableWallBounce && playAreaBounds.HasValue)
                this.ApplyWallBounce(playAreaBounds.Value);

            this.TrySplit();
        }

        float movingElapsedSeconds = currentMovingMs / 1000f;
        Vector2 basePosition = this.dynamicCenterPosition;
        Vector2 localOffset = config.LocalOffset;
        if (localOffset != Vector2.Zero && config.RotationSpeedDegPerSecond != 0f)
        {
            float rotationRad = MathHelper.ToRadians(config.RotationPhaseOffsetDeg + (config.RotationSpeedDegPerSecond * movingElapsedSeconds));
            localOffset = Rotate(localOffset, rotationRad);
        }

        Vector2 position = basePosition + localOffset;
        if (this.MotionType == BhfOrbMotionType.Wavy && config.WaveAmplitudePx > 0f)
        {
            Vector2 perpendicular = new(-this.dynamicDirection.Y, this.dynamicDirection.X);
            float phase = MathHelper.ToRadians(config.WavePhaseOffsetDeg) + (movingElapsedSeconds * config.WaveCyclesPerSecond * MathHelper.TwoPi);
            position += perpendicular * (System.MathF.Sin(phase) * config.WaveAmplitudePx);
        }

        this.Position = position;
    }

    // ----------------------------
    // 動的挙動の進行に応じて移動方向を更新する。
    // ----------------------------
    private float UpdateDynamicDirection(float deltaSeconds, Vector2? homingTarget, out bool homingActive)
    {
        homingActive = false;
        BhfOrbDynamicConfig config = this.dynamicConfig!;
        float turnRatio = 0f;

        if (config.ConstantTurnRateDegPerSecond != 0f)
        {
            float constantTurn = MathHelper.ToRadians(config.ConstantTurnRateDegPerSecond) * deltaSeconds;
            float currentAngle = System.MathF.Atan2(this.dynamicDirection.Y, this.dynamicDirection.X);
            currentAngle += constantTurn;
            this.dynamicDirection = new Vector2(System.MathF.Cos(currentAngle), System.MathF.Sin(currentAngle));
            turnRatio = MathHelper.Clamp(System.MathF.Abs(constantTurn) / MathHelper.ToRadians(720f), 0f, 1f);
        }

        if (!config.HomingEnabled || !homingTarget.HasValue)
            return turnRatio;

        if (config.MaxHomingTravelDistancePx <= 0f)
            return turnRatio;

        if (this.dynamicHomingTravelDistancePx >= config.MaxHomingTravelDistancePx)
            return turnRatio;

        if (this.dynamicTravelDistancePx < config.HomingStartDelayDistancePx)
            return turnRatio;

        if (Vector2.Distance(this.dynamicCenterPosition, config.HomingOriginPosition) < config.HomingIgnoreRadiusPx)
            return turnRatio;

        Vector2 toTarget = homingTarget.Value - this.dynamicCenterPosition;
        float distanceToTarget = toTarget.Length();
        if (distanceToTarget <= 0.001f)
            return turnRatio;

        float maxTurnRadians = MathHelper.ToRadians(config.TurnRateDegPerSecond) * deltaSeconds;
        if (maxTurnRadians <= 0f)
            return turnRatio;

        homingActive = true;

        Vector2 desiredDirection = toTarget / distanceToTarget;
        Vector2 fromNormalized = NormalizeOrDefault(this.dynamicDirection, Vector2.UnitY);
        Vector2 toNormalized = NormalizeOrDefault(desiredDirection, fromNormalized);

        float fromAngle = System.MathF.Atan2(fromNormalized.Y, fromNormalized.X);
        float toAngle = System.MathF.Atan2(toNormalized.Y, toNormalized.X);
        float requestedDelta = WrapAngle(toAngle - fromAngle);
        float appliedDelta = MathHelper.Clamp(requestedDelta, -maxTurnRadians, maxTurnRadians);

        float resultAngle = fromAngle + appliedDelta;
        this.dynamicDirection = new Vector2(System.MathF.Cos(resultAngle), System.MathF.Sin(resultAngle));

        float requestedAbs = System.MathF.Abs(requestedDelta);
        if (requestedAbs <= 0.0001f || maxTurnRadians <= 0.0001f)
            return turnRatio;

        return System.MathF.Max(turnRatio, MathHelper.Clamp(System.MathF.Abs(appliedDelta) / maxTurnRadians, 0f, 1f));
    }

    // ----------------------------
    // 動的挙動の進行に応じて移動速度を更新する。
    // ----------------------------
    private void UpdateDynamicSpeed(float deltaSeconds, float turnRatio)
    {
        BhfOrbDynamicConfig config = this.dynamicConfig!;
        float maxSpeed = System.MathF.Max(0f, config.MaxSpeedPxPerSecond);
        if (maxSpeed <= 0f)
        {
            this.dynamicCurrentSpeedPxPerSecond = 0f;
            return;
        }

        float targetSpeed = maxSpeed;
        float speedControlFactor = config.SpeedControlFactor;
        if (speedControlFactor > 0f)
        {
            float slowdownRatio = 0.8f * speedControlFactor * MathHelper.Clamp(turnRatio, 0f, 1f);
            targetSpeed = maxSpeed * (1f - slowdownRatio);
        }

        float acceleration = System.MathF.Max(0f, config.AccelerationPxPerSecondSquared);
        if (acceleration <= 0f)
        {
            this.dynamicCurrentSpeedPxPerSecond = MathHelper.Clamp(targetSpeed, maxSpeed * config.MinSpeedFactor, maxSpeed);
            return;
        }

        float delta = targetSpeed - this.dynamicCurrentSpeedPxPerSecond;
        float step = acceleration * deltaSeconds;
        if (System.MathF.Abs(delta) <= step)
            this.dynamicCurrentSpeedPxPerSecond = targetSpeed;
        else
            this.dynamicCurrentSpeedPxPerSecond += System.MathF.Sign(delta) * step;

        float minSpeed = maxSpeed * config.MinSpeedFactor;
        this.dynamicCurrentSpeedPxPerSecond = MathHelper.Clamp(this.dynamicCurrentSpeedPxPerSecond, minSpeed, maxSpeed);
    }

    // ----------------------------
    // 分裂条件を満たす時だけ子弾を生成する。
    // ----------------------------
    private void TrySplit()
    {
        BhfOrbDynamicConfig config = this.dynamicConfig!;
        if (!config.SplitEnabled || this.dynamicSplitConsumed || this.dynamicTravelDistancePx < config.SplitDistancePx)
            return;

        int childCount = System.Math.Max(2, config.SplitChildCount);
        float spread = System.Math.Max(0f, config.SplitSpreadDeg);
        float baseAngle = System.MathF.Atan2(this.dynamicDirection.Y, this.dynamicDirection.X);
        this.pendingSpawnedChildren = new List<BhfFallingOrb>(childCount);
        for (int i = 0; i < childCount; i++)
        {
            float t = childCount <= 1 ? 0.5f : i / (float)(childCount - 1);
            float offsetDeg = MathHelper.Lerp(-spread * 0.5f, spread * 0.5f, t);
            float childAngle = baseAngle + MathHelper.ToRadians(offsetDeg);
            Vector2 childDirection = new(System.MathF.Cos(childAngle), System.MathF.Sin(childAngle));
            BhfOrbDynamicConfig childConfig = new()
            {
                InitialDirection = childDirection,
                MaxSpeedPxPerSecond = System.MathF.Max(1f, config.MaxSpeedPxPerSecond * System.MathF.Max(0.1f, config.SplitChildSpeedFactor)),
                InitialSpeedPxPerSecond = System.MathF.Max(1f, this.dynamicCurrentSpeedPxPerSecond * System.MathF.Max(0.1f, config.SplitChildSpeedFactor)),
                AccelerationPxPerSecondSquared = config.AccelerationPxPerSecondSquared,
                HoldDelayMs = 0f,
                WaveAmplitudePx = 0f,
                HomingEnabled = config.HomingEnabled,
                HomingStrength = config.HomingStrength,
                HomingDurationPercent = config.HomingDurationPercent,
                HomingReferenceDistancePx = config.HomingReferenceDistancePx,
                HomingOriginPosition = this.dynamicCenterPosition,
                HomingStartDelayDistancePx = 0f,
                HomingIgnoreRadiusPx = config.HomingIgnoreRadiusPx,
                HomingSpeedControl = config.HomingSpeedControl,
                ConstantTurnRateDegPerSecond = 0f,
                EnableWallBounce = config.EnableWallBounce,
                RemainingWallBounceCount = config.RemainingWallBounceCount,
            };
            BhfFallingOrb child = new(this.dynamicCenterPosition, this.Kind, BhfOrbMotionType.Angled, this.ScheduledHitTimeMs, childConfig, this.HitStep)
            {
                SpawnGeneration = this.SpawnGeneration,
            };
            this.pendingSpawnedChildren.Add(child);
        }

        this.dynamicSplitConsumed = true;
    }

    // ----------------------------
    // 壁に当たった時の反射方向を反映する。
    // ----------------------------
    private void ApplyWallBounce(Rectangle bounds)
    {
        if (this.dynamicRemainingWallBounces == 0)
            return;

        bool bounced = false;
        Vector2 direction = this.dynamicDirection;
        float minX = bounds.Left + this.Radius;
        float maxX = bounds.Right - this.Radius;
        float minY = bounds.Top + this.Radius;
        float maxY = bounds.Bottom - this.Radius;

        if ((this.dynamicCenterPosition.X <= minX && direction.X < 0f) || (this.dynamicCenterPosition.X >= maxX && direction.X > 0f))
        {
            direction.X *= -1f;
            this.dynamicCenterPosition.X = MathHelper.Clamp(this.dynamicCenterPosition.X, minX, maxX);
            bounced = true;
        }

        if ((this.dynamicCenterPosition.Y <= minY && direction.Y < 0f) || (this.dynamicCenterPosition.Y >= maxY && direction.Y > 0f))
        {
            direction.Y *= -1f;
            this.dynamicCenterPosition.Y = MathHelper.Clamp(this.dynamicCenterPosition.Y, minY, maxY);
            bounced = true;
        }

        if (!bounced)
            return;

        this.dynamicDirection = NormalizeOrDefault(direction, this.dynamicDirection);
        if (this.dynamicRemainingWallBounces > 0)
            this.dynamicRemainingWallBounces--;
    }

    // ----------------------------
    // 現在速度に応じて落下物の位置を更新する。
    // ----------------------------
    private void UpdatePosition(float progress)
    {
        float y = MathHelper.Lerp(this.spawnPosition.Y, this.targetPosition.Y, progress);
        float baseX = MathHelper.Lerp(this.spawnPosition.X, this.targetPosition.X, progress);
        float x = baseX;

        if (this.elapsedMs > this.travelDurationMs)
        {
            float extraMs = this.elapsedMs - this.travelDurationMs;

            if (this.IsRed)
            {
                Vector2 continued = this.targetPosition + (this.velocityPerMs * extraMs);
                continued.X += this.assistedHorizontalOffsetPx;
                this.Position = continued;
                return;
            }

            if (this.IsBlue)
            {
                float continuedY = this.targetPosition.Y + (this.velocityPerMs.Y * extraMs);
                this.Position = new Vector2(this.targetPosition.X + this.assistedHorizontalOffsetPx, continuedY);
                return;
            }
        }

        switch (this.MotionType)
        {
            case BhfOrbMotionType.Straight:
                x = this.spawnPosition.X;
                break;
            case BhfOrbMotionType.Angled:
                x = baseX;
                break;
            case BhfOrbMotionType.Wavy:
            {
                float envelope = System.MathF.Sin(progress * System.MathF.PI);
                x = baseX + (System.MathF.Sin(progress * System.MathF.PI * 2f * this.waveCycles) * this.waveAmplitudePx * envelope);
                break;
            }
            case BhfOrbMotionType.Curved:
            {
                float arc = 4f * progress * (1f - progress);
                x = baseX + (this.curveDirection * this.curveAmplitudePx * arc);
                break;
            }
        }

        this.Position = new Vector2(x + this.assistedHorizontalOffsetPx, y);
    }

    // ----------------------------
    // 指定角度だけベクトルを回転させる。
    // ----------------------------
    private static Vector2 Rotate(Vector2 value, float radians)
    {
        float cos = System.MathF.Cos(radians);
        float sin = System.MathF.Sin(radians);
        return new Vector2((value.X * cos) - (value.Y * sin), (value.X * sin) + (value.Y * cos));
    }

    // ----------------------------
    // 値が範囲内へ収まるよう折り返す。
    // ----------------------------
    private static float WrapAngle(float radians)
    {
        while (radians <= -System.MathF.PI)
            radians += MathHelper.TwoPi;
        while (radians > System.MathF.PI)
            radians -= MathHelper.TwoPi;
        return radians;
    }

    // ----------------------------
    // 既定の落下物名の表記ゆれや未指定値を補正する。
    // ----------------------------
    private static Vector2 NormalizeOrDefault(Vector2 value, Vector2 fallback)
    {
        if (value.LengthSquared() <= 0.000001f)
            return fallback;
        value.Normalize();
        return value;
    }
}
