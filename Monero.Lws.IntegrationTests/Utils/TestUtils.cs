using Monero.Common;
using Monero.Daemon;
using Monero.Wallet;

namespace Monero.Lws.IntegrationTests.Utils;

internal static class TestUtils
{
    private static readonly MoneroLwsService? lwsService = null;

    private static readonly Uri LwsServiceUri = new(GetDefaultEnv("XMR_LWS_URI", "http://127.0.0.1:8443"));
    private const string Username = "";
    private const string Password = "";
    public static readonly TestConfig Config = TestConfig.Load();

    public static MoneroLwsService GetLwsService()
    {
        return lwsService ?? new MoneroLwsService(LwsServiceUri, "lws", "admin", Username, Password);
    }

    private static string GetDefaultEnv(string key, string defaultValue)
    {
        string? currentValue = Environment.GetEnvironmentVariable(key);
        return string.IsNullOrEmpty(currentValue) ? defaultValue : currentValue;
    }

    public static MoneroDaemonRpc GetDaemonRpc()
    {
        return new MoneroDaemonRpc(new MoneroRpcConnection(
            new Uri(Environment.GetEnvironmentVariable("XMR_DAEMON_URI") ??
                    "http://127.0.0.1:18089"), "", ""));
    }

    public static MoneroWalletRpc GetCashCowWalletRpc()
    {
        return new MoneroWalletRpc(new MoneroRpcConnection(
            new Uri(Environment.GetEnvironmentVariable("XMR_WALLET_RPC_URI") ??
                    "http://127.0.0.1:18083"), "", ""));
    }
}