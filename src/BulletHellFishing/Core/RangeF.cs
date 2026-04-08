// ----------------------------
// 小数値の最小値と最大値を 1 組で扱うための範囲データを定義する。
// ----------------------------
namespace BulletHellFishing.Core;

internal readonly record struct RangeF(float Min, float Max)
{
    // ----------------------------
    // 値が範囲外に出ないよう補正する。
    // ----------------------------
    public float Clamp(float value)
    {
        return Math.Clamp(value, Min, Max);
    }

    public float Length => Max - Min;

    // ----------------------------
    // 指定した値が対象の範囲や一覧に含まれているかを調べる。
    // ----------------------------
    public bool Contains(float value)
    {
        return value >= Min && value <= Max;
    }
}
