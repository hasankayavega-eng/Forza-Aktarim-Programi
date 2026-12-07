using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using VeriVegaBaglanti;

namespace TrendyolProduct
{
    /// <summary>
    /// Vega / Arctos veritabanındaki stok birim çarpanlarını (CARPAN <= 0 veya NULL)
    /// ve hatalı/eksik belgeleri (satırsız, kuru 0, carisi/deposu olmayan vb.)
    /// denetleyen, raporlayan, Excel'e aktaran ve tek tıkla otomatik onaran form.
    /// </summary>
    public class BelgeCarpanKontrolForm : Form
    {
        private string _vegaDb;
        private string _firma;
        private string _donem;
        private string _forzaDb;

        private List<CarpanHataModel> _tumCarpanHatalari = new List<CarpanHataModel>();
        private List<BelgeHataModel> _tumBelgeHatalari = new List<BelgeHataModel>();

        // Kontroller
        private Panel pnlHeader;
        private Label lblTitle;
        private Label lblSubtitle;
        private Button btnYenile;
        private Button btnExcel;
        private Button btnKapat;

        private Panel pnlKpiRow;
        private Label lblKpiCarpanVal;
        private Label lblKpiSatirsizVal;
        private Label lblKpiSifirMiktarVal;
        private Label lblKpiSifirKurVal;
        private Label lblKpiTanimsizVal;
        private Label lblKpiBosKodVal;

        private TabControl tabControl;
        private TabPage tabCarpan;
        private TabPage tabBelgeler;

        // Tab Carpan
        private TextBox txtAramaCarpan;
        private DataGridView dgvCarpan;
        private Button btnDuzeltCarpan;
        private Label lblCarpanOzet;

        // Tab Belgeler
        private TextBox txtAramaBelge;
        private ComboBox cmbFiltreBelgeHata;
        private DataGridView dgvBelgeler;
        private Button btnDuzeltKur;
        private Label lblBelgeOzet;

        public BelgeCarpanKontrolForm(string vegaDb, string firma, string donem, string forzaDb)
        {
            _vegaDb = !string.IsNullOrEmpty(vegaDb) ? vegaDb.Trim() : "DERDATA24102062";
            _firma = !string.IsNullOrEmpty(firma) ? firma.Trim() : "F0101";
            _donem = !string.IsNullOrEmpty(donem) ? donem.Trim() : "D0001";
            _forzaDb = !string.IsNullOrEmpty(forzaDb) ? forzaDb.Trim() : "";

            InitializeComponent();
            this.Shown += (s, e) => TaramayiBaslat();
        }

        private void InitializeComponent()
        {
            this.Text = string.Format("Hatalı Belge & Çarpan Kontrol Raporu - [{0} | {1} | {2}]", _vegaDb, _firma, _donem);
            this.Size = new Size(1160, 720);
            this.MinimumSize = new Size(950, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(162)));

