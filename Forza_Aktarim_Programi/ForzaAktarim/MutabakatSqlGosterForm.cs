using System;
using System.Drawing;
using System.Windows.Forms;

namespace TrendyolProduct
{
    /// <summary>
    /// Mutabakat ve Kontrol modülünde Vega ve Forza tarafında çalıştırılan
    /// SQL sorgularını gösteren ve tek tıkla kopyalama imkanı sağlayan modern pencere.
    /// </summary>
    public class MutabakatSqlGosterForm : Form
    {
        private Panel pnlHeader;
        private Label lblBaslik;
        private Label lblAltBaslik;
        private TabControl tabControl;
        private Panel pnlBottom;
        private Button btnKapat;
        private Button btnTumunuKopyala;

        private string _vegaSql;
        private string _forzaSql;
        private string _caprazSql;

        public MutabakatSqlGosterForm(string modulAdi, string vegaDb, string forzaDb, string vegaSql, string forzaSql, string caprazSql)
        {
            _vegaSql = vegaSql ?? "";
            _forzaSql = forzaSql ?? "";
            _caprazSql = caprazSql ?? "";

            InitializeComponent(modulAdi, vegaDb, forzaDb);
        }

        private void InitializeComponent(string modulAdi, string vegaDb, string forzaDb)
        {
            this.Text = "Mutabakat SQL Sorguları - " + modulAdi;
            this.Size = new Size(920, 680);
            this.MinimumSize = new Size(750, 500);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(162)));

