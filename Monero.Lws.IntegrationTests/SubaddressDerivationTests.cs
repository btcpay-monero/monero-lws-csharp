using Monero.Common;
using Monero.Lws.Crypto.Derivation;
using Monero.Wallet;
using Monero.Wallet.Common;

using Xunit;

namespace Monero.Lws.IntegrationTests;

public class SubaddressDerivationTests(ITestOutputHelper output)
{
    private static readonly Uri WalletUri = new(
        Environment.GetEnvironmentVariable("XMR_WALLET_RPC_URI") ?? "http://127.0.0.1:18083");

    private void Check(MoneroSubaddressDeriver deriver, string primary, string viewKey,
        uint major, uint minor, string? expected)
    {
        var derived = deriver.Derive(primary, viewKey, major, minor);
        output.WriteLine($"({major},{minor}) {derived}");
        Assert.Equal(expected, derived);
    }

    // wallet-rpc may still be starting when tests begin
    private static async Task<MoneroWalletRpc> CreateWalletAsync()
    {
        var wallet = new MoneroWalletRpc(new MoneroRpcConnection(WalletUri, "", ""));
        var config = new MoneroWalletConfig();
        config.SetPath($"t-{Guid.NewGuid():N}");
        config.SetPassword("");
        config.SetLanguage("English");

        const int maxAttempts = 30;

        for (var i = 0; i < maxAttempts; i++)
        {
            try
            {
                await wallet.CreateWallet(config);
                return wallet;
            }
            catch (HttpRequestException) when (i < maxAttempts - 1)
            {
                await Task.Delay(1000);
            }
        }

        throw new InvalidOperationException("unreachable");
    }

    [Fact]
    public async Task DerivedSubaddressesMatchWalletRpc()
    {
        var wallet = await CreateWalletAsync();

        var primary = await wallet.GetPrimaryAddress();
        var viewKey = await wallet.GetPrivateViewKey();

        var deriver = new MoneroSubaddressDeriver();

        // (0,0) is the primary address
        Check(deriver, primary, viewKey, 0, 0, primary);

        // account 0, minor 1..10
        for (uint minor = 1; minor <= 10; minor++)
        {
            var created = (await wallet.CreateAddress(0, $"a0-{minor}")).Single();
            Assert.Equal(minor, created.Index);
            Check(deriver, primary, viewKey, 0, minor, created.GetAddress());
        }

        // other accounts: (major,0) is NOT the primary address, plus a few minors
        for (uint major = 1; major <= 2; major++)
        {
            var acc = await wallet.CreateAccount($"acc-{major}");
            Assert.Equal(major, acc.AccountIndex);
            Check(deriver, primary, viewKey, major, 0, await wallet.GetAddress(major, 0));

            for (uint minor = 1; minor <= 3; minor++)
            {
                var created = (await wallet.CreateAddress(major, $"a{major}-{minor}")).Single();
                Check(deriver, primary, viewKey, major, minor, created.GetAddress());
            }
        }
    }

    [Fact]
    public async Task WrongViewKeyIsRejected()
    {
        var wallet = await CreateWalletAsync();
        var primary = await wallet.GetPrimaryAddress();

        Assert.Throws<ArgumentException>(() =>
            new MoneroSubaddressDeriver().Derive(primary, new string('1', 64), 0, 1));
    }
}