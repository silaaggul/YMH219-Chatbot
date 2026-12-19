#nullable disable
namespace YMH219Chatbot;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        menuStrip = new MenuStrip();
        menuSohbet = new ToolStripMenuItem();
        menuKaydet = new ToolStripMenuItem();
        menuYukle = new ToolStripMenuItem();
        menuAyrac1 = new ToolStripSeparator();
        menuTemizle = new ToolStripMenuItem();
        menuAyrac2 = new ToolStripSeparator();
        menuCikis = new ToolStripMenuItem();
        statusStrip = new StatusStrip();
        lblDurum = new ToolStripStatusLabel();
        tblUst = new TableLayoutPanel();
        lblApiAnahtari = new Label();
        txtApiAnahtari = new TextBox();
        lblModel = new Label();
        cmbModel = new ComboBox();
        btnYenile = new Button();
        lblSistem = new Label();
        txtSistem = new TextBox();
        panelAlt = new Panel();
        txtMesaj = new TextBox();
        panelButonlar = new Panel();
        btnGonder = new Button();
        btnIptal = new Button();
        btnTemizle = new Button();
        rtbSohbet = new RichTextBox();
        menuStrip.SuspendLayout();
        statusStrip.SuspendLayout();
        tblUst.SuspendLayout();
        panelAlt.SuspendLayout();
        panelButonlar.SuspendLayout();
        SuspendLayout();
        //
        // menuStrip
        //
        menuStrip.Items.AddRange(new ToolStripItem[] { menuSohbet });
        menuStrip.Location = new Point(0, 0);
        menuStrip.Name = "menuStrip";
        menuStrip.Size = new Size(820, 24);
        menuStrip.TabIndex = 0;
        //
        // menuSohbet
        //
        menuSohbet.DropDownItems.AddRange(new ToolStripItem[] { menuKaydet, menuYukle, menuAyrac1, menuTemizle, menuAyrac2, menuCikis });
        menuSohbet.Name = "menuSohbet";
        menuSohbet.Text = "&Sohbet";
        //
        // menuKaydet
        //
        menuKaydet.Name = "menuKaydet";
        menuKaydet.ShortcutKeys = Keys.Control | Keys.S;
        menuKaydet.Text = "Geçmişi &Kaydet...";
        menuKaydet.Click += menuKaydet_Click;
        //
        // menuYukle
        //
        menuYukle.Name = "menuYukle";
        menuYukle.ShortcutKeys = Keys.Control | Keys.O;
        menuYukle.Text = "Geçmişi &Yükle...";
        menuYukle.Click += menuYukle_Click;
        //
        // menuAyrac1
        //
        menuAyrac1.Name = "menuAyrac1";
        //
        // menuTemizle
        //
        menuTemizle.Name = "menuTemizle";
        menuTemizle.Text = "Geçmişi &Temizle";
        menuTemizle.Click += btnTemizle_Click;
        //
        // menuAyrac2
        //
        menuAyrac2.Name = "menuAyrac2";
        //
        // menuCikis
        //
        menuCikis.Name = "menuCikis";
        menuCikis.Text = "Çı&kış";
        menuCikis.Click += menuCikis_Click;
        //
        // statusStrip
        //
        statusStrip.Items.AddRange(new ToolStripItem[] { lblDurum });
        statusStrip.Location = new Point(0, 618);
        statusStrip.Name = "statusStrip";
        statusStrip.Size = new Size(820, 22);
        statusStrip.TabIndex = 1;
        //
        // lblDurum
        //
        lblDurum.Name = "lblDurum";
        lblDurum.Text = "Hazır.";
        //
        // tblUst
        //
        tblUst.ColumnCount = 5;
        tblUst.ColumnStyles.Add(new ColumnStyle());
        tblUst.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
        tblUst.ColumnStyles.Add(new ColumnStyle());
        tblUst.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        tblUst.ColumnStyles.Add(new ColumnStyle());
        tblUst.Controls.Add(lblApiAnahtari, 0, 0);
        tblUst.Controls.Add(txtApiAnahtari, 1, 0);
        tblUst.Controls.Add(lblModel, 2, 0);
        tblUst.Controls.Add(cmbModel, 3, 0);
        tblUst.Controls.Add(btnYenile, 4, 0);
        tblUst.Controls.Add(lblSistem, 0, 1);
        tblUst.Controls.Add(txtSistem, 1, 1);
        tblUst.Dock = DockStyle.Top;
        tblUst.Location = new Point(0, 24);
        tblUst.Name = "tblUst";
        tblUst.Padding = new Padding(8, 8, 8, 4);
        tblUst.RowCount = 2;
        tblUst.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        tblUst.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        tblUst.Size = new Size(820, 76);
        tblUst.TabIndex = 2;
        //
        // lblApiAnahtari
        //
        lblApiAnahtari.Anchor = AnchorStyles.Left;
        lblApiAnahtari.AutoSize = true;
        lblApiAnahtari.Name = "lblApiAnahtari";
        lblApiAnahtari.Text = "API Anahtarı:";
        //
        // txtApiAnahtari
        //
        txtApiAnahtari.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        txtApiAnahtari.Name = "txtApiAnahtari";
        txtApiAnahtari.TabIndex = 0;
        txtApiAnahtari.UseSystemPasswordChar = true;
        //
        // lblModel
        //
        lblModel.Anchor = AnchorStyles.Left;
        lblModel.AutoSize = true;
        lblModel.Name = "lblModel";
        lblModel.Text = "Model:";
        //
        // cmbModel
        //
        cmbModel.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        cmbModel.DropDownStyle = ComboBoxStyle.DropDown;
        cmbModel.Name = "cmbModel";
        cmbModel.TabIndex = 1;
        //
        // btnYenile
        //
        btnYenile.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        btnYenile.AutoSize = true;
        btnYenile.Name = "btnYenile";
        btnYenile.TabIndex = 2;
        btnYenile.Text = "Modelleri Yenile";
        btnYenile.UseVisualStyleBackColor = true;
        btnYenile.Click += btnYenile_Click;
        //
        // lblSistem
        //
        lblSistem.Anchor = AnchorStyles.Left;
        lblSistem.AutoSize = true;
        lblSistem.Name = "lblSistem";
        lblSistem.Text = "Rol / Talimat:";
        //
        // txtSistem
        //
        txtSistem.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        tblUst.SetColumnSpan(txtSistem, 4);
        txtSistem.Name = "txtSistem";
        txtSistem.PlaceholderText = "Botun rolü (sistem talimatı), örn: Sen yardımsever bir ders asistanısın.";
        txtSistem.TabIndex = 3;
        //
        // panelAlt
        //
        panelAlt.Controls.Add(txtMesaj);
        panelAlt.Controls.Add(panelButonlar);
        panelAlt.Dock = DockStyle.Bottom;
        panelAlt.Location = new Point(0, 520);
        panelAlt.Name = "panelAlt";
        panelAlt.Padding = new Padding(8);
        panelAlt.Size = new Size(820, 98);
        panelAlt.TabIndex = 3;
        //
        // txtMesaj
        //
        txtMesaj.Dock = DockStyle.Fill;
        txtMesaj.Font = new Font("Segoe UI", 10F);
        txtMesaj.Multiline = true;
        txtMesaj.Name = "txtMesaj";
        txtMesaj.PlaceholderText = "Mesajınızı yazın...  (Enter: gönder, Shift+Enter: yeni satır, /temizle: geçmişi sil)";
        txtMesaj.ScrollBars = ScrollBars.Vertical;
        txtMesaj.TabIndex = 4;
        txtMesaj.KeyDown += txtMesaj_KeyDown;
        //
        // panelButonlar
        //
        panelButonlar.Controls.Add(btnTemizle);
        panelButonlar.Controls.Add(btnIptal);
        panelButonlar.Controls.Add(btnGonder);
        panelButonlar.Dock = DockStyle.Right;
        panelButonlar.Name = "panelButonlar";
        panelButonlar.Padding = new Padding(8, 0, 0, 0);
        panelButonlar.Size = new Size(120, 82);
        panelButonlar.TabIndex = 5;
        //
        // btnGonder
        //
        btnGonder.Dock = DockStyle.Top;
        btnGonder.Name = "btnGonder";
        btnGonder.Size = new Size(112, 30);
        btnGonder.TabIndex = 5;
        btnGonder.Text = "Gönder";
        btnGonder.UseVisualStyleBackColor = true;
        btnGonder.Click += btnGonder_Click;
        //
        // btnIptal
        //
        btnIptal.Dock = DockStyle.Top;
        btnIptal.Enabled = false;
        btnIptal.Name = "btnIptal";
        btnIptal.Size = new Size(112, 26);
        btnIptal.TabIndex = 6;
        btnIptal.Text = "İptal";
        btnIptal.UseVisualStyleBackColor = true;
        btnIptal.Click += btnIptal_Click;
        //
        // btnTemizle
        //
        btnTemizle.Dock = DockStyle.Top;
        btnTemizle.Name = "btnTemizle";
        btnTemizle.Size = new Size(112, 26);
        btnTemizle.TabIndex = 7;
        btnTemizle.Text = "Geçmişi Temizle";
        btnTemizle.UseVisualStyleBackColor = true;
        btnTemizle.Click += btnTemizle_Click;
        //
        // rtbSohbet
        //
        rtbSohbet.BackColor = SystemColors.Window;
        rtbSohbet.BorderStyle = BorderStyle.FixedSingle;
        rtbSohbet.Dock = DockStyle.Fill;
        rtbSohbet.Font = new Font("Segoe UI", 10.5F);
        rtbSohbet.Location = new Point(0, 100);
        rtbSohbet.Name = "rtbSohbet";
        rtbSohbet.ReadOnly = true;
        rtbSohbet.Size = new Size(820, 420);
        rtbSohbet.TabIndex = 8;
        rtbSohbet.TabStop = false;
        rtbSohbet.Text = "";
        //
        // MainForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(820, 640);
        Controls.Add(rtbSohbet);
        Controls.Add(panelAlt);
        Controls.Add(tblUst);
        Controls.Add(statusStrip);
        Controls.Add(menuStrip);
        MainMenuStrip = menuStrip;
        MinimumSize = new Size(620, 460);
        Name = "MainForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "YMH219 - Groq Sohbet Botu";
        FormClosing += MainForm_FormClosing;
        Shown += MainForm_Shown;
        menuStrip.ResumeLayout(false);
        menuStrip.PerformLayout();
        statusStrip.ResumeLayout(false);
        statusStrip.PerformLayout();
        tblUst.ResumeLayout(false);
        tblUst.PerformLayout();
        panelAlt.ResumeLayout(false);
        panelAlt.PerformLayout();
        panelButonlar.ResumeLayout(false);
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private MenuStrip menuStrip;
    private ToolStripMenuItem menuSohbet;
    private ToolStripMenuItem menuKaydet;
    private ToolStripMenuItem menuYukle;
    private ToolStripSeparator menuAyrac1;
    private ToolStripMenuItem menuTemizle;
    private ToolStripSeparator menuAyrac2;
    private ToolStripMenuItem menuCikis;
    private StatusStrip statusStrip;
    private ToolStripStatusLabel lblDurum;
    private TableLayoutPanel tblUst;
    private Label lblApiAnahtari;
    private TextBox txtApiAnahtari;
    private Label lblModel;
    private ComboBox cmbModel;
    private Button btnYenile;
    private Label lblSistem;
    private TextBox txtSistem;
    private Panel panelAlt;
    private TextBox txtMesaj;
    private Panel panelButonlar;
    private Button btnGonder;
    private Button btnIptal;
    private Button btnTemizle;
    private RichTextBox rtbSohbet;
}
