using System.Numerics;
using System.Text;

namespace Monero.Lws.Crypto.Addresses;

public static class MoneroBase58
{
    private const string Alphabet = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";
    private static readonly int[] EncodedSizes = [0, 2, 3, 5, 6, 7, 9, 10, 11];

    public static string Encode(byte[] data)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < data.Length; i += 8)
        {
            var block = data.AsSpan(i, Math.Min(8, data.Length - i));
            var num = new BigInteger(block, isUnsigned: true, isBigEndian: true);
            var chars = new char[EncodedSizes[block.Length]];
            Array.Fill(chars, Alphabet[0]);
            for (var j = chars.Length - 1; j >= 0 && num > 0; j--)
            {
                chars[j] = Alphabet[(int)(num % 58)];
                num /= 58;
            }

            sb.Append(chars);
        }

        return sb.ToString();
    }

    public static byte[] Decode(string s)
    {
        var fullBlocks = s.Length / 11;
        var lastBytes = Array.IndexOf(EncodedSizes, s.Length % 11);
        if (lastBytes < 0)
        {
            throw new ArgumentException("Invalid base58 length.");
        }

        var result = new byte[fullBlocks * 8 + lastBytes];
        for (var i = 0; i < fullBlocks; i++)
        {
            DecodeBlock(s.AsSpan(i * 11, 11), result.AsSpan(i * 8, 8));
        }

        if (lastBytes > 0)
        {
            DecodeBlock(s.AsSpan(fullBlocks * 11), result.AsSpan(fullBlocks * 8, lastBytes));
        }

        return result;
    }

    private static void DecodeBlock(ReadOnlySpan<char> chars, Span<byte> dest)
    {
        BigInteger num = 0;
        foreach (var c in chars)
        {
            var idx = Alphabet.IndexOf(c);
            if (idx < 0)
            {
                throw new ArgumentException($"Invalid base58 character '{c}'.");
            }

            num = num * 58 + idx;
        }

        if (num >= BigInteger.One << (8 * dest.Length))
        {
            throw new ArgumentException("Base58 block overflow.");
        }

        var bytes = num.ToByteArray(isUnsigned: true, isBigEndian: true);
        dest.Clear();
        bytes.CopyTo(dest[^bytes.Length..]);
    }
}