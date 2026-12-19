using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using YMH219Chatbot.Models;
using YMH219Chatbot.Services;

namespace YMH219Chatbot.ServisTestleri;

/// <summary>Gerçek ağa çıkmadan, sahte HTTP yanıtlarıyla ChatServisi'ni sınar.</summary>
internal sealed class SahteSunucu : HttpMessageHandler
{
    public List<HttpRequestMessage> Mesajlar { get; } = new();
    public List<string> Govdeler { get; } = new();
    public Func<HttpRequestMessage, HttpResponseMessage> Yanit { get; set; } = _ => new HttpResponseMessage(HttpStatusCode.OK);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested(); // Gerçek HttpClient gibi iptali dikkate al.
        Mesajlar.Add(istek);
        Govdeler.Add(istek.Content is null ? string.Empty : await istek.Content.ReadAsStringAsync(ct));
        return Yanit(istek);
    }
}

internal static class Testler
{
    // Yalnızca SAHTE, anlamsız değerler: gerçek anahtar ASLA buraya yazılmaz.
    private const string OrtamAnahtari = "ORTAM-SAHTE-ANAHTAR-0001";
    private const string AlanAnahtari = "ALAN-SAHTE-ANAHTAR-0002";
    private const string Taban = "https://api.groq.com/openai/v1";

    private static int _hata;
    private static int _gecen;

    private static void Dogru(bool kosul, string ad)
    {
        if (kosul) _gecen++; else _hata++;
        Console.WriteLine((kosul ? "PASS " : "FAIL ") + ad);
    }

    private static HttpResponseMessage Json(HttpStatusCode kod, string json) =>
        new(kod) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static string Cevap(string metin, string bitis = "stop") =>
        "{\"choices\":[{\"index\":0,\"message\":{\"role\":\"assistant\",\"content\":" + JsonSerializer.Serialize(metin)
        + "},\"finish_reason\":\"" + bitis + "\"}]}";

    private static string Hata(string mesaj, string tur = "invalid_request_error") =>
        "{\"error\":{\"message\":" + JsonSerializer.Serialize(mesaj) + ",\"type\":\"" + tur + "\"}}";

    private static async Task<string> HataMesaji(ChatServisi s, string mesaj = "a")
    {
        try { await s.MesajGonderAsync(mesaj); return "HATA-FIRLATILMADI"; }
        catch (ChatServisiException e) { return e.Message; }
    }

    private static ChatServisi Yeni(SahteSunucu f, string model = "test-modeli") =>
        new(new HttpClient(f)) { Model = model, SistemTalimati = "Ders asistanısın" };

    public static async Task<int> Main()
    {
        string? eskiOrtam = Environment.GetEnvironmentVariable(ChatServisi.AnahtarOrtamDegiskeni);
        try
        {
            Environment.SetEnvironmentVariable(ChatServisi.AnahtarOrtamDegiskeni, null);
            await AnahtarTestleri();
            await SohbetTestleri();
            await HataTestleri();
            await YanitAyristirmaTestleri();
            await ModelTestleri();
            await GecmisDosyasiTestleri();
        }
        finally
        {
            Environment.SetEnvironmentVariable(ChatServisi.AnahtarOrtamDegiskeni, eskiOrtam);
        }

        Console.WriteLine(_hata == 0 ? $"TUM TESTLER GECTI ({_gecen})" : $"{_hata} TEST BASARISIZ, {_gecen} gecti");
        return _hata == 0 ? 0 : 1;
    }

    // ---------- API anahtarı ----------

