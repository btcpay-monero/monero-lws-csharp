using Monero.Lws.Common;
using Monero.Lws.IntegrationTests.Utils;
using Monero.Lws.Response;
using Monero.Wallet.Common;

using NUnit.Framework;

namespace Monero.Lws.IntegrationTests;

public class MoneroLwsServiceIntegrationTest : MoneroLwsIntegrationTestBase
{
    [Test]
    public async Task TestGetVersion()
    {
        var response = await Lws.GetVersion();
        Assert.That(response.ServerType, Is.Not.Null.And.Not.Empty);
        Assert.That(response.ServerVersion, Is.Not.Null.And.Not.Empty);
        Assert.That(response.LastGitCommitHash, Is.Not.Null.And.Not.Empty);
        Assert.That(response.LastGitCommitDate, Is.Not.Null.And.Not.Empty);
        Assert.That(response.GitBranchName, Is.Not.Null.And.Not.Empty);
        Assert.That(response.NetworkType, Is.Not.Null.And.Not.Empty);
        Assert.That(response.MoneroVersionFull, Is.Not.Null.And.Not.Empty);
        Assert.That(response.BlockchainHeight, Is.GreaterThan(0));
        Assert.That(response.Api, Is.GreaterThan(0));
        Assert.That(response.MaxSubaddresses, Is.GreaterThan(0));
        Assert.That(response.Testnet, Is.False);
    }

    [Test]
    public async Task GetDaemonStatus()
    {
        var response = await Lws.GetDaemonStatus();
        Assert.That(response.OutgoingConnectionsCount, Is.GreaterThanOrEqualTo(0));
        Assert.That(response.IncomingConnectionsCount, Is.GreaterThanOrEqualTo(0));
        Assert.That(response.Height, Is.GreaterThanOrEqualTo(0));
        Assert.That(response.TargetHeight, Is.GreaterThanOrEqualTo(0));
        Assert.That(response.Network, Is.Not.Null.And.Not.Empty);
        Assert.That(response.State, Is.Not.Null.And.Not.Empty);
    }

    [Test]
    public async Task TestAcceptRequests()
    {
        var requests = await Lws.ListRequests();
        List<string> addressesToCreate = [];

        foreach (var createRequest in requests.Create)
        {
            addressesToCreate.Add(createRequest.Address);
        }

        var created = await Lws.AcceptRequests("create", addressesToCreate);

        Assert.That(created.UpdatedAddresses, Has.Count.EqualTo(addressesToCreate.Count));

        List<string> addressesToImport = [];

        foreach (var importRequest in requests.Import)
        {
            addressesToImport.Add(importRequest.Address);
        }

        var imported = await Lws.AcceptRequests("import", addressesToImport);

        Assert.That(imported.UpdatedAddresses, Has.Count.EqualTo(addressesToImport.Count));
    }

    [Test]
    public async Task TestGetAddressInfo()
    {
        foreach (var wallet in Wallets)
        {
            var response = await Lws.GetAddressInfo(wallet.PrimaryAddress, wallet.PrivateViewKey);
            Assert.That(response.StartHeight, Is.GreaterThanOrEqualTo(0));
            Assert.That(response.BlockchainHeight, Is.GreaterThan(0));
            Assert.That(response.ScannedBlockHeight, Is.GreaterThan(0));
            Assert.That(response.ScannedHeight, Is.GreaterThan(0));
            Assert.That(response.TransactionHeight, Is.GreaterThan(0));
            Assert.That(response.LockedFunds, Is.Not.Null.And.Not.Empty);
            Assert.That(response.TotalReceived, Is.Not.Null.And.Not.Empty);
            Assert.That(response.TotalSent, Is.Not.Null.And.Not.Empty);

            if (response.TotalSent != "0")
            {
                Assert.That(response.SpentOutputs, Is.Not.Null.And.Not.Empty);
                TestSpends(response.SpentOutputs);
            }

            Assert.That(response.Rates, Is.Null);
        }
    }

