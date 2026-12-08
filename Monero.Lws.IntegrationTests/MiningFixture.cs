using Monero.Daemon;
using Monero.Lws.IntegrationTests;

using Xunit;

[assembly: AssemblyFixture(typeof(MiningFixture))]

namespace Monero.Lws.IntegrationTests;

public class MiningFixture : IAsyncLifetime
{
    private readonly MoneroDaemonRpc _daemon = MoneroLwsIntegrationTestBase.GetDaemonRpc();

    public async ValueTask InitializeAsync()
    {
        await MineAtLeastToHeight(71);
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
                "4Ak1faX5RFdPbvZ8TSDvGaj8KYhPBMPAAjkS2RVfnDSa17y4MvuGnF2VpeBWHDzRHm4J8aj1MgvJWbxjGDwvWyEZNYX3B84", 1,
                false, false);
            Console.WriteLine("Mining started.");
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
                Console.WriteLine($"Current height: {height}/{targetHeight}");
            }

            await Task.Delay(1000);
        }

        Console.WriteLine($"Mining to height {targetHeight} completed.");
    }
}