    private static async Task AnahtarTestleri()
    {
        var f = new SahteSunucu();
        var s = Yeni(f);

        Dogru(!ChatServisi.OrtamdaAnahtarVar(), "ortamda anahtar yokken OrtamdaAnahtarVar=false");
        Dogru((await HataMesaji(s)).Contains("API anahtarı bulunamadı"), "anahtar yok -> yönlendirici mesaj");
        Dogru(f.Mesajlar.Count == 0, "anahtar yokken istek gönderilmedi");
        Dogru((await HataMesaji(s)).Contains("GROQ_API_KEY"), "mesaj GROQ_API_KEY adını söylüyor");

        Environment.SetEnvironmentVariable(ChatServisi.AnahtarOrtamDegiskeni, OrtamAnahtari);
        Dogru(ChatServisi.OrtamdaAnahtarVar(), "GROQ_API_KEY okundu");
        f.Yanit = _ => Json(HttpStatusCode.OK, Cevap("tamam"));

        await s.MesajGonderAsync("x");
        Dogru(f.Mesajlar[^1].Headers.Authorization?.ToString() == "Bearer " + OrtamAnahtari, "boş alan -> ortam değişkeni Bearer başlığında");

        s.ApiAnahtari = "  " + AlanAnahtari + "  ";
        await s.MesajGonderAsync("y");
        Dogru(f.Mesajlar[^1].Headers.Authorization?.ToString() == "Bearer " + AlanAnahtari, "arayüz alanı ortam değişkeninden ÖNCELİKLİ (kırpılmış)");
        s.ApiAnahtari = string.Empty;

        // Gizlilik: anahtar URL'de, gövdede olmamalı.
        var m = f.Mesajlar[^1];
        Dogru(!m.RequestUri!.ToString().Contains(OrtamAnahtari) && !m.RequestUri.Query.Contains("key", StringComparison.OrdinalIgnoreCase), "anahtar URL'de yok");
        Dogru(!f.Govdeler.Any(g => g.Contains(OrtamAnahtari) || g.Contains(AlanAnahtari)), "anahtar istek gövdesinde yok");
        Dogru(m.Headers.UserAgent.ToString().StartsWith("YMH219-Chatbot"), "User-Agent gönderiliyor");

        var s2 = Yeni(f); s2.ApiAnahtari = "boşluklu\nanahtar";
        Dogru((await HataMesaji(s2)).Contains("geçersiz karakter"), "bozuk anahtar biçimi reddedildi");
    }

    // ---------- Sohbet isteği ve bağlam ----------

    private static async Task SohbetTestleri()
    {
        var f = new SahteSunucu();
        var s = Yeni(f, "grup/model-1");
        s.ApiAnahtari = AlanAnahtari;
        int n = 0;
        f.Yanit = _ => Json(HttpStatusCode.OK, Cevap($"yanıt{++n}"));

        Dogru(await s.MesajGonderAsync("Merhaba") == "yanıt1", "ilk yanıt");
        Dogru(await s.MesajGonderAsync("Adım ne?") == "yanıt2", "ikinci yanıt");
        Dogru(s.Gecmis.Count == 4, "geçmişte 4 mesaj");

        var r = f.Mesajlar[1];
        Dogru(r.Method == HttpMethod.Post && r.RequestUri!.ToString() == Taban + "/chat/completions", "POST /openai/v1/chat/completions");

        var kok = JsonDocument.Parse(f.Govdeler[1]).RootElement;
        Dogru(kok.GetProperty("model").GetString() == "grup/model-1", "model adı gövdede (eğik çizgili ad sorunsuz)");
        Dogru(kok.GetProperty("stream").GetBoolean() == false, "stream=false");
        var ms = kok.GetProperty("messages");
        string[] roller = ms.EnumerateArray().Select(x => x.GetProperty("role").GetString()!).ToArray();
        Dogru(roller.SequenceEqual(new[] { "system", "user", "assistant", "user" }), "roller: system, user, assistant, user -> " + string.Join(",", roller));
        Dogru(ms[0].GetProperty("content").GetString() == "Ders asistanısın"
              && ms[1].GetProperty("content").GetString() == "Merhaba"
              && ms[2].GetProperty("content").GetString() == "yanıt1"
              && ms[3].GetProperty("content").GetString() == "Adım ne?", "içerikler doğru sırada (bağlam korunuyor)");

        // Sistem talimatı boşsa system mesajı gönderilmez.
        s.SistemTalimati = "  ";
        await s.MesajGonderAsync("p");
        var ms2 = JsonDocument.Parse(f.Govdeler[^1]).RootElement.GetProperty("messages");
        Dogru(ms2[0].GetProperty("role").GetString() == "user", "boş sistem talimatı -> system mesajı yok");
        s.SistemTalimati = "Ders asistanısın";

        // Bağlam penceresi sınırı
        var s3 = Yeni(f); s3.ApiAnahtari = AlanAnahtari; s3.SistemTalimati = string.Empty;
        f.Yanit = _ => Json(HttpStatusCode.OK, Cevap("c"));
        for (int i = 0; i < 30; i++) await s3.MesajGonderAsync("m" + i);
        await s3.MesajGonderAsync("son");
        var cc = JsonDocument.Parse(f.Govdeler[^1]).RootElement.GetProperty("messages");
        Dogru(cc.GetArrayLength() <= ChatServisi.MaksimumBaglamMesaji
              && cc[cc.GetArrayLength() - 1].GetProperty("content").GetString() == "son",
              $"bağlam en fazla {ChatServisi.MaksimumBaglamMesaji} mesajla sınırlı ({cc.GetArrayLength()}), son mesaj korunuyor");

        // Hata olursa geçmiş değişmez
        var s4 = Yeni(f); s4.ApiAnahtari = AlanAnahtari;
        f.Yanit = _ => Json(HttpStatusCode.OK, Cevap("ok"));
        await s4.MesajGonderAsync("bir");
        f.Yanit = _ => Json(HttpStatusCode.InternalServerError, Hata("boom"));
        await HataMesaji(s4);
        Dogru(s4.Gecmis.Count == 2, "hata sonrası geçmiş değişmedi");
        s4.GecmisiTemizle();
        Dogru(s4.Gecmis.Count == 0, "geçmişi temizle");

        // Doğrulamalar
        var s5 = Yeni(f, ""); s5.ApiAnahtari = AlanAnahtari;
        f.Yanit = _ => Json(HttpStatusCode.OK, Cevap("x"));
        int once = f.Mesajlar.Count;
        Dogru((await HataMesaji(s5)).Contains("model seçin") && f.Mesajlar.Count == once, "model boşken istek yok, yönlendirici mesaj");
        s5.Model = "model adı\"; drop";
        Dogru((await HataMesaji(s5)).Contains("Geçersiz model adı"), "geçersiz model adı reddedildi");
        s5.Model = "ok-model";
        Dogru((await HataMesaji(s5, "   ")).Contains("Boş mesaj"), "boş mesaj reddedildi");
    }

