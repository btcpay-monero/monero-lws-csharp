using System.Numerics;

using Monero.Lws.Crypto.Curve;

using Xunit;

namespace Monero.Lws.UnitTests.Curve;

public class Ed25519Tests
{
    private static readonly BigInteger P = (BigInteger.One << 255) - 19;

    private static byte[] EncodeY(BigInteger y)
    {
        var bytes = new byte[32];
        Assert.True(y.TryWriteBytes(bytes, out _, isUnsigned: true, isBigEndian: false));
        return bytes;
    }

    [Fact]
    public void DecodeYGreaterOrEqualPThrows()
    {
        var ex = Assert.Throws<ArgumentException>(() => Ed25519.Decode(EncodeY(P)));
        Assert.Equal("Invalid point encoding.", ex.Message);
    }

    [Fact]
    public void DecodePointNotOnCurveThrows()
    {
        // y = 2 has no matching x on the curve
        var ex = Assert.Throws<ArgumentException>(() => Ed25519.Decode(EncodeY(2)));
        Assert.Equal("Point is not on the curve.", ex.Message);
    }

    [Fact]
    public void EncodeDecodeRoundTripsBasePoint()
    {
        const string gHex = "5866666666666666666666666666666666666666666666666666666666666666";
        var encoded = Ed25519.Encode(Ed25519.G);

        Assert.Equal(gHex, Convert.ToHexString(encoded).ToLowerInvariant());
        Assert.Equal(Ed25519.G, Ed25519.Decode(encoded));
    }
}