# YMH219-Chatbot — LLM ile Sohbet Botu

Nesne Tabanlı Programlama (YMH 219) ek uygulama ödevi.

**Öğrenci:** `ADINIZ SOYADINIZ` · **Öğrenci No:** `ÖĞRENCİ NUMARANIZ`

## Proje Amacı

Büyük bir dil modeline (LLM) bağlanıp kullanıcıyla sohbet eden bir Windows Forms uygulamasıdır.
Model, **GroqCloud API**'si (OpenAI uyumlu, bulut tabanlı) üzerinden kullanılır; bilgisayara **model veya ek program
kurmak gerekmez**, yalnızca internet bağlantısı ve ücretsiz bir Groq API anahtarı yeterlidir.

Odak noktaları: servise HTTP isteği göndermek, konuşma geçmişini tutarak bağlamı korumak ve sohbet
mantığını arayüzden ayrı bir servis sınıfında (`ChatServisi`) kapsüllemektir.

**LLM tercihi:** GroqCloud API (bulut). API anahtarı kaynak kodda **bulunmaz**; önce arayüzdeki maskeli alandan,
boşsa `GROQ_API_KEY` ortam değişkeninden okunur (aşağıya bakın).

## Kullanılan Teknolojiler

| Teknoloji | Kullanım |
|---|---|
| C# / .NET 10, Windows Forms | Arayüz ve uygulama |
| `HttpClient` | Groq REST API'sine `POST /openai/v1/chat/completions` ve `GET /openai/v1/models` istekleri |
| `System.Text.Json` | İstek gövdesinin hazırlanması, yanıtın çözümlenmesi, geçmişin dosyaya kaydı |
| `async/await`, `CancellationToken` | Arayüzü dondurmadan istek gönderme ve iptal etme |
| GroqCloud API | Model adı koda gömülü değildir; liste API'den alınır ve oradan seçilir |

**NuGet paketi kullanılmamıştır**; yalnızca .NET'in kendi kütüphaneleri kullanılır.

## Proje Yapısı

```
YMH219-Chatbot/
├── YMH219-Chatbot.sln
├── YMH219Chatbot/
│   ├── Program.cs                  # Giriş noktası, genel hata yakalama
│   ├── MainForm.cs / .Designer.cs  # Arayüz (yalnızca kullanıcı etkileşimi)
│   ├── Services/
│   │   ├── ChatServisi.cs          # Sohbet mantığı: HTTP, JSON, geçmiş, hata yönetimi
│   │   └── ChatServisiException.cs # Kullanıcıya gösterilebilir anlaşılır hata
│   └── Models/
│       ├── ChatMesaji.cs           # Rol + içerik (record)
│       ├── ChatOturumu.cs          # Dosyaya kaydedilen oturum
│       └── GroqDto.cs              # Groq API istek/yanıt sınıfları
├── tests/YMH219Chatbot.ServisTestleri/   # Sahte HTTP yanıtlarıyla servis testleri
└── docs/ekran-goruntuleri/
```

`ChatServisi`, Windows Forms'a hiç bağımlı değildir; konuşma geçmişi (`List<ChatMesaji>`) bu sınıfın içinde
tutulur ve her istekte modele bağlam olarak gönderilir.

## Kurulum ve Çalıştırma

### 1. Gereksinimler
- Windows 10/11 (x64 veya ARM64) — Windows Forms yalnızca Windows'ta çalışır
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (Visual Studio 2026 kullanıyorsanız SDK ile birlikte gelir)
- İnternet bağlantısı ve bir **Groq API anahtarı**

### 2. Groq API anahtarını oluşturun
1. <https://console.groq.com> adresinde hesap açın / giriş yapın (ücretsiz planda kredi kartı gerekmez).
2. <https://console.groq.com/keys> sayfasında **Create API Key** düğmesine basın, anahtara bir ad verin.
3. Anahtarı **hemen kopyalayın** (tam değeri yalnızca oluşturma anında gösterilir).

> Anahtarı kimseyle paylaşmayın, koda veya README'ye yazmayın, GitHub'a yüklemeyin. Hesabınıza kredi/ödeme
> yöntemi eklemeniz gerekmez; bu proje ücretsiz plan için tasarlanmıştır.

### 3. Anahtarı Windows ortam değişkeni olarak tanımlayın (önerilen)
**Yöntem A — arayüzle (komut geçmişine yazılmaz):**
1. Başlat menüsünde **"ortam değişkenlerini düzenle"** (Edit environment variables for your account) yazıp açın.
2. **Kullanıcı değişkenleri** altında **Yeni...** düğmesine basın.
3. Değişken adı: `GROQ_API_KEY`, değeri: kopyaladığınız anahtar → **Tamam**.

