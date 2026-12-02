using System.Text;
using System.Text.Json;

using Monero.Lws.Crypto.Derivation;

using Xunit;

namespace Monero.Lws.IntegrationTests;

public class SubaddressDerivationTests(ITestOutputHelper output)
{
    private static readonly Uri WalletUri = new(
        (Environment.GetEnvironmentVariable("XMR_WALLET_RPC_URI") ?? "http://127.0.0.1:18083") + "/json_rpc");

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private async Task<JsonElement> Rpc(string method, object? args = null)
    {
        var json = JsonSerializer.Serialize(new { jsonrpc = "2.0", id = "0", method, @params = args ?? new { } });
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        var resp = await _http.PostAsync(WalletUri, content);
        resp.EnsureSuccessStatusCode();
        var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync()).RootElement;
        return doc.TryGetProperty("error", out var err)
            ? throw new InvalidOperationException($"{method}: {err}")
            : doc.GetProperty("result");
    }

    // wallet-rpc may still be starting when tests begin
    private async Task RpcWithRetry(string method, object? args = null)
    {
        for (var i = 0; ; i++)
        {
            try
            {
                await Rpc(method, args);
                return;
            }
            catch (HttpRequestException) when (i < 30) { await Task.Delay(1000); }
        }
    }

    private void Check(MoneroSubaddressDeriver deriver, string primary, string viewKey,
        uint major, uint minor, string? expected)
    {
        var derived = deriver.Derive(primary, viewKey, major, minor);
        output.WriteLine($"({major},{minor}) {derived}");
        Assert.Equal(expected, derived);
    }

    [Fact]
    public async Task DerivedSubaddressesMatchWalletRpc()
    {
        await RpcWithRetry("create_wallet",
            new { filename = $"t-{Guid.NewGuid():N}", password = "", language = "English" });

        var primary = (await Rpc("get_address", new { account_index = 0 }))
            .GetProperty("address").GetString()!;
        var viewKey = (await Rpc("query_key", new { key_type = "view_key" }))
            .GetProperty("key").GetString()!;

        var deriver = new MoneroSubaddressDeriver();

        // (0,0) is the primary address
        Check(deriver, primary, viewKey, 0, 0, primary);

        // account 0, minor 1..10
        for (uint minor = 1; minor <= 10; minor++)
        {
            var r = await Rpc("create_address", new { account_index = 0, label = $"a0-{minor}" });
            Assert.Equal(minor, r.GetProperty("address_index").GetUInt32());
            Check(deriver, primary, viewKey, 0, minor, r.GetProperty("address").GetString());
        }

        // other accounts: (major,0) is NOT the primary address, plus a few minors
        for (uint major = 1; major <= 2; major++)
        {
            var acc = await Rpc("create_account", new { label = $"acc-{major}" });
            Assert.Equal(major, acc.GetProperty("account_index").GetUInt32());
            Check(deriver, primary, viewKey, major, 0, acc.GetProperty("address").GetString());

            for (uint minor = 1; minor <= 3; minor++)
            {
                var r = await Rpc("create_address", new { account_index = major, label = $"a{major}-{minor}" });
                Check(deriver, primary, viewKey, major, minor, r.GetProperty("address").GetString());
            }
        }
    }

    [Fact]
    public async Task WrongViewKeyIsRejected()
    {
        await RpcWithRetry("create_wallet",
            new { filename = $"t-{Guid.NewGuid():N}", password = "", language = "English" });
        var primary = (await Rpc("get_address", new { account_index = 0 })).GetProperty("address").GetString()!;

        Assert.Throws<ArgumentException>(() =>
            new MoneroSubaddressDeriver().Derive(primary, new string('1', 64), 0, 1));
    }
}