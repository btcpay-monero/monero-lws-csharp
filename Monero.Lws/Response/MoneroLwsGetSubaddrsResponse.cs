using System.Text.Json.Serialization;

using Monero.Lws.Common;

namespace Monero.Lws.Response;

public class MoneroLwsGetSubaddrsResponse
{
    /// <summary>
    /// All subaddresses provisioned for the wallet.
    /// </summary>
    [JsonPropertyName("all_subaddrs")]
    public List<MoneroLwsSubaddrsEntry> AllSubaddrs { get; set; } = [];

    /// <summary>
    /// Maximum number of subaddresses permitted by server.
    /// </summary>
    [JsonPropertyName("max_subaddrs")]
    public long? MaxSubaddrs { get; set; }
}