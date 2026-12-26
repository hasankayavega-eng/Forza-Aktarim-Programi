using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;
using Newtonsoft.Json;
using VeriVegaBaglanti;
using TrendyolProduct;

namespace ForzaServis
{
    public class OtomatikServisGorevi
    {
        public string Id { get; set; }
        public string GorevAdi { get; set; }
        public bool Aktif { get; set; }
        public string Yontem { get; set; } // "API" veya "SQL"
        public string VegaDb { get; set; }
        public string VegaDonem { get; set; }
        public string ForzaDb { get; set; }
        public string ForzaFirma { get; set; }
        public int DakikaPeriyot { get; set; }
        public string BaslangicTarihi { get; set; } // yyyy-MM-dd
        public bool FirmaBazli { get; set; }
        public bool HizliAktarim { get; set; }
        public List<string> Moduller { get; set; }
        public DateTime SonCalisma { get; set; }
        public string SonDurum { get; set; }

        public OtomatikServisGorevi()
        {
            Id = Guid.NewGuid().ToString("N");
            Aktif = true;
            Yontem = "API";
            DakikaPeriyot = 15;
            BaslangicTarihi = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            Moduller = new List<string>();
            SonCalisma = DateTime.MinValue;
            SonDurum = "Bekliyor";
        }
    }

    public partial class Form1
    {
        private TabPage tabOtomatikServis;
        private Button btnNavOtoServis;
        private Panel pnlOtoUst;
        private Label lblOtoBaslik;
        private CheckBox chkOtoServisAktif;
        private CheckBox chkOtoWindowsBaslangic;
        private CheckBox chkOtoTepsiyeKucult;
        private Button btnOtoServisBaslat;
        private Button btnOtoServisDurdur;
        private Button btnOtoGenelKaydet;
        private Label lblOtoServisDurum;

        private GroupBox grpOtoGorevForm;
        private TextBox txtOtoGorevAdi;
        private ComboBox cmbOtoYontem;
        private ComboBox cmbOtoVegaDb;
        private ComboBox cmbOtoVegaDonem;
        private Button btnOtoVegaDonemYukle;
        private ComboBox cmbOtoForzaDb;
        private ComboBox cmbOtoForzaFirma;
        private Button btnOtoForzaFirmaYukle;
        private NumericUpDown numOtoDakika;
        private DateTimePicker dtpOtoBaslangicTarih;
        private CheckBox chkOtoGorevAktif;
        private CheckBox chkOtoFirmaBazli;
        private CheckedListBox clbOtoModuller;
        private Label lblOtoModulBaslik;
        private Button btnOtoModulTumu;
        private Button btnOtoModulTemizle;
        private Button btnOtoAnaEkrandanAl;
        private Button btnOtoGorevDuzenle;
        private Button btnOtoGorevEkleGuncelle;
        private Button btnOtoGorevYeni;
        private Button btnOtoGorevSil;
        private Button btnOtoSeciliSimdiCalistir;
        private Button btnOtoTumunuCalistir;

        private DataGridView dgvOtoGorevler;
        private ListBox lstOtoServisLog;

        private Timer tmrOtomatikServis;
        private ContextMenuStrip cmsTrayMenu;
        private OtomatikServisGorevi _aktifOtoGorev = null;
        private readonly HashSet<string> _servisLogTabloHazirDb = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private List<OtomatikServisGorevi> _otoGorevler = new List<OtomatikServisGorevi>();
        private string _duzenlenenGorevId = "";
        private bool _otomatikServisCalisiyor = false;
        private bool _otomatikAktarimModu = false;
        private bool _aktarimDevamEdiyor = false;
        private int _otoBasariliTur = 0;
        private int _otoHataliTur = 0;

        private const string WindowsRunRegistryKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string WindowsRunValueName = "ForzaAktarimServisi";

        private string OtoGorevDosyaYolu
        {
            get { return Path.Combine(Application.StartupPath, "OtomatikServisGorevleri.json"); }
        }

        private void InitializeOtomatikServisArayuzu()
        {
            try
            {
                if (tabOtomatikServis != null || tabControl1 == null) return;

                // 1. Sol menude 'Otomatik Servis' butonu olustur (btnNavApi altina yerlestir)
                if (panelSidebar != null && btnNavOtoServis == null)
                {
                    btnNavOtoServis = new Button();
                    btnNavOtoServis.BackColor = Color.White;
                    btnNavOtoServis.Cursor = Cursors.Hand;
                    btnNavOtoServis.FlatAppearance.BorderSize = 0;
                    btnNavOtoServis.FlatStyle = FlatStyle.Flat;
                    btnNavOtoServis.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                    btnNavOtoServis.ForeColor = Color.FromArgb(71, 85, 105);
                    btnNavOtoServis.Location = new Point(10, 348);
                    btnNavOtoServis.Name = "btnNavOtoServis";
                    btnNavOtoServis.Size = new Size(195, 36);
                    btnNavOtoServis.Text = "  🤖  Otomatik Servis";
                    btnNavOtoServis.TextAlign = ContentAlignment.MiddleLeft;
                    btnNavOtoServis.UseVisualStyleBackColor = false;
                    btnNavOtoServis.Click += btnNavOtoServis_Click;
                    panelSidebar.Controls.Add(btnNavOtoServis);

                    // Alttaki yapilandirma butonlarini hafifce asagi kaydir
                    if (lblNavSection2 != null) lblNavSection2.Location = new Point(14, 388);
                    if (btnNavAyarlar != null) { btnNavAyarlar.Location = new Point(10, 404); btnNavAyarlar.Size = new Size(195, 34); }
                    if (btnNavSql != null) { btnNavSql.Location = new Point(10, 440); btnNavSql.Size = new Size(195, 34); }
                    if (btnNavKilavuz != null) { btnNavKilavuz.Location = new Point(10, 476); btnNavKilavuz.Size = new Size(195, 34); }
                    if (btnNavSurumGecmisi != null) { btnNavSurumGecmisi.Location = new Point(10, 512); btnNavSurumGecmisi.Size = new Size(195, 34); }
                    if (btnNavRedis != null) { btnNavRedis.Location = new Point(10, 550); btnNavRedis.Size = new Size(195, 34); }
                    if (btnNavKapat != null) { btnNavKapat.Location = new Point(10, 588); btnNavKapat.Size = new Size(195, 34); }
                }

                // 2. Yeni Sekme (tabOtomatikServis)
                tabOtomatikServis = new TabPage();
                tabOtomatikServis.Name = "tabOtomatikServis";
                tabOtomatikServis.Text = "Otomatik Servis";
                tabOtomatikServis.BackColor = Color.FromArgb(248, 250, 252);
                tabOtomatikServis.AutoScroll = true;
                tabOtomatikServis.Padding = new Padding(12);

                // Ust Servis Kontrol Bari
                pnlOtoUst = new Panel();
                pnlOtoUst.Size = new Size(940, 96);
                pnlOtoUst.Dock = DockStyle.Top;
                pnlOtoUst.BackColor = Color.White;
                pnlOtoUst.BorderStyle = BorderStyle.FixedSingle;

                lblOtoBaslik = new Label();
                lblOtoBaslik.AutoSize = true;
                lblOtoBaslik.Font = new Font("Segoe UI Semibold", 11F, FontStyle.Bold);
                lblOtoBaslik.ForeColor = Color.FromArgb(30, 41, 59);
                lblOtoBaslik.Location = new Point(14, 10);
                lblOtoBaslik.Text = "🤖 Forza Çoklu Firma Otomatik Aktarım Servisi (Zamanlayıcı)";

                lblOtoServisDurum = new Label();
                lblOtoServisDurum.AutoSize = true;
                lblOtoServisDurum.Font = new Font("Segoe UI Semibold", 8.75F, FontStyle.Bold);
                lblOtoServisDurum.ForeColor = Color.FromArgb(100, 116, 139);
                lblOtoServisDurum.Location = new Point(16, 36);
                lblOtoServisDurum.Text = "Durum: ⚪ Servis Durduruldu  |  Kayıtlı Görev: 0";

                chkOtoServisAktif = new CheckBox() { Visible = false };
                chkOtoWindowsBaslangic = new CheckBox() { Visible = false };
                chkOtoTepsiyeKucult = new CheckBox() { Visible = false };

                Label lblWinServisBilgi = new Label();
                lblWinServisBilgi.AutoSize = true;
                lblWinServisBilgi.Font = new Font("Segoe UI", 8.25F, FontStyle.Italic);
                lblWinServisBilgi.ForeColor = Color.FromArgb(71, 85, 105);
                lblWinServisBilgi.Location = new Point(16, 64);
                lblWinServisBilgi.Text = "ℹ️ Windows Hizmeti (ForzaAktarimService) olarak 7/24 bağımsız çalışır — program kapalı olsa bile görevler otomatik yürütülür.";
                pnlOtoUst.Controls.Add(lblWinServisBilgi);

                btnOtoServisBaslat = new Button();
                btnOtoServisBaslat.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnOtoServisBaslat.BackColor = Color.FromArgb(16, 185, 129);
                btnOtoServisBaslat.ForeColor = Color.White;
                btnOtoServisBaslat.FlatStyle = FlatStyle.Flat;
                btnOtoServisBaslat.FlatAppearance.BorderSize = 0;
                btnOtoServisBaslat.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
                btnOtoServisBaslat.Cursor = Cursors.Hand;
                btnOtoServisBaslat.Size = new Size(124, 34);
                btnOtoServisBaslat.Location = new Point(668, 12);
                btnOtoServisBaslat.Text = "▶ Servisi Başlat";
                btnOtoServisBaslat.Click += delegate { WindowsServisiKurVeBaslat(); };

                btnOtoServisDurdur = new Button();
                btnOtoServisDurdur.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnOtoServisDurdur.BackColor = Color.FromArgb(220, 38, 38);
                btnOtoServisDurdur.ForeColor = Color.White;
                btnOtoServisDurdur.FlatStyle = FlatStyle.Flat;
                btnOtoServisDurdur.FlatAppearance.BorderSize = 0;
                btnOtoServisDurdur.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
                btnOtoServisDurdur.Cursor = Cursors.Hand;
                btnOtoServisDurdur.Size = new Size(128, 34);
                btnOtoServisDurdur.Location = new Point(798, 12);
                btnOtoServisDurdur.Text = "⏹️ Servisi Bitir";
                btnOtoServisDurdur.Enabled = true;
                btnOtoServisDurdur.Click += delegate { WindowsServisiDurdur(); };

                btnOtoGenelKaydet = new Button();
                btnOtoGenelKaydet.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnOtoGenelKaydet.BackColor = Color.FromArgb(59, 130, 246);
                btnOtoGenelKaydet.ForeColor = Color.White;
                btnOtoGenelKaydet.FlatStyle = FlatStyle.Flat;
                btnOtoGenelKaydet.FlatAppearance.BorderSize = 0;
                btnOtoGenelKaydet.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
                btnOtoGenelKaydet.Cursor = Cursors.Hand;
                btnOtoGenelKaydet.Size = new Size(258, 30);
                btnOtoGenelKaydet.Location = new Point(668, 54);
                btnOtoGenelKaydet.Text = "💾 Servis Ayarlarını Kaydet";
                btnOtoGenelKaydet.Click += delegate { OtoGenelAyarlariKaydet(true); };

                pnlOtoUst.Controls.Add(lblOtoBaslik);
                pnlOtoUst.Controls.Add(lblOtoServisDurum);
                pnlOtoUst.Controls.Add(chkOtoServisAktif);
                pnlOtoUst.Controls.Add(chkOtoWindowsBaslangic);
                pnlOtoUst.Controls.Add(chkOtoTepsiyeKucult);
                pnlOtoUst.Controls.Add(btnOtoServisBaslat);
                pnlOtoUst.Controls.Add(btnOtoServisDurdur);
                pnlOtoUst.Controls.Add(btnOtoGenelKaydet);

                // Görev Ekleme / Düzenleme Kartı
                grpOtoGorevForm = new GroupBox();
                grpOtoGorevForm.BackColor = Color.White;
                grpOtoGorevForm.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                grpOtoGorevForm.ForeColor = Color.FromArgb(30, 41, 59);
                grpOtoGorevForm.Location = new Point(12, 114);
                grpOtoGorevForm.Size = new Size(928, 248);
                grpOtoGorevForm.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                grpOtoGorevForm.Text = "➕ Yeni Firma / Aktarım Görevi Tanımla veya Düzenle";

                int y1 = 26, y2 = 58, y3 = 90, y4 = 122, y5 = 154, y6 = 186;

                EkleOtoEtiket(grpOtoGorevForm, "Görev Adı:", 14, y1 + 3);
                txtOtoGorevAdi = new TextBox { Location = new Point(118, y1), Size = new Size(220, 23), Font = new Font("Segoe UI", 8.5F) };

                EkleOtoEtiket(grpOtoGorevForm, "Aktarım Yöntemi:", 352, y1 + 3);
                cmbOtoYontem = new ComboBox { Location = new Point(458, y1), Size = new Size(140, 23), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) };
                cmbOtoYontem.Items.AddRange(new object[] { "Web Servis (API)", "Doğrudan SQL" });
                cmbOtoYontem.SelectedIndex = 0;
                cmbOtoYontem.SelectedIndexChanged += delegate
                {
                    bool apiMi = cmbOtoYontem.SelectedIndex == 0;
                    if (cmbOtoForzaDb != null) cmbOtoForzaDb.Enabled = !apiMi;
                };

                EkleOtoEtiket(grpOtoGorevForm, "Kaynak Vega DB:", 14, y2 + 3);
                cmbOtoVegaDb = new ComboBox { Location = new Point(118, y2), Size = new Size(220, 23), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.5F) };
                cmbOtoVegaDb.SelectedIndexChanged += delegate { OtoVegaDonemleriniYukle(); };

                EkleOtoEtiket(grpOtoGorevForm, "Vega Dönem:", 352, y2 + 3);
                cmbOtoVegaDonem = new ComboBox { Location = new Point(458, y2), Size = new Size(140, 23), DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 8.5F) };

                btnOtoVegaDonemYukle = new Button
                {
                    Location = new Point(602, y2 - 1),
                    Size = new Size(34, 24),
                    Text = "↻",
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(241, 245, 249),
                    Cursor = Cursors.Hand
                };
                btnOtoVegaDonemYukle.Click += delegate { OtoVegaDonemleriniYukle(); };

