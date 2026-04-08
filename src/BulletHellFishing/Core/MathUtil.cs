// ----------------------------
// ミニゲームの移動や補間で使う共通の数値計算をまとめる。
// ----------------------------
using Microsoft.Xna.Framework;

namespace BulletHellFishing.Core;

internal static class MathUtil
{
    // ----------------------------
    // 値が範囲外に出ないよう補正する。
    // ----------------------------
    public static float Clamp01(float value)
    {
        return Math.Clamp(value, 0f, 1f);
    }

    // ----------------------------
    // 2つの値の間を指定した割合で補間する。
    // ----------------------------
    public static float Lerp(float start, float end, float amount)
    {
        return MathHelper.Lerp(start, end, Clamp01(amount));
    }

    // ----------------------------
    // 2つの値の間を指定した割合で補間する。
    // ----------------------------
    public static Vector2 Lerp(Vector2 start, Vector2 end, float amount)
    {
        return Vector2.Lerp(start, end, Clamp01(amount));
    }

    // ----------------------------
    // 補間用の値が終盤でゆっくり変化するように補正する。
    // ----------------------------
    public static float EaseOutCubic(float value)
    {
        float t = Clamp01(value);
        float inv = 1f - t;
        return 1f - (inv * inv * inv);
    }

    // ----------------------------
    // 指定した値が範囲内のどの位置にあるかを 0〜1 で求める。
    // ----------------------------
    public static float InverseLerp(float start, float end, float value)
    {
        if (MathF.Abs(end - start) < float.Epsilon)
            return 0f;

        return Clamp01((value - start) / (end - start));
    }

    // ----------------------------
    // 値がほぼ 0 とみなせる範囲にあるかを判定する。
    // ----------------------------
    public static bool NearlyZero(float value, float epsilon = 0.001f)
    {
        return MathF.Abs(value) <= epsilon;
    }

    // ----------------------------
    // 値の符号を返し、ほぼ 0 の時は 0 を返す。
    // ----------------------------
    public static float SignOrZero(float value, float epsilon = 0.001f)
    {
        if (NearlyZero(value, epsilon))
            return 0f;

        return MathF.Sign(value);
    }
}
