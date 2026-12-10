using System.Text;

using Monero.Lws.Crypto.Hash;

using NUnit.Framework;

using Org.BouncyCastle.Crypto.Digests;

namespace Monero.Lws.UnitTests.Hash;

public class KeccakTests
{
    [TestCase("", "c5d2460186f7233c927e7db2dcc703c0e500b653ca82273b7bfad8045d85a470")]
    [TestCase("abc", "4e03657aea45a94fc7d47ba826c8d667c0d1e6e33a64a036ec44f58fa12d6c45")]
    public void KnownVectors(string input, string expectedHex) =>
        Assert.That(
            Convert.ToHexString(Keccak.Hash256(Encoding.ASCII.GetBytes(input))).ToLowerInvariant(),
            Is.EqualTo(expectedHex));

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(65)]
    [TestCase(135)]
    [TestCase(136)]
    [TestCase(137)]
    [TestCase(271)]
    [TestCase(272)]
    [TestCase(273)]
    [TestCase(1000)]
    public void MatchesBouncyCastle(int length)
    {
        var data = new byte[length];
        new Random(length).NextBytes(data);

        var expected = new byte[32];
        var bc = new KeccakDigest(256);
        bc.BlockUpdate(data, 0, data.Length);
        bc.DoFinal(expected, 0);

        Assert.That(Keccak.Hash256(data), Is.EqualTo(expected));
    }
}