    [Test]
    public async Task TestGetAddressTxs()
    {
        foreach (var wallet in Wallets)
        {
            var response = await Lws.GetAddressTxs(wallet.PrimaryAddress, wallet.PrivateViewKey);
            Assert.That(response.TotalReceived, Is.Not.Null.And.Not.Empty);
            Assert.That(response.ScannedHeight, Is.GreaterThan(0));
            Assert.That(response.ScannedBlockHeight, Is.GreaterThan(0));
            Assert.That(response.StartHeight, Is.GreaterThanOrEqualTo(0));
            Assert.That(response.BlockchainHeight, Is.GreaterThan(0));
            Assert.That(response.SinceTxId, Is.Null);

            if (response.TotalReceived.Equals("0"))
            {
                continue;
            }

            Assert.That(response.Transactions, Is.Not.Null.And.Not.Empty);
            foreach (var tx in response.Transactions)
            {
                TestTransaction(tx);

                // not requested, so must not be populated
                Assert.That(tx.Receives, Is.Empty);
            }
        }
    }

    [Test]
    public async Task TestGetAddressTxsReceives()
    {
        var wallet = Wallets[0];
        const long amount = 1_000_000_000_000; // 1 XMR

        var hash = await FundWallet(wallet.PrimaryAddress, amount);
        var tx = await WaitForMinedTx(wallet.PrimaryAddress, wallet.PrivateViewKey, hash);

        Assert.That(tx.TotalReceived, Is.EqualTo(amount.ToString()));
        Assert.That(tx.Receives, Has.Count.EqualTo(1));

        var received = tx.Receives[0];
        Assert.That(received, Is.Not.Null);
        Assert.That(ulong.TryParse(received.Amount, out var receivedAmount), Is.True);
        Assert.That(receivedAmount, Is.GreaterThan(0));
        Assert.That(received.PublicKey, Is.Not.Null.And.Not.Empty);
        Assert.That(received.TxPubKey, Is.Not.Null.And.Not.Empty);
        Assert.That(received.Index, Is.GreaterThanOrEqualTo(0));
        Assert.That(received.GlobalIndex, Is.GreaterThanOrEqualTo(0));
        TestAddressMeta(received.Recipient);
        Assert.That(received.Amount, Is.EqualTo(amount.ToString()));
        Assert.That(received.Recipient.MajIndex, Is.EqualTo(0));
        Assert.That(received.Recipient.MinIndex, Is.EqualTo(0));

        // same tx without receives must not carry them
        var plain = await Lws.GetAddressTxs(wallet.PrimaryAddress, wallet.PrivateViewKey);
        var plainTx = plain.Transactions.Find(t => t.Hash == hash);
        Assert.That(plainTx, Is.Not.Null);
        Assert.That(plainTx!.Receives, Is.Empty);
    }

    [Test]
    [Ignore("No random outs to select from fakechain")]
    public async Task TestGetRandomOuts()
    {
        var response = await Lws.GetRandomOuts(15, ["100000", "100000"]);
        TestOutputs(response.AmountOuts);
    }

    [Test]
    public async Task TestGetUnspentOuts()
    {
        foreach (var wallet in Wallets)
        {
            var response = await Lws.GetUnspentOuts(wallet.PrimaryAddress, wallet.PrivateViewKey, "0", 0, true);
            Assert.That(response.PerByteFee, Is.GreaterThan(0));
            Assert.That(response.FeeMask, Is.GreaterThan(0));
            Assert.That(response.Amount, Is.Not.Null.And.Not.Empty);
            Assert.That(response.Fees, Has.Count.EqualTo(4));
            long lastFee = 0;
            foreach (var fee in response.Fees)
            {
                Assert.That(fee, Is.GreaterThan(lastFee));
                lastFee = fee;
            }

            TestOutputs(response.Outputs);
        }
    }

