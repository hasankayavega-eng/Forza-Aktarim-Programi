# -*- coding: utf-8 -*-
import os

new_region = '''        #region Forza & Vepos Eşleştirme Metotları (Ürün & Cari)

        public enum VeposModu
        {
            Urunler = 0,
            Cariler = 1
        }

        private VeposModu _aktifVeposMod = VeposModu.Urunler;
        private Button btnVeposModUrun;
        private Button btnVeposModCari;

        private List<TrendyolProduct.Models.VeposMappingModel> _tumVeposMappingListesi = new List<TrendyolProduct.Models.VeposMappingModel>();
        private List<TrendyolProduct.Models.VeposCustomerMappingModel> _tumVeposCustomerMappingListesi = new List<TrendyolProduct.Models.VeposCustomerMappingModel>();

        private void InitVeposModButonlari()
        {
            try
            {
                if (btnVeposModUrun != null && btnVeposModCari != null) return;
                if (pnlVeposHeader == null) return;

                btnVeposModUrun = new Button();
                btnVeposModUrun.Name = "btnVeposModUrun";
                btnVeposModUrun.Text = "📦 Ürünler / Stoklar";
                btnVeposModUrun.Location = new Point(365, 8);
                btnVeposModUrun.Size = new Size(125, 28);
                btnVeposModUrun.FlatStyle = FlatStyle.Flat;
                btnVeposModUrun.FlatAppearance.BorderSize = 0;
                btnVeposModUrun.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
                btnVeposModUrun.Cursor = Cursors.Hand;
                btnVeposModUrun.Click += (s, e) => VeposModuDegistir(VeposModu.Urunler);

                btnVeposModCari = new Button();
                btnVeposModCari.Name = "btnVeposModCari";
                btnVeposModCari.Text = "👥 Cariler / Müşteriler";
                btnVeposModCari.Location = new Point(495, 8);
                btnVeposModCari.Size = new Size(130, 28);
                btnVeposModCari.FlatStyle = FlatStyle.Flat;
                btnVeposModCari.FlatAppearance.BorderSize = 0;
                btnVeposModCari.Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
                btnVeposModCari.Cursor = Cursors.Hand;
                btnVeposModCari.Click += (s, e) => VeposModuDegistir(VeposModu.Cariler);

                // Diğer üst butonların yerleşimini kaydıralım
                if (btnVeposLogRaporu != null)
                {
                    btnVeposLogRaporu.Location = new Point(632, 8);
                    btnVeposLogRaporu.Size = new Size(130, 28);
                }
                if (btnVeposExcel != null)
                {
                    btnVeposExcel.Location = new Point(768, 8);
                    btnVeposExcel.Size = new Size(115, 28);
                }

                pnlVeposHeader.Controls.Add(btnVeposModUrun);
                pnlVeposHeader.Controls.Add(btnVeposModCari);

                VeposModuGuncelleArayuz();
            }
            catch (Exception ex)
            {
                WriteLog("Vepos mod butonları başlatma hatası: " + ex.Message, "VeposLog");
            }
        }

        private void VeposModuDegistir(VeposModu yeniMod)
        {
            if (_aktifVeposMod == yeniMod) return;
            _aktifVeposMod = yeniMod;
            VeposModuGuncelleArayuz();
            VeposFiltreleriniYenile();
            GuncelleVeposKpiKartlari();
            FiltreleVeGosterVeposGrid();
        }

        private void VeposModuGuncelleArayuz()
        {
            try
            {
                if (_aktifVeposMod == VeposModu.Urunler)
                {
                    if (btnVeposModUrun != null)
                    {
                        btnVeposModUrun.BackColor = Color.FromArgb(79, 70, 229);
                        btnVeposModUrun.ForeColor = Color.White;
                    }
                    if (btnVeposModCari != null)
                    {
                        btnVeposModCari.BackColor = Color.FromArgb(241, 245, 249);
                        btnVeposModCari.ForeColor = Color.FromArgb(71, 85, 105);
                    }

                    if (lblVeposTitle != null)
                        lblVeposTitle.Text = "📦 Forza ↔ Vepos Ürün Eşleştirme ve Entegrasyon";
                    if (lblVeposSubtitle != null)
                        lblVeposSubtitle.Text = "Forza Products.Code alanı ile Vepos TBLSPOSSTOKLAR.KODU alanını eşleştirir ve ProductVeposMappings tablosunda saklar.";
                    if (lblVeposKpi1Title != null)
                        lblVeposKpi1Title.Text = "TOPLAM FORZA ÜRÜN";
                    if (lblVeposKpi2Title != null)
                        lblVeposKpi2Title.Text = "TOPLAM VEPOS STOK";
                    if (lblVeposKpi3Title != null)
                        lblVeposKpi3Title.Text = "DB EŞLEŞEN ÜRÜN";
                    if (lblVeposKpi4Title != null)
                        lblVeposKpi4Title.Text = "ORTAK ÜRÜN SAYISI";
                    if (btnVeposIdGuncelle != null)
                        btnVeposIdGuncelle.Text = "⚡ Forza ID'yi Vepos Yap";
                    if (lblHeaderBreadcrumb != null && tabControl1.SelectedTab == tabVepos)
                        lblHeaderBreadcrumb.Text = "🏠 Ana Sayfa  ›  🔗 Forza & Vepos Ürün Eşleştirme";
                }
                else
                {
                    if (btnVeposModCari != null)
                    {
                        btnVeposModCari.BackColor = Color.FromArgb(79, 70, 229);
                        btnVeposModCari.ForeColor = Color.White;
                    }
                    if (btnVeposModUrun != null)
                    {
                        btnVeposModUrun.BackColor = Color.FromArgb(241, 245, 249);
                        btnVeposModUrun.ForeColor = Color.FromArgb(71, 85, 105);
                    }

                    if (lblVeposTitle != null)
                        lblVeposTitle.Text = "👥 Forza ↔ Vepos Cari / Müşteri Eşleştirme ve Entegrasyon";
                    if (lblVeposSubtitle != null)
                        lblVeposSubtitle.Text = "Forza Customers.CustomerNumber alanı ile Vepos TBLSPOSCARILER.KODU alanını eşleştirir ve CustomerVeposMappings tablosunda saklar.";
                    if (lblVeposKpi1Title != null)
                        lblVeposKpi1Title.Text = "TOPLAM FORZA CARİ";
                    if (lblVeposKpi2Title != null)
                        lblVeposKpi2Title.Text = "TOPLAM VEPOS CARİ";
                    if (lblVeposKpi3Title != null)
                        lblVeposKpi3Title.Text = "DB EŞLEŞEN CARİ";
                    if (lblVeposKpi4Title != null)
                        lblVeposKpi4Title.Text = "ORTAK CARİ SAYISI";
                    if (btnVeposIdGuncelle != null)
                        btnVeposIdGuncelle.Text = "⚡ Forza ID'yi Vepos Yap";
                    if (lblHeaderBreadcrumb != null && tabControl1.SelectedTab == tabVepos)
                        lblHeaderBreadcrumb.Text = "🏠 Ana Sayfa  ›  🔗 Forza & Vepos Cari Eşleştirme";
                }
            }
            catch { }
        }

        private void VeposFiltreleriniYenile()
        {
            if (cmbVeposFiltre == null) return;
            int prevIdx = cmbVeposFiltre.SelectedIndex;
            cmbVeposFiltre.Items.Clear();

            string tur = _aktifVeposMod == VeposModu.Cariler ? "Cari" : "Ürün";
            cmbVeposFiltre.Items.Add(string.Format("Tüm {0}ler (Hepsi)", tur));
            cmbVeposFiltre.Items.Add("Ortak Eşleşenler (Her İkisinde Olan)");
            cmbVeposFiltre.Items.Add("Kaydedilenler (DB'de Kayıtlı)");
            cmbVeposFiltre.Items.Add("Henüz Kaydedilmeyenler (Yeni Ortak)");
            cmbVeposFiltre.Items.Add("🟢 ID Güncellenenler (Eşitlenmiş)");
            cmbVeposFiltre.Items.Add("⏳ ID Güncellenmeyenler (Farklı ID)");
            cmbVeposFiltre.Items.Add(string.Format("🔴 Sadece Forza'da Var (Vepos'ta Yok)"));
            cmbVeposFiltre.Items.Add(string.Format("🟠 Sadece Vepos'ta Var (Forza'da Yok)"));

            if (prevIdx >= 0 && prevIdx < cmbVeposFiltre.Items.Count)
                cmbVeposFiltre.SelectedIndex = prevIdx;
            else
                cmbVeposFiltre.SelectedIndex = 0;
        }

        private void btnNavVepos_Click(object sender, EventArgs e)
        {
            try
            {
                tabControl1.SelectedTab = tabVepos;
                InitVeposModButonlari();
                HighlightNavButton(btnNavVepos);
                VeposModuGuncelleArayuz();
                VeposVeritabanlariniDoldur();
                GuncelleVeposKpiKartlari();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Vepos paneli açılırken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void VeposVeritabanlariniDoldur()
        {
            try
            {
                // 1. Forza DB'leri doldur (Products veya Customers tablosu olan Forza veritabanları)
                string qForza = @"SET NOCOUNT ON;
DECLARE @dbs TABLE (name NVARCHAR(128), database_id INT);
DECLARE @dbName NVARCHAR(128);
DECLARE @dbId INT;

DECLARE db_cursor CURSOR LOCAL FAST_FORWARD FOR
SELECT name, database_id FROM sys.databases WHERE state_desc = 'ONLINE' AND name NOT IN ('master','tempdb','model','msdb');

OPEN db_cursor;
FETCH NEXT FROM db_cursor INTO @dbName, @dbId;

WHILE @@FETCH_STATUS = 0
BEGIN
    BEGIN TRY
        IF (OBJECT_ID(QUOTENAME(@dbName) + '.[dbo].[Products]', 'U') IS NOT NULL 
            OR OBJECT_ID(QUOTENAME(@dbName) + '.[dbo].[Customers]', 'U') IS NOT NULL)
           AND (OBJECT_ID(QUOTENAME(@dbName) + '.[dbo].[BusinessProducts]', 'U') IS NOT NULL 
                OR OBJECT_ID(QUOTENAME(@dbName) + '.[dbo].[BusinessCustomers]', 'U') IS NOT NULL
                OR OBJECT_ID(QUOTENAME(@dbName) + '.[dbo].[DocumentDetails]', 'U') IS NOT NULL
                OR OBJECT_ID(QUOTENAME(@dbName) + '.[dbo].[ProductPrices]', 'U') IS NOT NULL)
        BEGIN
            INSERT INTO @dbs VALUES (@dbName, @dbId);
        END
    END TRY
    BEGIN CATCH
    END CATCH
    FETCH NEXT FROM db_cursor INTO @dbName, @dbId;
END

CLOSE db_cursor;
DEALLOCATE db_cursor;

SELECT name AS ACIKLAMA, database_id AS IND FROM @dbs ORDER BY name;";

                DataTable dtForza = SqlIslemleri.VerileriTabloyaDoldur(qForza);
                if (dtForza == null || dtForza.Rows.Count == 0)
                {
                    dtForza = SqlIslemleri.VerileriTabloyaDoldur(@"SELECT name AS ACIKLAMA, database_id AS IND FROM sys.databases WHERE state_desc = 'ONLINE' AND name LIKE '%FORZA%' ORDER BY name");
                }

                if (dtForza != null && dtForza.Rows.Count > 0)
                {
                    cmbVeposForzaDb.DisplayMember = "ACIKLAMA";
                    cmbVeposForzaDb.ValueMember = "IND";
                    cmbVeposForzaDb.DataSource = dtForza;

                    if (!string.IsNullOrEmpty(comboBox1.Text))
                    {
                        int fIdx = cmbVeposForzaDb.FindStringExact(comboBox1.Text);
                        if (fIdx >= 0) cmbVeposForzaDb.SelectedIndex = fIdx;
                    }
                    if (cmbVeposForzaDb.SelectedIndex < 0 && cmbVeposForzaDb.Items.Count > 0)
                    {
                        int fIdx = cmbVeposForzaDb.FindString("FORZA");
                        if (fIdx >= 0) cmbVeposForzaDb.SelectedIndex = fIdx;
                        else cmbVeposForzaDb.SelectedIndex = 0;
                    }
                }

                // 2. Vepos DB'leri doldur (TBLSPOSSTOKLAR veya TBLSPOSCARILER tablosu olan Vepos veritabanları)
                string qVepos = @"SET NOCOUNT ON;
DECLARE @dbsV TABLE (name NVARCHAR(128), database_id INT);
DECLARE @dbNameV NVARCHAR(128);
DECLARE @dbIdV INT;

DECLARE db_cursorV CURSOR LOCAL FAST_FORWARD FOR
SELECT name, database_id FROM sys.databases WHERE state_desc = 'ONLINE' AND name NOT IN ('master','tempdb','model','msdb');

OPEN db_cursorV;
FETCH NEXT FROM db_cursorV INTO @dbNameV, @dbIdV;

WHILE @@FETCH_STATUS = 0
BEGIN
    BEGIN TRY
        IF OBJECT_ID(QUOTENAME(@dbNameV) + '.[dbo].[TBLSPOSSTOKLAR]', 'U') IS NOT NULL
           OR OBJECT_ID(QUOTENAME(@dbNameV) + '.[dbo].[TBLSPOSCARILER]', 'U') IS NOT NULL
        BEGIN
            INSERT INTO @dbsV VALUES (@dbNameV, @dbIdV);
        END
    END TRY
    BEGIN CATCH
    END CATCH
    FETCH NEXT FROM db_cursorV INTO @dbNameV, @dbIdV;
END

CLOSE db_cursorV;
DEALLOCATE db_cursorV;

SELECT name AS ACIKLAMA, database_id AS IND FROM @dbsV ORDER BY name;";

                DataTable dtVepos = SqlIslemleri.VerileriTabloyaDoldur(qVepos);
                if (dtVepos == null || dtVepos.Rows.Count == 0)
                {
                    dtVepos = SqlIslemleri.VerileriTabloyaDoldur(@"SELECT name AS ACIKLAMA, database_id AS IND FROM sys.databases WHERE state_desc = 'ONLINE' AND (name LIKE '%VEPOS%' OR name LIKE '%POS%') ORDER BY name");
                }

                if (dtVepos != null && dtVepos.Rows.Count > 0)
                {
                    cmbVeposDb.DisplayMember = "ACIKLAMA";
                    cmbVeposDb.ValueMember = "IND";
                    cmbVeposDb.DataSource = dtVepos;

                    int vIdx = cmbVeposDb.FindString("vepos");
                    if (vIdx >= 0) cmbVeposDb.SelectedIndex = vIdx;
                    else cmbVeposDb.SelectedIndex = 0;
                }

                // 3. Durum Filtresi ComboBox'ını doldur
                VeposFiltreleriniYenile();
            }
            catch (Exception ex)
            {
                WriteLog("Vepos DB doldurma hatası: " + ex.Message, "VeposLog");
            }
        }

        private void GuncelleVeposKpiKartlari()
        {
            try
            {
                string fDb = cmbVeposForzaDb != null ? cmbVeposForzaDb.Text.Trim() : "";
                string vDb = cmbVeposDb != null ? cmbVeposDb.Text.Trim() : "";

                if (string.IsNullOrEmpty(fDb))
                {
                    lblVeposKpi1Val.Text = "0";
                    lblVeposKpi2Val.Text = "0";
                    lblVeposKpi3Val.Text = "0";
                    lblVeposKpi4Val.Text = "0";
                    return;
                }

                if (_aktifVeposMod == VeposModu.Urunler)
                {
                    // Toplam Forza Ürün Sayısı
                    string sForza = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM [" + fDb + "]..[Products] WITH (NOLOCK)");
                    lblVeposKpi1Val.Text = string.IsNullOrEmpty(sForza) ? "0" : Convert.ToInt64(sForza).ToString("N0");

                    // Toplam Vepos Stok Sayısı
                    if (!string.IsNullOrEmpty(vDb))
                    {
                        string sVepos = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM [" + vDb + "]..[TBLSPOSSTOKLAR] WITH (NOLOCK)");
                        lblVeposKpi2Val.Text = string.IsNullOrEmpty(sVepos) ? "0" : Convert.ToInt64(sVepos).ToString("N0");
                    }
                    else
                    {
                        lblVeposKpi2Val.Text = "-";
                    }

                    // Tablodaki Eşleşmiş Kayıt Sayısı
                    string sHaritalanan = SqlIslemleri.TekVeriOku("IF OBJECT_ID('[" + fDb + "]..[ProductVeposMappings]', 'U') IS NOT NULL SELECT COUNT(*) FROM [" + fDb + "]..[ProductVeposMappings] WITH (NOLOCK) ELSE SELECT 0");
                    lblVeposKpi3Val.Text = string.IsNullOrEmpty(sHaritalanan) ? "0" : Convert.ToInt64(sHaritalanan).ToString("N0");

                    // Ortak eşleşen ürün sayısı
                    if (_tumVeposMappingListesi != null)
                    {
                        int ortakSayisi = _tumVeposMappingListesi.Count(x => x.IsOrtak);
                        lblVeposKpi4Val.Text = ortakSayisi.ToString("N0");
                    }
                    else
                    {
                        lblVeposKpi4Val.Text = "0";
                    }
                }
                else
                {
                    // Toplam Forza Cari Sayısı
                    string sForza = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM [" + fDb + "]..[Customers] WITH (NOLOCK)");
                    lblVeposKpi1Val.Text = string.IsNullOrEmpty(sForza) ? "0" : Convert.ToInt64(sForza).ToString("N0");

                    // Toplam Vepos Cari Sayısı
                    if (!string.IsNullOrEmpty(vDb))
                    {
                        string sVepos = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM [" + vDb + "]..[TBLSPOSCARILER] WITH (NOLOCK)");
                        lblVeposKpi2Val.Text = string.IsNullOrEmpty(sVepos) ? "0" : Convert.ToInt64(sVepos).ToString("N0");
                    }
                    else
                    {
                        lblVeposKpi2Val.Text = "-";
                    }

                    // Tablodaki Eşleşmiş Cari Sayısı
                    string sHaritalanan = SqlIslemleri.TekVeriOku("IF OBJECT_ID('[" + fDb + "]..[CustomerVeposMappings]', 'U') IS NOT NULL SELECT COUNT(*) FROM [" + fDb + "]..[CustomerVeposMappings] WITH (NOLOCK) ELSE SELECT 0");
                    lblVeposKpi3Val.Text = string.IsNullOrEmpty(sHaritalanan) ? "0" : Convert.ToInt64(sHaritalanan).ToString("N0");

                    // Ortak eşleşen cari sayısı
                    if (_tumVeposCustomerMappingListesi != null)
                    {
                        int ortakSayisi = _tumVeposCustomerMappingListesi.Count(x => x.IsOrtak);
                        lblVeposKpi4Val.Text = ortakSayisi.ToString("N0");
                    }
                    else
                    {
                        lblVeposKpi4Val.Text = "0";
                    }
                }
            }
            catch (Exception ex)
            {
                WriteLog("Vepos KPI güncelleme hatası: " + ex.Message, "VeposLog");
            }
        }

        private void VeposTabloKontrolEtVeOlustur(string fDb, bool sessiz = false)
        {
            if (string.IsNullOrEmpty(fDb)) return;

            string ddl = @"
-- =============================================
-- 1. ÜRÜN EŞLEŞTİRME VE LOG TABLOLARI
-- =============================================
IF NOT EXISTS (SELECT * FROM [" + fDb + @"].sys.tables WHERE name = 'ProductVeposMappings' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE [" + fDb + @"].[dbo].[ProductVeposMappings] (
        [Id] UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_ProductVeposMappings] PRIMARY KEY NONCLUSTERED DEFAULT (NEWID()),
        [ProductId] UNIQUEIDENTIFIER NOT NULL,
        [VeposStockId] UNIQUEIDENTIFIER NOT NULL,
        [ProductCode] NVARCHAR(500) NOT NULL,
        [VeposStockCode] NVARCHAR(200) NULL,
        [VeposDatabaseName] NVARCHAR(128) NOT NULL,
        [CreatedAt] DATETIME2(7) NOT NULL CONSTRAINT [DF_ProductVeposMappings_CreatedAt] DEFAULT (GETDATE()),
        [UpdatedAt] DATETIME2(7) NULL,
        [IsActive] BIT NOT NULL CONSTRAINT [DF_ProductVeposMappings_IsActive] DEFAULT ((1)),
        [OldProductId] UNIQUEIDENTIFIER NULL,
        [IsSwapped] BIT NOT NULL CONSTRAINT [DF_ProductVeposMappings_IsSwapped] DEFAULT ((0)),
        [SwappedAt] DATETIME2(7) NULL,
        CONSTRAINT [UQ_ProductVeposMappings_ProductId] UNIQUE NONCLUSTERED ([ProductId]),
        CONSTRAINT [UQ_ProductVeposMappings_Code_VeposDb] UNIQUE NONCLUSTERED ([ProductCode], [VeposDatabaseName])
    );

    CREATE NONCLUSTERED INDEX [IX_ProductVeposMappings_ProductCode] ON [" + fDb + @"].[dbo].[ProductVeposMappings] ([ProductCode]);
    CREATE NONCLUSTERED INDEX [IX_ProductVeposMappings_VeposStockId] ON [" + fDb + @"].[dbo].[ProductVeposMappings] ([VeposStockId]);
END
ELSE
BEGIN
    IF COL_LENGTH('[" + fDb + @"].[dbo].[ProductVeposMappings]', 'VeposDatabaseName') IS NULL
    BEGIN
        ALTER TABLE [" + fDb + @"].[dbo].[ProductVeposMappings] ADD [VeposDatabaseName] NVARCHAR(128) NULL;
        EXEC('UPDATE [' + '" + fDb + @"' + '].[dbo].[ProductVeposMappings] SET [VeposDatabaseName] = ''vepos'' WHERE [VeposDatabaseName] IS NULL');
    END

    IF COL_LENGTH('[" + fDb + @"].[dbo].[ProductVeposMappings]', 'VeposStockCode') IS NULL
        ALTER TABLE [" + fDb + @"].[dbo].[ProductVeposMappings] ADD [VeposStockCode] NVARCHAR(200) NULL;
    ELSE
        ALTER TABLE [" + fDb + @"].[dbo].[ProductVeposMappings] ALTER COLUMN [VeposStockCode] NVARCHAR(200) NULL;

    IF COL_LENGTH('[" + fDb + @"].[dbo].[ProductVeposMappings]', 'IsActive') IS NULL
        ALTER TABLE [" + fDb + @"].[dbo].[ProductVeposMappings] ADD [IsActive] BIT NOT NULL CONSTRAINT [DF_ProductVeposMappings_IsActive] DEFAULT ((1));

    IF COL_LENGTH('[" + fDb + @"].[dbo].[ProductVeposMappings]', 'OldProductId') IS NULL
        ALTER TABLE [" + fDb + @"].[dbo].[ProductVeposMappings] ADD [OldProductId] UNIQUEIDENTIFIER NULL;

    IF COL_LENGTH('[" + fDb + @"].[dbo].[ProductVeposMappings]', 'IsSwapped') IS NULL
        ALTER TABLE [" + fDb + @"].[dbo].[ProductVeposMappings] ADD [IsSwapped] BIT NOT NULL CONSTRAINT [DF_ProductVeposMappings_IsSwapped] DEFAULT ((0));

    IF COL_LENGTH('[" + fDb + @"].[dbo].[ProductVeposMappings]', 'SwappedAt') IS NULL
        ALTER TABLE [" + fDb + @"].[dbo].[ProductVeposMappings] ADD [SwappedAt] DATETIME2(7) NULL;
END

IF NOT EXISTS (SELECT * FROM [" + fDb + @"].sys.tables WHERE name = 'ProductVeposSwapLogs' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE [" + fDb + @"].[dbo].[ProductVeposSwapLogs] (
        [Id] UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_ProductVeposSwapLogs] PRIMARY KEY NONCLUSTERED DEFAULT (NEWID()),
        [BatchId] UNIQUEIDENTIFIER NOT NULL,
        [SwapDate] DATETIME2(7) NOT NULL CONSTRAINT [DF_ProductVeposSwapLogs_SwapDate] DEFAULT (GETDATE()),
        [ProductCode] NVARCHAR(500) NOT NULL,
        [ProductName] NVARCHAR(500) NULL,
        [OldProductId] UNIQUEIDENTIFIER NOT NULL,
        [NewVeposStockId] UNIQUEIDENTIFIER NOT NULL,
        [AffectedTables] NVARCHAR(1000) NULL,
        [UnitsCount] INT NOT NULL DEFAULT (0),
        [BarcodesCount] INT NOT NULL DEFAULT (0),
        [PricesCount] INT NOT NULL DEFAULT (0),
        [CategoriesCount] INT NOT NULL DEFAULT (0),
        [DocumentsCount] INT NOT NULL DEFAULT (0),
        [InventoriesCount] INT NOT NULL DEFAULT (0),
        [UnitCostsCount] INT NOT NULL DEFAULT (0),
        [MachineName] NVARCHAR(128) NULL,
        [UserName] NVARCHAR(128) NULL,
        [DatabaseName] NVARCHAR(128) NULL,
        [VeposDbName] NVARCHAR(128) NULL,
        [Status] NVARCHAR(50) NOT NULL DEFAULT ('SUCCESS'),
        [Notes] NVARCHAR(MAX) NULL
    );

    CREATE NONCLUSTERED INDEX [IX_ProductVeposSwapLogs_SwapDate] ON [" + fDb + @"].[dbo].[ProductVeposSwapLogs] ([SwapDate] DESC);
    CREATE NONCLUSTERED INDEX [IX_ProductVeposSwapLogs_ProductCode] ON [" + fDb + @"].[dbo].[ProductVeposSwapLogs] ([ProductCode]);
    CREATE NONCLUSTERED INDEX [IX_ProductVeposSwapLogs_OldProductId] ON [" + fDb + @"].[dbo].[ProductVeposSwapLogs] ([OldProductId]);
    CREATE NONCLUSTERED INDEX [IX_ProductVeposSwapLogs_NewVeposStockId] ON [" + fDb + @"].[dbo].[ProductVeposSwapLogs] ([NewVeposStockId]);
    CREATE NONCLUSTERED INDEX [IX_ProductVeposSwapLogs_BatchId] ON [" + fDb + @"].[dbo].[ProductVeposSwapLogs] ([BatchId]);
END

-- =============================================
-- 2. CARİ EŞLEŞTİRME VE LOG TABLOLARI
-- =============================================
IF NOT EXISTS (SELECT * FROM [" + fDb + @"].sys.tables WHERE name = 'CustomerVeposMappings' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE [" + fDb + @"].[dbo].[CustomerVeposMappings] (
        [Id] UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_CustomerVeposMappings] PRIMARY KEY NONCLUSTERED DEFAULT (NEWID()),
        [CustomerId] UNIQUEIDENTIFIER NOT NULL,
        [VeposCustomerId] UNIQUEIDENTIFIER NOT NULL,
        [CustomerCode] NVARCHAR(500) NOT NULL,
        [VeposCustomerCode] NVARCHAR(200) NULL,
        [VeposDatabaseName] NVARCHAR(128) NOT NULL,
        [CreatedAt] DATETIME2(7) NOT NULL CONSTRAINT [DF_CustomerVeposMappings_CreatedAt] DEFAULT (GETDATE()),
        [UpdatedAt] DATETIME2(7) NULL,
        [IsActive] BIT NOT NULL CONSTRAINT [DF_CustomerVeposMappings_IsActive] DEFAULT ((1)),
        [OldCustomerId] UNIQUEIDENTIFIER NULL,
        [IsSwapped] BIT NOT NULL CONSTRAINT [DF_CustomerVeposMappings_IsSwapped] DEFAULT ((0)),
        [SwappedAt] DATETIME2(7) NULL,
        CONSTRAINT [UQ_CustomerVeposMappings_CustomerId] UNIQUE NONCLUSTERED ([CustomerId]),
        CONSTRAINT [UQ_CustomerVeposMappings_Code_VeposDb] UNIQUE NONCLUSTERED ([CustomerCode], [VeposDatabaseName])
    );

    CREATE NONCLUSTERED INDEX [IX_CustomerVeposMappings_CustomerCode] ON [" + fDb + @"].[dbo].[CustomerVeposMappings] ([CustomerCode]);
    CREATE NONCLUSTERED INDEX [IX_CustomerVeposMappings_VeposCustomerId] ON [" + fDb + @"].[dbo].[CustomerVeposMappings] ([VeposCustomerId]);
END
ELSE
BEGIN
    IF COL_LENGTH('[" + fDb + @"].[dbo].[CustomerVeposMappings]', 'VeposDatabaseName') IS NULL
    BEGIN
        ALTER TABLE [" + fDb + @"].[dbo].[CustomerVeposMappings] ADD [VeposDatabaseName] NVARCHAR(128) NULL;
        EXEC('UPDATE [' + '" + fDb + @"' + '].[dbo].[CustomerVeposMappings] SET [VeposDatabaseName] = ''vepos'' WHERE [VeposDatabaseName] IS NULL');
    END

    IF COL_LENGTH('[" + fDb + @"].[dbo].[CustomerVeposMappings]', 'VeposCustomerCode') IS NULL
        ALTER TABLE [" + fDb + @"].[dbo].[CustomerVeposMappings] ADD [VeposCustomerCode] NVARCHAR(200) NULL;
    ELSE
        ALTER TABLE [" + fDb + @"].[dbo].[CustomerVeposMappings] ALTER COLUMN [VeposCustomerCode] NVARCHAR(200) NULL;

    IF COL_LENGTH('[" + fDb + @"].[dbo].[CustomerVeposMappings]', 'IsActive') IS NULL
        ALTER TABLE [" + fDb + @"].[dbo].[CustomerVeposMappings] ADD [IsActive] BIT NOT NULL CONSTRAINT [DF_CustomerVeposMappings_IsActive] DEFAULT ((1));

    IF COL_LENGTH('[" + fDb + @"].[dbo].[CustomerVeposMappings]', 'OldCustomerId') IS NULL
        ALTER TABLE [" + fDb + @"].[dbo].[CustomerVeposMappings] ADD [OldCustomerId] UNIQUEIDENTIFIER NULL;

    IF COL_LENGTH('[" + fDb + @"].[dbo].[CustomerVeposMappings]', 'IsSwapped') IS NULL
        ALTER TABLE [" + fDb + @"].[dbo].[CustomerVeposMappings] ADD [IsSwapped] BIT NOT NULL CONSTRAINT [DF_CustomerVeposMappings_IsSwapped] DEFAULT ((0));

    IF COL_LENGTH('[" + fDb + @"].[dbo].[CustomerVeposMappings]', 'SwappedAt') IS NULL
        ALTER TABLE [" + fDb + @"].[dbo].[CustomerVeposMappings] ADD [SwappedAt] DATETIME2(7) NULL;
END

IF NOT EXISTS (SELECT * FROM [" + fDb + @"].sys.tables WHERE name = 'CustomerVeposSwapLogs' AND schema_id = SCHEMA_ID('dbo'))
BEGIN
    CREATE TABLE [" + fDb + @"].[dbo].[CustomerVeposSwapLogs] (
        [Id] UNIQUEIDENTIFIER NOT NULL CONSTRAINT [PK_CustomerVeposSwapLogs] PRIMARY KEY NONCLUSTERED DEFAULT (NEWID()),
        [BatchId] UNIQUEIDENTIFIER NOT NULL,
        [SwapDate] DATETIME2(7) NOT NULL CONSTRAINT [DF_CustomerVeposSwapLogs_SwapDate] DEFAULT (GETDATE()),
        [CustomerCode] NVARCHAR(500) NOT NULL,
        [CustomerName] NVARCHAR(500) NULL,
        [OldCustomerId] UNIQUEIDENTIFIER NOT NULL,
        [NewVeposCustomerId] UNIQUEIDENTIFIER NOT NULL,
        [AffectedTables] NVARCHAR(1000) NULL,
        [DocumentsCount] INT NOT NULL DEFAULT (0),
        [OrdersCount] INT NOT NULL DEFAULT (0),
        [AddressesCount] INT NOT NULL DEFAULT (0),
        [CategoriesCount] INT NOT NULL DEFAULT (0),
        [BankAccountsCount] INT NOT NULL DEFAULT (0),
        [PaymentsCount] INT NOT NULL DEFAULT (0),
        [MachineName] NVARCHAR(128) NULL,
        [UserName] NVARCHAR(128) NULL,
        [DatabaseName] NVARCHAR(128) NULL,
        [VeposDbName] NVARCHAR(128) NULL,
        [Status] NVARCHAR(50) NOT NULL DEFAULT ('SUCCESS'),
        [Notes] NVARCHAR(MAX) NULL
    );

    CREATE NONCLUSTERED INDEX [IX_CustomerVeposSwapLogs_SwapDate] ON [" + fDb + @"].[dbo].[CustomerVeposSwapLogs] ([SwapDate] DESC);
    CREATE NONCLUSTERED INDEX [IX_CustomerVeposSwapLogs_CustomerCode] ON [" + fDb + @"].[dbo].[CustomerVeposSwapLogs] ([CustomerCode]);
    CREATE NONCLUSTERED INDEX [IX_CustomerVeposSwapLogs_OldCustomerId] ON [" + fDb + @"].[dbo].[CustomerVeposSwapLogs] ([OldCustomerId]);
    CREATE NONCLUSTERED INDEX [IX_CustomerVeposSwapLogs_NewVeposCustomerId] ON [" + fDb + @"].[dbo].[CustomerVeposSwapLogs] ([NewVeposCustomerId]);
    CREATE NONCLUSTERED INDEX [IX_CustomerVeposSwapLogs_BatchId] ON [" + fDb + @"].[dbo].[CustomerVeposSwapLogs] ([BatchId]);
END";

            SqlIslemleri.InsertUpdateDeleteYap(ddl);

            if (!sessiz)
            {
                MessageBox.Show("'" + fDb + "' veritabanında Ürün ve Cari eşleştirme/log tabloları ('ProductVeposMappings', 'CustomerVeposMappings', 'ProductVeposSwapLogs', 'CustomerVeposSwapLogs') başarıyla doğrulandı/oluşturuldu.", "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnVeposTabloOlustur_Click(object sender, EventArgs e)
        {
            try
            {
                string fDb = cmbVeposForzaDb != null ? cmbVeposForzaDb.Text.Trim() : "";
                if (string.IsNullOrEmpty(fDb))
                {
                    MessageBox.Show("Lütfen önce bir Forza veritabanı seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                VeposTabloKontrolEtVeOlustur(fDb, false);
                GuncelleVeposKpiKartlari();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Tablo kontrol edilirken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnVeposTara_Click(object sender, EventArgs e)
        {
            string fDb = cmbVeposForzaDb != null ? cmbVeposForzaDb.Text.Trim() : "";
            string vDb = cmbVeposDb != null ? cmbVeposDb.Text.Trim() : "";

            if (string.IsNullOrEmpty(fDb) || string.IsNullOrEmpty(vDb))
            {
                MessageBox.Show("Lütfen hem Forza hem de Vepos veritabanını seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                if (pbVepos != null) pbVepos.Visible = true;
                string turMetin = _aktifVeposMod == VeposModu.Cariler ? "Cariler / Müşteriler" : "Ürünler / Stoklar";
                if (lblVeposStatus != null) lblVeposStatus.Text = string.Format("{0} ve eşleşmeler taranıyor (Forza & Vepos)...", turMetin);
                Application.DoEvents();

                // 1. Önce mapping tablolarının varlığını doğrula
                VeposTabloKontrolEtVeOlustur(fDb, true);

                if (_aktifVeposMod == VeposModu.Urunler)
                {
                    // 2. ÜRÜNLER İÇİN FULL OUTER JOIN
                    string q = @"
SELECT 
    COALESCE(p.Code, v.KODU) AS ProductCode,
    ISNULL(p.Name, '-') AS ForzaProductName,
    ISNULL(v.ADI, '-') AS VeposProductName,
    ISNULL(p.Id, '00000000-0000-0000-0000-000000000000') AS ForzaProductId,
    ISNULL(v.IND, '00000000-0000-0000-0000-000000000000') AS VeposStockId,
    m.Id AS MappingId,
    m.CreatedAt AS KayitTarihi,
    m.OldProductId,
    m.IsSwapped,
    m.SwappedAt,
    CASE 
        WHEN p.Code IS NOT NULL AND v.KODU IS NOT NULL AND m.Id IS NOT NULL THEN 'Kaydedildi'
        WHEN p.Code IS NOT NULL AND v.KODU IS NOT NULL THEN 'Eşleşti (Yeni)'
        WHEN p.Code IS NOT NULL AND v.KODU IS NULL THEN 'Sadece Forza''da Var'
        WHEN p.Code IS NULL AND v.KODU IS NOT NULL THEN 'Sadece Vepos''ta Var'
        ELSE 'Bilinmiyor'
    END AS Durum,
    CASE WHEN p.Code IS NOT NULL AND v.KODU IS NOT NULL THEN 1 ELSE 0 END AS IsOrtak,
    CASE WHEN p.Code IS NOT NULL AND v.KODU IS NULL THEN 1 ELSE 0 END AS SadeceForza,
    CASE WHEN p.Code IS NULL AND v.KODU IS NOT NULL THEN 1 ELSE 0 END AS SadeceVepos
FROM [" + fDb + @"]..[Products] p WITH (NOLOCK)
FULL OUTER JOIN [" + vDb + @"]..[TBLSPOSSTOKLAR] v WITH (NOLOCK)
    ON LTRIM(RTRIM(p.Code)) = LTRIM(RTRIM(v.KODU))
LEFT JOIN [" + fDb + @"]..[ProductVeposMappings] m WITH (NOLOCK)
    ON (LTRIM(RTRIM(m.ProductCode)) = LTRIM(RTRIM(COALESCE(p.Code, v.KODU))) AND (m.VeposDatabaseName = '" + vDb + @"' OR m.VeposDatabaseName IS NULL))
ORDER BY 
    CASE 
        WHEN p.Code IS NOT NULL AND v.KODU IS NOT NULL THEN 1
        WHEN p.Code IS NOT NULL THEN 2
        ELSE 3
    END ASC,
    COALESCE(p.Code, v.KODU) ASC;";

                    DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(q);
                    _tumVeposMappingListesi = new List<TrendyolProduct.Models.VeposMappingModel>();

                    if (dt != null && dt.Rows.Count > 0)
                    {
                        int sira = 1;
                        foreach (DataRow row in dt.Rows)
                        {
                            var m = new TrendyolProduct.Models.VeposMappingModel();
                            m.SiraNo = sira++;
                            m.ProductCode = row["ProductCode"] != DBNull.Value ? row["ProductCode"].ToString() : "";
                            m.ForzaProductName = row["ForzaProductName"] != DBNull.Value ? row["ForzaProductName"].ToString() : "";
                            m.VeposProductName = row["VeposProductName"] != DBNull.Value ? row["VeposProductName"].ToString() : "";

                            if (row["ForzaProductId"] != DBNull.Value)
                                m.ForzaProductId = (Guid)row["ForzaProductId"];

                            if (row["VeposStockId"] != DBNull.Value)
                                m.VeposStockId = (Guid)row["VeposStockId"];

                            m.MappingId = row["MappingId"] != DBNull.Value ? row["MappingId"].ToString() : "";
                            m.KayitliMi = !string.IsNullOrEmpty(m.MappingId);
                            m.Durum = row["Durum"] != DBNull.Value ? row["Durum"].ToString() : "";

                            if (row.Table.Columns.Contains("IsOrtak") && row["IsOrtak"] != DBNull.Value)
                                m.IsOrtak = Convert.ToInt32(row["IsOrtak"]) == 1;

                            if (row.Table.Columns.Contains("SadeceForza") && row["SadeceForza"] != DBNull.Value)
                                m.SadeceForza = Convert.ToInt32(row["SadeceForza"]) == 1;

                            if (row.Table.Columns.Contains("SadeceVepos") && row["SadeceVepos"] != DBNull.Value)
                                m.SadeceVepos = Convert.ToInt32(row["SadeceVepos"]) == 1;

                            if (row["KayitTarihi"] != DBNull.Value)
                                m.KayitTarihi = Convert.ToDateTime(row["KayitTarihi"]);

                            if (row.Table.Columns.Contains("OldProductId") && row["OldProductId"] != DBNull.Value)
                                m.OldProductId = (Guid)row["OldProductId"];

                            if (row.Table.Columns.Contains("IsSwapped") && row["IsSwapped"] != DBNull.Value)
                                m.IsSwapped = Convert.ToBoolean(row["IsSwapped"]);

                            if (row.Table.Columns.Contains("SwappedAt") && row["SwappedAt"] != DBNull.Value)
                                m.SwappedAt = Convert.ToDateTime(row["SwappedAt"]);

                            _tumVeposMappingListesi.Add(m);
                        }
                    }

                    FiltreleVeGosterVeposGrid();
                    GuncelleVeposKpiKartlari();

                    int ortakSayi = _tumVeposMappingListesi.Count(x => x.IsOrtak);
                    int sadeceForza = _tumVeposMappingListesi.Count(x => x.SadeceForza);
                    int sadeceVepos = _tumVeposMappingListesi.Count(x => x.SadeceVepos);

                    if (lblVeposStatus != null)
                        lblVeposStatus.Text = string.Format("Ürün taraması tamamlandı: Toplam {0} ürün (Ortak: {1}, Sadece Forza: {2}, Sadece Vepos: {3})", 
                            _tumVeposMappingListesi.Count, ortakSayi, sadeceForza, sadeceVepos);
                }
                else
                {
                    // 2. CARİLER İÇİN FULL OUTER JOIN
                    string qCust = @"
SELECT 
    COALESCE(c.CustomerNumber, v.KODU) AS CustomerCode,
    ISNULL(c.Name, '-') AS ForzaCustomerName,
    ISNULL(COALESCE(v.FIRMAADI, v.ADI), '-') AS VeposCustomerName,
    ISNULL(c.Id, '00000000-0000-0000-0000-000000000000') AS ForzaCustomerId,
    ISNULL(v.IND, '00000000-0000-0000-0000-000000000000') AS VeposCustomerId,
    m.Id AS MappingId,
    m.CreatedAt AS KayitTarihi,
    m.OldCustomerId,
    m.IsSwapped,
    m.SwappedAt,
    CASE 
        WHEN c.CustomerNumber IS NOT NULL AND v.KODU IS NOT NULL AND m.Id IS NOT NULL THEN 'Kaydedildi'
        WHEN c.CustomerNumber IS NOT NULL AND v.KODU IS NOT NULL THEN 'Eşleşti (Yeni)'
        WHEN c.CustomerNumber IS NOT NULL AND v.KODU IS NULL THEN 'Sadece Forza''da Var'
        WHEN c.CustomerNumber IS NULL AND v.KODU IS NOT NULL THEN 'Sadece Vepos''ta Var'
        ELSE 'Bilinmiyor'
    END AS Durum,
    CASE WHEN c.CustomerNumber IS NOT NULL AND v.KODU IS NOT NULL THEN 1 ELSE 0 END AS IsOrtak,
    CASE WHEN c.CustomerNumber IS NOT NULL AND v.KODU IS NULL THEN 1 ELSE 0 END AS SadeceForza,
    CASE WHEN c.CustomerNumber IS NULL AND v.KODU IS NOT NULL THEN 1 ELSE 0 END AS SadeceVepos
FROM [" + fDb + @"]..[Customers] c WITH (NOLOCK)
FULL OUTER JOIN [" + vDb + @"]..[TBLSPOSCARILER] v WITH (NOLOCK)
    ON LTRIM(RTRIM(c.CustomerNumber)) = LTRIM(RTRIM(v.KODU))
LEFT JOIN [" + fDb + @"]..[CustomerVeposMappings] m WITH (NOLOCK)
    ON (LTRIM(RTRIM(m.CustomerCode)) = LTRIM(RTRIM(COALESCE(c.CustomerNumber, v.KODU))) AND (m.VeposDatabaseName = '" + vDb + @"' OR m.VeposDatabaseName IS NULL))
ORDER BY 
    CASE 
        WHEN c.CustomerNumber IS NOT NULL AND v.KODU IS NOT NULL THEN 1
        WHEN c.CustomerNumber IS NOT NULL THEN 2
        ELSE 3
    END ASC,
    COALESCE(c.CustomerNumber, v.KODU) ASC;";

                    DataTable dtCust = SqlIslemleri.VerileriTabloyaDoldur(qCust);
                    _tumVeposCustomerMappingListesi = new List<TrendyolProduct.Models.VeposCustomerMappingModel>();

                    if (dtCust != null && dtCust.Rows.Count > 0)
                    {
                        int sira = 1;
                        foreach (DataRow row in dtCust.Rows)
                        {
                            var m = new TrendyolProduct.Models.VeposCustomerMappingModel();
                            m.SiraNo = sira++;
                            m.CustomerCode = row["CustomerCode"] != DBNull.Value ? row["CustomerCode"].ToString() : "";
                            m.ForzaCustomerName = row["ForzaCustomerName"] != DBNull.Value ? row["ForzaCustomerName"].ToString() : "";
                            m.VeposCustomerName = row["VeposCustomerName"] != DBNull.Value ? row["VeposCustomerName"].ToString() : "";

                            if (row["ForzaCustomerId"] != DBNull.Value)
                                m.ForzaCustomerId = (Guid)row["ForzaCustomerId"];

                            if (row["VeposCustomerId"] != DBNull.Value)
                                m.VeposCustomerId = (Guid)row["VeposCustomerId"];

                            m.MappingId = row["MappingId"] != DBNull.Value ? row["MappingId"].ToString() : "";
                            m.KayitliMi = !string.IsNullOrEmpty(m.MappingId);
                            m.Durum = row["Durum"] != DBNull.Value ? row["Durum"].ToString() : "";

                            if (row.Table.Columns.Contains("IsOrtak") && row["IsOrtak"] != DBNull.Value)
                                m.IsOrtak = Convert.ToInt32(row["IsOrtak"]) == 1;

                            if (row.Table.Columns.Contains("SadeceForza") && row["SadeceForza"] != DBNull.Value)
                                m.SadeceForza = Convert.ToInt32(row["SadeceForza"]) == 1;

                            if (row.Table.Columns.Contains("SadeceVepos") && row["SadeceVepos"] != DBNull.Value)
                                m.SadeceVepos = Convert.ToInt32(row["SadeceVepos"]) == 1;

                            if (row["KayitTarihi"] != DBNull.Value)
                                m.KayitTarihi = Convert.ToDateTime(row["KayitTarihi"]);

                            if (row.Table.Columns.Contains("OldCustomerId") && row["OldCustomerId"] != DBNull.Value)
                                m.OldCustomerId = (Guid)row["OldCustomerId"];

                            if (row.Table.Columns.Contains("IsSwapped") && row["IsSwapped"] != DBNull.Value)
                                m.IsSwapped = Convert.ToBoolean(row["IsSwapped"]);

                            if (row.Table.Columns.Contains("SwappedAt") && row["SwappedAt"] != DBNull.Value)
                                m.SwappedAt = Convert.ToDateTime(row["SwappedAt"]);

                            _tumVeposCustomerMappingListesi.Add(m);
                        }
                    }

                    FiltreleVeGosterVeposGrid();
                    GuncelleVeposKpiKartlari();

                    int ortakSayi = _tumVeposCustomerMappingListesi.Count(x => x.IsOrtak);
                    int sadeceForza = _tumVeposCustomerMappingListesi.Count(x => x.SadeceForza);
                    int sadeceVepos = _tumVeposCustomerMappingListesi.Count(x => x.SadeceVepos);

                    if (lblVeposStatus != null)
                        lblVeposStatus.Text = string.Format("Cari taraması tamamlandı: Toplam {0} cari (Ortak: {1}, Sadece Forza: {2}, Sadece Vepos: {3})", 
                            _tumVeposCustomerMappingListesi.Count, ortakSayi, sadeceForza, sadeceVepos);
                }
            }
            catch (Exception ex)
            {
                WriteLog("Vepos tarama hatası: " + ex.Message, "VeposLog");
                MessageBox.Show("Tarama işlemi sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (pbVepos != null) pbVepos.Visible = false;
                Cursor = Cursors.Default;
            }
        }

        private void FiltreleVeGosterVeposGrid()
        {
            try
            {
                string arama = (txtVeposArama != null ? txtVeposArama.Text : "").Trim().ToLower();
                int filtreIdx = cmbVeposFiltre != null ? cmbVeposFiltre.SelectedIndex : 0;

                dgvVeposMapping.AutoGenerateColumns = false;

                if (_aktifVeposMod == VeposModu.Urunler)
                {
                    if (_tumVeposMappingListesi == null) return;

                    colVeposCode.HeaderText = "Ürün Kodu";
                    colVeposForzaName.HeaderText = "Forza Ürün Adı";
                    colVeposVeposName.HeaderText = "Vepos Stok Adı";
                    colVeposForzaId.HeaderText = "Forza Product ID";
                    colVeposVeposId.HeaderText = "Vepos Stock ID";

                    colVeposSira.DataPropertyName = "SiraNo";
                    colVeposDurum.DataPropertyName = "Durum";
                    colVeposCode.DataPropertyName = "ProductCode";
                    colVeposForzaName.DataPropertyName = "ForzaProductName";
                    colVeposVeposName.DataPropertyName = "VeposProductName";
                    colVeposForzaId.DataPropertyName = "ForzaProductId";
                    colVeposVeposId.DataPropertyName = "VeposStockId";
                    if (dgvVeposMapping.Columns.Contains("colVeposIdDurumu"))
                        dgvVeposMapping.Columns["colVeposIdDurumu"].DataPropertyName = "IdDurumu";
                    colVeposKayitTarihi.DataPropertyName = "KayitTarihi";

                    var list = _tumVeposMappingListesi.AsEnumerable();

                    if (filtreIdx == 1) list = list.Where(x => x.IsOrtak);
                    else if (filtreIdx == 2) list = list.Where(x => x.KayitliMi);
                    else if (filtreIdx == 3) list = list.Where(x => x.IsOrtak && !x.KayitliMi);
                    else if (filtreIdx == 4) list = list.Where(x => x.IsIdEsit);
                    else if (filtreIdx == 5) list = list.Where(x => x.IsOrtak && !x.IsIdEsit);
                    else if (filtreIdx == 6) list = list.Where(x => x.SadeceForza);
                    else if (filtreIdx == 7) list = list.Where(x => x.SadeceVepos);

                    if (!string.IsNullOrEmpty(arama))
                    {
                        list = list.Where(x =>
                            (x.ProductCode != null && x.ProductCode.ToLower().Contains(arama)) ||
                            (x.ForzaProductName != null && x.ForzaProductName.ToLower().Contains(arama)) ||
                            (x.VeposProductName != null && x.VeposProductName.ToLower().Contains(arama)) ||
                            (x.ForzaProductId != Guid.Empty && x.ForzaProductId.ToString().ToLower().Contains(arama)) ||
                            (x.VeposStockId != Guid.Empty && x.VeposStockId.ToString().ToLower().Contains(arama))
                        );
                    }

                    var sonuc = list.ToList();
                    dgvVeposMapping.DataSource = null;
                    dgvVeposMapping.DataSource = sonuc;

                    if (lblVeposGridOzet != null)
                    {
                        int ortak = _tumVeposMappingListesi.Count(x => x.IsOrtak);
                        int sForza = _tumVeposMappingListesi.Count(x => x.SadeceForza);
                        int sVepos = _tumVeposMappingListesi.Count(x => x.SadeceVepos);

                        lblVeposGridOzet.Text = string.Format("Gösterilen Ürün: {0} / Toplam: {1} (Ortak: {2}, Sadece Forza: {3}, Sadece Vepos: {4})",
                            sonuc.Count, _tumVeposMappingListesi.Count, ortak, sForza, sVepos);
                    }
                }
                else
                {
                    if (_tumVeposCustomerMappingListesi == null) return;

                    colVeposCode.HeaderText = "Cari Kodu";
                    colVeposForzaName.HeaderText = "Forza Cari Adı";
                    colVeposVeposName.HeaderText = "Vepos Cari Adı";
                    colVeposForzaId.HeaderText = "Forza Customer ID";
                    colVeposVeposId.HeaderText = "Vepos Cari IND";

                    colVeposSira.DataPropertyName = "SiraNo";
                    colVeposDurum.DataPropertyName = "Durum";
                    colVeposCode.DataPropertyName = "CustomerCode";
                    colVeposForzaName.DataPropertyName = "ForzaCustomerName";
                    colVeposVeposName.DataPropertyName = "VeposCustomerName";
                    colVeposForzaId.DataPropertyName = "ForzaCustomerId";
                    colVeposVeposId.DataPropertyName = "VeposCustomerId";
                    if (dgvVeposMapping.Columns.Contains("colVeposIdDurumu"))
                        dgvVeposMapping.Columns["colVeposIdDurumu"].DataPropertyName = "IdDurumu";
                    colVeposKayitTarihi.DataPropertyName = "KayitTarihi";

                    var list = _tumVeposCustomerMappingListesi.AsEnumerable();

                    if (filtreIdx == 1) list = list.Where(x => x.IsOrtak);
                    else if (filtreIdx == 2) list = list.Where(x => x.KayitliMi);
                    else if (filtreIdx == 3) list = list.Where(x => x.IsOrtak && !x.KayitliMi);
                    else if (filtreIdx == 4) list = list.Where(x => x.IsIdEsit);
                    else if (filtreIdx == 5) list = list.Where(x => x.IsOrtak && !x.IsIdEsit);
                    else if (filtreIdx == 6) list = list.Where(x => x.SadeceForza);
                    else if (filtreIdx == 7) list = list.Where(x => x.SadeceVepos);

                    if (!string.IsNullOrEmpty(arama))
                    {
                        list = list.Where(x =>
                            (x.CustomerCode != null && x.CustomerCode.ToLower().Contains(arama)) ||
                            (x.ForzaCustomerName != null && x.ForzaCustomerName.ToLower().Contains(arama)) ||
                            (x.VeposCustomerName != null && x.VeposCustomerName.ToLower().Contains(arama)) ||
                            (x.ForzaCustomerId != Guid.Empty && x.ForzaCustomerId.ToString().ToLower().Contains(arama)) ||
                            (x.VeposCustomerId != Guid.Empty && x.VeposCustomerId.ToString().ToLower().Contains(arama))
                        );
                    }

                    var sonuc = list.ToList();
                    dgvVeposMapping.DataSource = null;
                    dgvVeposMapping.DataSource = sonuc;

                    if (lblVeposGridOzet != null)
                    {
                        int ortak = _tumVeposCustomerMappingListesi.Count(x => x.IsOrtak);
                        int sForza = _tumVeposCustomerMappingListesi.Count(x => x.SadeceForza);
                        int sVepos = _tumVeposCustomerMappingListesi.Count(x => x.SadeceVepos);

                        lblVeposGridOzet.Text = string.Format("Gösterilen Cari: {0} / Toplam: {1} (Ortak: {2}, Sadece Forza: {3}, Sadece Vepos: {4})",
                            sonuc.Count, _tumVeposCustomerMappingListesi.Count, ortak, sForza, sVepos);
                    }
                }
            }
            catch (Exception ex)
            {
                WriteLog("Grid filtreleme hatası: " + ex.Message, "VeposLog");
            }
        }

        private void btnVeposKaydet_Click(object sender, EventArgs e)
        {
            string fDb = cmbVeposForzaDb != null ? cmbVeposForzaDb.Text.Trim() : "";
            string vDb = cmbVeposDb != null ? cmbVeposDb.Text.Trim() : "";

            if (string.IsNullOrEmpty(fDb) || string.IsNullOrEmpty(vDb))
            {
                MessageBox.Show("Lütfen Forza DB ve Vepos DB veritabanlarını seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_aktifVeposMod == VeposModu.Urunler)
            {
                if (_tumVeposMappingListesi == null || _tumVeposMappingListesi.Count == 0)
                {
                    MessageBox.Show("Lütfen önce ürün eşleşmelerini taratınız.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var yeniListesi = _tumVeposMappingListesi.Where(x => x.IsOrtak && !x.KayitliMi).ToList();
                if (yeniListesi.Count == 0)
                {
                    MessageBox.Show("Taranan tüm ortak ürün eşleşmeleri zaten '" + fDb + "..ProductVeposMappings' tablosunda kayıtlı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var dr = MessageBox.Show(string.Format("'{0}' veritabanına {1} adet yeni ortak ürün eşleşmesi kaydedilecek.\\n\\nOnaylıyor musunuz?", fDb, yeniListesi.Count), "Kayıt Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (dr != DialogResult.Yes) return;

                try
                {
                    Cursor = Cursors.WaitCursor;
                    if (pbVepos != null) pbVepos.Visible = true;
                    if (lblVeposStatus != null) lblVeposStatus.Text = "Ürün eşleşmeleri kaydediliyor...";
                    Application.DoEvents();

                    VeposTabloKontrolEtVeOlustur(fDb, true);

                    int batchSize = 100;
                    int toplamEklenen = 0;

                    for (int i = 0; i < yeniListesi.Count; i += batchSize)
                    {
                        var chunk = yeniListesi.Skip(i).Take(batchSize).ToList();
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine("SET NOCOUNT ON;");

                        foreach (var item in chunk)
                        {
                            string safeCode = (item.ProductCode ?? "").Replace("'", "''");
                            sb.AppendLine(string.Format(@"
IF NOT EXISTS (SELECT 1 FROM [{0}]..[ProductVeposMappings] WHERE ProductCode = '{1}' AND (VeposDatabaseName = '{2}' OR VeposDatabaseName IS NULL))
BEGIN
    IF COL_LENGTH('[{0}].[dbo].[ProductVeposMappings]', 'VeposStockCode') IS NOT NULL
    BEGIN
        INSERT INTO [{0}]..[ProductVeposMappings] ([Id], [ProductId], [VeposStockId], [ProductCode], [VeposStockCode], [VeposDatabaseName], [CreatedAt], [IsActive])
        VALUES (NEWID(), '{3}', '{4}', '{1}', '{1}', '{2}', GETDATE(), 1);
    END
    ELSE
    BEGIN
        INSERT INTO [{0}]..[ProductVeposMappings] ([Id], [ProductId], [VeposStockId], [ProductCode], [VeposDatabaseName], [CreatedAt], [IsActive])
        VALUES (NEWID(), '{3}', '{4}', '{1}', '{2}', GETDATE(), 1);
    END
END", fDb, safeCode, vDb, item.ForzaProductId, item.VeposStockId));
                        }

                        SqlIslemleri.InsertUpdateDeleteYap(sb.ToString());
                        toplamEklenen += chunk.Count;
                    }

                    MessageBox.Show(string.Format("{0} adet ürün eşleşmesi başarıyla '{1}..ProductVeposMappings' tablosuna kaydedildi.", toplamEklenen, fDb), "İşlem Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    try { string rMsg; RedisYardimcisi.FlushAll(out rMsg); } catch { }

                    btnVeposTara_Click(null, null);
                }
                catch (Exception ex)
                {
                    WriteLog("Vepos ürün kayıt hatası: " + ex.Message, "VeposLog");
                    MessageBox.Show("Kaydetme işlemi sırasında hata oluştu:\\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (pbVepos != null) pbVepos.Visible = false;
                    Cursor = Cursors.Default;
                }
            }
            else
            {
                // CARİLER KAYDET
                if (_tumVeposCustomerMappingListesi == null || _tumVeposCustomerMappingListesi.Count == 0)
                {
                    MessageBox.Show("Lütfen önce cari eşleşmelerini taratınız.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var yeniListesi = _tumVeposCustomerMappingListesi.Where(x => x.IsOrtak && !x.KayitliMi).ToList();
                if (yeniListesi.Count == 0)
                {
                    MessageBox.Show("Taranan tüm ortak cari eşleşmeleri zaten '" + fDb + "..CustomerVeposMappings' tablosunda kayıtlı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var dr = MessageBox.Show(string.Format("'{0}' veritabanına {1} adet yeni ortak cari eşleşmesi kaydedilecek.\\n\\nOnaylıyor musunuz?", fDb, yeniListesi.Count), "Kayıt Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (dr != DialogResult.Yes) return;

                try
                {
                    Cursor = Cursors.WaitCursor;
                    if (pbVepos != null) pbVepos.Visible = true;
                    if (lblVeposStatus != null) lblVeposStatus.Text = "Cari eşleşmeleri kaydediliyor...";
                    Application.DoEvents();

                    VeposTabloKontrolEtVeOlustur(fDb, true);

                    int batchSize = 100;
                    int toplamEklenen = 0;

                    for (int i = 0; i < yeniListesi.Count; i += batchSize)
                    {
                        var chunk = yeniListesi.Skip(i).Take(batchSize).ToList();
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine("SET NOCOUNT ON;");

                        foreach (var item in chunk)
                        {
                            string safeCode = (item.CustomerCode ?? "").Replace("'", "''");
                            sb.AppendLine(string.Format(@"
IF NOT EXISTS (SELECT 1 FROM [{0}]..[CustomerVeposMappings] WHERE CustomerCode = '{1}' AND (VeposDatabaseName = '{2}' OR VeposDatabaseName IS NULL))
BEGIN
    IF COL_LENGTH('[{0}].[dbo].[CustomerVeposMappings]', 'VeposCustomerCode') IS NOT NULL
    BEGIN
        INSERT INTO [{0}]..[CustomerVeposMappings] ([Id], [CustomerId], [VeposCustomerId], [CustomerCode], [VeposCustomerCode], [VeposDatabaseName], [CreatedAt], [IsActive])
        VALUES (NEWID(), '{3}', '{4}', '{1}', '{1}', '{2}', GETDATE(), 1);
    END
    ELSE
    BEGIN
        INSERT INTO [{0}]..[CustomerVeposMappings] ([Id], [CustomerId], [VeposCustomerId], [CustomerCode], [VeposDatabaseName], [CreatedAt], [IsActive])
        VALUES (NEWID(), '{3}', '{4}', '{1}', '{2}', GETDATE(), 1);
    END
END", fDb, safeCode, vDb, item.ForzaCustomerId, item.VeposCustomerId));
                        }

                        SqlIslemleri.InsertUpdateDeleteYap(sb.ToString());
                        toplamEklenen += chunk.Count;
                    }

                    MessageBox.Show(string.Format("{0} adet cari eşleşmesi başarıyla '{1}..CustomerVeposMappings' tablosuna kaydedildi.", toplamEklenen, fDb), "İşlem Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    try { string rMsg; RedisYardimcisi.FlushAll(out rMsg); } catch { }

                    btnVeposTara_Click(null, null);
                }
                catch (Exception ex)
                {
                    WriteLog("Vepos cari kayıt hatası: " + ex.Message, "VeposLog");
                    MessageBox.Show("Kaydetme işlemi sırasında hata oluştu:\\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (pbVepos != null) pbVepos.Visible = false;
                    Cursor = Cursors.Default;
                }
            }
        }

        private void btnVeposIdGuncelle_Click(object sender, EventArgs e)
        {
            string fDb = cmbVeposForzaDb != null ? cmbVeposForzaDb.Text.Trim() : "";
            string vDb = cmbVeposDb != null ? cmbVeposDb.Text.Trim() : "";

            if (string.IsNullOrEmpty(fDb) || string.IsNullOrEmpty(vDb))
            {
                MessageBox.Show("Lütfen Forza DB ve Vepos DB veritabanlarını seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_aktifVeposMod == VeposModu.Urunler)
            {
                #region ÜRÜN ID GÜNCELLEME (SWAP)
                if (_tumVeposMappingListesi == null || _tumVeposMappingListesi.Count == 0)
                {
                    MessageBox.Show("Lütfen önce ürün eşleşmelerini taratınız.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var guncellenecekler = _tumVeposMappingListesi.Where(x => x.IsOrtak && !x.IsIdEsit).ToList();

                if (guncellenecekler.Count == 0)
                {
                    MessageBox.Show("Tüm ortak ürünlerin Forza Product Id'si zaten Vepos Stok IND değeri ile birebir eşleşiyor. Güncellenecek ürün bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string onayMesaji = string.Format(
                    "⚡ KRİTİK VERİTABANI İŞLEMİ (ÜRÜN) ⚡\\n\\n" +
                    "Veritabanı: {0}\\n" +
                    "Güncellenecek Ürün Sayısı: {1}\\n\\n" +
                    "Bu işlem şu tablolardaki eski Forza ProductId değerlerini ilgili Vepos Stock IND değeri ile DEĞİŞTİRECEKTİR:\\n" +
                    "  • Products (Ana Ürün Kartı)\\n" +
                    "  • ProductUnits (Birimler ve Çarpanlar)\\n" +
                    "  • Barcodes (Barkodlar)\\n" +
                    "  • ProductPrices (Fiyatlar)\\n" +
                    "  • ProductCategories (Kategoriler/Özel Kodlar)\\n" +
                    "  • BusinessProducts (Firma Ürün İlişkileri)\\n" +
                    "  • BranchProducts (Şube Ürün İlişkileri)\\n" +
                    "  • DocumentDetails (Faturalar, İrsaliyeler, Belgeler)\\n" +
                    "  • Inventories (Stok Hareketleri ve Sayımlar)\\n" +
                    "  • UnitCostByDates (Birim Maliyetler)\\n" +
                    "  • ProductVeposMappings (Eşleştirme Takip Tablosu)\\n\\n" +
                    "İşlem 1000'erli paketler halinde SQL Transaction içinde atomik olarak yürütülür.\\n\\n" +
                    "Devam etmek istiyor musunuz?",
                    fDb, guncellenecekler.Count);

                DialogResult dr = MessageBox.Show(onayMesaji, "Forza Product ID Güncelleme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (dr != DialogResult.Yes) return;

                try
                {
                    Cursor = Cursors.WaitCursor;
                    if (pbVepos != null) pbVepos.Visible = true;
                    if (lblVeposStatus != null) lblVeposStatus.Text = "Forza ID'leri Vepos StockId ile güncelleniyor...";
                    Application.DoEvents();

                    VeposTabloKontrolEtVeOlustur(fDb, true);

                    string updateSql = @"
USE [" + fDb + @"];
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;

IF OBJECT_ID('tempdb..#TmpVeposSwap') IS NOT NULL DROP TABLE #TmpVeposSwap;

CREATE TABLE #TmpVeposSwap (
    Rn INT IDENTITY(1,1) PRIMARY KEY,
    OldProductId UNIQUEIDENTIFIER NOT NULL, 
    NewProductId UNIQUEIDENTIFIER NOT NULL
);

;WITH Sira AS (
    SELECT 
        p.Id AS OldProductId,
        v.IND AS NewProductId,
        ROW_NUMBER() OVER (PARTITION BY p.Id ORDER BY v.IND) AS rnOld,
        ROW_NUMBER() OVER (PARTITION BY v.IND ORDER BY p.Id) AS rnNew
    FROM [" + fDb + @"]..[Products] p WITH (NOLOCK)
    INNER JOIN [" + vDb + @"]..[TBLSPOSSTOKLAR] v WITH (NOLOCK)
        ON LTRIM(RTRIM(p.Code)) = LTRIM(RTRIM(v.KODU))
    WHERE p.Id <> v.IND
)
INSERT INTO #TmpVeposSwap (OldProductId, NewProductId)
SELECT OldProductId, NewProductId
FROM Sira
WHERE rnOld = 1 AND rnNew = 1;

DELETE t
FROM #TmpVeposSwap t
WHERE EXISTS (
    SELECT 1 FROM [" + fDb + @"]..[Products] p2 WITH (NOLOCK)
    WHERE p2.Id = t.NewProductId AND p2.Id <> t.OldProductId
);

DELETE m
FROM [" + fDb + @"]..[ProductVeposMappings] m
INNER JOIN #TmpVeposSwap t ON m.ProductId = t.NewProductId;

CREATE INDEX IX_TmpVeposSwap_Old ON #TmpVeposSwap(OldProductId);
CREATE INDEX IX_TmpVeposSwap_New ON #TmpVeposSwap(NewProductId);

DECLARE @cnt INT = (SELECT COUNT(*) FROM #TmpVeposSwap);

IF @cnt > 0
BEGIN
    IF OBJECT_ID('[dbo].[ProductUnits]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductUnits] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ProductPrices]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductPrices] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Barcodes]', 'U') IS NOT NULL ALTER TABLE [dbo].[Barcodes] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ProductCategories]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductCategories] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[BusinessProducts]', 'U') IS NOT NULL ALTER TABLE [dbo].[BusinessProducts] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[BranchProducts]', 'U') IS NOT NULL ALTER TABLE [dbo].[BranchProducts] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[DocumentDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[DocumentDetails] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Inventories]', 'U') IS NOT NULL ALTER TABLE [dbo].[Inventories] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[UnitCostByDates]', 'U') IS NOT NULL ALTER TABLE [dbo].[UnitCostByDates] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ProductChoices]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductChoices] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ProductOptions]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductOptions] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Products]', 'U') IS NOT NULL ALTER TABLE [dbo].[Products] NOCHECK CONSTRAINT ALL;

    DECLARE @batchId UNIQUEIDENTIFIER = NEWID();
    DECLARE @mName NVARCHAR(128) = HOST_NAME();
    DECLARE @uName NVARCHAR(128) = SUSER_SNAME();

    DECLARE @BatchSize INT = 1000;
    DECLARE @StartRn INT = 1;
    DECLARE @MaxRn INT = (SELECT MAX(Rn) FROM #TmpVeposSwap);

    WHILE @StartRn <= @MaxRn
    BEGIN
        BEGIN TRANSACTION;
        BEGIN TRY
            IF OBJECT_ID('tempdb..#TmpBatch') IS NOT NULL DROP TABLE #TmpBatch;

            SELECT OldProductId, NewProductId
            INTO #TmpBatch
            FROM #TmpVeposSwap
            WHERE Rn >= @StartRn AND Rn < @StartRn + @BatchSize;

            CREATE UNIQUE CLUSTERED INDEX IX_TmpBatch_Old ON #TmpBatch(OldProductId);

            IF OBJECT_ID('[dbo].[UnitCostByDates]', 'U') IS NOT NULL
                UPDATE c SET c.ProductId = t.NewProductId FROM [dbo].[UnitCostByDates] c INNER JOIN #TmpBatch t ON c.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[Inventories]', 'U') IS NOT NULL
                UPDATE inv SET inv.ProductId = t.NewProductId FROM [dbo].[Inventories] inv INNER JOIN #TmpBatch t ON inv.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[DocumentDetails]', 'U') IS NOT NULL
                UPDATE dd SET dd.ProductId = t.NewProductId FROM [dbo].[DocumentDetails] dd INNER JOIN #TmpBatch t ON dd.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[BranchProducts]', 'U') IS NOT NULL
                UPDATE bp SET bp.ProductId = t.NewProductId FROM [dbo].[BranchProducts] bp INNER JOIN #TmpBatch t ON bp.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[BusinessProducts]', 'U') IS NOT NULL
                UPDATE bus SET bus.ProductId = t.NewProductId FROM [dbo].[BusinessProducts] bus INNER JOIN #TmpBatch t ON bus.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[ProductCategories]', 'U') IS NOT NULL
                UPDATE cat SET cat.ProductId = t.NewProductId FROM [dbo].[ProductCategories] cat INNER JOIN #TmpBatch t ON cat.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[ProductPrices]', 'U') IS NOT NULL
                UPDATE pr SET pr.ProductId = t.NewProductId FROM [dbo].[ProductPrices] pr INNER JOIN #TmpBatch t ON pr.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[Barcodes]', 'U') IS NOT NULL
                UPDATE bc SET bc.ProductId = t.NewProductId FROM [dbo].[Barcodes] bc INNER JOIN #TmpBatch t ON bc.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[ProductUnits]', 'U') IS NOT NULL
                UPDATE pu SET pu.ProductId = t.NewProductId FROM [dbo].[ProductUnits] pu INNER JOIN #TmpBatch t ON pu.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[ProductChoices]', 'U') IS NOT NULL
                UPDATE pc SET pc.ProductId = t.NewProductId FROM [dbo].[ProductChoices] pc INNER JOIN #TmpBatch t ON pc.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[ProductOptions]', 'U') IS NOT NULL
                UPDATE po SET po.ProductId = t.NewProductId FROM [dbo].[ProductOptions] po INNER JOIN #TmpBatch t ON po.ProductId = t.OldProductId;

            UPDATE p SET p.Id = t.NewProductId, p.UpdatedAt = GETDATE()
            FROM [dbo].[Products] p
            INNER JOIN #TmpBatch t ON p.Id = t.OldProductId;

            UPDATE m 
            SET m.OldProductId = t.OldProductId,
                m.ProductId = t.NewProductId,
                m.IsSwapped = 1,
                m.SwappedAt = GETDATE(),
                m.UpdatedAt = GETDATE()
            FROM [dbo].[ProductVeposMappings] m 
            INNER JOIN #TmpBatch t ON m.ProductId = t.OldProductId;

            IF OBJECT_ID('[dbo].[ProductVeposSwapLogs]', 'U') IS NOT NULL
            BEGIN
                INSERT INTO [dbo].[ProductVeposSwapLogs] (
                    [Id], [BatchId], [SwapDate], [ProductCode], [ProductName], 
                    [OldProductId], [NewVeposStockId], [AffectedTables],
                    [UnitsCount], [BarcodesCount], [PricesCount], [CategoriesCount],
                    [DocumentsCount], [InventoriesCount], [UnitCostsCount],
                    [MachineName], [UserName], [DatabaseName], [VeposDbName],
                    [Status], [Notes]
                )
                SELECT 
                    NEWID(),
                    @batchId,
                    GETDATE(),
                    p.Code,
                    p.Name,
                    t.OldProductId,
                    t.NewProductId,
                    'Products, SubTables, ProductVeposMappings',
                    0, 0, 0, 0, 0, 0, 0,
                    @mName,
                    @uName,
                    DB_NAME(),
                    '" + vDb + @"',
                    'SUCCESS',
                    'Forza ProductId başarıyla Vepos Stock IND değeri ile güncellendi.'
                FROM #TmpBatch t
                INNER JOIN [dbo].[Products] p WITH (NOLOCK) ON p.Id = t.NewProductId;
            END

            DROP TABLE #TmpBatch;
            COMMIT TRANSACTION;
            CHECKPOINT;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            IF OBJECT_ID('tempdb..#TmpBatch') IS NOT NULL DROP TABLE #TmpBatch;
            IF OBJECT_ID('[dbo].[ProductUnits]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductUnits] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[ProductPrices]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductPrices] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[Barcodes]', 'U') IS NOT NULL ALTER TABLE [dbo].[Barcodes] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[ProductCategories]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductCategories] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[BusinessProducts]', 'U') IS NOT NULL ALTER TABLE [dbo].[BusinessProducts] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[BranchProducts]', 'U') IS NOT NULL ALTER TABLE [dbo].[BranchProducts] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[DocumentDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[DocumentDetails] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[Inventories]', 'U') IS NOT NULL ALTER TABLE [dbo].[Inventories] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[UnitCostByDates]', 'U') IS NOT NULL ALTER TABLE [dbo].[UnitCostByDates] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[ProductChoices]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductChoices] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[ProductOptions]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductOptions] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[Products]', 'U') IS NOT NULL ALTER TABLE [dbo].[Products] CHECK CONSTRAINT ALL;
            THROW;
        END CATCH

        SET @StartRn = @StartRn + @BatchSize;
    END

    IF OBJECT_ID('[dbo].[ProductUnits]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductUnits] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ProductPrices]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductPrices] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Barcodes]', 'U') IS NOT NULL ALTER TABLE [dbo].[Barcodes] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ProductCategories]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductCategories] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[BusinessProducts]', 'U') IS NOT NULL ALTER TABLE [dbo].[BusinessProducts] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[BranchProducts]', 'U') IS NOT NULL ALTER TABLE [dbo].[BranchProducts] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[DocumentDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[DocumentDetails] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Inventories]', 'U') IS NOT NULL ALTER TABLE [dbo].[Inventories] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[UnitCostByDates]', 'U') IS NOT NULL ALTER TABLE [dbo].[UnitCostByDates] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ProductChoices]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductChoices] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ProductOptions]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductOptions] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Products]', 'U') IS NOT NULL ALTER TABLE [dbo].[Products] CHECK CONSTRAINT ALL;
END

IF OBJECT_ID('tempdb..#TmpVeposSwap') IS NOT NULL DROP TABLE #TmpVeposSwap;
SELECT @cnt;
";

                    int guncellenenSayisi = 0;
                    SqlAyarForm.UdlAyar ayar = SqlAyarForm.UdlOku();
                    SqlConnectionStringBuilder csb = new SqlConnectionStringBuilder();
                    csb.DataSource = string.IsNullOrEmpty(ayar.Sunucu) ? "." : ayar.Sunucu;
                    csb.InitialCatalog = fDb;
                    csb.IntegratedSecurity = ayar.WindowsDogrulama;
                    if (!ayar.WindowsDogrulama)
                    {
                        csb.UserID = ayar.KullaniciAdi;
                        csb.Password = ayar.Sifre;
                    }

                    using (SqlConnection conn = new SqlConnection(csb.ConnectionString))
                    {
                        conn.Open();

                        try
                        {
                            string shrinkSql = @"
                                IF EXISTS (SELECT 1 FROM sys.databases WHERE name = '" + fDb + @"' AND recovery_model_desc <> 'SIMPLE')
                                BEGIN
                                    ALTER DATABASE [" + fDb + @"] SET RECOVERY SIMPLE;
                                END;
                                CHECKPOINT;
                                DECLARE @logName sysname;
                                SELECT TOP 1 @logName = name FROM [" + fDb + @"].sys.database_files WHERE type_desc = 'LOG';
                                IF @logName IS NOT NULL
                                BEGIN
                                    DBCC SHRINKFILE (@logName, 50);
                                END;";
                            using (SqlCommand cmdShrink = new SqlCommand(shrinkSql, conn))
                            {
                                cmdShrink.CommandTimeout = 30;
                                cmdShrink.ExecuteNonQuery();
                            }
                        }
                        catch { }

                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.CommandTimeout = 600;
                            object res = cmd.ExecuteScalar();
                            if (res != null && res != DBNull.Value)
                            {
                                int.TryParse(res.ToString(), out guncellenenSayisi);
                            }
                        }
                    }

                    if (guncellenenSayisi == 0)
                    {
                        MessageBox.Show("Güncellenecek ürün bulunamadı veya tüm ID'ler zaten Vepos ile eşit durumda.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        btnVeposTara_Click(null, null);
                        return;
                    }

                    string redisMsg = "";
                    try { RedisYardimcisi.FlushAll(out redisMsg); } catch { }

                    btnVeposTara_Click(null, null);

                    string bilgiMesaji = string.Format("Tebrikler! {0} adet ürünün Forza Product ID'si ve tüm alt tablo ilişkileri başarıyla Vepos Stock ID ile güncellendi.", guncellenenSayisi);
                    if (!string.IsNullOrEmpty(redisMsg))
                    {
                        bilgiMesaji += "\\n\\n" + redisMsg;
                    }
                    bilgiMesaji += "\\n\\nİşlem kayıtları ProductVeposSwapLogs tablosuna denetim amacıyla loglandı.";

                    MessageBox.Show(bilgiMesaji, "Güncelleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    WriteLog("Forza Ürün ID Güncelleme Hatası: " + ex.Message, "VeposLog");
                    MessageBox.Show("Forza ürün ID'leri güncellenirken hata oluştu:\\n\\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (pbVepos != null) pbVepos.Visible = false;
                    Cursor = Cursors.Default;
                }
                #endregion
            }
            else
            {
                #region CARİ ID GÜNCELLEME (SWAP)
                if (_tumVeposCustomerMappingListesi == null || _tumVeposCustomerMappingListesi.Count == 0)
                {
                    MessageBox.Show("Lütfen önce cari eşleşmelerini taratınız.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var guncellenecekler = _tumVeposCustomerMappingListesi.Where(x => x.IsOrtak && !x.IsIdEsit).ToList();

                if (guncellenecekler.Count == 0)
                {
                    MessageBox.Show("Tüm ortak carilerin Forza Customer Id'si zaten Vepos Cari IND değeri ile birebir eşleşiyor. Güncellenecek cari bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                string onayMesaji = string.Format(
                    "⚡ KRİTİK VERİTABANI İŞLEMİ (CARİ / MÜŞTERİ) ⚡\\n\\n" +
                    "Veritabanı: {0}\\n" +
                    "Güncellenecek Cari Sayısı: {1}\\n\\n" +
                    "Bu işlem şu tablolardaki eski Forza CustomerId değerlerini ilgili Vepos Cari IND değeri ile DEĞİŞTİRECEKTİR:\\n" +
                    "  • Customers (Ana Cari Kartı & MainCustomerId)\\n" +
                    "  • BusinessCustomers & BranchCustomers (Firma ve Şube Cari İlişkileri)\\n" +
                    "  • CustomerAddresses, CustomerCategories, CustomerImages, CustomerOfficials\\n" +
                    "  • BankAccounts & CustomerPrices\\n" +
                    "  • Documents, DeletedDocuments, PendingApprovalDocuments\\n" +
                    "  • Orders & PendingApprovalOrders\\n" +
                    "  • PaymentDetails, PendingApprovalPaymentDetails, PaymentPlanDetails\\n" +
                    "  • IntegrationBranches (DefaultCustomerId, DefaultOrderCustomerId...)\\n" +
                    "  • Reconciliations, RentContracts, ProductionOrders, Carts\\n" +
                    "  • CustomerVeposMappings (Eşleştirme Takip Tablosu)\\n\\n" +
                    "İşlem 1000'erli paketler halinde SQL Transaction içinde atomik olarak yürütülür.\\n\\n" +
                    "Devam etmek istiyor musunuz?",
                    fDb, guncellenecekler.Count);

                DialogResult dr = MessageBox.Show(onayMesaji, "Forza Customer ID Güncelleme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                if (dr != DialogResult.Yes) return;

                try
                {
                    Cursor = Cursors.WaitCursor;
                    if (pbVepos != null) pbVepos.Visible = true;
                    if (lblVeposStatus != null) lblVeposStatus.Text = "Forza ID'leri Vepos Cari IND ile güncelleniyor...";
                    Application.DoEvents();

                    VeposTabloKontrolEtVeOlustur(fDb, true);

                    string updateCustSql = @"
USE [" + fDb + @"];
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET XACT_ABORT ON;

IF OBJECT_ID('tempdb..#TmpVeposCustSwap') IS NOT NULL DROP TABLE #TmpVeposCustSwap;

CREATE TABLE #TmpVeposCustSwap (
    Rn INT IDENTITY(1,1) PRIMARY KEY,
    OldCustomerId UNIQUEIDENTIFIER NOT NULL, 
    NewCustomerId UNIQUEIDENTIFIER NOT NULL
);

;WITH Sira AS (
    SELECT 
        c.Id AS OldCustomerId,
        v.IND AS NewCustomerId,
        ROW_NUMBER() OVER (PARTITION BY c.Id ORDER BY v.IND) AS rnOld,
        ROW_NUMBER() OVER (PARTITION BY v.IND ORDER BY c.Id) AS rnNew
    FROM [" + fDb + @"]..[Customers] c WITH (NOLOCK)
    INNER JOIN [" + vDb + @"]..[TBLSPOSCARILER] v WITH (NOLOCK)
        ON LTRIM(RTRIM(c.CustomerNumber)) = LTRIM(RTRIM(v.KODU))
    WHERE c.Id <> v.IND
)
INSERT INTO #TmpVeposCustSwap (OldCustomerId, NewCustomerId)
SELECT OldCustomerId, NewCustomerId
FROM Sira
WHERE rnOld = 1 AND rnNew = 1;

DELETE t
FROM #TmpVeposCustSwap t
WHERE EXISTS (
    SELECT 1 FROM [" + fDb + @"]..[Customers] c2 WITH (NOLOCK)
    WHERE c2.Id = t.NewCustomerId AND c2.Id <> t.OldCustomerId
);

DELETE m
FROM [" + fDb + @"]..[CustomerVeposMappings] m
INNER JOIN #TmpVeposCustSwap t ON m.CustomerId = t.NewCustomerId;

CREATE INDEX IX_TmpVeposCustSwap_Old ON #TmpVeposCustSwap(OldCustomerId);
CREATE INDEX IX_TmpVeposCustSwap_New ON #TmpVeposCustSwap(NewCustomerId);

DECLARE @cnt INT = (SELECT COUNT(*) FROM #TmpVeposCustSwap);

IF @cnt > 0
BEGIN
    IF OBJECT_ID('[dbo].[IntegrationBranches]', 'U') IS NOT NULL ALTER TABLE [dbo].[IntegrationBranches] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[BusinessCustomers]', 'U') IS NOT NULL ALTER TABLE [dbo].[BusinessCustomers] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[BranchCustomers]', 'U') IS NOT NULL ALTER TABLE [dbo].[BranchCustomers] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerAddresses]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerAddresses] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerCategories]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerCategories] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerImages]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerImages] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerOfficials]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerOfficials] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerPrices]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerPrices] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[BankAccounts]', 'U') IS NOT NULL ALTER TABLE [dbo].[BankAccounts] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Documents]', 'U') IS NOT NULL ALTER TABLE [dbo].[Documents] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[DeletedDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[DeletedDocuments] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PendingApprovalDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[PendingApprovalDocuments] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Orders]', 'U') IS NOT NULL ALTER TABLE [dbo].[Orders] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PendingApprovalOrders]', 'U') IS NOT NULL ALTER TABLE [dbo].[PendingApprovalOrders] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PaymentDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[PaymentDetails] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PendingApprovalPaymentDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[PendingApprovalPaymentDetails] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PaymentPlanDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[PaymentPlanDetails] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Reconciliations]', 'U') IS NOT NULL ALTER TABLE [dbo].[Reconciliations] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ForeignTradeFiles]', 'U') IS NOT NULL ALTER TABLE [dbo].[ForeignTradeFiles] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[IntegrationPaymentMethods]', 'U') IS NOT NULL ALTER TABLE [dbo].[IntegrationPaymentMethods] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[IncomingUnitCodes]', 'U') IS NOT NULL ALTER TABLE [dbo].[IncomingUnitCodes] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[IncomingProductMatches]', 'U') IS NOT NULL ALTER TABLE [dbo].[IncomingProductMatches] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[MatchingActions]', 'U') IS NOT NULL ALTER TABLE [dbo].[MatchingActions] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerAccrualStatuses]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerAccrualStatuses] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ProductionOrders]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductionOrders] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[TemporaryIncomingEDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[TemporaryIncomingEDocuments] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[TempDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[TempDocuments] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[IntegrationTempDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[IntegrationTempDocuments] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[LearnedDeliveryBranchMappings]', 'U') IS NOT NULL ALTER TABLE [dbo].[LearnedDeliveryBranchMappings] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Carts]', 'U') IS NOT NULL ALTER TABLE [dbo].[Carts] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[RentContracts]', 'U') IS NOT NULL ALTER TABLE [dbo].[RentContracts] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PurchaseRfqs]', 'U') IS NOT NULL ALTER TABLE [dbo].[PurchaseRfqs] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PurchaseRfqSuppliers]', 'U') IS NOT NULL ALTER TABLE [dbo].[PurchaseRfqSuppliers] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PurchaseOrders]', 'U') IS NOT NULL ALTER TABLE [dbo].[PurchaseOrders] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[AccountingCustomerDefinationCodes]', 'U') IS NOT NULL ALTER TABLE [dbo].[AccountingCustomerDefinationCodes] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Suppliers]', 'U') IS NOT NULL ALTER TABLE [dbo].[Suppliers] NOCHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Customers]', 'U') IS NOT NULL ALTER TABLE [dbo].[Customers] NOCHECK CONSTRAINT ALL;

    DECLARE @batchId UNIQUEIDENTIFIER = NEWID();
    DECLARE @mName NVARCHAR(128) = HOST_NAME();
    DECLARE @uName NVARCHAR(128) = SUSER_SNAME();

    DECLARE @BatchSize INT = 1000;
    DECLARE @StartRn INT = 1;
    DECLARE @MaxRn INT = (SELECT MAX(Rn) FROM #TmpVeposCustSwap);

    WHILE @StartRn <= @MaxRn
    BEGIN
        BEGIN TRANSACTION;
        BEGIN TRY
            IF OBJECT_ID('tempdb..#TmpBatchCust') IS NOT NULL DROP TABLE #TmpBatchCust;

            SELECT OldCustomerId, NewCustomerId
            INTO #TmpBatchCust
            FROM #TmpVeposCustSwap
            WHERE Rn >= @StartRn AND Rn < @StartRn + @BatchSize;

            CREATE UNIQUE CLUSTERED INDEX IX_TmpBatchCust_Old ON #TmpBatchCust(OldCustomerId);

            IF OBJECT_ID('[dbo].[BusinessCustomers]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[BusinessCustomers] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[BranchCustomers]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[BranchCustomers] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[CustomerAddresses]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[CustomerAddresses] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[CustomerCategories]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[CustomerCategories] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[CustomerImages]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[CustomerImages] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[CustomerOfficials]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[CustomerOfficials] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[CustomerPrices]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[CustomerPrices] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[BankAccounts]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[BankAccounts] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[Documents]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[Documents] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[DeletedDocuments]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[DeletedDocuments] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[PendingApprovalDocuments]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[PendingApprovalDocuments] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[Orders]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[Orders] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[PendingApprovalOrders]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[PendingApprovalOrders] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[PaymentDetails]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[PaymentDetails] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[PendingApprovalPaymentDetails]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[PendingApprovalPaymentDetails] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[PaymentPlanDetails]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[PaymentPlanDetails] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[Reconciliations]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[Reconciliations] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[ForeignTradeFiles]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[ForeignTradeFiles] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[IntegrationPaymentMethods]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[IntegrationPaymentMethods] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[IncomingUnitCodes]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[IncomingUnitCodes] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[IncomingProductMatches]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[IncomingProductMatches] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[MatchingActions]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[MatchingActions] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[CustomerAccrualStatuses]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[CustomerAccrualStatuses] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[ProductionOrders]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[ProductionOrders] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[TemporaryIncomingEDocuments]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[TemporaryIncomingEDocuments] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[TempDocuments]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[TempDocuments] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[IntegrationTempDocuments]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[IntegrationTempDocuments] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[LearnedDeliveryBranchMappings]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[LearnedDeliveryBranchMappings] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[Carts]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[Carts] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[RentContracts]', 'U') IS NOT NULL
            BEGIN
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[RentContracts] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;
                UPDATE x SET x.ManagementCustomerId = t.NewCustomerId FROM [dbo].[RentContracts] x INNER JOIN #TmpBatchCust t ON x.ManagementCustomerId = t.OldCustomerId;
            END

            IF OBJECT_ID('[dbo].[PurchaseRfqs]', 'U') IS NOT NULL
                UPDATE x SET x.DirectSupplierCustomerId = t.NewCustomerId FROM [dbo].[PurchaseRfqs] x INNER JOIN #TmpBatchCust t ON x.DirectSupplierCustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[PurchaseRfqSuppliers]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[PurchaseRfqSuppliers] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[PurchaseOrders]', 'U') IS NOT NULL
                UPDATE x SET x.SupplierCustomerId = t.NewCustomerId FROM [dbo].[PurchaseOrders] x INNER JOIN #TmpBatchCust t ON x.SupplierCustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[AccountingCustomerDefinationCodes]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerId = t.NewCustomerId FROM [dbo].[AccountingCustomerDefinationCodes] x INNER JOIN #TmpBatchCust t ON x.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[Suppliers]', 'U') IS NOT NULL
                UPDATE x SET x.CustomerID = t.NewCustomerId FROM [dbo].[Suppliers] x INNER JOIN #TmpBatchCust t ON x.CustomerID = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[IntegrationBranches]', 'U') IS NOT NULL
            BEGIN
                UPDATE x SET x.DefaultCustomerId = t.NewCustomerId FROM [dbo].[IntegrationBranches] x INNER JOIN #TmpBatchCust t ON x.DefaultCustomerId = t.OldCustomerId;
                UPDATE x SET x.DefaultOrderCustomerId = t.NewCustomerId FROM [dbo].[IntegrationBranches] x INNER JOIN #TmpBatchCust t ON x.DefaultOrderCustomerId = t.OldCustomerId;
                UPDATE x SET x.DefaultYemekKartiCustomerId = t.NewCustomerId FROM [dbo].[IntegrationBranches] x INNER JOIN #TmpBatchCust t ON x.DefaultYemekKartiCustomerId = t.OldCustomerId;
            END

            UPDATE c SET c.MainCustomerId = t.NewCustomerId
            FROM [dbo].[Customers] c
            INNER JOIN #TmpBatchCust t ON c.MainCustomerId = t.OldCustomerId;

            UPDATE c SET c.Id = t.NewCustomerId, c.UpdatedAt = GETDATE()
            FROM [dbo].[Customers] c
            INNER JOIN #TmpBatchCust t ON c.Id = t.OldCustomerId;

            UPDATE m 
            SET m.OldCustomerId = t.OldCustomerId,
                m.CustomerId = t.NewCustomerId,
                m.IsSwapped = 1,
                m.SwappedAt = GETDATE(),
                m.UpdatedAt = GETDATE()
            FROM [dbo].[CustomerVeposMappings] m 
            INNER JOIN #TmpBatchCust t ON m.CustomerId = t.OldCustomerId;

            IF OBJECT_ID('[dbo].[CustomerVeposSwapLogs]', 'U') IS NOT NULL
            BEGIN
                INSERT INTO [dbo].[CustomerVeposSwapLogs] (
                    [Id], [BatchId], [SwapDate], [CustomerCode], [CustomerName], 
                    [OldCustomerId], [NewVeposCustomerId], [AffectedTables],
                    [DocumentsCount], [OrdersCount], [AddressesCount], [CategoriesCount],
                    [BankAccountsCount], [PaymentsCount],
                    [MachineName], [UserName], [DatabaseName], [VeposDbName],
                    [Status], [Notes]
                )
                SELECT 
                    NEWID(),
                    @batchId,
                    GETDATE(),
                    c.CustomerNumber,
                    c.Name,
                    t.OldCustomerId,
                    t.NewCustomerId,
                    'Customers, SubTables, CustomerVeposMappings',
                    0, 0, 0, 0, 0, 0,
                    @mName,
                    @uName,
                    DB_NAME(),
                    '" + vDb + @"',
                    'SUCCESS',
                    'Forza CustomerId başarıyla Vepos Cari IND değeri ile güncellendi.'
                FROM #TmpBatchCust t
                INNER JOIN [dbo].[Customers] c WITH (NOLOCK) ON c.Id = t.NewCustomerId;
            END

            DROP TABLE #TmpBatchCust;
            COMMIT TRANSACTION;
            CHECKPOINT;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
            IF OBJECT_ID('tempdb..#TmpBatchCust') IS NOT NULL DROP TABLE #TmpBatchCust;
            
            IF OBJECT_ID('[dbo].[IntegrationBranches]', 'U') IS NOT NULL ALTER TABLE [dbo].[IntegrationBranches] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[BusinessCustomers]', 'U') IS NOT NULL ALTER TABLE [dbo].[BusinessCustomers] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[BranchCustomers]', 'U') IS NOT NULL ALTER TABLE [dbo].[BranchCustomers] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[CustomerAddresses]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerAddresses] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[CustomerCategories]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerCategories] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[CustomerImages]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerImages] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[CustomerOfficials]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerOfficials] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[CustomerPrices]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerPrices] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[BankAccounts]', 'U') IS NOT NULL ALTER TABLE [dbo].[BankAccounts] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[Documents]', 'U') IS NOT NULL ALTER TABLE [dbo].[Documents] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[DeletedDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[DeletedDocuments] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[PendingApprovalDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[PendingApprovalDocuments] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[Orders]', 'U') IS NOT NULL ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[PendingApprovalOrders]', 'U') IS NOT NULL ALTER TABLE [dbo].[PendingApprovalOrders] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[PaymentDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[PaymentDetails] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[PendingApprovalPaymentDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[PendingApprovalPaymentDetails] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[PaymentPlanDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[PaymentPlanDetails] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[Reconciliations]', 'U') IS NOT NULL ALTER TABLE [dbo].[Reconciliations] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[ForeignTradeFiles]', 'U') IS NOT NULL ALTER TABLE [dbo].[ForeignTradeFiles] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[IntegrationPaymentMethods]', 'U') IS NOT NULL ALTER TABLE [dbo].[IntegrationPaymentMethods] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[IncomingUnitCodes]', 'U') IS NOT NULL ALTER TABLE [dbo].[IncomingUnitCodes] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[IncomingProductMatches]', 'U') IS NOT NULL ALTER TABLE [dbo].[IncomingProductMatches] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[MatchingActions]', 'U') IS NOT NULL ALTER TABLE [dbo].[MatchingActions] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[CustomerAccrualStatuses]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerAccrualStatuses] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[ProductionOrders]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductionOrders] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[TemporaryIncomingEDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[TemporaryIncomingEDocuments] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[TempDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[TempDocuments] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[IntegrationTempDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[IntegrationTempDocuments] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[LearnedDeliveryBranchMappings]', 'U') IS NOT NULL ALTER TABLE [dbo].[LearnedDeliveryBranchMappings] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[Carts]', 'U') IS NOT NULL ALTER TABLE [dbo].[Carts] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[RentContracts]', 'U') IS NOT NULL ALTER TABLE [dbo].[RentContracts] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[PurchaseRfqs]', 'U') IS NOT NULL ALTER TABLE [dbo].[PurchaseRfqs] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[PurchaseRfqSuppliers]', 'U') IS NOT NULL ALTER TABLE [dbo].[PurchaseRfqSuppliers] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[PurchaseOrders]', 'U') IS NOT NULL ALTER TABLE [dbo].[PurchaseOrders] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[AccountingCustomerDefinationCodes]', 'U') IS NOT NULL ALTER TABLE [dbo].[AccountingCustomerDefinationCodes] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[Suppliers]', 'U') IS NOT NULL ALTER TABLE [dbo].[Suppliers] CHECK CONSTRAINT ALL;
            IF OBJECT_ID('[dbo].[Customers]', 'U') IS NOT NULL ALTER TABLE [dbo].[Customers] CHECK CONSTRAINT ALL;
            THROW;
        END CATCH

        SET @StartRn = @StartRn + @BatchSize;
    END

    IF OBJECT_ID('[dbo].[IntegrationBranches]', 'U') IS NOT NULL ALTER TABLE [dbo].[IntegrationBranches] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[BusinessCustomers]', 'U') IS NOT NULL ALTER TABLE [dbo].[BusinessCustomers] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[BranchCustomers]', 'U') IS NOT NULL ALTER TABLE [dbo].[BranchCustomers] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerAddresses]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerAddresses] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerCategories]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerCategories] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerImages]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerImages] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerOfficials]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerOfficials] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerPrices]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerPrices] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[BankAccounts]', 'U') IS NOT NULL ALTER TABLE [dbo].[BankAccounts] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Documents]', 'U') IS NOT NULL ALTER TABLE [dbo].[Documents] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[DeletedDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[DeletedDocuments] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PendingApprovalDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[PendingApprovalDocuments] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Orders]', 'U') IS NOT NULL ALTER TABLE [dbo].[Orders] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PendingApprovalOrders]', 'U') IS NOT NULL ALTER TABLE [dbo].[PendingApprovalOrders] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PaymentDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[PaymentDetails] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PendingApprovalPaymentDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[PendingApprovalPaymentDetails] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PaymentPlanDetails]', 'U') IS NOT NULL ALTER TABLE [dbo].[PaymentPlanDetails] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Reconciliations]', 'U') IS NOT NULL ALTER TABLE [dbo].[Reconciliations] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ForeignTradeFiles]', 'U') IS NOT NULL ALTER TABLE [dbo].[ForeignTradeFiles] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[IntegrationPaymentMethods]', 'U') IS NOT NULL ALTER TABLE [dbo].[IntegrationPaymentMethods] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[IncomingUnitCodes]', 'U') IS NOT NULL ALTER TABLE [dbo].[IncomingUnitCodes] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[IncomingProductMatches]', 'U') IS NOT NULL ALTER TABLE [dbo].[IncomingProductMatches] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[MatchingActions]', 'U') IS NOT NULL ALTER TABLE [dbo].[MatchingActions] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[CustomerAccrualStatuses]', 'U') IS NOT NULL ALTER TABLE [dbo].[CustomerAccrualStatuses] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[ProductionOrders]', 'U') IS NOT NULL ALTER TABLE [dbo].[ProductionOrders] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[TemporaryIncomingEDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[TemporaryIncomingEDocuments] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[TempDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[TempDocuments] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[IntegrationTempDocuments]', 'U') IS NOT NULL ALTER TABLE [dbo].[IntegrationTempDocuments] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[LearnedDeliveryBranchMappings]', 'U') IS NOT NULL ALTER TABLE [dbo].[LearnedDeliveryBranchMappings] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Carts]', 'U') IS NOT NULL ALTER TABLE [dbo].[Carts] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[RentContracts]', 'U') IS NOT NULL ALTER TABLE [dbo].[RentContracts] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PurchaseRfqs]', 'U') IS NOT NULL ALTER TABLE [dbo].[PurchaseRfqs] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PurchaseRfqSuppliers]', 'U') IS NOT NULL ALTER TABLE [dbo].[PurchaseRfqSuppliers] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[PurchaseOrders]', 'U') IS NOT NULL ALTER TABLE [dbo].[PurchaseOrders] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[AccountingCustomerDefinationCodes]', 'U') IS NOT NULL ALTER TABLE [dbo].[AccountingCustomerDefinationCodes] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Suppliers]', 'U') IS NOT NULL ALTER TABLE [dbo].[Suppliers] CHECK CONSTRAINT ALL;
    IF OBJECT_ID('[dbo].[Customers]', 'U') IS NOT NULL ALTER TABLE [dbo].[Customers] CHECK CONSTRAINT ALL;
END

IF OBJECT_ID('tempdb..#TmpVeposCustSwap') IS NOT NULL DROP TABLE #TmpVeposCustSwap;
SELECT @cnt;
";

                    int guncellenenSayisi = 0;
                    SqlAyarForm.UdlAyar ayar = SqlAyarForm.UdlOku();
                    SqlConnectionStringBuilder csb = new SqlConnectionStringBuilder();
                    csb.DataSource = string.IsNullOrEmpty(ayar.Sunucu) ? "." : ayar.Sunucu;
                    csb.InitialCatalog = fDb;
                    csb.IntegratedSecurity = ayar.WindowsDogrulama;
                    if (!ayar.WindowsDogrulama)
                    {
                        csb.UserID = ayar.KullaniciAdi;
                        csb.Password = ayar.Sifre;
                    }

                    using (SqlConnection conn = new SqlConnection(csb.ConnectionString))
                    {
                        conn.Open();

                        try
                        {
                            string shrinkSql = @"
                                IF EXISTS (SELECT 1 FROM sys.databases WHERE name = '" + fDb + @"' AND recovery_model_desc <> 'SIMPLE')
                                BEGIN
                                    ALTER DATABASE [" + fDb + @"] SET RECOVERY SIMPLE;
                                END;
                                CHECKPOINT;
                                DECLARE @logName sysname;
                                SELECT TOP 1 @logName = name FROM [" + fDb + @"].sys.database_files WHERE type_desc = 'LOG';
                                IF @logName IS NOT NULL
                                BEGIN
                                    DBCC SHRINKFILE (@logName, 50);
                                END;";
                            using (SqlCommand cmdShrink = new SqlCommand(shrinkSql, conn))
                            {
                                cmdShrink.CommandTimeout = 30;
                                cmdShrink.ExecuteNonQuery();
                            }
                        }
                        catch { }

                        using (SqlCommand cmd = new SqlCommand(updateCustSql, conn))
                        {
                            cmd.CommandTimeout = 600;
                            object res = cmd.ExecuteScalar();
                            if (res != null && res != DBNull.Value)
                            {
                                int.TryParse(res.ToString(), out guncellenenSayisi);
                            }
                        }
                    }

                    if (guncellenenSayisi == 0)
                    {
                        MessageBox.Show("Güncellenecek cari bulunamadı veya tüm ID'ler zaten Vepos ile eşit durumda.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        btnVeposTara_Click(null, null);
                        return;
                    }

                    string redisMsg = "";
                    try { RedisYardimcisi.FlushAll(out redisMsg); } catch { }

                    btnVeposTara_Click(null, null);

                    string bilgiMesaji = string.Format("Tebrikler! {0} adet carinin Forza Customer ID'si ve tüm alt tablo ilişkileri başarıyla Vepos Cari IND ile güncellendi.", guncellenenSayisi);
                    if (!string.IsNullOrEmpty(redisMsg))
                    {
                        bilgiMesaji += "\\n\\n" + redisMsg;
                    }
                    bilgiMesaji += "\\n\\nİşlem kayıtları CustomerVeposSwapLogs tablosuna denetim amacıyla loglandı.";

                    MessageBox.Show(bilgiMesaji, "Güncelleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    WriteLog("Forza Cari ID Güncelleme Hatası: " + ex.Message, "VeposLog");
                    MessageBox.Show("Forza cari ID'leri güncellenirken hata oluştu:\\n\\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (pbVepos != null) pbVepos.Visible = false;
                    Cursor = Cursors.Default;
                }
                #endregion
            }
        }

        private void btnVeposLogRaporu_Click(object sender, EventArgs e)
        {
            try
            {
                string fDb = cmbVeposForzaDb != null ? cmbVeposForzaDb.Text.Trim() : "";
                string vDb = cmbVeposDb != null ? cmbVeposDb.Text.Trim() : "";

                if (string.IsNullOrEmpty(fDb))
                {
                    MessageBox.Show("Lütfen önce bir Forza veritabanı seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                VeposTabloKontrolEtVeOlustur(fDb, true);

                string logTuru = _aktifVeposMod == VeposModu.Cariler ? "Customer" : "Product";
                VeposLogForm logForm = new VeposLogForm(fDb, vDb, logTuru);
                logForm.ShowDialog(this);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Log raporu açılırken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void txtVeposArama_TextChanged(object sender, EventArgs e)
        {
            FiltreleVeGosterVeposGrid();
        }

        private void cmbVeposFiltre_SelectedIndexChanged(object sender, EventArgs e)
        {
            FiltreleVeGosterVeposGrid();
        }

        private void cmbVeposForzaDb_SelectedIndexChanged(object sender, EventArgs e)
        {
            GuncelleVeposKpiKartlari();
        }

        private void cmbVeposDb_SelectedIndexChanged(object sender, EventArgs e)
        {
            GuncelleVeposKpiKartlari();
        }

        private void btnVeposDbYenile_Click(object sender, EventArgs e)
        {
            VeposVeritabanlariniDoldur();
            GuncelleVeposKpiKartlari();
        }

        private void dgvVeposMapping_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            try
            {
                if (e.RowIndex < 0 || e.RowIndex >= dgvVeposMapping.Rows.Count) return;

                var pItem = dgvVeposMapping.Rows[e.RowIndex].DataBoundItem as TrendyolProduct.Models.VeposMappingModel;
                var cItem = dgvVeposMapping.Rows[e.RowIndex].DataBoundItem as TrendyolProduct.Models.VeposCustomerMappingModel;

                bool isSadeceForza = pItem != null ? pItem.SadeceForza : (cItem != null && cItem.SadeceForza);
                bool isSadeceVepos = pItem != null ? pItem.SadeceVepos : (cItem != null && cItem.SadeceVepos);
                bool isIdEsit = pItem != null ? pItem.IsIdEsit : (cItem != null && cItem.IsIdEsit);
                bool isKayitli = pItem != null ? pItem.KayitliMi : (cItem != null && cItem.KayitliMi);

                if (isSadeceForza)
                {
                    dgvVeposMapping.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242); // Açık kırmızı (Vepos'ta yok)
                }
                else if (isSadeceVepos)
                {
                    dgvVeposMapping.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 247, 237); // Açık turuncu (Forza'da yok)
                }
                else if (isIdEsit)
                {
                    dgvVeposMapping.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(240, 253, 244); // Açık yeşil (Güncellenmiş)
                }
                else if (isKayitli)
                {
                    dgvVeposMapping.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(254, 249, 195); // Açık sarı (Kaydedilmiş, farklı ID)
                }
                else
                {
                    dgvVeposMapping.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.White;
                }
            }
            catch { }
        }

        private void btnVeposExcel_Click(object sender, EventArgs e)
        {
            try
            {
                if (_aktifVeposMod == VeposModu.Urunler)
                {
                    if (_tumVeposMappingListesi == null || _tumVeposMappingListesi.Count == 0)
                    {
                        MessageBox.Show("Dışa aktarılacak ürün verisi bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    SaveFileDialog sfd = new SaveFileDialog();
                    sfd.Filter = "CSV Dosyası (*.csv)|*.csv";
                    sfd.FileName = string.Format("Forza_Vepos_Urun_Eslesme_{0:yyyyMMdd_HHmmss}.csv", DateTime.Now);

                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine("SiraNo;Durum;IdDurumu;OrtakUrunKodu;ForzaUrunAdi;VeposUrunAdi;ForzaProductId;VeposStockId;OldProductId;IsSwapped;SwappedAt;KayitTarihi");

                        foreach (var item in _tumVeposMappingListesi)
                        {
                            sb.AppendLine(string.Format("{0};\"{1}\";\"{2}\";\"{3}\";\"{4}\";\"{5}\";{6};{7};{8};{9};{10};{11}",
                                item.SiraNo,
                                (item.Durum ?? "").Replace("\"", "\"\""),
                                (item.IdDurumu ?? "").Replace("\"", "\"\""),
                                (item.ProductCode ?? "").Replace("\"", "\"\""),
                                (item.ForzaProductName ?? "").Replace("\"", "\"\""),
                                (item.VeposProductName ?? "").Replace("\"", "\"\""),
                                item.ForzaProductId,
                                item.VeposStockId,
                                item.OldProductId.HasValue ? item.OldProductId.Value.ToString() : "",
                                item.IsSwapped ? "1" : "0",
                                item.SwappedAt.HasValue ? item.SwappedAt.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                                item.KayitTarihi.HasValue ? item.KayitTarihi.Value.ToString("yyyy-MM-dd HH:mm:ss") : ""));
                        }

                        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                        MessageBox.Show("Ürün eşleşme listesi başarıyla dışa aktarıldı:\\n" + sfd.FileName, "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    if (_tumVeposCustomerMappingListesi == null || _tumVeposCustomerMappingListesi.Count == 0)
                    {
                        MessageBox.Show("Dışa aktarılacak cari verisi bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    SaveFileDialog sfd = new SaveFileDialog();
                    sfd.Filter = "CSV Dosyası (*.csv)|*.csv";
                    sfd.FileName = string.Format("Forza_Vepos_Cari_Eslesme_{0:yyyyMMdd_HHmmss}.csv", DateTime.Now);

                    if (sfd.ShowDialog() == DialogResult.OK)
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine("SiraNo;Durum;IdDurumu;OrtakCariKodu;ForzaCariAdi;VeposCariAdi;ForzaCustomerId;VeposCustomerId;OldCustomerId;IsSwapped;SwappedAt;KayitTarihi");

                        foreach (var item in _tumVeposCustomerMappingListesi)
                        {
                            sb.AppendLine(string.Format("{0};\"{1}\";\"{2}\";\"{3}\";\"{4}\";\"{5}\";{6};{7};{8};{9};{10};{11}",
                                item.SiraNo,
                                (item.Durum ?? "").Replace("\"", "\"\""),
                                (item.IdDurumu ?? "").Replace("\"", "\"\""),
                                (item.CustomerCode ?? "").Replace("\"", "\"\""),
                                (item.ForzaCustomerName ?? "").Replace("\"", "\"\""),
                                (item.VeposCustomerName ?? "").Replace("\"", "\"\""),
                                item.ForzaCustomerId,
                                item.VeposCustomerId,
                                item.OldCustomerId.HasValue ? item.OldCustomerId.Value.ToString() : "",
                                item.IsSwapped ? "1" : "0",
                                item.SwappedAt.HasValue ? item.SwappedAt.Value.ToString("yyyy-MM-dd HH:mm:ss") : "",
                                item.KayitTarihi.HasValue ? item.KayitTarihi.Value.ToString("yyyy-MM-dd HH:mm:ss") : ""));
                        }

                        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                        MessageBox.Show("Cari eşleşme listesi başarıyla dışa aktarıldı:\\n" + sfd.FileName, "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Excel dışa aktarılırken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion'''

target_path = r'd:\Antigravity\Forza_Api_Test\Forza_Aktarim_Programi\ForzaAktarim\Form1.cs'
with open(target_path, 'r', encoding='utf-8') as f:
    content = f.read()

start_marker = '        #region Forza & Vepos Ürün Eşleştirme Metotları'
end_marker = '        #region Vega Şefim Restoran POS Aktarım Metotları'

start_idx = content.find(start_marker)
if start_idx == -1:
    raise Exception("start_marker not found!")

end_idx = content.find(end_marker, start_idx)
if end_idx == -1:
    raise Exception("end_marker not found!")

# Before end_marker there is `#endregion\n\n`
sub = content[start_idx:end_idx]
last_endregion = sub.rfind('#endregion')
if last_endregion == -1:
    raise Exception("last #endregion not found before end_marker!")

actual_end_idx = start_idx + last_endregion + len('#endregion')

updated_content = content[:start_idx] + new_region + content[actual_end_idx:]

with open(target_path, 'w', encoding='utf-8') as f:
    f.write(updated_content)

print(f"Successfully updated Form1.cs. Size before: {len(content)}, size after: {len(updated_content)}")
