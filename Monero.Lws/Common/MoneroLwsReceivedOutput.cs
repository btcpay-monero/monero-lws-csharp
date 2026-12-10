using System.Text.Json.Serialization;

namespace Monero.Lws.Common;

public class MoneroLwsReceivedOutput
{
    [JsonPropertyName("amount")] public string Amount { get; set; } = "";
    [JsonPropertyName("public_key")] public string PublicKey { get; set; } = "";
    [JsonPropertyName("index")] public long Index { get; set; }
    [JsonPropertyName("global_index")] public ulong GlobalIndex { get; set; }
    [JsonPropertyName("tx_pub_key")] public string TxPubKey { get; set; } = "";
    [JsonPropertyName("rct")] public string? Rct { get; set; }
    [JsonPropertyName("recipient")] public MoneroLwsAddressMeta Recipient { get; set; } = new();
}