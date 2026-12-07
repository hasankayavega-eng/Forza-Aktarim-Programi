using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using Newtonsoft.Json;
using TrendyolProduct;
using VeriVegaBaglanti;

namespace ForzaServis
{
    /// <summary>
    /// Vega Şefim Restoran POS -> Forza Bulut ERP Aktarım Motoru.
    /// Şefim veritabanından Şubeler, Stoklar, Menü Ürünleri,
    /// Seçenekler (Choice1/Choice2) ve Opsiyonları (Options) Forza sistemine aktarır.
    /// </summary>
    public static class SefimAktarimMotoru
    {
        #region Veritabanı ve Yardımcı Metotlar

        public static List<string> GetSefimVeritabanlari()
        {
            List<string> dbs = new List<string>();
            try
            {
                string sql = @"
SELECT name 
FROM sys.databases 
WHERE state_desc = 'ONLINE' 
  AND name NOT IN ('master','tempdb','model','msdb')
  AND OBJECT_ID(QUOTENAME(name) + '.[dbo].[Product]', 'U') IS NOT NULL
ORDER BY name";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(sql);
                if (dt != null)
                {
                    foreach (DataRow row in dt.Rows)
                    {
                        if (row["name"] != null && row["name"] != DBNull.Value)
                            dbs.Add(row["name"].ToString().Trim());
                    }
                }
            }
            catch { }
            return dbs;
        }

        public static List<string> GetForzaVeritabanlari()
        {
            List<string> dbs = new List<string>();
            try
            {
                string sql = @"
SELECT name 
FROM sys.databases 
WHERE state_desc = 'ONLINE' 
  AND name NOT IN ('master','tempdb','model','msdb')
  AND OBJECT_ID(QUOTENAME(name) + '.[dbo].[Products]', 'U') IS NOT NULL
ORDER BY name";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(sql);
                if (dt != null)
                {
                    foreach (DataRow row in dt.Rows)
                    {
                        if (row["name"] != null && row["name"] != DBNull.Value)
                            dbs.Add(row["name"].ToString().Trim());
                    }
                }
            }
            catch { }
            return dbs;
        }

        public static List<string> GetBusinessCodes(string forzaDb)
        {
            List<string> codes = new List<string>();
            try
            {
                if (string.IsNullOrEmpty(forzaDb)) return codes;
                string sql = "SELECT Code FROM [" + forzaDb + "]..[Businesses] WHERE Status=1 ORDER BY Code";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(sql);
                if (dt != null)
                {
                    foreach (DataRow row in dt.Rows)
                    {
                        if (row["Code"] != null && row["Code"] != DBNull.Value)
                            codes.Add(row["Code"].ToString().Trim());
                    }
                }
            }
            catch { }
            return codes;
        }

        private static string ResolveBusinessId(string forzaDb, string businessCode)
        {
            string id = "";
            if (!string.IsNullOrEmpty(businessCode))
            {
                id = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Businesses] WHERE [Code]='" + businessCode.Replace("'", "''") + "'");
            }
            if (string.IsNullOrEmpty(id))
            {
                id = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..[Businesses] WHERE Status=1");
            }
            return id ?? "";
        }

