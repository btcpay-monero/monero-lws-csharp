using Monero.Lws.IntegrationTests.Utils;

using NUnit.Framework;

namespace Monero.Lws.IntegrationTests;

[SetUpFixture]
public class LwsAccountsFixture
{
    [OneTimeSetUp]
    public async Task SetUp()
    {
        var lws = TestUtils.GetLwsService();

        foreach (var wallet in TestUtils.Config.Wallets)
        {
            var response = await lws.Login(wallet.PrimaryAddress, wallet.PrivateViewKey, true, true);

            if (response.NewAddress)
            {
                Assert.True(response.GeneratedLocally);
            }
        }
    }

    [OneTimeTearDown]
    public Task TearDown() => Task.CompletedTask;
}