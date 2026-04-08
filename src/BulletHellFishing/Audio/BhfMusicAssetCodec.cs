// ----------------------------
// 必要な初期値を設定してBhfBGMアセットコーデックを初期化する。
// ----------------------------
using System;
using System.IO;
using System.Text;

namespace BulletHellFishing.Audio;

internal static class BhfMusicAssetCodec
{
    public const string EncodedExtension = ".rbgm";

    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("RBGM");
    private static readonly byte[] XorKey = new byte[]
    {
        0x52, 0x42, 0x46, 0x49, 0x2D, 0x4D, 0x55, 0x53,
        0x49, 0x43, 0x2D, 0x4B, 0x45, 0x59,
    };

    // ----------------------------
    // エンコード済みパスかどうかを判定する。
    // ----------------------------
    public static bool IsEncodedPath(string path)
    {
        return path.EndsWith(EncodedExtension, StringComparison.OrdinalIgnoreCase);
    }

    // ----------------------------
    // 保存用に変換された音楽データを通常のバイト列へ戻す。
    // ----------------------------
    public static byte[] Decode(byte[] source)
    {
        if (!IsEncodedContent(source))
            return source;

        int offset = Magic.Length + 1;
        byte[] result = new byte[source.Length - offset];
        for (int i = 0; i < result.Length; i++)
            result[i] = (byte)(source[offset + i] ^ XorKey[i % XorKey.Length]);

        return result;
    }

    // ----------------------------
    // エンコード済み内容かどうかを判定する。
    // ----------------------------
    public static bool IsEncodedContent(byte[] source)
    {
        if (source.Length < Magic.Length + 1)
            return false;

        for (int i = 0; i < Magic.Length; i++)
        {
            if (source[i] != Magic[i])
                return false;
        }

        return source[Magic.Length] == 1;
    }

    // ----------------------------
    // 音楽アセット用の拡張子を付けた相対パスへ変換する。
    // ----------------------------
    public static string ToEncodedRelativePath(string relativePath)
    {
        string normalized = relativePath.Replace('\\', '/');
        return normalized.EndsWith(EncodedExtension, StringComparison.OrdinalIgnoreCase)
            ? normalized
            : normalized + EncodedExtension;
    }

    // ----------------------------
    // 音楽アセット用の拡張子を外した相対パスへ変換する。
    // ----------------------------
    public static string ToLogicalRelativePath(string relativePath)
    {
        string normalized = relativePath.Replace('\\', '/');
        return normalized.EndsWith(EncodedExtension, StringComparison.OrdinalIgnoreCase)
            ? normalized[..^EncodedExtension.Length]
            : normalized;
    }
}