    [Test]
    public async Task TestImportWallet()
    {
        foreach (var wallet in Wallets)
        {
            var response = await Lws.ImportWallet(wallet.PrimaryAddress, wallet.PrivateViewKey, 0);
            if (string.IsNullOrEmpty(response.ImportFee) || response.ImportFee.Equals("0"))
            {
                Assert.That(response.PaymentAddress, Is.Null.Or.Empty);
                Assert.That(response.PaymentId, Is.Null.Or.Empty);
            }
            else
            {
                Assert.That(response.PaymentAddress, Is.Not.Null.And.Not.Empty);
                Assert.That(response.PaymentId, Is.Not.Null.And.Not.Empty);
            }

            Assert.That(response.Status, Is.Not.Null);

            if (response.NewRequest)
            {
                Assert.That(response.RequestFulfilled, Is.False);
                Assert.That(response.Status, Is.EqualTo("Accepted, waiting for approval"));
            }

            if (response.RequestFulfilled)
            {
                Assert.That(response.Status, Is.Not.Null);
            }
            else if (!response.NewRequest)
            {
                Assert.That(response.Status, Is.EqualTo("Waiting for Approval"));
            }
        }
    }

    [Test]
    public async Task TestUpsertSubaddrs()
    {
        List<MoneroLwsSubaddrsEntry> subaddrs = [];
        var entry = new MoneroLwsSubaddrsEntry { AccountIndex = 1 };
        entry.Ranges.Add([2, 10]);
        subaddrs.Add(entry);
        foreach (var wallet in Wallets)
        {
            var response = await Lws.UpsertSubaddrs(wallet.PrimaryAddress, wallet.PrivateViewKey, subaddrs, true);
            TestSubaddrs(response, expectAll: true, expectNew: false);
        }
    }

    [Test]
    public async Task TestProvisionAndGetSubaddrs()
    {
        foreach (var wallet in Wallets)
        {
            // provision
            var provisioned =
                await Lws.ProvisionSubaddrs(wallet.PrimaryAddress, wallet.PrivateViewKey, 0, 20, 1, 1, true);
            TestSubaddrs(provisioned, expectAll: true, expectNew: false);

            // read back
            var response = await Lws.GetSubaddrs(wallet.PrimaryAddress, wallet.PrivateViewKey);
            TestSubaddrs(response);
        }
    }

    [Test]
    public async Task TestSubaddrsGetAllFalse()
    {
        var wallet = Wallets[0];

        var provisioned =
            await Lws.ProvisionSubaddrs(wallet.PrimaryAddress, wallet.PrivateViewKey, 0, 40, 1, 1, false);
        TestSubaddrs(provisioned, expectAll: false, expectNew: false);

        List<MoneroLwsSubaddrsEntry> subaddrs = [];
        var entry = new MoneroLwsSubaddrsEntry { AccountIndex = 1 };
        entry.Ranges.Add([20, 30]);
        subaddrs.Add(entry);

        var upserted = await Lws.UpsertSubaddrs(wallet.PrimaryAddress, wallet.PrivateViewKey, subaddrs, false);
        TestSubaddrs(upserted, expectAll: false, expectNew: false);
    }

    [Test]
    [Ignore("Test execution order fail")]
    public async Task TestRescan()
    {
        List<string> addresses = [];
        foreach (var wallet in Wallets)
        {
            addresses.Add(wallet.PrimaryAddress);
        }

        var response = await Lws.Rescan(0, addresses);
        Assert.That(response.UpdatedAddresses, Is.Not.Empty);
        Assert.That(addresses, Has.Count.EqualTo(response.UpdatedAddresses.Count));
        TestAddressesEqual(addresses, response.UpdatedAddresses);
    }

    [Test]
    public async Task TestValidate()
    {
        foreach (var wallet in Wallets)
        {
            var response = await Lws.Validate(wallet.PublicViewKey, wallet.PublicSpendKey,
                wallet.PrivateViewKey);

            if (response.Error != null)
            {
                Assert.Fail($"{response.Error.Field}: {response.Error.Details}");
            }

            Assert.That(response.Address, Is.Not.Null.And.Not.Empty);
            Assert.That(response.Address, Is.EqualTo(wallet.PrimaryAddress));
        }
    }

