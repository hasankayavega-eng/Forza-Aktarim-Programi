using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using VeriVegaBaglanti;
using TrendyolProduct.Models;

namespace TrendyolProduct
{
    internal class ForzaBakiyeKayit
    {
        public string Tanim;
        public decimal Bakiye;
        public string ParaBirimi;

        public ForzaBakiyeKayit(string tanim, decimal bakiye, string paraBirimi = "TL")
        {
            Tanim = tanim;
            Bakiye = bakiye;
            ParaBirimi = paraBirimi;
        }
    }

    /// <summary>
    /// Vega (Kaynak) ile Forza (Hedef) arasında detaylı mutabakat ve denetim kontrollerini yürüten motor (.NET 4.5 / C# 5 Uyumlu)
    /// </summary>
    public static class MutabakatKontrolMotoru
    {
        public static string NormalizeParaBirimi(string pb)
        {
            if (string.IsNullOrWhiteSpace(pb)) return "TL";
            pb = pb.Trim().ToUpperInvariant();
            if (pb == "TRY" || pb == "TL" || pb == "TL." || pb == "TURK LIRASI") return "TL";
            if (pb == "USD" || pb == "DOLAR" || pb == "$") return "USD";
            if (pb == "EUR" || pb == "EURO" || pb == "€") return "EUR";
            return pb;
        }
        #region 1. Cari Bakiye Kontrolü

