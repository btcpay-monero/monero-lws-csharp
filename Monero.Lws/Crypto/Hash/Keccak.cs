using System.Buffers.Binary;
using System.Numerics;

namespace Monero.Lws.Crypto.Hash;

/// <summary>Original Keccak-256 (padding 0x01).</summary>
public static class Keccak
{
    private const int Rate = 136; // 1088 bits for 256-bit output

    private static readonly ulong[] RoundConstants =
    {
        0x0000000000000001, 0x0000000000008082, 0x800000000000808A, 0x8000000080008000, 0x000000000000808B,
        0x0000000080000001, 0x8000000080008081, 0x8000000000008009, 0x000000000000008A, 0x0000000000000088,
        0x0000000080008009, 0x000000008000000A, 0x000000008000808B, 0x800000000000008B, 0x8000000000008089,
        0x8000000000008003, 0x8000000000008002, 0x8000000000000080, 0x000000000000800A, 0x800000008000000A,
        0x8000000080008081, 0x8000000000008080, 0x0000000080000001, 0x8000000080008008
    };

    private static readonly int[] RotationOffsets =
    {
        1, 3, 6, 10, 15, 21, 28, 36, 45, 55, 2, 14, 27, 41, 56, 8, 25, 43, 62, 18, 39, 61, 20, 44
    };

    private static readonly int[] PiLanes =
    {
        10, 7, 11, 17, 18, 3, 5, 16, 8, 21, 24, 4, 15, 23, 19, 13, 12, 2, 20, 14, 22, 9, 6, 1
    };

    public static byte[] Hash256(ReadOnlySpan<byte> input)
    {
        Span<ulong> state = stackalloc ulong[25];
        state.Clear();

        // Absorb full blocks
        while (input.Length >= Rate)
        {
            Absorb(state, input[..Rate]);
            input = input[Rate..];
        }

        // Final block with Keccak padding: 0x01 ... 0x80
        Span<byte> last = stackalloc byte[Rate];
        last.Clear();
        input.CopyTo(last);
        last[input.Length] ^= 0x01;
        last[Rate - 1] ^= 0x80;
        Absorb(state, last);

        // Squeeze 32 bytes (fits in a single block)
        var output = new byte[32];
        for (var i = 0; i < 4; i++)
        {
            BinaryPrimitives.WriteUInt64LittleEndian(output.AsSpan(i * 8), state[i]);
        }

        return output;
    }

    private static void Absorb(Span<ulong> state, ReadOnlySpan<byte> block)
    {
        for (var i = 0; i < Rate / 8; i++)
        {
            state[i] ^= BinaryPrimitives.ReadUInt64LittleEndian(block[(i * 8)..]);
        }

        Permute(state);
    }

    private static void Permute(Span<ulong> st)
    {
        Span<ulong> bc = stackalloc ulong[5];

        for (var round = 0; round < 24; round++)
        {
            Theta(st, bc);
            RhoPi(st);
            Chi(st, bc);
            st[0] ^= RoundConstants[round]; // Iota
        }
    }

    private static void Theta(Span<ulong> st, Span<ulong> bc)
    {
        for (var i = 0; i < 5; i++)
        {
            bc[i] = st[i] ^ st[i + 5] ^ st[i + 10] ^ st[i + 15] ^ st[i + 20];
        }

        for (var i = 0; i < 5; i++)
        {
            var t = bc[(i + 4) % 5] ^ BitOperations.RotateLeft(bc[(i + 1) % 5], 1);
            for (var j = 0; j < 25; j += 5)
            {
                st[j + i] ^= t;
            }
        }
    }

    private static void RhoPi(Span<ulong> st)
    {
        var cur = st[1];
        for (var i = 0; i < 24; i++)
        {
            var j = PiLanes[i];
            var tmp = st[j];
            st[j] = BitOperations.RotateLeft(cur, RotationOffsets[i]);
            cur = tmp;
        }
    }

    private static void Chi(Span<ulong> st, Span<ulong> bc)
    {
        for (var j = 0; j < 25; j += 5)
        {
            for (var i = 0; i < 5; i++)
            {
                bc[i] = st[j + i];
            }

            for (var i = 0; i < 5; i++)
            {
                st[j + i] ^= ~bc[(i + 1) % 5] & bc[(i + 2) % 5];
            }
        }
    }
}