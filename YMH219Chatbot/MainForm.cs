using YMH219Chatbot.Models;
using YMH219Chatbot.Services;

namespace YMH219Chatbot;

/// <summary>
/// Sohbet arayüzü. Yalnızca kullanıcı etkileşimini yönetir; HTTP/JSON/bağlam mantığı ChatServisi'ndedir.
/// </summary>
public partial class MainForm : Form
{
    private static readonly Color KullaniciRengi = Color.RoyalBlue;
    private static readonly Color BotRengi = Color.DarkGreen;
    private static readonly Color HataRengi = Color.Firebrick;
    private static readonly Color BilgiRengi = Color.DimGray;

    private readonly ChatServisi _servis = new();
    private readonly Font _kalinFont;

    private CancellationTokenSource? _iptal;
    private bool _mesgul;
    private bool _kapaniyor;

    public MainForm()
    {
        InitializeComponent();

        _kalinFont = new Font(rtbSohbet.Font, FontStyle.Bold);

        // API anahtarı kaynak kodda tutulmaz: ortam değişkeninden okunur veya buraya yapıştırılır (hiçbir yere kaydedilmez).
        txtApiAnahtari.PlaceholderText = ChatServisi.OrtamdaAnahtarVar()
            ? $"{ChatServisi.AnahtarOrtamDegiskeni} ortam değişkeni kullanılıyor (isterseniz buraya başka anahtar yapıştırın)"
            : $"API anahtarınızı yapıştırın (kaydedilmez) veya {ChatServisi.AnahtarOrtamDegiskeni} ayarlayın";
        cmbModel.Text = _servis.Model;
        txtSistem.Text = "Sen yardımsever bir ders asistanısın. Türkçe, kısa ve anlaşılır cevap ver.";
    }

    // ---------- Olaylar ----------

    private async void MainForm_Shown(object? sender, EventArgs e)
    {
        BilgiYaz("Merhaba! Mesajınızı yazıp Enter'a basın. Komutlar: /temizle (geçmişi sil), /yardim");
        txtMesaj.Focus();
        await GuvenliCalistirAsync(() => ModelleriYukleAsync());
    }

    private async void btnGonder_Click(object? sender, EventArgs e) => await GuvenliCalistirAsync(MesajGonderAsync);

