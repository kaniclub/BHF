// ----------------------------
// 見た目や音声に使う定義データの読み込み形式を定義する。
// ----------------------------
using System.Collections.Generic;

namespace BulletHellFishing.Data;

internal sealed class BhfWeightedMotionReference
{
    public string MotionId { get; set; } = string.Empty;

    public int Weight { get; set; } = 1;
}
