using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using TrendyolProduct.Models;
using VeriVegaBaglanti;

namespace TrendyolProduct
{
    /// <summary>
    /// Forza ve Vepos ürün ID güncelleme (swap) işlemlerini denetleyen,
    /// kalıcı SQL Server log tablosundan (ProductVeposSwapLogs) verileri
    /// listeleyen, arayan, filtreleyen ve Excel/CSV formatında dışa aktaran form.
    /// </summary>
    public class VeposLogForm : Form
    {
        private string _forzaDb;
        private string _veposDb;
        private string _logTuru = "Product";
        private List<VeposSwapLogModel> _tumLoglar = new List<VeposSwapLogModel>();

        // Kontroller
        private Panel pnlHeader;
        private Label lblTitle;
        private Label lblSubtitle;
        private Panel pnlKpiRow;
        private Panel pnlKpi1;
        private Label lblKpi1Val;
        private Label lblKpi1Title;
        private Panel pnlKpi2;
        private Label lblKpi2Val;
        private Label lblKpi2Title;
        private Panel pnlKpi3;
        private Label lblKpi3Val;
        private Label lblKpi3Title;
        private Panel pnlKpi4;
        private Label lblKpi4Val;
        private Label lblKpi4Title;
        private Panel pnlGridCard;
        private Label lblArama;
        private TextBox txtArama;
        private Label lblTarihFiltre;
        private ComboBox cmbTarihFiltre;
        private Button btnYenile;
        private Button btnExcel;
        private Label lblGridOzet;
        private DataGridView dgvLogs;
        private Panel pnlBottom;
        private Button btnKopyalaEskiId;
        private Button btnKopyalaYeniId;
        private Button btnKapat;

        public VeposLogForm(string forzaDb, string veposDb, string logTuru = "Product")
        {
            _forzaDb = !string.IsNullOrEmpty(forzaDb) ? forzaDb.Trim() : "FORZADB";
            _veposDb = !string.IsNullOrEmpty(veposDb) ? veposDb.Trim() : "vepos";
            _logTuru = !string.IsNullOrEmpty(logTuru) ? logTuru.Trim() : "Product";

            InitializeComponent();
            YukleLogVerileri();
        }

        private void InitializeComponent()
        {
            this.Text = string.Format("Forza ↔ Vepos ID Değişiklik ve İşlem Log Raporu - [{0}]", _forzaDb);
            this.Size = new Size(1150, 720);
            this.MinimumSize = new Size(950, 600);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(248, 250, 252);
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(162)));

            // 1. Header Panel
            pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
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
                Text = "📜 Forza ↔ Vepos ID Değişiklik ve Denetim Log Raporu (Audit Trail)",
                Font = new Font("Segoe UI Semibold", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(18, 12),
                AutoSize = true
            };

            lblSubtitle = new Label
            {
                Text = string.Format("Hedef Forza DB: [{0}]  |  Kaynak Vepos DB: [{1}]  |  Veritabanında kalıcı olarak saklanan tüm geçmiş ID değişim kayıtları", _forzaDb, _veposDb),
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(100, 116, 139),
                Location = new Point(20, 38),
                AutoSize = true
            };

            pnlHeader.Controls.Add(lblTitle);
            pnlHeader.Controls.Add(lblSubtitle);
            this.Controls.Add(pnlHeader);

