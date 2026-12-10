using Monero.Lws.Crypto.Addresses;

using NUnit.Framework;

namespace Monero.Lws.UnitTests.Addresses;

public class MoneroBase58Tests
{
    // testnet
    private const string PrimaryAddress =
        "9twvNkneFsXe3rrrhvjEvsXjUv4fC6oj45WGYy7ihVagJz4tGunErYXimL5JjKWGjqT1vp6jqYc7RS9S5xXCCsrPRcnHQn8";

    [TestCase("00", "11")]
    [TestCase("01", "12")]
    [TestCase("3A", "21")]
    [TestCase("FF", "5Q")]
    public void EncodesSingleByteVectors(string hex, string expected) =>
        Assert.That(MoneroBase58.Encode(Convert.FromHexString(hex)), Is.EqualTo(expected));

    [TestCase("11", "00")]
    [TestCase("12", "01")]
    [TestCase("21", "3A")]
    [TestCase("5Q", "FF")]
    public void DecodesSingleByteVectors(string encoded, string expectedHex) =>
        Assert.That(MoneroBase58.Decode(encoded), Is.EqualTo(Convert.FromHexString(expectedHex)));

    [Test]
    public void FullZeroBlockIsElevenOnes() =>
        Assert.That(MoneroBase58.Encode(new byte[8]), Is.EqualTo("11111111111"));

    [Test]
    public void EmptyRoundTrips()
    {
        Assert.That(MoneroBase58.Encode([]), Is.EqualTo(""));
        Assert.That(MoneroBase58.Decode(""), Is.Empty);
    }

    [TestCase(1, 2)]
    [TestCase(2, 3)]
    [TestCase(3, 5)]
    [TestCase(4, 6)]
    [TestCase(5, 7)]
    [TestCase(6, 9)]
    [TestCase(7, 10)]
    [TestCase(8, 11)]
    [TestCase(9, 13)]
    [TestCase(69, 95)]
    public void EncodedLengthIsFixedPerByteCount(int bytes, int chars)
    {
        var data = Enumerable.Repeat((byte)0xFF, bytes).ToArray();
        Assert.That(MoneroBase58.Encode(data), Has.Length.EqualTo(chars));
    }

    [Test]
    public void LeadingZeroBytesArePreserved()
    {
        var data = new byte[] { 0, 0, 0, 1, 2, 3, 4, 5, 0, 0, 7 };
        Assert.That(MoneroBase58.Decode(MoneroBase58.Encode(data)), Is.EqualTo(data));
    }

    [Test]
    public void RealAddressDecodesTo69BytesAndReEncodesIdentically()
    {
        var raw = MoneroBase58.Decode(PrimaryAddress);

        Assert.That(raw, Has.Length.EqualTo(69));
        Assert.That(raw[0], Is.EqualTo(53)); // testnet standard prefix
        Assert.That(MoneroBase58.Encode(raw), Is.EqualTo(PrimaryAddress));
    }

    [TestCase(1)]
    [TestCase(7)]
    [TestCase(8)]
    [TestCase(9)]
    [TestCase(16)]
    [TestCase(17)]
    [TestCase(69)]
    [TestCase(100)]
    [TestCase(257)]
    public void RandomDataRoundTrips(int length)
    {
        var data = new byte[length];
        new Random(length).NextBytes(data);

        Assert.That(MoneroBase58.Decode(MoneroBase58.Encode(data)), Is.EqualTo(data));
    }

    // Valid encoded lengths mod 11 are 0,2,3,5,6,7,9,10; so 1, 4 and 8 are impossible.
    [TestCase("1")]
    [TestCase("1111")]
    [TestCase("11111111")]
    [TestCase("111111111111")] // 12 = 11 + 1
    public void InvalidLengthIsRejected(string input) =>
        Assert.Throws<ArgumentException>(() => MoneroBase58.Decode(input));

    // '0', 'O', 'I', 'l' are not in the Monero base58 alphabet.
    [TestCase("0a")]
    [TestCase("Oa")]
    [TestCase("Ia")]
    [TestCase("la")]
    [TestCase("1 ")]
    public void InvalidCharacterIsRejected(string input) =>
        Assert.Throws<ArgumentException>(() => MoneroBase58.Decode(input));

    [Test]
    public void BlockOverflowIsRejected()
    {
        // "zz" = 57*58 + 57 = 3363, which does not fit in 1 byte.
        Assert.Throws<ArgumentException>(() => MoneroBase58.Decode("zz"));

        // 11 x 'z' exceeds 2^64 for a full 8-byte block.
        Assert.Throws<ArgumentException>(() => MoneroBase58.Decode(new string('z', 11)));
    }
}