    // ---------- Hata yönetimi ----------

    private static async Task HataTestleri()
    {
        var f = new SahteSunucu();
        var s = Yeni(f); s.ApiAnahtari = AlanAnahtari;
        string m;

        f.Yanit = _ => Json(HttpStatusCode.Unauthorized, Hata("Invalid API Key", "invalid_request_error"));
        m = await HataMesaji(s);
        Dogru(m.Contains("401") && m.Contains("geçersiz") && !m.Contains(AlanAnahtari), "401 anahtar geçersiz (anahtar mesajda yok)");

        f.Yanit = _ => Json(HttpStatusCode.Forbidden, Hata("Access denied", "permissions_error"));
        m = await HataMesaji(s);
        Dogru(m.Contains("403") && m.Contains("Erişim reddedildi"), "403 erişim reddedildi");

        f.Yanit = _ => Json(HttpStatusCode.NotFound, Hata("The model `x` does not exist", "invalid_request_error"));
        m = await HataMesaji(s);
        Dogru(m.Contains("Model bulunamadı") && m.Contains("test-modeli"), "404 model bulunamadı");

        f.Yanit = _ => Json(HttpStatusCode.BadRequest, Hata("The model `x` does not exist or you do not have access to it."));
        Dogru((await HataMesaji(s)).Contains("Model bulunamadı"), "400 + 'does not exist' -> model bulunamadı");

        f.Yanit = _ => Json(HttpStatusCode.BadRequest, Hata("The model `x` has been decommissioned and is no longer supported."));
        Dogru((await HataMesaji(s)).Contains("kaldırılmış"), "400 decommissioned -> model kaldırılmış");

        f.Yanit = _ => Json(HttpStatusCode.BadRequest, Hata("messages must not be empty"));
        m = await HataMesaji(s);
        Dogru(m.Contains("400") && m.Contains("messages must not be empty"), "400 genel -> sunucu mesajı eklenir");

        f.Yanit = _ => Json((HttpStatusCode)413, Hata("Request too large for model on tokens per minute (TPM)"));
        Dogru((await HataMesaji(s)).Contains("/temizle"), "413 istek çok büyük -> geçmişi temizle önerisi");

        f.Yanit = _ =>
        {
            var y = Json((HttpStatusCode)429, Hata("Rate limit reached", "tokens"));
            y.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(7));
            return y;
        };
        m = await HataMesaji(s);
        Dogru(m.Contains("429") && m.Contains("7 saniye"), "429 + Retry-After -> süre belirtilir");

        f.Yanit = _ => Json((HttpStatusCode)429, Hata("Rate limit reached"));
        Dogru((await HataMesaji(s)).Contains("Biraz bekleyip"), "429 Retry-After yok -> genel bekleme mesajı");

