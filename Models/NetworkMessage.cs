using System.Text.Json;

namespace BlockChain1.Service
{
    public class NetworkMessage
    {
        public string Type { get; set; }
        public JsonElement Data { get; set; }
    }
}