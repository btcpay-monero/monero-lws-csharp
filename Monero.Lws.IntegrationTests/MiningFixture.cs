using Monero.Daemon;
using Monero.Lws.IntegrationTests.Utils;
using Monero.Wallet;
using Monero.Wallet.Common;

using NUnit.Framework;

namespace Monero.Lws.IntegrationTests;

[SetUpFixture]
public class MiningFixture
{
    private static readonly MoneroDaemonRpc Daemon = TestUtils.GetDaemonRpc();
    private static readonly MoneroWalletRpc CashCowWallet = TestUtils.GetCashCowWalletRpc();

    [OneTimeSetUp]
    public async Task SetUp()
    {
        MoneroWalletConfig config = new();
        config.SetSeed(
            "pact tender degrees zodiac examine sulking ritual nifty tether click possible venomous camp ulcers duplex tunnel joining wanted melting mayor ivory mammal yields zones tether");
        await CashCowWallet.CreateWallet(config);
        await MineAtLeastToHeight(81);
        await WaitForUnlockedBalance(10_000_000_000_000); // 10 XMR

        List<MoneroAccount> moneroAccounts = await CashCowWallet.GetAccounts(true, false, null);
        foreach (MoneroAccount account in moneroAccounts)
        {
            await TestContext.Progress.WriteLineAsync(
                $"Wallet's account with index {account.AccountIndex}: total balance {account.Balance}, unlocked balance {account.UnlockedBalance}");
        }
    }

    private static async Task WaitForUnlockedBalance(ulong minimum)
    {
        var deadline = DateTime.UtcNow.AddSeconds(90);
        while (DateTime.UtcNow < deadline)
        {
            var accounts = await CashCowWallet.GetAccounts(true, false, null);
            if (accounts.Any(a => a.UnlockedBalance >= minimum))
            {
                return;
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException("Cashcow wallet never reported an unlocked balance");
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        await Daemon.StopMining();
    }

    public static async Task MineToHeightOffset(ulong additionalBlocks)
    {
        var currentHeight = await Daemon.GetHeight();
        await MineAtLeastToHeight(currentHeight + additionalBlocks);
    }

    private static async Task MineAtLeastToHeight(ulong targetHeight)
    {
        var currentHeight = await Daemon.GetHeight();
        if (currentHeight >= targetHeight)
        {
            return;
        }

        var status = await Daemon.GetMiningStatus();
        if (status.IsActive != true)
        {
            await Daemon.StartMining(
                "488TxuiBmeeTsyCEMKUJUE3PTC1Z9XKhpC9J8szTRGXfN1V5M7p4YH3bcDBB4zairAG5iQqArzBbj3sXPXTZ2n1eKNgNE1U", 1,
                false, false);
            await TestContext.Progress.WriteLineAsync("Mining started.");
        }

        var lastLoggedHeight = currentHeight;
        while (true)
        {
            var height = await Daemon.GetHeight();
            if (height >= targetHeight)
            {
                break;
            }

            if (height != lastLoggedHeight)
            {
                lastLoggedHeight = height;
                await TestContext.Progress.WriteLineAsync($"Current height: {height}/{targetHeight}");
            }

            await Task.Delay(1000);
        }

        await TestContext.Progress.WriteLineAsync($"Mining to height {targetHeight} completed.");
    }
}