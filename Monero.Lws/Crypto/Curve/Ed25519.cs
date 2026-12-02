using System.Numerics;

namespace Monero.Lws.Crypto.Curve;

/// <summary>Minimal affine twisted-Edwards math for ed25519. Not constant time; fine for a view key.</summary>
public static class Ed25519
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