            // 1. Header Panel
            pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 75,
                BackColor = Color.White,
                Padding = new Padding(20, 12, 20, 10)
            };
            pnlHeader.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(226, 232, 240), 1))
                {
                    e.Graphics.DrawLine(pen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
                }
            };

            lblBaslik = new Label
            {
                Text = "🔍 Mutabakat SQL Sorguları: " + modulAdi,
                Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(18, 12),
                AutoSize = true
            };

            lblAltBaslik = new Label
            {
                Text = string.Format("Vega DB: {0}   |   Forza DB: {1}   (Sorguları kopyalayıp SQL Server Management Studio'da doğrudan çalıştırabilirsiniz)", vegaDb, forzaDb),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(20, 42),
                AutoSize = true
            };

            pnlHeader.Controls.Add(lblBaslik);
            pnlHeader.Controls.Add(lblAltBaslik);
            this.Controls.Add(pnlHeader);

            // 2. Bottom Panel
            pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = Color.White,
                Padding = new Padding(15, 10, 20, 10)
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
                Size = new Size(110, 36),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Location = new Point(pnlBottom.Width - 130, 12),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(30, 41, 59),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold)
            };
            btnKapat.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnKapat.Click += (s, e) => this.Close();

            btnTumunuKopyala = new Button
            {
                Text = "📋 Tüm Sorguları Kopyala",
                Size = new Size(180, 36),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Location = new Point(20, 12),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = Color.FromArgb(30, 41, 59),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold)
            };
            btnTumunuKopyala.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnTumunuKopyala.Click += (s, e) =>
            {
                try
                {
                    string tumu = string.Format(
                        "-- ================================================================\r\n" +
                        "-- 1. VEGA (ARCTOS) SORGUSU\r\n" +
                        "-- ================================================================\r\n{0}\r\n\r\n" +
                        "-- ================================================================\r\n" +
                        "-- 2. FORZA SORGUSU\r\n" +
                        "-- ================================================================\r\n{1}\r\n\r\n" +
                        "-- ================================================================\r\n" +
                        "-- 3. ÇAPRAZ KARŞILAŞTIRMA SORGUSU (FULL JOIN)\r\n" +
                        "-- ================================================================\r\n{2}",
                        _vegaSql, _forzaSql, _caprazSql);
                    Clipboard.SetText(tumu);
                    btnTumunuKopyala.Text = "✔ Tümü Kopyalandı!";
                    btnTumunuKopyala.BackColor = Color.FromArgb(220, 252, 231);
                    var t = new Timer { Interval = 2000 };
                    t.Tick += (st, et) =>
                    {
                        btnTumunuKopyala.Text = "📋 Tüm Sorguları Kopyala";
                        btnTumunuKopyala.BackColor = Color.FromArgb(241, 245, 249);
                        t.Stop();
                        t.Dispose();
                    };
                    t.Start();
                }
                catch { }
            };

            pnlBottom.Controls.Add(btnKapat);
            pnlBottom.Controls.Add(btnTumunuKopyala);
            this.Controls.Add(pnlBottom);

            // 3. TabControl
            tabControl = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold)
            };

            // Tab 1: Vega SQL
            var tabVega = new TabPage("🔷 Vega (Arctos) SQL");
            tabVega.Padding = new Padding(10);
            tabVega.Controls.Add(OlusturSqlGorunumPaneli(_vegaSql, "Bu sorgu Vega veri tabanından seçili firma ve döneme ait hareketleri okur:"));
            tabControl.TabPages.Add(tabVega);

            // Tab 2: Forza SQL
            var tabForza = new TabPage("🔶 Forza SQL");
            tabForza.Padding = new Padding(10);
            tabForza.Controls.Add(OlusturSqlGorunumPaneli(_forzaSql, "Bu sorgu Forza veri tabanından güncel kayıtları okur:"));
            tabControl.TabPages.Add(tabForza);

            // Tab 3: Çapraz Karşılaştırma SQL
            if (!string.IsNullOrEmpty(_caprazSql))
            {
                var tabCapraz = new TabPage("🔄 Çapraz Karşılaştırma (SSMS)");
                tabCapraz.Padding = new Padding(10);
                tabCapraz.Controls.Add(OlusturSqlGorunumPaneli(_caprazSql, "Bu sorgu hem Vega'yı hem Forza'yı aynı anda birleştirip farkları yan yana döker:"));
                tabControl.TabPages.Add(tabCapraz);
            }

            this.Controls.Add(tabControl);

            // Z-Order: Header ve Bottom öncelikli
            pnlHeader.BringToFront();
            pnlBottom.SendToBack();
            tabControl.BringToFront();
        }

        private Control OlusturSqlGorunumPaneli(string sqlMetin, string aciklama)
        {
            var pnlContainer = new Panel { Dock = DockStyle.Fill };

            var pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 42,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 4, 0, 4)
            };

            var lblAcik = new Label
            {
                Text = aciklama,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(4, 12),
                AutoSize = true
            };

            var btnKopyala = new Button
            {
                Text = "📋 Sorguyu Kopyala",
                Size = new Size(140, 32),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlContainer.Width - 150, 4),
                BackColor = Color.FromArgb(79, 70, 229),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold)
            };
            btnKopyala.FlatAppearance.BorderSize = 0;

            btnKopyala.Click += (s, e) =>
            {
                try
                {
                    Clipboard.SetText(sqlMetin);
                    btnKopyala.Text = "✔ Kopyalandı!";
                    btnKopyala.BackColor = Color.FromArgb(22, 163, 74);
                    var timer = new Timer { Interval = 2000 };
                    timer.Tick += (st, et) =>
                    {
                        btnKopyala.Text = "📋 Sorguyu Kopyala";
                        btnKopyala.BackColor = Color.FromArgb(79, 70, 229);
                        timer.Stop();
                        timer.Dispose();
                    };
                    timer.Start();
                }
                catch { }
            };

            pnlTop.Controls.Add(lblAcik);
            pnlTop.Controls.Add(btnKopyala);
            pnlContainer.Controls.Add(pnlTop);

            var txtSql = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Both,
                WordWrap = false,
                Font = new Font("Consolas", 10F, FontStyle.Regular),
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(15, 23, 42),
                BorderStyle = BorderStyle.FixedSingle,
                Text = sqlMetin
            };

            pnlContainer.Controls.Add(txtSql);
            txtSql.BringToFront();

            return pnlContainer;
        }
    }
}