    [Test]
    public async Task TestListAccounts()
    {
        var response = await Lws.ListAccounts();
        TestAccounts(response.Active);
        TestAccounts(response.Inactive);
        TestAccounts(response.Hidden);
    }

    [Test]
    public async Task TestListRequests()
    {
        var response = await Lws.ListRequests();
        TestAccounts(response.Create, true);
        TestAccounts(response.Import, true);
    }

    [Test]
    public async Task TestAddAccount()
    {
        var address = "43a1cERdj8rT1513tmMUY5MBcWbt1hgSo2fgLhoRrkYTPXejjRjU9y2WCjYfdZMLfZ6LKVc7YRGJMdtxD3x9Dtjc6fFjH9q";
        var viewKey = "4f8d491198f5219b80a03ae2be337b37ace5a4626c67e80a68beb7d0e3eaaa08";

        var accounts = await Lws.ListAccounts();
        var found = accounts.Active.Find(x => x.Address.Equals(address));
        if (found != null)
        {
            // account already added
            return;
        }

        var response = await Lws.AddAccount(address, viewKey);
        Assert.That(response.UpdatedAddresses, Has.Count.EqualTo(1));
        Assert.That(response.UpdatedAddresses.First(), Is.EqualTo(address));
    }

    [Test]
    [Ignore("Test execution order fail")]
    public async Task TestModifyAccountStatus()
    {
        List<string> addresses = [];
        foreach (var wallet in Wallets)
        {
            addresses.Add(wallet.PrimaryAddress);
        }

        // deactivate account
        var response = await Lws.ModifyAccountStatus("inactive", addresses);
        TestAddressesEqual(addresses, response.UpdatedAddresses);
        // wait for lws to catch up
        await Task.Delay(5000);
        // reactivate account
        response = await Lws.ModifyAccountStatus("active", addresses);
        TestAddressesEqual(addresses, response.UpdatedAddresses);
    }

    #region Test Utils

    private static async Task<string> FundWallet(string address, long amount)
    {
        var cashCow = TestUtils.GetCashCowWalletRpc();
        var result = await cashCow.TransferAsync([
            new TransferDestination { Address = address, Amount = amount }
        ]);

        await MiningFixture.MineToHeightOffset(7);
        return result.TxHash;
    }

    private static async Task<T> WaitFor<T>(Func<Task<T?>> probe, TimeSpan timeout, string what) where T : class
    {
        using var cts = new CancellationTokenSource(timeout);
        while (!cts.IsCancellationRequested)
        {
            var result = await probe();
            if (result != null)
            {
                return result;
            }

            try { await Task.Delay(TimeSpan.FromSeconds(1), cts.Token); }
            catch (OperationCanceledException) { break; }
        }

        throw new AssertionException($"Timed out waiting for {what}");
    }

    private Task<MoneroLwsTransaction> WaitForMinedTx(string address, string viewKey, string hash) =>
        WaitFor(async () =>
            {
                var res = await Lws.GetAddressTxs(address, viewKey, true);
                return res.Transactions.Find(t => t.Hash == hash && !t.Mempool);
            }, TimeSpan.FromSeconds(60), $"mined tx {hash}");

    private static void TestTransaction(MoneroLwsTransaction tx)
    {
        Assert.That(tx, Is.Not.Null);
        Assert.That(tx.Id, Is.GreaterThanOrEqualTo(0));
        Assert.That(tx.Hash, Is.Not.Null.And.Not.Empty);
        Assert.That(tx.TotalReceived, Is.Not.Null.And.Not.Empty);
        Assert.That(tx.TotalSent, Is.Not.Null.And.Not.Empty);
        Assert.That(tx.Mixin, Is.GreaterThanOrEqualTo(0));
        if (tx.PaymentId != null)
        {
            Assert.That(tx.PaymentId, Is.Not.Empty);
        }

        if (tx.Mempool)
        {
            Assert.That(tx.Height, Is.Null);
            Assert.That(tx.Timestamp, Is.Null);
            Assert.That(tx.UnlockTime, Is.EqualTo(0));
        }
        else
        {
            Assert.That(tx.Height, Is.Not.Null);
            Assert.That(tx.Timestamp, Is.Not.Null);
            Assert.That(tx.UnlockTime, Is.GreaterThanOrEqualTo(0));
        }

        if (tx.TotalSent != "0")
        {
            TestSpends(tx.SpentOutputs);
        }
    }

