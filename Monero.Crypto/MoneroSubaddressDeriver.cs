using System.Buffers.Binary;
using System.Numerics;
using System.Text;

using Org.BouncyCastle.Crypto.Digests;

namespace Monero.Crypto;

public sealed class MoneroSubaddressDeriver
{
    public string Derive(string primaryAddress, string privateViewKeyHex, uint major, uint minor)
    {
        var raw = MoneroBase58.Decode(primaryAddress);
        if (raw.Length != 69)
        {
            throw new ArgumentException("Expected a standard 95-character address.", nameof(primaryAddress));
        }

        if (!Keccak256(raw.AsSpan(0, 65))[..4].AsSpan().SequenceEqual(raw.AsSpan(65, 4)))
        {
            throw new ArgumentException("Address checksum is invalid.", nameof(primaryAddress));
        }

        byte subPrefix = raw[0] switch
        {
            18 => 42,
            53 => 63,
            24 => 36,
            _ => throw new ArgumentException("Not a standard (non-sub, non-integrated) address.")
        };

        var a = Convert.FromHexString(privateViewKeyHex);
        if (a.Length != 32)
        {
            throw new ArgumentException("View key must be 32 bytes.", nameof(privateViewKeyHex));
        }

        var aScalar = new BigInteger(a, isUnsigned: true, isBigEndian: false);

        // The view key must match the address's public view key (also catches wrong key pairs early).
        var publicViewKey = Ed25519.Encode(Ed25519.ScalarMult(Ed25519.G, aScalar));
        if (!publicViewKey.AsSpan().SequenceEqual(raw.AsSpan(33, 32)))
        {
            throw new ArgumentException("View key does not match the address.");
        }

        if (major == 0 && minor == 0)
        {
            return primaryAddress;
        }

        // m = Hs("SubAddr\0" || a || major_le32 || minor_le32)
        var data = new byte[48];
        Encoding.ASCII.GetBytes("SubAddr\0").CopyTo(data, 0);
        a.CopyTo(data, 8);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(40), major);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(44), minor);
        var m = new BigInteger(Keccak256(data), isUnsigned: true, isBigEndian: false) % Ed25519.L;

        // D = B + m*G ; C = a*D
        var spendPub = Ed25519.Decode(raw.AsSpan(1, 32));
        var d = Ed25519.Add(spendPub, Ed25519.ScalarMult(Ed25519.G, m));
        var c = Ed25519.ScalarMult(d, aScalar);

        var result = new byte[69];
        result[0] = subPrefix;
        Ed25519.Encode(d).CopyTo(result, 1);
        Ed25519.Encode(c).CopyTo(result, 33);
        Keccak256(result.AsSpan(0, 65))[..4].CopyTo(result, 65);

        return MoneroBase58.Encode(result);
    }

    private static byte[] Keccak256(ReadOnlySpan<byte> input)
    {
        var digest = new KeccakDigest(256);
        var buf = input.ToArray();
        digest.BlockUpdate(buf, 0, buf.Length);
        var output = new byte[32];
        digest.DoFinal(output, 0);
        return output;
    }
}

/// <summary>Minimal affine twisted-Edwards math for ed25519. Not constant time; fine for a view key.</summary>
internal static class Ed25519
{
    public readonly record struct Point(BigInteger X, BigInteger Y);

    private static readonly BigInteger P = (BigInteger.One << 255) - 19;
    public static readonly BigInteger L =
        (BigInteger.One << 252) + BigInteger.Parse("27742317777372353535851937790883648493");

    private static readonly BigInteger D = Mod(-121665 * Inv(121666));
    private static readonly BigInteger SqrtM1 = BigInteger.ModPow(2, (P - 1) / 4, P);
    private static readonly Point Identity = new(0, 1);

    // Standard base point, encoded: 0x58 followed by 31 x 0x66
    public static readonly Point G =
        Decode(Convert.FromHexString("5866666666666666666666666666666666666666666666666666666666666666"));

    private static BigInteger Mod(BigInteger x)
    {
        var r = x % P;
        return r.Sign < 0 ? r + P : r;
    }

    private static BigInteger Inv(BigInteger x) => BigInteger.ModPow(Mod(x), P - 2, P);

    public static Point Add(Point p, Point q)
    {
        var x1x2 = p.X * q.X % P;
        var y1y2 = p.Y * q.Y % P;
        var dxy = D * x1x2 % P * y1y2 % P;
        var x3 = Mod(p.X * q.Y + q.X * p.Y) * Inv(1 + dxy) % P;
        var y3 = Mod(y1y2 + x1x2) * Inv(Mod(1 - dxy)) % P;
        return new Point(x3, y3);
    }

    public static Point ScalarMult(Point p, BigInteger k)
    {
        var r = Identity;
        for (var i = (int)k.GetBitLength() - 1; i >= 0; i--)
        {
            r = Add(r, r);
            if (!((k >> i).IsEven))
            {
                r = Add(r, p);
            }
        }
        return r;
    }

    public static byte[] Encode(Point p)
    {
        var bytes = new byte[32];
        p.Y.TryWriteBytes(bytes, out _, isUnsigned: true, isBigEndian: false);
        if (!p.X.IsEven)
        {
            bytes[31] |= 0x80;
        }

        return bytes;
    }

    public static Point Decode(ReadOnlySpan<byte> encoded)
    {
        var sign = (encoded[31] & 0x80) != 0;
        var yb = encoded.ToArray();
        yb[31] &= 0x7F;
        var y = new BigInteger(yb, isUnsigned: true, isBigEndian: false);
        if (y >= P)
        {
            throw new ArgumentException("Invalid point encoding.");
        }

        var y2 = y * y % P;
        var x2 = Mod(y2 - 1) * Inv(D * y2 + 1) % P;
        var x = BigInteger.ModPow(x2, (P + 3) / 8, P);
        if (Mod(x * x - x2) != 0)
        {
            x = x * SqrtM1 % P;
        }

        if (Mod(x * x - x2) != 0)
        {
            throw new ArgumentException("Point is not on the curve.");
        }

        if (x.IsEven == sign)
        {
            x = Mod(P - x);
        }

        return new Point(x, y);
    }
}

/// <summary>Monero base58: 8-byte blocks -> 11 chars, last block shorter. No checksum handling here.</summary>
internal static class MoneroBase58
{
    private const string Alphabet = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";
    private static readonly int[] EncodedSizes = { 0, 2, 3, 5, 6, 7, 9, 10, 11 };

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