using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using YMH219Chatbot.Models;

namespace YMH219Chatbot.Services;

/// <summary>
/// GroqCloud API (OpenAI uyumlu) ile konuşmayı kapsülleyen servis sınıfı:
/// HTTP isteği, JSON serileştirme, konuşma geçmişi (bağlam), hata yönetimi ve geçmişin dosyaya kaydı.
/// Arayüzden bağımsızdır; Windows Forms'a hiçbir referansı yoktur.
/// </summary>
/// <remarks>
/// API anahtarı kaynak koda GÖMÜLMEZ: önce <see cref="ApiAnahtari"/> özelliğiyle (arayüzdeki maskeli alan) verilir,
/// boşsa GROQ_API_KEY ortam değişkeninden okunur. Anahtar her istekte "Authorization: Bearer" başlığıyla gider
/// (URL'de taşınmaz), hata mesajlarına ve kayıt dosyasına yazılmaz.
/// Model adı da koda gömülmez: liste Groq API'den alınır, varsayılan seçim o listeden yapılır.
/// </remarks>
public sealed partial class ChatServisi : IDisposable
{
    public const string AnahtarOrtamDegiskeni = "GROQ_API_KEY";

    /// <summary>Modele bağlam olarak en fazla kaç mesaj gönderileceği.</summary>
    public const int MaksimumBaglamMesaji = 40;

    private const string VarsayilanTabanAdres = "https://api.groq.com/openai/v1";
    private const string KullaniciAjani = "YMH219-Chatbot/1.0";

