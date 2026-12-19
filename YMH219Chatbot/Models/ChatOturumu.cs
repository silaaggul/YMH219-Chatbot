using System.Text.Json.Serialization;

namespace YMH219Chatbot.Models;

/// <summary>Dosyaya kaydedilen/dosyadan okunan sohbet oturumu (geçmiş + ayarlar).</summary>
public sealed class ChatOturumu
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("sistemTalimati")]
    public string SistemTalimati { get; set; } = string.Empty;

    [JsonPropertyName("mesajlar")]
    public List<ChatMesaji> Mesajlar { get; set; } = new();
}
