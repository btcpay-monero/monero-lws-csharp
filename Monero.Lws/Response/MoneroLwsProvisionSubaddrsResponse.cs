using System.Text.Json.Serialization;

using Monero.Lws.Common;

namespace Monero.Lws.Response;

public class MoneroLwsProvisionSubaddrsResponse
{
    /// <summary>
    /// All new subaddresses provisioned in the request.
    /// </summary>
    [JsonPropertyName("new_subaddrs")]
    public List<MoneroLwsSubaddrsEntry> NewSubaddrs { get; set; } = [];

    /// <summary>
    /// All subaddresses of the wallet (including new). Only present when <c>get_all</c> was true.
    /// </summary>
    [JsonPropertyName("all_subaddrs")]
    public List<MoneroLwsSubaddrsEntry>? AllSubaddrs { get; set; }
}