        f.Yanit = _ => Json(HttpStatusCode.ServiceUnavailable, Hata("overloaded"));
        Dogru((await HataMesaji(s)).Contains("yanıt veremiyor"), "503 sunucu hatası");
        f.Yanit = _ => Json(HttpStatusCode.InternalServerError, "{}");
        Dogru((await HataMesaji(s)).Contains("yanıt veremiyor"), "500 sunucu hatası");

        f.Yanit = _ => new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StringContent("<html>blocked</html>") };
        Dogru((await HataMesaji(s)).Contains("403"), "JSON olmayan (HTML) hata gövdesi çökertmez");

        f.Yanit = _ => throw new HttpRequestException("ağ yok");
        Dogru((await HataMesaji(s)).Contains("bağlanılamadı"), "bağlantı hatası");

        f.Yanit = _ => Json(HttpStatusCode.OK, "<html>");
        Dogru((await HataMesaji(s)).Contains("geçersiz biçimde"), "geçersiz JSON");

        f.Yanit = _ => throw new TaskCanceledException();
        Dogru((await HataMesaji(s)).Contains("zaman aşımı"), "zaman aşımı");

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        f.Yanit = _ => Json(HttpStatusCode.OK, Cevap("x"));
        try { await s.MesajGonderAsync("a", cts.Token); Dogru(false, "iptal"); }
        catch (OperationCanceledException) { Dogru(true, "kullanıcı iptali OperationCanceledException olarak geçer"); }
        catch (ChatServisiException) { Dogru(false, "iptal yanlışlıkla hata mesajına çevrildi"); }
    }

    // ---------- Yanıt ayrıştırma ----------

    private static async Task YanitAyristirmaTestleri()
    {
        var f = new SahteSunucu();
        var s = Yeni(f); s.ApiAnahtari = AlanAnahtari;

        f.Yanit = _ => Json(HttpStatusCode.OK, Cevap("<think>gizli düşünce</think>\n\nGörünen yanıt"));
        Dogru(await s.MesajGonderAsync("a") == "Görünen yanıt", "<think> bloğu temizlenir");
        Dogru(s.Gecmis[^1].Content == "Görünen yanıt", "geçmişe temizlenmiş yanıt yazılır");

        f.Yanit = _ => Json(HttpStatusCode.OK, Cevap("<think>bitmeyen düşünce", "length"));
        Dogru((await HataMesaji(s)).Contains("uzunluk sınırına"), "yalnızca düşünce + finish_reason=length -> anlaşılır hata");

        f.Yanit = _ => Json(HttpStatusCode.OK, "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":null},\"finish_reason\":\"stop\"}]}");
        Dogru((await HataMesaji(s)).Contains("boş"), "content=null -> boş yanıt hatası");

        f.Yanit = _ => Json(HttpStatusCode.OK, "{\"choices\":[]}");
        Dogru((await HataMesaji(s)).Contains("boş"), "choices boş -> boş yanıt hatası");

        f.Yanit = _ => Json(HttpStatusCode.OK, Hata("model hatası"));
        Dogru((await HataMesaji(s)).Contains("model hatası"), "200 ile gelen error nesnesi hata sayılır");
    }

    // ---------- Model listesi ----------

    private static async Task ModelTestleri()
    {
        var f = new SahteSunucu();
        var s = Yeni(f); s.ApiAnahtari = AlanAnahtari;

        f.Yanit = _ => Json(HttpStatusCode.OK, """
            {"object":"list","data":[
              {"id":"zeta/buyuk-model","object":"model","active":true,"context_window":131072},
              {"id":"alfa-8b-instant","object":"model","active":true,"context_window":131072},
              {"id":"whisper-test-v3","object":"model","active":true},
              {"id":"orpheus-tts-test","object":"model","active":true},
              {"id":"prompt-guard-test","object":"model","active":true},
              {"id":"kaldirilmis-model","object":"model","active":false},
              {"id":"groq/compound","object":"model","active":true},
              {"id":"alfa-8b-instant","object":"model","active":true}
            ]}
            """);
        var liste = await s.ModelleriListeleAsync();
        var son = f.Mesajlar[^1];
        Dogru(son.Method == HttpMethod.Get && son.RequestUri!.ToString() == Taban + "/models", "GET /openai/v1/models");
        Dogru(son.Headers.Authorization?.Scheme == "Bearer", "model listesi isteği Bearer ile");
        Dogru(string.Join(",", liste) == "alfa-8b-instant,groq/compound,zeta/buyuk-model",
              "liste: ses/güvenlik/etkin olmayan elendi, tekrar yok, alfabetik -> " + string.Join(",", liste));

        Dogru(ChatServisi.VarsayilanModeliSec(liste) == "alfa-8b-instant", "varsayılan: listeden 'instant' modeli seçilir");
        Dogru(ChatServisi.VarsayilanModeliSec(new[] { "a/compound", "b/model" }) == "b/model", "varsayılan: compound sistemi tercih edilmez");
        Dogru(ChatServisi.VarsayilanModeliSec(new[] { "x/compound" }) == "x/compound", "varsayılan: tek seçenek compound ise yine döner");
        Dogru(ChatServisi.VarsayilanModeliSec(Array.Empty<string>()) is null, "varsayılan: liste boşsa null");
        Dogru(new ChatServisi().Model.Length == 0, "başlangıçta sabit model adı yok");

        f.Yanit = _ => Json(HttpStatusCode.Unauthorized, Hata("Invalid API Key"));
        try { await s.ModelleriListeleAsync(); Dogru(false, "liste 401"); }
        catch (ChatServisiException e) { Dogru(e.Message.Contains("401"), "model listesi 401 -> anlaşılır hata"); }

        f.Yanit = _ => throw new HttpRequestException("x");
        try { await s.ModelleriListeleAsync(); Dogru(false, "liste bağlantı"); }
        catch (ChatServisiException e) { Dogru(e.Message.Contains("bağlanılamadı"), "model listesi bağlantı hatası"); }

        f.Yanit = _ => Json(HttpStatusCode.OK, "bozuk");
        try { await s.ModelleriListeleAsync(); Dogru(false, "liste json"); }
        catch (ChatServisiException e) { Dogru(e.Message.Contains("okunamadı"), "model listesi bozuk JSON"); }
    }

    // ---------- Geçmişi kaydet / yükle ----------

    private static async Task GecmisDosyasiTestleri()
    {
        var f = new SahteSunucu();
        var s = Yeni(f, "kayit-modeli");
        s.ApiAnahtari = AlanAnahtari;
        f.Yanit = _ => Json(HttpStatusCode.OK, Cevap("Merhaba dünya"));
        await s.MesajGonderAsync("Adım Çağrı, ğüşıöç");

        string yol = Path.Combine(Path.GetTempPath(), $"ymh219-test-{Guid.NewGuid():N}.json");
        try
        {
            await s.GecmisiKaydetAsync(yol);
            string dosya = File.ReadAllText(yol);
            Dogru(dosya.Contains("ğüşıöç"), "kaydet: Türkçe karakterler okunur halde");
            Dogru(!dosya.Contains("SAHTE-ANAHTAR"), "kaydet: API anahtarı dosyada YOK");

            s.GecmisiTemizle();
            var o = await s.GecmisiYukleAsync(yol);
            Dogru(s.Gecmis.Count == 2 && o.Model == "kayit-modeli" && o.SistemTalimati == "Ders asistanısın", "yükle: geçmiş, model ve sistem talimatı geri geldi");
            Dogru(s.Gecmis[0].Role == "user" && s.Gecmis[1].Role == "assistant", "yükle: roller korundu");

            File.WriteAllText(yol, "{\"mesajlar\":[{\"role\":\"assistant\",\"content\":\"baştaki bot\"},{\"role\":\"system\",\"content\":\"s\"},{\"role\":\"user\",\"content\":\"u\"},{\"role\":\"user\",\"content\":\"  \"}]}");
            await s.GecmisiYukleAsync(yol);
            Dogru(s.Gecmis.Count == 1 && s.Gecmis[0].Content == "u", "yükle: baştaki bot, system ve boş mesajlar ayıklandı");

            File.WriteAllText(yol, "bozuk dosya");
            try { await s.GecmisiYukleAsync(yol); Dogru(false, "bozuk dosya"); }
            catch (ChatServisiException) { Dogru(true, "bozuk dosya -> anlaşılır hata"); }
        }
        finally
        {
            if (File.Exists(yol)) File.Delete(yol);
        }

        try { await s.GecmisiYukleAsync(Path.Combine(Path.GetTempPath(), "yok-" + Guid.NewGuid().ToString("N") + ".json")); Dogru(false, "olmayan dosya"); }
        catch (ChatServisiException) { Dogru(true, "olmayan dosya -> anlaşılır hata"); }
    }
}