    private static void TestOutputs(List<MoneroLwsRandomOutput> outputs)
    {
        Assert.That(outputs, Is.Not.Null);
        foreach (var output in outputs)
        {
            TestOutput(output);
        }
    }

    private static void TestOutput(MoneroLwsRandomOutput output)
    {
        Assert.That(output, Is.Not.Null);
        Assert.That(output.GlobalIndex, Is.Not.Null.And.Not.Empty);
        Assert.That(output.PublicKey, Is.Not.Null.And.Not.Empty);
        Assert.That(output.Rct, Is.Not.Null.And.Not.Empty);
    }

    private static void TestOutputs(List<MoneroLwsOutput> outputs)
    {
        Assert.That(outputs, Is.Not.Null);
        foreach (var output in outputs)
        {
            TestOutput(output);
        }
    }

    private static void TestOutput(MoneroLwsOutput output)
    {
        Assert.That(output, Is.Not.Null);
        Assert.That(output.TxId, Is.GreaterThanOrEqualTo(0));
        Assert.That(output.Index, Is.GreaterThanOrEqualTo(0));
        Assert.That(output.GlobalIndex, Is.GreaterThanOrEqualTo(0));
        Assert.That(output.Height, Is.GreaterThanOrEqualTo(0));
        Assert.That(output.PublicKey, Is.Not.Null.And.Not.Empty);
        Assert.That(output.Amount, Is.Not.Null.And.Not.Empty);
        Assert.That(output.Rct, Is.Not.Null.And.Not.Empty);
        Assert.That(output.TxHash, Is.Not.Null.And.Not.Empty);
        Assert.That(output.TxPrefixHash, Is.Not.Null.And.Not.Empty);
        Assert.That(output.TxPubKey, Is.Not.Null.And.Not.Empty);
        Assert.That(output.Timestamp, Is.Not.Null.And.Not.Empty);

        foreach (var keyImage in output.SpendKeyImages)
        {
            Assert.That(keyImage, Is.Not.Empty);
        }

        TestAddressMeta(output.Recipient);
    }

    private static void TestSpends(List<MoneroLwsSpend> spends)
    {
        Assert.That(spends, Is.Not.Null);
        foreach (var spend in spends)
        {
            TestSpend(spend);
        }
    }

    private static void TestSpend(MoneroLwsSpend spend)
    {
        Assert.That(spend, Is.Not.Null);
        Assert.That(spend.Amount, Is.Not.Null.And.Not.Empty);
        Assert.That(spend.KeyImage, Is.Not.Null.And.Not.Empty);
        Assert.That(spend.TxPubKey, Is.Not.Null.And.Not.Empty);
        Assert.That(spend.OutIndex, Is.GreaterThanOrEqualTo(0));
        Assert.That(spend.Mixin, Is.GreaterThanOrEqualTo(0));
        TestAddressMeta(spend.Sender);
    }

    private static void TestSubaddrs(MoneroLwsUpsertSubaddrsResponse response, bool expectAll, bool expectNew = true)
    {
        Assert.That(response, Is.Not.Null, "Upsert response is null");
        TestNewAndAllSubaddrs(response.NewSubaddrs, response.AllSubaddrs, expectNew, expectAll);
    }

    private static void TestSubaddrs(MoneroLwsProvisionSubaddrsResponse response, bool expectAll, bool expectNew = true)
    {
        Assert.That(response, Is.Not.Null, "Provision response is null");
        TestNewAndAllSubaddrs(response.NewSubaddrs, response.AllSubaddrs, expectNew, expectAll);
    }