    private async void txtMesaj_KeyDown(object? sender, KeyEventArgs e)
    {
        // Enter: gönder, Shift+Enter: yeni satır.
        if (e.KeyCode == Keys.Enter && !e.Shift)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;
            await GuvenliCalistirAsync(MesajGonderAsync);
        }
    }

    private void btnIptal_Click(object? sender, EventArgs e) => _iptal?.Cancel();

    private async void btnYenile_Click(object? sender, EventArgs e) => await GuvenliCalistirAsync(() => ModelleriYukleAsync());

    private void btnTemizle_Click(object? sender, EventArgs e) => GecmisiTemizle();

    private async void menuKaydet_Click(object? sender, EventArgs e) => await GuvenliCalistirAsync(GecmisiKaydetAsync);

    private async void menuYukle_Click(object? sender, EventArgs e) => await GuvenliCalistirAsync(GecmisiYukleAsync);

    private void menuCikis_Click(object? sender, EventArgs e) => Close();

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        _kapaniyor = true;
        _iptal?.Cancel();
        _servis.Dispose();
        _kalinFont.Dispose();
    }

    // ---------- İşlemler ----------

    private async Task MesajGonderAsync()
    {
        if (_mesgul)
            return;

        string metin = txtMesaj.Text.Trim();
        if (metin.Length == 0)
        {
            Durum("Önce bir mesaj yazın.");
            return;
        }

        // Komutlar
        if (metin.Equals("/temizle", StringComparison.OrdinalIgnoreCase))
        {
            txtMesaj.Clear();
            GecmisiTemizle();
            return;
        }
        if (metin.Equals("/yardim", StringComparison.OrdinalIgnoreCase))
        {
            txtMesaj.Clear();
            BilgiYaz("Komutlar: /temizle → konuşma geçmişini siler. Enter → gönder, Shift+Enter → yeni satır. "
                   + "Sohbet menüsünden geçmişi dosyaya kaydedip yükleyebilirsiniz.");
            return;
        }

        if (string.IsNullOrWhiteSpace(cmbModel.Text))
        {
            HataYaz("Lütfen bir model adı yazın veya listeden seçin.");
            return;
        }

        AyarlariServiseUygula();
        SohbeteYaz("Siz", metin, KullaniciRengi);
        txtMesaj.Clear();

        _iptal = new CancellationTokenSource();
        MesgulModu(true, "Bot yazıyor...");
        try
        {
            string yanit = await _servis.MesajGonderAsync(metin, _iptal.Token);
            SohbeteYaz("Bot", yanit, BotRengi);
            Durum($"Hazır. (Bağlamdaki mesaj sayısı: {_servis.Gecmis.Count})");
        }
        catch (OperationCanceledException)
        {
            if (_kapaniyor) return;
            BilgiYaz("İstek iptal edildi.");
            txtMesaj.Text = metin; // Kullanıcı yazdığını kaybetmesin.
            Durum("İptal edildi.");
        }
        catch (ChatServisiException ex)
        {
            HataYaz(ex.Message);
            txtMesaj.Text = metin;
            Durum("Hata oluştu.");
        }
        finally
        {
            _iptal?.Dispose();
            _iptal = null;
            if (!_kapaniyor)
            {
                MesgulModu(false, null);
                txtMesaj.SelectionStart = txtMesaj.TextLength;
                txtMesaj.Focus();
            }
        }
    }

    private async Task ModelleriYukleAsync()
    {
        if (_mesgul)
            return;

        AyarlariServiseUygula();
        MesgulModu(true, "Modeller yükleniyor...");
        try
        {
            var modeller = await _servis.ModelleriListeleAsync();
            if (_kapaniyor) return;

            string secili = cmbModel.Text.Trim();
            cmbModel.Items.Clear();
            cmbModel.Items.AddRange(modeller.Cast<object>().ToArray());

            if (modeller.Count == 0)
            {
                BilgiYaz("Groq API'ye bağlanıldı ancak sohbete uygun model listelenemedi. Birkaç dakika sonra \"Modelleri Yenile\"yi deneyin.");
                Durum("Model bulunamadı.");
            }
            else
            {
                if (secili.Length == 0 || !modeller.Contains(secili, StringComparer.OrdinalIgnoreCase))
                {
                    // Seçili model yoksa/listede değilse, API'den gelen listeden varsayılanı seç (sabit model adı yok).
                    cmbModel.SelectedItem = ChatServisi.VarsayilanModeliSec(modeller);
                }
                else
                    cmbModel.Text = secili;
                Durum($"Groq API'ye bağlanıldı. {modeller.Count} model bulundu.");
            }
        }
        catch (ChatServisiException ex)
        {
            if (_kapaniyor) return;
            HataYaz(ex.Message);
            Durum("Model listesi alınamadı.");
        }
        finally
        {
            if (!_kapaniyor)
                MesgulModu(false, null);
        }
    }

    private void GecmisiTemizle()
    {
        if (_mesgul)
            return;

        _servis.GecmisiTemizle();
        rtbSohbet.Clear();
        BilgiYaz("Konuşma geçmişi temizlendi; bot önceki mesajları artık hatırlamıyor.");
        Durum("Geçmiş temizlendi.");
    }

    private async Task GecmisiKaydetAsync()
    {
        if (_mesgul)
            return;
        if (_servis.Gecmis.Count == 0)
        {
            MessageBox.Show("Kaydedilecek bir konuşma yok.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dlg = new SaveFileDialog
        {
            Title = "Sohbet geçmişini kaydet",
            Filter = "JSON dosyası (*.json)|*.json",
            FileName = $"sohbet-gecmisi-{DateTime.Now:yyyyMMdd-HHmm}.json",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        AyarlariServiseUygula();
        try
        {
            await _servis.GecmisiKaydetAsync(dlg.FileName);
            Durum($"Geçmiş kaydedildi: {dlg.FileName}");
        }
        catch (ChatServisiException ex)
        {
            HataYaz(ex.Message);
        }
    }

    private async Task GecmisiYukleAsync()
    {
        if (_mesgul)
            return;

        using var dlg = new OpenFileDialog
        {
            Title = "Sohbet geçmişini yükle",
            Filter = "JSON dosyası (*.json)|*.json",
        };
        if (dlg.ShowDialog(this) != DialogResult.OK)
            return;

        try
        {
            ChatOturumu oturum = await _servis.GecmisiYukleAsync(dlg.FileName);

            if (!string.IsNullOrWhiteSpace(oturum.Model))
                cmbModel.Text = oturum.Model;
            txtSistem.Text = oturum.SistemTalimati;

            rtbSohbet.Clear();
            foreach (var m in oturum.Mesajlar)
            {
                if (m.Role == MesajRolleri.Kullanici)
                    SohbeteYaz("Siz", m.Content, KullaniciRengi, zamanGoster: false);
                else
                    SohbeteYaz("Bot", m.Content, BotRengi, zamanGoster: false);
            }
            BilgiYaz($"{oturum.Mesajlar.Count} mesaj yüklendi; sohbete kaldığınız yerden devam edebilirsiniz.");
            Durum("Geçmiş yüklendi.");
        }
        catch (ChatServisiException ex)
        {
            HataYaz(ex.Message);
        }
    }

    // ---------- Yardımcılar ----------

    private void AyarlariServiseUygula()
    {
        _servis.ApiAnahtari = txtApiAnahtari.Text;
        _servis.Model = cmbModel.Text.Trim();
        _servis.SistemTalimati = txtSistem.Text;
    }

    /// <summary>İstek sürerken arayüzü kilitler (çift gönderimi ve geçmişin karışmasını önler).</summary>
    private void MesgulModu(bool mesgul, string? durum)
    {
        _mesgul = mesgul;
        btnGonder.Enabled = !mesgul;
        btnIptal.Enabled = mesgul;
        btnTemizle.Enabled = !mesgul;
        btnYenile.Enabled = !mesgul;
        txtApiAnahtari.Enabled = !mesgul;
        cmbModel.Enabled = !mesgul;
        txtSistem.Enabled = !mesgul;
        menuSohbet.Enabled = !mesgul;
        txtMesaj.ReadOnly = mesgul;
        UseWaitCursor = mesgul;
        if (durum is not null)
            Durum(durum);
    }

    /// <summary>Async void olay yöneticilerinde beklenmeyen hatanın uygulamayı çökertmesini engeller.</summary>
    private async Task GuvenliCalistirAsync(Func<Task> is_)
    {
        try
        {
            await is_();
        }
        catch (Exception ex) when (!_kapaniyor)
        {
            HataYaz($"Beklenmeyen hata: {ex.Message}");
            if (_mesgul)
                MesgulModu(false, "Hata oluştu.");
        }
    }

    private void Durum(string metin) => lblDurum.Text = metin;

    private void SohbeteYaz(string kimden, string metin, Color renk, bool zamanGoster = true)
    {
        string baslik = zamanGoster ? $"{kimden} ({DateTime.Now:HH:mm})" : kimden;
        Ekle(baslik + Environment.NewLine, renk, _kalinFont);
        Ekle(metin + Environment.NewLine + Environment.NewLine, rtbSohbet.ForeColor, rtbSohbet.Font);
    }

    private void BilgiYaz(string metin) => Ekle(metin + Environment.NewLine + Environment.NewLine, BilgiRengi, rtbSohbet.Font);

    private void HataYaz(string metin) => Ekle("⚠ " + metin + Environment.NewLine + Environment.NewLine, HataRengi, _kalinFont);

    private void Ekle(string metin, Color renk, Font font)
    {
        rtbSohbet.SelectionStart = rtbSohbet.TextLength;
        rtbSohbet.SelectionLength = 0;
        rtbSohbet.SelectionColor = renk;
        rtbSohbet.SelectionFont = font;
        rtbSohbet.SelectedText = metin;
        rtbSohbet.SelectionStart = rtbSohbet.TextLength;
        rtbSohbet.ScrollToCaret();
    }
}
