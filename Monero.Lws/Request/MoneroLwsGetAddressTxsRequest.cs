using System.Text.Json.Serialization;

namespace Monero.Lws.Request;

/// <summary>
/// Class <c>MoneroLwsGetAddressTxsRequest</c> models a <c>get_address_txs</c> request,
/// with optional filtering of already seen transactions.
/// </summary>
public class MoneroLwsGetAddressTxsRequest : MoneroLwsWalletRequest
{
    /// <summary>
    /// Most recent tx already known to the client. If set, <c>SinceTxBlockHash</c> must be set too.
    /// </summary>
    [JsonPropertyName("since_tx_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? SinceTxId { get; set; }

    /// <summary>
    /// Block hash of the most recent tx, used to detect reorgs.
    /// </summary>
    [JsonPropertyName("since_tx_block_hash")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? SinceTxBlockHash { get; set; }

    /// <summary>
    /// Return the received outputs of each transaction in <c>receives</c>.
    /// </summary>
    [JsonPropertyName("receives")]
    public bool Receives { get; set; }
}