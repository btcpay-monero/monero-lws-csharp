using System.Text;

using Monero.Lws.Crypto.Hash;

using Org.BouncyCastle.Crypto.Digests;

using Xunit;

namespace Monero.Lws.UnitTests.Hash;

public class KeccakTests
{
    [Theory]
    [InlineData("", "c5d2460186f7233c927e7db2dcc703c0e500b653ca82273b7bfad8045d85a470")]
    [InlineData("abc", "4e03657aea45a94fc7d47ba826c8d667c0d1e6e33a64a036ec44f58fa12d6c45")]
    public void KnownVectors(string input, string expectedHex) =>
        Assert.Equal(expectedHex, Convert.ToHexString(Keccak.Hash256(Encoding.ASCII.GetBytes(input))).ToLowerInvariant());

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(65)]
    [InlineData(135)]
    [InlineData(136)]
    [InlineData(137)]
    [InlineData(271)]
    [InlineData(272)]
    [InlineData(273)]
    [InlineData(1000)]
    public void MatchesBouncyCastle(int length)
    {
        var data = new byte[length];
        new Random(length).NextBytes(data);

        var expected = new byte[32];
        var bc = new KeccakDigest(256);
        bc.BlockUpdate(data, 0, data.Length);
        bc.DoFinal(expected, 0);

        Assert.Equal(expected, Keccak.Hash256(data));
    }
}