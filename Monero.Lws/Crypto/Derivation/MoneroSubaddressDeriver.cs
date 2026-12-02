using System.Buffers.Binary;
using System.Numerics;

using Monero.Lws.Crypto.Addresses;
using Monero.Lws.Crypto.Curve;
using Monero.Lws.Crypto.Hash;

namespace Monero.Lws.Crypto.Derivation;

public sealed class MoneroSubaddressDeriver : ISubaddressDeriver
{
    public string Derive(string primaryAddress, string privateViewKeyHex, uint major, uint minor)
    {
        var raw = MoneroBase58.Decode(primaryAddress);
        if (raw.Length != 69)
        {
            throw new ArgumentException("Expected a standard 95-character address.", nameof(primaryAddress));
        }

        if (!Keccak.Hash256(raw.AsSpan(0, 65))[..4].AsSpan().SequenceEqual(raw.AsSpan(65, 4)))
        {
            throw new ArgumentException("Address checksum is invalid.", nameof(primaryAddress));
        }

        if (!MoneroNetworks.TryFromStandardPrefix(raw[0], out var network))
        {
            throw new ArgumentException("Not a standard (non-sub, non-integrated) address.", nameof(primaryAddress));
        }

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

        var data = new byte[48];
        "SubAddr\0"u8.ToArray().CopyTo(data, 0);
        a.CopyTo(data, 8);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(40), major);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(44), minor);
        var m = new BigInteger(Keccak.Hash256(data), isUnsigned: true, isBigEndian: false) % Ed25519.L;

        // D = B + m*G ; C = a*D
        var spendPub = Ed25519.Decode(raw.AsSpan(1, 32));
        var d = Ed25519.Add(spendPub, Ed25519.ScalarMult(Ed25519.G, m));
        var c = Ed25519.ScalarMult(d, aScalar);

        var result = new byte[69];
        result[0] = network.Subaddress;
        Ed25519.Encode(d).CopyTo(result, 1);
        Ed25519.Encode(c).CopyTo(result, 33);
        Keccak.Hash256(result.AsSpan(0, 65))[..4].CopyTo(result, 65);

        return MoneroBase58.Encode(result);
    }
}