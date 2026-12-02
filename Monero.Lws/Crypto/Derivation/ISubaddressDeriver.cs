namespace Monero.Lws.Crypto.Derivation;

public interface ISubaddressDeriver
{
    string Derive(string primaryAddress, string privateViewKeyHex, uint major, uint minor);
}