            // 1. Header Panel
            pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = Color.White,
                Padding = new Padding(20, 10, 20, 8)
            };
            pnlHeader.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(226, 232, 240), 1))
                {
                    e.Graphics.DrawLine(pen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
                }
            };

            lblTitle = new Label
            {
                Text = "🔍 Vega Hatalı Belge ve Çarpan Kontrol Raporu",
                Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(18, 12),
                AutoSize = true
            };

            lblSubtitle = new Label
            {
                Text = string.Format("Vega DB: [{0}]  |  Firma: [{1}]  |  Dönem: [{2}]  |  Hedef Forza DB: [{3}]", 
                    _vegaDb, _firma, _donem, string.IsNullOrEmpty(_forzaDb) ? "(Seçilmedi)" : _forzaDb),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(20, 40),
                AutoSize = true
            };

            btnExcel = new Button
            {
                Text = "📊  Excel'e Aktar",
                Font = new Font("Segoe UI Semibold", 8.75F, FontStyle.Bold),
                Size = new Size(130, 36),
                Location = new Point(pnlHeader.Width - 280, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(30, 41, 59),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnExcel.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnExcel.Click += BtnExcel_Click;

            btnYenile = new Button
            {
                Text = "🔄  Yeniden Tara",
                Font = new Font("Segoe UI Semibold", 8.75F, FontStyle.Bold),
                Size = new Size(120, 36),
                Location = new Point(pnlHeader.Width - 140, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnYenile.FlatAppearance.BorderSize = 0;
            btnYenile.Click += (s, e) => TaramayiBaslat();

            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(lblSubtitle);
            pnlHeader.Controls.Add(btnExcel);
            pnlHeader.Controls.Add(btnYenile);
            this.Controls.Add(pnlHeader);

            // 2. KPI Row
            pnlKpiRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = 65,
                Padding = new Padding(12, 6, 12, 4)
            };

            pnlKpiRow.Controls.Add(OlusturKpiKarti("Çarpanı 0/Boş Stok", "0", Color.FromArgb(239, 68, 68), 0, out lblKpiCarpanVal));
            pnlKpiRow.Controls.Add(OlusturKpiKarti("Satırsız Boş Belge", "0", Color.FromArgb(234, 88, 12), 1, out lblKpiSatirsizVal));
            pnlKpiRow.Controls.Add(OlusturKpiKarti("Miktarı 0 Olan Satır", "0", Color.FromArgb(225, 29, 72), 2, out lblKpiSifirMiktarVal));
            pnlKpiRow.Controls.Add(OlusturKpiKarti("Kuru 0 (Belge/Hareket)", "0", Color.FromArgb(79, 70, 229), 3, out lblKpiSifirKurVal));
            pnlKpiRow.Controls.Add(OlusturKpiKarti("Tanımsız Cari/Depo/Bnk", "0", Color.FromArgb(217, 119, 6), 4, out lblKpiTanimsizVal));
            pnlKpiRow.Controls.Add(OlusturKpiKarti("Kodu Boş Cari / Stok", "0", Color.FromArgb(147, 51, 234), 5, out lblKpiBosKodVal));
            this.Controls.Add(pnlKpiRow);

            // 3. TabControl
            tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold)
            };

            tabCarpan = new TabPage("  📦  Çarpanı Sıfır / Boş Stoklar (TBLBIRIMLEREX)  ");
            tabBelgeler = new TabPage("  📑  Hatalı / Eksik Belgeler  ");

            OlusturTabCarpan();
            OlusturTabBelgeler();

            tabControl.TabPages.Add(tabCarpan);
            tabControl.TabPages.Add(tabBelgeler);
            this.Controls.Add(tabControl);

            // 4. Alt Kapat Butonu Paneli
            Panel pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                BackColor = Color.White,
                Padding = new Padding(16, 6, 16, 6)
            };
            pnlBottom.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(226, 232, 240), 1))
                {
                    e.Graphics.DrawLine(pen, 0, 0, pnlBottom.Width, 0);
                }
            };

            btnKapat = new Button
            {
                Text = "Kapat",
                Size = new Size(110, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlBottom.Width - 125, 7),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(71, 85, 105),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnKapat.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnKapat.Click += (s, e) => this.Close();

            pnlBottom.Controls.Add(btnKapat);
            this.Controls.Add(pnlBottom);
        }

        private Panel OlusturKpiKarti(string title, string defVal, Color accentColor, int index, out Label outVal)
        {
            Panel card = new Panel
            {
                Width = 176,
                Height = 52,
                Location = new Point(12 + (index * 184), 6),
                BackColor = Color.White,
                Padding = new Padding(10, 6, 10, 6),
                Cursor = Cursors.Hand
            };
            card.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(226, 232, 240), 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
                using (var brush = new SolidBrush(accentColor))
                {
                    e.Graphics.FillRectangle(brush, 0, 0, 4, card.Height);
                }
            };

            Label lblT = new Label
            {
                Text = title.ToUpper(),
                Font = new Font("Segoe UI", 7F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(10, 8),
                AutoSize = true,
                Cursor = Cursors.Hand
            };

            Label lblV = new Label
            {
                Text = defVal,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = accentColor,
                Location = new Point(9, 23),
                AutoSize = true,
                Cursor = Cursors.Hand
            };

            Action kartTiklandi = () =>
            {
                if (index == 0)
                {
                    tabControl.SelectedTab = tabCarpan;
                }
                else
                {
                    tabControl.SelectedTab = tabBelgeler;
                    if (index == 1) cmbFiltreBelgeHata.SelectedItem = "Satırsız Boş Belge";
                    else if (index == 2) cmbFiltreBelgeHata.SelectedItem = "Miktarı 0 Olan Satır";
                    else if (index == 3) cmbFiltreBelgeHata.SelectedItem = "Kuru Sıfır (0)";
                    else if (index == 4) cmbFiltreBelgeHata.SelectedItem = "Tanımsız Cari / Depo / Banka";
                    else if (index == 5) cmbFiltreBelgeHata.SelectedItem = "Kodu Boş Cari / Stok (Kart & Hareket)";
                }
            };

            card.Click += (s, e) => kartTiklandi();
            lblT.Click += (s, e) => kartTiklandi();
            lblV.Click += (s, e) => kartTiklandi();

            card.Controls.Add(lblT);
            card.Controls.Add(lblV);
            outVal = lblV;
            return card;
        }

        private void OlusturTabCarpan()
        {
            tabCarpan.BackColor = Color.FromArgb(248, 250, 252);
            tabCarpan.Padding = new Padding(14);

            // Üst Arama Çubuğu
            Panel pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = Color.Transparent
            };

            Label lblAra = new Label
            {
                Text = "🔍 Hızlı Arama:",
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(4, 12),
                AutoSize = true
            };

            txtAramaCarpan = new TextBox
            {
                Font = new Font("Segoe UI", 9.5F),
                Location = new Point(105, 8),
                Size = new Size(280, 24)
            };
            txtAramaCarpan.TextChanged += (s, e) => FiltreleCarpanGrid();

            lblCarpanOzet = new Label
            {
                Text = "Gösterilen: 0 / Toplam: 0",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(400, 12),
                AutoSize = true
            };

            pnlTop.Controls.Add(lblAra);
            pnlTop.Controls.Add(txtAramaCarpan);
            pnlTop.Controls.Add(lblCarpanOzet);
            tabCarpan.Controls.Add(pnlTop);

            // Alt Buton Çubuğu
            Panel pnlCarpanAction = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                BackColor = Color.White,
                Padding = new Padding(10, 8, 10, 8)
            };
            pnlCarpanAction.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(226, 232, 240), 1))
                {
                    e.Graphics.DrawLine(pen, 0, 0, pnlCarpanAction.Width, 0);
                }
            };

            btnDuzeltCarpan = new Button
            {
                Text = "⚡  Tüm Hatalı Çarpanları 1 Yap (Otomatik Onar)",
                Font = new Font("Segoe UI Semibold", 9.25F, FontStyle.Bold),
                Size = new Size(340, 36),
                Location = new Point(10, 8),
                BackColor = Color.FromArgb(22, 101, 52),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnDuzeltCarpan.FlatAppearance.BorderSize = 0;
            btnDuzeltCarpan.Click += BtnDuzeltCarpan_Click;

            pnlCarpanAction.Controls.Add(btnDuzeltCarpan);
            tabCarpan.Controls.Add(pnlCarpanAction);

            // DataGridView
            dgvCarpan = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None
            };
            dgvCarpan.EnableHeadersVisualStyles = false;
            dgvCarpan.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            dgvCarpan.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            dgvCarpan.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            dgvCarpan.ColumnHeadersHeight = 36;
            dgvCarpan.RowTemplate.Height = 30;
            dgvCarpan.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

            dgvCarpan.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= dgvCarpan.Rows.Count) return;
                var row = dgvCarpan.Rows[e.RowIndex];
                string kod = GetCellText(row, "Stok Kodu");
                string ad = GetCellText(row, "Stok Adı");
                string birim = GetCellText(row, "Birim Adı");
                string carpan = GetCellText(row, "Mevcut Çarpan");
                string hata = GetCellText(row, "Hata Nedeni");

                MessageBox.Show(
                    string.Format("📦 STOK BİRİM ÇARPANI DETAYI\n\n" +
                                  "Stok Kodu: {0}\n" +
                                  "Stok Adı: {1}\n" +
                                  "Birim Adı: {2}\n" +
                                  "Mevcut Çarpan: {3}\n\n" +
                                  "⚠️ Hata Nedeni: {4}\n\n" +
                                  "💡 Çözüm: Alttaki [Tüm Hatalı Çarpanları 1 Yap] butonuna basarak bu stok birimini otomatik düzeltebilirsiniz.",
                                  kod, ad, birim, carpan, hata),
                    "Stok Çarpan Detayı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            };

            tabCarpan.Controls.Add(dgvCarpan);
            dgvCarpan.BringToFront();
        }

        private void OlusturTabBelgeler()
        {
            tabBelgeler.BackColor = Color.FromArgb(248, 250, 252);
            tabBelgeler.Padding = new Padding(14);

            // Üst Filtre Çubuğu
            Panel pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = Color.Transparent
            };

            Label lblAra = new Label
            {
                Text = "🔍 Hızlı Arama:",
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(4, 12),
                AutoSize = true
            };

            txtAramaBelge = new TextBox
            {
                Font = new Font("Segoe UI", 9.5F),
                Location = new Point(105, 8),
                Size = new Size(220, 24)
            };
            txtAramaBelge.TextChanged += (s, e) => FiltreleBelgeGrid();

            Label lblFiltre = new Label
            {
                Text = "Hata Türü Filtresi:",
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(345, 12),
                AutoSize = true
            };

            cmbFiltreBelgeHata = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9F),
                Location = new Point(460, 8),
                Size = new Size(235, 23)
            };
            cmbFiltreBelgeHata.Items.AddRange(new object[] {
                "Tümü (Tüm Hatalı Belgeler & Hareketler)",
                "Kodu Boş Cari / Stok (Kart & Hareket)",
                "Satırsız Boş Belge",
                "Miktarı 0 Olan Satır",
                "Kuru Sıfır (0)",
                "Tanımsız Cari / Depo / Banka",
                "Kodu Boş/Null Cari Kartı",
                "Kodu Boş/Null Stok Kartı",
                "Cari Kodu Boş / Null Belge",
                "Stok Kodu Boş / Null Satır",
                "Çarpanı 0 Olan Satır",
                "Tanımsız Stok Kartı",
                "Sıfır Tutarlı / Boş Hareket"
            });
            cmbFiltreBelgeHata.SelectedIndex = 0;
            cmbFiltreBelgeHata.SelectedIndexChanged += (s, e) => FiltreleBelgeGrid();

            lblBelgeOzet = new Label
            {
                Text = "Gösterilen: 0 / Toplam: 0",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(710, 12),
                AutoSize = true
            };

            pnlTop.Controls.Add(lblAra);
            pnlTop.Controls.Add(txtAramaBelge);
            pnlTop.Controls.Add(lblFiltre);
            pnlTop.Controls.Add(cmbFiltreBelgeHata);
            pnlTop.Controls.Add(lblBelgeOzet);
            tabBelgeler.Controls.Add(pnlTop);

            // Alt Buton Çubuğu
            Panel pnlBelgeAction = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                BackColor = Color.White,
                Padding = new Padding(10, 8, 10, 8)
            };
            pnlBelgeAction.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(226, 232, 240), 1))
                {
                    e.Graphics.DrawLine(pen, 0, 0, pnlBelgeAction.Width, 0);
                }
            };

            btnDuzeltKur = new Button
            {
                Text = "⚡  Kuru 0 veya Boş Olan Belgelerin Kurunu 1 Yap",
                Font = new Font("Segoe UI Semibold", 9.25F, FontStyle.Bold),
                Size = new Size(340, 36),
                Location = new Point(10, 8),
                BackColor = Color.FromArgb(79, 70, 229),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnDuzeltKur.FlatAppearance.BorderSize = 0;
            btnDuzeltKur.Click += BtnDuzeltKur_Click;

            pnlBelgeAction.Controls.Add(btnDuzeltKur);
            tabBelgeler.Controls.Add(pnlBelgeAction);

            // DataGridView
            dgvBelgeler = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None
            };
            dgvBelgeler.EnableHeadersVisualStyles = false;
            dgvBelgeler.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
            dgvBelgeler.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(51, 65, 85);
            dgvBelgeler.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            dgvBelgeler.ColumnHeadersHeight = 36;
            dgvBelgeler.RowTemplate.Height = 30;
            dgvBelgeler.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);

            dgvBelgeler.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= dgvBelgeler.Rows.Count) return;
                var row = dgvBelgeler.Rows[e.RowIndex];
                string bTuru = GetCellText(row, "Belge Türü");
                string evrakNo = GetCellText(row, "Evrak No");
                string tarih = GetCellText(row, "Tarih");
                string cari = GetCellText(row, "Cari Kodu");
                string depo = GetCellText(row, "Depo Kodu");
                string hataTipi = GetCellText(row, "Hata Tipi");
                string aciklama = GetCellText(row, "Detaylı Açıklama");
                string tutar = GetCellText(row, "Tutar");

                MessageBox.Show(
                    string.Format("📑 KAYIT DETAYI VE HATA NEDENİ\n\n" +
                                  "Belge / İşlem Türü: {0}\n" +
                                  "Evrak No: {1}\n" +
                                  "Tarih: {2}\n" +
                                  "Cari / Banka Kodu: {3}\n" +
                                  "Depo / Banka Adı: {4}\n" +
                                  "Tutar: {5} TL\n\n" +
                                  "⚠️ Hata Türü: {6}\n" +
                                  "Detaylı Açıklama: {7}\n\n" +
                                  "💡 Bilgi: Bu kayıt Vega veritabanında tespit edilmiş olup aktarım öncesi incelenmelidir.",
                                  bTuru, evrakNo, tarih, cari, depo, tutar, hataTipi, aciklama),
                    "Hatalı Belge / Hareket Detayı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            };

            tabBelgeler.Controls.Add(dgvBelgeler);
            dgvBelgeler.BringToFront();
        }

        public void TaramayiBaslat()
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                TaraCarpanHatalari();
                TaraBelgeHatalari();
                GuncelleKpiKartlari();
                FiltreleCarpanGrid();
                FiltreleBelgeGrid();

                // Eğer çarpan hatası 0 fakat belge hatası varsa doğrudan belgeler sekmesine geç ve filtrele
                if (_tumCarpanHatalari.Count == 0 && _tumBelgeHatalari.Count > 0)
                {
                    tabControl.SelectedTab = tabBelgeler;
                    if (_tumBelgeHatalari.Any(x => x.HataTipi == "Satırsız Boş Belge"))
                    {
                        cmbFiltreBelgeHata.SelectedItem = "Satırsız Boş Belge";
                    }
                }
                else if (_tumCarpanHatalari.Count > 0)
                {
                    tabControl.SelectedTab = tabCarpan;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Tarama sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void TaraCarpanHatalari()
        {
            _tumCarpanHatalari.Clear();

            string tblBirimler = _firma + "TBLBIRIMLEREX";
            string tblStoklar = _firma + "TBLSTOKLAR";

            // Tablo kontrolü
            string checkTable = string.Format("SELECT COUNT(*) FROM [{0}].sys.tables WHERE name = '{1}'", _vegaDb, tblBirimler);
            if (SqlIslemleri.TekVeriOku(checkTable) != "1")
            {
                return;
            }

            string sql = string.Format(@"
                SELECT 
                    b.IND AS BirimInd,
                    ISNULL(b.STOKNO, 0) AS StokInd,
                    ISNULL(s.STOKKODU, '') AS StokKodu,
                    ISNULL(s.MALINCINSI, '') AS Malincinsi,
                    ISNULL(b.BIRIMADI, 'TANIMSIZ') AS BirimAdi,
                    ISNULL(b.CARPAN, 0) AS Carpan,
                    CASE WHEN ISNULL(b.ANABIRIM, 0) = 1 THEN 'Evet' ELSE 'Hayır' END AS AnaBirim,
                    CASE WHEN ISNULL(b.VARSAYILAN, 0) = 1 THEN 'Evet' ELSE 'Hayır' END AS Varsayilan,
                    CASE 
                        WHEN b.CARPAN IS NULL THEN 'Çarpan Değeri Boş (NULL)'
                        WHEN b.CARPAN = 0 THEN 'Çarpan Değeri Sıfır (0)'
                        WHEN b.CARPAN < 0 THEN 'Negatif Çarpan (' + CAST(b.CARPAN AS VARCHAR) + ')'
                        ELSE 'Hatalı Çarpan'
                    END AS HataNedeni
                FROM [{0}]..[{1}] b WITH (NOLOCK)
                LEFT JOIN [{0}]..[{2}] s WITH (NOLOCK) ON s.IND = b.STOKNO
                WHERE b.CARPAN IS NULL OR b.CARPAN <= 0
                ORDER BY s.STOKKODU;", _vegaDb, tblBirimler, tblStoklar);

            DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(sql);
            if (dt != null)
            {
                foreach (DataRow row in dt.Rows)
                {
                    _tumCarpanHatalari.Add(new CarpanHataModel
                    {
                        BirimInd = Convert.ToInt32(row["BirimInd"]),
                        StokInd = Convert.ToInt32(row["StokInd"]),
                        StokKodu = row["StokKodu"].ToString(),
                        Malincinsi = row["Malincinsi"].ToString(),
                        BirimAdi = row["BirimAdi"].ToString(),
                        Carpan = Convert.ToDecimal(row["Carpan"]),
                        AnaBirim = row["AnaBirim"].ToString(),
                        Varsayilan = row["Varsayilan"].ToString(),
                        HataNedeni = row["HataNedeni"].ToString()
                    });
                }
            }
        }

        private void TaraBelgeHatalari()
        {
            _tumBelgeHatalari.Clear();

            string tblCari = _firma + "TBLCARI";
            string tblDepo = _firma + "TBLDEPOLAR";
            string tblBirimler = _firma + "TBLBIRIMLEREX";
            string tblStoklar = _firma + "TBLSTOKLAR";
            string tblBankalar = _firma + "TBLBANKALAR";

            // 0a. TBLCARI - Kodu Boş veya NULL Olan Cari Kartları (Master Data)
            string checkCariTable = string.Format("SELECT COUNT(*) FROM [{0}].sys.tables WHERE name = '{1}'", _vegaDb, tblCari);
            if (SqlIslemleri.TekVeriOku(checkCariTable) == "1")
            {
                string sqlBosCariKart = string.Format(@"
                    SELECT 
                        'Cari Kartı' AS BelgeTuru,
                        CAST(c.IND AS VARCHAR) AS EvrakNo,
                        NULL AS Tarih,
                        '(BOŞ / NULL)' AS CariKodu,
                        '-' AS DepoKodu,
                        'Kodu Boş/Null Cari Kartı' AS HataTipi,
                        'Vega TBLCARI tablosunda cari kartının FIRMAKODU alanı NULL veya boş (Cari Adı: ' + ISNULL(c.FIRMAADI, '') + '). Belge aktarımında System.NullReferenceException hatasına sebep olur.' AS Aciklama,
                        0 AS Tutar,
                        '{1}' AS BaslikTablo,
                        c.IND AS BaslikInd
                    FROM [{0}]..[{1}] c WITH (NOLOCK)
                    WHERE c.FIRMAKODU IS NULL OR LTRIM(RTRIM(c.FIRMAKODU)) = '';",
                    _vegaDb, tblCari);

                DoldurBelgeHatalari(sqlBosCariKart);
            }

            // 0b. TBLSTOKLAR - Kodu Boş veya NULL Olan Stok Kartları (Master Data)
            string checkStokTable = string.Format("SELECT COUNT(*) FROM [{0}].sys.tables WHERE name = '{1}'", _vegaDb, tblStoklar);
            if (SqlIslemleri.TekVeriOku(checkStokTable) == "1")
            {
                string sqlBosStokKart = string.Format(@"
                    SELECT 
                        'Stok Kartı' AS BelgeTuru,
                        CAST(s.IND AS VARCHAR) AS EvrakNo,
                        NULL AS Tarih,
                        '-' AS CariKodu,
                        '-' AS DepoKodu,
                        'Kodu Boş/Null Stok Kartı' AS HataTipi,
                        'Vega TBLSTOKLAR tablosunda stok kartının STOKKODU alanı NULL veya boş (Stok Adı: ' + ISNULL(s.MALINCINSI, '') + '). Forza aktarımında ve ürün eşleştirmede düşer veya hata verir.' AS Aciklama,
                        0 AS Tutar,
                        '{1}' AS BaslikTablo,
                        s.IND AS BaslikInd
                    FROM [{0}]..[{1}] s WITH (NOLOCK)
                    WHERE s.STOKKODU IS NULL OR LTRIM(RTRIM(s.STOKKODU)) = '';",
                    _vegaDb, tblStoklar);

                DoldurBelgeHatalari(sqlBosStokKart);
            }

            // 1. Standart Vega Belge Tablo Çiftleri (Fatura, İrsaliye, Stok Fişleri, Sayım, Sipariş)
            var tabloCiftleri = new List<Tuple<string, string, string>>
            {
                Tuple.Create("Satış Faturası", _firma + _donem + "TBLSATFATBASLIK", _firma + _donem + "TBLSATFATHAREKET"),
                Tuple.Create("Alış Faturası", _firma + _donem + "TBLALFATBASLIK", _firma + _donem + "TBLALFATHAREKET"),
                Tuple.Create("Satış İrsaliyesi", _firma + _donem + "TBLSATIRSBASLIK", _firma + _donem + "TBLSATIRSHAREKET"),
                Tuple.Create("Alış İrsaliyesi", _firma + _donem + "TBLALIRSBASLIK", _firma + _donem + "TBLALIRSHAREKET"),
                Tuple.Create("Stok Giriş Fişi", _firma + _donem + "TBLSTKGIRBASLIK", _firma + _donem + "TBLSTKGIRHAREKET"),
                Tuple.Create("Stok Çıkış Fişi", _firma + _donem + "TBLSTKCIKBASLIK", _firma + _donem + "TBLSTKCIKHAREKET"),
                Tuple.Create("Sayım Giriş", _firma + _donem + "TBLSAYIMGIRISBASLIK", _firma + _donem + "TBLSAYIMGIRISHAREKET"),
                Tuple.Create("Sayım Çıkış", _firma + _donem + "TBLSAYIMCIKISBASLIK", _firma + _donem + "TBLSAYIMCIKISHAREKET"),
                Tuple.Create("Sarf / Üretim", _firma + _donem + "TBLSBASLIK", _firma + _donem + "TBLSHAREKET"),
                Tuple.Create("Proforma Fatura", _firma + _donem + "TBLPROFATBASLIK", _firma + _donem + "TBLPROFATHAREKET"),
                Tuple.Create("Alış Sipariş", _firma + _donem + "TBLALSIPBASLIK", _firma + _donem + "TBLALSIPHAREKET"),
                Tuple.Create("Verilen Sipariş", _firma + _donem + "TBLVERSIPBASLIK", _firma + _donem + "TBLVERSIPHAREKET")
            };

            foreach (var cift in tabloCiftleri)
            {
                string belgeAdi = cift.Item1;
                string bTbl = cift.Item2;
                string hTbl = cift.Item3;

                // Tablo var mı kontrol et
                string checkSql = string.Format("SELECT COUNT(*) FROM [{0}].sys.tables WHERE name = '{1}'", _vegaDb, bTbl);
                if (SqlIslemleri.TekVeriOku(checkSql) != "1") continue;

                // 1a. Satırsız Boş Belgeler (İptaller Hariç)
                string sqlSatirsiz = string.Format(@"
                    SELECT 
                        '{0}' AS BelgeTuru,
                        ISNULL(b.BELGENO, CAST(b.IND AS VARCHAR)) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '') AS CariKodu,
                        ISNULL(dep.DEPOKODU, '') AS DepoKodu,
                        'Satırsız Boş Belge' AS HataTipi,
                        'Belge aktif ancak hareket tablosunda hiç satırı yok (hayalet evrak).' AS Aciklama,
                        ISNULL(b.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{2}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{2}]..[{3}] car WITH (NOLOCK) ON car.IND = b.FIRMANO
                    LEFT JOIN [{2}]..[{4}] dep WITH (NOLOCK) ON dep.IND = b.HAREKETDEPOSU
                    LEFT JOIN (SELECT DISTINCT EVRAKNO FROM [{2}]..[{5}] WITH (NOLOCK)) h ON h.EVRAKNO = b.IND
                    WHERE h.EVRAKNO IS NULL AND ISNULL(b.IPTAL, 0) = 0;", 
                    belgeAdi, bTbl, _vegaDb, tblCari, tblDepo, hTbl);

                DoldurBelgeHatalari(sqlSatirsiz);

                // 1b. Kuru Sıfır (0) veya Boş Olan Belgeler (İptaller Hariç)
                string sqlSifirKur = string.Format(@"
                    SELECT 
                        '{0}' AS BelgeTuru,
                        ISNULL(b.BELGENO, CAST(b.IND AS VARCHAR)) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '') AS CariKodu,
                        ISNULL(dep.DEPOKODU, '') AS DepoKodu,
                        'Kuru Sıfır (0)' AS HataTipi,
                        'Belge döviz/TL kuru 0 veya boş girilmiş. Aktarım sırasında satırları atlanır.' AS Aciklama,
                        ISNULL(b.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{2}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{2}]..[{3}] car WITH (NOLOCK) ON car.IND = b.FIRMANO
                    LEFT JOIN [{2}]..[{4}] dep WITH (NOLOCK) ON dep.IND = b.HAREKETDEPOSU
                    WHERE ISNULL(b.KUR, 0) = 0 AND ISNULL(b.IPTAL, 0) = 0;",
                    belgeAdi, bTbl, _vegaDb, tblCari, tblDepo);

                DoldurBelgeHatalari(sqlSifirKur);

                // 1c. Tanımsız Cari veya Tanımsız Depo Belgeleri (İptaller Hariç)
                string sqlTanimsiz = string.Format(@"
                    SELECT 
                        '{0}' AS BelgeTuru,
                        ISNULL(b.BELGENO, CAST(b.IND AS VARCHAR)) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, 'TANIMSIZ') AS CariKodu,
                        ISNULL(dep.DEPOKODU, 'TANIMSIZ') AS DepoKodu,
                        'Tanımsız Cari / Depo / Banka' AS HataTipi,
                        CASE 
                            WHEN b.FIRMANO > 0 AND car.IND IS NULL THEN 'Cari kartı Vega carilerinde bulunamadı (Silinmiş olabilir).'
                            WHEN b.HAREKETDEPOSU > 0 AND dep.IND IS NULL THEN 'Depo kartı Vega depolarında bulunamadı (Silinmiş olabilir).'
                            ELSE 'Cari veya Depo tanımsız.'
                        END AS Aciklama,
                        ISNULL(b.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{2}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{2}]..[{3}] car WITH (NOLOCK) ON car.IND = b.FIRMANO
                    LEFT JOIN [{2}]..[{4}] dep WITH (NOLOCK) ON dep.IND = b.HAREKETDEPOSU
                    WHERE ((b.FIRMANO > 0 AND car.IND IS NULL) OR (b.HAREKETDEPOSU > 0 AND dep.IND IS NULL)) AND ISNULL(b.IPTAL, 0) = 0;",
                    belgeAdi, bTbl, _vegaDb, tblCari, tblDepo);

                DoldurBelgeHatalari(sqlTanimsiz);

                // 1d. Çarpanı 0 veya Boş Olan Birim İçeren Belge Satırları (İptaller Hariç)
                string sqlCarpanliSatir = string.Format(@"
                    SELECT DISTINCT
                        '{0}' AS BelgeTuru,
                        ISNULL(b.BELGENO, CAST(b.IND AS VARCHAR)) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '') AS CariKodu,
                        ISNULL(dep.DEPOKODU, '') AS DepoKodu,
                        'Çarpanı 0 Olan Satır' AS HataTipi,
                        'Belge satırlarında çarpanı 0 veya boş birim kullanılmış. Bu satırlar Forza aktarımında düşer.' AS Aciklama,
                        ISNULL(b.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{2}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{2}]..[{3}] car WITH (NOLOCK) ON car.IND = b.FIRMANO
                    LEFT JOIN [{2}]..[{4}] dep WITH (NOLOCK) ON dep.IND = b.HAREKETDEPOSU
                    INNER JOIN [{2}]..[{5}] h WITH (NOLOCK) ON h.EVRAKNO = b.IND
                    INNER JOIN [{2}]..[{6}] br WITH (NOLOCK) ON br.IND = h.BIRIMEX
                    WHERE (br.CARPAN IS NULL OR br.CARPAN <= 0) AND ISNULL(b.IPTAL, 0) = 0;",
                    belgeAdi, bTbl, _vegaDb, tblCari, tblDepo, hTbl, tblBirimler);

                DoldurBelgeHatalari(sqlCarpanliSatir);

                // 1e. Tanımsız / Silinmiş Stok Kartı İçeren Belge Satırları (İptaller Hariç)
                string sqlTanimsizStok = string.Format(@"
                    SELECT DISTINCT
                        '{0}' AS BelgeTuru,
                        ISNULL(b.BELGENO, CAST(b.IND AS VARCHAR)) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '') AS CariKodu,
                        ISNULL(dep.DEPOKODU, '') AS DepoKodu,
                        'Tanımsız Stok Kartı' AS HataTipi,
                        'Belge satırındaki stok kartı Vega stoklarında bulunamadı (Kart silinmiş veya tanımsız).' AS Aciklama,
                        ISNULL(b.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{2}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{2}]..[{3}] car WITH (NOLOCK) ON car.IND = b.FIRMANO
                    LEFT JOIN [{2}]..[{4}] dep WITH (NOLOCK) ON dep.IND = b.HAREKETDEPOSU
                    INNER JOIN [{2}]..[{5}] h WITH (NOLOCK) ON h.EVRAKNO = b.IND
                    LEFT JOIN [{2}]..[{6}] stk WITH (NOLOCK) ON stk.IND = h.STOKNO
                    WHERE h.STOKNO > 0 AND stk.IND IS NULL AND ISNULL(b.IPTAL, 0) = 0;",
                    belgeAdi, bTbl, _vegaDb, tblCari, tblDepo, hTbl, tblStoklar);

                DoldurBelgeHatalari(sqlTanimsizStok);

                // 1f. Miktarı Sıfır (0) veya Boş Olan Belge Satırları (İptaller Hariç)
                string sqlSifirMiktar = string.Format(@"
                    SELECT DISTINCT
                        '{0}' AS BelgeTuru,
                        ISNULL(b.BELGENO, CAST(b.IND AS VARCHAR)) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '') AS CariKodu,
                        ISNULL(dep.DEPOKODU, '') AS DepoKodu,
                        'Miktarı 0 Olan Satır' AS HataTipi,
                        'Belge hareket satırında miktar 0 girilmiş' + CASE WHEN stk.MALINCINSI IS NOT NULL THEN ' (Stok: ' + stk.MALINCINSI + ')' ELSE '' END + '. Aktarımda sıfır hareket veya hataya neden olur.' AS Aciklama,
                        ISNULL(b.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{2}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{2}]..[{3}] car WITH (NOLOCK) ON car.IND = b.FIRMANO
                    LEFT JOIN [{2}]..[{4}] dep WITH (NOLOCK) ON dep.IND = b.HAREKETDEPOSU
                    INNER JOIN [{2}]..[{5}] h WITH (NOLOCK) ON h.EVRAKNO = b.IND
                    LEFT JOIN [{2}]..[{6}] stk WITH (NOLOCK) ON stk.IND = h.STOKNO
                    WHERE (h.MIKTAR IS NULL OR h.MIKTAR <= 0) AND ISNULL(b.IPTAL, 0) = 0;",
                    belgeAdi, bTbl, _vegaDb, tblCari, tblDepo, hTbl, tblStoklar);

                DoldurBelgeHatalari(sqlSifirMiktar);

                // 1g. Cari Kodu Boş veya NULL Olan Belgeler (İptaller Hariç)
                string sqlBelgeBosCari = string.Format(@"
                    SELECT 
                        '{0}' AS BelgeTuru,
                        ISNULL(b.BELGENO, CAST(b.IND AS VARCHAR)) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '(BOŞ / NULL)') AS CariKodu,
                        ISNULL(dep.DEPOKODU, '') AS DepoKodu,
                        'Cari Kodu Boş / Null Belge' AS HataTipi,
                        'Belgenin cari bağlantısı yok (FIRMANO boş) veya bağlı carinin FIRMAKODU boş/NULL. Aktarımda Nesne Başvurusu (NullReference) hatası fırlatır.' AS Aciklama,
                        ISNULL(b.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{2}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{2}]..[{3}] car WITH (NOLOCK) ON car.IND = b.FIRMANO
                    LEFT JOIN [{2}]..[{4}] dep WITH (NOLOCK) ON dep.IND = b.HAREKETDEPOSU
                    WHERE (b.FIRMANO IS NULL OR b.FIRMANO <= 0 OR car.IND IS NULL OR car.FIRMAKODU IS NULL OR LTRIM(RTRIM(car.FIRMAKODU)) = '') AND ISNULL(b.IPTAL, 0) = 0;",
                    belgeAdi, bTbl, _vegaDb, tblCari, tblDepo);

                DoldurBelgeHatalari(sqlBelgeBosCari);

                // 1h. Hareket Satırında Stok Kodu Boş veya NULL Olan Satırlar (İptaller Hariç)
                string sqlSatirBosStok = string.Format(@"
                    SELECT DISTINCT
                        '{0}' AS BelgeTuru,
                        ISNULL(b.BELGENO, CAST(b.IND AS VARCHAR)) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '') AS CariKodu,
                        ISNULL(dep.DEPOKODU, '') AS DepoKodu,
                        'Stok Kodu Boş / Null Satır' AS HataTipi,
                        'Belge hareket satırındaki stoğun STOKKODU boş veya NULL (Satır: ' + CAST(h.IND AS VARCHAR) + '). Aktarımda ürün eşleştirilemez veya aktarımı bozar.' AS Aciklama,
                        ISNULL(b.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{2}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{2}]..[{3}] car WITH (NOLOCK) ON car.IND = b.FIRMANO
                    LEFT JOIN [{2}]..[{4}] dep WITH (NOLOCK) ON dep.IND = b.HAREKETDEPOSU
                    INNER JOIN [{2}]..[{5}] h WITH (NOLOCK) ON h.EVRAKNO = b.IND
                    LEFT JOIN [{2}]..[{6}] stk WITH (NOLOCK) ON stk.IND = h.STOKNO
                    WHERE (h.STOKNO IS NULL OR h.STOKNO <= 0 OR stk.IND IS NULL OR stk.STOKKODU IS NULL OR LTRIM(RTRIM(stk.STOKKODU)) = '') AND ISNULL(b.IPTAL, 0) = 0;",
                    belgeAdi, bTbl, _vegaDb, tblCari, tblDepo, hTbl, tblStoklar);

                DoldurBelgeHatalari(sqlSatirBosStok);
            }

            // 2. Cari Giriş ve Çıkış Fişleri (TBLCARGIRBASLIK / TBLCARCIKBASLIK)
            var cariTabloCiftleri = new List<Tuple<string, string, string>>
            {
                Tuple.Create("Cari Giriş Fişi", _firma + _donem + "TBLCARGIRBASLIK", _firma + _donem + "TBLCARGIRHAREKET"),
                Tuple.Create("Cari Çıkış Fişi", _firma + _donem + "TBLCARCIKBASLIK", _firma + _donem + "TBLCARCIKHAREKET")
            };

            foreach (var cCift in cariTabloCiftleri)
            {
                string cAdi = cCift.Item1;
                string bTbl = cCift.Item2;
                string hTbl = cCift.Item3;

                string checkSql = string.Format("SELECT COUNT(*) FROM [{0}].sys.tables WHERE name = '{1}'", _vegaDb, bTbl);
                if (SqlIslemleri.TekVeriOku(checkSql) != "1") continue;

                // 2a. Satırsız Boş Cari Fiş Başlığı (İptaller Hariç)
                string sqlCariSatirsiz = string.Format(@"
                    SELECT 
                        '{0}' AS BelgeTuru,
                        CAST(b.IND AS VARCHAR) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '') AS CariKodu,
                        '-' AS DepoKodu,
                        'Satırsız Boş Belge' AS HataTipi,
                        'Cari fiş başlığı kayıtlı ancak hareket tablosunda hiç satırı yok (hayalet evrak).' AS Aciklama,
                        ISNULL(b.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{2}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{2}]..[{3}] car WITH (NOLOCK) ON car.IND = b.FIRMANO
                    LEFT JOIN (SELECT DISTINCT EVRAKNO FROM [{2}]..[{4}] WITH (NOLOCK)) h ON h.EVRAKNO = b.IND
                    WHERE h.EVRAKNO IS NULL AND ISNULL(b.IPTAL, 0) = 0;",
                    cAdi, bTbl, _vegaDb, tblCari, hTbl);

                DoldurBelgeHatalari(sqlCariSatirsiz);

                // 2b. Kuru Sıfır (0) Olan Cari Hareket Satırları (İptaller Hariç)
                string sqlCariSifirKur = string.Format(@"
                    SELECT 
                        '{0}' AS BelgeTuru,
                        ISNULL(NULLIF(h.BELGENO, ''), CAST(h.EVRAKNO AS VARCHAR) + ' (S:' + CAST(h.IND AS VARCHAR) + ')') AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '') AS CariKodu,
                        ISNULL(ban.KOD, '-') AS DepoKodu,
                        'Kuru Sıfır (0)' AS HataTipi,
                        'Cari hareket satırında kur 0 veya boş girilmiş. Aktarım sırasında atlanır.' AS Aciklama,
                        ISNULL(h.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        h.IND AS BaslikInd
                    FROM [{2}]..[{1}] h WITH (NOLOCK)
                    INNER JOIN [{2}]..[{3}] b WITH (NOLOCK) ON b.IND = h.EVRAKNO
                    LEFT JOIN [{2}]..[{4}] car WITH (NOLOCK) ON car.IND = h.FIRMANO
                    LEFT JOIN [{2}]..[{5}] ban WITH (NOLOCK) ON ban.IND = h.BANKANO
                    WHERE ISNULL(h.KUR, 0) = 0 AND ISNULL(b.IPTAL, 0) = 0;",
                    cAdi, hTbl, _vegaDb, bTbl, tblCari, tblBankalar);

                DoldurBelgeHatalari(sqlCariSifirKur);

                // 2c. Tanımsız Cari veya Tanımsız Banka/Kasa İçeren Cari Hareketler
                string sqlCariTanimsiz = string.Format(@"
                    SELECT 
                        '{0}' AS BelgeTuru,
                        ISNULL(NULLIF(h.BELGENO, ''), CAST(h.EVRAKNO AS VARCHAR) + ' (S:' + CAST(h.IND AS VARCHAR) + ')') AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, 'TANIMSIZ CARİ') AS CariKodu,
                        ISNULL(ban.KOD, 'TANIMSIZ BANKA') AS DepoKodu,
                        'Tanımsız Cari / Depo / Banka' AS HataTipi,
                        CASE 
                            WHEN h.FIRMANO > 0 AND car.IND IS NULL THEN 'Cari kartı Vega carilerinde bulunamadı (Silinmiş olabilir).'
                            WHEN h.BANKANO > 0 AND ban.IND IS NULL THEN 'Banka/Kasa kartı Vega bankalarında bulunamadı (Silinmiş olabilir).'
                            ELSE 'Cari veya Banka tanımsız.'
                        END AS Aciklama,
                        ISNULL(h.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        h.IND AS BaslikInd
                    FROM [{2}]..[{1}] h WITH (NOLOCK)
                    INNER JOIN [{2}]..[{3}] b WITH (NOLOCK) ON b.IND = h.EVRAKNO
                    LEFT JOIN [{2}]..[{4}] car WITH (NOLOCK) ON car.IND = h.FIRMANO
                    LEFT JOIN [{2}]..[{5}] ban WITH (NOLOCK) ON ban.IND = h.BANKANO
                    WHERE ((h.FIRMANO > 0 AND car.IND IS NULL) OR (h.BANKANO > 0 AND ban.IND IS NULL)) AND ISNULL(b.IPTAL, 0) = 0;",
                    cAdi, hTbl, _vegaDb, bTbl, tblCari, tblBankalar);

                DoldurBelgeHatalari(sqlCariTanimsiz);

                // 2d. Sıfır Tutarlı Cari Hareket Satırları (Tutar <= 0)
                string sqlCariSifirTutar = string.Format(@"
                    SELECT 
                        '{0}' AS BelgeTuru,
                        ISNULL(NULLIF(h.BELGENO, ''), CAST(h.EVRAKNO AS VARCHAR) + ' (S:' + CAST(h.IND AS VARCHAR) + ')') AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '') AS CariKodu,
                        ISNULL(ban.KOD, '-') AS DepoKodu,
                        'Sıfır Tutarlı / Boş Hareket' AS HataTipi,
                        'Cari hareket satırında tutar 0 veya boş girilmiş.' AS Aciklama,
                        ISNULL(h.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        h.IND AS BaslikInd
                    FROM [{2}]..[{1}] h WITH (NOLOCK)
                    INNER JOIN [{2}]..[{3}] b WITH (NOLOCK) ON b.IND = h.EVRAKNO
                    LEFT JOIN [{2}]..[{4}] car WITH (NOLOCK) ON car.IND = h.FIRMANO
                    LEFT JOIN [{2}]..[{5}] ban WITH (NOLOCK) ON ban.IND = h.BANKANO
                    WHERE ISNULL(h.TUTAR, 0) <= 0 AND ISNULL(b.IPTAL, 0) = 0;",
                    cAdi, hTbl, _vegaDb, bTbl, tblCari, tblBankalar);

                DoldurBelgeHatalari(sqlCariSifirTutar);

                // 2e. Cari Kodu Boş veya NULL Olan Cari Fiş Satırları (İptaller Hariç)
                string sqlCariFisBosCari = string.Format(@"
                    SELECT 
                        '{0}' AS BelgeTuru,
                        ISNULL(NULLIF(h.BELGENO, ''), CAST(h.EVRAKNO AS VARCHAR) + ' (S:' + CAST(h.IND AS VARCHAR) + ')') AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(car.FIRMAKODU, '(BOŞ / NULL)') AS CariKodu,
                        ISNULL(ban.KOD, '-') AS DepoKodu,
                        'Cari Kodu Boş / Null Belge' AS HataTipi,
                        'Cari hareket satırında FIRMANO boş veya carinin FIRMAKODU boş/NULL.' AS Aciklama,
                        ISNULL(h.TUTAR, 0) AS Tutar,
                        '{1}' AS BaslikTablo,
                        h.IND AS BaslikInd
                    FROM [{2}]..[{1}] h WITH (NOLOCK)
                    INNER JOIN [{2}]..[{3}] b WITH (NOLOCK) ON b.IND = h.EVRAKNO
                    LEFT JOIN [{2}]..[{4}] car WITH (NOLOCK) ON car.IND = h.FIRMANO
                    LEFT JOIN [{2}]..[{5}] ban WITH (NOLOCK) ON ban.IND = h.BANKANO
                    WHERE (h.FIRMANO IS NULL OR h.FIRMANO <= 0 OR car.IND IS NULL OR car.FIRMAKODU IS NULL OR LTRIM(RTRIM(car.FIRMAKODU)) = '') AND ISNULL(b.IPTAL, 0) = 0;",
                    cAdi, hTbl, _vegaDb, bTbl, tblCari, tblBankalar);

                DoldurBelgeHatalari(sqlCariFisBosCari);
            }

            // 3. Banka Hareketleri Kontrolü (TBLBANKAGENELHAREKET / TBLBANKAHAREKETLERI)
            string[] bankaTablolari = new string[] 
            { 
                _firma + _donem + "TBLBANKAGENELHAREKET",
                _firma + _donem + "TBLBANKAHAREKETLERI"
            };

            foreach (var banTbl in bankaTablolari)
            {
                string checkSql = string.Format("SELECT COUNT(*) FROM [{0}].sys.tables WHERE name = '{1}'", _vegaDb, banTbl);
                if (SqlIslemleri.TekVeriOku(checkSql) != "1") continue;

                // 3a. Tanımsız Banka Kartı İçeren Banka Hareketleri
                string sqlBankaTanimsiz = string.Format(@"
                    SELECT 
                        'Banka Hareketi' AS BelgeTuru,
                        CAST(b.IND AS VARCHAR) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(ban.KOD, 'TANIMSIZ BANKA') AS CariKodu,
                        ISNULL(ban.ADI, '') AS DepoKodu,
                        'Tanımsız Cari / Depo / Banka' AS HataTipi,
                        'Banka hareketi bir banka hesabına bağlı ancak banka kartı Vega bankalarında bulunamadı (Silinmiş olabilir).' AS Aciklama,
                        (ISNULL(b.BORC, 0) + ISNULL(b.ALACAK, 0)) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{0}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{2}] ban WITH (NOLOCK) ON ban.IND = b.BANKANO
                    WHERE b.BANKANO > 0 AND ban.IND IS NULL;",
                    _vegaDb, banTbl, tblBankalar);

                DoldurBelgeHatalari(sqlBankaTanimsiz);

                // 3b. Kuru Sıfır (0) Olan Banka Hareketleri
                string sqlBankaSifirKur = string.Format(@"
                    SELECT 
                        'Banka Hareketi' AS BelgeTuru,
                        CAST(b.IND AS VARCHAR) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(ban.KOD, '') AS CariKodu,
                        ISNULL(ban.ADI, '') AS DepoKodu,
                        'Kuru Sıfır (0)' AS HataTipi,
                        'Banka hareketinde kur 0 veya boş girilmiş. Aktarımda atlanır.' AS Aciklama,
                        (ISNULL(b.BORC, 0) + ISNULL(b.ALACAK, 0)) AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{0}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{2}] ban WITH (NOLOCK) ON ban.IND = b.BANKANO
                    WHERE ISNULL(b.KUR, 0) = 0;",
                    _vegaDb, banTbl, tblBankalar);

                DoldurBelgeHatalari(sqlBankaSifirKur);

                // 3c. Sıfır Tutarlı / Boş Banka Hareketleri (BORC = 0 ve ALACAK = 0)
                string sqlBankaSifirTutar = string.Format(@"
                    SELECT 
                        'Banka Hareketi' AS BelgeTuru,
                        CAST(b.IND AS VARCHAR) AS EvrakNo,
                        b.TARIH AS Tarih,
                        ISNULL(ban.KOD, '') AS CariKodu,
                        ISNULL(ban.ADI, '') AS DepoKodu,
                        'Sıfır Tutarlı / Boş Hareket' AS HataTipi,
                        'Banka hareketinde hem borç hem alacak tutarı 0 (boş işlem).' AS Aciklama,
                        0 AS Tutar,
                        '{1}' AS BaslikTablo,
                        b.IND AS BaslikInd
                    FROM [{0}]..[{1}] b WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{2}] ban WITH (NOLOCK) ON ban.IND = b.BANKANO
                    WHERE ISNULL(b.BORC, 0) = 0 AND ISNULL(b.ALACAK, 0) = 0;",
                    _vegaDb, banTbl, tblBankalar);

                DoldurBelgeHatalari(sqlBankaSifirTutar);

                break; // TBLBANKAGENELHAREKET taranmışsa ikincisine gerek yok
            }
        }

        private void DoldurBelgeHatalari(string sql)
        {
            try
            {
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(sql);
                if (dt != null)
                {
                    foreach (DataRow row in dt.Rows)
                    {
                        DateTime? t = null;
                        if (row["Tarih"] != DBNull.Value)
                        {
                            DateTime dtParsed;
                            if (DateTime.TryParse(row["Tarih"].ToString(), out dtParsed)) t = dtParsed;
                        }

                        decimal tutar = 0;
                        decimal.TryParse(row["Tutar"].ToString(), out tutar);

                        _tumBelgeHatalari.Add(new BelgeHataModel
                        {
                            BelgeTuru = row["BelgeTuru"].ToString(),
                            EvrakNo = row["EvrakNo"].ToString(),
                            Tarih = t,
                            CariKodu = row["CariKodu"].ToString(),
                            DepoKodu = row["DepoKodu"].ToString(),
                            HataTipi = row["HataTipi"].ToString(),
                            Aciklama = row["Aciklama"].ToString(),
                            Tutar = tutar,
                            BaslikTablo = row["BaslikTablo"].ToString(),
                            BaslikInd = Convert.ToInt32(row["BaslikInd"])
                        });
                    }
                }
            }
            catch { }
        }

        private void GuncelleKpiKartlari()
        {
            lblKpiCarpanVal.Text = _tumCarpanHatalari.Count.ToString("N0");
            lblKpiSatirsizVal.Text = _tumBelgeHatalari.Count(x => x.HataTipi == "Satırsız Boş Belge").ToString("N0");
            if (lblKpiSifirMiktarVal != null)
                lblKpiSifirMiktarVal.Text = _tumBelgeHatalari.Count(x => x.HataTipi == "Miktarı 0 Olan Satır").ToString("N0");
            lblKpiSifirKurVal.Text = _tumBelgeHatalari.Count(x => x.HataTipi == "Kuru Sıfır (0)").ToString("N0");
            lblKpiTanimsizVal.Text = _tumBelgeHatalari.Count(x => x.HataTipi.Contains("Tanımsız")).ToString("N0");
            if (lblKpiBosKodVal != null)
                lblKpiBosKodVal.Text = _tumBelgeHatalari.Count(x => x.HataTipi.Contains("Kodu Boş")).ToString("N0");

            tabCarpan.Text = string.Format("  📦  Çarpanı Sıfır / Boş Stoklar ({0})  ", _tumCarpanHatalari.Count);
            tabBelgeler.Text = string.Format("  📑  Hatalı Belgeler ve Hareketler ({0})  ", _tumBelgeHatalari.Count);
        }

        private void FiltreleCarpanGrid()
        {
            string ara = txtAramaCarpan != null ? txtAramaCarpan.Text.Trim().ToLower() : "";
            var liste = _tumCarpanHatalari.AsEnumerable();

            if (!string.IsNullOrEmpty(ara))
            {
                liste = liste.Where(x => 
                    (x.StokKodu != null && x.StokKodu.ToLower().Contains(ara)) ||
                    (x.Malincinsi != null && x.Malincinsi.ToLower().Contains(ara)) ||
                    (x.BirimAdi != null && x.BirimAdi.ToLower().Contains(ara)) ||
                    (x.HataNedeni != null && x.HataNedeni.ToLower().Contains(ara)));
            }

            var gosterilecek = liste.ToList();
            lblCarpanOzet.Text = string.Format("Gösterilen: {0} / Toplam: {1}", gosterilecek.Count, _tumCarpanHatalari.Count);

            DataTable dt = new DataTable();
            dt.Columns.Add("Stok Kodu");
            dt.Columns.Add("Stok Adı");
            dt.Columns.Add("Birim Adı");
            dt.Columns.Add("Mevcut Çarpan", typeof(decimal));
            dt.Columns.Add("Ana Birim");
            dt.Columns.Add("Varsayılan");
            dt.Columns.Add("Hata Nedeni");

            foreach (var item in gosterilecek)
            {
                dt.Rows.Add(item.StokKodu, item.Malincinsi, item.BirimAdi, item.Carpan, item.AnaBirim, item.Varsayilan, item.HataNedeni);
            }

            dgvCarpan.DataSource = dt;

            if (dgvCarpan.Columns.Count > 0)
            {
                dgvCarpan.Columns["Stok Kodu"].Width = 140;
                dgvCarpan.Columns["Stok Adı"].Width = 260;
                dgvCarpan.Columns["Birim Adı"].Width = 100;
                dgvCarpan.Columns["Mevcut Çarpan"].Width = 110;
                dgvCarpan.Columns["Ana Birim"].Width = 90;
                dgvCarpan.Columns["Varsayılan"].Width = 90;
                dgvCarpan.Columns["Hata Nedeni"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }
        }

        private void FiltreleBelgeGrid()
        {
            string ara = txtAramaBelge != null ? txtAramaBelge.Text.Trim().ToLower() : "";
            string filtre = cmbFiltreBelgeHata != null && cmbFiltreBelgeHata.SelectedIndex > 0 ? cmbFiltreBelgeHata.SelectedItem.ToString() : "";

            var liste = _tumBelgeHatalari.AsEnumerable();

            if (!string.IsNullOrEmpty(filtre))
            {
                if (filtre == "Kodu Boş Cari / Stok (Kart & Hareket)")
                {
                    liste = liste.Where(x => x.HataTipi != null && x.HataTipi.Contains("Kodu Boş"));
                }
                else
                {
                    liste = liste.Where(x => x.HataTipi == filtre);
                }
            }

            if (!string.IsNullOrEmpty(ara))
            {
                liste = liste.Where(x => 
                    (x.BelgeTuru != null && x.BelgeTuru.ToLower().Contains(ara)) ||
                    (x.EvrakNo != null && x.EvrakNo.ToLower().Contains(ara)) ||
                    (x.CariKodu != null && x.CariKodu.ToLower().Contains(ara)) ||
                    (x.DepoKodu != null && x.DepoKodu.ToLower().Contains(ara)) ||
                    (x.Aciklama != null && x.Aciklama.ToLower().Contains(ara)));
            }

            var gosterilecek = liste.ToList();
            lblBelgeOzet.Text = string.Format("Gösterilen: {0} / Toplam: {1}", gosterilecek.Count, _tumBelgeHatalari.Count);

            DataTable dt = new DataTable();
            dt.Columns.Add("Belge Türü");
            dt.Columns.Add("Evrak No");
            dt.Columns.Add("Tarih");
            dt.Columns.Add("Cari Kodu");
            dt.Columns.Add("Depo Kodu");
            dt.Columns.Add("Hata Tipi");
            dt.Columns.Add("Detaylı Açıklama");
            dt.Columns.Add("Tutar", typeof(decimal));

            foreach (var item in gosterilecek)
            {
                dt.Rows.Add(
                    item.BelgeTuru,
                    item.EvrakNo,
                    item.Tarih.HasValue ? item.Tarih.Value.ToString("dd.MM.yyyy") : "",
                    item.CariKodu,
                    item.DepoKodu,
                    item.HataTipi,
                    item.Aciklama,
                    item.Tutar
                );
            }

            dgvBelgeler.DataSource = dt;

            if (dgvBelgeler.Columns.Count > 0)
            {
                dgvBelgeler.Columns["Belge Türü"].Width = 130;
                dgvBelgeler.Columns["Evrak No"].Width = 110;
                dgvBelgeler.Columns["Tarih"].Width = 90;
                dgvBelgeler.Columns["Cari Kodu"].Width = 110;
                dgvBelgeler.Columns["Depo Kodu"].Width = 90;
                dgvBelgeler.Columns["Hata Tipi"].Width = 140;
                dgvBelgeler.Columns["Tutar"].Width = 100;
                dgvBelgeler.Columns["Tutar"].DefaultCellStyle.Format = "N2";
                dgvBelgeler.Columns["Detaylı Açıklama"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }
        }

        private void BtnDuzeltCarpan_Click(object sender, EventArgs e)
        {
            if (_tumCarpanHatalari.Count == 0)
            {
                MessageBox.Show("Düzeltilecek hatalı veya sıfır çarpanlı stok birimi bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string mesaj = string.Format(
                "⚠️ DİKKAT: STOK BİRİM ÇARPANI ONARIMI ⚠️\n\n" +
                "Veritabanı: {0}\n" +
                "Hedef Tablo: {1}TBLBIRIMLEREX\n" +
                "Onarılacak Kayıt Sayısı: {2}\n\n" +
                "Bu işlem, CARPAN değeri NULL veya <= 0 olan tüm stok birimlerinin CARPAN değerini 1 olarak güncelleyecektir.\n" +
                "Böylece bu stoklar ve bunlara ait belgeler Forza'ya sorunsuz aktarılabilecektir.\n\n" +
                "İşlemi onaylıyor musunuz?",
                _vegaDb, _firma, _tumCarpanHatalari.Count);

            if (MessageBox.Show(mesaj, "Çarpan Düzeltme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            Cursor = Cursors.WaitCursor;
            try
            {
                string sql = string.Format(@"
                    UPDATE [{0}]..[{1}TBLBIRIMLEREX]
                    SET CARPAN = 1
                    WHERE CARPAN IS NULL OR CARPAN <= 0;", _vegaDb, _firma);

                SqlIslemleri.InsertUpdateDeleteYap(sql);
                MessageBox.Show("Tebrikler! Hatalı veya sıfır çarpanlı stok birimleri başarıyla 1 olarak güncellendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TaramayiBaslat();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Çarpanlar güncellenirken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnDuzeltKur_Click(object sender, EventArgs e)
        {
            var sifirKurListesi = _tumBelgeHatalari.Where(x => x.HataTipi == "Kuru Sıfır (0)").ToList();
            if (sifirKurListesi.Count == 0)
            {
                MessageBox.Show("Kuru sıfır olan belge bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string mesaj = string.Format(
                "⚠️ DİKKAT: BELGE KURU ONARIMI ⚠️\n\n" +
                "Veritabanı: {0}\n" +
                "Dönem: {1}\n" +
                "Onarılacak Evrak Sayısı: {2}\n\n" +
                "Bu işlem, KUR değeri 0 veya boş olan belgelerin KUR değerini 1 olarak güncelleyecektir.\n" +
                "Böylece bu evraklar aktarımda atlanmayacak ve başarıyla aktarılabilecektir.\n\n" +
                "İşlemi onaylıyor musunuz?",
                _vegaDb, _donem, sifirKurListesi.Count);

            if (MessageBox.Show(mesaj, "Kur Düzeltme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            Cursor = Cursors.WaitCursor;
            try
            {
                var tablolar = sifirKurListesi.Select(x => x.BaslikTablo).Distinct().ToList();
                foreach (var tbl in tablolar)
                {
                    string sql = string.Format("UPDATE [{0}]..[{1}] SET KUR = 1 WHERE ISNULL(KUR, 0) = 0;", _vegaDb, tbl);
                    SqlIslemleri.InsertUpdateDeleteYap(sql);
                }

                MessageBox.Show("Tebrikler! Kuru sıfır olan belgelerin kurları başarıyla 1 olarak güncellendi.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                TaramayiBaslat();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kurlar güncellenirken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnExcel_Click(object sender, EventArgs e)
        {
            try
            {
                DataGridView aktifGrid = tabControl.SelectedTab == tabCarpan ? dgvCarpan : dgvBelgeler;
                string dosyaOnad = tabControl.SelectedTab == tabCarpan ? "Vega_Hatali_Carpanlar" : "Vega_Hatali_Belgeler";

                if (aktifGrid == null || aktifGrid.Rows.Count == 0)
                {
                    MessageBox.Show("Dışa aktarılacak kayıt bulunamadı.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Title = "Raporu Excel Formatında Kaydet";
                    sfd.Filter = "CSV Dosyası (*.csv)|*.csv|Tüm Dosyalar (*.*)|*.*";
                    sfd.FileName = string.Format("{0}_{1}_{2}_{3:yyyyMMdd_HHmm}.csv", dosyaOnad, _vegaDb, _firma, DateTime.Now);

                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        StringBuilder sb = new StringBuilder();
                        // Header
                        var basliklar = new List<string>();
                        foreach (DataGridViewColumn col in aktifGrid.Columns)
                        {
                            basliklar.Add("\"" + col.HeaderText.Replace("\"", "\"\"") + "\"");
                        }
                        sb.AppendLine(string.Join(";", basliklar));

                        // Rows
                        foreach (DataGridViewRow row in aktifGrid.Rows)
                        {
                            if (row.IsNewRow) continue;
                            var hucreler = new List<string>();
                            foreach (DataGridViewCell cell in row.Cells)
                            {
                                string val = cell.Value != null ? cell.Value.ToString() : "";
                                hucreler.Add("\"" + val.Replace("\"", "\"\"") + "\"");
                            }
                            sb.AppendLine(string.Join(";", hucreler));
                        }

                        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);

                        if (MessageBox.Show("Rapor başarıyla kaydedildi:\n\n" + sfd.FileName + "\n\nDosyayı şimdi açmak ister misiniz?", 
                            "Excel'e Aktarma Başarılı", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        {
                            System.Diagnostics.Process.Start(sfd.FileName);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Excel aktarımı sırasında hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string GetCellText(DataGridViewRow row, string colName)
        {
            if (row == null || row.DataGridView == null || !row.DataGridView.Columns.Contains(colName)) return "";
            var cell = row.Cells[colName];
            return (cell != null && cell.Value != null) ? cell.Value.ToString() : "";
        }
    }

    public class CarpanHataModel
    {
        public int BirimInd { get; set; }
        public int StokInd { get; set; }
        public string StokKodu { get; set; }
        public string Malincinsi { get; set; }
        public string BirimAdi { get; set; }
        public decimal Carpan { get; set; }
        public string AnaBirim { get; set; }
        public string Varsayilan { get; set; }
        public string HataNedeni { get; set; }
    }

    public class BelgeHataModel
    {
        public string BelgeTuru { get; set; }
        public string EvrakNo { get; set; }
        public DateTime? Tarih { get; set; }
        public string CariKodu { get; set; }
        public string DepoKodu { get; set; }
        public string HataTipi { get; set; }
        public string Aciklama { get; set; }
        public decimal Tutar { get; set; }
        public string BaslikTablo { get; set; }
        public int BaslikInd { get; set; }
    }
}
