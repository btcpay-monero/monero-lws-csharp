namespace Monero.Lws.Crypto.Addresses;

internal readonly record struct NetworkPrefixes(byte Standard, byte Integrated, byte Subaddress);

internal static class MoneroNetworks
{
    private static readonly NetworkPrefixes Mainnet = new(18, 19, 42);
    private static readonly NetworkPrefixes Testnet = new(53, 54, 63);
    private static readonly NetworkPrefixes Stagenet = new(24, 25, 36);

    private static readonly NetworkPrefixes[] All = [Mainnet, Testnet, Stagenet];

    public static bool TryFromStandardPrefix(byte prefix, out NetworkPrefixes network)
    {
        foreach (var n in All)
        {
            if (n.Standard != prefix)
            {
                continue;
            }

            network = n;
            return true;
        }

        network = default;
        return false;
    }
}