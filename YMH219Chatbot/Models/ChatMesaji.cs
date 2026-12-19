using System.Text.Json.Serialization;

namespace YMH219Chatbot.Models;

/// <summary>Sohbetteki tek bir mesaj (rol + içerik). Uygulama içinde "user"/"assistant" rolleri kullanılır; Groq (OpenAI uyumlu) /chat/completions biçimiyle birebir uyumludur: system / user / assistant.</summary>
public sealed record ChatMesaji(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] string Content);

/// <summary>Mesaj rolleri.</summary>
public static class MesajRolleri
{
    public const string Sistem = "system";
    public const string Kullanici = "user";
    public const string Bot = "assistant";
}