**Yöntem B — PowerShell ile:**
```powershell
setx GROQ_API_KEY "BURAYA_ANAHTARINIZ"
```
(Bu komut PowerShell geçmişine yazılır; paylaşılan bir bilgisayardaysanız Yöntem A'yı tercih edin.)

Ardından **Visual Studio'yu / terminali kapatıp yeniden açın** (ortam değişkeni yalnızca yeni açılan programlara geçer).
Ortam değişkeni tanımlamak istemezseniz anahtarı uygulamadaki **API Anahtarı** alanına yapıştırabilirsiniz; bu değer
yalnızca o oturumda bellekte tutulur, hiçbir yere kaydedilmez. **Alan doluysa önce o kullanılır, boşsa `GROQ_API_KEY`.**

### 4. Uygulamayı çalıştırın
**Visual Studio ile:** `YMH219-Chatbot.sln` dosyasını açın → başlangıç projesi `YMH219Chatbot` → `F5`.

**Komut satırı ile:**
```powershell
git clone https://github.com/<kullanici-adiniz>/YMH219-Chatbot.git
cd YMH219-Chatbot
dotnet run --project YMH219Chatbot
```
Uygulama açılınca modeller Groq'tan otomatik listelenir ve listeden bir model seçilir. Liste gelmezse
**Modelleri Yenile**'ye basın; hata mesajı neyin eksik olduğunu söyler.

### 5. Testleri çalıştırın (isteğe bağlı)
```powershell
dotnet run --project tests/YMH219Chatbot.ServisTestleri
```
Testler sahte HTTP yanıtlarıyla çalışır; gerçek Groq API'ye bağlanmaz ve API anahtarı gerektirmez.

## Temel Özellikler

- Mesaj yazıp **Enter** ile gönderme (Shift+Enter: yeni satır); botun yanıtı sohbet penceresinde görünür.
- **Konuşma geçmişi tutulur**; bot önceki mesajların bağlamını hatırlar (system / user / assistant rolleriyle,
  son 40 mesaj modele gönderilir).
- İstek sürerken arayüz donmaz; **İptal** düğmesiyle istek durdurulabilir.
- Hata yönetimi: anahtar eksik/geçersiz (401), erişim reddedildi (403), model bulunamadı/kaldırıldı (404/400),
  istek çok büyük (413), kota/hız sınırı (429, bekleme süresiyle), sunucu hataları (5xx), internet yok ve zaman aşımı
  için anlaşılır Türkçe mesajlar gösterilir, **uygulama çökmez**; yazılan mesaj kaybolmaz.
- İsteğe bağlı geliştirmelerin tamamı:
  - **Sistem talimatı / rol** verme (ör. ders asistanı)
  - **Sohbet geçmişini dosyaya kaydetme / yükleme** (Sohbet menüsü, `Ctrl+S` / `Ctrl+O`, JSON; API anahtarı dosyaya yazılmaz)
  - **Model seçme** (Groq'un `/models` listesinden; ses, güvenlik ve gömme modelleri elenir)
  - **Geçmişi temizleme** (düğme, menü veya `/temizle` komutu)

## Ekran Görüntüleri
<img width="1623" height="1335" alt="Ekran Resmi 2026-12-19 22 07 01" src="https://github.com/user-attachments/assets/971127c7-154c-43a8-a906-6bdf1df4210b" />



<img width="1625" height="1323" alt="Ekran Resmi 2026-12-19 21 24 57" src="https://github.com/user-attachments/assets/5ba14d0e-d5ce-4734-9fc9-fd0a5cef3291" />



## Bilinen Sınırlamalar / Geliştirme Notları

- Yanıt, model tamamlandıktan sonra tek parça gösterilir (akış / "yazıyormuş gibi" gösterim yok).
- Yalnızca Groq (OpenAI uyumlu) API'si desteklenir.
- Çalışması için internet gerekir. Ücretsiz planda her modelin **ayrı** dakikalık/günlük istek ve token sınırı vardır;
  aşılırsa 429 hatası görünür. Hesabınızın güncel limitleri <https://console.groq.com/settings/limits> sayfasındadır.
- Groq'un model listesi hangi modelin ücretsiz planda açık olduğunu bildirmez. Planınızda kullanılamayan bir model
  seçerseniz mesaj gönderirken (403/404) hata görürsünüz; listeden başka bir model seçin.
- Varsayılan model sabit değildir: listeden, adında "instant" geçen (düşük gecikmeli) bir model, yoksa ilk model seçilir.
- Ücretsiz planda token/dakika sınırı düşüktür; uzun sohbetlerde 413/429 alırsanız geçmişi temizleyin (`/temizle`).
- Bağlam, son 40 mesajla sınırlıdır.
- Uygulama yalnızca Windows'ta çalışır (Windows Forms). Testler ise .NET 10 olan her platformda çalışır.

## Güvenlik Notu

- **API anahtarı kaynak koda yazılmamıştır ve repoda yoktur.** Anahtar önce arayüzdeki maskeli alandan (kaydedilmez),
  boşsa `GROQ_API_KEY` ortam değişkeninden okunur.
- Anahtar her istekte `Authorization: Bearer` HTTP başlığıyla gönderilir; adrese eklenmez, hata mesajlarına ve kaydedilen
  sohbet geçmişi dosyasına yazılmaz. Test kodunda yalnızca sahte değerler bulunur.
- Gizli bilgi içerebilecek dosyalar (`.env`, `secrets.json`, `*.key` vb.) ve kaydedilen sohbet geçmişleri
  `.gitignore` ile repo dışında tutulur.
- Anahtarınız yanlışlıkla paylaşılırsa <https://console.groq.com/keys> sayfasından silip yenisini oluşturun.
- Uygulama yasal ve eğitsel amaçla kullanılmalıdır.
