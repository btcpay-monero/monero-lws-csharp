using Monero.Lws.Crypto.Addresses;

using Xunit;

namespace Monero.Lws.UnitTests.Addresses;

public class MoneroBase58Tests
{
    // testnet
    private const string PrimaryAddress =
        "9twvNkneFsXe3rrrhvjEvsXjUv4fC6oj45WGYy7ihVagJz4tGunErYXimL5JjKWGjqT1vp6jqYc7RS9S5xXCCsrPRcnHQn8";

    [Theory]
    [InlineData("00", "11")]
    [InlineData("01", "12")]
    [InlineData("3A", "21")]
    [InlineData("FF", "5Q")]
    public void EncodesSingleByteVectors(string hex, string expected) =>
        Assert.Equal(expected, MoneroBase58.Encode(Convert.FromHexString(hex)));

    [Theory]
    [InlineData("11", "00")]
    [InlineData("12", "01")]
    [InlineData("21", "3A")]
    [InlineData("5Q", "FF")]
    public void DecodesSingleByteVectors(string encoded, string expectedHex) =>
        Assert.Equal(Convert.FromHexString(expectedHex), MoneroBase58.Decode(encoded));

    [Fact]
    public void FullZeroBlockIsElevenOnes() =>
        Assert.Equal("11111111111", MoneroBase58.Encode(new byte[8]));

    [Fact]
    public void EmptyRoundTrips()
    {
        Assert.Equal("", MoneroBase58.Encode([]));
        Assert.Empty(MoneroBase58.Decode(""));
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 3)]
    [InlineData(3, 5)]
    [InlineData(4, 6)]
    [InlineData(5, 7)]
    [InlineData(6, 9)]
    [InlineData(7, 10)]
    [InlineData(8, 11)]
    [InlineData(9, 13)]
    [InlineData(69, 95)]
    public void EncodedLengthIsFixedPerByteCount(int bytes, int chars)
    {
        var data = Enumerable.Repeat((byte)0xFF, bytes).ToArray();
        Assert.Equal(chars, MoneroBase58.Encode(data).Length);
    }

    [Fact]
    public void LeadingZeroBytesArePreserved()
    {
        var data = new byte[] { 0, 0, 0, 1, 2, 3, 4, 5, 0, 0, 7 };
        Assert.Equal(data, MoneroBase58.Decode(MoneroBase58.Encode(data)));
    }

    [Fact]
    public void RealAddressDecodesTo69BytesAndReEncodesIdentically()
    {
        var raw = MoneroBase58.Decode(PrimaryAddress);

        Assert.Equal(69, raw.Length);
        Assert.Equal(53, raw[0]); // testnet standard prefix
        Assert.Equal(PrimaryAddress, MoneroBase58.Encode(raw));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(69)]
    [InlineData(100)]
    [InlineData(257)]
    public void RandomDataRoundTrips(int length)
    {
        var data = new byte[length];
        new Random(length).NextBytes(data);

        Assert.Equal(data, MoneroBase58.Decode(MoneroBase58.Encode(data)));
    }

    // Valid encoded lengths mod 11 are 0,2,3,5,6,7,9,10; so 1, 4 and 8 are impossible.
    [Theory]
    [InlineData("1")]
    [InlineData("1111")]
    [InlineData("11111111")]
    [InlineData("111111111111")] // 12 = 11 + 1
    public void InvalidLengthIsRejected(string input) =>
        Assert.Throws<ArgumentException>(() => MoneroBase58.Decode(input));

    // '0', 'O', 'I', 'l' are not in the Monero base58 alphabet.
    [Theory]
    [InlineData("0a")]
    [InlineData("Oa")]
    [InlineData("Ia")]
    [InlineData("la")]
    [InlineData("1 ")]
    public void InvalidCharacterIsRejected(string input) =>
        Assert.Throws<ArgumentException>(() => MoneroBase58.Decode(input));

    [Fact]
    public void BlockOverflowIsRejected()
    {
        // "zz" = 57*58 + 57 = 3363, which does not fit in 1 byte.
        Assert.Throws<ArgumentException>(() => MoneroBase58.Decode("zz"));

        // 11 x 'z' exceeds 2^64 for a full 8-byte block.
        Assert.Throws<ArgumentException>(() => MoneroBase58.Decode(new string('z', 11)));
    }
}