        private static string ResolveUserId(string forzaDb, string userId)
        {
            if (!string.IsNullOrEmpty(userId)) return userId;
            string uid = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + forzaDb + "]..[Users] WHERE Status=1");
            if (string.IsNullOrEmpty(uid))
                uid = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..[Users]");
            return uid ?? "";
        }

        private static string ResolveCurrencyUnitId(string forzaDb)
        {
            string cid = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..[CurrencyUnits] WHERE IsMainUnit=1");
            if (string.IsNullOrEmpty(cid))
                cid = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..[CurrencyUnits]");
            return cid ?? "";
        }

        private static void WriteFileLog(string strLog, string dosya)
        {
            try
            {
                string dir = Path.Combine(Application.StartupPath, "Loglar", "SefimAktarim");
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                string file = Path.Combine(dir, dosya + "_" + DateTime.Now.ToString("yyyyMMdd") + ".txt");
                using (StreamWriter sw = new StreamWriter(file, true, Encoding.UTF8))
                {
                    sw.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + strLog);
                }
            }
            catch { }
        }

        #endregion

        #region 1. Şubeler (Branches)

        /// <summary>
        /// Şefim veritabanını (veya tüm Şefim DB'lerini) Forza [Branches] ve [PriceHeaders] tablolarına aktarır.
        /// </summary>
        public static void AktarBranches(
            string forzaDb,
            string sefimDb,
            string businessCode,
            string userId,
            bool tumSefimDbleri,
            Action<string, Color, bool> onLog,
            Action<int, int, string> onProgress)
        {
            if (string.IsNullOrEmpty(forzaDb)) throw new ArgumentException("Forza veritabanı seçilmelidir.");
            if (!tumSefimDbleri && string.IsNullOrEmpty(sefimDb)) throw new ArgumentException("Şefim veritabanı seçilmelidir.");

            string businessId = ResolveBusinessId(forzaDb, businessCode);
            userId = ResolveUserId(forzaDb, userId);

            onLog("▶ Şubeler (Branches) aktarımı başlatıldı...", Color.FromArgb(30, 41, 59), true);
            WriteFileLog("Branches Aktarim Başladi.", "BranchesLog");

            string sqlList;
            if (tumSefimDbleri)
            {
                sqlList = @"SELECT name AS KOD, name AS DEPOADI, 1 AS STATUS 
FROM sys.databases 
WHERE state_desc = 'ONLINE' 
  AND OBJECT_ID(QUOTENAME(name) + '.[dbo].[Product]', 'U') IS NOT NULL";
            }
            else
            {
                sqlList = @"SELECT name AS KOD, name AS DEPOADI, 1 AS STATUS 
FROM sys.databases 
WHERE state_desc = 'ONLINE' 
  AND OBJECT_ID(QUOTENAME(name) + '.[dbo].[Product]', 'U') IS NOT NULL 
  AND name='" + sefimDb.Replace("'", "''") + "'";
            }

            DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(sqlList);
            if (dt == null || dt.Rows.Count == 0)
            {
                onLog("⚠ Aktarılacak Şefim veritabanı/şube bulunamadı.", Color.FromArgb(202, 138, 4), false);
                return;
            }

            int total = dt.Rows.Count;
            int inserted = 0;
            int updated = 0;

            for (int i = 0; i < total; i++)
            {
                string dbName = dt.Rows[i]["KOD"].ToString().Trim();
                onProgress(i + 1, total, string.Format("Şube işleniyor: {0} ({1}/{2})", dbName, i + 1, total));

                string branchCheck = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM [" + forzaDb + "]..[Branches] WHERE [Name]='" + dbName.Replace("'", "''") + "'");
                string branchId;

                if (branchCheck == "0")
                {
                    string insertSql = "INSERT INTO [" + forzaDb + "].[dbo].[Branches] ([Name],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) " +
                                       "SELECT TOP 1 '" + dbName.Replace("'", "''") + "', 1, '" + userId + "', GETDATE(), '" + userId + "', GETDATE()";
                    WriteFileLog(insertSql, "BranchesLog");
                    SqlIslemleri.InsertUpdateDeleteYap(insertSql);

                    branchId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Branches] WHERE [Name]='" + dbName.Replace("'", "''") + "'");

                    // Satış Varsayılan Fiyat Başlığı
                    string priceHdrSql = "INSERT INTO [" + forzaDb + "].[dbo].[PriceHeaders] " +
                        "([Info],[StartDate],[EndDate],[IsSalePrice],[IsDefault],[ApplyAllProducts],[ApplyAllCustomers],[BusinessId],[BranchId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                        "SELECT TOP 1 'VARSAYILAN','1999-01-01 00:00:00.0000000','2199-01-01 00:00:00.0000000',1,1,0,0,'" +
                        businessId + "','" + branchId + "','" + userId + "',GETDATE(),'" + userId + "',GETDATE(),1";
                    WriteFileLog(priceHdrSql, "BranchesLog");
                    SqlIslemleri.InsertUpdateDeleteYap(priceHdrSql);

                    inserted++;
                    onLog("  ✓ Yeni şube eklendi: " + dbName, Color.FromArgb(22, 101, 52), false);
                }
                else
                {
                    branchId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Branches] WHERE [Name]='" + dbName.Replace("'", "''") + "'");

                    // Eksik fiyat başlığı kontrolü
                    string priceHdrSql = "INSERT INTO [" + forzaDb + "].[dbo].[PriceHeaders] " +
                        "([Info],[StartDate],[EndDate],[IsSalePrice],[IsDefault],[ApplyAllProducts],[ApplyAllCustomers],[BusinessId],[BranchId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                        "SELECT TOP 1 'VARSAYILAN','1999-01-01 00:00:00.0000000','2199-01-01 00:00:00.0000000',1,1,0,0,'" +
                        businessId + "','" + branchId + "','" + userId + "',GETDATE(),'" + userId + "',GETDATE(),1 " +
                        "WHERE NOT EXISTS (SELECT 1 FROM [" + forzaDb + "].[dbo].[PriceHeaders] WHERE BranchId='" + branchId + "' AND Info='VARSAYILAN')";
                    WriteFileLog(priceHdrSql, "BranchesLog");
                    SqlIslemleri.InsertUpdateDeleteYap(priceHdrSql);

                    updated++;
                    onLog("  • Mevcut şube doğrulandı: " + dbName, Color.FromArgb(71, 85, 105), false);
                }
            }

            WriteFileLog("Branches Aktarim Bitti.", "BranchesLog");
            onLog(string.Format("✓ Şubeler aktarımı tamamlandı. Toplam: {0} (Yeni: {1}, Mevcut: {2})", total, inserted, updated), Color.FromArgb(22, 101, 52), true);
        }

        #endregion

        #region 2. Stoklar (Menü Ürünleri & Birimler & Fiyatlar)

        /// <summary>
        /// Şefim menü ürünlerini Forza [Products], [ProductUnits], [ProductPrices], 
        /// [Categories], [ProductOptionCategories], [ProductChoices] ve [ProductOptions] tablolarına aktarır.
        /// </summary>
        public static void AktarStoklar(
            string forzaDb,
            string sefimDb,
            string businessCode,
            string userId,
            Action<string, Color, bool> onLog,
            Action<int, int, string> onProgress)
        {
            if (string.IsNullOrEmpty(forzaDb)) throw new ArgumentException("Forza veritabanı seçilmelidir.");
            if (string.IsNullOrEmpty(sefimDb)) throw new ArgumentException("Şefim veritabanı seçilmelidir.");

            string businessId = ResolveBusinessId(forzaDb, businessCode);
            userId = ResolveUserId(forzaDb, userId);
            string currencyUnitId = ResolveCurrencyUnitId(forzaDb);

            onLog("▶ Menü Ürünleri (Stoklar) aktarımı başlatıldı: [" + sefimDb + "]", Color.FromArgb(30, 41, 59), true);
            WriteFileLog("Stoklar Aktarim Başladi.", "StoklarLog");

            // 1. İsimlerdeki tek tırnakları temizle
            try
            {
                SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + sefimDb + "]..Product SET ProductName = REPLACE(ProductName, '''', '') WHERE ProductName LIKE '%''%'");
            }
            catch { }

            // 2. Şube ve Fiyat Başlıklarını kontrol et
            string branchId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Branches] WHERE [Name]='" + sefimDb.Replace("'", "''") + "'");
            if (string.IsNullOrEmpty(branchId))
            {
                // Şube yoksa otomatik oluştur
                SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO [" + forzaDb + "].[dbo].[Branches] ([Name],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) " +
                                                   "SELECT TOP 1 '" + sefimDb.Replace("'", "''") + "', 1, '" + userId + "', GETDATE(), '" + userId + "', GETDATE()");
                branchId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Branches] WHERE [Name]='" + sefimDb.Replace("'", "''") + "'");
            }

            // Alış Fiyat Başlığı
            string qAlisHdr = "DECLARE @KS INT=ISNULL((SELECT COUNT(*) FROM [" + forzaDb + "]..PriceHeaders WHERE BusinessId='" + businessId + "' AND Info='VARSAYILAN' AND IsSalePrice=0 AND IsDefault=1 AND Status=1), 0); " +
                              "IF @KS=0 BEGIN " +
                              "INSERT INTO [" + forzaDb + "]..PriceHeaders (Info,StartDate,EndDate,IsSalePrice,IsDefault,ApplyAllProducts,ApplyAllCustomers,BusinessId,BranchId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) " +
                              "SELECT 'VARSAYILAN',NULL,NULL,0,1,0,0,'" + businessId + "','" + branchId + "','" + userId + "',GETDATE(),'" + userId + "',GETDATE(),1 END;";
            SqlIslemleri.InsertUpdateDeleteYap(qAlisHdr);

            // Satış Fiyat Başlığı
            string qSatisHdr = "DECLARE @KS INT=ISNULL((SELECT COUNT(*) FROM [" + forzaDb + "]..PriceHeaders WHERE BusinessId='" + businessId + "' AND Info='VARSAYILAN' AND IsSalePrice=1 AND IsDefault=1 AND Status=1), 0); " +
                               "IF @KS=0 BEGIN " +
                               "INSERT INTO [" + forzaDb + "]..PriceHeaders (Info,StartDate,EndDate,IsSalePrice,IsDefault,ApplyAllProducts,ApplyAllCustomers,BusinessId,BranchId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) " +
                               "SELECT 'VARSAYILAN',NULL,NULL,1,1,0,0,'" + businessId + "','" + branchId + "','" + userId + "',GETDATE(),'" + userId + "',GETDATE(),1 END;";
            SqlIslemleri.InsertUpdateDeleteYap(qSatisHdr);

            string satisFiyatId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..PriceHeaders WHERE BusinessId='" + businessId + "' AND Info='VARSAYILAN' AND IsSalePrice=1 AND IsDefault=1 AND Status=1");

            // 3. Kategori Etiketleri ve Kategoriler (Tür)
            string ozellikAdi = "Tür";
            string catLableKs = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM [" + forzaDb + "]..CategoryLables WHERE Name='" + ozellikAdi + "'");
            if (catLableKs == "0")
            {
                SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO [" + forzaDb + "].[dbo].[CategoryLables] ([Name],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) " +
                                                   "SELECT '" + ozellikAdi + "', 1, '" + userId + "', GETDATE(), '" + userId + "', GETDATE()");
            }

            string kategoriLableId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..CategoryLables WHERE Name='" + ozellikAdi + "'");

            // Şefim ProductGroup -> Forza Categories
            string catSyncSql = "INSERT INTO [" + forzaDb + "]..Categories (ParentCategoryId, [Name], CategoryLableId, Type, CreatedUserId, CreatedAt, UpdatedUserId, UpdatedAt, Status) " +
                                "SELECT '00000000-0000-0000-0000-000000000000', ProductGroup, '" + kategoriLableId + "', 1, '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1 " +
                                "FROM [" + sefimDb + "]..Product " +
                                "WHERE ISNULL(ProductGroup,'') <> '' AND ProductGroup COLLATE Turkish_CI_AS NOT IN (SELECT Name FROM [" + forzaDb + "]..Categories WHERE CategoryLableId='" + kategoriLableId + "' AND Type=1) " +
                                "GROUP BY ProductGroup";
            SqlIslemleri.InsertUpdateDeleteYap(catSyncSql);

            // 4. OptionCats -> ProductOptionCategories
            try
            {
                string optCatSyncSql = "INSERT INTO [" + forzaDb + "]..[ProductOptionCategories] ([Name],[DefaultSelection],[MinSelection],[MaxSelection],[CategoryName],[Price],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[OrderNumber]) " +
                                       "SELECT Name, 1, MAX(MinSelections), MAX(MaxSelections), Name, 0, '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1, 1 " +
                                       "FROM [" + sefimDb + "]..OptionCats " +
                                       "WHERE ISNULL(Name,'') <> '' AND Name COLLATE Turkish_CI_AS NOT IN (SELECT Name FROM [" + forzaDb + "]..ProductOptionCategories) " +
                                       "GROUP BY Name";
                SqlIslemleri.InsertUpdateDeleteYap(optCatSyncSql);
            }
            catch { }

            // 5. Şefim Ürünlerini Oku
            string prodQuery = @"
