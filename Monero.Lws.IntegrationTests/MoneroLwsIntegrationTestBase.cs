using Monero.Common;
using Monero.Daemon;
using Monero.Lws.IntegrationTests.Utils;

namespace Monero.Lws.IntegrationTests;

public abstract class MoneroLwsIntegrationTestBase
{
    protected static readonly List<WalletInfo> Wallets;

    protected static readonly MoneroLwsService Lws;

    static MoneroLwsIntegrationTestBase()
    {
        Lws = TestUtils.GetLwsService();
        Wallets = TestUtils.Config.Wallets;
    }

    public static MoneroDaemonRpc GetDaemonRpc()
    {
        return new MoneroDaemonRpc(new MoneroRpcConnection(
            new Uri(Environment.GetEnvironmentVariable("XMR_DAEMON_URI") ?? "http://localhost:18089"),
            "",
            ""));
    }
}