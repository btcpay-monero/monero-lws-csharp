using Monero.Daemon;
using Monero.Lws.IntegrationTests;
using Monero.Lws.IntegrationTests.Utils;
using Monero.Wallet;
using Monero.Wallet.Common;

using Xunit;

[assembly: AssemblyFixture(typeof(MiningFixture))]

namespace Monero.Lws.IntegrationTests;

public class MiningFixture : IAsyncLifetime
{
    private readonly MoneroDaemonRpc _daemon = TestUtils.GetDaemonRpc();
    private readonly MoneroWalletRpc _cashCowWallet = TestUtils.GetCashCowWalletRpc();

    public async ValueTask InitializeAsync()
    {
        MoneroWalletConfig config = new();
        config.SetSeed(
            "pact tender degrees zodiac examine sulking ritual nifty tether click possible venomous camp ulcers duplex tunnel joining wanted melting mayor ivory mammal yields zones tether");
        await _cashCowWallet.CreateWallet(config);
        await MineAtLeastToHeight(81);

        List<MoneroAccount> moneroAccounts = await _cashCowWallet.GetAccounts(true, false, null);
        foreach (MoneroAccount account in moneroAccounts)
        {
            TestContext.Current.SendDiagnosticMessage(
                $"Wallet's account with index {account.AccountIndex}: total balance {account.Balance}, unlocked balance {account.UnlockedBalance}");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _daemon.StopMining();
    }

    private async Task MineAtLeastToHeight(ulong targetHeight)
    {
        var currentHeight = await _daemon.GetHeight();
        if (currentHeight >= targetHeight)
        {
            return;
        }

        var status = await _daemon.GetMiningStatus();
        if (status.IsActive != true)
        {
            await _daemon.StartMining(
                "488TxuiBmeeTsyCEMKUJUE3PTC1Z9XKhpC9J8szTRGXfN1V5M7p4YH3bcDBB4zairAG5iQqArzBbj3sXPXTZ2n1eKNgNE1U", 1,
                false, false);
            TestContext.Current.SendDiagnosticMessage("Mining started.");
        }

        var lastLoggedHeight = currentHeight;
        while (true)
        {
            var height = await _daemon.GetHeight();
            if (height >= targetHeight)
            {
                break;
            }

            if (height != lastLoggedHeight)
            {
                lastLoggedHeight = height;
                TestContext.Current.SendDiagnosticMessage($"Current height: {height}/{targetHeight}");
            }

            await Task.Delay(1000);
        }

        TestContext.Current.SendDiagnosticMessage($"Mining to height {targetHeight} completed.");
    }
}