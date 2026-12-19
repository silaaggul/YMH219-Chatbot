namespace YMH219Chatbot.Services;

/// <summary>
/// ChatServisi'nin fırlattığı, kullanıcıya doğrudan gösterilebilecek (anlaşılır Türkçe mesajlı) hata.
/// </summary>
public sealed class ChatServisiException : Exception
{
    public ChatServisiException(string mesaj) : base(mesaj) { }

    public ChatServisiException(string mesaj, Exception ic) : base(mesaj, ic) { }
}