                EkleOtoEtiket(grpOtoGorevForm, "Hedef Forza DB:", 14, y3 + 3);
                cmbOtoForzaDb = new ComboBox { Location = new Point(118, y3), Size = new Size(220, 23), DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 8.5F), Enabled = false };

                EkleOtoEtiket(grpOtoGorevForm, "Hedef Forza Firma:", 352, y3 + 3);
                cmbOtoForzaFirma = new ComboBox { Location = new Point(458, y3), Size = new Size(140, 23), DropDownStyle = ComboBoxStyle.DropDown, Font = new Font("Segoe UI", 8.5F) };

                btnOtoForzaFirmaYukle = new Button
                {
                    Location = new Point(602, y3 - 1),
                    Size = new Size(34, 24),
                    Text = "↻",
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(241, 245, 249),
                    Cursor = Cursors.Hand
                };
                btnOtoForzaFirmaYukle.Click += delegate { OtoForzaFirmalariniYukle(); };

                EkleOtoEtiket(grpOtoGorevForm, "Periyot (Dakika):", 14, y4 + 3);
                numOtoDakika = new NumericUpDown { Location = new Point(118, y4), Size = new Size(80, 23), Minimum = 1, Maximum = 1440, Value = 15, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };

                EkleOtoEtiket(grpOtoGorevForm, "Başlangıç Tarihi (>=):", 214, y4 + 3);
                dtpOtoBaslangicTarih = new DateTimePicker { Location = new Point(342, y4), Size = new Size(116, 23), Format = DateTimePickerFormat.Short, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Value = DateTime.Today };

                chkOtoGorevAktif = new CheckBox { Location = new Point(470, y4 + 2), AutoSize = true, Text = "Görev Aktif", Checked = true, Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold), ForeColor = Color.FromArgb(22, 101, 52) };
                chkOtoFirmaBazli = new CheckBox { Location = new Point(558, y4 + 2), AutoSize = true, Text = "Firma Bazlı", Checked = false, Font = new Font("Segoe UI", 8.25F) };

                // Sağ tarafta Modül Seçim Listesi (Tümünü Seç / Temizle + Canlı Sayaç)
                lblOtoModulBaslik = new Label();
                lblOtoModulBaslik.AutoSize = true;
                lblOtoModulBaslik.Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold);
                lblOtoModulBaslik.ForeColor = Color.FromArgb(79, 70, 229);
                lblOtoModulBaslik.Location = new Point(648, 18);
                lblOtoModulBaslik.Text = "Modüller (0 seçili):";
                grpOtoGorevForm.Controls.Add(lblOtoModulBaslik);

                btnOtoModulTumu = new Button
                {
                    Location = new Point(792, 14),
                    Size = new Size(58, 22),
                    Text = "✓ Tümü",
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(238, 242, 255),
                    ForeColor = Color.FromArgb(79, 70, 229),
                    Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnOtoModulTumu.Click += delegate
                {
                    bool apiMi = (cmbOtoYontem.SelectedIndex == 0);
                    for (int m = 0; m < clbOtoModuller.Items.Count; m++)
                        clbOtoModuller.SetItemChecked(m, !apiMi || ApiModuluAktifMi(clbOtoModuller.Items[m].ToString()));
                    GuncelleOtoModulSayaci();
                };

                btnOtoModulTemizle = new Button
                {
                    Location = new Point(854, 14),
                    Size = new Size(60, 22),
                    Text = "✗ Temizle",
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(241, 245, 249),
                    ForeColor = Color.FromArgb(71, 85, 105),
                    Font = new Font("Segoe UI", 7.5F),
                    Cursor = Cursors.Hand
                };
                btnOtoModulTemizle.Click += delegate
                {
                    for (int m = 0; m < clbOtoModuller.Items.Count; m++) clbOtoModuller.SetItemChecked(m, false);
                    GuncelleOtoModulSayaci();
                };

                clbOtoModuller = new CheckedListBox();
                clbOtoModuller.Location = new Point(648, 40);
                clbOtoModuller.Size = new Size(266, 196);
                clbOtoModuller.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                clbOtoModuller.CheckOnClick = true;
                clbOtoModuller.Font = new Font("Segoe UI", 8.25F);
                clbOtoModuller.MultiColumn = true;
                clbOtoModuller.ColumnWidth = 126;
                for (int m = 0; m < _tumSqlModulleri.Length; m++)
                    clbOtoModuller.Items.Add(_tumSqlModulleri[m], false);
                clbOtoModuller.SelectedIndexChanged += delegate { GuncelleOtoModulSayaci(); };
                clbOtoModuller.MouseUp += delegate { GuncelleOtoModulSayaci(); };

                // Form Butonları
                btnOtoAnaEkrandanAl = OtoButonOlustur("📥 Ana Ekrandan Al", 14, y5 + 4, 134, Color.FromArgb(241, 245, 249), Color.FromArgb(30, 41, 59));
                btnOtoAnaEkrandanAl.Click += delegate { OtoFormuAnaEkrandanDoldur(); };

                btnOtoGorevEkleGuncelle = OtoButonOlustur("💾 Görevi Kaydet", 154, y5 + 4, 132, Color.FromArgb(16, 185, 129), Color.White);
                btnOtoGorevEkleGuncelle.Click += btnOtoGorevEkleGuncelle_Click;

                btnOtoGorevDuzenle = OtoButonOlustur("✏️ Görev Düzenle", 292, y5 + 4, 122, Color.FromArgb(254, 243, 199), Color.FromArgb(180, 83, 9));
                btnOtoGorevDuzenle.Click += delegate { SeciliGoreviDuzenlemeyeAl(); };

                btnOtoGorevYeni = OtoButonOlustur("🆕 Yeni", 420, y5 + 4, 72, Color.FromArgb(241, 245, 249), Color.FromArgb(30, 41, 59));
                btnOtoGorevYeni.Click += delegate { OtoFormuTemizle(); };

                btnOtoGorevSil = OtoButonOlustur("🗑️ Sil", 498, y5 + 4, 68, Color.FromArgb(254, 226, 226), Color.FromArgb(185, 28, 28));
                btnOtoGorevSil.Click += btnOtoGorevSil_Click;

                btnOtoSeciliSimdiCalistir = OtoButonOlustur("⚡ Seçili Görevi Şimdi Çalıştır", 14, y6 + 14, 210, Color.FromArgb(79, 70, 229), Color.White);
                btnOtoSeciliSimdiCalistir.Click += btnOtoSeciliSimdiCalistir_Click;

                btnOtoTumunuCalistir = OtoButonOlustur("🚀 Tüm Aktif Görevleri Şimdi Çalıştır", 232, y6 + 14, 232, Color.FromArgb(30, 64, 175), Color.White);
                btnOtoTumunuCalistir.Click += delegate { TumAktifGorevleriCalistir(true); };

                grpOtoGorevForm.Controls.AddRange(new Control[] {
                    txtOtoGorevAdi, cmbOtoYontem, cmbOtoVegaDb, cmbOtoVegaDonem, btnOtoVegaDonemYukle,
                    cmbOtoForzaDb, cmbOtoForzaFirma, btnOtoForzaFirmaYukle,
                    numOtoDakika, dtpOtoBaslangicTarih, chkOtoGorevAktif, chkOtoFirmaBazli,
                    btnOtoModulTumu, btnOtoModulTemizle, clbOtoModuller,
                    btnOtoAnaEkrandanAl, btnOtoGorevEkleGuncelle, btnOtoGorevDuzenle, btnOtoGorevYeni,
                    btnOtoGorevSil, btnOtoSeciliSimdiCalistir, btnOtoTumunuCalistir
                });

                // Kayıtlı Görevler Tablosu (DataGridView)
                dgvOtoGorevler = new DataGridView();
                dgvOtoGorevler.Location = new Point(12, 370);
                dgvOtoGorevler.Size = new Size(928, 150);
                dgvOtoGorevler.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                dgvOtoGorevler.AllowUserToAddRows = false;
                dgvOtoGorevler.AllowUserToDeleteRows = false;
                dgvOtoGorevler.ReadOnly = true;
                dgvOtoGorevler.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                dgvOtoGorevler.MultiSelect = false;
                dgvOtoGorevler.RowHeadersVisible = false;
                dgvOtoGorevler.BackgroundColor = Color.White;
                dgvOtoGorevler.Font = new Font("Segoe UI", 8.25F);
                dgvOtoGorevler.Columns.Add("colOtoAktif", "Aktif");
                dgvOtoGorevler.Columns.Add("colOtoAd", "Görev Adı");
                dgvOtoGorevler.Columns.Add("colOtoYontem", "Yöntem");
                dgvOtoGorevler.Columns.Add("colOtoKaynak", "Kaynak Vega DB / Dönem");
                dgvOtoGorevler.Columns.Add("colOtoHedef", "Hedef Forza Firma");
                dgvOtoGorevler.Columns.Add("colOtoPeriyot", "Periyot");
                dgvOtoGorevler.Columns.Add("colOtoTarih", "Başlangıç >=");
                dgvOtoGorevler.Columns.Add("colOtoModul", "Seçili Modüller");
                dgvOtoGorevler.Columns.Add("colOtoSon", "Son Çalışma / Durum");
                dgvOtoGorevler.Columns[0].Width = 42;
                dgvOtoGorevler.Columns[1].Width = 104;
                dgvOtoGorevler.Columns[2].Width = 50;
                dgvOtoGorevler.Columns[3].Width = 155;
                dgvOtoGorevler.Columns[4].Width = 120;
                dgvOtoGorevler.Columns[5].Width = 52;
                dgvOtoGorevler.Columns[6].Width = 78;
                dgvOtoGorevler.Columns[7].Width = 185;
                dgvOtoGorevler.Columns[8].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                dgvOtoGorevler.SelectionChanged += dgvOtoGorevler_SelectionChanged;
                dgvOtoGorevler.CellDoubleClick += delegate { SeciliGoreviDuzenlemeyeAl(); };

                // Canlı Servis Logu Başlık & Araç Çubuğu
                Panel pnlOtoLogBar = new Panel();
                pnlOtoLogBar.Location = new Point(12, 526);
                pnlOtoLogBar.Size = new Size(928, 28);
                pnlOtoLogBar.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                pnlOtoLogBar.BackColor = Color.Transparent;

                Label lblOtoLogBaslik = new Label();
                lblOtoLogBaslik.AutoSize = true;
                lblOtoLogBaslik.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
                lblOtoLogBaslik.ForeColor = Color.FromArgb(30, 41, 59);
                lblOtoLogBaslik.Location = new Point(0, 6);
                lblOtoLogBaslik.Text = "📋 Servis Aktarım & Hata Logları (Canlı — Günlük Dosyaya Kaydedilir):";
                pnlOtoLogBar.Controls.Add(lblOtoLogBaslik);

                Button btnOtoLogDosya = new Button();
                btnOtoLogDosya.Text = "📊 SQL Loglarını Gör";
                btnOtoLogDosya.Size = new Size(134, 24);
                btnOtoLogDosya.Location = new Point(484, 2);
                btnOtoLogDosya.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnOtoLogDosya.FlatStyle = FlatStyle.Flat;
                btnOtoLogDosya.BackColor = Color.FromArgb(37, 99, 235);
                btnOtoLogDosya.ForeColor = Color.White;
                btnOtoLogDosya.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
                btnOtoLogDosya.Cursor = Cursors.Hand;
                btnOtoLogDosya.Click += delegate { SqlServisLoglariGoster(); };
                pnlOtoLogBar.Controls.Add(btnOtoLogDosya);

                Button btnOtoLogKlasor = new Button();
                btnOtoLogKlasor.Text = "📂 Log Klasörü";
                btnOtoLogKlasor.Size = new Size(106, 24);
                btnOtoLogKlasor.Location = new Point(624, 2);
                btnOtoLogKlasor.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnOtoLogKlasor.FlatStyle = FlatStyle.Flat;
                btnOtoLogKlasor.BackColor = Color.FromArgb(241, 245, 249);
                btnOtoLogKlasor.ForeColor = Color.FromArgb(30, 41, 59);
                btnOtoLogKlasor.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
                btnOtoLogKlasor.Cursor = Cursors.Hand;
                btnOtoLogKlasor.Click += delegate
                {
                    try
                    {
                        string klasor = Path.Combine(Application.StartupPath, "Loglar", "ServisLoglari");
                        if (!Directory.Exists(klasor)) Directory.CreateDirectory(klasor);
                        System.Diagnostics.Process.Start("explorer.exe", klasor);
                    }
                    catch { }
                };
                pnlOtoLogBar.Controls.Add(btnOtoLogKlasor);

                Button btnOtoLogKopyala = new Button();
                btnOtoLogKopyala.Text = "📋 Kopyala";
                btnOtoLogKopyala.Size = new Size(92, 24);
                btnOtoLogKopyala.Location = new Point(736, 2);
                btnOtoLogKopyala.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnOtoLogKopyala.FlatStyle = FlatStyle.Flat;
                btnOtoLogKopyala.BackColor = Color.FromArgb(241, 245, 249);
                btnOtoLogKopyala.ForeColor = Color.FromArgb(30, 41, 59);
                btnOtoLogKopyala.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
                btnOtoLogKopyala.Cursor = Cursors.Hand;
                btnOtoLogKopyala.Click += delegate
                {
                    try
                    {
                        if (lstOtoServisLog != null && lstOtoServisLog.Items.Count > 0)
                        {
                            StringBuilder sb = new StringBuilder();
                            foreach (object item in lstOtoServisLog.Items) sb.AppendLine(item.ToString());
                            Clipboard.SetText(sb.ToString());
                        }
                    }
                    catch { }
                };
                pnlOtoLogBar.Controls.Add(btnOtoLogKopyala);

                Button btnOtoLogTemizle = new Button();
                btnOtoLogTemizle.Text = "🗑️ Temizle";
                btnOtoLogTemizle.Size = new Size(92, 24);
                btnOtoLogTemizle.Location = new Point(834, 2);
                btnOtoLogTemizle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnOtoLogTemizle.FlatStyle = FlatStyle.Flat;
                btnOtoLogTemizle.BackColor = Color.FromArgb(254, 226, 226);
                btnOtoLogTemizle.ForeColor = Color.FromArgb(185, 28, 28);
                btnOtoLogTemizle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
                btnOtoLogTemizle.Cursor = Cursors.Hand;
                btnOtoLogTemizle.Click += delegate { if (lstOtoServisLog != null) lstOtoServisLog.Items.Clear(); };
                pnlOtoLogBar.Controls.Add(btnOtoLogTemizle);

                // Canlı Servis Logu
                lstOtoServisLog = new ListBox();
                lstOtoServisLog.Location = new Point(12, 556);
                lstOtoServisLog.Size = new Size(928, 138);
                lstOtoServisLog.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                lstOtoServisLog.Font = new Font("Consolas", 8.5F);
                lstOtoServisLog.BackColor = Color.FromArgb(15, 23, 42);
                lstOtoServisLog.ForeColor = Color.FromArgb(226, 232, 240);
                lstOtoServisLog.HorizontalScrollbar = true;

                tabOtomatikServis.Controls.Add(pnlOtoLogBar);
                tabOtomatikServis.Controls.Add(lstOtoServisLog);
                tabOtomatikServis.Controls.Add(dgvOtoGorevler);
                tabOtomatikServis.Controls.Add(grpOtoGorevForm);
                tabOtomatikServis.Controls.Add(pnlOtoUst);

                tabControl1.Controls.Add(tabOtomatikServis);

                tmrOtomatikServis = new Timer();
                tmrOtomatikServis.Interval = 1000;
                tmrOtomatikServis.Tick += tmrOtomatikServis_Tick;

                TrayMenuKur();
                this.Resize += Form1_ResizeTray;
            }
            catch { }
        }

        private void EkleOtoEtiket(Control parent, string metin, int x, int y)
        {
            Label lbl = new Label();
            lbl.AutoSize = true;
            lbl.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular);
            lbl.ForeColor = Color.FromArgb(71, 85, 105);
            lbl.Location = new Point(x, y);
            lbl.Text = metin;
            parent.Controls.Add(lbl);
        }

        private Button OtoButonOlustur(string metin, int x, int y, int genislik, Color arka, Color yazi)
        {
            Button btn = new Button();
            btn.Location = new Point(x, y);
            btn.Size = new Size(genislik, 30);
            btn.BackColor = arka;
            btn.ForeColor = yazi;
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btn.FlatAppearance.BorderSize = arka == Color.FromArgb(241, 245, 249) ? 1 : 0;
            btn.Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
            btn.Text = metin;
            return btn;
        }

        private void btnNavOtoServis_Click(object sender, EventArgs e)
        {
            try
            {
                InitializeOtomatikServisArayuzu();
                OtoDbListeleriniSenkronla();
                tabControl1.SelectedTab = tabOtomatikServis;
                if (lblHeaderBreadcrumb != null)
                    lblHeaderBreadcrumb.Text = "🏠 Ana Sayfa  ›  🤖 Otomatik Aktarım Servisi (Çoklu Firma)";
                HighlightNavButton(btnNavOtoServis);
                if (btnNavOtoServis != null)
                {
                    btnNavOtoServis.BackColor = Color.FromArgb(238, 242, 255);
                    btnNavOtoServis.ForeColor = Color.FromArgb(79, 70, 229);
                    btnNavOtoServis.Font = new Font("Segoe UI Semibold", 9.25F, FontStyle.Bold);
                }
            }
            catch { }
        }

        private void OtoDbListeleriniSenkronla()
        {
            try
            {
                if (cmbOtoVegaDb != null && comboBox2 != null && comboBox2.Items.Count > 0)
                {
                    string eskiV = cmbOtoVegaDb.Text;
                    cmbOtoVegaDb.Items.Clear();
                    for (int i = 0; i < comboBox2.Items.Count; i++)
                    {
                        string dbAd = (comboBox2.GetItemText(comboBox2.Items[i]) ?? "").Trim();
                        if (dbAd.Length > 0 && !cmbOtoVegaDb.Items.Contains(dbAd)) cmbOtoVegaDb.Items.Add(dbAd);
                    }
                    string secV = !string.IsNullOrEmpty(eskiV) && cmbOtoVegaDb.Items.Contains(eskiV) ? eskiV : (comboBox2.Text ?? "").Trim();
                    if (!string.IsNullOrEmpty(secV) && cmbOtoVegaDb.Items.Contains(secV))
                        cmbOtoVegaDb.SelectedItem = secV;
                    else if (cmbOtoVegaDb.Items.Count > 0)
                        cmbOtoVegaDb.SelectedIndex = 0;
                    OtoVegaDonemleriniYukle();
                }
                if (cmbOtoForzaDb != null && comboBox1 != null && comboBox1.Items.Count > 0)
                {
                    string eskiF = cmbOtoForzaDb.Text;
                    cmbOtoForzaDb.Items.Clear();
                    for (int i = 0; i < comboBox1.Items.Count; i++)
                    {
                        string dbAd = (comboBox1.GetItemText(comboBox1.Items[i]) ?? "").Trim();
                        if (dbAd.Length > 0 && !cmbOtoForzaDb.Items.Contains(dbAd)) cmbOtoForzaDb.Items.Add(dbAd);
                    }
                    string secF = !string.IsNullOrEmpty(eskiF) && cmbOtoForzaDb.Items.Contains(eskiF) ? eskiF : (comboBox1.Text ?? "").Trim();
                    if (!string.IsNullOrEmpty(secF) && cmbOtoForzaDb.Items.Contains(secF))
                        cmbOtoForzaDb.SelectedItem = secF;
                    else if (cmbOtoForzaDb.Items.Count > 0)
                        cmbOtoForzaDb.SelectedIndex = 0;
                }
                if (cmbOtoForzaFirma != null && comboBox5 != null && cmbOtoForzaFirma.Items.Count == 0 && comboBox5.Items.Count > 0)
                {
                    for (int i = 0; i < comboBox5.Items.Count; i++)
                    {
                        string fAd = (comboBox5.GetItemText(comboBox5.Items[i]) ?? "").Trim();
                        if (fAd.Length > 0 && !cmbOtoForzaFirma.Items.Contains(fAd)) cmbOtoForzaFirma.Items.Add(fAd);
                    }
                    if (!string.IsNullOrEmpty(comboBox5.Text) && cmbOtoForzaFirma.Items.Contains(comboBox5.Text))
                        cmbOtoForzaFirma.SelectedItem = comboBox5.Text;
                }
            }
            catch { }
        }

        private void OtoVegaDonemleriniYukle()
        {
            try
            {
                if (cmbOtoVegaDb == null || string.IsNullOrWhiteSpace(cmbOtoVegaDb.Text)) return;
                string vDb = cmbOtoVegaDb.Text.Trim();
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur("SELECT F.KOD + '|' + CAST(D.DONEM AS NVARCHAR(20)) AS DONEM_AD FROM [" + vDb + "]..TBLFIRMA F INNER JOIN [" + vDb + "]..TBLDONEM D ON D.FIND = F.IND ORDER BY F.KOD, D.DONEM DESC");
                string eski = cmbOtoVegaDonem.Text;
                cmbOtoVegaDonem.Items.Clear();
                if (dt != null)
                {
                    foreach (DataRow r in dt.Rows)
                    {
                        string val = r["DONEM_AD"] != null ? r["DONEM_AD"].ToString() : "";
                        if (!string.IsNullOrEmpty(val)) cmbOtoVegaDonem.Items.Add(val);
                    }
                }
                if (!string.IsNullOrEmpty(eski) && cmbOtoVegaDonem.Items.Contains(eski))
                    cmbOtoVegaDonem.SelectedItem = eski;
                else if (cmbOtoVegaDonem.Items.Count > 0)
                    cmbOtoVegaDonem.SelectedIndex = 0;
            }
            catch { }
        }

        private void OtoForzaFirmalariniYukle()
        {
            try
            {
                bool apiMi = (cmbOtoYontem != null && cmbOtoYontem.SelectedIndex == 0);
                string eski = cmbOtoForzaFirma.Text;
                cmbOtoForzaFirma.Items.Clear();

                if (apiMi)
                {
                    if (!ForzaApiClient.Instance.IsAuthenticated)
                        CalistirApiGorevi(() => ForzaApiClient.Instance.Login(txtApiUrl.Text, txtApiUser.Text, txtApiPass.Text));
                    string url = "/api/Businesses/getlist?pageNumber=1&viewCount=500&filterParameters=" + Uri.EscapeDataString("{\"andOp\":[],\"orOp\":[]}") + "&orderParameters=[]&search=";
                    var yanit = CalistirApiGorevi(() => ForzaApiClient.Instance.Get(url));
                    if (yanit.Success && !string.IsNullOrWhiteSpace(yanit.ResponseBody))
                    {
                        var kok = Newtonsoft.Json.Linq.JToken.Parse(yanit.ResponseBody);
                        var liste = (kok.Type == Newtonsoft.Json.Linq.JTokenType.Object) ? ((Newtonsoft.Json.Linq.JObject)kok)["businesses"] as Newtonsoft.Json.Linq.JArray : kok as Newtonsoft.Json.Linq.JArray;
                        if (liste != null)
                        {
                            foreach (var b in liste)
                            {
                                string kod = (string)b["code"];
                                if (string.IsNullOrEmpty(kod)) kod = (string)b["name"];
                                if (!string.IsNullOrEmpty(kod)) cmbOtoForzaFirma.Items.Add(kod);
                            }
                        }
                    }
                }
                else if (!string.IsNullOrWhiteSpace(cmbOtoForzaDb.Text))
                {
                    DataTable dt = SqlIslemleri.VerileriTabloyaDoldur("SELECT Code FROM [" + cmbOtoForzaDb.Text.Trim() + "]..Businesses WHERE Status = 1 ORDER BY Code");
                    if (dt != null)
                        foreach (DataRow r in dt.Rows)
                            if (r["Code"] != null) cmbOtoForzaFirma.Items.Add(r["Code"].ToString());
                }

                if (!string.IsNullOrEmpty(eski) && cmbOtoForzaFirma.Items.Contains(eski))
                    cmbOtoForzaFirma.SelectedItem = eski;
                else if (cmbOtoForzaFirma.Items.Count > 0)
                    cmbOtoForzaFirma.SelectedIndex = 0;
            }
            catch { }
        }

        private void OtoFormuAnaEkrandanDoldur()
        {
            OtoDbListeleriniSenkronla();
            bool apiMi = (rbAktarimServis != null && rbAktarimServis.Checked);
            cmbOtoYontem.SelectedIndex = apiMi ? 0 : 1;
            if (comboBox2 != null && !string.IsNullOrWhiteSpace(comboBox2.Text))
            {
                if (!cmbOtoVegaDb.Items.Contains(comboBox2.Text)) cmbOtoVegaDb.Items.Add(comboBox2.Text);
                cmbOtoVegaDb.SelectedItem = comboBox2.Text;
            }
            if (comboBox3 != null) cmbOtoVegaDonem.Text = comboBox3.Text;
            if (comboBox1 != null) cmbOtoForzaDb.Text = comboBox1.Text;
            if (comboBox5 != null) cmbOtoForzaFirma.Text = comboBox5.Text;
            if (dateTimePicker1 != null) dtpOtoBaslangicTarih.Value = dateTimePicker1.Value.Date;
            if (checkBox1 != null) chkOtoFirmaBazli.Checked = checkBox1.Checked;
            if (string.IsNullOrWhiteSpace(txtOtoGorevAdi.Text))
                txtOtoGorevAdi.Text = (cmbOtoForzaFirma.Text ?? "Firma").Trim() + " (" + (apiMi ? "API" : "SQL") + ")";

            if (checkedListBox1 != null && clbOtoModuller != null)
            {
                for (int i = 0; i < clbOtoModuller.Items.Count && i < checkedListBox1.Items.Count; i++)
                    clbOtoModuller.SetItemChecked(i, ModulSeciliMi(i));
            }
        }

        private void GuncelleOtoModulSayaci()
        {
            try
            {
                if (lblOtoModulBaslik == null || clbOtoModuller == null) return;
                lblOtoModulBaslik.Text = string.Format("Modüller ({0} seçili):", clbOtoModuller.CheckedItems.Count);
            }
            catch { }
        }

        private void SeciliGoreviDuzenlemeyeAl()
        {
            dgvOtoGorevler_SelectionChanged(this, EventArgs.Empty);
            if (!string.IsNullOrEmpty(_duzenlenenGorevId))
            {
                grpOtoGorevForm.Text = "✏️ Görev Düzenleniyor: [" + txtOtoGorevAdi.Text + "]";
                btnOtoGorevEkleGuncelle.Text = "💾 Değişikliği Kaydet";
                txtOtoGorevAdi.Focus();
            }
        }

        private void OtoFormuTemizle()
        {
            _duzenlenenGorevId = "";
            grpOtoGorevForm.Text = "➕ Yeni Firma / Aktarım Görevi Tanımla";
            btnOtoGorevEkleGuncelle.Text = "💾 Görevi Ekle";
            txtOtoGorevAdi.Text = "";
            chkOtoGorevAktif.Checked = true;
            numOtoDakika.Value = 15;
            dtpOtoBaslangicTarih.Value = DateTime.Today;
            for (int i = 0; i < clbOtoModuller.Items.Count; i++) clbOtoModuller.SetItemChecked(i, false);
            GuncelleOtoModulSayaci();
            dgvOtoGorevler.ClearSelection();
        }

        private void btnOtoGorevEkleGuncelle_Click(object sender, EventArgs e)
        {
            string vegaDb = (cmbOtoVegaDb.Text ?? "").Trim();
            string vegaDonem = (cmbOtoVegaDonem.Text ?? "").Trim();
            string forzaFirma = (cmbOtoForzaFirma.Text ?? "").Trim();
            bool apiMi = (cmbOtoYontem.SelectedIndex == 0);
            string forzaDb = (cmbOtoForzaDb.Text ?? "").Trim();

            if (string.IsNullOrEmpty(vegaDb) || string.IsNullOrEmpty(vegaDonem) || string.IsNullOrEmpty(forzaFirma))
            {
                MessageBox.Show("Lütfen Kaynak Vega DB, Vega Dönem ve Hedef Forza Firma alanlarını doldurunuz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!apiMi && string.IsNullOrEmpty(forzaDb))
            {
                MessageBox.Show("SQL yöntemi için Hedef Forza DB seçmelisiniz.", "Eksik Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<string> seciliModuller = new List<string>();
            for (int i = 0; i < clbOtoModuller.Items.Count; i++)
                if (clbOtoModuller.GetItemChecked(i)) seciliModuller.Add(clbOtoModuller.Items[i].ToString());

            if (seciliModuller.Count == 0)
            {
                MessageBox.Show("Lütfen bu görev için en az bir modül seçiniz.", "Modül Seçimi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            OtomatikServisGorevi gorev = null;
            if (!string.IsNullOrEmpty(_duzenlenenGorevId))
            {
                foreach (var g in _otoGorevler)
                    if (g.Id == _duzenlenenGorevId) { gorev = g; break; }
            }
            if (gorev == null)
            {
                gorev = new OtomatikServisGorevi();
                _otoGorevler.Add(gorev);
            }

            gorev.GorevAdi = string.IsNullOrWhiteSpace(txtOtoGorevAdi.Text) ? (forzaFirma + " - " + vegaDonem) : txtOtoGorevAdi.Text.Trim();
            gorev.Aktif = chkOtoGorevAktif.Checked;
            gorev.Yontem = apiMi ? "API" : "SQL";
            gorev.VegaDb = vegaDb;
            gorev.VegaDonem = vegaDonem;
            gorev.ForzaDb = forzaDb;
            gorev.ForzaFirma = forzaFirma;
            gorev.DakikaPeriyot = (int)numOtoDakika.Value;
            gorev.BaslangicTarihi = dtpOtoBaslangicTarih.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            gorev.FirmaBazli = chkOtoFirmaBazli.Checked;
            gorev.Moduller = seciliModuller;

            _duzenlenenGorevId = gorev.Id;
            OtoGorevleriKaydet();
            OtoGorevlerGridiniYenile();
            OtoServisLogYaz(string.Format("💾 Görev kaydedildi: [{0}] ({1} | {2} -> {3} | {4} dk | {5} modül)", gorev.GorevAdi, gorev.Yontem, gorev.VegaDonem, gorev.ForzaFirma, gorev.DakikaPeriyot, gorev.Moduller.Count));
        }

        private void btnOtoGorevSil_Click(object sender, EventArgs e)
        {
            if (dgvOtoGorevler.SelectedRows.Count == 0) return;
            string id = dgvOtoGorevler.SelectedRows[0].Tag as string;
            if (string.IsNullOrEmpty(id)) return;
            if (MessageBox.Show("Seçili otomatik aktarım görevini silmek istiyor musunuz?", "Görev Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            for (int i = _otoGorevler.Count - 1; i >= 0; i--)
                if (_otoGorevler[i].Id == id) _otoGorevler.RemoveAt(i);

            OtoGorevleriKaydet();
            OtoGorevlerGridiniYenile();
            OtoFormuTemizle();
        }

        private void dgvOtoGorevler_SelectionChanged(object sender, EventArgs e)
        {
            try
            {
                if (dgvOtoGorevler.SelectedRows.Count == 0) return;
                string id = dgvOtoGorevler.SelectedRows[0].Tag as string;
                OtomatikServisGorevi g = null;
                foreach (var x in _otoGorevler) if (x.Id == id) { g = x; break; }
                if (g == null) return;

                _duzenlenenGorevId = g.Id;
                txtOtoGorevAdi.Text = g.GorevAdi;
                cmbOtoYontem.SelectedIndex = string.Equals(g.Yontem, "SQL", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
                if (!cmbOtoVegaDb.Items.Contains(g.VegaDb)) cmbOtoVegaDb.Items.Add(g.VegaDb);
                cmbOtoVegaDb.SelectedItem = g.VegaDb;
                cmbOtoVegaDonem.Text = g.VegaDonem;
                cmbOtoForzaDb.Text = g.ForzaDb;
                cmbOtoForzaFirma.Text = g.ForzaFirma;
                numOtoDakika.Value = Math.Max(1, Math.Min(1440, g.DakikaPeriyot));
                DateTime bt;
                if (DateTime.TryParseExact(g.BaslangicTarihi, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out bt))
                    dtpOtoBaslangicTarih.Value = bt;
                chkOtoGorevAktif.Checked = g.Aktif;
                chkOtoFirmaBazli.Checked = g.FirmaBazli;

                HashSet<string> mSet = new HashSet<string>(g.Moduller ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < clbOtoModuller.Items.Count; i++)
                    clbOtoModuller.SetItemChecked(i, mSet.Contains(clbOtoModuller.Items[i].ToString()));
                GuncelleOtoModulSayaci();
                grpOtoGorevForm.Text = "✏️ Seçili Görev: [" + g.GorevAdi + "] (Değiştirip '💾 Değişikliği Kaydet'e basın)";
                btnOtoGorevEkleGuncelle.Text = "💾 Değişikliği Kaydet";
            }
            catch { }
        }

        private void OtoGorevlerGridiniYenile()
        {
            if (dgvOtoGorevler == null) return;
            dgvOtoGorevler.Rows.Clear();
            foreach (OtomatikServisGorevi g in _otoGorevler)
            {
                string sonBilgi = g.SonCalisma > DateTime.MinValue
                    ? (g.SonCalisma.ToString("HH:mm:ss") + " - " + (g.SonDurum ?? ""))
                    : (g.SonDurum ?? "Bekliyor");
                string modulMetin = (g.Moduller != null && g.Moduller.Count > 0)
                    ? string.Join(", ", g.Moduller.ToArray())
                    : "-";
                int rowIdx = dgvOtoGorevler.Rows.Add(
                    g.Aktif ? "✅" : "⏸️",
                    g.GorevAdi,
                    g.Yontem,
                    g.VegaDb + " / " + g.VegaDonem,
                    g.ForzaFirma,
                    g.DakikaPeriyot + " dk",
                    g.BaslangicTarihi,
                    modulMetin,
                    sonBilgi);
                dgvOtoGorevler.Rows[rowIdx].Tag = g.Id;
            }
            GuncelleOtoServisGosterge();
        }

        private void OtoGorevleriKaydet()
        {
            try
            {
                File.WriteAllText(OtoGorevDosyaYolu, JsonConvert.SerializeObject(_otoGorevler, Formatting.Indented), System.Text.Encoding.UTF8);
            }
            catch { }
        }

        private void OtoGorevleriYukle()
        {
            try
            {
                if (File.Exists(OtoGorevDosyaYolu))
                {
                    string json = File.ReadAllText(OtoGorevDosyaYolu, System.Text.Encoding.UTF8);
                    var liste = JsonConvert.DeserializeObject<List<OtomatikServisGorevi>>(json);
                    if (liste != null) _otoGorevler = liste;
                }
            }
            catch { _otoGorevler = new List<OtomatikServisGorevi>(); }
        }

        private string OtoServisGunlukLogDosyasiGetir()
        {
            string klasor = Path.Combine(Application.StartupPath, "Loglar", "ServisLoglari");
            if (!Directory.Exists(klasor)) Directory.CreateDirectory(klasor);
            return Path.Combine(klasor, "ServisLog_" + DateTime.Now.ToString("yyyyMMdd") + ".txt");
        }

        private string OtoServisSqlDbAdiGetir()
        {
            if (_aktifOtoGorev != null && !string.IsNullOrWhiteSpace(_aktifOtoGorev.VegaDb))
                return _aktifOtoGorev.VegaDb.Trim();
            if (cmbOtoVegaDb != null && !string.IsNullOrWhiteSpace(cmbOtoVegaDb.Text))
                return cmbOtoVegaDb.Text.Trim();
            if (comboBox2 != null && !string.IsNullOrWhiteSpace(comboBox2.Text))
                return comboBox2.Text.Trim();
            return "";
        }

        private void OtoServisSqlLogTablosuHazirla(string dbAdi)
        {
            if (string.IsNullOrWhiteSpace(dbAdi) || _servisLogTabloHazirDb.Contains(dbAdi)) return;
            try
            {
                string sql = "USE [" + dbAdi.Replace("]", "]]") + "] " +
                    "IF OBJECT_ID('dbo.TBLFORZASERVISLOG', 'U') IS NULL " +
                    "BEGIN " +
                    "CREATE TABLE dbo.TBLFORZASERVISLOG (" +
                    "IND INT IDENTITY(1,1) PRIMARY KEY, " +
                    "TARIH DATETIME NOT NULL DEFAULT GETDATE(), " +
                    "GOREV_ADI NVARCHAR(150) NULL, " +
                    "YONTEM NVARCHAR(20) NULL, " +
                    "VEGA_DB NVARCHAR(100) NULL, " +
                    "VEGA_DONEM NVARCHAR(100) NULL, " +
                    "FORZA_FIRMA NVARCHAR(150) NULL, " +
                    "SEVIYE NVARCHAR(20) NULL, " +
                    "MESAJ NVARCHAR(MAX) NULL" +
                    ") END";
                SqlIslemleri.InsertUpdateDeleteYap(sql);
                _servisLogTabloHazirDb.Add(dbAdi);
            }
            catch { }
        }

        private void OtoServisSqlLogYaz(string mesaj)
        {
            try
            {
                string dbAdi = OtoServisSqlDbAdiGetir();
                if (string.IsNullOrWhiteSpace(dbAdi)) return;
                OtoServisSqlLogTablosuHazirla(dbAdi);

                string seviye = "BİLGİ";
                string mUst = (mesaj ?? "").ToUpperInvariant();
                if (mesaj.Contains("❌") || mesaj.Contains("⛔") || mUst.Contains("HATA")) seviye = "HATA";
                else if (mesaj.Contains("⚠") || mUst.Contains("UYARI") || mUst.Contains("ATLANDI")) seviye = "UYARI";
                else if (mesaj.Contains("✅") || mesaj.Contains("🎉") || mesaj.Contains("✔")) seviye = "BAŞARILI";

                string gorevAdi = _aktifOtoGorev != null ? (_aktifOtoGorev.GorevAdi ?? "") : "GENEL";
                string yontem = _aktifOtoGorev != null ? (_aktifOtoGorev.Yontem ?? "") : "";
                string vegaDonem = _aktifOtoGorev != null ? (_aktifOtoGorev.VegaDonem ?? "") : "";
                string forzaFirma = _aktifOtoGorev != null ? (_aktifOtoGorev.ForzaFirma ?? "") : "";

                Func<string, string> esc = s => (s ?? "").Replace("'", "''");
                string ins = string.Format(
                    "INSERT INTO [{0}].dbo.TBLFORZASERVISLOG (TARIH, GOREV_ADI, YONTEM, VEGA_DB, VEGA_DONEM, FORZA_FIRMA, SEVIYE, MESAJ) " +
                    "VALUES (GETDATE(), N'{1}', N'{2}', N'{3}', N'{4}', N'{5}', N'{6}', N'{7}')",
                    dbAdi.Replace("]", "]]"), esc(gorevAdi), esc(yontem), esc(dbAdi), esc(vegaDonem), esc(forzaFirma), esc(seviye), esc(mesaj));
                SqlIslemleri.InsertUpdateDeleteYap(ins);
            }
            catch { }
        }

        private void SqlServisLoglariGoster()
        {
            string dbAdi = OtoServisSqlDbAdiGetir();
            if (string.IsNullOrWhiteSpace(dbAdi))
            {
                MessageBox.Show("SQL loglarını görmek için önce bir Vega DB seçili olmalıdır.", "SQL Servis Logları", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            OtoServisSqlLogTablosuHazirla(dbAdi);

            Form frm = new Form();
            frm.Text = "📊 SQL Servis Logları — [" + dbAdi + "..TBLFORZASERVISLOG]";
            frm.Size = new Size(1060, 620);
            frm.StartPosition = FormStartPosition.CenterParent;
            frm.BackColor = Color.FromArgb(248, 250, 252);

            Panel pnlTop = new Panel();
            pnlTop.Dock = DockStyle.Top;
            pnlTop.Height = 46;
            pnlTop.BackColor = Color.White;
            pnlTop.Padding = new Padding(10);

            Label lblSeviye = new Label() { Text = "Seviye:", AutoSize = true, Location = new Point(12, 14), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
            ComboBox cmbSeviye = new ComboBox() { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(64, 10), Width = 120, Font = new Font("Segoe UI", 8.5F) };
            cmbSeviye.Items.AddRange(new object[] { "Tümü", "HATA", "UYARI", "BAŞARILI", "BİLGİ" });
            cmbSeviye.SelectedIndex = 0;

            Label lblAra = new Label() { Text = "Ara:", AutoSize = true, Location = new Point(196, 14), Font = new Font("Segoe UI", 8.5F, FontStyle.Bold) };
            TextBox txtAra = new TextBox() { Location = new Point(230, 10), Width = 240, Font = new Font("Segoe UI", 8.5F) };

            Button btnYenile = new Button() { Text = "🔄 Yenile", Location = new Point(482, 9), Size = new Size(96, 27), BackColor = Color.FromArgb(37, 99, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Cursor = Cursors.Hand };
            Label lblInfo = new Label() { Text = "Tablo: " + dbAdi + "..TBLFORZASERVISLOG", AutoSize = true, Location = new Point(590, 14), ForeColor = Color.FromArgb(100, 116, 139), Font = new Font("Segoe UI", 8.25F) };

            pnlTop.Controls.AddRange(new Control[] { lblSeviye, cmbSeviye, lblAra, txtAra, btnYenile, lblInfo });

            DataGridView dgv = new DataGridView();
            dgv.Dock = DockStyle.Fill;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.RowHeadersVisible = false;
            dgv.BackgroundColor = Color.White;
            dgv.Font = new Font("Segoe UI", 8.5F);
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            Action yukle = () =>
            {
                try
                {
                    string where = "WHERE 1=1 ";
                    if (cmbSeviye.SelectedIndex > 0)
                        where += "AND SEVIYE = N'" + cmbSeviye.Text.Replace("'", "''") + "' ";
                    if (!string.IsNullOrWhiteSpace(txtAra.Text))
                    {
                        string q = txtAra.Text.Trim().Replace("'", "''");
                        where += "AND (MESAJ LIKE N'%" + q + "%' OR GOREV_ADI LIKE N'%" + q + "%' OR FORZA_FIRMA LIKE N'%" + q + "%') ";
                    }
                    string sql = "SELECT TOP 500 IND AS [No], TARIH AS [Tarih], SEVIYE AS [Seviye], GOREV_ADI AS [Görev], YONTEM AS [Yöntem], VEGA_DONEM AS [Vega Dönem], FORZA_FIRMA AS [Forza Firma], MESAJ AS [Detay / Aktarım / Hata] " +
                                 "FROM [" + dbAdi.Replace("]", "]]") + "].dbo.TBLFORZASERVISLOG " + where + " ORDER BY IND DESC";
                    DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(sql);
                    dgv.DataSource = dt;
                    if (dgv.Columns.Count >= 8)
                    {
                        dgv.Columns[0].FillWeight = 45;
                        dgv.Columns[1].FillWeight = 115;
                        dgv.Columns[2].FillWeight = 70;
                        dgv.Columns[3].FillWeight = 95;
                        dgv.Columns[4].FillWeight = 55;
                        dgv.Columns[5].FillWeight = 95;
                        dgv.Columns[6].FillWeight = 110;
                        dgv.Columns[7].FillWeight = 340;
                    }
                    foreach (DataGridViewRow r in dgv.Rows)
                    {
                        string sv = Convert.ToString(r.Cells[2].Value ?? "");
                        if (sv == "HATA") { r.DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226); r.DefaultCellStyle.ForeColor = Color.FromArgb(153, 27, 27); }
                        else if (sv == "UYARI") { r.DefaultCellStyle.BackColor = Color.FromArgb(254, 243, 199); r.DefaultCellStyle.ForeColor = Color.FromArgb(146, 64, 14); }
                        else if (sv == "BAŞARILI") { r.DefaultCellStyle.BackColor = Color.FromArgb(220, 252, 231); r.DefaultCellStyle.ForeColor = Color.FromArgb(22, 101, 52); }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("SQL logları okunurken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            btnYenile.Click += delegate { yukle(); };
            cmbSeviye.SelectedIndexChanged += delegate { yukle(); };
            txtAra.KeyDown += (s, ev) => { if (ev.KeyCode == Keys.Enter) yukle(); };

            frm.Controls.Add(dgv);
            frm.Controls.Add(pnlTop);
            yukle();
            frm.ShowDialog(this);
        }

        private void OtoServisLogYaz(string mesaj)
        {
            try
            {
                string satir = DateTime.Now.ToString("HH:mm:ss") + " | " + mesaj;
                try
                {
                    File.AppendAllText(OtoServisGunlukLogDosyasiGetir(), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + mesaj + Environment.NewLine, Encoding.UTF8);
                }
                catch { }

                OtoServisSqlLogYaz(mesaj);

                if (lstOtoServisLog != null)
                {
                    if (lstOtoServisLog.InvokeRequired)
                        lstOtoServisLog.BeginInvoke(new Action<string>(OtoServisLogYaz), mesaj);
                    else
                    {
                        lstOtoServisLog.Items.Add(satir);
                        if (lstOtoServisLog.Items.Count > 1000) lstOtoServisLog.Items.RemoveAt(0);
                        lstOtoServisLog.TopIndex = lstOtoServisLog.Items.Count - 1;
                    }
                }
            }
            catch { }
        }

        private void TrayMenuKur()
        {
            try
            {
                if (notifyIcon1 == null) return;
                notifyIcon1.Icon = this.Icon;
                notifyIcon1.Text = "Forza Otomatik Aktarım Servisi v2.8.0";
                notifyIcon1.Visible = true;
                notifyIcon1.DoubleClick += delegate { PencereyiTepsidenAc(); };

                cmsTrayMenu = new ContextMenuStrip();
                ToolStripMenuItem mnuAc = new ToolStripMenuItem("🖥️ Programı Göster");
                mnuAc.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
                mnuAc.Click += delegate { PencereyiTepsidenAc(); };

                ToolStripMenuItem mnuSimdi = new ToolStripMenuItem("🚀 Tüm Aktif Görevleri Çalıştır");
                mnuSimdi.Click += delegate { TumAktifGorevleriCalistir(true); };

                ToolStripMenuItem mnuToggle = new ToolStripMenuItem("🤖 Servisi Başlat / Durdur");
                mnuToggle.Click += btnOtoServisBaslatDurdur_Click;

                ToolStripMenuItem mnuCikis = new ToolStripMenuItem("❌ Servisi ve Programı Kapat");
                mnuCikis.Click += delegate
                {
                    OtomatikServisiDurdur(false);
                    if (notifyIcon1 != null) notifyIcon1.Visible = false;
                    Environment.Exit(0);
                };

                cmsTrayMenu.Items.Add(mnuAc);
                cmsTrayMenu.Items.Add(mnuSimdi);
                cmsTrayMenu.Items.Add(mnuToggle);
                cmsTrayMenu.Items.Add(new ToolStripSeparator());
                cmsTrayMenu.Items.Add(mnuCikis);
                notifyIcon1.ContextMenuStrip = cmsTrayMenu;
            }
            catch { }
        }

        private void Form1_ResizeTray(object sender, EventArgs e)
        {
            try
            {
                if (this.WindowState == FormWindowState.Minimized && chkOtoTepsiyeKucult != null && chkOtoTepsiyeKucult.Checked && _otomatikServisCalisiyor)
                {
                    this.Hide();
                    if (notifyIcon1 != null)
                    {
                        notifyIcon1.Visible = true;
                        notifyIcon1.ShowBalloonTip(2500, "Forza Otomatik Aktarım Servisi",
                            string.Format("Servis arka planda çalışıyor ({0} aktif görev).", AktifGorevSayisi()),
                            ToolTipIcon.Info);
                    }
                }
            }
            catch { }
        }

        private void PencereyiTepsidenAc()
        {
            try
            {
                this.Show();
                this.WindowState = FormWindowState.Normal;
                this.Activate();
            }
            catch { }
        }

        private int AktifGorevSayisi()
        {
            int c = 0;
            foreach (var g in _otoGorevler) if (g.Aktif) c++;
            return c;
        }

        private void OtomatikServisAyarlariniYukle()
        {
            try
            {
                InitializeOtomatikServisArayuzu();
                OtoGorevleriYukle();
                OtoDbListeleriniSenkronla();
                OtoGorevlerGridiniYenile();

                bool otoAktif = string.Equals(ConfigurationManager.AppSettings.Get("OtoAktarimAktif"), "true", StringComparison.OrdinalIgnoreCase);
                bool winBas = string.Equals(ConfigurationManager.AppSettings.Get("OtoWindowsBaslangic"), "true", StringComparison.OrdinalIgnoreCase);
                string tepsiStr = ConfigurationManager.AppSettings.Get("OtoTepsiyeKucult");
                bool tepsi = string.IsNullOrEmpty(tepsiStr) || string.Equals(tepsiStr, "true", StringComparison.OrdinalIgnoreCase);

                if (chkOtoServisAktif != null) chkOtoServisAktif.Checked = otoAktif;
                if (chkOtoWindowsBaslangic != null) chkOtoWindowsBaslangic.Checked = winBas;
                if (chkOtoTepsiyeKucult != null) chkOtoTepsiyeKucult.Checked = tepsi;

                if (otoAktif && AktifGorevSayisi() > 0)
                    OtomatikServisiBaslat(false);

                GuncelleOtoServisGosterge();
            }
            catch { }
        }

        private void OtomatikServisAyarlariniGridEkle()
        {
            OtoGenelAyarlariKaydet(false);
        }

        private void OtoGenelAyarlariKaydet(bool mesajGoster)
        {
            try
            {
                if (chkOtoServisAktif == null) return;
                Configuration cfg = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                Dictionary<string, string> d = new Dictionary<string, string>();
                d["OtoAktarimAktif"] = chkOtoServisAktif.Checked ? "true" : "false";
                d["OtoWindowsBaslangic"] = chkOtoWindowsBaslangic.Checked ? "true" : "false";
                d["OtoTepsiyeKucult"] = chkOtoTepsiyeKucult.Checked ? "true" : "false";

                foreach (KeyValuePair<string, string> kv in d)
                {
                    if (cfg.AppSettings.Settings[kv.Key] != null) cfg.AppSettings.Settings[kv.Key].Value = kv.Value;
                    else cfg.AppSettings.Settings.Add(kv.Key, kv.Value);
                    GridAyarGuncelleVeyaEkle(kv.Key, kv.Value);
                }
                cfg.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");
                AppConfigXmlGuncelle(d);

                WindowsBaslangicGuncelle(chkOtoWindowsBaslangic.Checked);
                OtoGorevleriKaydet();

                if (mesajGoster)
                    MessageBox.Show("Otomatik servis ayarları ve görev listesi kaydedildi.", "Otomatik Servis", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                if (mesajGoster) MessageBox.Show("Ayarlar kaydedilirken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void WindowsBaslangicGuncelle(bool ekle)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(WindowsRunRegistryKey, true))
                {
                    if (key == null) return;
                    if (ekle) key.SetValue(WindowsRunValueName, "\"" + Application.ExecutablePath + "\" --servis");
                    else if (key.GetValue(WindowsRunValueName) != null) key.DeleteValue(WindowsRunValueName, false);
                }
            }
            catch { }
        }

        private void btnOtoServisBaslatDurdur_Click(object sender, EventArgs e)
        {
            if (_otomatikServisCalisiyor) OtomatikServisiDurdur(true);
            else OtomatikServisiBaslat(true);
        }

        private void OtomatikServisiBaslat(bool logYaz)
        {
            if (AktifGorevSayisi() == 0)
            {
                if (logYaz) MessageBox.Show("Başlatmak için önce en az bir aktif firma görevi tanımlayınız.", "Otomatik Servis", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            _otomatikServisCalisiyor = true;
            if (tmrOtomatikServis != null) tmrOtomatikServis.Start();
            GuncelleOtoServisGosterge();
            if (logYaz)
            {
                OtoServisLogYaz("▶ Otomatik Aktarım Servisi BAŞLATILDI (" + AktifGorevSayisi() + " aktif görev izleniyor).");
                LogEkle("🤖 Forza Çoklu Firma Otomatik Aktarım Servisi BAŞLATILDI.", Color.FromArgb(22, 101, 52), true);
            }
        }

        private void OtomatikServisiDurdur(bool logYaz)
        {
            _otomatikServisCalisiyor = false;
            if (tmrOtomatikServis != null) tmrOtomatikServis.Stop();
            GuncelleOtoServisGosterge();
            if (logYaz)
            {
                OtoServisLogYaz("⏹️ Otomatik Aktarım Servisi DURDURULDU.");
                LogEkle("⏹️ Forza Otomatik Aktarım Servisi DURDURULDU.", Color.FromArgb(180, 83, 9), true);
            }
        }

        private void GuncelleOtoServisGosterge()
        {
            try
            {
                if (lblOtoServisDurum == null || btnOtoServisBaslat == null || btnOtoServisDurdur == null) return;
                int aktifSayi = AktifGorevSayisi();
                if (_otomatikServisCalisiyor)
                {
                    btnOtoServisBaslat.Enabled = false;
                    btnOtoServisBaslat.BackColor = Color.FromArgb(148, 163, 184);
                    btnOtoServisDurdur.Enabled = true;
                    btnOtoServisDurdur.BackColor = Color.FromArgb(220, 38, 38);
                    lblOtoServisDurum.Text = _aktarimDevamEdiyor
                        ? "Durum: 🔄 Otomatik Görev Çalışıyor..."
                        : string.Format("Durum: 🟢 SERVİS AKTİF  |  Aktif Görev: {0}/{1}  |  Tamamlanan Tur: {2}✔ / {3}⚠", aktifSayi, _otoGorevler.Count, _otoBasariliTur, _otoHataliTur);
                    lblOtoServisDurum.ForeColor = Color.FromArgb(22, 101, 52);
                }
                else
                {
                    btnOtoServisBaslat.Enabled = true;
                    btnOtoServisBaslat.BackColor = Color.FromArgb(16, 185, 129);
                    btnOtoServisDurdur.Enabled = false;
                    btnOtoServisDurdur.BackColor = Color.FromArgb(203, 213, 225);
                    lblOtoServisDurum.Text = string.Format("Durum: ⚪ Servis Durduruldu  |  Kayıtlı Görev: {0} ({1} aktif)", _otoGorevler.Count, aktifSayi);
                    lblOtoServisDurum.ForeColor = Color.FromArgb(100, 116, 139);
                }
            }
            catch { }
        }

        private void tmrOtomatikServis_Tick(object sender, EventArgs e)
        {
            if (!_otomatikServisCalisiyor || _aktarimDevamEdiyor) return;

            DateTime simdi = DateTime.Now;
            foreach (OtomatikServisGorevi g in _otoGorevler)
            {
                if (!g.Aktif) continue;
                int periyot = Math.Max(1, g.DakikaPeriyot);
                if (g.SonCalisma == DateTime.MinValue || (simdi - g.SonCalisma).TotalMinutes >= periyot)
                {
                    GoreviCalistir(g);
                    break; // Her tick'te bir gorevi tamamla, siradaki bir sonraki saniyede devam etsin
                }
            }
            GuncelleOtoServisGosterge();
        }

        private void btnOtoSeciliSimdiCalistir_Click(object sender, EventArgs e)
        {
            if (dgvOtoGorevler.SelectedRows.Count == 0)
            {
                MessageBox.Show("Lütfen listeden çalıştırmak istediğiniz görevi seçiniz.", "Otomatik Servis", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string id = dgvOtoGorevler.SelectedRows[0].Tag as string;
            foreach (var g in _otoGorevler)
                if (g.Id == id) { BagimsizWorkerBaslat(g); break; }
        }

        private void TumAktifGorevleriCalistir(bool manuel)
        {
            foreach (var g in _otoGorevler)
                if (g.Aktif) BagimsizWorkerBaslat(g);
        }

        private void BagimsizWorkerBaslat(OtomatikServisGorevi g)
        {
            if (g == null) return;
            try
            {
                OtoGorevleriKaydet();
                OtoServisLogYaz("🚀 [Bağımsız Worker] Arka plan süreci başlatıldı: [" + g.GorevAdi + "] (Ana ekran serbest)");
                System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.Arguments = "--otogorev \"" + g.Id + "\"";
                psi.WorkingDirectory = Application.StartupPath;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex)
            {
                OtoServisLogYaz("❌ [Bağımsız Worker] Başlatma hatası: " + ex.Message);
            }
        }

        /// <summary>
        /// Gider belgelerinde (165 Gider Faturası, 136 Serbest Meslek, 147 Kira) Vega'daki stopaj (kesinti) ve ÖİV
        /// satıra ayrı alan olarak gelmediği için Forza cari bakiyesi belge toplamından sapıyor. Satır tutarlarını
        /// belge genel toplamına oranlayıp farkı stopaj (GvsTopjAmount) veya ÖİV (SpecialCommunicationTaxAmount) olarak yazar.
        /// </summary>
        public void GiderBelgeVergiDuzelt()
        {
            try
            {
                string db = comboBox1 != null ? comboBox1.Text : "";
                if (string.IsNullOrWhiteSpace(db)) return;
                string sql =
                    "SET QUOTED_IDENTIFIER ON; " +
                    ";WITH D AS (SELECT d.Id DocId, d.GrandTotal, SUM(dd.RowAmount) OVER (PARTITION BY d.Id) SatirTop, dd.Id DetId, dd.RowAmount " +
                    "FROM [" + db + "]..Documents d JOIN [" + db + "]..DocumentTypes dt ON dt.Id=d.DocumentTypeId AND dt.JoinType=86 " +
                    "JOIN [" + db + "]..DocumentDetails dd ON dd.BillId=d.Id AND dd.Status=1 WHERE d.Status=1) " +
                    "UPDATE dd SET " +
                    "GvsTopjAmount = CASE WHEN x.Yeni < x.RowAmount THEN x.RowAmount - x.Yeni ELSE ISNULL(dd.GvsTopjAmount,0) END, " +
                    "GvsTopjRate = CASE WHEN x.Yeni < x.RowAmount AND ISNULL(dd.DiscountedAmount,0)<>0 THEN ROUND((x.RowAmount - x.Yeni)*100.0/dd.DiscountedAmount,2) ELSE ISNULL(dd.GvsTopjRate,0) END, " +
                    "SpecialCommunicationTaxAmount = CASE WHEN x.Yeni > x.RowAmount THEN x.Yeni - x.RowAmount ELSE ISNULL(dd.SpecialCommunicationTaxAmount,0) END, " +
                    "SpecialCommunicationTaxRate = CASE WHEN x.Yeni > x.RowAmount AND ISNULL(dd.DiscountedAmount,0)<>0 THEN ROUND((x.Yeni - x.RowAmount)*100.0/dd.DiscountedAmount,2) ELSE ISNULL(dd.SpecialCommunicationTaxRate,0) END, " +
                    "RowAmount = x.Yeni, " +
                    "CurrencyUnitAmount = CASE WHEN ISNULL(dd.CurrencyUnitRate,0)<>0 THEN x.Yeni/dd.CurrencyUnitRate ELSE x.Yeni END, " +
                    "ReportCurrencyUnitAmount = CASE WHEN ISNULL(dd.CurrencyUnitRate,0)<>0 THEN x.Yeni/dd.CurrencyUnitRate ELSE x.Yeni END " +
                    "FROM [" + db + "]..DocumentDetails dd " +
                    "JOIN (SELECT DetId, RowAmount, CAST(RowAmount * GrandTotal / NULLIF(SatirTop,0) AS decimal(18,6)) Yeni FROM D WHERE ABS(GrandTotal - SatirTop) > 0.01 AND SatirTop<>0) x ON x.DetId=dd.Id; " +
                    "UPDATE d SET SpecialCommunicationTaxTotal = s.Oiv FROM [" + db + "]..Documents d JOIN (SELECT BillId, SUM(ISNULL(SpecialCommunicationTaxAmount,0)) Oiv FROM [" + db + "]..DocumentDetails WHERE Status=1 GROUP BY BillId) s ON s.BillId=d.Id WHERE s.Oiv<>0;";
                SqlIslemleri.InsertUpdateDeleteYap(sql);
            }
            catch { }
        }
        /// <summary>
        /// Belgeler modülüyle gelen giriş belgelerindeki seri numaralarını, ayrıca "devir" fişi açmadan doğrudan ilgili
        /// Forza belge satırına (ProductSeries) ve stok hareketine (InventoryProductSeries) bağlar. Böylece stok iki kez sayılmaz.
        /// </summary>
        public void SeriNoBelgeyeBagla(string firma, string donem)
        {
            try
            {
                string f = comboBox1 != null ? comboBox1.Text : "";
                string v = comboBox2 != null ? comboBox2.Text : "";
                if (string.IsNullOrWhiteSpace(f) || string.IsNullOrWhiteSpace(v)) return;
                string sql =
                    "SET QUOTED_IDENTIFIER ON; " +
                    "INSERT INTO [" + f + "]..ProductSeries (ProductUnitId, SeriesNumber, DocumentDetailId, CreatedUserId, CreatedAt, UpdatedUserId, UpdatedAt, Status) " +
                    "SELECT x.ProductUnitId, x.SERINO, x.DetId, x.CreatedUserId, GETDATE(), x.CreatedUserId, GETDATE(), 1 FROM ( " +
                    " SELECT S.SERINO, dd.Id DetId, dd.ProductUnitId, dd.CreatedUserId, ROW_NUMBER() OVER (PARTITION BY S.IND ORDER BY dd.RowNumber) rn " +
                    " FROM [" + v + "]..[" + firma + donem + "TBLSERINUMARALARI] S " +
                    " JOIN [" + v + "]..[" + firma + "TBLSTOKLAR] ST ON ST.IND=S.STOKNO " +
                    " JOIN [" + f + "]..Products p ON p.Code=ST.STOKKODU AND p.Status=1 " +
                    " JOIN [" + f + "]..Documents d ON d.SpecialCode5=CAST(S.GIRBELGEIND AS NVARCHAR(50)) AND d.Status=1 " +
                    " JOIN [" + f + "]..DocumentTypes dt ON dt.Id=d.DocumentTypeId AND dt.ShortName = CASE S.GIRBELGETIPI " +
                    "   WHEN 20 THEN N'AlFat' WHEN 30 THEN N'AlFat' WHEN 45 THEN N'AlFat' WHEN 149 THEN N'AlFat' WHEN 32 THEN N'StkGir' WHEN 90 THEN N'StkGir' " +
                    "   WHEN 22 THEN N'Alİade' WHEN 23 THEN N'SatIade' WHEN 26 THEN N'Alİrs' WHEN 34 THEN N'StkGirİade' WHEN 93 THEN N'SayGir' " +
                    "   WHEN 103 THEN N'DevGir' WHEN 165 THEN N'GidFat' WHEN 136 THEN N'GidFat' WHEN 147 THEN N'GidFat' ELSE N'' END " +
                    " JOIN [" + f + "]..DocumentDetails dd ON dd.Status=1 AND dd.ProductId=p.Id AND (dd.BillId=d.Id OR dd.WaybillId=d.Id OR dd.VoucherId=d.Id) " +
                    " WHERE S.STOKTA='E' AND NOT EXISTS (SELECT 1 FROM [" + f + "]..ProductSeries ps WHERE ps.SeriesNumber=S.SERINO AND ps.Status=1) " +
                    ") x WHERE x.rn=1; " +
                    "INSERT INTO [" + f + "]..InventoryProductSeries (InventoryId, ProductSeriesId, CreatedUserId, CreatedAt, UpdatedUserId, UpdatedAt, Status) " +
                    "SELECT i.Id, ps.Id, ps.CreatedUserId, GETDATE(), ps.CreatedUserId, GETDATE(), 1 FROM [" + f + "]..ProductSeries ps " +
                    "CROSS APPLY (SELECT TOP 1 Id FROM [" + f + "]..Inventories WHERE DocumentDetailId=ps.DocumentDetailId AND Status=1) i " +
                    "WHERE ps.Status=1 AND NOT EXISTS (SELECT 1 FROM [" + f + "]..InventoryProductSeries x WHERE x.ProductSeriesId=ps.Id);";
                SqlIslemleri.InsertUpdateDeleteYap(sql);
            }
            catch { }
        }

        /// <summary>Seri no devir kaynağına, Belgeler seçiliyken devir tarihinden sonra belgeyle girmiş serileri hariç tutan filtre.</summary>
        public string SeriNoDevirTarihFiltresi(string firma, string donem)
        {
            try
            {
                bool belgelerSecili = checkedListBox1 != null && checkedListBox1.CheckedItems.Contains("Belgeler");
                if (!belgelerSecili) return "";
                string v = comboBox2.Text;
                string varMi = SqlIslemleri.TekVeriOku("SELECT CASE WHEN OBJECT_ID('[" + v + "].[dbo].[" + firma + donem + "TBLDEPOENVANTER]', 'U') IS NOT NULL THEN '1' ELSE '0' END");
                if (varMi != "1") return "";
                string devir = Convert.ToDateTime(dateTimePicker1.Value).ToString("yyyy-MM-dd");
                return " WHERE NOT EXISTS (SELECT 1 FROM [" + v + "]..[" + firma + donem + "TBLDEPOENVANTER] E WHERE E.STOKNO=S.STOKNO AND E.BELGEIND=S.GIRBELGEIND AND E.BELGETIPI=S.GIRBELGETIPI AND E.TARIH>='" + devir + "')";
            }
            catch { return ""; }
        }
        /// <summary>
        /// Vega 72 (kasadan bankaya) / 73 (bankadan kasaya) hareketlerinde Forza modeline uygun olarak banka fişine bağlı
        /// kasa karşı fişini (Nakit Çıkış / Nakit Giriş, ödeme tipi 1, Vega'daki kasa) oluşturur.
        /// </summary>
        public void KasaBankaKarsiKayitOlustur(string firma, string donem)
        {
            try
            {
                string f = comboBox1.Text, v = comboBox2.Text;
                if (string.IsNullOrWhiteSpace(f) || string.IsNullOrWhiteSpace(v)) return;
                string bos = "'00000000-0000-0000-0000-000000000000'";
                string sql =
                    "SET QUOTED_IDENTIFIER ON; " +
                    "DECLARE @gir UNIQUEIDENTIFIER = (SELECT TOP 1 Id FROM [" + f + "]..DocumentTypes WHERE JoinType=6 AND IsInput=1 AND ShortName LIKE 'NakG%' AND Status=1); " +
                    "DECLARE @cik UNIQUEIDENTIFIER = (SELECT TOP 1 Id FROM [" + f + "]..DocumentTypes WHERE JoinType=6 AND IsInput=0 AND ShortName LIKE 'Nak%' AND ShortName NOT LIKE 'NakG%' AND Status=1); " +
                    "INSERT INTO [" + f + "]..Payments (DocumentTypeId,PayNumber,[Date],DocumentKindId,UserId,SpecialCode1,SpecialCode2,SpecialCode3,SpecialCode4,SpecialCode5,BusinessId,BranchId,GrandTotal,CurrencyUnitId,CurrencyUnitAmount,CurrencyUnitRate,IsLocked,DocumentId,PaymentId,IsWriteToCustomer,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status,Description1,Description2) " +
                    "SELECT CASE G.BELGEIZAHAT WHEN 72 THEN @cik ELSE @gir END, p.PayNumber, p.[Date], p.DocumentKindId, p.UserId, 'Kasa', '', K.KASAADI, '', 'KB_' + CAST(G.IND AS NVARCHAR(20)), p.BusinessId, p.BranchId, p.GrandTotal, p.CurrencyUnitId, p.CurrencyUnitAmount, p.CurrencyUnitRate, NULL, NULL, p.Id, 0, p.CreatedUserId, GETDATE(), p.CreatedUserId, GETDATE(), 1, 'Kasa karşı kaydı', '' " +
                    "FROM [" + f + "]..Payments p JOIN [" + v + "]..[" + firma + donem + "TBLBANKAGENELHAREKET] G ON p.SpecialCode5 = 'BH_' + CAST(G.IND AS NVARCHAR(20)) AND G.BELGEIZAHAT IN (72,73) " +
                    "CROSS APPLY (SELECT TOP 1 KASAADI FROM [" + v + "]..[" + firma + donem + "TBLKASA] K WHERE K.BELGEIZAHAT=G.BELGEIZAHAT AND K.BELGELINK=G.BELGEIND) K " +
                    "WHERE p.Status=1 AND NOT EXISTS (SELECT 1 FROM [" + f + "]..Payments x WHERE x.Status=1 AND x.SpecialCode5 = 'KB_' + CAST(G.IND AS NVARCHAR(20))); " +
                    "INSERT INTO [" + f + "]..PaymentDetails (PaymentId,Description1,Description2,Amount,CurrencyUnitId,CurrencyUnitAmount,ReportCurrencyUnitId,ReportCurrencyUnitAmount,CurrencyUnitRate,ReportCurrencyUnitRate,ProjectId,CashierId,CustomerId,CustomerName,PaymentType,TrackKey,MaturityDate,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status,BankAccountId,BankCardContractDetailId) " +
                    "SELECT kp.Id, 'Kasa karşı kaydı', kp.SpecialCode3, kp.GrandTotal, kp.CurrencyUnitId, kp.CurrencyUnitAmount, " + bos + ", kp.CurrencyUnitAmount, kp.CurrencyUnitRate, kp.CurrencyUnitRate, " + bos + ", c.Id, " + bos + ", kp.SpecialCode3, 1, " + bos + ", kp.[Date], kp.CreatedUserId, GETDATE(), kp.CreatedUserId, GETDATE(), 1, " + bos + ", " + bos + " " +
                    "FROM [" + f + "]..Payments kp CROSS APPLY (SELECT TOP 1 Id FROM [" + f + "]..Cashiers WHERE Status=1 AND Name=kp.SpecialCode3) c " +
                    "WHERE kp.Status=1 AND kp.SpecialCode5 LIKE 'KB[_]%' AND NOT EXISTS (SELECT 1 FROM [" + f + "]..PaymentDetails d WHERE d.PaymentId=kp.Id);";
                SqlIslemleri.InsertUpdateDeleteYap(sql);
            }
            catch { }
        }
        public void CalistirTekOtoGorevVeKapat(string gorevId)
        {
            try
            {
                OtoGorevleriYukle();
                OtomatikServisGorevi hedef = null;
                foreach (var g in _otoGorevler)
                    if (string.Equals(g.Id, gorevId, StringComparison.OrdinalIgnoreCase)) { hedef = g; break; }
                if (hedef == null)
                {
                    OtoServisLogYaz("⚠ [Worker] Görev bulunamadı: " + gorevId);
                    return;
                }
                if (chkHizliTopluSql != null) chkHizliTopluSql.Checked = hedef.HizliAktarim;
                GoreviCalistir(hedef);
            }
            catch (Exception ex)
            {
                OtoServisLogYaz("❌ [Worker] Kritik hata: " + ex.Message);
            }
        }

        private const string WinServisAdi = "ForzaAktarimService";

        private void WindowsServisiKurVeBaslat()
        {
            try
            {
                string svcExe = Path.Combine(Application.StartupPath, "ForzaAktarimService.exe");
                if (!File.Exists(svcExe))
                {
                    MessageBox.Show("ForzaAktarimService.exe bulunamadı:\n" + svcExe + "\n\nLütfen güncel Setup ile kurulum yapınız.", "Windows Servisi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                OtoGorevleriKaydet();
                using (System.ServiceProcess.ServiceController sc = new System.ServiceProcess.ServiceController(WinServisAdi))
                {
                    bool kurulu = false;
                    try { var st = sc.Status; kurulu = true; } catch { kurulu = false; }

                    if (!kurulu)
                    {
                        var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "sc.exe",
                            Arguments = "create " + WinServisAdi + " binPath= \"\\\"" + svcExe + "\\\"\" start= auto DisplayName= \"Forza Otomatik Aktarım Servisi\"",
                            UseShellExecute = false,
                            CreateNoWindow = true
                        });
                        if (p != null) p.WaitForExit(10000);
                    }
                    sc.Refresh();
                    if (sc.Status != System.ServiceProcess.ServiceControllerStatus.Running &&
                        sc.Status != System.ServiceProcess.ServiceControllerStatus.StartPending)
                    {
                        sc.Start();
                        sc.WaitForStatus(System.ServiceProcess.ServiceControllerStatus.Running, TimeSpan.FromSeconds(15));
                    }
                }
                OtoServisLogYaz("▶ Windows Servisi (ForzaAktarimService) BAŞLATILDI.");
                if (lblOtoServisDurum != null)
                {
                    lblOtoServisDurum.Text = "Durum: 🟢 WINDOWS SERVİSİ AKTİF (7/24 Bağımsız)  |  Aktif Görev: " + AktifGorevSayisi();
                    lblOtoServisDurum.ForeColor = Color.FromArgb(22, 101, 52);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Windows Servisi başlatılamadı (Programı Yönetici olarak çalıştırınız):\n" + ex.Message, "Windows Servisi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void WindowsServisiDurdur()
        {
            try
            {
                using (System.ServiceProcess.ServiceController sc = new System.ServiceProcess.ServiceController(WinServisAdi))
                {
                    if (sc.Status == System.ServiceProcess.ServiceControllerStatus.Running)
                    {
                        sc.Stop();
                        sc.WaitForStatus(System.ServiceProcess.ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
                    }
                }
                OtoServisLogYaz("⏹ Windows Servisi (ForzaAktarimService) DURDURULDU.");
                if (lblOtoServisDurum != null)
                {
                    lblOtoServisDurum.Text = "Durum: ⚪ Windows Servisi Durduruldu  |  Kayıtlı Görev: " + _otoGorevler.Count;
                    lblOtoServisDurum.ForeColor = Color.FromArgb(100, 116, 139);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Windows Servisi durdurulamadı:\n" + ex.Message, "Windows Servisi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private bool ComboBoxSecimYap(ComboBox cmb, string hedefDeger)
        {
            if (cmb == null || string.IsNullOrWhiteSpace(hedefDeger)) return false;
            string aranan = hedefDeger.Trim();
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                string metin = (cmb.GetItemText(cmb.Items[i]) ?? "").Trim();
                if (string.Equals(metin, aranan, StringComparison.OrdinalIgnoreCase))
                {
                    cmb.SelectedIndex = i;
                    return true;
                }
            }
            if (cmb.DropDownStyle != ComboBoxStyle.DropDownList)
                cmb.Text = aranan;
            return false;
        }

        private void GoreviCalistir(OtomatikServisGorevi g)
        {
            if (g == null || _aktarimDevamEdiyor) return;

            // Ana ekran secimlerini yedekle
            bool eskiApi = rbAktarimServis != null && rbAktarimServis.Checked;
            string eskiVegaDb = comboBox2 != null ? comboBox2.Text : "";
            string eskiVegaDonem = comboBox3 != null ? comboBox3.Text : "";
            string eskiForzaDb = comboBox1 != null ? comboBox1.Text : "";
            string eskiForzaFirma = comboBox5 != null ? comboBox5.Text : "";
            DateTime eskiTarih = dateTimePicker1 != null ? dateTimePicker1.Value : DateTime.Today;
            bool eskiFirmaBazli = checkBox1 != null && checkBox1.Checked;

            try
            {
                _aktarimDevamEdiyor = true;
                _otomatikAktarimModu = true;
                _aktifOtoGorev = g;
                g.SonCalisma = DateTime.Now;
                g.SonDurum = "Çalışıyor...";
                OtoGorevlerGridiniYenile();
                OtoServisLogYaz(string.Format("▶ Başlatıldı: [{0}] ({1} | {2}/{3} -> {4} | >= {5})", g.GorevAdi, g.Yontem, g.VegaDb, g.VegaDonem, g.ForzaFirma, g.BaslangicTarihi));

                bool gorevApiMi = !string.Equals(g.Yontem, "SQL", StringComparison.OrdinalIgnoreCase);
                if (gorevApiMi && rbAktarimServis != null) rbAktarimServis.Checked = true;
                else if (!gorevApiMi && rbAktarimSql != null) rbAktarimSql.Checked = true;

                if (comboBox2 != null && !string.IsNullOrEmpty(g.VegaDb))
                {
                    ComboBoxSecimYap(comboBox2, g.VegaDb);
                }
                if (comboBox3 != null && !string.IsNullOrEmpty(g.VegaDonem))
                {
                    if (!ComboBoxSecimYap(comboBox3, g.VegaDonem) && !string.IsNullOrEmpty(g.VegaDb))
                    {
                        try
                        {
                            DataTable dtDonem = SqlIslemleri.VerileriTabloyaDoldur(
                                "USE [" + g.VegaDb + "] SELECT HR.KOD+'|'+CAST(DONEM.DONEM AS nvarchar(100)) AS ACIKLAMA, DONEM.IND FROM TBLFIRMA AS HR LEFT JOIN TBLDONEM AS DONEM ON DONEM.FIND=HR.IND WHERE DONEM.DONEM IS NOT NULL ORDER BY HR.KOD, DONEM.DONEM DESC");
                            if (dtDonem != null && dtDonem.Rows.Count > 0)
                                VeriBaglayici.ComboBoxDoldur(comboBox3, dtDonem, "ACIKLAMA", "IND");
                            ComboBoxSecimYap(comboBox3, g.VegaDonem);
                        }
                        catch { }
                    }
                }
                if (!gorevApiMi && comboBox1 != null && !string.IsNullOrEmpty(g.ForzaDb))
                {
                    ComboBoxSecimYap(comboBox1, g.ForzaDb);
                }
                if (comboBox5 != null && !string.IsNullOrEmpty(g.ForzaFirma))
                {
                    if (!ComboBoxSecimYap(comboBox5, g.ForzaFirma) && gorevApiMi)
                    {
                        try { ApiFirmalariYukle(false); } catch { }
                        ComboBoxSecimYap(comboBox5, g.ForzaFirma);
                    }
                }
                if (checkBox1 != null) checkBox1.Checked = g.FirmaBazli;

                DateTime bt;
                if (dateTimePicker1 != null && DateTime.TryParseExact(g.BaslangicTarihi, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out bt))
                    dateTimePicker1.Value = bt;

                HashSet<string> mSet = new HashSet<string>(g.Moduller ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
                _modulDurumuGuncelleniyor = true;
                try
                {
                    for (int i = 0; i < checkedListBox1.Items.Count; i++)
                    {
                        string mAd = checkedListBox1.Items[i].ToString();
                        checkedListBox1.SetItemChecked(i, mSet.Contains(mAd));
                    }
                }
                finally { _modulDurumuGuncelleniyor = false; }

                button4_Click(this, EventArgs.Empty);

                if (_hataliAdimlar != null && _hataliAdimlar.Count > 0)
                {
                    _otoHataliTur++;
                    g.SonDurum = "⚠ Hata (" + string.Join(", ", _hataliAdimlar.ToArray()) + ")";
                    OtoServisLogYaz("⚠ Uyarı ile bitti [" + g.GorevAdi + "]: " + g.SonDurum);
                }
                else
                {
                    _otoBasariliTur++;
                    g.SonDurum = "✅ Başarılı";
                    OtoServisLogYaz("✅ Tamamlandı: [" + g.GorevAdi + "]");
                }
            }
            catch (Exception ex)
            {
                _otoHataliTur++;
                g.SonDurum = "❌ " + ex.Message;
                OtoServisLogYaz("❌ Hata [" + g.GorevAdi + "]: " + ex.Message);
                WriteLog("Otomatik Servis Görev Hatası [" + g.GorevAdi + "]: " + ex.ToString(), "OtomatikServisLog");
            }
            finally
            {
                _aktarimDevamEdiyor = false;
                _otomatikAktarimModu = false;
                _aktifOtoGorev = null;
                // Ana ekran secimlerini geri yukle
                try
                {
                    if (eskiApi && rbAktarimServis != null) rbAktarimServis.Checked = true;
                    else if (!eskiApi && rbAktarimSql != null) rbAktarimSql.Checked = true;
                    if (comboBox2 != null && !string.IsNullOrEmpty(eskiVegaDb)) comboBox2.Text = eskiVegaDb;
                    if (comboBox3 != null) comboBox3.Text = eskiVegaDonem;
                    if (comboBox1 != null) comboBox1.Text = eskiForzaDb;
                    if (comboBox5 != null) comboBox5.Text = eskiForzaFirma;
                    if (dateTimePicker1 != null) dateTimePicker1.Value = eskiTarih;
                    if (checkBox1 != null) checkBox1.Checked = eskiFirmaBazli;
                }
                catch { }
                OtoGorevleriKaydet();
                OtoGorevlerGridiniYenile();
            }
        }

        private bool _modulDurumuGuncelleniyor = false;

        private readonly string[] _tumSqlModulleri = new string[]
        {
            "firmalar", "Kullancilar", "Depolar", "Subeler/Kasalar", "Bankalar",
            "Cariler", "Cariler Genel", "Stoklar", "Stoklar  Genel",
            "Stok Devir", "Cari Devir", "Belgeler", "Banka Devir",
            "Banka Hareketleri", "Çek Devir", "Senet Devir", "Visa Devir",
            "SeriNumaralar Devir", "Kalan Siparişler", "Kasa Hareketleri", "Proforma Fatura", "Depo Hareket Fişi"
        };

        private readonly HashSet<string> _apiAktifModulleri = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Kullancilar", "Depolar", "Subeler/Kasalar", "Bankalar",
            "Cariler Genel", "Stoklar  Genel",
            "Stok Devir", "Cari Devir", "Belgeler", "Banka Devir",
            "Banka Hareketleri", "Çek Devir", "Senet Devir", "Visa Devir",
            "Kalan Siparişler", "Kasa Hareketleri", "Proforma Fatura", "Depo Hareket Fişi"
        };

        /// <summary>
        /// Birden fazla SQL komutunu tek bir SqlTransaction icinde atomik olarak calistirir.
        /// Herhangi bir adimda hata olursa tum degisiklikler otomatik Rollback yapilir (yarim belge kalmaz).
        /// </summary>
        private bool CalistirAtomikTransaction(string[] sorgular, out string hataMesaji)
        {
            hataMesaji = "";
            string cs = baglantiCumlesi != null ? baglantiCumlesi.Replace("\\", "") : "";
            using (System.Data.SqlClient.SqlConnection conn = new System.Data.SqlClient.SqlConnection(cs))
            {
                conn.Open();
                using (System.Data.SqlClient.SqlTransaction tran = conn.BeginTransaction())
                {
                    try
                    {
                        foreach (string sql in sorgular)
                        {
                            if (string.IsNullOrWhiteSpace(sql)) continue;
                            using (System.Data.SqlClient.SqlCommand cmd = new System.Data.SqlClient.SqlCommand(sql, conn, tran))
                            {
                                cmd.CommandTimeout = 120;
                                cmd.ExecuteNonQuery();
                            }
                        }
                        tran.Commit();
                        return true;
                    }
                    catch (Exception ex)
                    {
                        try { tran.Rollback(); } catch { }
                        hataMesaji = ex.Message;
                        return false;
                    }
                }
            }
        }

        private void DepoHareketFisiAktar(string firma, string donem)
        {
            if (chkHizliTopluSql != null && chkHizliTopluSql.Checked && (rbAktarimServis == null || !rbAktarimServis.Checked))
            {
                DepoHareketFisiTopluSqlBatch(firma, donem);
                return;
            }
            string vegaDb = comboBox2.Text;
            string forzaDb = comboBox1.Text;
            string strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");

            try
            {
                SqlIslemleri.InsertUpdateDeleteYap("USE [" + vegaDb + "] IF OBJECT_ID('" + firma + donem + "TBLDEPOHARBASLIK', 'U') IS NOT NULL AND COL_LENGTH('" + firma + donem + "TBLDEPOHARBASLIK', 'FORZA') IS NULL ALTER TABLE [" + firma + donem + "TBLDEPOHARBASLIK] ADD FORZA BIT DEFAULT 0");
            }
            catch { }

            string sqlBaslik = "SELECT B.IND, B.BELGENO, B.TARIH, ISNULL(B.KUR,1) AS KUR, ISNULL(B.TUTAR,0) AS TUTAR, " +
                               "ISNULL(D1.DEPOKODU,'MERKEZ') AS CIKISDEPO, ISNULL(D2.DEPOKODU,'MERKEZ') AS HEDEFDEPO " +
                               "FROM [" + vegaDb + "]..[" + firma + donem + "TBLDEPOHARBASLIK] B WITH (NOLOCK) " +
                               "LEFT JOIN [" + vegaDb + "]..[" + firma + "TBLDEPOLAR] D1 WITH (NOLOCK) ON D1.IND = B.DEPO " +
                               "LEFT JOIN [" + vegaDb + "]..[" + firma + "TBLDEPOLAR] D2 WITH (NOLOCK) ON D2.IND = B.HAREKETDEPOSU " +
                               "WHERE B.TARIH >= '" + strStartDate + "' AND ISNULL(B.FORZA, 0) = 0 AND ISNULL(B.IPTAL, 0) = 0 ORDER BY B.TARIH, B.IND";

            DataTable dtBaslik = SqlIslemleri.VerileriTabloyaDoldur(sqlBaslik);
            if (dtBaslik == null || dtBaslik.Rows.Count == 0)
            {
                LogEkle("  ℹ️ Aktarılacak Depo Hareket Fişi bulunamadı.", Color.FromArgb(100, 116, 139), true);
                return;
            }

            string docTypeCik = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..DocumentTypes WHERE ShortName='DepÇık' OR Name='Depo Çıkış'");
            if (string.IsNullOrEmpty(docTypeCik))
            {
                LogEkle("  ⚠️ Forza'da 'Depo Çıkış' (DepÇık) belge tipi bulunamadı.", Color.FromArgb(217, 119, 6), true);
                return;
            }

            string defBranch = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Branches WHERE Status=1");
            string defCashier = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Cashiers WHERE Status=1");
            string defCur = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..CurrencyUnits WHERE Name='TRY'");
            string busId = !string.IsNullOrEmpty(__firmaind) ? __firmaind : SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..Businesses WHERE Code='" + comboBox5.Text.Replace("'", "") + "'");

            Dictionary<string, string> whCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            DataTable dtWh = SqlIslemleri.VerileriTabloyaDoldur("SELECT Name, CAST(Id AS NVARCHAR(50)) AS Id FROM [" + forzaDb + "]..Warehouses");
            if (dtWh != null) foreach (DataRow r in dtWh.Rows) { string k = Convert.ToString(r["Name"]).Trim(); if (!whCache.ContainsKey(k)) whCache[k] = Convert.ToString(r["Id"]); }

            int eklenen = 0, atlanan = 0;
            foreach (DataRow row in dtBaslik.Rows)
            {
                string ind = Convert.ToString(row["IND"]);
                string belgeNo = Convert.ToString(row["BELGENO"]).Replace("'", "").Trim();
                string tarih = Convert.ToDateTime(row["TARIH"]).ToString("yyyy-MM-dd HH:mm:ss");
                string cikisDepo = Convert.ToString(row["CIKISDEPO"]).Trim();
                string hedefDepo = Convert.ToString(row["HEDEFDEPO"]).Trim();
                string tutar = Convert.ToDecimal(row["TUTAR"]).ToString(System.Globalization.CultureInfo.InvariantCulture);
                string kur = Convert.ToDecimal(row["KUR"]).ToString(System.Globalization.CultureInfo.InvariantCulture);

                if (!whCache.ContainsKey(cikisDepo) || !whCache.ContainsKey(hedefDepo))
                {
                    atlanan++;
                    continue;
                }
                string cikisDepoId = whCache[cikisDepo];
                string hedefDepoId = whCache[hedefDepo];

                string varMi = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM [" + forzaDb + "]..Documents WHERE Status=1 AND DocumentTypeId='" + docTypeCik + "' AND SpecialCode5='DH_" + ind + "'");
                if (varMi != "0")
                {
                    atlanan++;
                    continue;
                }

                string docId = Guid.NewGuid().ToString();
                string insDoc = "INSERT INTO [" + forzaDb + "]..Documents ([Id],[DocumentTypeId],[Number],[Date],[CustomerId],[CustomerAddressId],[CustomerName],[BranchId],[CashierId],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[SubDiscount1],[SubDiscount2],[SubDiscount3],[SubDiscount4],[SubTotal],[RowDiscountTotal],[SubDiscountTotal],[DiscountTotal],[MidTotal],[SpecialCommunicationTaxTotal],[ExciseTaxTotal],[ValueAddedTaxTotal],[ValueAddedTaxDiscount],[GrandTotal],[SpecialExpenseAmountTotal],[SpecialDiscountAmountTotal],[IsEWaybill],[EWaybillId],[EWaybillStatus],[IsEBill],[EBillId],[EBillStatus],[IsETrade],[ETradeStatus],[BusinessId],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IntegrationStatusType],[EBillResponseId],[EBillResponse],[EWaybillResponseId],[EWaybillResponse],[ETradeResponseId],[ETradeResponse],[WarehouseTransactionId],[IsPrinted],[IsWriteToStock],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                                "SELECT '" + docId + "','" + docTypeCik + "','" + belgeNo + "','" + tarih + "','00000000-0000-0000-0000-000000000000','00000000-0000-0000-0000-000000000000',NULL,'" + defBranch + "','" + defCashier + "','00000000-0000-0000-0000-000000000000','" + _forzakullaniciind + "','" + cikisDepo.Replace("'", "") + "','" + hedefDepo.Replace("'", "") + "','','','DH_" + ind + "',0,0,0,0," + tutar + ",0,0,0," + tutar + ",0,0,0,0," + tutar + ",0,0,0,'00000000-0000-0000-0000-000000000000',1,0,'00000000-0000-0000-0000-000000000000',1,0,1,'" + busId + "','" + defCur + "'," + tutar + "," + kur + ",2,'00000000-0000-0000-0000-000000000000',0,'00000000-0000-0000-0000-000000000000',0,'00000000-0000-0000-0000-000000000000',1,NEWID(),0,1,0,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1";

                string unitsSub = "(SELECT Name, CAST(MAX(CAST(Id AS NVARCHAR(36))) AS UNIQUEIDENTIFIER) AS Id FROM [" + forzaDb + "]..Units GROUP BY Name)";
                string puSub = "(SELECT ProductId, UnitId, CAST(MAX(CAST(Id AS NVARCHAR(36))) AS UNIQUEIDENTIFIER) AS Id FROM [" + forzaDb + "]..ProductUnits GROUP BY ProductId, UnitId)";

                string insDet = "INSERT INTO [" + forzaDb + "]..DocumentDetails ([VoucherId],[WaybillId],[BillId],[RowNumber],[ProductType],[ProductId],[ParentId],[ProductName],[Description1],[Description2],[Quantity],[ProductUnitId],[PurchasePrice],[ValueAddedTaxFreePrice],[ValueAddedTaxFreeAmount],[Discount1],[Discount2],[Discount3],[Discount4],[Discount5],[Discount6],[Discount7],[Discount8],[Discount9],[Discount10],[DiscountAmountTotal],[SubDiscountTotalOnRow],[DiscountedAmount],[SpecialCommunicationTaxRate],[SpecialCommunicationTaxAmount],[ExciseTaxRate],[ExciseTaxAmount],[ValueAddedTaxBase],[ValueAddedTaxRate],[ValueAddedTaxAmount],[ValueAddedTaxExemptionRateId],[ValueAddedTaxDiscount],[RowAmount],[SpecialExpenseAmount],[SpecialDiscountAmount],[CostAmount],[UnitCost],[ProjectId],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[IsValueAddedTax],[ApplyExemption],[NumberLine],[IsWithholding],[WithholdingRate],[WithholdingAmount],[GvsTopjRate],[KvsTopajRate],[ExchangeRegistrationRate],[RangeFundRate],[StampTaxRate],[QuantityMF],[QuantityGM],[PurchasePriceWithTax],[Cost],[CostWithVat],[CostCurrency],[CostCurrencyWithVat],[CostCurrencyRate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[WarehouseId],[TargetWarehouseId]) " +
                                "SELECT '" + docId + "','00000000-0000-0000-0000-000000000000','00000000-0000-0000-0000-000000000000',ISNULL(HR.SATIRNO,0),0,P.Id,'00000000-0000-0000-0000-000000000000',LEFT(ISNULL(HR.MALINCINSI,''),200),LEFT(ISNULL(HR.ACIKLAMA,''),200),'',ISNULL(HR.MIKTAR,0),PU.Id,ISNULL(HR.FIYATI,0),ISNULL(HR.FIYATI,0),ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),0,0,0,0,0,0,0,0,0,0,0,0,ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),0,0,0,0,ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),0,0,'00000000-0000-0000-0000-000000000000',0,ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),0,0,0,0,'00000000-0000-0000-0000-000000000000','" + defCur + "',ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB',ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0)," + kur + "," + kur + ",0,0,0,0,0,0,0,0,0,0,0,ISNULL(HR.MIKTAR,0),ISNULL(HR.MIKTAR,0),ISNULL(HR.FIYATI,0),0,0,0,0,0,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + cikisDepoId + "','" + hedefDepoId + "' " +
                                "FROM [" + vegaDb + "]..[" + firma + donem + "TBLDEPOHARHAREKET] HR WITH (NOLOCK) " +
                                "INNER JOIN [" + vegaDb + "]..[" + firma + "TBLSTOKLAR] ST WITH (NOLOCK) ON ST.IND=HR.STOKNO " +
                                "LEFT JOIN [" + vegaDb + "]..[" + firma + "TBLBIRIMLEREX] BR WITH (NOLOCK) ON BR.IND=HR.BIRIMEX " +
                                "INNER JOIN [" + forzaDb + "]..Products P ON P.Code=REPLACE(ST.STOKKODU,CHAR(39),'') " +
                                "INNER JOIN " + unitsSub + " U ON U.Name=ISNULL(BR.BIRIMADI,'ADET') " +
                                "INNER JOIN " + puSub + " PU ON PU.ProductId=P.Id AND PU.UnitId=U.Id " +
                                "WHERE HR.EVRAKNO=" + ind;

                string insInvOut = "INSERT INTO [" + forzaDb + "]..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price]) " +
                                   "SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,ISNULL((SELECT TOP 1 Factor FROM [" + forzaDb + "]..ProductUnits WHERE Id=hr.ProductUnitId),1),hr.Quantity*ISNULL((SELECT TOP 1 Factor FROM [" + forzaDb + "]..ProductUnits WHERE Id=hr.ProductUnitId),1),0,'" + cikisDepoId + "',hr.CreatedAt,(SELECT TOP 1 UnitId FROM [" + forzaDb + "]..ProductUnits WHERE Id=hr.ProductUnitId),hr.VoucherId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,hr.PurchasePrice FROM [" + forzaDb + "]..DocumentDetails hr WHERE hr.VoucherId='" + docId + "'";
                string insInvIn  = "INSERT INTO [" + forzaDb + "]..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price]) " +
                                   "SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,ISNULL((SELECT TOP 1 Factor FROM [" + forzaDb + "]..ProductUnits WHERE Id=hr.ProductUnitId),1),hr.Quantity*ISNULL((SELECT TOP 1 Factor FROM [" + forzaDb + "]..ProductUnits WHERE Id=hr.ProductUnitId),1),1,'" + hedefDepoId + "',hr.CreatedAt,(SELECT TOP 1 UnitId FROM [" + forzaDb + "]..ProductUnits WHERE Id=hr.ProductUnitId),hr.VoucherId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,hr.PurchasePrice FROM [" + forzaDb + "]..DocumentDetails hr WHERE hr.VoucherId='" + docId + "'";

                string tranErr;
                if (CalistirAtomikTransaction(new string[] { insDoc, insDet, insInvOut, insInvIn }, out tranErr))
                {
                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + vegaDb + "]..[" + firma + donem + "TBLDEPOHARBASLIK] SET FORZA=1 WHERE IND=" + ind);
                    eklenen++;
                }
                else
                {
                    atlanan++;
                    LogEkle("  ⚠️ Depo Hareket Fişi Rollback (" + belgeNo + "): " + tranErr, Color.FromArgb(217, 119, 6), true);
                }
            }

            LogEkle("  ✔ Depo Hareket Fişi aktarımı tamamlandı: " + eklenen + " belge aktarıldı, " + atlanan + " atlandı.", Color.FromArgb(22, 163, 74), true);
        }

        private bool ApiModuluAktifMi(string modulAdi)
        {
            if (string.IsNullOrWhiteSpace(modulAdi)) return false;
            return _apiAktifModulleri.Contains(modulAdi.Trim());
        }

        private bool ModulSeciliMi(int index)
        {
            if (checkedListBox1 == null || index < 0 || index >= checkedListBox1.Items.Count) return false;
            return checkedListBox1.GetItemCheckState(index) == CheckState.Checked;
        }

        private T CalistirApiGorevi<T>(Func<T> islem)
        {
            System.Threading.Tasks.Task<T> task = System.Threading.Tasks.Task.Run(islem);
            while (!task.IsCompleted)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(15);
            }
            if (task.IsFaulted && task.Exception != null)
                throw task.Exception.InnerException ?? task.Exception;
            return task.Result;
        }

        private void dgvKontrol_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvKontrol == null || e.RowIndex >= dgvKontrol.Rows.Count) return;
            try
            {
                DataGridViewRow row = dgvKontrol.Rows[e.RowIndex];
                string modul = row.Cells.Count > 0 ? Convert.ToString(row.Cells[0].Value).Trim() : "";
                string kod = row.Cells.Count > 1 ? Convert.ToString(row.Cells[1].Value).Trim() : "";
                string tanim = row.Cells.Count > 2 ? Convert.ToString(row.Cells[2].Value).Trim() : "";
                string vegaVal = row.Cells.Count > 4 ? Convert.ToString(row.Cells[4].Value).Trim() : "";
                string forzaVal = row.Cells.Count > 5 ? Convert.ToString(row.Cells[5].Value).Trim() : "";
                string farkVal = row.Cells.Count > 6 ? Convert.ToString(row.Cells[6].Value).Trim() : "";
                string durum = row.Cells.Count > 7 ? Convert.ToString(row.Cells[7].Value).Trim() : "";

                if (string.IsNullOrEmpty(kod)) return;
                MutabakatFarkTeshisGoster(modul, kod, tanim, vegaVal, forzaVal, farkVal, durum);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Fark detayı açılırken hata oluştu:\n" + ex.Message, "Teşhis Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void MutabakatFarkTeshisGoster(string modul, string kod, string tanim, string vegaVal, string forzaVal, string farkVal, string durum)
        {
            string vegaDb = comboBox2.Text;
            string forzaDb = comboBox1.Text;
            string seciliDonem = cmbKontrolVegaFirma != null && cmbKontrolVegaFirma.SelectedItem != null ? cmbKontrolVegaFirma.Text : comboBox3.Text;
            string[] parca = seciliDonem.Split('|');
            string firmaKodu = parca.Length > 0 ? parca[0].Trim() : "";
            string donemYili = parca.Length > 1 ? parca[1].Trim() : DateTime.Now.Year.ToString();

            string fIndStr = SqlIslemleri.TekVeriOku("SELECT TOP 1 IND FROM [" + vegaDb + "]..TBLFIRMA WITH (NOLOCK) WHERE KOD='" + firmaKodu.Replace("'", "") + "'");
            if (string.IsNullOrEmpty(fIndStr)) { MessageBox.Show("Vega firma IND bulunamadı.", "Uyarı"); return; }
            string dIndStr = SqlIslemleri.TekVeriOku("SELECT TOP 1 IND FROM [" + vegaDb + "]..TBLDONEM WITH (NOLOCK) WHERE FIND=" + fIndStr + " AND DONEM='" + donemYili.Replace("'", "") + "'");
            if (string.IsNullOrEmpty(dIndStr)) { MessageBox.Show("Vega dönem IND bulunamadı.", "Uyarı"); return; }

            string firma = "F" + fIndStr.PadLeft(4, '0');
            string donem = "D" + dIndStr.PadLeft(4, '0');
            string kodEsc = kod.Replace("'", "''");

            DataTable dtVega = null;
            DataTable dtForza = null;
            StringBuilder teshis = new StringBuilder();

            if (modul.IndexOf("Stok", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                dtVega = SqlIslemleri.VerileriTabloyaDoldur(
                    "SELECT H.IZAHAT, H.EVRAKNO, CONVERT(VARCHAR(10),H.TARIH,104) AS TARIH, CAST(ISNULL(H.GIREN,0) AS DECIMAL(18,2)) AS GIREN, CAST(ISNULL(H.CIKAN,0) AS DECIMAL(18,2)) AS CIKAN " +
                    "FROM [" + vegaDb + "]..[" + firma + donem + "TBLSTOKHAREKETLERI] H WITH (NOLOCK) " +
                    "INNER JOIN [" + vegaDb + "]..[" + firma + "TBLSTOKLAR] S WITH (NOLOCK) ON S.IND=H.STOKNO " +
                    "WHERE S.STOKKODU='" + kodEsc + "' ORDER BY H.TARIH, H.IND");

                dtForza = SqlIslemleri.VerileriTabloyaDoldur(
                    "SELECT ISNULL(DT.Name,'') AS BELGETIPI, ISNULL(D.Number,'') AS EVRAKNO, CONVERT(VARCHAR(10),I.Date,104) AS TARIH, " +
                    "CAST(I.ProcessQuantity AS DECIMAL(18,2)) AS ISLEM_MIKTAR, CAST(I.Factor AS DECIMAL(18,2)) AS CARPAN, " +
                    "CAST(I.InventoryQuantity AS DECIMAL(18,2)) AS ENVANTER_MIKTAR, CASE WHEN I.IsInput=1 THEN 'GİRİŞ' ELSE 'ÇIKIŞ' END AS YON " +
                    "FROM [" + forzaDb + "]..Inventories I WITH (NOLOCK) " +
                    "INNER JOIN [" + forzaDb + "]..Products P WITH (NOLOCK) ON P.Id=I.ProductId " +
                    "LEFT JOIN [" + forzaDb + "]..Documents D WITH (NOLOCK) ON D.Id=I.DocumentId " +
                    "LEFT JOIN [" + forzaDb + "]..DocumentTypes DT WITH (NOLOCK) ON DT.Id=D.DocumentTypeId " +
                    "WHERE P.Code='" + kodEsc + "' AND I.Status=1 ORDER BY I.Date");

                HashSet<string> forzaEvraklar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (dtForza != null) foreach (DataRow r in dtForza.Rows) forzaEvraklar.Add(Convert.ToString(r["EVRAKNO"]).Trim());

                List<string> eksikBelgeler = new List<string>();
                if (dtVega != null)
                {
                    foreach (DataRow r in dtVega.Rows)
                    {
                        string ev = Convert.ToString(r["EVRAKNO"]).Trim();
                        string iz = Convert.ToString(r["IZAHAT"]).Trim();
                        if (!string.IsNullOrEmpty(ev) && !forzaEvraklar.Contains(ev))
                            eksikBelgeler.Add("Evrak: " + ev + " (İzahat=" + iz + ", Tarih=" + r["TARIH"] + ")");
                    }
                }
                if (eksikBelgeler.Count > 0)
                    teshis.AppendLine("❌ Forza'da eksik bulunan belgeler (" + eksikBelgeler.Count + " adet): " + string.Join(" | ", eksikBelgeler.GetRange(0, Math.Min(10, eksikBelgeler.Count))));
                else if (dtVega != null && dtForza != null && dtVega.Rows.Count == dtForza.Rows.Count)
                    teshis.AppendLine("ℹ️ Belge sayıları eşit (" + dtVega.Rows.Count + "). Fark, Vega'da belge kesildikten sonra değiştirilen birim çarpanından (KUTU/PAKET) kaynaklanıyor olabilir.");
                else
                    teshis.AppendLine("ℹ️ Vega satır sayısı: " + (dtVega != null ? dtVega.Rows.Count : 0) + " | Forza satır sayısı: " + (dtForza != null ? dtForza.Rows.Count : 0));
            }
            else if (modul.IndexOf("Cari", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                dtVega = SqlIslemleri.VerileriTabloyaDoldur(
                    "SELECT H.IZAHAT, COUNT(*) AS ADET, CAST(SUM(ISNULL(H.BORC,0)) AS DECIMAL(18,2)) AS BORC, CAST(SUM(ISNULL(H.ALACAK,0)) AS DECIMAL(18,2)) AS ALACAK, CAST(SUM(ISNULL(H.BORC,0)-ISNULL(H.ALACAK,0)) AS DECIMAL(18,2)) AS NET " +
                    "FROM [" + vegaDb + "]..[" + firma + donem + "TBLCARIHAREKETLERI] H WITH (NOLOCK) " +
                    "INNER JOIN [" + vegaDb + "]..[" + firma + "TBLCARI] C WITH (NOLOCK) ON C.IND=H.FIRMANO " +
                    "WHERE C.FIRMAKODU='" + kodEsc + "' GROUP BY H.IZAHAT ORDER BY H.IZAHAT");

                dtForza = SqlIslemleri.VerileriTabloyaDoldur(
                    "SELECT 'Belge' AS KAYNAK, ISNULL(DT.Name,'') AS BELGETIPI, COUNT(*) AS ADET, CAST(SUM(D.GrandTotal) AS DECIMAL(18,2)) AS TUTAR " +
                    "FROM [" + forzaDb + "]..Documents D WITH (NOLOCK) INNER JOIN [" + forzaDb + "]..Customers C WITH (NOLOCK) ON C.Id=D.CustomerId LEFT JOIN [" + forzaDb + "]..DocumentTypes DT WITH (NOLOCK) ON DT.Id=D.DocumentTypeId " +
                    "WHERE D.Status=1 AND C.CustomerNumber='" + kodEsc + "' GROUP BY DT.Name " +
                    "UNION ALL " +
                    "SELECT 'Ödeme/Bordro' AS KAYNAK, ISNULL(DT.Name,'') AS BELGETIPI, COUNT(*) AS ADET, CAST(SUM(PD.Amount) AS DECIMAL(18,2)) AS TUTAR " +
                    "FROM [" + forzaDb + "]..PaymentDetails PD WITH (NOLOCK) INNER JOIN [" + forzaDb + "]..Payments P WITH (NOLOCK) ON P.Id=PD.PaymentId INNER JOIN [" + forzaDb + "]..Customers C WITH (NOLOCK) ON C.Id=PD.CustomerId LEFT JOIN [" + forzaDb + "]..DocumentTypes DT WITH (NOLOCK) ON DT.Id=P.DocumentTypeId " +
                    "WHERE P.Status=1 AND PD.Status=1 AND C.CustomerNumber='" + kodEsc + "' GROUP BY DT.Name");

                teshis.AppendLine("🔍 Sol tabloda Vega İzahat dağılımını, sağ tabloda Forza Belge/Bordro dağılımını karşılaştırarak eksik veya tutarı farklı izahatı doğrudan görebilirsiniz.");
            }
            else if (modul.IndexOf("Banka", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                dtVega = SqlIslemleri.VerileriTabloyaDoldur(
                    "SELECT H.IZAHAT, COUNT(*) AS ADET, CAST(SUM(ISNULL(H.BORC,0)) AS DECIMAL(18,2)) AS BORC, CAST(SUM(ISNULL(H.ALACAK,0)) AS DECIMAL(18,2)) AS ALACAK " +
                    "FROM [" + vegaDb + "]..[" + firma + donem + "TBLBANKAHAREKETLERI] H WITH (NOLOCK) " +
                    "INNER JOIN [" + vegaDb + "]..[" + firma + "TBLBANKALAR] B WITH (NOLOCK) ON B.IND=H.BANKANO " +
                    "WHERE B.KOD='" + kodEsc + "' GROUP BY H.IZAHAT ORDER BY H.IZAHAT");

                dtForza = SqlIslemleri.VerileriTabloyaDoldur(
                    "SELECT ISNULL(DT.Name,'') AS BELGETIPI, COUNT(*) AS ADET, CAST(SUM(PD.Amount) AS DECIMAL(18,2)) AS TUTAR " +
                    "FROM [" + forzaDb + "]..PaymentDetails PD WITH (NOLOCK) INNER JOIN [" + forzaDb + "]..Payments P WITH (NOLOCK) ON P.Id=PD.PaymentId INNER JOIN [" + forzaDb + "]..BankAccounts BA WITH (NOLOCK) ON BA.Id=PD.BankAccountId LEFT JOIN [" + forzaDb + "]..DocumentTypes DT WITH (NOLOCK) ON DT.Id=P.DocumentTypeId " +
                    "WHERE P.Status=1 AND PD.Status=1 AND BA.BankAccountName='" + kodEsc + "' GROUP BY DT.Name");

                teshis.AppendLine("🔍 Banka hareketlerinde sol tablo Vega (İzahat), sağ tablo Forza (Bordro Tipi) toplamlarını gösterir.");
            }
            else
            {
                teshis.AppendLine("ℹ️ Modül: " + modul + " | Kod: " + kod + " | Durum: " + durum);
            }

            Form frm = new Form();
            frm.Text = "Fark Detay & Teşhis Raporu — [" + modul + "] " + kod + " (" + tanim + ")";
            frm.Size = new Size(1060, 620);
            frm.StartPosition = FormStartPosition.CenterParent;
            frm.BackColor = Color.FromArgb(248, 250, 252);

            Label lblTop = new Label();
            lblTop.Dock = DockStyle.Top;
            lblTop.Height = 68;
            lblTop.Padding = new Padding(12, 8, 12, 8);
            lblTop.BackColor = Color.FromArgb(254, 242, 242);
            lblTop.ForeColor = Color.FromArgb(153, 27, 27);
            lblTop.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            lblTop.Text = "Kod: " + kod + "  |  Vega: " + vegaVal + "  |  Forza: " + forzaVal + "  |  Fark: " + farkVal + "  |  Durum: " + durum + "\r\n" + teshis.ToString().Trim();

            SplitContainer sc = new SplitContainer();
            sc.Dock = DockStyle.Fill;
            sc.SplitterDistance = 515;

            DataGridView gVega = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White, DataSource = dtVega };
            DataGridView gForza = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = Color.White, DataSource = dtForza };

            Label lV = new Label { Text = "  VEGA / ARCTOS KAYITLARI", Dock = DockStyle.Top, Height = 26, BackColor = Color.FromArgb(30, 64, 175), ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
            Label lF = new Label { Text = "  FORZA KAYITLARI", Dock = DockStyle.Top, Height = 26, BackColor = Color.FromArgb(22, 163, 74), ForeColor = Color.White, Font = new Font("Segoe UI", 9f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };

            sc.Panel1.Controls.Add(gVega);
            sc.Panel1.Controls.Add(lV);
            sc.Panel2.Controls.Add(gForza);
            sc.Panel2.Controls.Add(lF);

            frm.Controls.Add(sc);
            frm.Controls.Add(lblTop);
            frm.ShowDialog(this);
        }

        // ═══════════════════════════════════════════════════════════════════════
        // ⚡ HIZLI TOPLU SQL (SET-BASED BATCH 50.000) MOTORU
        // Eski yapiya dokunmadan, sadece chkHizliTopluSql isaretliyken calisir.
        // ═══════════════════════════════════════════════════════════════════════
        private CheckBox chkHizliTopluSql;

        private void InitializeHizliTopluSqlArayuzu()
        {
            try
            {
                if (rbAktarimSql == null || rbAktarimSql.Parent == null) return;
                if (chkHizliTopluSql != null) return;

                chkHizliTopluSql = new CheckBox();
                chkHizliTopluSql.Name = "chkHizliTopluSql";
                chkHizliTopluSql.Text = "⚡ Hızlı Aktarım";
                chkHizliTopluSql.AutoSize = true;
                chkHizliTopluSql.Checked = false;
                chkHizliTopluSql.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
                chkHizliTopluSql.ForeColor = Color.FromArgb(180, 83, 9);
                Control hedefParent = rbAktarimSql.Parent.Parent ?? rbAktarimSql.Parent;
                chkHizliTopluSql.Location = new Point(rbAktarimSql.Parent.Right - 185, rbAktarimSql.Parent.Bottom + 4);
                hedefParent.Controls.Add(chkHizliTopluSql);
                chkHizliTopluSql.BringToFront();

                ToolTip tt = new ToolTip();
                tt.SetToolTip(chkHizliTopluSql, "Milyonluk veritabanları için Belgeler, Depo Hareket Fişi ve Cari Bordroları 50.000'er paketler halinde doğrudan SQL içinde (ayrı ayrı belge olarak) 100x hızlı aktarır.");

                GitHubGuncelleme.GuncellemeKontrolEtAsync(this, true);
            }
            catch { }
        }

        private void ForzaLogTemizleVeSimpleYap(string forzaDb, bool sadeceShrink)
        {
            if (string.IsNullOrWhiteSpace(forzaDb)) return;
            try
            {
                string dbEsc = forzaDb.Replace("]", "]]");
                string sql = @"
DECLARE @db NVARCHAR(128) = N'" + forzaDb.Replace("'", "''") + @"';
" + (sadeceShrink ? "" : @"
IF EXISTS (SELECT 1 FROM sys.databases WHERE name = @db AND recovery_model_desc <> 'SIMPLE')
BEGIN
    ALTER DATABASE [" + dbEsc + @"] SET RECOVERY SIMPLE WITH NO_WAIT;
END
") + @"
USE [" + dbEsc + @"];
CHECKPOINT;
DECLARE @logFile NVARCHAR(128);
SELECT TOP 1 @logFile = name FROM sys.database_files WHERE type = 1;
IF @logFile IS NOT NULL
BEGIN
    DBCC SHRINKFILE (@logFile, 64) WITH NO_INFOMSGS;
END";
                CalistirBatchSql(sql, 120);
                if (!sadeceShrink)
                    LogEkle("  🧹 [Log Koruması] '" + forzaDb + "' SIMPLE moda alındı ve Transaction Log temizlendi.", Color.FromArgb(15, 118, 110), true);
            }
            catch (Exception ex)
            {
                if (!sadeceShrink)
                    LogEkle("  ℹ️ [Log Koruması] Otomatik log temizleme atlandı (Yetki/Durum: " + ex.Message + ")", Color.FromArgb(100, 116, 139), true);
            }
        }

        private int CalistirBatchSql(string sql, int timeoutSec = 600)
        {
            string cs = baglantiCumlesi != null ? baglantiCumlesi.Replace("\\", "") : "";
            using (System.Data.SqlClient.SqlConnection conn = new System.Data.SqlClient.SqlConnection(cs))
            {
                conn.Open();
                using (System.Data.SqlClient.SqlCommand cmd = new System.Data.SqlClient.SqlCommand(sql, conn))
                {
                    cmd.CommandTimeout = timeoutSec;
                    object res = cmd.ExecuteScalar();
                    return res != null && res != DBNull.Value ? Convert.ToInt32(res) : 0;
                }
            }
        }

        private void DepoHareketFisiTopluSqlBatch(string firma, string donem)
        {
            string vegaDb = comboBox2.Text;
            string forzaDb = comboBox1.Text;
            string strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");

            try { SqlIslemleri.InsertUpdateDeleteYap("USE [" + vegaDb + "] IF OBJECT_ID('" + firma + donem + "TBLDEPOHARBASLIK', 'U') IS NOT NULL AND COL_LENGTH('" + firma + donem + "TBLDEPOHARBASLIK', 'FORZA') IS NULL ALTER TABLE [" + firma + donem + "TBLDEPOHARBASLIK] ADD FORZA BIT DEFAULT 0"); } catch { }

            string docTypeCik = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..DocumentTypes WHERE ShortName='DepÇık' OR Name='Depo Çıkış'");
            if (string.IsNullOrEmpty(docTypeCik)) { LogEkle("  ⚠️ [Batch] 'Depo Çıkış' (DepÇık) belge tipi bulunamadı.", Color.FromArgb(217, 119, 6), true); return; }

            string defBranch = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Branches WHERE Status=1");
            string defCashier = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Cashiers WHERE Status=1");
            string defCur = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..CurrencyUnits WHERE Name='TRY'");
            string busId = !string.IsNullOrEmpty(__firmaind) ? __firmaind : SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..Businesses WHERE Code='" + comboBox5.Text.Replace("'", "") + "'");
            ForzaLogTemizleVeSimpleYap(forzaDb, false);

            int toplam = 0, tur = 0;
            while (true)
            {
                tur++;
                string sql = @"
SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('tempdb..#StageDH') IS NOT NULL DROP TABLE #StageDH;
SELECT TOP (50000)
    B.IND AS VegaInd,
    NEWID() AS DocId,
    ISNULL(B.BELGENO,'') AS BelgeNo,
    B.TARIH AS Tarih,
    ISNULL(B.KUR,1) AS Kur,
    ISNULL(B.TUTAR,0) AS Tutar,
    ISNULL(D1.DEPOKODU,'MERKEZ') AS CikisDepo,
    ISNULL(D2.DEPOKODU,'MERKEZ') AS HedefDepo,
    W1.Id AS CikisDepoId,
    W2.Id AS HedefDepoId
INTO #StageDH
FROM [" + vegaDb + @"]..[" + firma + donem + @"TBLDEPOHARBASLIK] B WITH (NOLOCK)
LEFT JOIN [" + vegaDb + @"]..[" + firma + @"TBLDEPOLAR] D1 WITH (NOLOCK) ON D1.IND=B.DEPO
LEFT JOIN [" + vegaDb + @"]..[" + firma + @"TBLDEPOLAR] D2 WITH (NOLOCK) ON D2.IND=B.HAREKETDEPOSU
INNER JOIN (SELECT Name, CAST(MAX(CAST(Id AS NVARCHAR(36))) AS UNIQUEIDENTIFIER) AS Id FROM [" + forzaDb + @"]..Warehouses GROUP BY Name) W1 ON W1.Name=ISNULL(D1.DEPOKODU,'MERKEZ')
INNER JOIN (SELECT Name, CAST(MAX(CAST(Id AS NVARCHAR(36))) AS UNIQUEIDENTIFIER) AS Id FROM [" + forzaDb + @"]..Warehouses GROUP BY Name) W2 ON W2.Name=ISNULL(D2.DEPOKODU,'MERKEZ')
LEFT JOIN [" + forzaDb + @"]..Documents EX ON EX.Status=1 AND EX.DocumentTypeId='" + docTypeCik + @"' AND EX.SpecialCode5='DH_' + CAST(B.IND AS NVARCHAR(30))
WHERE B.TARIH >= '" + strStartDate + @"' AND ISNULL(B.FORZA,0)=0 AND ISNULL(B.IPTAL,0)=0 AND EX.Id IS NULL
ORDER BY B.TARIH, B.IND;

DECLARE @cnt INT = (SELECT COUNT(*) FROM #StageDH);
IF @cnt > 0
BEGIN
    CREATE CLUSTERED INDEX IX_SDH_Vega ON #StageDH(VegaInd);
    CREATE INDEX IX_SDH_Doc ON #StageDH(DocId);

    INSERT INTO [" + forzaDb + @"]..Documents ([Id],[DocumentTypeId],[Number],[Date],[CustomerId],[CustomerAddressId],[CustomerName],[BranchId],[CashierId],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[SubDiscount1],[SubDiscount2],[SubDiscount3],[SubDiscount4],[SubTotal],[RowDiscountTotal],[SubDiscountTotal],[DiscountTotal],[MidTotal],[SpecialCommunicationTaxTotal],[ExciseTaxTotal],[ValueAddedTaxTotal],[ValueAddedTaxDiscount],[GrandTotal],[SpecialExpenseAmountTotal],[SpecialDiscountAmountTotal],[IsEWaybill],[EWaybillId],[EWaybillStatus],[IsEBill],[EBillId],[EBillStatus],[IsETrade],[ETradeStatus],[BusinessId],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IntegrationStatusType],[EBillResponseId],[EBillResponse],[EWaybillResponseId],[EWaybillResponse],[ETradeResponseId],[ETradeResponse],[WarehouseTransactionId],[IsPrinted],[IsWriteToStock],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])
    SELECT S.DocId,'" + docTypeCik + @"',S.BelgeNo,S.Tarih,'00000000-0000-0000-0000-000000000000','00000000-0000-0000-0000-000000000000',NULL,'" + defBranch + @"','" + defCashier + @"','00000000-0000-0000-0000-000000000000','" + _forzakullaniciind + @"',LEFT(S.CikisDepo,50),LEFT(S.HedefDepo,50),'','','DH_'+CAST(S.VegaInd AS NVARCHAR(30)),0,0,0,0,S.Tutar,0,0,0,S.Tutar,0,0,0,0,S.Tutar,0,0,0,'00000000-0000-0000-0000-000000000000',1,0,'00000000-0000-0000-0000-000000000000',1,0,1,'" + busId + @"','" + defCur + @"',S.Tutar,S.Kur,2,'00000000-0000-0000-0000-000000000000',0,'00000000-0000-0000-0000-000000000000',0,'00000000-0000-0000-0000-000000000000',1,NEWID(),0,1,0,'" + _forzakullaniciind + @"',GETDATE(),'" + _forzakullaniciind + @"',GETDATE(),1
    FROM #StageDH S;

    INSERT INTO [" + forzaDb + @"]..DocumentDetails ([VoucherId],[WaybillId],[BillId],[RowNumber],[ProductType],[ProductId],[ParentId],[ProductName],[Description1],[Description2],[Quantity],[ProductUnitId],[PurchasePrice],[ValueAddedTaxFreePrice],[ValueAddedTaxFreeAmount],[Discount1],[Discount2],[Discount3],[Discount4],[Discount5],[Discount6],[Discount7],[Discount8],[Discount9],[Discount10],[DiscountAmountTotal],[SubDiscountTotalOnRow],[DiscountedAmount],[SpecialCommunicationTaxRate],[SpecialCommunicationTaxAmount],[ExciseTaxRate],[ExciseTaxAmount],[ValueAddedTaxBase],[ValueAddedTaxRate],[ValueAddedTaxAmount],[ValueAddedTaxExemptionRateId],[ValueAddedTaxDiscount],[RowAmount],[SpecialExpenseAmount],[SpecialDiscountAmount],[CostAmount],[UnitCost],[ProjectId],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[IsValueAddedTax],[ApplyExemption],[NumberLine],[IsWithholding],[WithholdingRate],[WithholdingAmount],[GvsTopjRate],[KvsTopajRate],[ExchangeRegistrationRate],[RangeFundRate],[StampTaxRate],[QuantityMF],[QuantityGM],[PurchasePriceWithTax],[Cost],[CostWithVat],[CostCurrency],[CostCurrencyWithVat],[CostCurrencyRate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[WarehouseId],[TargetWarehouseId])
    SELECT S.DocId,'00000000-0000-0000-0000-000000000000','00000000-0000-0000-0000-000000000000',ISNULL(HR.SATIRNO,0),0,P.Id,'00000000-0000-0000-0000-000000000000',LEFT(ISNULL(HR.MALINCINSI,''),200),LEFT(ISNULL(HR.ACIKLAMA,''),200),'',ISNULL(HR.MIKTAR,0),PU.Id,ISNULL(HR.FIYATI,0),ISNULL(HR.FIYATI,0),ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),0,0,0,0,0,0,0,0,0,0,0,0,ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),0,0,0,0,ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),0,0,'00000000-0000-0000-0000-000000000000',0,ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),0,0,0,0,'00000000-0000-0000-0000-000000000000','" + defCur + @"',ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB',ISNULL(HR.MIKTAR,0)*ISNULL(HR.FIYATI,0),S.Kur,S.Kur,0,0,0,0,0,0,0,0,0,0,0,ISNULL(HR.MIKTAR,0),ISNULL(HR.MIKTAR,0),ISNULL(HR.FIYATI,0),0,0,0,0,0,'" + _forzakullaniciind + @"',GETDATE(),'" + _forzakullaniciind + @"',GETDATE(),1,S.CikisDepoId,S.HedefDepoId
    FROM #StageDH S
    INNER JOIN [" + vegaDb + @"]..[" + firma + donem + @"TBLDEPOHARHAREKET] HR WITH (NOLOCK) ON HR.EVRAKNO=S.VegaInd
    INNER JOIN [" + vegaDb + @"]..[" + firma + @"TBLSTOKLAR] ST WITH (NOLOCK) ON ST.IND=HR.STOKNO
    LEFT JOIN [" + vegaDb + @"]..[" + firma + @"TBLBIRIMLEREX] BR WITH (NOLOCK) ON BR.IND=HR.BIRIMEX
    INNER JOIN [" + forzaDb + @"]..Products P ON P.Code=REPLACE(ST.STOKKODU,CHAR(39),'')
    CROSS APPLY (SELECT TOP 1 PU1.Id FROM [" + forzaDb + @"]..ProductUnits PU1 INNER JOIN [" + forzaDb + @"]..Units U1 ON U1.Id=PU1.UnitId WHERE PU1.ProductId=P.Id AND U1.Name=ISNULL(BR.BIRIMADI,'ADET')) PU;

    INSERT INTO [" + forzaDb + @"]..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price])
    SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,ISNULL(pu.Factor,1),hr.Quantity*ISNULL(pu.Factor,1),0,S.CikisDepoId,S.Tarih,pu.UnitId,hr.VoucherId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,hr.PurchasePrice
    FROM [" + forzaDb + @"]..DocumentDetails hr
    INNER JOIN #StageDH S ON S.DocId=hr.VoucherId
    LEFT JOIN [" + forzaDb + @"]..ProductUnits pu ON pu.Id=hr.ProductUnitId;

    INSERT INTO [" + forzaDb + @"]..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price])
    SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,ISNULL(pu.Factor,1),hr.Quantity*ISNULL(pu.Factor,1),1,S.HedefDepoId,S.Tarih,pu.UnitId,hr.VoucherId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,hr.PurchasePrice
    FROM [" + forzaDb + @"]..DocumentDetails hr
    INNER JOIN #StageDH S ON S.DocId=hr.VoucherId
    LEFT JOIN [" + forzaDb + @"]..ProductUnits pu ON pu.Id=hr.ProductUnitId;

    UPDATE B SET FORZA=1 FROM [" + vegaDb + @"]..[" + firma + donem + @"TBLDEPOHARBASLIK] B INNER JOIN #StageDH S ON S.VegaInd=B.IND;
END
COMMIT TRAN;
SELECT @cnt;";

                int adet = CalistirBatchSql(sql);
                if (adet <= 0) break;
                toplam += adet;
                LogEkle("  ⚡ [Batch Depo Hareket #" + tur + "] " + adet + " belge aktarıldı (Toplam: " + toplam + ").", Color.FromArgb(37, 99, 235), true);
                if (tur % 5 == 0) ForzaLogTemizleVeSimpleYap(forzaDb, true);
                Application.DoEvents();
            }
            LogEkle("  ✔ [Batch] Depo Hareket Fişi tamamlandı: Toplam " + toplam + " belge.", Color.FromArgb(22, 163, 74), true);
        }

        private void CariBordroTopluSqlBatch(string firma, string donem)
        {
            string vegaDb = comboBox2.Text;
            string forzaDb = comboBox1.Text;
            string strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");

            string defBranch = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Branches WHERE Status=1");
            string defCashier = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Cashiers WHERE Status=1");
            string defCur = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..CurrencyUnits WHERE Name='TRY'");
            string busId = !string.IsNullOrEmpty(__firmaind) ? __firmaind : SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..Businesses WHERE Code='" + comboBox5.Text.Replace("'", "") + "'");

            string dtGir = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..DocumentTypes WHERE Status=1 AND ShortName='CarGir'");
            string dtCik = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..DocumentTypes WHERE Status=1 AND ShortName='CarÇık'");
            string dtHavGir = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..DocumentTypes WHERE Status=1 AND ShortName='HavGir'");
            string dtHavCik = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..DocumentTypes WHERE Status=1 AND ShortName='HavÇık'");
            if (string.IsNullOrEmpty(dtHavGir)) dtHavGir = dtGir;
            if (string.IsNullOrEmpty(dtHavCik)) dtHavCik = dtCik;
            ForzaLogTemizleVeSimpleYap(forzaDb, false);

            int toplam = 0, tur = 0;
            while (true)
            {
                tur++;
                string sql = @"
SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('tempdb..#StagePay') IS NOT NULL DROP TABLE #StagePay;
SELECT TOP (50000)
    H.IND AS VegaInd,
    NEWID() AS PayId,
    ISNULL(H.EVRAKNO,'') AS EvrakNo,
    H.TARIH AS Tarih,
    H.IZAHAT AS Izahat,
    ISNULL(H.BORC,0) + ISNULL(H.ALACAK,0) AS Tutar,
    ISNULL(NULLIF(H.KUR,0),1) AS Kur,
    C.Id AS CustomerId,
    CAR.FIRMAKODU AS FirmaKodu,
    ISNULL(CU.Id, '" + defCur + @"') AS CurrencyId,
    CASE
        WHEN H.IZAHAT=83 THEN '" + dtHavGir + @"'
        WHEN H.IZAHAT=84 THEN '" + dtHavCik + @"'
        WHEN ISNULL(H.ALACAK,0) > 0 THEN '" + dtGir + @"'
        ELSE '" + dtCik + @"'
    END AS DocTypeId
INTO #StagePay
FROM [" + vegaDb + @"]..[" + firma + donem + @"TBLCARIHAREKETLERI] H WITH (NOLOCK)
INNER JOIN [" + vegaDb + @"]..[" + firma + @"TBLCARI] CAR WITH (NOLOCK) ON CAR.IND=H.FIRMANO
INNER JOIN [" + forzaDb + @"]..Customers C ON C.CustomerNumber=CAR.FIRMAKODU
LEFT JOIN [" + forzaDb + @"]..CurrencyUnits CU ON CU.Name = CASE WHEN H.PARABIRIMI='$' THEN 'USD' WHEN H.PARABIRIMI='€' THEN 'EUR' ELSE 'TRY' END
LEFT JOIN [" + forzaDb + @"]..Payments EX ON EX.Status=1 AND EX.SpecialCode5='CB_' + CAST(H.IND AS NVARCHAR(30))
WHERE H.IZAHAT IN (11,12,13,14,18,19,25,83,84,90,126,127,136,147) AND H.TARIH >= '" + strStartDate + @"' AND ISNULL(H.FORZA,0)=0 AND (ISNULL(H.BORC,0)+ISNULL(H.ALACAK,0))>0 AND EX.Id IS NULL
ORDER BY H.TARIH, H.IND;

DECLARE @cnt INT = (SELECT COUNT(*) FROM #StagePay);
IF @cnt > 0
BEGIN
    INSERT INTO [" + forzaDb + @"]..Payments ([Id],[DocumentTypeId],[PayNumber],[Date],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[BusinessId],[BranchId],[GrandTotal],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IsLocked],[DocumentId],[PaymentId],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[Description1],[Description2])
    SELECT S.PayId,S.DocTypeId,LEFT(S.EvrakNo,50),S.Tarih,'00000000-0000-0000-0000-000000000000','" + __userind + @"','','','','','CB_'+CAST(S.VegaInd AS NVARCHAR(30)),'" + busId + @"','" + defBranch + @"',S.Tutar,S.CurrencyId,S.Tutar/S.Kur,S.Kur,NULL,NULL,NULL,1,'" + _forzakullaniciind + @"',GETDATE(),'" + _forzakullaniciind + @"',GETDATE(),1,'IZAHAT '+CAST(S.Izahat AS NVARCHAR(10)),''
    FROM #StagePay S;

    INSERT INTO [" + forzaDb + @"]..PaymentDetails ([PaymentId],[Description1],[Description2],[Amount],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[ProjectId],[CashierId],[CustomerId],[CustomerName],[PaymentType],[TrackKey],[MaturityDate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[BankAccountId],[BankCardContractDetailId])
    SELECT S.PayId,'IZAHAT '+CAST(S.Izahat AS NVARCHAR(10)),'',S.Tutar,S.CurrencyId,S.Tutar/S.Kur,'00000000-0000-0000-0000-000000000000',S.Tutar/S.Kur,S.Kur,S.Kur,'00000000-0000-0000-0000-000000000000','" + defCashier + @"',S.CustomerId,LEFT(S.FirmaKodu,100),1,'00000000-0000-0000-0000-000000000000',S.Tarih,'" + _forzakullaniciind + @"',GETDATE(),'" + _forzakullaniciind + @"',GETDATE(),1,'00000000-0000-0000-0000-000000000000','00000000-0000-0000-0000-000000000000'
    FROM #StagePay S;

    UPDATE H SET FORZA=1 FROM [" + vegaDb + @"]..[" + firma + donem + @"TBLCARIHAREKETLERI] H INNER JOIN #StagePay S ON S.VegaInd=H.IND;
END
COMMIT TRAN;
SELECT @cnt;";

                int adet = CalistirBatchSql(sql);
                if (adet <= 0) break;
                toplam += adet;
                LogEkle("  ⚡ [Batch Cari Bordro #" + tur + "] " + adet + " kayıt aktarıldı (Toplam: " + toplam + ").", Color.FromArgb(37, 99, 235), true);
                if (tur % 5 == 0) ForzaLogTemizleVeSimpleYap(forzaDb, true);
                Application.DoEvents();
            }
            LogEkle("  ✔ [Batch] Cari Bordro tamamlandı: Toplam " + toplam + " kayıt.", Color.FromArgb(22, 163, 74), true);
        }

        private void BelgelerTopluSqlBatch(string firma, string donem)
        {
            string vegaDb = comboBox2.Text;
            string forzaDb = comboBox1.Text;
            string strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");

            string defBranch = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Branches WHERE Status=1");
            string defCashier = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Cashiers WHERE Status=1");
            string defCur = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..CurrencyUnits WHERE Name='TRY'");
            string busId = !string.IsNullOrEmpty(__firmaind) ? __firmaind : SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..Businesses WHERE Code='" + comboBox5.Text.Replace("'", "") + "'");

            // Her kaynak tablo grubu icin 10.000'lik atomik batch calistir
            ForzaLogTemizleVeSimpleYap(forzaDb, false);
            string[][] gruplar = new string[][]
            {
                new string[] { "TBLSATFAT", "21,23,46,101,102", "BILL", "FIYATI" },
                new string[] { "TBLALFAT", "20,22,30,45,103,104,165", "BILL", "AFIYATI" },
                new string[] { "TBLSATIRS", "27,29", "WAYBILL", "FIYATI" },
                new string[] { "TBLALIRS", "26,28", "WAYBILL", "AFIYATI" },
                new string[] { "TBLSTKGIR", "32,34", "VOUCHER", "AFIYATI" },
                new string[] { "TBLSTKCIK", "31,33,35,104", "VOUCHER", "FIYATI" },
                new string[] { "TBLSAYIMGIRIS", "93", "VOUCHER", "AFIYATI" },
                new string[] { "TBLSAYIMCIKIS", "94", "VOUCHER", "FIYATI" },
                new string[] { "TBLS", "96,97", "VOUCHER", "FIYATI" }
            };

            int genelToplam = 0;
            foreach (string[] g in gruplar)
            {
                string tbl = g[0], tipler = g[1], linkKolon = g[2], fiyatKolon = g[3];
                string billExpr = linkKolon == "BILL" ? "S.DocId" : "'00000000-0000-0000-0000-000000000000'";
                string wayExpr  = linkKolon == "WAYBILL" ? "S.DocId" : "'00000000-0000-0000-0000-000000000000'";
                string vouExpr  = linkKolon == "VOUCHER" ? "S.DocId" : "'00000000-0000-0000-0000-000000000000'";
                string invJoin  = linkKolon == "BILL" ? "hr.BillId=S.DocId" : (linkKolon == "WAYBILL" ? "hr.WaybillId=S.DocId" : "hr.VoucherId=S.DocId");

                int tur = 0;
                while (true)
                {
                    tur++;
                    string sql = @"
SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('tempdb..#StageDocs') IS NOT NULL DROP TABLE #StageDocs;
SELECT TOP (10000)
    B.IND AS VegaInd,
    NEWID() AS DocId,
    B.BELGETIPI AS BelgeTipi,
    ISNULL(B.BELGENO,'') AS BelgeNo,
    ISNULL(B.CREDATE, B.TARIH) AS Tarih,
    C.Id AS CustomerId,
    ISNULL(W.Id, (SELECT TOP 1 Id FROM [" + forzaDb + @"]..Warehouses)) AS WarehouseId,
    ISNULL(CU.Id, '" + defCur + @"') AS CurrencyId,
    ISNULL(NULLIF(B.KUR,0),1) AS Kur,
    ISNULL(B.TUTAR,0) AS Tutar,
    CAST(0 AS DECIMAL(18,2)) AS TopKdv,
    ISNULL(B.STOKHAREKETEYAZ,1) AS StokYaz,
    ISNULL(B.CARIHAREKETEYAZ,1) AS CariYaz,
    DT.Id AS DocTypeId,
    DT.IsInput AS IsInput
INTO #StageDocs
FROM [" + vegaDb + @"]..[" + firma + donem + tbl + @"BASLIK] B WITH (NOLOCK)
INNER JOIN [" + vegaDb + @"]..[" + firma + @"TBLCARI] CAR WITH (NOLOCK) ON CAR.IND=B.FIRMANO
INNER JOIN [" + forzaDb + @"]..Customers C ON C.CustomerNumber=REPLACE(ISNULL(CAR.FIRMAKODU,''),CHAR(39),'')
LEFT JOIN [" + vegaDb + @"]..[" + firma + @"TBLDEPOLAR] DEP WITH (NOLOCK) ON DEP.IND=B.DEPO
LEFT JOIN (SELECT Name, CAST(MAX(CAST(Id AS NVARCHAR(36))) AS UNIQUEIDENTIFIER) AS Id FROM [" + forzaDb + @"]..Warehouses GROUP BY Name) W ON W.Name=ISNULL(NULLIF(REPLACE(DEP.DEPOKODU,CHAR(39),''),''),'MERKEZ')
LEFT JOIN [" + forzaDb + @"]..CurrencyUnits CU ON CU.Name = CASE WHEN B.PARABIRIMI='$' THEN 'USD' WHEN B.PARABIRIMI='€' THEN 'EUR' ELSE 'TRY' END
INNER JOIN [" + forzaDb + @"]..DocumentTypes DT ON DT.Status=1 AND DT.ShortName = CASE B.BELGETIPI
    WHEN 20 THEN 'AlFat' WHEN 21 THEN 'SatFat' WHEN 22 THEN 'Alİade' WHEN 23 THEN 'SatIade'
    WHEN 26 THEN 'Alİrs' WHEN 27 THEN 'Satİrs' WHEN 28 THEN 'Alİrsİade' WHEN 29 THEN 'Satİrsİade'
    WHEN 30 THEN 'GidFat' WHEN 31 THEN 'StkÇık' WHEN 32 THEN 'StkGir' WHEN 33 THEN 'StkÇık'
    WHEN 34 THEN 'StkGirİade' WHEN 35 THEN 'StkÇıkİade' WHEN 45 THEN 'AlFat' WHEN 46 THEN 'SatFat'
    WHEN 93 THEN 'SayGir' WHEN 94 THEN 'SayÇık' WHEN 96 THEN 'ÜrGir' WHEN 97 THEN 'ÜrÇık'
    WHEN 101 THEN 'SatFat' WHEN 102 THEN 'Alİade' WHEN 103 THEN 'AlFat' WHEN 104 THEN 'SatFat' WHEN 165 THEN 'GidFat'
    ELSE 'SatFat' END
WHERE B.TARIH >= '" + strStartDate + @"' AND B.BELGETIPI IN (" + tipler + @") AND ISNULL(B.FORZA,0)=0 AND ISNULL(B.IPTAL,0)=0
ORDER BY B.IND;

DECLARE @cnt INT = (SELECT COUNT(*) FROM #StageDocs);
IF @cnt > 0
BEGIN
    CREATE CLUSTERED INDEX IX_SD_Vega ON #StageDocs(VegaInd);
    CREATE INDEX IX_SD_Doc ON #StageDocs(DocId);

    INSERT INTO [" + forzaDb + @"]..Documents ([Id],[DocumentTypeId],[Number],[Date],[CustomerId],[CustomerAddressId],[CustomerName],[BranchId],[CashierId],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[SubDiscount1],[SubDiscount2],[SubDiscount3],[SubDiscount4],[SubTotal],[RowDiscountTotal],[SubDiscountTotal],[DiscountTotal],[MidTotal],[SpecialCommunicationTaxTotal],[ExciseTaxTotal],[ValueAddedTaxTotal],[ValueAddedTaxDiscount],[GrandTotal],[SpecialExpenseAmountTotal],[SpecialDiscountAmountTotal],[IsEWaybill],[EWaybillId],[EWaybillStatus],[IsEBill],[EBillId],[EBillStatus],[IsETrade],[ETradeStatus],[BusinessId],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IntegrationStatusType],[EBillResponseId],[EBillResponse],[EWaybillResponseId],[EWaybillResponse],[ETradeResponseId],[ETradeResponse],[WarehouseTransactionId],[IsPrinted],[IsWriteToStock],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])
    SELECT S.DocId,S.DocTypeId,LEFT(S.BelgeNo,50),S.Tarih,S.CustomerId,'00000000-0000-0000-0000-000000000000',NULL,'" + defBranch + @"','" + defCashier + @"','00000000-0000-0000-0000-000000000000','" + _forzakullaniciind + @"','','','','',CAST(S.VegaInd AS NVARCHAR(30)),0,0,0,0,S.Tutar-S.TopKdv,0,0,0,S.Tutar-S.TopKdv,0,0,S.TopKdv,0,S.Tutar,0,0,0,'00000000-0000-0000-0000-000000000000',1,0,'00000000-0000-0000-0000-000000000000',1,0,1,'" + busId + @"',S.CurrencyId,S.Tutar/S.Kur,S.Kur,2,'00000000-0000-0000-0000-000000000000',0,'00000000-0000-0000-0000-000000000000',0,'00000000-0000-0000-0000-000000000000',1,'00000000-0000-0000-0000-000000000000',0,S.StokYaz,S.CariYaz,'" + _forzakullaniciind + @"',GETDATE(),'" + _forzakullaniciind + @"',GETDATE(),1
    FROM #StageDocs S;

    INSERT INTO [" + forzaDb + @"]..DocumentDetails ([VoucherId],[WaybillId],[BillId],[RowNumber],[ProductType],[ProductId],[ParentId],[ProductName],[Description1],[Description2],[Quantity],[ProductUnitId],[PurchasePrice],[ValueAddedTaxFreePrice],[ValueAddedTaxFreeAmount],[Discount1],[Discount2],[Discount3],[Discount4],[Discount5],[Discount6],[Discount7],[Discount8],[Discount9],[Discount10],[DiscountAmountTotal],[SubDiscountTotalOnRow],[DiscountedAmount],[SpecialCommunicationTaxRate],[SpecialCommunicationTaxAmount],[ExciseTaxRate],[ExciseTaxAmount],[ValueAddedTaxBase],[ValueAddedTaxRate],[ValueAddedTaxAmount],[ValueAddedTaxExemptionRateId],[ValueAddedTaxDiscount],[RowAmount],[SpecialExpenseAmount],[SpecialDiscountAmount],[CostAmount],[UnitCost],[ProjectId],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[IsValueAddedTax],[ApplyExemption],[NumberLine],[IsWithholding],[WithholdingRate],[WithholdingAmount],[GvsTopjRate],[KvsTopajRate],[ExchangeRegistrationRate],[RangeFundRate],[StampTaxRate],[QuantityMF],[QuantityGM],[PurchasePriceWithTax],[Cost],[CostWithVat],[CostCurrency],[CostCurrencyWithVat],[CostCurrencyRate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[WarehouseId],[TargetWarehouseId])
    SELECT " + vouExpr + @"," + wayExpr + @"," + billExpr + @",ISNULL(HR.SATIRNO,0),0,P.Id,'00000000-0000-0000-0000-000000000000',LEFT(ISNULL(HR.MALINCINSI,''),200),LEFT(ISNULL(HR.ACIKLAMA,''),200),'',ISNULL(HR.MIKTAR,0),PU.Id,ISNULL(HR." + fiyatKolon + @",0)/ISNULL(NULLIF(HR.KUR,0),1),ISNULL(HR." + fiyatKolon + @",0),ISNULL(HR.MIKTAR,0)*ISNULL(HR." + fiyatKolon + @",0),ISNULL(HR.ISK1,0),ISNULL(HR.ISK2,0),ISNULL(HR.ISK3,0),ISNULL(HR.ISK4,0),ISNULL(HR.ISK5,0),ISNULL(HR.ISK6,0),0,0,0,0,0,0,ISNULL(HR.GERCEKTOPLAM,0),ISNULL(HR.OIV,0),0,ISNULL(HR.OTV,0),0,ISNULL(HR.GERCEKTOPLAM,0),ISNULL(HR.KDV,0),(ISNULL(HR.GERCEKTOPLAM,0)*ISNULL(HR.KDV,0))/100.0,'00000000-0000-0000-0000-000000000000',0,ISNULL(HR.GERCEKTOPLAM,0)+((ISNULL(HR.GERCEKTOPLAM,0)*ISNULL(HR.KDV,0))/100.0),ISNULL(HR.MASRAF,0),ISNULL(HR.INDIRIM,0),ISNULL(HR.GERCEKTOPLAM,0),ISNULL(HR.GERCEKTOPLAM,0),'00000000-0000-0000-0000-000000000000',S.CurrencyId,ISNULL(HR.GERCEKTOPLAM,0)/ISNULL(NULLIF(HR.KUR,0),1),'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB',ISNULL(HR.GERCEKTOPLAM,0),ISNULL(NULLIF(HR.KUR,0),1),ISNULL(NULLIF(HR.KUR,0),1),0,0,0,0,0,0,0,0,0,0,0,ISNULL(HR.MIKTAR,0),ISNULL(HR.MIKTAR,0),(ISNULL(HR." + fiyatKolon + @",0)*(1+CAST(ISNULL(HR.KDV,0) AS FLOAT)/100.0))/ISNULL(NULLIF(HR.KUR,0),1),0,0,0,0,0,'" + _forzakullaniciind + @"',GETDATE(),'" + _forzakullaniciind + @"',GETDATE(),1,S.WarehouseId,S.WarehouseId
    FROM #StageDocs S
    INNER JOIN [" + vegaDb + @"]..[" + firma + donem + tbl + @"HAREKET] HR WITH (NOLOCK) ON HR.EVRAKNO=S.VegaInd
    INNER JOIN [" + vegaDb + @"]..[" + firma + @"TBLSTOKLAR] ST WITH (NOLOCK) ON ST.IND=HR.STOKNO
    LEFT JOIN [" + vegaDb + @"]..[" + firma + @"TBLBIRIMLEREX] BR WITH (NOLOCK) ON BR.IND=HR.BIRIMEX
    INNER JOIN [" + forzaDb + @"]..Products P ON P.Code=REPLACE(ST.STOKKODU,CHAR(39),'')
    CROSS APPLY (SELECT TOP 1 PU1.Id FROM [" + forzaDb + @"]..ProductUnits PU1 INNER JOIN [" + forzaDb + @"]..Units U1 ON U1.Id=PU1.UnitId WHERE PU1.ProductId=P.Id AND U1.Name=ISNULL(BR.BIRIMADI,'ADET')) PU
    WHERE ISNULL(HR.KUR,0) <> 0;

    INSERT INTO [" + forzaDb + @"]..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price])
    SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,ISNULL(pu.Factor,1),hr.Quantity*ISNULL(pu.Factor,1),S.IsInput,S.WarehouseId,S.Tarih,pu.UnitId,S.DocId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,hr.PurchasePrice
    FROM [" + forzaDb + @"]..DocumentDetails hr
    INNER JOIN #StageDocs S ON " + invJoin + @"
    LEFT JOIN [" + forzaDb + @"]..ProductUnits pu ON pu.Id=hr.ProductUnitId;

    UPDATE B SET FORZA=1 FROM [" + vegaDb + @"]..[" + firma + donem + tbl + @"BASLIK] B INNER JOIN #StageDocs S ON S.VegaInd=B.IND;
END
COMMIT TRAN;
SELECT @cnt;";

                    int adet = 0;
                    try { adet = CalistirBatchSql(sql); }
                    catch (Exception ex)
                    {
                        LogEkle("  ⚠️ [Batch " + tbl + "] Hata: " + ex.Message, Color.FromArgb(217, 119, 6), true);
                        break;
                    }
                    if (adet <= 0) break;
                    genelToplam += adet;
                    LogEkle("  ⚡ [Batch " + tbl + " #" + tur + "] " + adet + " belge aktarıldı (Toplam: " + genelToplam + ").", Color.FromArgb(37, 99, 235), true);
                    if (tur % 5 == 0) ForzaLogTemizleVeSimpleYap(forzaDb, true);
                    Application.DoEvents();
                }
            }
            LogEkle("  ✔ [Batch] Belgeler aktarımı tamamlandı: Toplam " + genelToplam + " belge.", Color.FromArgb(22, 163, 74), true);
        }

        private void StokDevirTopluSqlBatch(string firma, string donem)
        {
            string vegaDb = comboBox2.Text;
            string forzaDb = comboBox1.Text;
            string strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");

            string dtGir = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..DocumentTypes WHERE Status=1 AND ShortName='SayGir'");
            string dtCik = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..DocumentTypes WHERE Status=1 AND ShortName='SayÇık'");
            string defBranch = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Branches WHERE Status=1");
            string defCashier = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Cashiers WHERE Status=1");
            string defCur = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..CurrencyUnits WHERE Name='TRY'");
            string busId = !string.IsNullOrEmpty(__firmaind) ? __firmaind : SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..Businesses WHERE Code='" + comboBox5.Text.Replace("'", "") + "'");

            string sql = @"
SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('tempdb..#RawStokDevir') IS NOT NULL DROP TABLE #RawStokDevir;
SELECT H.DEPO, H.STOKNO, CAST(SUM(ISNULL(H.GIREN,0) - ISNULL(H.CIKAN,0)) AS DECIMAL(18,4)) AS NetMiktar
INTO #RawStokDevir
FROM [" + vegaDb + @"]..[" + firma + donem + @"TBLSTOKHAREKETLERI] H WITH (NOLOCK)
WHERE H.TARIH < '" + strStartDate + @"'
GROUP BY H.DEPO, H.STOKNO
HAVING ABS(SUM(ISNULL(H.GIREN,0) - ISNULL(H.CIKAN,0))) > 0.0001;

IF OBJECT_ID('tempdb..#StageStokDevir') IS NOT NULL DROP TABLE #StageStokDevir;
SELECT
    ISNULL(D.DEPOKODU,'MERKEZ') AS DepoKodu,
    W.Id AS WarehouseId,
    P.Id AS ProductId,
    PU.Id AS ProductUnitId,
    PU.UnitId AS MainUnitId,
    R.NetMiktar,
    CASE WHEN R.NetMiktar > 0 THEN 1 ELSE 0 END AS IsInput
INTO #StageStokDevir
FROM #RawStokDevir R
INNER JOIN [" + vegaDb + @"]..[" + firma + @"TBLSTOKLAR] ST WITH (NOLOCK) ON ST.IND=R.STOKNO
LEFT JOIN [" + vegaDb + @"]..[" + firma + @"TBLDEPOLAR] D WITH (NOLOCK) ON D.IND=R.DEPO
INNER JOIN [" + forzaDb + @"]..Products P ON P.Code=REPLACE(ST.STOKKODU,CHAR(39),'')
INNER JOIN (SELECT Name, CAST(MAX(CAST(Id AS NVARCHAR(36))) AS UNIQUEIDENTIFIER) AS Id FROM [" + forzaDb + @"]..Warehouses GROUP BY Name) W ON W.Name=ISNULL(D.DEPOKODU,'MERKEZ')
CROSS APPLY (SELECT TOP 1 PU1.Id, PU1.UnitId FROM [" + forzaDb + @"]..ProductUnits PU1 WHERE PU1.ProductId=P.Id ORDER BY PU1.IsMainUnit DESC, PU1.Factor ASC) PU;

IF OBJECT_ID('tempdb..#StageDevirDocs') IS NOT NULL DROP TABLE #StageDevirDocs;
SELECT
    S.DepoKodu,
    S.WarehouseId,
    S.IsInput,
    NEWID() AS DocId,
    CASE WHEN S.IsInput=1 THEN '" + dtGir + @"' ELSE '" + dtCik + @"' END AS DocTypeId,
    'DEVIR_' + LEFT(S.DepoKodu,20) + '_' + CASE WHEN S.IsInput=1 THEN 'G' ELSE 'C' END AS BelgeNo,
    'SD_' + S.DepoKodu + '_' + '" + strStartDate + @"' + '_' + CAST(S.IsInput AS NVARCHAR(2)) AS Spec5
INTO #StageDevirDocs
FROM (SELECT DISTINCT DepoKodu, WarehouseId, IsInput FROM #StageStokDevir) S
LEFT JOIN [" + forzaDb + @"]..Documents EX ON EX.Status=1 AND EX.SpecialCode5 = 'SD_' + S.DepoKodu + '_' + '" + strStartDate + @"' + '_' + CAST(S.IsInput AS NVARCHAR(2))
WHERE EX.Id IS NULL;

DECLARE @cnt INT = (SELECT COUNT(*) FROM #StageDevirDocs);
IF @cnt > 0
BEGIN
    INSERT INTO [" + forzaDb + @"]..Documents ([Id],[DocumentTypeId],[Number],[Date],[CustomerId],[CustomerAddressId],[CustomerName],[BranchId],[CashierId],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[SubDiscount1],[SubDiscount2],[SubDiscount3],[SubDiscount4],[SubTotal],[RowDiscountTotal],[SubDiscountTotal],[DiscountTotal],[MidTotal],[SpecialCommunicationTaxTotal],[ExciseTaxTotal],[ValueAddedTaxTotal],[ValueAddedTaxDiscount],[GrandTotal],[SpecialExpenseAmountTotal],[SpecialDiscountAmountTotal],[IsEWaybill],[EWaybillId],[EWaybillStatus],[IsEBill],[EBillId],[EBillStatus],[IsETrade],[ETradeStatus],[BusinessId],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IntegrationStatusType],[EBillResponseId],[EBillResponse],[EWaybillResponseId],[EWaybillResponse],[ETradeResponseId],[ETradeResponse],[WarehouseTransactionId],[IsPrinted],[IsWriteToStock],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])
    SELECT D.DocId,D.DocTypeId,D.BelgeNo,'" + strStartDate + @"','00000000-0000-0000-0000-000000000000','00000000-0000-0000-0000-000000000000',NULL,'" + defBranch + @"','" + defCashier + @"','00000000-0000-0000-0000-000000000000','" + _forzakullaniciind + @"','DEVIR',LEFT(D.DepoKodu,50),'','',LEFT(D.Spec5,50),0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,'00000000-0000-0000-0000-000000000000',1,0,'00000000-0000-0000-0000-000000000000',1,0,1,'" + busId + @"','" + defCur + @"',0,1,2,'00000000-0000-0000-0000-000000000000',0,'00000000-0000-0000-0000-000000000000',0,'00000000-0000-0000-0000-000000000000',1,'00000000-0000-0000-0000-000000000000',0,1,0,'" + _forzakullaniciind + @"',GETDATE(),'" + _forzakullaniciind + @"',GETDATE(),1
    FROM #StageDevirDocs D;

    INSERT INTO [" + forzaDb + @"]..DocumentDetails ([VoucherId],[WaybillId],[BillId],[RowNumber],[ProductType],[ProductId],[ParentId],[ProductName],[Description1],[Description2],[Quantity],[ProductUnitId],[PurchasePrice],[ValueAddedTaxFreePrice],[ValueAddedTaxFreeAmount],[Discount1],[Discount2],[Discount3],[Discount4],[Discount5],[Discount6],[Discount7],[Discount8],[Discount9],[Discount10],[DiscountAmountTotal],[SubDiscountTotalOnRow],[DiscountedAmount],[SpecialCommunicationTaxRate],[SpecialCommunicationTaxAmount],[ExciseTaxRate],[ExciseTaxAmount],[ValueAddedTaxBase],[ValueAddedTaxRate],[ValueAddedTaxAmount],[ValueAddedTaxExemptionRateId],[ValueAddedTaxDiscount],[RowAmount],[SpecialExpenseAmount],[SpecialDiscountAmount],[CostAmount],[UnitCost],[ProjectId],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[IsValueAddedTax],[ApplyExemption],[NumberLine],[IsWithholding],[WithholdingRate],[WithholdingAmount],[GvsTopjRate],[KvsTopajRate],[ExchangeRegistrationRate],[RangeFundRate],[StampTaxRate],[QuantityMF],[QuantityGM],[PurchasePriceWithTax],[Cost],[CostWithVat],[CostCurrency],[CostCurrencyWithVat],[CostCurrencyRate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[WarehouseId],[TargetWarehouseId])
    SELECT D.DocId,'00000000-0000-0000-0000-000000000000','00000000-0000-0000-0000-000000000000',ROW_NUMBER() OVER (PARTITION BY D.DocId ORDER BY S.ProductId),0,S.ProductId,'00000000-0000-0000-0000-000000000000','','DEVIR','',ABS(S.NetMiktar),S.ProductUnitId,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,'00000000-0000-0000-0000-000000000000',0,0,0,0,0,0,'00000000-0000-0000-0000-000000000000','" + defCur + @"',0,'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB',0,1,1,0,0,0,0,0,0,0,0,0,0,0,ABS(S.NetMiktar),ABS(S.NetMiktar),0,0,0,0,0,0,'" + _forzakullaniciind + @"',GETDATE(),'" + _forzakullaniciind + @"',GETDATE(),1,D.WarehouseId,D.WarehouseId
    FROM #StageDevirDocs D
    INNER JOIN #StageStokDevir S ON S.WarehouseId=D.WarehouseId AND S.IsInput=D.IsInput;

    INSERT INTO [" + forzaDb + @"]..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price])
    SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,1,hr.Quantity,D.IsInput,D.WarehouseId,'" + strStartDate + @"',pu.UnitId,D.DocId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,0
    FROM [" + forzaDb + @"]..DocumentDetails hr
    INNER JOIN #StageDevirDocs D ON D.DocId=hr.VoucherId
    LEFT JOIN [" + forzaDb + @"]..ProductUnits pu ON pu.Id=hr.ProductUnitId;
END
COMMIT TRAN;
SELECT @cnt;";

            int fisAdet = CalistirBatchSql(sql, 600);
            LogEkle("  ⚡ [Batch] Stok Devir tamamlandı: " + fisAdet + " depo devir fişi tek geçişte aktarıldı.", Color.FromArgb(22, 163, 74), true);
        }

        private void CariDevirTopluSqlBatch(string firma, string donem)
        {
            string vegaDb = comboBox2.Text;
            string forzaDb = comboBox1.Text;
            string strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");

            string dtGir = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..DocumentTypes WHERE Status=1 AND ShortName='CarGir'");
            string dtCik = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..DocumentTypes WHERE Status=1 AND ShortName='CarÇık'");
            string defBranch = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Branches WHERE Status=1");
            if (string.IsNullOrEmpty(defBranch)) defBranch = "00000000-0000-0000-0000-000000000000";
            string defCashier = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..Cashiers WHERE Status=1");
            if (string.IsNullOrEmpty(defCashier)) defCashier = "00000000-0000-0000-0000-000000000000";
            string defCur = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..CurrencyUnits WHERE Name='TRY'");
            if (string.IsNullOrEmpty(defCur)) defCur = "D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB";
            string busId = !string.IsNullOrEmpty(__firmaind) ? __firmaind : SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..Businesses WHERE Code='" + comboBox5.Text.Replace("'", "") + "'");
            if (string.IsNullOrEmpty(busId)) busId = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..Businesses WHERE Status=1");
            if (string.IsNullOrEmpty(busId)) busId = "00000000-0000-0000-0000-000000000000";
            string safeUser = !string.IsNullOrEmpty(__userind) ? __userind : (!string.IsNullOrEmpty(_forzakullaniciind) ? _forzakullaniciind : "00000000-0000-0000-0000-000000000000");
            string safeForzaUser = !string.IsNullOrEmpty(_forzakullaniciind) ? _forzakullaniciind : safeUser;

            string sql = @"
SET XACT_ABORT ON;
BEGIN TRAN;
IF OBJECT_ID('tempdb..#StageCariDevir') IS NOT NULL DROP TABLE #StageCariDevir;
SELECT
    H.FIRMANO AS FirmaNo,
    NEWID() AS PayId,
    C.Id AS CustomerId,
    CAR.FIRMAKODU AS FirmaKodu,
    CAST(ABS(SUM(ISNULL(H.BORC,0) - ISNULL(H.ALACAK,0))) AS DECIMAL(18,2)) AS Tutar,
    CASE WHEN SUM(ISNULL(H.BORC,0) - ISNULL(H.ALACAK,0)) > 0 THEN '" + dtCik + @"' ELSE '" + dtGir + @"' END AS DocTypeId,
    'CD_' + CAST(H.FIRMANO AS NVARCHAR(20)) + '_' + '" + strStartDate + @"' AS Spec5
INTO #StageCariDevir
FROM [" + vegaDb + @"]..[" + firma + donem + @"TBLCARIHAREKETLERI] H WITH (NOLOCK)
INNER JOIN [" + vegaDb + @"]..[" + firma + @"TBLCARI] CAR WITH (NOLOCK) ON CAR.IND=H.FIRMANO
INNER JOIN [" + forzaDb + @"]..Customers C ON C.CustomerNumber=CAR.FIRMAKODU
LEFT JOIN [" + forzaDb + @"]..Payments EX ON EX.Status=1 AND EX.SpecialCode5 = 'CD_' + CAST(H.FIRMANO AS NVARCHAR(20)) + '_' + '" + strStartDate + @"'
WHERE H.TARIH < '" + strStartDate + @"' AND EX.Id IS NULL
GROUP BY H.FIRMANO, C.Id, CAR.FIRMAKODU
HAVING ABS(SUM(ISNULL(H.BORC,0) - ISNULL(H.ALACAK,0))) > 0.01;

DECLARE @cnt INT = (SELECT COUNT(*) FROM #StageCariDevir);
IF @cnt > 0
BEGIN
    INSERT INTO [" + forzaDb + @"]..Payments ([Id],[DocumentTypeId],[PayNumber],[Date],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[BusinessId],[BranchId],[GrandTotal],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IsLocked],[DocumentId],[PaymentId],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[Description1],[Description2])
    SELECT S.PayId,S.DocTypeId,'CDEVIR_'+CAST(S.FirmaNo AS NVARCHAR(20)),'" + strStartDate + @"','00000000-0000-0000-0000-000000000000','" + safeUser + @"','DEVIR','','','',LEFT(S.Spec5,50),'" + busId + @"','" + defBranch + @"',S.Tutar,'" + defCur + @"',S.Tutar,1,NULL,NULL,NULL,1,'" + safeForzaUser + @"',GETDATE(),'" + safeForzaUser + @"',GETDATE(),1,'CARI DEVIR',''
    FROM #StageCariDevir S;

    INSERT INTO [" + forzaDb + @"]..PaymentDetails ([PaymentId],[Description1],[Description2],[Amount],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[ProjectId],[CashierId],[CustomerId],[CustomerName],[PaymentType],[TrackKey],[MaturityDate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[BankAccountId],[BankCardContractDetailId])
    SELECT S.PayId,'CARI DEVIR','',S.Tutar,'" + defCur + @"',S.Tutar,'00000000-0000-0000-0000-000000000000',S.Tutar,1,1,'00000000-0000-0000-0000-000000000000','" + defCashier + @"',S.CustomerId,LEFT(S.FirmaKodu,100),1,'00000000-0000-0000-0000-000000000000','" + strStartDate + @"','" + safeForzaUser + @"',GETDATE(),'" + safeForzaUser + @"',GETDATE(),1,'00000000-0000-0000-0000-000000000000','00000000-0000-0000-0000-000000000000'
    FROM #StageCariDevir S;
END
COMMIT TRAN;
SELECT @cnt;";

            int adet = CalistirBatchSql(sql, 600);
            LogEkle("  ⚡ [Batch] Cari Devir tamamlandı: " + adet + " cari devir kaydı tek geçişte aktarıldı.", Color.FromArgb(22, 163, 74), true);
        }
    }
}
