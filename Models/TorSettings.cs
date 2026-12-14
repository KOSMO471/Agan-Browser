using System.Text.Json.Serialization;

namespace AganBrowser.Models
{
    public class TorSettings
    {
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; } = false;

        [JsonPropertyName("socksPort")]
        public int SocksPort { get; set; } = 9050;

        [JsonPropertyName("disclaimerAccepted")]
        public bool DisclaimerAccepted { get; set; } = false;

        [JsonPropertyName("suppressTorWarnings")]
        public bool SuppressTorWarnings { get; set; } = false;
    }
}