    private static void TestSubaddrs(MoneroLwsGetSubaddrsResponse response)
    {
        Assert.That(response, Is.Not.Null, "Get subaddrs response is null");
        Assert.That(response.AllSubaddrs, Is.Not.Null.And.Not.Empty);
        TestSubaddrsEntries(response.AllSubaddrs);
    }

    private static void TestNewAndAllSubaddrs(
        List<MoneroLwsSubaddrsEntry> newSubaddrs,
        List<MoneroLwsSubaddrsEntry>? allSubaddrs,
        bool expectNew,
        bool expectAll)
    {
        Assert.That(newSubaddrs, Is.Not.Null);
        if (expectNew)
        {
            Assert.That(newSubaddrs, Is.Not.Empty);
        }

        TestSubaddrsEntries(newSubaddrs);

        if (expectAll)
        {
            Assert.That(allSubaddrs, Is.Not.Null.And.Not.Empty);
            TestSubaddrsEntries(allSubaddrs!);
        }
        else
        {
            // all_subaddrs must be omitted
            Assert.That(allSubaddrs, Is.Null);
        }
    }

    private static void TestSubaddrsEntries(List<MoneroLwsSubaddrsEntry> entries)
    {
        Assert.That(entries, Is.Not.Null, "Subaddrs entries are null");

        foreach (var entry in entries)
        {
            TestSubaddrsEntry(entry);
        }
    }

    private static void TestSubaddrsEntry(MoneroLwsSubaddrsEntry entry)
    {
        Assert.That(entry, Is.Not.Null);
        Assert.That(entry.AccountIndex, Is.GreaterThanOrEqualTo(0));
        TestIndexRanges(entry.Ranges);
    }

    private static void TestIndexRanges(List<List<long>> ranges)
    {
        Assert.That(ranges, Is.Not.Null.And.Not.Empty);
        foreach (var indexRange in ranges)
        {
            TestIndexRange(indexRange);
        }
    }

    private static void TestIndexRange(List<long> indexRange)
    {
        Assert.That(indexRange, Is.Not.Null);
        Assert.That(indexRange, Has.Count.EqualTo(2));
        var lowerBound = indexRange[0];
        var upperBound = indexRange[1];

        Assert.That(lowerBound, Is.GreaterThanOrEqualTo(0));
        Assert.That(upperBound, Is.GreaterThanOrEqualTo(0));
        Assert.That(lowerBound, Is.LessThanOrEqualTo(upperBound));
    }

    private static void TestAddressMeta(MoneroLwsAddressMeta addressMeta)
    {
        Assert.That(addressMeta, Is.Not.Null);
        Assert.That(addressMeta.MajIndex, Is.GreaterThanOrEqualTo(0));
        Assert.That(addressMeta.MinIndex, Is.GreaterThanOrEqualTo(0));
    }

    private static void TestAccount(MoneroLwsAccount account, bool request)
    {
        Assert.That(account, Is.Not.Null);
        Assert.That(account.Address, Is.Not.Null.And.Not.Empty);
        if (request)
        {
            Assert.That(account.StartHeight, Is.GreaterThanOrEqualTo(0));
            return;
        }

        Assert.That(account.ScanHeight, Is.GreaterThanOrEqualTo(0));
        Assert.That(account.AccessTime, Is.GreaterThanOrEqualTo(0));
    }

    private static void TestAccounts(List<MoneroLwsAccount> accounts, bool request)
    {
        Assert.That(accounts, Is.Not.Null);
        foreach (var account in accounts)
        {
            TestAccount(account, request);
        }
    }

    private static void TestAccounts(List<MoneroLwsAccount> accounts)
    {
        TestAccounts(accounts, false);
    }

    private static void TestAddressesEqual(List<string> addresses, List<string> others)
    {
        Assert.That(addresses, Is.Not.Null);
        Assert.That(others, Is.Not.Null);
        Assert.That(others, Is.EqualTo(addresses));
    }

    #endregion
}