    private static readonly JsonSerializerOptions JsonSecenekleri = new()
    {
        WriteIndented = true,
        // Türkçe karakterler dosyada \u00FC gibi değil okunur halde kalsın.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    // Sohbet dışı modeller (ses, konuşma, güvenlik sınıflandırıcı, gömme) listeden elenir.
    private static readonly string[] SohbetDisiModelIpuclari =
        { "whisper", "tts", "playai", "orpheus", "guard", "safeguard", "embed", "transcri", "speech", "moderation" };

    // Bazı akıl yürütme modelleri düşünme bölümünü <think>...</think> içinde yanıta karıştırır.
    [GeneratedRegex(@"<think>.*?(</think>|$)", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex DusunmeBlogu();

    [GeneratedRegex(@"^[A-Za-z0-9._\-/:]+$")]
    private static partial Regex ModelAdiDeseni();

    private readonly HttpClient _http;
    private readonly bool _httpSahibi;
    private readonly List<ChatMesaji> _gecmis = new();

    /// <param name="http">Test için dışarıdan HttpClient verilebilir; verilmezse servis kendisi oluşturur.</param>
    public ChatServisi(HttpClient? http = null)
    {
        if (http is null)
        {
            _http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
            _httpSahibi = true;
        }
        else
        {
            _http = http;
        }
    }

    /// <summary>Arayüzden girilen API anahtarı. Boşsa GROQ_API_KEY ortam değişkenine bakılır. Hiçbir yere kaydedilmez.</summary>
    public string ApiAnahtari { get; set; } = string.Empty;

    /// <summary>
    /// Kullanılacak model adı. Bilerek boş başlar: model, Groq'tan alınan listeden seçilir
    /// (bkz. <see cref="ModelleriListeleAsync"/> ve <see cref="VarsayilanModeliSec"/>).
    /// </summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>Botun rolünü belirleyen sistem talimatı (boş olabilir).</summary>
    public string SistemTalimati { get; set; } = string.Empty;

    /// <summary>Yalnızca testler için: API taban adresi.</summary>
    internal string TabanAdres { get; set; } = VarsayilanTabanAdres;

    /// <summary>Şimdiye kadarki konuşma (yalnızca kullanıcı ve bot mesajları).</summary>
    public IReadOnlyList<ChatMesaji> Gecmis => _gecmis;

    /// <summary>Ortam değişkeninde (GROQ_API_KEY) bir anahtar var mı? Değerin kendisi hiç gösterilmez.</summary>
    public static bool OrtamdaAnahtarVar() => OrtamdanAnahtarOku() is not null;

    private static string? OrtamdanAnahtarOku()
    {
        string? deger = Environment.GetEnvironmentVariable(AnahtarOrtamDegiskeni)?.Trim();
        return string.IsNullOrEmpty(deger) ? null : deger;
    }

    /// <summary>
    /// API'den gelen model listesinden varsayılan sohbet modelini seçer; liste boşsa null döner.
    /// Model adı sabit değildir: adında "instant" geçen (Groq'un düşük gecikmeli sürümleri) model tercih edilir,
    /// yoksa listedeki ilk model. "compound" sistemleri (araç kullanan, ek kota harcayan) varsayılan olmaz.
    /// </summary>
    public static string? VarsayilanModeliSec(IEnumerable<string> modeller)
    {
        var hepsi = modeller.ToList();
        var adaylar = hepsi.Where(m => !m.Contains("compound", StringComparison.OrdinalIgnoreCase)).ToList();
        if (adaylar.Count == 0)
            adaylar = hepsi;

        return adaylar.FirstOrDefault(m => m.Contains("instant", StringComparison.OrdinalIgnoreCase))
               ?? adaylar.FirstOrDefault();
    }

    /// <summary>
    /// Kullanıcı mesajını (önceki konuşmayla birlikte) modele gönderir ve botun yanıtını döndürür.
    /// Başarılı olursa mesaj çifti geçmişe eklenir; hata olursa geçmiş değişmez.
    /// </summary>
    public async Task<string> MesajGonderAsync(string kullaniciMesaji, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(kullaniciMesaji))
            throw new ChatServisiException("Boş mesaj gönderilemez.");

        string model = ModelAdiniDogrula();
        var yeniMesaj = new ChatMesaji(MesajRolleri.Kullanici, kullaniciMesaji.Trim());

        // Önceki konuşma + yeni mesaj (geçmişe henüz eklemiyoruz: istek başarısız olursa tutarlı kalsın).
        var gonderilecek = new List<ChatMesaji>();
        if (!string.IsNullOrWhiteSpace(SistemTalimati))
            gonderilecek.Add(new ChatMesaji(MesajRolleri.Sistem, SistemTalimati.Trim()));
        gonderilecek.AddRange(_gecmis.TakeLast(MaksimumBaglamMesaji - 1));
        gonderilecek.Add(yeniMesaj);

        var istek = new GroqIstek { Model = model, Mesajlar = gonderilecek, Stream = false };
        string icerik = JsonSerializer.Serialize(istek, JsonSecenekleri);

        try
        {
            using var mesaj = IstekOlustur(HttpMethod.Post, "chat/completions", icerik);
            using var yanit = await _http.SendAsync(mesaj, ct);
            string metin = await yanit.Content.ReadAsStringAsync(ct);

            if (!yanit.IsSuccessStatusCode)
                throw new ChatServisiException(HataMesajiOlustur(yanit, metin, model));

            var sonuc = JsonSerializer.Deserialize<GroqYanit>(metin, JsonSecenekleri);
            if (!string.IsNullOrWhiteSpace(sonuc?.Error?.Message))
                throw new ChatServisiException($"Groq hata döndürdü: {sonuc.Error.Message}");

            var secenek = sonuc?.Secenekler?.FirstOrDefault();
            string botMetni = DusunmeBlogu().Replace(secenek?.Message?.Content ?? string.Empty, string.Empty).Trim();

            if (botMetni.Length == 0)
                throw new ChatServisiException(BosYanitMesajiOlustur(secenek));

            _gecmis.Add(yeniMesaj);
            _gecmis.Add(new ChatMesaji(MesajRolleri.Bot, botMetni));
            return botMetni;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            // İptal isteyen biz değiliz: HttpClient zaman aşımı.
            throw new ChatServisiException("Groq API zaman aşımına uğradı. Lütfen tekrar deneyin veya başka bir model seçin.");
        }
        catch (HttpRequestException ex)
        {
            throw new ChatServisiException(
                "Groq API'ye bağlanılamadı. İnternet bağlantınızı kontrol edin (sanal makinede ağın açık olduğundan emin olun).", ex);
        }
        catch (JsonException ex)
        {
            throw new ChatServisiException("Groq API'den geçersiz biçimde bir yanıt geldi.", ex);
        }
    }

    /// <summary>
    /// Groq API'den (GET /models) sohbete uygun, etkin modellerin adlarını döndürür (alfabetik).
    /// Ses/konuşma/güvenlik/gömme modelleri elenir. Hangi modelin ücretsiz planda açık olduğunu bu uç nokta
    /// bildirmez; planınızda kullanılamayan bir model seçilirse mesaj gönderirken anlaşılır bir hata görünür.
    /// </summary>
    public async Task<IReadOnlyList<string>> ModelleriListeleAsync(CancellationToken ct = default)
    {
        try
        {
            using var mesaj = IstekOlustur(HttpMethod.Get, "models", null);
            using var yanit = await _http.SendAsync(mesaj, ct);
            string metin = await yanit.Content.ReadAsStringAsync(ct);

            if (!yanit.IsSuccessStatusCode)
                throw new ChatServisiException(HataMesajiOlustur(yanit, metin, null));

            var liste = JsonSerializer.Deserialize<GroqModelListesi>(metin, JsonSecenekleri);
            return (liste?.Data ?? new())
                .Where(m => SohbeteUygunMu(m.Id, m.Active))
                .Select(m => m.Id)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ChatServisiException("Model listesi alınırken Groq API zaman aşımına uğradı.");
        }
        catch (HttpRequestException ex)
        {
            throw new ChatServisiException(
                "Groq API'ye bağlanılamadı. İnternet bağlantınızı kontrol edin (sanal makinede ağın açık olduğundan emin olun).", ex);
        }
        catch (JsonException ex)
        {
            throw new ChatServisiException("Model listesi okunamadı: Groq API'den geçersiz yanıt geldi.", ex);
        }
    }

    /// <summary>Konuşma geçmişini (botun hafızasını) siler.</summary>
    public void GecmisiTemizle() => _gecmis.Clear();

    /// <summary>Geçmişi ve ayarları JSON dosyasına kaydeder. API anahtarı ASLA dosyaya yazılmaz.</summary>
    public async Task GecmisiKaydetAsync(string dosyaYolu, CancellationToken ct = default)
    {
        var oturum = new ChatOturumu
        {
            Model = Model,
            SistemTalimati = SistemTalimati,
            Mesajlar = _gecmis.ToList(),
        };

        try
        {
            await using var akis = File.Create(dosyaYolu);
            await JsonSerializer.SerializeAsync(akis, oturum, JsonSecenekleri, ct);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new ChatServisiException($"Sohbet geçmişi kaydedilemedi: {ex.Message}", ex);
        }
    }

    /// <summary>Daha önce kaydedilmiş oturumu okur; mevcut geçmişin yerine koyar ve oturumu döndürür.</summary>
    public async Task<ChatOturumu> GecmisiYukleAsync(string dosyaYolu, CancellationToken ct = default)
    {
        ChatOturumu? oturum;
        try
        {
            await using var akis = File.OpenRead(dosyaYolu);
            oturum = await JsonSerializer.DeserializeAsync<ChatOturumu>(akis, JsonSecenekleri, ct);
        }
        catch (JsonException ex)
        {
            throw new ChatServisiException("Dosya geçerli bir sohbet geçmişi değil (JSON okunamadı).", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            throw new ChatServisiException($"Sohbet geçmişi okunamadı: {ex.Message}", ex);
        }

        if (oturum is null)
            throw new ChatServisiException("Dosya boş veya geçersiz.");

        // Yalnızca user/assistant mesajlarını ve dolu içerikleri kabul et.
        var temiz = oturum.Mesajlar
            .Where(m => m is not null
                        && !string.IsNullOrWhiteSpace(m.Content)
                        && (m.Role == MesajRolleri.Kullanici || m.Role == MesajRolleri.Bot))
            .ToList();

        // Konuşmanın kullanıcı mesajıyla başlaması beklenir.
        while (temiz.Count > 0 && temiz[0].Role == MesajRolleri.Bot)
            temiz.RemoveAt(0);

        _gecmis.Clear();
        _gecmis.AddRange(temiz);
        oturum.Mesajlar = temiz;
        return oturum;
    }

    public void Dispose()
    {
        if (_httpSahibi)
            _http.Dispose();
    }

    // ---------- Yardımcılar ----------

    private HttpRequestMessage IstekOlustur(HttpMethod yontem, string yol, string? jsonGovde)
    {
        string anahtar = AnahtariBul();
        var mesaj = new HttpRequestMessage(yontem, new Uri($"{TabanAdres.TrimEnd('/')}/{yol}"));

        // Anahtar URL'ye değil başlığa konur: günlüklere/hata mesajlarına sızmaz.
        mesaj.Headers.Authorization = new AuthenticationHeaderValue("Bearer", anahtar);
        // HttpClient varsayılan olarak User-Agent göndermez; Groq'un önündeki güvenlik katmanı bunları reddedebilir.
        mesaj.Headers.UserAgent.ParseAdd(KullaniciAjani);
        mesaj.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        if (jsonGovde is not null)
            mesaj.Content = new StringContent(jsonGovde, Encoding.UTF8, "application/json");
        return mesaj;
    }

    // Öncelik: arayüzdeki alan; boşsa GROQ_API_KEY ortam değişkeni.
    private string AnahtariBul()
    {
        string anahtar = (string.IsNullOrWhiteSpace(ApiAnahtari) ? OrtamdanAnahtarOku() : ApiAnahtari.Trim()) ?? string.Empty;

        if (anahtar.Length == 0)
        {
            throw new ChatServisiException(
                $"API anahtarı bulunamadı. Anahtarı üstteki alana yapıştırın veya {AnahtarOrtamDegiskeni} ortam değişkenini ayarlayıp uygulamayı yeniden başlatın. "
              + "Ücretsiz anahtar: https://console.groq.com/keys");
        }
        if (anahtar.Any(c => c <= ' ' || c > '~'))
            throw new ChatServisiException("API anahtarı geçersiz karakter içeriyor (boşluk, satır sonu vb.). Anahtarı yeniden kopyalayın.");

        return anahtar;
    }

    // Model adı istek gövdesinde gider (URL'de değil); yine de beklenmeyen karakterleri reddederiz.
    private string ModelAdiniDogrula()
    {
        string model = (Model ?? string.Empty).Trim();
        if (model.Length == 0)
            throw new ChatServisiException("Önce bir model seçin: \"Modelleri Yenile\" düğmesiyle Groq'tan listeyi alıp seçin.");
        if (!ModelAdiDeseni().IsMatch(model))
            throw new ChatServisiException($"Geçersiz model adı: \"{model}\". Listeden bir model seçin.");
        return model;
    }

    private static bool SohbeteUygunMu(string id, bool? etkin)
    {
        if (string.IsNullOrWhiteSpace(id) || etkin == false)
            return false;
        return !SohbetDisiModelIpuclari.Any(ip => id.Contains(ip, StringComparison.OrdinalIgnoreCase));
    }

    private static string? SunucuMesaji(string govde)
    {
        try
        {
            string? m = JsonSerializer.Deserialize<GroqYanit>(govde, JsonSecenekleri)?.Error?.Message;
            if (string.IsNullOrWhiteSpace(m))
                return null;
            m = m.Trim();
            return m.Length > 300 ? m[..300] + "…" : m;
        }
        catch (JsonException)
        {
            return null; // Gövde JSON değil (ör. HTML hata sayfası); yok say.
        }
    }

    private static string HataMesajiOlustur(HttpResponseMessage yanit, string govde, string? model)
    {
        int kod = (int)yanit.StatusCode;
        string? sunucu = SunucuMesaji(govde);
        string ek = sunucu is null ? string.Empty : $" (Sunucu: {sunucu})";

        bool kaldirilmis = sunucu?.Contains("decommission", StringComparison.OrdinalIgnoreCase) == true;
        bool modelYok = sunucu is not null
            && sunucu.Contains("model", StringComparison.OrdinalIgnoreCase)
            && (sunucu.Contains("not found", StringComparison.OrdinalIgnoreCase)
                || sunucu.Contains("does not exist", StringComparison.OrdinalIgnoreCase));

        if (kaldirilmis)
            return $"\"{model}\" modeli Groq tarafından kullanımdan kaldırılmış. \"Modelleri Yenile\" ile güncel listeden başka bir model seçin.{ek}";

        switch (kod)
        {
            case 401:
                return $"API anahtarı geçersiz veya hatalı (401). Anahtarı kontrol edin; gerekirse console.groq.com/keys adresinden yenisini oluşturun.{ek}";
            case 403:
                return "Erişim reddedildi (403). Anahtarınızın bu modele/işleme izni olmayabilir, model planınızda kullanılamıyor olabilir "
                     + $"veya ağınız/bölgeniz engelleniyor olabilir. Listeden başka bir model deneyin.{ek}";
            case 404:
            case 400 when modelYok:
                return model is null
                    ? $"İstenen Groq adresi bulunamadı (404).{ek}"
                    : $"Model bulunamadı: \"{model}\". \"Modelleri Yenile\" ile listeden geçerli bir model seçin.{ek}";
            case 413:
                return $"İstek bu model için çok büyük (413). \"Geçmişi Temizle\" (/temizle) ile konuşmayı kısaltın veya mesajı küçültün.{ek}";
            case 429:
                string bekle = yanit.Headers.RetryAfter?.Delta is { } sure
                    ? $" Yaklaşık {Math.Ceiling(sure.TotalSeconds)} saniye sonra tekrar deneyin."
                    : " Biraz bekleyip tekrar deneyin.";
                return "İstek sınırına/kotaya ulaşıldı (429); ücretsiz planda her modelin dakikalık ve günlük sınırı vardır." + bekle
                     + $" Uzun geçmiş token sınırını hızlandırır: gerekirse geçmişi temizleyin veya başka bir model seçin.{ek}";
            case >= 500:
                return $"Groq API şu anda yanıt veremiyor ({kod}); sunucu yoğun olabilir. Biraz sonra tekrar deneyin.{ek}";
            default:
                return $"Groq API hata döndürdü ({kod} {yanit.StatusCode}).{ek}";
        }
    }

    private static string BosYanitMesajiOlustur(GroqSecenek? secenek)
    {
        if (secenek?.FinishReason == "length")
            return "Yanıt uzunluk sınırına takıldı ve görünür bir metin üretilemedi. Mesajı kısaltıp veya başka bir model seçip tekrar deneyin.";
        if (!string.IsNullOrEmpty(secenek?.FinishReason) && secenek.FinishReason != "stop")
            return $"Groq yanıt üretmedi (neden: {secenek.FinishReason}). Mesajı değiştirip tekrar deneyin.";
        return "Groq boş bir yanıt döndürdü. Lütfen tekrar deneyin.";
    }
}
