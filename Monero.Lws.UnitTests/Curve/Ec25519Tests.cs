using System.Numerics;

using Monero.Lws.Crypto.Curve;

using NUnit.Framework;

namespace Monero.Lws.UnitTests.Curve;

public class Ed25519Tests
{
    private static readonly BigInteger P = (BigInteger.One << 255) - 19;

    private static byte[] EncodeY(BigInteger y)
    {
        var bytes = new byte[32];
        Assert.That(y.TryWriteBytes(bytes, out _, isUnsigned: true), Is.True);
        return bytes;
    }

    [Test]
    public void DecodeYGreaterOrEqualPThrows()
    {
        Assert.That(() => Ed25519.Decode(EncodeY(P)),
            Throws.TypeOf<ArgumentException>().With.Message.EqualTo("Invalid point encoding."));
    }

    [Test]
    public void DecodePointNotOnCurveThrows()
    {
        // y = 2 has no matching x on the curve
        Assert.That(() => Ed25519.Decode(EncodeY(2)),
            Throws.TypeOf<ArgumentException>().With.Message.EqualTo("Point is not on the curve."));
    }

    [Test]
    public void EncodeDecodeRoundTripsBasePoint()
    {
        const string gHex = "5866666666666666666666666666666666666666666666666666666666666666";
        var encoded = Ed25519.Encode(Ed25519.G);

        Assert.That(Convert.ToHexString(encoded).ToLowerInvariant(), Is.EqualTo(gHex));
        Assert.That(Ed25519.Decode(encoded), Is.EqualTo(Ed25519.G));
    }
}