SELECT Id, 
       ProductName, 
       '0' AS AnaId, 
       'AnaUrun' AS AnaUrun, 
       ISNULL(Price, 0) AS Price, 
       ISNULL(VatRate, 0) AS VatRate, 
       ISNULL(ProductGroup, '') AS ProductGroup,
       (SELECT COUNT(*) FROM [" + sefimDb + @"]..Choice1 AS c1 WHERE c1.ProductId=Pro.Id) AS ks
FROM [" + sefimDb + @"]..Product AS Pro 
ORDER BY (SELECT COUNT(*) FROM [" + sefimDb + @"]..Choice1 AS c1 WHERE c1.ProductId=Pro.Id) DESC";

            DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(prodQuery);
            if (dt == null || dt.Rows.Count == 0)
            {
                onLog("⚠ Şefim veritabanında aktarılacak ürün bulunamadı.", Color.FromArgb(202, 138, 4), false);
                return;
            }

            int total = dt.Rows.Count;
            int inserted = 0;
            int skipped = 0;

            for (int i = 0; i < total; i++)
            {
                DataRow row = dt.Rows[i];
                if (row["Id"] == DBNull.Value) continue;
                int itemId = 0;
                if (!int.TryParse(row["Id"].ToString(), out itemId)) continue;

                string prodName = row["ProductName"] != DBNull.Value ? row["ProductName"].ToString() : "";
                string prodNameSafe = prodName.Replace("'", "''").Trim();
                string prodGroup = dt.Columns.Contains("ProductGroup") && row["ProductGroup"] != DBNull.Value ? row["ProductGroup"].ToString() : "";

                decimal priceVal = 0m;
                if (dt.Columns.Contains("Price") && row["Price"] != DBNull.Value)
                {
                    decimal.TryParse(row["Price"].ToString().Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out priceVal);
                }
                decimal vatVal = 0m;
                if (dt.Columns.Contains("VatRate") && row["VatRate"] != DBNull.Value)
                {
                    decimal.TryParse(row["VatRate"].ToString().Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out vatVal);
                }

                onProgress(i + 1, total, string.Format("Ürün: {0} ({1}/{2})", prodName, i + 1, total));

                string existCount = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM [" + forzaDb + "]..[Products] WHERE [Name]='" + prodNameSafe + "'");

                if (existCount == "0")
                {
                    // A. Products Ekle
                    string insProd = "INSERT INTO [" + forzaDb + "]..Products " +
                        "([ParentId],[Code],[Name],[ShortName],[TypeNo],[IsInventoryTrack],[KindNo],[SecretInfo],[ValueAddedTaxRate],[ValueAddedTaxRateForWholesale],[SpecialCommunicationTaxRate],[ExciseTaxRate],[IsExciseTaxProportional],[PurchaseValueAddedTaxRate],[OriginId],[ExceptionCode],[Gtip],[UblTr],[ExportRegistered],[PrivateBasis],[Withdrawal],[Cparew],[BuyerProductCode],[ProducerProductCode],[FunctionNo],[ECommerce],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[IntegrationType]) " +
                        "SELECT NULL, st.Id, st.ProductName, st.ProductName, 4, 1, NULL, NULL, " +
                        "ISNULL(VatRate, 0), ISNULL(VatRate, 0), 0, 0, 1, ISNULL(VatRate, 0), '74A45147-C6D7-4F71-A166-9459C6707BE7', " +
                        "NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, 1, '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1, 1 " +
                        "FROM [" + sefimDb + "]..Product AS ST WHERE st.Id='" + itemId + "'";
                    WriteFileLog(insProd, "StoklarLog");
                    SqlIslemleri.InsertUpdateDeleteYap(insProd);

                    string newProdId = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..Products WHERE [Name]='" + prodNameSafe + "'");

                    // B. ProductUnits Ekle (Varsayılan ADET birimi)
                    string insUnit = "INSERT INTO [" + forzaDb + "]..ProductUnits " +
                        "([ProductId],[UnitId],[Factor],[Description],[IsMainUnit],[IsDefault],[Width],[Length],[Height],[NetWeight],[GrossWeight],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                        "SELECT '" + newProdId + "', ISNULL((SELECT TOP 1 Br1.Id FROM [" + forzaDb + "]..Units AS Br1 WHERE Br1.Name = 'ADET'), (SELECT TOP 1 Id FROM [" + forzaDb + "]..Units)), 1, '', 1, 1, 0, 0, 0, 0, 0, '" +
                        userId + "', GETDATE(), '" + userId + "', GETDATE(), 1 " +
                        "FROM [" + sefimDb + "]..Product AS ST WHERE ST.Id = '" + itemId + "'";
                    SqlIslemleri.InsertUpdateDeleteYap(insUnit);

                    string newUnitId = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + forzaDb + "]..ProductUnits WHERE ProductId='" + newProdId + "' ORDER BY CreatedAt DESC");

                    // C. ProductPrices Ekle
                    string priceStr = priceVal.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string vatStr = vatVal.ToString(System.Globalization.CultureInfo.InvariantCulture);

                    string insPrice = "INSERT INTO [" + forzaDb + "]..ProductPrices " +
                        "([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                        "SELECT '" + satisFiyatId + "', '" + newProdId + "', '" + newUnitId + "', '" + currencyUnitId + "', NULL, NULL, " +
                        priceStr + ", 1, 2, NULL, '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1";
                    SqlIslemleri.InsertUpdateDeleteYap(insPrice);

                    // D. ProductCategories Ekle
                    if (!string.IsNullOrEmpty(prodGroup))
                    {
                        string catId = SqlIslemleri.TekVeriOku("SELECT Id FROM [" + forzaDb + "]..Categories WHERE CategoryLableId='" + kategoriLableId + "' AND Name='" + prodGroup.Replace("'", "''") + "'");
                        if (!string.IsNullOrEmpty(catId))
                        {
                            string insCat = "INSERT INTO [" + forzaDb + "].[dbo].[ProductCategories] ([ProductId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                                            "SELECT '" + newProdId + "', '" + catId + "', '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1";
                            SqlIslemleri.InsertUpdateDeleteYap(insCat);
                        }
                    }

                    // E. ProductChoices (Choice1)
                    try
                    {
                        string insC1 = "INSERT INTO [" + forzaDb + "]..ProductChoices (MainId,Name,ProductId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) " +
                                       "SELECT NULL, Name, '" + newProdId + "', '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1 " +
                                       "FROM [" + sefimDb + "]..Choice1 WHERE ProductId=" + itemId;
                        SqlIslemleri.InsertUpdateDeleteYap(insC1);
                    }
                    catch { }

                    // F. ProductChoices (Choice2 - Alt Seçenekler)
                    try
                    {
                        string insC2 = "INSERT INTO [" + forzaDb + "]..ProductChoices (MainId,Name,ProductId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) " +
                                       "SELECT (SELECT Id FROM [" + forzaDb + "]..ProductChoices WHERE Name=c1.Name AND ProductId='" + newProdId + "'), c2.Name, '" + newProdId + "', '" +
                                       userId + "', GETDATE(), '" + userId + "', GETDATE(), 1 " +
                                       "FROM [" + sefimDb + "]..Choice2 AS c2 " +
                                       "LEFT JOIN [" + sefimDb + "]..Choice1 AS c1 ON c2.Choice1Id=c1.Id " +
                                       "WHERE c2.ProductId=" + itemId;
                        SqlIslemleri.InsertUpdateDeleteYap(insC2);
                    }
                    catch { }

                    // G. ProductOptions
                    try
                    {
                        string catId = SqlIslemleri.TekVeriOku("SELECT Id FROM [" + forzaDb + "]..Categories WHERE CategoryLableId='" + kategoriLableId + "' AND Name='" + prodGroup.Replace("'", "''") + "'");
                        string insOpt = "INSERT INTO [" + forzaDb + "]..ProductOptions (Name,ProductId,ProductOptionCategoryId,ProductUnitId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status,Factor,CanSelectableQuantity) " +
                                        "SELECT Name, '" + newProdId + "', '" + (catId ?? "") + "', '" + newUnitId + "', '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1, 1, 1 " +
                                        "FROM [" + sefimDb + "]..Options AS tt WHERE tt.ProductId=" + itemId;
                        SqlIslemleri.InsertUpdateDeleteYap(insOpt);

                        string insOptExt = "INSERT INTO [" + forzaDb + "]..ProductOptions (Name,ProductId,ProductOptionCategoryId,ProductUnitId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status,Factor,CanSelectableQuantity) " +
                                           "SELECT Name, '" + newProdId + "', (SELECT TOP 1 Id FROM [" + forzaDb + "]..ProductOptionCategories WHERE Name=tt.Category), '" +
                                           newUnitId + "', '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1, 1, 1 " +
                                           "FROM [" + sefimDb + "]..Options AS tt WHERE LEN(ISNULL(Category,''))>0 AND tt.ProductId=" + itemId;
                        SqlIslemleri.InsertUpdateDeleteYap(insOptExt);
                    }
                    catch { }

                    inserted++;
                    if (inserted <= 10 || inserted % 25 == 0)
                        onLog("  ✓ Yeni ürün eklendi: " + prodName, Color.FromArgb(22, 101, 52), false);
                }
                else
                {
                    skipped++;
                }
            }

            WriteFileLog("Stoklar Aktarim Bitti.", "StoklarLog");
            onLog(string.Format("✓ Menü Ürünleri aktarımı tamamlandı. Toplam: {0} (Yeni Eklenen: {1}, Zaten Mevcut: {2})", total, inserted, skipped), Color.FromArgb(22, 101, 52), true);
        }

        #endregion

        #region 3. Mevcut Ürün Eşitleme (Products & IntegrationProducts)

        /// <summary>
        /// Şefim ürünlerini Forza [Products] ile eşleştirir, [IntegrationProducts] ve şube [ProductPrices] günceller.
        /// </summary>
        public static void AktarProducts(
            string forzaDb,
            string sefimDb,
            string businessCode,
            string userId,
            Action<string, Color, bool> onLog,
            Action<int, int, string> onProgress)
        {
            if (string.IsNullOrEmpty(forzaDb)) throw new ArgumentException("Forza veritabanı seçilmelidir.");
            if (string.IsNullOrEmpty(sefimDb)) throw new ArgumentException("Şefim veritabanı seçilmelidir.");

            string businessId = ResolveBusinessId(forzaDb, businessCode);
            userId = ResolveUserId(forzaDb, userId);
            string currencyUnitId = ResolveCurrencyUnitId(forzaDb);

            onLog("▶ Mevcut Ürün Eşitleme (IntegrationProducts) başlatıldı: [" + sefimDb + "]", Color.FromArgb(30, 41, 59), true);
            WriteFileLog("Products Aktarim Başladi.", "ProductsLog");

            string branchId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Branches] WHERE [Name]='" + sefimDb.Replace("'", "''") + "'");
            if (string.IsNullOrEmpty(branchId))
            {
                onLog("⚠ Şube bulunamadı. Önce Şubeler (Branches) aktarımı yapınız.", Color.FromArgb(220, 38, 38), false);
                return;
            }

            string subeFiyatInd = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[PriceHeaders] WHERE BranchId='" + branchId + "' AND [Info]='VARSAYILAN'");

            string sql = "SELECT Id, ProductName, '0' AS AnaId, 'AnaUrun' AS AnaUrun, ISNULL(Price,0) AS Price, ISNULL(VatRate,0) AS VatRate FROM [" + sefimDb + "]..Product";
            DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(sql);
            if (dt == null || dt.Rows.Count == 0)
            {
                onLog("⚠ Şefim ürün tablosu boş.", Color.FromArgb(202, 138, 4), false);
                return;
            }

            int total = dt.Rows.Count;
            int matched = 0;
            int unmatched = 0;

            for (int i = 0; i < total; i++)
            {
                DataRow row = dt.Rows[i];
                if (row["Id"] == DBNull.Value) continue;
                int itemId = 0;
                if (!int.TryParse(row["Id"].ToString(), out itemId)) continue;

                string prodName = row["ProductName"] != DBNull.Value ? row["ProductName"].ToString() : "";
                string prodNameSafe = prodName.Replace("'", "''").Trim();
                onProgress(i + 1, total, string.Format("Eşleniyor: {0} ({1}/{2})", prodName, i + 1, total));

                string forzaProdId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Products] WHERE [Name]='" + prodNameSafe + "'");
                if (string.IsNullOrEmpty(forzaProdId))
                {
                    unmatched++;
                    continue;
                }

                string unitId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[ProductUnits] WHERE [ProductId]='" + forzaProdId + "'");

                // IntegrationProducts Kontrol & Ekle
                string intgKs = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM [" + forzaDb + "]..[IntegrationProducts] WHERE [BranchId]='" + branchId + "' AND [ForzaProductId]='" + forzaProdId + "' AND IntegrationProductNumber='" + itemId + "'");
                if (intgKs == "0")
                {
                    string insIntg = "INSERT INTO [" + forzaDb + "]..[IntegrationProducts] ([BranchId],[ForzaProductId],[IntegrationProductId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[IntegrationProductNumber]) " +
                                     "SELECT '" + branchId + "','" + forzaProdId + "',NULL,'" + userId + "',GETDATE(),'" + userId + "',GETDATE(),1,'" + itemId + "'";
                    WriteFileLog(insIntg, "ProductsLog");
                    SqlIslemleri.InsertUpdateDeleteYap(insIntg);
                }

                // Şube Özel Fiyat Kontrol & Ekle
                if (!string.IsNullOrEmpty(subeFiyatInd) && !string.IsNullOrEmpty(unitId))
                {
                    string fiyatKs = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM [" + forzaDb + "]..[ProductPrices] WHERE [PriceHeaderId]='" + subeFiyatInd + "' AND [ProductId]='" + forzaProdId + "' AND ProductUnitId='" + unitId + "'");
                    if (fiyatKs == "0")
                    {
                        decimal priceVal = 0m;
                        if (dt.Columns.Contains("Price") && row["Price"] != DBNull.Value)
                        {
                            decimal.TryParse(row["Price"].ToString().Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out priceVal);
                        }
                        decimal vatVal = 0m;
                        if (dt.Columns.Contains("VatRate") && row["VatRate"] != DBNull.Value)
                        {
                            decimal.TryParse(row["VatRate"].ToString().Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out vatVal);
                        }
                        string priceStr = priceVal.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        string vatStr = vatVal.ToString(System.Globalization.CultureInfo.InvariantCulture);

                        string insPrice = "INSERT INTO [" + forzaDb + "]..[ProductPrices] ([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                                          "SELECT '" + subeFiyatInd + "','" + forzaProdId + "','" + unitId + "','" + currencyUnitId + "',NULL,NULL," +
                                          priceStr + ",1," + vatStr + "," + vatStr + ",'" + userId + "',GETDATE(),'" + userId + "',GETDATE(),1";
                        WriteFileLog(insPrice, "ProductsLog");
                        SqlIslemleri.InsertUpdateDeleteYap(insPrice);
                    }
                }

                matched++;
            }

            WriteFileLog("Products Aktarim Bitti.", "ProductsLog");
            onLog(string.Format("✓ Mevcut Ürün Eşitleme tamamlandı. Toplam: {0} (Eşleşen: {1}, Bulunamayan: {2})", total, matched, unmatched), Color.FromArgb(22, 101, 52), true);
        }

        #endregion

        #region 4. Ürün Seçenekleri (ProductChoices)

        /// <summary>
        /// Şefim Choice1 ve Choice2 seçeneklerini Forza [ProductChoices], [IntegrationChoices] ve [ProductChoicePrices] tablolarına aktarır.
        /// </summary>
        public static void AktarProductChoices(
            string forzaDb,
            string sefimDb,
            string businessCode,
            string userId,
            Action<string, Color, bool> onLog,
            Action<int, int, string> onProgress)
        {
            if (string.IsNullOrEmpty(forzaDb)) throw new ArgumentException("Forza veritabanı seçilmelidir.");
            if (string.IsNullOrEmpty(sefimDb)) throw new ArgumentException("Şefim veritabanı seçilmelidir.");

            userId = ResolveUserId(forzaDb, userId);
            string branchId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Branches] WHERE [Name]='" + sefimDb.Replace("'", "''") + "'");
            string subeFiyatInd = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[PriceHeaders] WHERE BranchId='" + branchId + "' AND [Info]='VARSAYILAN'");

            onLog("▶ Ürün Seçenekleri (ProductChoices) aktarımı başlatıldı: [" + sefimDb + "]", Color.FromArgb(30, 41, 59), true);
            WriteFileLog("ProductChoices Aktarim Başladi.", "ProductChoicesLog");

            // Dönem 1 (Choice1) ve Dönem 2 (Choice2)
            for (int donem = 1; donem <= 2; donem++)
            {
                string sql;
                if (donem == 1)
                {
                    sql = "SELECT C1.Id, REPLACE(C1.Name, '''', '') AS ProductName, Pro.Id AS AnaId, REPLACE(Pro.ProductName, '''', '') AS AnaUrun, ISNULL(C1.Price,0) AS Price, ISNULL(VatRate,0) AS VatRate, '' AS c2name " +
                          "FROM [" + sefimDb + "]..Product AS Pro " +
                          "LEFT JOIN [" + sefimDb + "]..Choice1 AS C1 ON C1.ProductId=Pro.Id " +
                          "WHERE C1.Id IS NOT NULL";
                }
                else
                {
                    sql = "SELECT C2.Id, REPLACE(C2.Name, '''', '') AS ProductName, Pro.Id AS AnaId, REPLACE(Pro.ProductName, '''', '') AS AnaUrun, ISNULL(C1.Price,0) AS Price, ISNULL(VatRate,0) AS VatRate, C1.Name AS c2name " +
                          "FROM [" + sefimDb + "]..Product AS Pro " +
                          "LEFT JOIN [" + sefimDb + "]..Choice1 AS C1 ON C1.ProductId=Pro.Id " +
                          "LEFT JOIN [" + sefimDb + "]..Choice2 AS C2 ON C2.ProductId=Pro.Id AND C2.Choice1Id=C1.Id " +
                          "WHERE C2.Id IS NOT NULL";
                }

                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(sql);
                if (dt == null || dt.Rows.Count == 0) continue;

                int total = dt.Rows.Count;
                for (int i = 0; i < total; i++)
                {
                    DataRow row = dt.Rows[i];
                    if (row["Id"] == DBNull.Value) continue;
                    int itemId = 0;
                    if (!int.TryParse(row["Id"].ToString(), out itemId)) continue;

                    string anaUrun = row["AnaUrun"] != DBNull.Value ? row["AnaUrun"].ToString() : "";
                    string prodName = row["ProductName"] != DBNull.Value ? row["ProductName"].ToString() : "";
                    string anaUrunSafe = anaUrun.Replace("'", "''").Trim();
                    string choiceNameSafe = prodName.Replace("'", "''").Trim();

                    onProgress(i + 1, total, string.Format("Choice{0}: {1} › {2} ({3}/{4})", donem, anaUrun, prodName, i + 1, total));

                    string anaUrunId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Products] WHERE [Name]='" + anaUrunSafe + "'");
                    if (string.IsNullOrEmpty(anaUrunId)) continue;

                    string choiceId;
                    if (donem == 1)
                    {
                        choiceId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[ProductChoices] WHERE ProductId='" + anaUrunId + "' AND [Name]='" + choiceNameSafe + "'");
                    }
                    else
                    {
                        string c2name = dt.Columns.Contains("c2name") && row["c2name"] != DBNull.Value ? row["c2name"].ToString().Replace("'", "''") : "";
                        choiceId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[ProductChoices] WHERE ProductId='" + anaUrunId + "' AND [Name]='" + choiceNameSafe + "' AND MainId IN (SELECT Id FROM [" + forzaDb + "]..ProductChoices WHERE Name='" + c2name + "' AND ProductId='" + anaUrunId + "')");
                    }

                    if (string.IsNullOrEmpty(choiceId)) continue;

                    string unitId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[ProductUnits] WHERE [ProductId]='" + anaUrunId + "'");

                    // IntegrationChoices
                    string intgKs = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM [" + forzaDb + "]..[IntegrationChoices] WHERE [BranchId]='" + branchId + "' AND [ForzaChoiceId]='" + choiceId + "'");
                    if (intgKs == "0")
                    {
                        string insIntg = "INSERT INTO [" + forzaDb + "]..[IntegrationChoices] ([IntegrationChoiceId],[ForzaChoiceId],[BranchId],[TableName],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[IntegrationChoiceNumber]) " +
                                         "SELECT NULL, '" + choiceId + "', '" + branchId + "', 'Choice" + donem + "', '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1, '" + itemId + "'";
                        WriteFileLog(insIntg, "ProductChoicesLog");
                        SqlIslemleri.InsertUpdateDeleteYap(insIntg);
                    }

                    // ProductChoicePrices
                    if (!string.IsNullOrEmpty(subeFiyatInd) && !string.IsNullOrEmpty(unitId))
                    {
                        string productPriceId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[ProductPrices] WHERE [PriceHeaderId]='" + subeFiyatInd + "' AND [ProductId]='" + anaUrunId + "' AND ProductUnitId='" + unitId + "'");
                        if (!string.IsNullOrEmpty(productPriceId))
                        {
                            string priceCheck = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM [" + forzaDb + "]..[ProductChoicePrices] WHERE [ProductPriceId]='" + productPriceId + "' AND [ProductChoiceId]='" + choiceId + "'");
                            if (priceCheck == "0")
                            {
                                decimal priceVal = 0m;
                                if (dt.Columns.Contains("Price") && row["Price"] != DBNull.Value)
                                {
                                    decimal.TryParse(row["Price"].ToString().Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out priceVal);
                                }
                                string priceStr = priceVal.ToString(System.Globalization.CultureInfo.InvariantCulture);
                                string insPcp = "INSERT INTO [" + forzaDb + "]..[ProductChoicePrices] ([ProductChoiceId],[ProductPriceId],[Price],[IntegrationChoiceId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                                                "SELECT '" + choiceId + "', '" + productPriceId + "', " + priceStr + ", NULL, '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1";
                                WriteFileLog(insPcp, "ProductChoicesLog");
                                SqlIslemleri.InsertUpdateDeleteYap(insPcp);
                            }
                        }
                    }
                }
            }

            WriteFileLog("ProductChoices Aktarim Bitti.", "ProductChoicesLog");
            onLog("✓ Ürün Seçenekleri (ProductChoices) aktarımı tamamlandı.", Color.FromArgb(22, 101, 52), true);
        }

        #endregion

        #region 5. Ürün Opsiyonları & Ekstralar (ProductOptions)

        /// <summary>
        /// Şefim Options tablosunu Forza [ProductOptions], [IntegrationProductOptions], 
        /// [ProductOptionPrices] ve [IntegrationProductOptionCategories] tablolarına aktarır.
        /// </summary>
        public static void AktarProductOptions(
            string forzaDb,
            string sefimDb,
            string businessCode,
            string userId,
            Action<string, Color, bool> onLog,
            Action<int, int, string> onProgress)
        {
            if (string.IsNullOrEmpty(forzaDb)) throw new ArgumentException("Forza veritabanı seçilmelidir.");
            if (string.IsNullOrEmpty(sefimDb)) throw new ArgumentException("Şefim veritabanı seçilmelidir.");

            userId = ResolveUserId(forzaDb, userId);
            string branchId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Branches] WHERE [Name]='" + sefimDb.Replace("'", "''") + "'");
            string subeFiyatInd = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[PriceHeaders] WHERE BranchId='" + branchId + "' AND [Info]='VARSAYILAN'");

            onLog("▶ Ürün Opsiyonları (ProductOptions) aktarımı başlatıldı: [" + sefimDb + "]", Color.FromArgb(30, 41, 59), true);
            WriteFileLog("ProductOptions Aktarim Başladi.", "ProductOptionsLog");

            // A. Standart Opsiyonlar
            string sqlOpt = "SELECT C1.Id, REPLACE(C1.Name, '''', '') AS ProductName, Pro.Id AS AnaId, REPLACE(Pro.ProductName, '''', '') AS AnaUrun, ISNULL(C1.Price,0) AS Price, ISNULL(VatRate,0) AS VatRate " +
                            "FROM [" + sefimDb + "]..Product AS Pro " +
                            "LEFT JOIN [" + sefimDb + "]..Options AS C1 ON C1.ProductId=Pro.Id " +
                            "WHERE C1.Id IS NOT NULL";

            DataTable dtOpt = SqlIslemleri.VerileriTabloyaDoldur(sqlOpt);
            if (dtOpt != null && dtOpt.Rows.Count > 0)
            {
                int total = dtOpt.Rows.Count;
                for (int i = 0; i < total; i++)
                {
                    DataRow row = dtOpt.Rows[i];
                    if (row["Id"] == DBNull.Value) continue;
                    int itemId = 0;
                    if (!int.TryParse(row["Id"].ToString(), out itemId)) continue;

                    string anaUrun = row["AnaUrun"] != DBNull.Value ? row["AnaUrun"].ToString() : "";
                    string prodName = row["ProductName"] != DBNull.Value ? row["ProductName"].ToString() : "";
                    string anaUrunSafe = anaUrun.Replace("'", "''").Trim();
                    string optNameSafe = prodName.Replace("'", "''").Trim();

                    onProgress(i + 1, total, string.Format("Opsiyon: {0} › {1} ({2}/{3})", anaUrun, prodName, i + 1, total));

                    string anaUrunId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[Products] WHERE [Name]='" + anaUrunSafe + "'");
                    if (string.IsNullOrEmpty(anaUrunId)) continue;

                    string optId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[ProductOptions] WHERE ProductId='" + anaUrunId + "' AND [Name]='" + optNameSafe + "'");
                    if (string.IsNullOrEmpty(optId)) continue;

                    string unitId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[ProductUnits] WHERE [ProductId]='" + anaUrunId + "'");

                    // IntegrationProductOptions
                    string intgKs = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM [" + forzaDb + "]..[IntegrationProductOptions] WHERE [BranchId]='" + branchId + "' AND [ForzaOptionId]='" + optId + "'");
                    if (intgKs == "0")
                    {
                        string insIntg = "INSERT INTO [" + forzaDb + "]..[IntegrationProductOptions] ([IntegrationOptionId],[ForzaOptionId],[BranchId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[IntegrationOptionNumber]) " +
                                         "SELECT NULL, '" + optId + "', '" + branchId + "', '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1, '" + itemId + "'";
                        WriteFileLog(insIntg, "ProductOptionsLog");
                        SqlIslemleri.InsertUpdateDeleteYap(insIntg);
                    }

                    // ProductOptionPrices
                    if (!string.IsNullOrEmpty(subeFiyatInd) && !string.IsNullOrEmpty(unitId))
                    {
                        string productPriceId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[ProductPrices] WHERE [PriceHeaderId]='" + subeFiyatInd + "' AND [ProductId]='" + anaUrunId + "' AND ProductUnitId='" + unitId + "'");
                        if (!string.IsNullOrEmpty(productPriceId))
                        {
                            string priceCheck = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM [" + forzaDb + "]..[ProductOptionPrices] WHERE [ProductPriceId]='" + productPriceId + "' AND [OptionId]='" + optId + "'");
                            if (priceCheck == "0")
                            {
                                decimal priceVal = 0m;
                                if (dtOpt.Columns.Contains("Price") && row["Price"] != DBNull.Value)
                                {
                                    decimal.TryParse(row["Price"].ToString().Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out priceVal);
                                }
                                string priceStr = priceVal.ToString(System.Globalization.CultureInfo.InvariantCulture);
                                string insPop = "INSERT INTO [" + forzaDb + "]..[ProductOptionPrices] ([OptionId],[ProductPriceId],[Price],[IntegrationOptionId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                                                "SELECT '" + optId + "', '" + productPriceId + "', " + priceStr + ", NULL, '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1";
                                WriteFileLog(insPop, "ProductOptionsLog");
                                SqlIslemleri.InsertUpdateDeleteYap(insPop);
                            }
                        }
                    }
                }
            }

            // B. Ekstra Kategori Opsiyonları (ProductOptionsExkra)
            string sqlExkra = "SELECT C1.Id, REPLACE(C1.Category, '''', '') AS ProductName, Pro.Id AS AnaId, REPLACE(Pro.ProductName, '''', '') AS AnaUrun " +
                              "FROM [" + sefimDb + "]..Product AS Pro " +
                              "LEFT JOIN [" + sefimDb + "]..Options AS C1 ON C1.ProductId=Pro.Id " +
                              "WHERE C1.Id IS NOT NULL AND LEN(ISNULL(C1.Category,''))>0";

            DataTable dtExkra = SqlIslemleri.VerileriTabloyaDoldur(sqlExkra);
            if (dtExkra != null && dtExkra.Rows.Count > 0)
            {
                int total = dtExkra.Rows.Count;
                for (int i = 0; i < total; i++)
                {
                    DataRow row = dtExkra.Rows[i];
                    if (row["Id"] == DBNull.Value) continue;
                    int itemId = 0;
                    if (!int.TryParse(row["Id"].ToString(), out itemId)) continue;

                    string catOptName = row["ProductName"] != DBNull.Value ? row["ProductName"].ToString() : "";
                    string catOptNameSafe = catOptName.Replace("'", "''").Trim();

                    string optCatId = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM [" + forzaDb + "]..[ProductOptionCategories] WHERE [Name]='" + catOptNameSafe + "'");
                    if (string.IsNullOrEmpty(optCatId)) continue;

                    string intgKs = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM [" + forzaDb + "]..[IntegrationProductOptionCategories] WHERE [BranchId]='" + branchId + "' AND [ForzaOptionCategoryId]='" + optCatId + "'");
                    if (intgKs == "0")
                    {
                        string insIntg = "INSERT INTO [" + forzaDb + "]..[IntegrationProductOptionCategories] ([IntegrationOptionCategoryId],[ForzaOptionCategoryId],[BranchId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[IntegrationOptionCategoryNumber]) " +
                                         "SELECT NULL, '" + optCatId + "', '" + branchId + "', '" + userId + "', GETDATE(), '" + userId + "', GETDATE(), 1, '" + itemId + "'";
                        WriteFileLog(insIntg, "ProductOptionsLog");
                        SqlIslemleri.InsertUpdateDeleteYap(insIntg);
                    }
                }
            }

            WriteFileLog("ProductOptions Aktarim Bitti.", "ProductOptionsLog");
            onLog("✓ Ürün Opsiyonları & Ekstralar (ProductOptions) aktarımı tamamlandı.", Color.FromArgb(22, 101, 52), true);
        }

        #endregion
    }
}