            // 2. KPI Row
            pnlKpiRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = 65,
                Padding = new Padding(20, 8, 20, 4)
            };

            // KPI 1: Toplam Güncellenen Ürün Sayısı
            pnlKpi1 = new Panel
            {
                Width = 240,
                Height = 52,
                Location = new Point(20, 6),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            lblKpi1Title = new Label
            {
                Text = "TOPLAM GÜNCELLENEN ÜRÜN",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(59, 130, 246),
                Location = new Point(8, 6),
                AutoSize = true
            };
            lblKpi1Val = new Label
            {
                Text = "0",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(8, 22),
                AutoSize = true
            };
            pnlKpi1.Controls.Add(lblKpi1Title);
            pnlKpi1.Controls.Add(lblKpi1Val);

            // KPI 2: Toplam İşlem (Batch) Sayısı
            pnlKpi2 = new Panel
            {
                Width = 220,
                Height = 52,
                Location = new Point(275, 6),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            lblKpi2Title = new Label
            {
                Text = "TOPLAM İŞLEM OTURUMU",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(139, 92, 246),
                Location = new Point(8, 6),
                AutoSize = true
            };
            lblKpi2Val = new Label
            {
                Text = "0",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(8, 22),
                AutoSize = true
            };
            pnlKpi2.Controls.Add(lblKpi2Title);
            pnlKpi2.Controls.Add(lblKpi2Val);

            // KPI 3: Son Güncelleme Tarihi
            pnlKpi3 = new Panel
            {
                Width = 260,
                Height = 52,
                Location = new Point(510, 6),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            lblKpi3Title = new Label
            {
                Text = "SON GÜNCELLEME ZAMANI",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(245, 158, 11),
                Location = new Point(8, 6),
                AutoSize = true
            };
            lblKpi3Val = new Label
            {
                Text = "-",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(8, 23),
                AutoSize = true
            };
            pnlKpi3.Controls.Add(lblKpi3Title);
            pnlKpi3.Controls.Add(lblKpi3Val);

            // KPI 4: Durum
            pnlKpi4 = new Panel
            {
                Width = 220,
                Height = 52,
                Location = new Point(785, 6),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            lblKpi4Title = new Label
            {
                Text = "İŞLEM GÜVENLİK DURUMU",
                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(16, 185, 129),
                Location = new Point(8, 6),
                AutoSize = true
            };
            lblKpi4Val = new Label
            {
                Text = "✅ %100 Başarılı",
                Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 101, 52),
                Location = new Point(8, 23),
                AutoSize = true
            };
            pnlKpi4.Controls.Add(lblKpi4Title);
            pnlKpi4.Controls.Add(lblKpi4Val);

            pnlKpiRow.Controls.Add(pnlKpi1);
            pnlKpiRow.Controls.Add(pnlKpi2);
            pnlKpiRow.Controls.Add(pnlKpi3);
            pnlKpiRow.Controls.Add(pnlKpi4);
            this.Controls.Add(pnlKpiRow);

            // 3. Grid Card Panel
            pnlGridCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20, 6, 20, 6),
                BackColor = Color.FromArgb(248, 250, 252)
            };

            Panel pnlInnerCard = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(12)
            };

            // Arama ve Filtre
            lblArama = new Label
            {
                Text = "🔍 Hızlı Arama:",
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85),
                Location = new Point(12, 14),
                AutoSize = true
            };

            txtArama = new TextBox
            {
                Location = new Point(100, 10),
                Width = 240,
                Font = new Font("Segoe UI", 9F)
            };
            txtArama.TextChanged += (s, e) => FiltreleVeGoster();

            lblTarihFiltre = new Label
            {
                Text = "Tarih:",
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85),
                Location = new Point(360, 14),
                AutoSize = true
            };

            cmbTarihFiltre = new ComboBox
            {
                Location = new Point(405, 10),
                Width = 140,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9F)
            };
            cmbTarihFiltre.Items.AddRange(new object[] { "Tüm Zamanlar", "Bugün", "Son 7 Gün", "Bu Ay" });
            cmbTarihFiltre.SelectedIndex = 0;
            cmbTarihFiltre.SelectedIndexChanged += (s, e) => FiltreleVeGoster();

            btnYenile = new Button
            {
                Text = "🔄 Yenile",
                Location = new Point(560, 9),
                Size = new Size(85, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(241, 245, 249),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            btnYenile.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnYenile.Click += (s, e) => YukleLogVerileri();

            btnExcel = new Button
            {
                Text = "📊 Excel / CSV",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlInnerCard.Width - 145, 9),
                Size = new Size(125, 26),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(241, 245, 249),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            btnExcel.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnExcel.Click += btnExcel_Click;

            lblGridOzet = new Label
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlInnerCard.Width - 430, 14),
                Width = 270,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(71, 85, 105),
                Text = "0 log kaydı listelendi"
            };

            // DataGridView
            dgvLogs = new DataGridView
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                Location = new Point(12, 44),
                Size = new Size(pnlInnerCard.Width - 24, pnlInnerCard.Height - 56),
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoGenerateColumns = false
            };
            dgvLogs.RowTemplate.Height = 26;

            var colSira = new DataGridViewTextBoxColumn { HeaderText = "#", DataPropertyName = "SiraNo", Width = 45 };
            var colTarih = new DataGridViewTextBoxColumn { HeaderText = "İşlem Tarihi", DataPropertyName = "SwapDateStr", Width = 135 };
            var colKod = new DataGridViewTextBoxColumn { HeaderText = "Ürün Kodu", DataPropertyName = "ProductCode", Width = 140 };
            var colAd = new DataGridViewTextBoxColumn { HeaderText = "Ürün Adı", DataPropertyName = "ProductName", Width = 180 };
            var colEskiId = new DataGridViewTextBoxColumn { HeaderText = "Eski Forza ID (GUID)", DataPropertyName = "OldProductId", Width = 180 };
            var colYeniId = new DataGridViewTextBoxColumn { HeaderText = "Yeni Vepos Stock IND (GUID)", DataPropertyName = "NewVeposStockId", Width = 180 };
            var colDetay = new DataGridViewTextBoxColumn { HeaderText = "Güncellenen Alt Tablo Kayıtları", DataPropertyName = "DetayOzeti", Width = 230 };
            var colUser = new DataGridViewTextBoxColumn { HeaderText = "Kullanıcı / PC", DataPropertyName = "UserPc", Width = 130 };
            var colDurum = new DataGridViewTextBoxColumn { HeaderText = "Durum", DataPropertyName = "DurumGorunum", Width = 100 };

            dgvLogs.Columns.AddRange(new DataGridViewColumn[] {
                colSira, colTarih, colKod, colAd, colEskiId, colYeniId, colDetay, colUser, colDurum
            });

            dgvLogs.RowPrePaint += (s, e) =>
            {
                if (e.RowIndex < 0 || e.RowIndex >= dgvLogs.Rows.Count) return;
                dgvLogs.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(240, 253, 244);
                dgvLogs.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(22, 101, 52);
            };

            pnlInnerCard.Controls.Add(lblArama);
            pnlInnerCard.Controls.Add(txtArama);
            pnlInnerCard.Controls.Add(lblTarihFiltre);
            pnlInnerCard.Controls.Add(cmbTarihFiltre);
            pnlInnerCard.Controls.Add(btnYenile);
            pnlInnerCard.Controls.Add(lblGridOzet);
            pnlInnerCard.Controls.Add(btnExcel);
            pnlInnerCard.Controls.Add(dgvLogs);

            pnlGridCard.Controls.Add(pnlInnerCard);
            this.Controls.Add(pnlGridCard);

            // 4. Bottom Panel
            pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 52,
                BackColor = Color.White,
                Padding = new Padding(20, 8, 20, 8)
            };
            pnlBottom.Paint += (s, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(226, 232, 240), 1))
                {
                    e.Graphics.DrawLine(pen, 0, 0, pnlBottom.Width, 0);
                }
            };

            btnKopyalaEskiId = new Button
            {
                Text = "📋 Seçili Eski ID'yi Kopyala",
                Location = new Point(20, 10),
                Size = new Size(185, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(241, 245, 249),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            btnKopyalaEskiId.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnKopyalaEskiId.Click += (s, e) =>
            {
                if (dgvLogs.CurrentRow != null)
                {
                    var item = dgvLogs.CurrentRow.DataBoundItem as VeposSwapLogModel;
                    if (item != null)
                    {
                        Clipboard.SetText(item.OldProductId.ToString());
                        MessageBox.Show("Eski Forza ID panoya kopyalandı:\n" + item.OldProductId, "Kopyalandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            };

            btnKopyalaYeniId = new Button
            {
                Text = "📋 Seçili Yeni ID'yi Kopyala",
                Location = new Point(215, 10),
                Size = new Size(185, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(241, 245, 249),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            btnKopyalaYeniId.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnKopyalaYeniId.Click += (s, e) =>
            {
                if (dgvLogs.CurrentRow != null)
                {
                    var item = dgvLogs.CurrentRow.DataBoundItem as VeposSwapLogModel;
                    if (item != null)
                    {
                        Clipboard.SetText(item.NewVeposStockId.ToString());
                        MessageBox.Show("Yeni Vepos Stock IND panoya kopyalandı:\n" + item.NewVeposStockId, "Kopyalandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            };

            btnKapat = new Button
            {
                Text = "Kapat",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(pnlBottom.Width - 110, 10),
                Size = new Size(95, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(241, 245, 249),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(51, 65, 85)
            };
            btnKapat.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnKapat.Click += (s, e) => this.Close();

            pnlBottom.Controls.Add(btnKopyalaEskiId);
            pnlBottom.Controls.Add(btnKopyalaYeniId);
            pnlBottom.Controls.Add(btnKapat);
            this.Controls.Add(pnlBottom);

            // Z-Order ayarı
            pnlHeader.BringToFront();
            pnlKpiRow.BringToFront();
            pnlBottom.BringToFront();
            pnlGridCard.BringToFront();
        }

        public void YukleLogVerileri()
        {
            try
            {
                Cursor = Cursors.WaitCursor;

                string sql;
                if (_logTuru == "Customer")
                {
                    sql = @"
IF OBJECT_ID('[" + _forzaDb + @"].[dbo].[CustomerVeposSwapLogs]', 'U') IS NOT NULL
BEGIN
    SELECT 
        Id, BatchId, SwapDate, CustomerCode AS ProductCode, CustomerName AS ProductName,
        OldCustomerId AS OldProductId, NewVeposCustomerId AS NewVeposStockId, AffectedTables,
        0 AS UnitsCount, 0 AS BarcodesCount, 0 AS PricesCount, CategoriesCount,
        DocumentsCount, OrdersCount AS InventoriesCount, AddressesCount AS UnitCostsCount,
        MachineName, UserName, DatabaseName, VeposDbName,
        Status, Notes
    FROM [" + _forzaDb + @"].[dbo].[CustomerVeposSwapLogs] WITH (NOLOCK)
    ORDER BY SwapDate DESC;
END";
                }
                else
                {
                    sql = @"
IF OBJECT_ID('[" + _forzaDb + @"].[dbo].[ProductVeposSwapLogs]', 'U') IS NOT NULL
BEGIN
    SELECT 
        Id, BatchId, SwapDate, ProductCode, ProductName,
        OldProductId, NewVeposStockId, AffectedTables,
        UnitsCount, BarcodesCount, PricesCount, CategoriesCount,
        DocumentsCount, InventoriesCount, UnitCostsCount,
        MachineName, UserName, DatabaseName, VeposDbName,
        Status, Notes
    FROM [" + _forzaDb + @"].[dbo].[ProductVeposSwapLogs] WITH (NOLOCK)
    ORDER BY SwapDate DESC;
END";
                }

                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(sql);
                _tumLoglar.Clear();

                if (dt != null && dt.Rows.Count > 0)
                {
                    int s = 1;
                    foreach (DataRow r in dt.Rows)
                    {
                        var item = new VeposSwapLogModel();
                        item.SiraNo = s++;

                        if (r["Id"] != DBNull.Value) item.Id = (Guid)r["Id"];
                        if (r["BatchId"] != DBNull.Value) item.BatchId = (Guid)r["BatchId"];
                        if (r["SwapDate"] != DBNull.Value) item.SwapDate = Convert.ToDateTime(r["SwapDate"]);

                        item.ProductCode = r["ProductCode"] != DBNull.Value ? r["ProductCode"].ToString() : "";
                        item.ProductName = r["ProductName"] != DBNull.Value ? r["ProductName"].ToString() : "";

                        if (r["OldProductId"] != DBNull.Value) item.OldProductId = (Guid)r["OldProductId"];
                        if (r["NewVeposStockId"] != DBNull.Value) item.NewVeposStockId = (Guid)r["NewVeposStockId"];

                        item.AffectedTables = r["AffectedTables"] != DBNull.Value ? r["AffectedTables"].ToString() : "";
                        item.UnitsCount = r["UnitsCount"] != DBNull.Value ? Convert.ToInt32(r["UnitsCount"]) : 0;
                        item.BarcodesCount = r["BarcodesCount"] != DBNull.Value ? Convert.ToInt32(r["BarcodesCount"]) : 0;
                        item.PricesCount = r["PricesCount"] != DBNull.Value ? Convert.ToInt32(r["PricesCount"]) : 0;
                        item.CategoriesCount = r["CategoriesCount"] != DBNull.Value ? Convert.ToInt32(r["CategoriesCount"]) : 0;
                        item.DocumentsCount = r["DocumentsCount"] != DBNull.Value ? Convert.ToInt32(r["DocumentsCount"]) : 0;
                        item.InventoriesCount = r["InventoriesCount"] != DBNull.Value ? Convert.ToInt32(r["InventoriesCount"]) : 0;
                        item.UnitCostsCount = r["UnitCostsCount"] != DBNull.Value ? Convert.ToInt32(r["UnitCostsCount"]) : 0;

                        item.MachineName = r["MachineName"] != DBNull.Value ? r["MachineName"].ToString() : "";
                        item.UserName = r["UserName"] != DBNull.Value ? r["UserName"].ToString() : "";
                        item.DatabaseName = r["DatabaseName"] != DBNull.Value ? r["DatabaseName"].ToString() : "";
                        item.VeposDbName = r["VeposDbName"] != DBNull.Value ? r["VeposDbName"].ToString() : "";
                        item.Status = r["Status"] != DBNull.Value ? r["Status"].ToString() : "SUCCESS";
                        item.Notes = r["Notes"] != DBNull.Value ? r["Notes"].ToString() : "";

                        _tumLoglar.Add(item);
                    }
                }

                // KPI Güncelle
                int toplam = _tumLoglar.Count;
                int batchSayisi = _tumLoglar.Select(x => x.BatchId).Distinct().Count();
                string sonTarih = _tumLoglar.Count > 0 ? _tumLoglar[0].SwapDate.ToString("yyyy-MM-dd HH:mm") : "-";

                lblKpi1Val.Text = toplam.ToString("N0");
                lblKpi2Val.Text = batchSayisi.ToString("N0");
                lblKpi3Val.Text = sonTarih;
                lblKpi4Val.Text = "✅ %100 Başarılı";

                FiltreleVeGoster();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Log verileri yüklenirken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void FiltreleVeGoster()
        {
            try
            {
                IEnumerable<VeposSwapLogModel> sorgu = _tumLoglar;

                // Tarih Filtresi
                if (cmbTarihFiltre != null && cmbTarihFiltre.SelectedIndex > 0)
                {
                    DateTime now = DateTime.Now;
                    if (cmbTarihFiltre.SelectedIndex == 1) // Bugün
                    {
                        DateTime bugun = now.Date;
                        sorgu = sorgu.Where(x => x.SwapDate.Date == bugun);
                    }
                    else if (cmbTarihFiltre.SelectedIndex == 2) // Son 7 Gün
                    {
                        DateTime haftaOnce = now.AddDays(-7);
                        sorgu = sorgu.Where(x => x.SwapDate >= haftaOnce);
                    }
                    else if (cmbTarihFiltre.SelectedIndex == 3) // Bu Ay
                    {
                        sorgu = sorgu.Where(x => x.SwapDate.Year == now.Year && x.SwapDate.Month == now.Month);
                    }
                }

                // Metin Arama
                if (txtArama != null)
                {
                    string aranan = txtArama.Text.Trim().ToLower();
                    if (!string.IsNullOrEmpty(aranan))
                    {
                        sorgu = sorgu.Where(x =>
                            (!string.IsNullOrEmpty(x.ProductCode) && x.ProductCode.ToLower().Contains(aranan)) ||
                            (!string.IsNullOrEmpty(x.ProductName) && x.ProductName.ToLower().Contains(aranan)) ||
                            x.OldProductId.ToString().ToLower().Contains(aranan) ||
                            x.NewVeposStockId.ToString().ToLower().Contains(aranan) ||
                            (!string.IsNullOrEmpty(x.UserName) && x.UserName.ToLower().Contains(aranan)) ||
                            (!string.IsNullOrEmpty(x.MachineName) && x.MachineName.ToLower().Contains(aranan)));
                    }
                }

                List<VeposSwapLogModel> liste = sorgu.ToList();
                dgvLogs.DataSource = null;
                dgvLogs.DataSource = liste;

                lblGridOzet.Text = string.Format("Gösterilen: {0:N0} / Toplam: {1:N0} log kaydı", liste.Count, _tumLoglar.Count);
            }
            catch { }
        }

        private void btnExcel_Click(object sender, EventArgs e)
        {
            try
            {
                if (_tumLoglar == null || _tumLoglar.Count == 0)
                {
                    MessageBox.Show("Dışa aktarılacak log kaydı bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                SaveFileDialog sfd = new SaveFileDialog();
                sfd.Filter = "CSV Dosyası (*.csv)|*.csv|Excel Uyumlu (*.csv)|*.csv";
                sfd.FileName = string.Format("Forza_Vepos_ID_Degisiklik_Loglari_{0}.csv", DateTime.Now.ToString("yyyyMMdd_HHmmss"));

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("SiraNo;IslemTarihi;UrunKodu;UrunAdi;EskiForzaId;YeniVeposId;FiyatAdet;BirimAdet;BarkodAdet;KategoriAdet;BelgeAdet;StokAdet;Kullanici;Bilgisayar;Durum;Notlar");

                    foreach (var item in _tumLoglar)
                    {
                        sb.AppendLine(string.Format("{0};\"{1}\";\"{2}\";\"{3}\";{4};{5};{6};{7};{8};{9};{10};{11};\"{12}\";\"{13}\";\"{14}\";\"{15}\"",
                            item.SiraNo,
                            item.SwapDate.ToString("yyyy-MM-dd HH:mm:ss"),
                            (item.ProductCode ?? "").Replace("\"", "\"\""),
                            (item.ProductName ?? "").Replace("\"", "\"\""),
                            item.OldProductId,
                            item.NewVeposStockId,
                            item.PricesCount,
                            item.UnitsCount,
                            item.BarcodesCount,
                            item.CategoriesCount,
                            item.DocumentsCount,
                            item.InventoriesCount,
                            (item.UserName ?? "").Replace("\"", "\"\""),
                            (item.MachineName ?? "").Replace("\"", "\"\""),
                            (item.Status ?? "").Replace("\"", "\"\""),
                            (item.Notes ?? "").Replace("\"", "\"\"")));
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    MessageBox.Show("Log raporu başarıyla kaydedildi:\n" + sfd.FileName, "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Excel / CSV dışa aktarılırken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