        public static List<MutabakatSatirModel> CariBakiyeKontrolu(string vegaDb, string forzaDb, string firma, string donem, string baslangicTarihi, string businessId = null)
        {
            var sonuclar = new List<MutabakatSatirModel>();
            try
            {
                // 1. Vega Cari Bakiyeleri
                string vegaSql = string.Format(@"
                    SELECT 
                        RTRIM(LTRIM(CAR.FIRMAKODU)) AS Kod,
                        ISNULL(CAR.FIRMAADI, '') AS Tanim,
                        ISNULL(HR.PARABIRIMI, 'TL') AS ParaBirimi,
                        CAST(SUM((HR.BORC - HR.ALACAK) / CASE WHEN ISNULL(HR.KUR, 0) = 0 THEN 1.0 ELSE HR.KUR END) AS decimal(18,2)) AS VegaBakiye
                    FROM [{0}]..[{1}{2}TBLCARIHAREKETLERI] AS HR WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{1}TBLCARI] AS CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
                    WHERE HR.TARIH >= '{3}'
                    GROUP BY CAR.FIRMAKODU, CAR.FIRMAADI, HR.PARABIRIMI
                    HAVING SUM(HR.BORC - HR.ALACAK) <> 0", vegaDb, firma, donem, baslangicTarihi);

                DataTable dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSql);

                // 2. Forza Cari Bakiyeleri (TemplateCustomerBalanceSummeriesView)
                string bFilter = !string.IsNullOrEmpty(businessId) ? string.Format(" AND BusinessId = '{0}'", businessId) : "";
                string forzaSql = string.Format(@"
                    SELECT 
                        RTRIM(LTRIM(CustomerNumber)) AS Kod,
                        ISNULL(CustomerName, '') AS Tanim,
                        ISNULL(CurrencyUnitName, 'TL') AS ParaBirimi,
                        CAST(ISNULL(DOVIZBAKIYE, ISNULL(TRYBAKIYE, 0)) AS decimal(18,2)) AS ForzaBakiye
                    FROM [{0}]..[TemplateCustomerBalanceSummeriesView] WITH (NOLOCK)
                    WHERE CustomerNumber IS NOT NULL AND CustomerNumber <> ''{1}", forzaDb, bFilter);

                DataTable dtForza = null;
                try { dtForza = SqlIslemleri.VerileriTabloyaDoldur(forzaSql); } catch { }

                if ((dtForza == null || dtForza.Rows.Count == 0) && !string.IsNullOrEmpty(bFilter))
                {
                    try
                    {
                        string forzaSqlNoBiz = string.Format(@"
                            SELECT 
                                RTRIM(LTRIM(CustomerNumber)) AS Kod,
                                ISNULL(CustomerName, '') AS Tanim,
                                ISNULL(CurrencyUnitName, 'TL') AS ParaBirimi,
                                CAST(ISNULL(DOVIZBAKIYE, ISNULL(TRYBAKIYE, 0)) AS decimal(18,2)) AS ForzaBakiye
                            FROM [{0}]..[TemplateCustomerBalanceSummeriesView] WITH (NOLOCK)
                            WHERE CustomerNumber IS NOT NULL AND CustomerNumber <> ''", forzaDb);
                        dtForza = SqlIslemleri.VerileriTabloyaDoldur(forzaSqlNoBiz);
                    }
                    catch { }
                }

                if (dtForza == null || dtForza.Rows.Count == 0)
                {
                    try
                    {
                        string forzaSqlFallback = string.Format(@"
                            SELECT 
                                RTRIM(LTRIM(CustomerNumber)) AS Kod,
                                ISNULL(CustomerName, '') AS Tanim,
                                'TL' AS ParaBirimi,
                                CAST(ISNULL(TRYBAKIYE, 0) AS decimal(18,2)) AS ForzaBakiye
                            FROM [{0}]..[TemplateCustomerBalanceSummeriesView] WITH (NOLOCK)
                            WHERE CustomerNumber IS NOT NULL AND CustomerNumber <> ''", forzaDb);
                        dtForza = SqlIslemleri.VerileriTabloyaDoldur(forzaSqlFallback);
                    }
                    catch { }
                }

                var forzaDict = new Dictionary<string, ForzaBakiyeKayit>(StringComparer.OrdinalIgnoreCase);
                if (dtForza != null)
                {
                    foreach (DataRow row in dtForza.Rows)
                    {
                        string kod = row["Kod"] != null && row["Kod"] != DBNull.Value ? row["Kod"].ToString().Trim() : "";
                        if (string.IsNullOrEmpty(kod)) continue;
                        string tanim = row["Tanim"] != null && row["Tanim"] != DBNull.Value ? row["Tanim"].ToString() : "";
                        string pb = row.Table.Columns.Contains("ParaBirimi") && row["ParaBirimi"] != null && row["ParaBirimi"] != DBNull.Value ? row["ParaBirimi"].ToString().Trim() : "TL";
                        decimal bakiye = row["ForzaBakiye"] != null && row["ForzaBakiye"] != DBNull.Value ? Convert.ToDecimal(row["ForzaBakiye"]) : 0m;

                        string key = kod + "_" + NormalizeParaBirimi(pb);
                        forzaDict[key] = new ForzaBakiyeKayit(tanim, bakiye, pb);
                    }
                }

                // Forza'nın TemplateCustomerBalanceSummeriesView görünümü personel (CustomerType=3) ve pasif/sistem
                // carilerini (DEVİR, PEŞİN vb.) listelemez. Bu cariler için bakiyeyi ham belge/ödeme hareketlerinden hesapla.
                try
                {
                    string hamSql = string.Format(@"
                        SET QUOTED_IDENTIFIER ON;
                        WITH R AS (
                            SELECT d.CustomerId, SUM(CASE WHEN dt.IsInput = 0 THEN dd.RowAmount ELSE -dd.RowAmount END) AS T
                            FROM [{0}]..Documents d WITH (NOLOCK)
                            JOIN [{0}]..DocumentTypes dt WITH (NOLOCK) ON dt.Id = d.DocumentTypeId
                            JOIN [{0}]..DocumentDetails dd WITH (NOLOCK) ON dd.Status = 1 AND (CASE
                                WHEN ISNULL(dd.WaybillId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000' AND ISNULL(dd.BillId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000' THEN ISNULL(dd.VoucherId,'00000000-0000-0000-0000-000000000000')
                                WHEN ISNULL(dd.BillId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000' THEN dd.WaybillId ELSE dd.BillId END) = d.Id
                            WHERE d.Status = 1 AND d.IsWriteToCustomer = 1 {1}
                            GROUP BY d.CustomerId
                            UNION ALL
                            SELECT pd.CustomerId, SUM(CASE WHEN dt.IsInput = 0 THEN pd.Amount ELSE -pd.Amount END)
                            FROM [{0}]..Payments p WITH (NOLOCK)
                            JOIN [{0}]..PaymentDetails pd WITH (NOLOCK) ON pd.PaymentId = p.Id AND pd.Status = 1
                            JOIN [{0}]..DocumentTypes dt WITH (NOLOCK) ON dt.Id = p.DocumentTypeId
                            WHERE p.Status = 1 AND p.IsWriteToCustomer = 1 {2}
                            GROUP BY pd.CustomerId)
                        SELECT RTRIM(LTRIM(c.CustomerNumber)) AS Kod, ISNULL(c.Name,'') AS Tanim, CAST(SUM(R.T) AS decimal(18,2)) AS ForzaBakiye
                        FROM R JOIN [{0}]..Customers c WITH (NOLOCK) ON c.Id = R.CustomerId
                        WHERE c.CustomerNumber IS NOT NULL AND c.CustomerNumber <> '' AND (ISNULL(c.Status,0) <> 1 OR ISNULL(c.CustomerType,0) = 3)
                        GROUP BY c.CustomerNumber, c.Name",
                        forzaDb,
                        string.IsNullOrEmpty(businessId) ? "" : string.Format(" AND d.BusinessId = '{0}'", businessId),
                        string.IsNullOrEmpty(businessId) ? "" : string.Format(" AND p.BusinessId = '{0}'", businessId));
                    DataTable dtHam = SqlIslemleri.VerileriTabloyaDoldur(hamSql);
                    if (dtHam != null)
                    {
                        foreach (DataRow row in dtHam.Rows)
                        {
                            string kod = row["Kod"] != DBNull.Value ? row["Kod"].ToString().Trim() : "";
                            if (string.IsNullOrEmpty(kod)) continue;
                            string key = kod + "_" + NormalizeParaBirimi("TRY");
                            if (forzaDict.ContainsKey(key)) continue;
                            decimal bakiye = row["ForzaBakiye"] != DBNull.Value ? Convert.ToDecimal(row["ForzaBakiye"]) : 0m;
                            forzaDict[key] = new ForzaBakiyeKayit(row["Tanim"].ToString(), bakiye, "TRY");
                        }
                    }
                }
                catch { }

                var islenenForzaKeyler = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (dtVega != null)
                {
                    foreach (DataRow row in dtVega.Rows)
                    {
                        string kod = row["Kod"] != null && row["Kod"] != DBNull.Value ? row["Kod"].ToString().Trim() : "";
                        if (string.IsNullOrEmpty(kod)) continue;
                        string tanim = row["Tanim"] != null && row["Tanim"] != DBNull.Value ? row["Tanim"].ToString() : "";
                        string pb = row["ParaBirimi"] != null && row["ParaBirimi"] != DBNull.Value ? row["ParaBirimi"].ToString() : "TL";
                        decimal vegaBakiye = row["VegaBakiye"] != null && row["VegaBakiye"] != DBNull.Value ? Convert.ToDecimal(row["VegaBakiye"]) : 0m;

                        string key = kod + "_" + NormalizeParaBirimi(pb);

                        decimal forzaBakiye = 0m;
                        bool forzaVar = false;

                        ForzaBakiyeKayit fVal;
                        if (forzaDict.TryGetValue(key, out fVal))
                        {
                            forzaBakiye = fVal.Bakiye;
                            forzaVar = true;
                            islenenForzaKeyler.Add(key);
                        }

                        decimal fark = vegaBakiye - forzaBakiye;
                        MutabakatDurumu durum;
                        string durumMetni;

                        if (!forzaVar)
                        {
                            durum = MutabakatDurumu.ForzadaYok;
                            durumMetni = "⚠️ Forza'da Yok / Eksik";
                        }
                        else if (Math.Abs(fark) < 0.01m)
                        {
                            durum = MutabakatDurumu.Esit;
                            durumMetni = "✔ Uyuşuyor";
                        }
                        else
                        {
                            durum = MutabakatDurumu.FarkVar;
                            durumMetni = string.Format("❌ Fark Var ({0:N2} {1})", fark, pb);
                        }

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Cari",
                            Kod = kod,
                            Tanim = tanim,
                            EkBilgi = pb,
                            VegaDeger = vegaBakiye,
                            ForzaDeger = forzaBakiye,
                            Fark = fark,
                            Durum = durum,
                            DurumMetni = durumMetni
                        });
                    }
                }

                // Sadece Forza'da olan cariler
                foreach (KeyValuePair<string, ForzaBakiyeKayit> kvp in forzaDict)
                {
                    if (!islenenForzaKeyler.Contains(kvp.Key) && Math.Abs(kvp.Value.Bakiye) >= 0.05m)
                    {
                        string[] parts = kvp.Key.Split('_');
                        string kod = parts.Length > 0 ? parts[0] : kvp.Key;
                        string pb = kvp.Value.ParaBirimi ?? (parts.Length > 1 ? parts[1] : "TL");

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Cari",
                            Kod = kod,
                            Tanim = kvp.Value.Tanim,
                            EkBilgi = pb,
                            VegaDeger = 0m,
                            ForzaDeger = kvp.Value.Bakiye,
                            Fark = -kvp.Value.Bakiye,
                            Durum = MutabakatDurumu.VegadaYok,
                            DurumMetni = "⚪ Sadece Forza'da Var"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                sonuclar.Add(new MutabakatSatirModel
                {
                    Modul = "Cari",
                    Kod = "HATA",
                    Tanim = "Cari kontrolü sırasında hata: " + ex.Message,
                    Durum = MutabakatDurumu.FarkVar,
                    DurumMetni = "Hata"
                });
            }

            sonuclar = sonuclar
                .OrderBy(x => x.Durum == MutabakatDurumu.Esit ? 1 : 0)
                .ThenByDescending(x => Math.Abs(x.Fark))
                .ThenBy(x => x.Kod)
                .ToList();

            return sonuclar;
        }

        #endregion

        #region 2. Stok Miktar / Envanter Kontrolü

        public static List<MutabakatSatirModel> StokMiktarKontrolu(string vegaDb, string forzaDb, string firma, string donem, string baslangicTarihi, string businessId = null)
        {
            var sonuclar = new List<MutabakatSatirModel>();
            try
            {
                // 1. Vega Stok Envanteri (TBLDEPOENVANTER tablosundan - SSMS ile birebir aynı)
                string vegaSql1 = string.Format(@"
                    SELECT 
                        RTRIM(LTRIM(STK.STOKKODU)) AS Kod,
                        ISNULL(STK.MALINCINSI, '') AS Tanim,
                        'Genel Depo' AS DepoKodu,
                        CAST(SUM(HR.ENVANTER) AS decimal(18,2)) AS VegaMiktar
                    FROM [{0}]..[{1}TBLSTOKLAR] STK WITH (NOLOCK)
                    INNER JOIN [{0}]..[{1}{2}TBLDEPOENVANTER] HR WITH (NOLOCK) ON HR.STOKNO = STK.IND
                    WHERE STK.STOKKODU IS NOT NULL AND STK.STOKKODU <> ''
                    GROUP BY STK.STOKKODU, STK.MALINCINSI
                    HAVING SUM(HR.ENVANTER) <> 0", vegaDb, firma, donem);

                DataTable dtVega = null;
                try
                {
                    dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSql1);
                }
                catch { }

                // Fallback: TBLDEPOENVANTER boşsa veya yoksa TBLSTOKHAREKETLERI (GIREN - CIKAN) ile dene
                if (dtVega == null || dtVega.Rows.Count == 0)
                {
                    string vegaSql2 = string.Format(@"
                        SELECT 
                            RTRIM(LTRIM(STK.STOKKODU)) AS Kod,
                            ISNULL(STK.MALINCINSI, '') AS Tanim,
                            'Genel Depo' AS DepoKodu,
                            CAST(SUM(ISNULL(HR.GIREN, 0) - ISNULL(HR.CIKAN, 0)) AS decimal(18,2)) AS VegaMiktar
                        FROM [{0}]..[{1}TBLSTOKLAR] STK WITH (NOLOCK)
                        INNER JOIN [{0}]..[{1}{2}TBLSTOKHAREKETLERI] HR WITH (NOLOCK) ON HR.STOKNO = STK.IND
                        WHERE STK.STOKKODU IS NOT NULL AND STK.STOKKODU <> ''
                        GROUP BY STK.STOKKODU, STK.MALINCINSI
                        HAVING SUM(ISNULL(HR.GIREN, 0) - ISNULL(HR.CIKAN, 0)) <> 0", vegaDb, firma, donem);

                    try
                    {
                        dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSql2);
                    }
                    catch { }
                }

                // 2. Forza Stok Miktarları (Inventories tablosu toplam)
                string bFilter = !string.IsNullOrEmpty(businessId) ? string.Format(" AND D.BusinessId = '{0}'", businessId) : "";
                string forzaSql = string.Format(@"
                    SELECT 
                        RTRIM(LTRIM(P.Code)) AS Kod,
                        ISNULL(P.Name, '') AS Tanim,
                        CAST(ISNULL(SUM(CASE WHEN INV.IsInput = 1 THEN INV.InventoryQuantity ELSE -INV.InventoryQuantity END), 0) AS decimal(18,2)) AS ForzaMiktar
                    FROM [{0}]..[Products] P WITH (NOLOCK)
                    LEFT JOIN [{0}]..[Inventories] INV WITH (NOLOCK) ON INV.ProductId = P.Id
                    LEFT JOIN [{0}]..[Documents] D WITH (NOLOCK) ON D.Id = INV.DocumentId
                    WHERE P.Code IS NOT NULL AND P.Code <> ''{1}
                    GROUP BY P.Code, P.Name", forzaDb, bFilter);

                DataTable dtForza = null;
                try
                {
                    dtForza = SqlIslemleri.VerileriTabloyaDoldur(forzaSql);
                }
                catch { }

                var forzaDict = new Dictionary<string, ForzaBakiyeKayit>(StringComparer.OrdinalIgnoreCase);
                if (dtForza != null)
                {
                    foreach (DataRow row in dtForza.Rows)
                    {
                        string kod = row["Kod"] != null && row["Kod"] != DBNull.Value ? row["Kod"].ToString().Trim() : "";
                        if (string.IsNullOrEmpty(kod)) continue;
                        string tanim = row["Tanim"] != null && row["Tanim"] != DBNull.Value ? row["Tanim"].ToString() : "";
                        decimal miktar = row["ForzaMiktar"] != null && row["ForzaMiktar"] != DBNull.Value ? Convert.ToDecimal(row["ForzaMiktar"]) : 0m;
                        forzaDict[kod] = new ForzaBakiyeKayit(tanim, miktar);
                    }
                }

                var islenenStoklar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (dtVega != null)
                {
                    foreach (DataRow row in dtVega.Rows)
                    {
                        string kod = row["Kod"] != null && row["Kod"] != DBNull.Value ? row["Kod"].ToString().Trim() : "";
                        if (string.IsNullOrEmpty(kod)) continue;

                        string tanim = row["Tanim"] != null && row["Tanim"] != DBNull.Value ? row["Tanim"].ToString() : "";
                        string depo = row["DepoKodu"] != null && row["DepoKodu"] != DBNull.Value ? row["DepoKodu"].ToString() : "MERKEZ";
                        decimal vegaMiktar = row["VegaMiktar"] != null && row["VegaMiktar"] != DBNull.Value ? Convert.ToDecimal(row["VegaMiktar"]) : 0m;

                        decimal forzaMiktar = 0m;
                        bool forzadaVar = false;

                        if (forzaDict.ContainsKey(kod))
                        {
                            forzadaVar = true;
                            forzaMiktar = forzaDict[kod].Bakiye;
                            if (string.IsNullOrEmpty(tanim)) tanim = forzaDict[kod].Tanim;
                        }

                        islenenStoklar.Add(kod);

                        decimal fark = vegaMiktar - forzaMiktar;
                        MutabakatDurumu durum;
                        string durumMetni;

                        if (!forzadaVar)
                        {
                            durum = MutabakatDurumu.ForzadaYok;
                            durumMetni = "⚠️ Forza'da Yok";
                        }
                        else if (Math.Abs(fark) <= 0.001m)
                        {
                            durum = MutabakatDurumu.Esit;
                            durumMetni = "✔ Uyuşuyor";
                        }
                        else
                        {
                            durum = MutabakatDurumu.FarkVar;
                            durumMetni = string.Format("❌ Miktar Farkı ({0:N2})", fark);
                        }

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Stok",
                            Kod = kod,
                            Tanim = tanim,
                            EkBilgi = depo,
                            VegaDeger = vegaMiktar,
                            ForzaDeger = forzaMiktar,
                            Fark = fark,
                            Durum = durum,
                            DurumMetni = durumMetni
                        });
                    }
                }

                // Sadece Forza'da olan stoklar
                foreach (KeyValuePair<string, ForzaBakiyeKayit> kvp in forzaDict)
                {
                    if (!islenenStoklar.Contains(kvp.Key) && Math.Abs(kvp.Value.Bakiye) > 0.001m)
                    {
                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Stok",
                            Kod = kvp.Key,
                            Tanim = kvp.Value.Tanim,
                            EkBilgi = "Forza",
                            VegaDeger = 0m,
                            ForzaDeger = kvp.Value.Bakiye,
                            Fark = -kvp.Value.Bakiye,
                            Durum = MutabakatDurumu.VegadaYok,
                            DurumMetni = "⚪ Sadece Forza'da Var"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                sonuclar.Add(new MutabakatSatirModel
                {
                    Modul = "Stok",
                    Kod = "HATA",
                    Tanim = "Stok kontrolü sırasında hata: " + ex.Message,
                    EkBilgi = "-",
                    VegaDeger = 0m,
                    ForzaDeger = 0m,
                    Fark = 0m,
                    Durum = MutabakatDurumu.FarkVar,
                    DurumMetni = "Hata"
                });
            }

            sonuclar = sonuclar
                .OrderBy(x => x.Durum == MutabakatDurumu.Esit ? 1 : 0)
                .ThenByDescending(x => Math.Abs(x.Fark))
                .ThenBy(x => x.Kod)
                .ToList();

            return sonuclar;
        }

        public static List<MutabakatSatirModel> BankaBakiyeKontrolu(string vegaDb, string forzaDb, string firma, string donem, string baslangicTarihi = null, string businessId = null)
        {
            var sonuclar = new List<MutabakatSatirModel>();
            try
            {
                // 1. Vega Banka Bakiyeleri (TBLBANKAHAREKETLERI öncelikli)
                string dateClauseVega = !string.IsNullOrEmpty(baslangicTarihi) ? string.Format(" WHERE HR.TARIH >= '{0}'", baslangicTarihi) : "";

                string vegaSql = string.Format(@"
                    SELECT 
                        RTRIM(LTRIM(CAR.KOD)) AS Kod,
                        ISNULL(CAR.ADI, '') AS Tanim,
                        ISNULL(HR.PARABIRIMI, 'TL') AS ParaBirimi,
                        CAST(SUM((HR.BORC - HR.ALACAK) / CASE WHEN ISNULL(HR.KUR, 0) = 0 THEN 1.0 ELSE HR.KUR END) AS decimal(18,2)) AS VegaBakiye
                    FROM [{0}]..[{1}{2}TBLBANKAHAREKETLERI] HR WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{1}TBLBANKALAR] CAR WITH (NOLOCK) ON CAR.IND = HR.BANKANO
                    {3}
                    GROUP BY CAR.KOD, CAR.ADI, HR.PARABIRIMI
                    HAVING SUM(HR.BORC - HR.ALACAK) <> 0", vegaDb, firma, donem, dateClauseVega);

                DataTable dtVega = null;
                try
                {
                    dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSql);
                }
                catch { }

                // Fallback: TBLBANKAGENELHAREKET tablosu
                if (dtVega == null || dtVega.Rows.Count == 0)
                {
                    string vegaSqlFallback = string.Format(@"
                        SELECT 
                            RTRIM(LTRIM(CAR.KOD)) AS Kod,
                            ISNULL(CAR.ADI, '') AS Tanim,
                            ISNULL(HR.PARABIRIMI, 'TL') AS ParaBirimi,
                            CAST(SUM((HR.BORC - HR.ALACAK) / CASE WHEN ISNULL(HR.KUR, 0) = 0 THEN 1.0 ELSE HR.KUR END) AS decimal(18,2)) AS VegaBakiye
                        FROM [{0}]..[{1}{2}TBLBANKAGENELHAREKET] HR WITH (NOLOCK)
                        LEFT JOIN [{0}]..[{1}TBLBANKALAR] CAR WITH (NOLOCK) ON CAR.IND = HR.BANKANO
                        {3}
                        GROUP BY CAR.KOD, CAR.ADI, HR.PARABIRIMI
                        HAVING SUM(HR.BORC - HR.ALACAK) <> 0", vegaDb, firma, donem, dateClauseVega);
                    try
                    {
                        dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSqlFallback);
                    }
                    catch { }
                }

                // 2. Forza Banka Hareketleri & Bakiyeleri (PaymentDetails + Payments CTE)
                string dateClauseForza = !string.IsNullOrEmpty(baslangicTarihi) ? string.Format(" AND p.Date >= '{0}'", baslangicTarihi) : "";
                string bFilterForza = !string.IsNullOrEmpty(businessId) ? string.Format(" AND (p.BusinessId = '{0}' OR b.Id = '{0}')", businessId) : "";

                string forzaSql = string.Format(@"
                    ;WITH hesap AS
                    (
                        SELECT
                            CAST(
                                ISNULL(
                                    (
                                        SELECT MAX(t.Date)
                                        FROM [{0}]..[Transactions] t WITH (NOLOCK)
                                        WHERE t.Status = 1 AND t.PaymentDetailId = pd.Id
                                    ),
                                    p.Date
                                ) AS DATE
                            ) AS Tarih,
                            bank.Name AS BankaAdi,
                            bb.Name AS BankaSube,
                            ba.BankAccountName AS BankaHesapAdi,
                            ba.AccountNumber AS BankaHesapNo,
                            ba.Iban AS BankaIban,
                            ba.Id AS BankAccountId,
                            b.Id AS BusinessesId,
                            b.Name AS FirmaAdi,
                            ISNULL(cu.Name, 'TL') AS ParaBirimi,
                            ISNULL(CASE WHEN dot.IsInput = 1 THEN pd.CurrencyUnitAmount END, 0) AS Payee,
                            ISNULL(CASE WHEN dot.IsInput = 0 THEN pd.CurrencyUnitAmount END, 0) AS Dept
                        FROM [{0}]..[PaymentDetails] pd WITH (NOLOCK)
                        LEFT JOIN [{0}]..[Payments] p WITH (NOLOCK) ON p.Id = pd.PaymentId AND p.Status = 1
                        LEFT JOIN [{0}]..[DocumentTypes] dot WITH (NOLOCK) ON dot.Id = p.DocumentTypeId AND dot.Status = 1
                        LEFT JOIN [{0}]..[Customers] cr WITH (NOLOCK) ON cr.Id = pd.CustomerId
                        LEFT JOIN [{0}]..[BankAccounts] ba WITH (NOLOCK) ON ba.Id = pd.BankAccountId
                        LEFT JOIN [{0}]..[BankBranches] bb WITH (NOLOCK) ON bb.Id = ba.BankBranchId
                        LEFT JOIN [{0}]..[Banks] bank WITH (NOLOCK) ON bank.Id = bb.BankId
                        LEFT JOIN [{0}]..[Businesses] b WITH (NOLOCK) ON b.Id = p.BusinessId
                        LEFT JOIN [{0}]..[Branches] br WITH (NOLOCK) ON br.Id = p.BranchId
                        LEFT JOIN [{0}]..[Cashiers] cs WITH (NOLOCK) ON cs.Id = pd.CashierId
                        LEFT JOIN [{0}]..[Users] us WITH (NOLOCK) ON us.Id = p.UserId
                        LEFT JOIN [{0}]..[DocumentKinds] dk WITH (NOLOCK) ON dk.Id = p.DocumentKindId
                        LEFT JOIN [{0}]..[CurrencyUnits] cu WITH (NOLOCK) ON cu.Id = pd.CurrencyUnitId
                        WHERE pd.PaymentType IN (5,6,7,8,25)
                          AND ISNULL(pd.BankAccountId, '00000000-0000-0000-0000-000000000000') <> '00000000-0000-0000-0000-000000000000'
                          AND ISNULL(ba.CustomerId, '00000000-0000-0000-0000-000000000000') = '00000000-0000-0000-0000-000000000000'
                          {1}
                          {2}
                    )
                    SELECT 
                        RTRIM(LTRIM(BankaHesapAdi)) AS Kod,
                        ISNULL(BankaAdi + CASE WHEN LEN(ISNULL(BankaHesapNo, '')) > 0 THEN ' (' + BankaHesapNo + ')' ELSE '' END, BankaHesapAdi) AS Tanim,
                        ISNULL(ParaBirimi, 'TL') AS ParaBirimi,
                        ISNULL(BankaIban, '') AS Iban,
                        CAST(SUM(Payee - Dept) AS decimal(18,2)) AS ForzaBakiye
                    FROM hesap
                    WHERE BankaHesapAdi IS NOT NULL AND BankaHesapAdi <> ''
                    GROUP BY BankaHesapAdi, BankaAdi, BankaHesapNo, BankaIban, ParaBirimi
                    ORDER BY Kod;", forzaDb, dateClauseForza, bFilterForza);

                DataTable dtForza = null;
                try
                {
                    dtForza = SqlIslemleri.VerileriTabloyaDoldur(forzaSql);
                }
                catch { }

                // Fallback: BankAccounts tablosu TotalBalance
                if (dtForza == null || dtForza.Rows.Count == 0)
                {
                    string bFilterWhere = !string.IsNullOrEmpty(businessId) ? string.Format(" WHERE BA.BusinessId = '{0}'", businessId) : "";
                    string forzaSqlFallback = string.Format(@"
                        SELECT 
                            RTRIM(LTRIM(BA.BankAccountName)) AS Kod,
                            ISNULL(BA.AccountNumber, '') AS Tanim,
                            'TL' AS ParaBirimi,
                            ISNULL(BA.Iban, '') AS Iban,
                            CAST(ISNULL(BA.TotalBalance, 0) AS decimal(18,2)) AS ForzaBakiye
                        FROM [{0}]..[BankAccounts] BA WITH (NOLOCK){1}", forzaDb, bFilterWhere);
                    try
                    {
                        dtForza = SqlIslemleri.VerileriTabloyaDoldur(forzaSqlFallback);
                    }
                    catch { }
                }

                var forzaDict = new Dictionary<string, ForzaBakiyeKayit>(StringComparer.OrdinalIgnoreCase);
                if (dtForza != null)
                {
                    foreach (DataRow row in dtForza.Rows)
                    {
                        string kod = row["Kod"] != null && row["Kod"] != DBNull.Value ? row["Kod"].ToString().Trim() : "";
                        if (string.IsNullOrEmpty(kod)) continue;
                        string tanim = row["Tanim"] != null && row["Tanim"] != DBNull.Value ? row["Tanim"].ToString() : "";
                        string pb = row.Table.Columns.Contains("ParaBirimi") && row["ParaBirimi"] != null && row["ParaBirimi"] != DBNull.Value ? row["ParaBirimi"].ToString().Trim() : "TL";
                        decimal bakiye = row["ForzaBakiye"] != null && row["ForzaBakiye"] != DBNull.Value ? Convert.ToDecimal(row["ForzaBakiye"]) : 0m;

                        string key = kod + "_" + NormalizeParaBirimi(pb);
                        forzaDict[key] = new ForzaBakiyeKayit(tanim, bakiye, pb);
                    }
                }

                var islenenForzaKeyler = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (dtVega != null)
                {
                    foreach (DataRow row in dtVega.Rows)
                    {
                        string kod = row["Kod"] != null && row["Kod"] != DBNull.Value ? row["Kod"].ToString().Trim() : "";
                        if (string.IsNullOrEmpty(kod)) continue;
                        string tanim = row["Tanim"] != null && row["Tanim"] != DBNull.Value ? row["Tanim"].ToString() : "";
                        string pb = row["ParaBirimi"] != null && row["ParaBirimi"] != DBNull.Value ? row["ParaBirimi"].ToString() : "TL";
                        decimal vegaBakiye = row["VegaBakiye"] != null && row["VegaBakiye"] != DBNull.Value ? Convert.ToDecimal(row["VegaBakiye"]) : 0m;

                        string key = kod + "_" + NormalizeParaBirimi(pb);

                        decimal forzaBakiye = 0m;
                        bool forzaVar = false;

                        ForzaBakiyeKayit fVal;
                        if (forzaDict.TryGetValue(key, out fVal))
                        {
                            forzaBakiye = fVal.Bakiye;
                            forzaVar = true;
                            islenenForzaKeyler.Add(key);
                        }

                        decimal fark = vegaBakiye - forzaBakiye;
                        MutabakatDurumu durum = !forzaVar
                            ? MutabakatDurumu.ForzadaYok
                            : (Math.Abs(fark) < 0.01m ? MutabakatDurumu.Esit : MutabakatDurumu.FarkVar);

                        string durumMetni = !forzaVar
                            ? "⚠️ Forza'da Yok"
                            : (Math.Abs(fark) < 0.01m ? "✔ Uyuşuyor" : string.Format("❌ Fark Var ({0:N2})", fark));

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Banka",
                            Kod = kod,
                            Tanim = tanim,
                            EkBilgi = pb,
                            VegaDeger = vegaBakiye,
                            ForzaDeger = forzaBakiye,
                            Fark = fark,
                            Durum = durum,
                            DurumMetni = durumMetni
                        });
                    }
                }

                // Sadece Forza'da olan banka hesapları
                foreach (KeyValuePair<string, ForzaBakiyeKayit> kvp in forzaDict)
                {
                    if (!islenenForzaKeyler.Contains(kvp.Key) && Math.Abs(kvp.Value.Bakiye) >= 0.05m)
                    {
                        string[] parts = kvp.Key.Split('_');
                        string kod = parts.Length > 0 ? parts[0] : kvp.Key;
                        string pb = kvp.Value.ParaBirimi ?? (parts.Length > 1 ? parts[1] : "TL");

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Banka",
                            Kod = kod,
                            Tanim = kvp.Value.Tanim,
                            EkBilgi = pb,
                            VegaDeger = 0m,
                            ForzaDeger = kvp.Value.Bakiye,
                            Fark = -kvp.Value.Bakiye,
                            Durum = MutabakatDurumu.VegadaYok,
                            DurumMetni = "⚪ Sadece Forza'da Var"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                sonuclar.Add(new MutabakatSatirModel
                {
                    Modul = "Banka",
                    Kod = "HATA",
                    Tanim = "Banka kontrolü sırasında hata: " + ex.Message,
                    Durum = MutabakatDurumu.FarkVar,
                    DurumMetni = "Hata"
                });
            }

            sonuclar = sonuclar
                .OrderBy(x => x.Durum == MutabakatDurumu.Esit ? 1 : 0)
                .ThenByDescending(x => Math.Abs(x.Fark))
                .ThenBy(x => x.Kod)
                .ToList();

            return sonuclar;
        }

        #endregion

        #region 4. Kasa Bakiye Kontrolü

        public static List<MutabakatSatirModel> KasaBakiyeKontrolu(string vegaDb, string forzaDb, string firma, string donem, string businessId = null)
        {
            var sonuclar = new List<MutabakatSatirModel>();
            try
            {
                // 1. Vega Kasa Bakiyeleri (GELIR - GIDER)
                // Önce dönemli tablo: [{firma}{donem}TBLKASA]
                string vegaSql = string.Format(@"
                    SELECT 
                        ISNULL(RTRIM(LTRIM(KASAADI)), 'MERKEZ') AS Kod,
                        ISNULL(KASAADI, 'MERKEZ KASA') AS Tanim,
                        CAST(SUM(ISNULL(GELIR, 0) - ISNULL(GIDER, 0)) AS decimal(18,2)) AS VegaBakiye
                    FROM [{0}]..[{1}{2}TBLKASA] WITH (NOLOCK)
                    WHERE ISNULL(ISLEMTIPI,1)=1
                    GROUP BY KASAADI", vegaDb, firma, donem);

                DataTable dtVega = null;
                try
                {
                    dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSql);
                }
                catch { }

                // Dönemsiz tablo fallback: [{firma}TBLKASA]
                if (dtVega == null || dtVega.Rows.Count == 0)
                {
                    string vegaSqlDonemsiz = string.Format(@"
                        SELECT 
                            ISNULL(RTRIM(LTRIM(KASAADI)), 'MERKEZ') AS Kod,
                            ISNULL(KASAADI, 'MERKEZ KASA') AS Tanim,
                            CAST(SUM(ISNULL(GELIR, 0) - ISNULL(GIDER, 0)) AS decimal(18,2)) AS VegaBakiye
                        FROM [{0}]..[{1}TBLKASA] WITH (NOLOCK)
                        WHERE ISNULL(ISLEMTIPI,1)=1
                        GROUP BY KASAADI", vegaDb, firma);
                    try
                    {
                        dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSqlDonemsiz);
                    }
                    catch { }
                }

                // 2. Forza Kasalar (Önce TemplateCashierSummeriesView, yoksa Cashiers + PaymentDetails + Payments)
                string bFilterView = !string.IsNullOrEmpty(businessId) ? string.Format(" AND BusinessId = '{0}'", businessId) : "";
                string forzaSqlView = string.Format(@"
                    SELECT 
                        RTRIM(LTRIM(KasaAdi)) AS Kod,
                        ISNULL(KasaAdi, 'KASA') AS Tanim,
                        CAST(ISNULL(SUM(Bakiye), 0) AS decimal(18,2)) AS ForzaBakiye
                    FROM [{0}]..[TemplateCashierSummeriesView] WITH (NOLOCK)
                    WHERE KasaAdi IS NOT NULL AND KasaAdi <> ''{1}
                    GROUP BY KasaAdi", forzaDb, bFilterView);

                DataTable dtForza = null;
                try
                {
                    dtForza = SqlIslemleri.VerileriTabloyaDoldur(forzaSqlView);
                }
                catch { }

                if (dtForza == null || dtForza.Rows.Count == 0)
                {
                    string bFilterFallback = !string.IsNullOrEmpty(businessId) ? string.Format(" AND (PAY.BusinessId = '{0}' OR PAY.BusinessId IS NULL)", businessId) : "";
                    string forzaSqlFallback = string.Format(@"
                        SELECT 
                            RTRIM(LTRIM(C.Name)) AS Kod,
                            ISNULL(C.Name, 'KASA') AS Tanim,
                            CAST(ISNULL(SUM(PD.Amount), 0) AS decimal(18,2)) AS ForzaBakiye
                        FROM [{0}]..[Cashiers] C WITH (NOLOCK)
                        LEFT JOIN [{0}]..[PaymentDetails] PD WITH (NOLOCK) ON PD.CashierId = C.Id
                        LEFT JOIN [{0}]..[Payments] PAY WITH (NOLOCK) ON PAY.Id = PD.PaymentId
                        WHERE 1=1{1}
                        GROUP BY C.Name", forzaDb, bFilterFallback);
                    try
                    {
                        dtForza = SqlIslemleri.VerileriTabloyaDoldur(forzaSqlFallback);
                    }
                    catch { }
                }

                var forzaDict = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                if (dtForza != null)
                {
                    foreach (DataRow row in dtForza.Rows)
                    {
                        string kod = row["Kod"] != null && row["Kod"] != DBNull.Value ? row["Kod"].ToString().Trim() : "";
                        if (string.IsNullOrEmpty(kod)) continue;
                        decimal bakiye = row["ForzaBakiye"] != null && row["ForzaBakiye"] != DBNull.Value ? Convert.ToDecimal(row["ForzaBakiye"]) : 0m;
                        forzaDict[kod] = bakiye;
                    }
                }

                var islenenKasalar = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                if (dtVega != null)
                {
                    foreach (DataRow row in dtVega.Rows)
                    {
                        string kod = row["Kod"] != null && row["Kod"] != DBNull.Value ? row["Kod"].ToString().Trim() : "";
                        if (string.IsNullOrEmpty(kod)) continue;
                        string tanim = row["Tanim"] != null && row["Tanim"] != DBNull.Value ? row["Tanim"].ToString() : "";
                        decimal vegaBakiye = row["VegaBakiye"] != null && row["VegaBakiye"] != DBNull.Value ? Convert.ToDecimal(row["VegaBakiye"]) : 0m;

                        decimal forzaBakiye = 0m;
                        bool forzaVar = forzaDict.TryGetValue(kod, out forzaBakiye);
                        if (forzaVar) islenenKasalar.Add(kod);

                        decimal fark = vegaBakiye - forzaBakiye;
                        MutabakatDurumu durum = !forzaVar
                            ? MutabakatDurumu.ForzadaYok
                            : (Math.Abs(fark) < 0.01m ? MutabakatDurumu.Esit : MutabakatDurumu.FarkVar);

                        string durumMetni = !forzaVar
                            ? "⚠️ Forza'da Yok"
                            : (Math.Abs(fark) < 0.01m ? "✔ Uyuşuyor" : string.Format("❌ Fark Var ({0:N2})", fark));

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Kasa",
                            Kod = kod,
                            Tanim = tanim,
                            EkBilgi = "Nakit",
                            VegaDeger = vegaBakiye,
                            ForzaDeger = forzaBakiye,
                            Fark = fark,
                            Durum = durum,
                            DurumMetni = durumMetni
                        });
                    }
                }

                // Sadece Forza'da olan kasalar
                foreach (KeyValuePair<string, decimal> kvp in forzaDict)
                {
                    if (!islenenKasalar.Contains(kvp.Key))
                    {
                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Kasa",
                            Kod = kvp.Key,
                            Tanim = kvp.Key,
                            EkBilgi = "Forza",
                            VegaDeger = 0m,
                            ForzaDeger = kvp.Value,
                            Fark = -kvp.Value,
                            Durum = MutabakatDurumu.VegadaYok,
                            DurumMetni = "⚪ Sadece Forza'da Var"
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                sonuclar.Add(new MutabakatSatirModel
                {
                    Modul = "Kasa",
                    Kod = "HATA",
                    Tanim = "Kasa kontrolü sırasında hata: " + ex.Message,
                    Durum = MutabakatDurumu.FarkVar,
                    DurumMetni = "Hata"
                });
            }

            sonuclar = sonuclar
                .OrderBy(x => x.Durum == MutabakatDurumu.Esit ? 1 : 0)
                .ThenByDescending(x => Math.Abs(x.Fark))
                .ThenBy(x => x.Kod)
                .ToList();

            return sonuclar;
        }

        #endregion

        #region 5. Belge Bazlı Kontrol (Faturalar, İrsaliyeler, Siparişler)

        public static List<MutabakatSatirModel> BelgeBazliKontrol(string vegaDb, string forzaDb, string firma, string donem, string baslangicTarihi, string businessId = null)
        {
            var sonuclar = new List<MutabakatSatirModel>();
            try
            {
                // Vega Belge Listesi (Satış Faturası, Alış Faturası, Satış İrsaliyesi, Alış İrsaliyesi)
                string vegaSql = string.Format(@"
                    SELECT 
                        'Satış Faturası' AS EvrakTuru,
                        RTRIM(LTRIM(ISNULL(HR.BELGENO, ''))) AS EvrakNo,
                        CONVERT(nvarchar(10), HR.TARIH, 104) AS Tarih,
                        ISNULL(CAR.FIRMAKODU, '') AS CariKodu,
                        ISNULL(CAR.FIRMAADI, '') AS CariAdi,
                        CAST(HR.TUTAR AS decimal(18,2)) AS Tutar,
                        0 AS ForzaAktarildi
                    FROM [{0}]..[{1}{2}TBLSATFATBASLIK] HR WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{1}TBLCARI] CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
                    WHERE HR.IPTAL = 0 AND HR.TARIH >= '{3}' AND ISNULL(HR.BELGETIPI, 0) NOT IN (151)

                    UNION ALL

                    SELECT 
                        'Alış Faturası' AS EvrakTuru,
                        RTRIM(LTRIM(ISNULL(HR.BELGENO, ''))) AS EvrakNo,
                        CONVERT(nvarchar(10), HR.TARIH, 104) AS Tarih,
                        ISNULL(CAR.FIRMAKODU, '') AS CariKodu,
                        ISNULL(CAR.FIRMAADI, '') AS CariAdi,
                        CAST(HR.TUTAR AS decimal(18,2)) AS Tutar,
                        0 AS ForzaAktarildi
                    FROM [{0}]..[{1}{2}TBLALFATBASLIK] HR WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{1}TBLCARI] CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
                    WHERE HR.IPTAL = 0 AND HR.TARIH >= '{3}'

                    UNION ALL

                    SELECT 
                        'Satış İrsaliye' AS EvrakTuru,
                        RTRIM(LTRIM(ISNULL(HR.BELGENO, ''))) AS EvrakNo,
                        CONVERT(nvarchar(10), HR.TARIH, 104) AS Tarih,
                        ISNULL(CAR.FIRMAKODU, '') AS CariKodu,
                        ISNULL(CAR.FIRMAADI, '') AS CariAdi,
                        CAST(HR.TUTAR AS decimal(18,2)) AS Tutar,
                        0 AS ForzaAktarildi
                    FROM [{0}]..[{1}{2}TBLSATIRSBASLIK] HR WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{1}TBLCARI] CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
                    WHERE HR.IPTAL = 0 AND HR.TARIH >= '{3}' AND ISNULL(HR.BELGETIPI, 0) NOT IN (151) AND ISNULL(HR.CONVERTED, 0) = 0

                    UNION ALL

                    SELECT 
                        'Alış İrsaliye' AS EvrakTuru,
                        RTRIM(LTRIM(ISNULL(HR.BELGENO, ''))) AS EvrakNo,
                        CONVERT(nvarchar(10), HR.TARIH, 104) AS Tarih,
                        ISNULL(CAR.FIRMAKODU, '') AS CariKodu,
                        ISNULL(CAR.FIRMAADI, '') AS CariAdi,
                        CAST(HR.TUTAR AS decimal(18,2)) AS Tutar,
                        0 AS ForzaAktarildi
                    FROM [{0}]..[{1}{2}TBLALIRSBASLIK] HR WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{1}TBLCARI] CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
                    WHERE HR.IPTAL = 0 AND HR.TARIH >= '{3}' AND ISNULL(HR.BELGETIPI, 0) NOT IN (151) AND ISNULL(HR.CONVERTED, 0) = 0", vegaDb, firma, donem, baslangicTarihi);

                DataTable dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSql);

                // Forza Documents Listesi
                string bFilter = !string.IsNullOrEmpty(businessId) ? string.Format(" AND D.BusinessId = '{0}'", businessId) : "";
                string forzaSql = string.Format(@"
                    SELECT 
                        RTRIM(LTRIM(D.Number)) AS EvrakNo,
                        CONVERT(nvarchar(10), D.Date, 104) AS Tarih,
                        ISNULL(D.CustomerName, '') AS CariAdi,
                        CAST(D.GrandTotal AS decimal(18,2)) AS Tutar
                    FROM [{0}]..[Documents] D WITH (NOLOCK)
                    WHERE D.Date >= '{1}'{2}", forzaDb, baslangicTarihi, bFilter);

                DataTable dtForza = null;
                try
                {
                    dtForza = SqlIslemleri.VerileriTabloyaDoldur(forzaSql);
                }
                catch { }

                var forzaBelgeler = new Dictionary<string, ForzaBakiyeKayit>(StringComparer.OrdinalIgnoreCase);
                if (dtForza != null)
                {
                    foreach (DataRow row in dtForza.Rows)
                    {
                        string evrakNo = row["EvrakNo"] != null && row["EvrakNo"] != DBNull.Value ? row["EvrakNo"].ToString().Trim() : "";
                        if (string.IsNullOrEmpty(evrakNo)) continue;
                        string cari = row["CariAdi"] != null && row["CariAdi"] != DBNull.Value ? row["CariAdi"].ToString() : "";
                        decimal tutar = row["Tutar"] != null && row["Tutar"] != DBNull.Value ? Convert.ToDecimal(row["Tutar"]) : 0m;
                        forzaBelgeler[evrakNo] = new ForzaBakiyeKayit(cari, tutar);
                    }
                }

                if (dtVega != null)
                {
                    foreach (DataRow row in dtVega.Rows)
                    {
                        string evrakTuru = row["EvrakTuru"] != null && row["EvrakTuru"] != DBNull.Value ? row["EvrakTuru"].ToString() : "";
                        string evrakNo = row["EvrakNo"] != null && row["EvrakNo"] != DBNull.Value ? row["EvrakNo"].ToString().Trim() : "";
                        if (string.IsNullOrEmpty(evrakNo) || evrakNo == "BOS") continue;
                        string tarih = row["Tarih"] != null && row["Tarih"] != DBNull.Value ? row["Tarih"].ToString() : "";
                        string cari = row["CariAdi"] != null && row["CariAdi"] != DBNull.Value ? row["CariAdi"].ToString() : "";
                        decimal vegaTutar = row["Tutar"] != null && row["Tutar"] != DBNull.Value ? Convert.ToDecimal(row["Tutar"]) : 0m;

                        decimal forzaTutar = 0m;
                        bool forzaVar = false;

                        ForzaBakiyeKayit fVal;
                        if (forzaBelgeler.TryGetValue(evrakNo, out fVal))
                        {
                            forzaTutar = fVal.Bakiye;
                            forzaVar = true;
                        }

                        decimal fark = vegaTutar - forzaTutar;
                        MutabakatDurumu durum;
                        string durumMetni;

                        if (!forzaVar)
                        {
                            durum = MutabakatDurumu.ForzadaYok;
                            durumMetni = "⚠️ Forza'da Yok / Eksik";
                        }
                        else if (Math.Abs(fark) < 0.01m)
                        {
                            durum = MutabakatDurumu.Esit;
                            durumMetni = "✔ Uyuşuyor (Aktarıldı)";
                        }
                        else
                        {
                            durum = MutabakatDurumu.FarkVar;
                            durumMetni = string.Format("❌ Tutar Farkı ({0:N2} ₺)", fark);
                        }

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Belge",
                            Kod = evrakNo,
                            Tanim = string.Format("{0} - {1}", evrakTuru, cari),
                            EkBilgi = tarih,
                            VegaDeger = vegaTutar,
                            ForzaDeger = forzaTutar,
                            Fark = fark,
                            Durum = durum,
                            DurumMetni = durumMetni
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                sonuclar.Add(new MutabakatSatirModel
                {
                    Modul = "Belge",
                    Kod = "HATA",
                    Tanim = "Belge kontrolü sırasında hata: " + ex.Message,
                    Durum = MutabakatDurumu.FarkVar,
                    DurumMetni = "Hata"
                });
            }

            // Varsayılan sıralama: Önce Uyuşmayanlar/Farklılar, sonra Tarihe göre (en yeni en üstte)
            sonuclar = sonuclar
                .OrderBy(x => x.Durum == MutabakatDurumu.Esit ? 1 : 0)
                .ThenByDescending(x =>
                {
                    DateTime dt;
                    if (DateTime.TryParseExact((x.EkBilgi ?? "").Trim(), "dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt))
                        return dt;
                    return DateTime.MinValue;
                })
                .ThenByDescending(x => Math.Abs(x.Fark))
                .ToList();

            return sonuclar;
        }

        #endregion

        #region 6. Özet KPI Hesaplama

        public static MutabakatOzetModel OzetHesapla(List<MutabakatSatirModel> liste, string modulAdi = "Genel", decimal tolerans = 0m)
        {
            var ozet = new MutabakatOzetModel { ModulAdi = modulAdi };
            if (liste == null || liste.Count == 0) return ozet;

            ozet.ToplamKayit = liste.Count;
            if (tolerans > 0m)
            {
                ozet.EslesenSayisi = liste.Count(x => x.Durum == MutabakatDurumu.Esit || (x.Durum == MutabakatDurumu.FarkVar && Math.Abs(x.Fark) <= tolerans));
                ozet.FarkliSayisi = liste.Count(x => x.Durum == MutabakatDurumu.FarkVar && Math.Abs(x.Fark) > tolerans);
            }
            else
            {
                ozet.EslesenSayisi = liste.Count(x => x.Durum == MutabakatDurumu.Esit);
                ozet.FarkliSayisi = liste.Count(x => x.Durum == MutabakatDurumu.FarkVar);
            }
            ozet.ForzadaEksikSayisi = liste.Count(x => x.Durum == MutabakatDurumu.ForzadaYok);
            ozet.VegadaEksikSayisi = liste.Count(x => x.Durum == MutabakatDurumu.VegadaYok);
            ozet.EksikSayisi = ozet.ForzadaEksikSayisi + ozet.VegadaEksikSayisi;
            ozet.ToplamVega = liste.Sum(x => x.VegaDeger);
            ozet.ToplamForza = liste.Sum(x => x.ForzaDeger);
            ozet.ToplamFark = liste.Sum(x => x.Fark);

            return ozet;
        }

        #endregion

        #region 7. Excel ve HTML Rapor Çıktısı

        public static string ExcelCsvOlarakKaydet(List<MutabakatSatirModel> liste, string baslik, string dosyaYolu)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Modül;Kod / Evrak No;Tanım / Cari / Ünvan;Ek Bilgi;Vega Değeri;Forza Değeri;Fark;Durum");

            foreach (var item in liste)
            {
                string temizTanim = (item.Tanim ?? "").Replace("\"", "\"\"").Replace(";", ",");
                string temizEk = (item.EkBilgi ?? "").Replace("\"", "\"\"").Replace(";", ",");

                sb.AppendLine(string.Format("\"{0}\";\"{1}\";\"{2}\";\"{3}\";{4:0.00};{5:0.00};{6:0.00};\"{7}\"",
                    item.Modul,
                    item.Kod,
                    temizTanim,
                    temizEk,
                    item.VegaDeger,
                    item.ForzaDeger,
                    item.Fark,
                    item.DurumMetni));
            }

            File.WriteAllText(dosyaYolu, sb.ToString(), new UTF8Encoding(true));
            return dosyaYolu;
        }

        public static string HtmlRaporOlarakKaydet(List<MutabakatSatirModel> liste, MutabakatOzetModel ozet, string vegaDb, string forzaDb, string dosyaYolu)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html>");
            sb.AppendLine("<html lang='tr'><head><meta charset='utf-8'><title>Forza - Vega Mutabakat ve Denetim Raporu</title>");
            sb.AppendLine("<style>");
            sb.AppendLine("body { font-family: 'Segoe UI', Tahoma, Arial, sans-serif; margin: 24px; background: #f8fafc; color: #1e293b; }");
            sb.AppendLine(".card { background: white; border-radius: 8px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); padding: 20px; margin-bottom: 20px; }");
            sb.AppendLine(".header { display: flex; justify-content: space-between; align-items: center; border-bottom: 2px solid #e2e8f0; padding-bottom: 12px; margin-bottom: 16px; }");
            sb.AppendLine(".title { font-size: 20px; font-weight: bold; color: #0f172a; }");
            sb.AppendLine(".kpi-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 20px; }");
            sb.AppendLine(".kpi-box { padding: 14px; border-radius: 6px; text-align: center; }");
            sb.AppendLine(".kpi-num { font-size: 22px; font-weight: bold; margin-top: 4px; }");
            sb.AppendLine("table { width: 100%; border-collapse: collapse; font-size: 13px; margin-top: 10px; }");
            sb.AppendLine("th { background: #1e293b; color: white; padding: 10px 8px; text-align: left; }");
            sb.AppendLine("td { padding: 8px; border-bottom: 1px solid #e2e8f0; }");
            sb.AppendLine("tr:hover { background: #f1f5f9; }");
            sb.AppendLine(".badge-ok { background: #dcfce7; color: #15803d; padding: 3px 8px; border-radius: 4px; font-weight: bold; }");
            sb.AppendLine(".badge-err { background: #fee2e2; color: #b91c1c; padding: 3px 8px; border-radius: 4px; font-weight: bold; }");
            sb.AppendLine(".badge-warn { background: #fef3c7; color: #b45309; padding: 3px 8px; border-radius: 4px; font-weight: bold; }");
            sb.AppendLine("</style></head><body>");

            sb.AppendLine("<div class='card'>");
            sb.AppendLine("<div class='header'>");
            sb.AppendLine("<div><div class='title'>📊 Forza - Vega Aktarım Mutabakat & Denetim Raporu</div>");
            sb.AppendLine(string.Format("<div style='color:#64748b; font-size:12px; margin-top:4px;'>Vega DB: <b>{0}</b>  |  Forza DB: <b>{1}</b>  |  Tarih: <b>{2}</b></div></div>",
                vegaDb, forzaDb, DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss")));
            sb.AppendLine("</div>");

            if (ozet != null)
            {
                sb.AppendLine("<div class='kpi-row'>");
                sb.AppendLine(string.Format("<div class='kpi-box' style='background:#f1f5f9;'><div>Toplam Kayıt</div><div class='kpi-num'>{0:N0}</div></div>", ozet.ToplamKayit));
                sb.AppendLine(string.Format("<div class='kpi-box' style='background:#dcfce7; color:#15803d;'><div>Tam Eşleşen</div><div class='kpi-num'>{0:N0}</div></div>", ozet.EslesenSayisi));
                sb.AppendLine(string.Format("<div class='kpi-box' style='background:#fee2e2; color:#b91c1c;'><div>Farklı Kayıt</div><div class='kpi-num'>{0:N0}</div></div>", ozet.FarkliSayisi));
                sb.AppendLine(string.Format("<div class='kpi-box' style='background:#fef3c7; color:#b45309;'><div>Eksik / Bulunamayan</div><div class='kpi-num'>{0:N0}</div></div>", ozet.EksikSayisi));
                sb.AppendLine("</div>");
            }

            sb.AppendLine("<table><thead><tr>");
            sb.AppendLine("<th>Modül</th><th>Kod / Evrak No</th><th>Tanım / Ünvan</th><th>Ek Bilgi</th><th style='text-align:right;'>Vega Değeri</th><th style='text-align:right;'>Forza Değeri</th><th style='text-align:right;'>Fark</th><th>Durum</th>");
            sb.AppendLine("</tr></thead><tbody>");

            foreach (var item in liste)
            {
                string badgeClass = item.Durum == MutabakatDurumu.Esit ? "badge-ok" : (item.Durum == MutabakatDurumu.FarkVar ? "badge-err" : "badge-warn");
                sb.AppendLine("<tr>");
                sb.AppendLine(string.Format("<td><b>{0}</b></td>", item.Modul));
                sb.AppendLine(string.Format("<td>{0}</td>", item.Kod));
                sb.AppendLine(string.Format("<td>{0}</td>", item.Tanim));
                sb.AppendLine(string.Format("<td>{0}</td>", item.EkBilgi));
                sb.AppendLine(string.Format("<td style='text-align:right;'>{0:N2}</td>", item.VegaDeger));
                sb.AppendLine(string.Format("<td style='text-align:right;'>{0:N2}</td>", item.ForzaDeger));
                sb.AppendLine(string.Format("<td style='text-align:right; font-weight:bold; color:{0};'>{1:N2}</td>", Math.Abs(item.Fark) > 0.001m ? "#dc2626" : "#16a34a", item.Fark));
                sb.AppendLine(string.Format("<td><span class='{0}'>{1}</span></td>", badgeClass, item.DurumMetni));
                sb.AppendLine("</tr>");
            }

            sb.AppendLine("</tbody></table>");
            sb.AppendLine("</div></body></html>");

            File.WriteAllText(dosyaYolu, sb.ToString(), Encoding.UTF8);
            return dosyaYolu;
        }

        #endregion

        #region 8. SQL Sorgularını Üretme (İnceleme / Debug Amaçlı)

        public static void GetModulSql(
            string vegaDb,
            string forzaDb,
            string firma,
            string donem,
            string baslangicTarihi,
            string businessId,
            int modulIndex,
            out string modulAdi,
            out string vegaSql,
            out string forzaSql,
            out string caprazSql)
        {
            string bFilterForza = !string.IsNullOrEmpty(businessId) ? string.Format(" AND BusinessId = '{0}'", businessId) : "";
            string bFilterWhere = !string.IsNullOrEmpty(businessId) ? string.Format(" WHERE BusinessId = '{0}'", businessId) : "";

            switch (modulIndex)
            {
                case 0:
                    modulAdi = "Cari Bakiyeleri";
                    vegaSql = string.Format(@"-- VEGA (ARCTOS) CARİ BAKİYELERİ SORGUSU
SELECT 
    RTRIM(LTRIM(CAR.FIRMAKODU)) AS Kod,
    ISNULL(CAR.FIRMAADI, '') AS Tanim,
    ISNULL(HR.PARABIRIMI, 'TL') AS ParaBirimi,
    CAST(SUM(HR.BORC / CASE WHEN ISNULL(HR.KUR, 0) = 0 THEN 1.0 ELSE HR.KUR END) AS decimal(18,2)) AS ToplamBorc,
    CAST(SUM(HR.ALACAK / CASE WHEN ISNULL(HR.KUR, 0) = 0 THEN 1.0 ELSE HR.KUR END) AS decimal(18,2)) AS ToplamAlacak,
    CAST(SUM((HR.BORC - HR.ALACAK) / CASE WHEN ISNULL(HR.KUR, 0) = 0 THEN 1.0 ELSE HR.KUR END) AS decimal(18,2)) AS VegaBakiye
FROM [{0}]..[{1}{2}TBLCARIHAREKETLERI] AS HR WITH (NOLOCK)
LEFT JOIN [{0}]..[{1}TBLCARI] AS CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
WHERE HR.TARIH >= '{3}'
GROUP BY CAR.FIRMAKODU, CAR.FIRMAADI, HR.PARABIRIMI
HAVING SUM(HR.BORC - HR.ALACAK) <> 0
ORDER BY Kod;", vegaDb, firma, donem, baslangicTarihi);

                    forzaSql = string.Format(@"-- FORZA CARİ BAKİYELERİ SORGUSU (DOVIZBAKIYE ve CurrencyUnitName İLE)
SELECT 
    RTRIM(LTRIM(CustomerNumber)) AS Kod,
    ISNULL(CurrencyUnitName, 'TL') AS ParaBirimi,
    ISNULL(CustomerName, '') AS Tanim,
    CAST(ISNULL(DOVIZBAKIYE, 0) AS decimal(18,2)) AS ForzaBakiye
FROM [{0}]..[TemplateCustomerBalanceSummeriesView] WITH (NOLOCK)
WHERE CustomerNumber IS NOT NULL AND CustomerNumber <> ''{1}
ORDER BY CustomerNumber;", forzaDb, bFilterForza);

                    caprazSql = string.Format(@"-- VEGA VE FORZA'YI CARİ KODU + PARA BİRİMİNE GÖRE EŞLEŞTİREN ÇAPRAZ SORGUSU (SSMS İÇİN)
WITH Vega AS (
    SELECT 
        RTRIM(LTRIM(CAR.FIRMAKODU)) AS Kod,
        ISNULL(CAR.FIRMAADI, '') AS Tanim,
        ISNULL(HR.PARABIRIMI, 'TL') AS ParaBirimi,
        CAST(SUM((HR.BORC - HR.ALACAK) / CASE WHEN ISNULL(HR.KUR, 0) = 0 THEN 1.0 ELSE HR.KUR END) AS decimal(18,2)) AS VegaBakiye
    FROM [{0}]..[{1}{2}TBLCARIHAREKETLERI] AS HR WITH (NOLOCK)
    LEFT JOIN [{0}]..[{1}TBLCARI] AS CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
    WHERE HR.TARIH >= '{3}'
    GROUP BY CAR.FIRMAKODU, CAR.FIRMAADI, HR.PARABIRIMI
    HAVING SUM(HR.BORC - HR.ALACAK) <> 0
),
Forza AS (
    SELECT 
        RTRIM(LTRIM(CustomerNumber)) AS Kod,
        ISNULL(CurrencyUnitName, 'TL') AS ParaBirimi,
        ISNULL(CustomerName, '') AS Tanim,
        CAST(ISNULL(DOVIZBAKIYE, 0) AS decimal(18,2)) AS ForzaBakiye
    FROM [{4}]..[TemplateCustomerBalanceSummeriesView] WITH (NOLOCK)
    WHERE CustomerNumber IS NOT NULL AND CustomerNumber <> ''{5}
)
SELECT 
    COALESCE(V.Kod, F.Kod) AS [Cari Kodu],
    COALESCE(V.Tanim, F.Tanim) AS [Cari Ünvanı],
    COALESCE(V.ParaBirimi, F.ParaBirimi) AS [Para Birimi],
    ISNULL(V.VegaBakiye, 0) AS [Vega Bakiye],
    ISNULL(F.ForzaBakiye, 0) AS [Forza Bakiye],
    CAST(ISNULL(V.VegaBakiye, 0) - ISNULL(F.ForzaBakiye, 0) AS decimal(18,2)) AS [Fark Tutarı],
    CASE 
        WHEN V.Kod IS NULL THEN '⚪ Sadece Forza''da Var'
        WHEN F.Kod IS NULL THEN '⚠️ Forza''da Yok'
        WHEN ABS(ISNULL(V.VegaBakiye, 0) - ISNULL(F.ForzaBakiye, 0)) < 0.01 THEN '✔ Uyuşuyor'
        ELSE '❌ Fark Var'
    END AS [Durum]
FROM Vega V
FULL OUTER JOIN Forza F ON V.Kod = F.Kod AND (V.ParaBirimi = F.ParaBirimi OR (V.ParaBirimi IN ('TL','TRY') AND F.ParaBirimi IN ('TL','TRY')))
ORDER BY ABS(ISNULL(V.VegaBakiye, 0) - ISNULL(F.ForzaBakiye, 0)) DESC;",
                        vegaDb, firma, donem, baslangicTarihi, forzaDb, bFilterForza);
                    break;

                case 1:
                    modulAdi = "Stok Envanter / Miktarları";
                    vegaSql = string.Format(@"-- VEGA STOK ENVANTERİ SORGUSU
SELECT 
    RTRIM(LTRIM(STK.STOKKODU)) AS Kod,
    ISNULL(STK.MALINCINSI, '') AS Tanim,
    CAST(SUM(HR.ENVANTER) AS decimal(18,2)) AS VegaMiktar
FROM [{0}]..[{1}TBLSTOKLAR] STK WITH (NOLOCK)
INNER JOIN [{0}]..[{1}{2}TBLDEPOENVANTER] HR WITH (NOLOCK) ON HR.STOKNO = STK.IND
WHERE STK.STOKKODU IS NOT NULL AND STK.STOKKODU <> ''
GROUP BY STK.STOKKODU, STK.MALINCINSI
HAVING SUM(HR.ENVANTER) <> 0
ORDER BY Kod;", vegaDb, firma, donem);

                    forzaSql = string.Format(@"-- FORZA STOK ENVANTERİ SORGUSU
SELECT 
    RTRIM(LTRIM(P.Code)) AS Kod,
    ISNULL(P.Name, '') AS Tanim,
    CAST(ISNULL(SUM(CASE WHEN INV.IsInput = 1 THEN INV.InventoryQuantity ELSE -INV.InventoryQuantity END), 0) AS decimal(18,2)) AS ForzaMiktar
FROM [{0}]..[Products] P WITH (NOLOCK)
LEFT JOIN [{0}]..[Inventories] INV WITH (NOLOCK) ON INV.ProductId = P.Id
LEFT JOIN [{0}]..[Documents] D WITH (NOLOCK) ON D.Id = INV.DocumentId
WHERE P.Code IS NOT NULL AND P.Code <> ''{1}
GROUP BY P.Code, P.Name
ORDER BY Kod;", forzaDb, !string.IsNullOrEmpty(businessId) ? string.Format(" AND D.BusinessId = '{0}'", businessId) : "");

                    caprazSql = string.Format(@"-- VEGA VE FORZA STOK ENVANTER KARŞILAŞTIRMA SORGUSU
WITH Vega AS (
    SELECT 
        RTRIM(LTRIM(STK.STOKKODU)) AS Kod,
        ISNULL(STK.MALINCINSI, '') AS Tanim,
        CAST(SUM(HR.ENVANTER) AS decimal(18,2)) AS VegaMiktar
    FROM [{0}]..[{1}TBLSTOKLAR] STK WITH (NOLOCK)
    INNER JOIN [{0}]..[{1}{2}TBLDEPOENVANTER] HR WITH (NOLOCK) ON HR.STOKNO = STK.IND
    WHERE STK.STOKKODU IS NOT NULL AND STK.STOKKODU <> ''
    GROUP BY STK.STOKKODU, STK.MALINCINSI
    HAVING SUM(HR.ENVANTER) <> 0
),
Forza AS (
    SELECT 
        RTRIM(LTRIM(P.Code)) AS Kod,
        ISNULL(P.Name, '') AS Tanim,
        CAST(ISNULL(SUM(CASE WHEN INV.IsInput = 1 THEN INV.InventoryQuantity ELSE -INV.InventoryQuantity END), 0) AS decimal(18,2)) AS ForzaMiktar
    FROM [{3}]..[Products] P WITH (NOLOCK)
    LEFT JOIN [{3}]..[Inventories] INV WITH (NOLOCK) ON INV.ProductId = P.Id
    LEFT JOIN [{3}]..[Documents] D WITH (NOLOCK) ON D.Id = INV.DocumentId
    WHERE P.Code IS NOT NULL AND P.Code <> ''{4}
    GROUP BY P.Code, P.Name
)
SELECT 
    COALESCE(V.Kod, F.Kod) AS [Stok Kodu],
    COALESCE(V.Tanim, F.Tanim) AS [Stok Adı],
    ISNULL(V.VegaMiktar, 0) AS [Vega Miktar],
    ISNULL(F.ForzaMiktar, 0) AS [Forza Miktar],
    CAST(ISNULL(V.VegaMiktar, 0) - ISNULL(F.ForzaMiktar, 0) AS decimal(18,2)) AS [Fark],
    CASE 
        WHEN V.Kod IS NULL THEN '⚪ Sadece Forza''da Var'
        WHEN F.Kod IS NULL THEN '⚠️ Forza''da Yok'
        WHEN ABS(ISNULL(V.VegaMiktar, 0) - ISNULL(F.ForzaMiktar, 0)) < 0.01 THEN '✔ Uyuşuyor'
        ELSE '❌ Fark Var'
    END AS [Durum]
FROM Vega V
FULL OUTER JOIN Forza F ON V.Kod = F.Kod
ORDER BY ABS(ISNULL(V.VegaMiktar, 0) - ISNULL(F.ForzaMiktar, 0)) DESC;",
                        vegaDb, firma, donem, forzaDb, !string.IsNullOrEmpty(businessId) ? string.Format(" AND D.BusinessId = '{0}'", businessId) : "");
                    break;

                case 2:
                    modulAdi = "Banka Bakiyeleri";
                    string dateClauseVegaBanka = !string.IsNullOrEmpty(baslangicTarihi) ? string.Format(" WHERE HR.TARIH >= '{0}'", baslangicTarihi) : "";
                    string dateClauseForzaBanka = !string.IsNullOrEmpty(baslangicTarihi) ? string.Format(" AND p.Date >= '{0}'", baslangicTarihi) : "";
                    string bFilterForzaBanka = !string.IsNullOrEmpty(businessId) ? string.Format(" AND (p.BusinessId = '{0}' OR b.Id = '{0}')", businessId) : "";

                    vegaSql = string.Format(@"-- VEGA (ARCTOS) BANKA BAKİYELERİ SORGUSU (TBLBANKAHAREKETLERI)
SELECT 
    RTRIM(LTRIM(CAR.KOD)) AS Kod,
    ISNULL(CAR.ADI, '') AS Tanim,
    ISNULL(HR.PARABIRIMI, 'TL') AS ParaBirimi,
    CAST(SUM((HR.BORC - HR.ALACAK) / CASE WHEN ISNULL(HR.KUR, 0) = 0 THEN 1.0 ELSE HR.KUR END) AS decimal(18,2)) AS VegaBakiye
FROM [{0}]..[{1}{2}TBLBANKAHAREKETLERI] HR WITH (NOLOCK)
LEFT JOIN [{0}]..[{1}TBLBANKALAR] CAR WITH (NOLOCK) ON CAR.IND = HR.BANKANO
{3}
GROUP BY CAR.KOD, CAR.ADI, HR.PARABIRIMI
HAVING SUM(HR.BORC - HR.ALACAK) <> 0
ORDER BY Kod;", vegaDb, firma, donem, dateClauseVegaBanka);

                    forzaSql = string.Format(@"-- FORZA BANKA TOPLAMI VE BAKİYELERİ SORGUSU
;WITH hesap AS
(
    SELECT
        CAST(
            ISNULL(
                (
                    SELECT MAX(t.Date)
                    FROM [{0}]..[Transactions] t WITH (NOLOCK)
                    WHERE t.Status = 1 AND t.PaymentDetailId = pd.Id
                ),
                p.Date
            ) AS DATE
        ) AS Tarih,
        bank.Name AS BankaAdi,
        bb.Name AS BankaSube,
        ba.BankAccountName AS BankaHesapAdi,
        ba.AccountNumber AS BankaHesapNo,
        ba.Iban AS BankaIban,
        ba.Id AS BankAccountId,
        b.Id AS BusinessesId,
        b.Name AS FirmaAdi,
        ISNULL(cu.Name, 'TL') AS ParaBirimi,
        ISNULL(CASE WHEN dot.IsInput = 1 THEN pd.CurrencyUnitAmount END, 0) AS Payee,
        ISNULL(CASE WHEN dot.IsInput = 0 THEN pd.CurrencyUnitAmount END, 0) AS Dept
    FROM [{0}]..[PaymentDetails] pd WITH (NOLOCK)
    LEFT JOIN [{0}]..[Payments] p WITH (NOLOCK) ON p.Id = pd.PaymentId AND p.Status = 1
    LEFT JOIN [{0}]..[DocumentTypes] dot WITH (NOLOCK) ON dot.Id = p.DocumentTypeId AND dot.Status = 1
    LEFT JOIN [{0}]..[Customers] cr WITH (NOLOCK) ON cr.Id = pd.CustomerId
    LEFT JOIN [{0}]..[BankAccounts] ba WITH (NOLOCK) ON ba.Id = pd.BankAccountId
    LEFT JOIN [{0}]..[BankBranches] bb WITH (NOLOCK) ON bb.Id = ba.BankBranchId
    LEFT JOIN [{0}]..[Banks] bank WITH (NOLOCK) ON bank.Id = bb.BankId
    LEFT JOIN [{0}]..[Businesses] b WITH (NOLOCK) ON b.Id = p.BusinessId
    LEFT JOIN [{0}]..[Branches] br WITH (NOLOCK) ON br.Id = p.BranchId
    LEFT JOIN [{0}]..[Cashiers] cs WITH (NOLOCK) ON cs.Id = pd.CashierId
    LEFT JOIN [{0}]..[Users] us WITH (NOLOCK) ON us.Id = p.UserId
    LEFT JOIN [{0}]..[DocumentKinds] dk WITH (NOLOCK) ON dk.Id = p.DocumentKindId
    LEFT JOIN [{0}]..[CurrencyUnits] cu WITH (NOLOCK) ON cu.Id = pd.CurrencyUnitId
    WHERE pd.PaymentType IN (5,6,7,8,25)
      AND ISNULL(pd.BankAccountId, '00000000-0000-0000-0000-000000000000') <> '00000000-0000-0000-0000-000000000000'
      AND ISNULL(ba.CustomerId, '00000000-0000-0000-0000-000000000000') = '00000000-0000-0000-0000-000000000000'
      {1}
      {2}
)
SELECT 
    RTRIM(LTRIM(BankaHesapAdi)) AS Kod,
    ISNULL(BankaAdi + CASE WHEN LEN(ISNULL(BankaHesapNo, '')) > 0 THEN ' (' + BankaHesapNo + ')' ELSE '' END, BankaHesapAdi) AS Tanim,
    ISNULL(ParaBirimi, 'TL') AS ParaBirimi,
    ISNULL(BankaIban, '') AS Iban,
    CAST(SUM(Payee - Dept) AS decimal(18,2)) AS ForzaBakiye
FROM hesap
WHERE BankaHesapAdi IS NOT NULL AND BankaHesapAdi <> ''
GROUP BY BankaHesapAdi, BankaAdi, BankaHesapNo, BankaIban, ParaBirimi
ORDER BY Kod;", forzaDb, dateClauseForzaBanka, bFilterForzaBanka);

                    caprazSql = string.Format(@"-- VEGA VE FORZA'YI BANKA KODU + PARA BİRİMİNE GÖRE EŞLEŞTİREN ÇAPRAZ SORGUSU (SSMS İÇİN)
WITH Vega AS (
    SELECT 
        RTRIM(LTRIM(CAR.KOD)) AS Kod,
        ISNULL(CAR.ADI, '') AS Tanim,
        ISNULL(HR.PARABIRIMI, 'TL') AS ParaBirimi,
        CAST(SUM((HR.BORC - HR.ALACAK) / CASE WHEN ISNULL(HR.KUR, 0) = 0 THEN 1.0 ELSE HR.KUR END) AS decimal(18,2)) AS VegaBakiye
    FROM [{0}]..[{1}{2}TBLBANKAHAREKETLERI] HR WITH (NOLOCK)
    LEFT JOIN [{0}]..[{1}TBLBANKALAR] CAR WITH (NOLOCK) ON CAR.IND = HR.BANKANO
    {3}
    GROUP BY CAR.KOD, CAR.ADI, HR.PARABIRIMI
    HAVING SUM(HR.BORC - HR.ALACAK) <> 0
),
ForzaHesap AS (
    SELECT 
        ba.BankAccountName AS BankaHesapAdi,
        bank.Name AS BankaAdi,
        ba.AccountNumber AS BankaHesapNo,
        ba.Iban AS BankaIban,
        ISNULL(cu.Name, 'TL') AS ParaBirimi,
        ISNULL(CASE WHEN dot.IsInput = 1 THEN pd.CurrencyUnitAmount END, 0) AS Payee,
        ISNULL(CASE WHEN dot.IsInput = 0 THEN pd.CurrencyUnitAmount END, 0) AS Dept
    FROM [{4}]..[PaymentDetails] pd WITH (NOLOCK)
    LEFT JOIN [{4}]..[Payments] p WITH (NOLOCK) ON p.Id = pd.PaymentId AND p.Status = 1
    LEFT JOIN [{4}]..[DocumentTypes] dot WITH (NOLOCK) ON dot.Id = p.DocumentTypeId AND dot.Status = 1
    LEFT JOIN [{4}]..[BankAccounts] ba WITH (NOLOCK) ON ba.Id = pd.BankAccountId
    LEFT JOIN [{4}]..[BankBranches] bb WITH (NOLOCK) ON bb.Id = ba.BankBranchId
    LEFT JOIN [{4}]..[Banks] bank WITH (NOLOCK) ON bank.Id = bb.BankId
    LEFT JOIN [{4}]..[Businesses] b WITH (NOLOCK) ON b.Id = p.BusinessId
    LEFT JOIN [{4}]..[CurrencyUnits] cu WITH (NOLOCK) ON cu.Id = pd.CurrencyUnitId
    WHERE pd.PaymentType IN (5,6,7,8,25)
      AND ISNULL(pd.BankAccountId, '00000000-0000-0000-0000-000000000000') <> '00000000-0000-0000-0000-000000000000'
      AND ISNULL(ba.CustomerId, '00000000-0000-0000-0000-000000000000') = '00000000-0000-0000-0000-000000000000'
      {5}
      {6}
),
Forza AS (
    SELECT 
        RTRIM(LTRIM(BankaHesapAdi)) AS Kod,
        ISNULL(BankaAdi + CASE WHEN LEN(ISNULL(BankaHesapNo, '')) > 0 THEN ' (' + BankaHesapNo + ')' ELSE '' END, BankaHesapAdi) AS Tanim,
        ISNULL(ParaBirimi, 'TL') AS ParaBirimi,
        ISNULL(BankaIban, '') AS Iban,
        CAST(SUM(Payee - Dept) AS decimal(18,2)) AS ForzaBakiye
    FROM ForzaHesap
    WHERE BankaHesapAdi IS NOT NULL AND BankaHesapAdi <> ''
    GROUP BY BankaHesapAdi, BankaAdi, BankaHesapNo, BankaIban, ParaBirimi
)
SELECT 
    COALESCE(V.Kod, F.Kod) AS [Banka Kodu],
    COALESCE(V.Tanim, F.Tanim) AS [Banka Tanımı],
    COALESCE(V.ParaBirimi, F.ParaBirimi) AS [Para Birimi],
    ISNULL(V.VegaBakiye, 0) AS [Vega Bakiye],
    ISNULL(F.ForzaBakiye, 0) AS [Forza Bakiye],
    CAST(ISNULL(V.VegaBakiye, 0) - ISNULL(F.ForzaBakiye, 0) AS decimal(18,2)) AS [Fark Tutarı],
    CASE 
        WHEN V.Kod IS NULL THEN '⚪ Sadece Forza''da Var'
        WHEN F.Kod IS NULL THEN '⚠️ Forza''da Yok'
        WHEN ABS(ISNULL(V.VegaBakiye, 0) - ISNULL(F.ForzaBakiye, 0)) < 0.01 THEN '✔ Uyuşuyor'
        ELSE '❌ Fark Var'
    END AS [Durum]
FROM Vega V
FULL OUTER JOIN Forza F ON V.Kod = F.Kod AND (V.ParaBirimi = F.ParaBirimi OR (V.ParaBirimi IN ('TL','TRY') AND F.ParaBirimi IN ('TL','TRY')))
ORDER BY ABS(ISNULL(V.VegaBakiye, 0) - ISNULL(F.ForzaBakiye, 0)) DESC;",
                        vegaDb, firma, donem, dateClauseVegaBanka, forzaDb, dateClauseForzaBanka, bFilterForzaBanka);
                    break;

                case 3:
                    modulAdi = "Kasa Bakiyeleri";
                    vegaSql = string.Format(@"-- VEGA KASA BAKİYELERİ SORGUSU
SELECT 
    ISNULL(RTRIM(LTRIM(KASAADI)), 'MERKEZ') AS Kod,
    ISNULL(KASAADI, 'MERKEZ KASA') AS Tanim,
    CAST(SUM(ISNULL(GELIR, 0) - ISNULL(GIDER, 0)) AS decimal(18,2)) AS VegaBakiye
FROM [{0}]..[{1}{2}TBLKASA] WITH (NOLOCK)
GROUP BY KASAADI
ORDER BY Kod;", vegaDb, firma, donem);

                    forzaSql = string.Format(@"-- FORZA KASA BAKİYELERİ SORGUSU
SELECT 
    RTRIM(LTRIM(KasaAdi)) AS Kod,
    ISNULL(KasaAdi, 'KASA') AS Tanim,
    CAST(ISNULL(SUM(Bakiye), 0) AS decimal(18,2)) AS ForzaBakiye
FROM [{0}]..[TemplateCashierSummeriesView] WITH (NOLOCK)
WHERE KasaAdi IS NOT NULL AND KasaAdi <> ''{1}
GROUP BY KasaAdi
ORDER BY Kod;", forzaDb, bFilterForza);

                    caprazSql = "";
                    break;

                case 4:
                default:
                    modulAdi = "Belgeler (Faturalar & İrsaliyeler)";
                    vegaSql = string.Format(@"-- VEGA BELGELER SORGUSU
SELECT 
    'Satış Faturası' AS EvrakTuru,
    RTRIM(LTRIM(ISNULL(HR.BELGENO, ''))) AS EvrakNo,
    CONVERT(nvarchar(10), HR.TARIH, 104) AS Tarih,
    ISNULL(CAR.FIRMAKODU, '') AS CariKodu,
    ISNULL(CAR.FIRMAADI, '') AS CariAdi,
    CAST(HR.TUTAR AS decimal(18,2)) AS Tutar
FROM [{0}]..[{1}{2}TBLSATFATBASLIK] HR WITH (NOLOCK)
LEFT JOIN [{0}]..[{1}TBLCARI] CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
WHERE HR.IPTAL = 0 AND HR.TARIH >= '{3}' AND ISNULL(HR.BELGETIPI, 0) NOT IN (151)

UNION ALL

SELECT 
    'Alış Faturası' AS EvrakTuru,
    RTRIM(LTRIM(ISNULL(HR.BELGENO, ''))) AS EvrakNo,
    CONVERT(nvarchar(10), HR.TARIH, 104) AS Tarih,
    ISNULL(CAR.FIRMAKODU, '') AS CariKodu,
    ISNULL(CAR.FIRMAADI, '') AS CariAdi,
    CAST(HR.TUTAR AS decimal(18,2)) AS Tutar
FROM [{0}]..[{1}{2}TBLALFATBASLIK] HR WITH (NOLOCK)
LEFT JOIN [{0}]..[{1}TBLCARI] CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
WHERE HR.IPTAL = 0 AND HR.TARIH >= '{3}'

UNION ALL

SELECT 
    'Satış İrsaliye' AS EvrakTuru,
    RTRIM(LTRIM(ISNULL(HR.BELGENO, ''))) AS EvrakNo,
    CONVERT(nvarchar(10), HR.TARIH, 104) AS Tarih,
    ISNULL(CAR.FIRMAKODU, '') AS CariKodu,
    ISNULL(CAR.FIRMAADI, '') AS CariAdi,
    CAST(HR.TUTAR AS decimal(18,2)) AS Tutar
FROM [{0}]..[{1}{2}TBLSATIRSBASLIK] HR WITH (NOLOCK)
LEFT JOIN [{0}]..[{1}TBLCARI] CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
WHERE HR.IPTAL = 0 AND HR.TARIH >= '{3}' AND ISNULL(HR.BELGETIPI, 0) NOT IN (151) AND ISNULL(HR.CONVERTED, 0) = 0

UNION ALL

SELECT 
    'Alış İrsaliye' AS EvrakTuru,
    RTRIM(LTRIM(ISNULL(HR.BELGENO, ''))) AS EvrakNo,
    CONVERT(nvarchar(10), HR.TARIH, 104) AS Tarih,
    ISNULL(CAR.FIRMAKODU, '') AS CariKodu,
    ISNULL(CAR.FIRMAADI, '') AS CariAdi,
    CAST(HR.TUTAR AS decimal(18,2)) AS Tutar
FROM [{0}]..[{1}{2}TBLALIRSBASLIK] HR WITH (NOLOCK)
LEFT JOIN [{0}]..[{1}TBLCARI] CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
WHERE HR.IPTAL = 0 AND HR.TARIH >= '{3}' AND ISNULL(HR.BELGETIPI, 0) NOT IN (151) AND ISNULL(HR.CONVERTED, 0) = 0
ORDER BY Tarih DESC, EvrakNo;", vegaDb, firma, donem, baslangicTarihi);

                    forzaSql = string.Format(@"-- FORZA BELGELER (DOCUMENTS) SORGUSU
SELECT 
    D.DocumentNumber AS EvrakNo,
    CONVERT(nvarchar(10), D.DocumentDate, 104) AS Tarih,
    ISNULL(C.CustomerNumber, '') AS CariKodu,
    ISNULL(C.CustomerName, '') AS CariAdi,
    CAST(D.TotalAmount AS decimal(18,2)) AS Tutar
FROM [{0}]..[Documents] D WITH (NOLOCK)
LEFT JOIN [{0}]..[Customers] C WITH (NOLOCK) ON C.Id = D.CustomerId
WHERE D.Status = 1{1}
ORDER BY D.DocumentDate DESC, D.DocumentNumber;", forzaDb, !string.IsNullOrEmpty(businessId) ? string.Format(" AND D.BusinessId = '{0}'", businessId) : "");

                    caprazSql = "";
                    break;
            }
        }

        #endregion
    }
}
