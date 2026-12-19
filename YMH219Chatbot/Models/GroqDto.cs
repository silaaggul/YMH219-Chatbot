using System.Text.Json.Serialization;

namespace YMH219Chatbot.Models;

// GroqCloud API (OpenAI uyumlu, https://api.groq.com/openai/v1) için istek/yanıt sınıfları.
// Belgeler: https://console.groq.com/docs/api-reference

/// <summary>POST /chat/completions isteği.</summary>
internal sealed class GroqIstek
{
    [JsonPropertyName("model")]
    public string Model { get; init; } = string.Empty;

    // system / user / assistant rolleriyle, kronolojik sırada.
    [JsonPropertyName("messages")]
    public List<ChatMesaji> Mesajlar { get; init; } = new();

    // false: yanıt tek parça JSON olarak döner.
    [JsonPropertyName("stream")]
    public bool Stream { get; init; }
}

/// <summary>POST /chat/completions yanıtı (hata durumunda "error" dolu gelir).</summary>
internal sealed class GroqYanit
{
    [JsonPropertyName("choices")]
    public List<GroqSecenek>? Secenekler { get; set; }

    [JsonPropertyName("error")]
    public GroqHata? Error { get; set; }
}

internal sealed class GroqSecenek
{
    [JsonPropertyName("message")]
    public GroqYanitMesaji? Message { get; set; }

    [JsonPropertyName("finish_reason")]
    public string? FinishReason { get; set; }
}

/// <summary>Yanıttaki bot mesajı. İçerik bazen null gelebilir, bu yüzden ChatMesaji yerine ayrı sınıf.</summary>
internal sealed class GroqYanitMesaji
{
    [JsonPropertyName("role")]
    public string? Role { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }
}

internal sealed class GroqHata
{
    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }
}

/// <summary>GET /models yanıtı.</summary>
internal sealed class GroqModelListesi
{
    [JsonPropertyName("data")]
    public List<GroqModelBilgisi>? Data { get; set; }
}

internal sealed class GroqModelBilgisi
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    // false ise model artık kullanıma açık değildir.
    [JsonPropertyName("active")]
    public bool? Active { get; set; }
}
