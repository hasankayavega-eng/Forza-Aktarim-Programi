using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Newtonsoft.Json.Linq;
using TrendyolProduct;
using TrendyolProduct.Models;
using VeriVegaBaglanti;

namespace ForzaServis
{
    public static class ForzaApiMutabakat
    {
        private static string Str(JToken t, string prop)
        {
            if (t == null || t.Type != JTokenType.Object) return "";
            JToken v = t[prop];
            if (v == null || v.Type == JTokenType.Null) return "";
            return v.ToString().Trim();
        }

        private static decimal Dec(JToken t, params string[] props)
        {
            if (t == null || t.Type != JTokenType.Object) return 0m;
            foreach (string p in props)
            {
                JToken v = t[p];
                if (v == null || v.Type == JTokenType.Null) continue;
                decimal d;
                if (decimal.TryParse(v.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out d))
                    return d;
            }
            return 0m;
        }

        private static JArray ExtractArray(string json, params string[] keys)
        {
            if (string.IsNullOrWhiteSpace(json)) return new JArray();
            try
            {
                JToken root = JToken.Parse(json);
                if (root is JArray) return (JArray)root;
                JObject obj = root as JObject;
                if (obj == null) return new JArray();
                if (obj["data"] is JArray) return (JArray)obj["data"];
                JObject dataObj = obj["data"] as JObject;
                foreach (string k in keys)
                {
                    if (obj[k] is JArray) return (JArray)obj[k];
                    if (dataObj != null && dataObj[k] is JArray) return (JArray)dataObj[k];
                }
            }
            catch { }
            return new JArray();
        }

        public static string ApiBusinessIdBul(ForzaApiClient api, string firmaAdiVeyaKod)
        {
            if (api == null || string.IsNullOrWhiteSpace(firmaAdiVeyaKod)) return "";
            try
            {
                ForzaApiResponse resp = api.Get("/api/Businesses/getlist");
                if (!resp.Success) return "";
                string aranan = firmaAdiVeyaKod.Trim();
                foreach (JToken b in ExtractArray(resp.ResponseBody, "businesses", "items"))
                {
                    string code = Str(b, "code");
                    string name = Str(b, "name");
                    if (string.Equals(code, aranan, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(name, aranan, StringComparison.OrdinalIgnoreCase))
                    {
                        return Str(b, "id");
                    }
                }
            }
            catch { }
            return "";
        }

        public static List<MutabakatSatirModel> CariBakiyeKontroluApi(ForzaApiClient api, string vegaDb, string firma, string donem, string baslangicTarihi, string businessId)
        {
            var sonuclar = new List<MutabakatSatirModel>();
            try
            {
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

                var forzaMap = new Dictionary<string, Tuple<string, decimal>>(StringComparer.OrdinalIgnoreCase);
                for (int page = 1; page <= 500; page++)
                {
                    string url = "/api/Customers/getlist?pageNumber=" + page + "&viewCount=1000&filterParameters=[]&orderParameters=[]&search=";
                    ForzaApiResponse resp = api.Get(url);
                    if (!resp.Success) break;
                    JArray arr = ExtractArray(resp.ResponseBody, "customers", "items");
                    if (arr.Count == 0) break;
                    foreach (JToken c in arr)
                    {
                        string kod = Str(c, "customerNumber");
                        if (string.IsNullOrEmpty(kod)) kod = Str(c, "code");
                        if (string.IsNullOrEmpty(kod)) continue;
                        string ad = Str(c, "name");
                        decimal bakiye = Dec(c, "balance", "tryBalance", "currentBalance", "netBalance");
                        forzaMap[kod] = new Tuple<string, decimal>(ad, Math.Round(bakiye, 2));
                    }
                    if (arr.Count < 1000) break;
                }

                if (dtVega != null)
                {
                    foreach (DataRow row in dtVega.Rows)
                    {
                        string kod = Convert.ToString(row["Kod"] ?? "").Trim();
                        if (string.IsNullOrEmpty(kod)) continue;
                        string tanim = Convert.ToString(row["Tanim"] ?? "");
                        string pb = Convert.ToString(row["ParaBirimi"] ?? "TL");
                        decimal vegaVal = row["VegaBakiye"] != DBNull.Value ? Convert.ToDecimal(row["VegaBakiye"]) : 0m;

                        Tuple<string, decimal> fVal = null;
                        bool varMi = forzaMap.TryGetValue(kod, out fVal);
                        decimal forzaVal = varMi ? fVal.Item2 : 0m;
                        decimal fark = vegaVal - forzaVal;

                        MutabakatDurumu durum = !varMi ? MutabakatDurumu.ForzadaYok
                            : (Math.Abs(fark) < 0.01m ? MutabakatDurumu.Esit : MutabakatDurumu.FarkVar);
                        string durumMetni = !varMi ? "⚠️ Forza API'de Yok"
                            : (Math.Abs(fark) < 0.01m ? "✔ Uyuşuyor (API)" : string.Format("❌ Fark Var ({0:N2} {1})", fark, pb));

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Cari (API)",
                            Kod = kod,
                            Tanim = tanim,
                            EkBilgi = pb,
                            VegaDeger = vegaVal,
                            ForzaDeger = forzaVal,
                            Fark = fark,
                            Durum = durum,
                            DurumMetni = durumMetni
                        });
                    }
                }
            }
            catch { }
            return sonuclar;
        }

        public static List<MutabakatSatirModel> StokMiktarKontroluApi(ForzaApiClient api, string vegaDb, string firma, string donem, string baslangicTarihi, string businessId)
        {
            var sonuclar = new List<MutabakatSatirModel>();
            try
            {
                string vegaSql = string.Format(@"
                    SELECT 
                        RTRIM(LTRIM(ST.STOKKODU)) AS Kod,
                        ISNULL(ST.MALINCINSI, '') AS Tanim,
                        CAST(SUM(ISNULL(HR.GIREN, 0) - ISNULL(HR.CIKAN, 0)) AS decimal(18,2)) AS VegaMiktar
                    FROM [{0}]..[{1}{2}TBLSTOKHAREKETLERI] HR WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{1}TBLSTOKLAR] ST WITH (NOLOCK) ON ST.IND = HR.STOKNO
                    WHERE HR.TARIH >= '{3}' AND ST.STOKKODU IS NOT NULL AND ST.STOKKODU <> ''
                    GROUP BY ST.STOKKODU, ST.MALINCINSI
                    HAVING SUM(ISNULL(HR.GIREN, 0) - ISNULL(HR.CIKAN, 0)) <> 0", vegaDb, firma, donem, baslangicTarihi);

                DataTable dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSql);

                var forzaMap = new Dictionary<string, Tuple<string, decimal>>(StringComparer.OrdinalIgnoreCase);
                for (int page = 1; page <= 500; page++)
                {
                    string url = "/api/Products/getlist?pageNumber=" + page + "&viewCount=1000&filterParameters=[]&orderParameters=[]&search=";
                    ForzaApiResponse resp = api.Get(url);
                    if (!resp.Success) break;
                    JArray arr = ExtractArray(resp.ResponseBody, "products", "items");
                    if (arr.Count == 0) break;
                    foreach (JToken p in arr)
                    {
                        string kod = Str(p, "code");
                        if (string.IsNullOrEmpty(kod)) continue;
                        string ad = Str(p, "name");
                        decimal miktar = Dec(p, "stockAmount", "remainingQuantity", "quantity", "amount", "balance");
                        forzaMap[kod] = new Tuple<string, decimal>(ad, Math.Round(miktar, 2));
                    }
                    if (arr.Count < 1000) break;
                }

                if (dtVega != null)
                {
                    foreach (DataRow row in dtVega.Rows)
                    {
                        string kod = Convert.ToString(row["Kod"] ?? "").Trim();
                        if (string.IsNullOrEmpty(kod)) continue;
                        string tanim = Convert.ToString(row["Tanim"] ?? "");
                        decimal vegaVal = row["VegaMiktar"] != DBNull.Value ? Convert.ToDecimal(row["VegaMiktar"]) : 0m;

                        Tuple<string, decimal> fVal = null;
                        bool varMi = forzaMap.TryGetValue(kod, out fVal);
                        decimal forzaVal = varMi ? fVal.Item2 : 0m;
                        decimal fark = vegaVal - forzaVal;

                        MutabakatDurumu durum = !varMi ? MutabakatDurumu.ForzadaYok
                            : (Math.Abs(fark) <= 0.001m ? MutabakatDurumu.Esit : MutabakatDurumu.FarkVar);
                        string durumMetni = !varMi ? "⚠️ Forza API'de Yok"
                            : (Math.Abs(fark) <= 0.001m ? "✔ Uyuşuyor (API)" : string.Format("❌ Fark Var ({0:N2})", fark));

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Stok (API)",
                            Kod = kod,
                            Tanim = tanim,
                            EkBilgi = "Genel",
                            VegaDeger = vegaVal,
                            ForzaDeger = forzaVal,
                            Fark = fark,
                            Durum = durum,
                            DurumMetni = durumMetni
                        });
                    }
                }
            }
            catch { }
            return sonuclar;
        }

        public static List<MutabakatSatirModel> BankaBakiyeKontroluApi(ForzaApiClient api, string vegaDb, string firma, string donem, string baslangicTarihi, string businessId)
        {
            var sonuclar = new List<MutabakatSatirModel>();
            try
            {
                string vegaSql = string.Format(@"
                    SELECT 
                        RTRIM(LTRIM(CAR.KOD)) AS Kod,
                        ISNULL(CAR.ADI, '') AS Tanim,
                        ISNULL(HR.PARABIRIMI, 'TL') AS ParaBirimi,
                        CAST(SUM((HR.BORC - HR.ALACAK) / CASE WHEN ISNULL(HR.KUR, 0) = 0 THEN 1.0 ELSE HR.KUR END) AS decimal(18,2)) AS VegaBakiye
                    FROM [{0}]..[{1}{2}TBLBANKAHAREKETLERI] HR WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{1}TBLBANKALAR] CAR WITH (NOLOCK) ON CAR.IND = HR.BANKANO
                    WHERE HR.TARIH >= '{3}'
                    GROUP BY CAR.KOD, CAR.ADI, HR.PARABIRIMI
                    HAVING SUM(HR.BORC - HR.ALACAK) <> 0", vegaDb, firma, donem, baslangicTarihi);

                DataTable dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSql);

                var forzaMap = new Dictionary<string, Tuple<string, decimal>>(StringComparer.OrdinalIgnoreCase);
                ForzaApiResponse resp = api.Get("/api/BankAccounts/getall");
                if (resp.Success)
                {
                    foreach (JToken b in ExtractArray(resp.ResponseBody, "bankAccounts", "items"))
                    {
                        string bBiz = Str(b, "businessId");
                        if (!string.IsNullOrEmpty(businessId) && !string.IsNullOrEmpty(bBiz) &&
                            !string.Equals(bBiz, businessId, StringComparison.OrdinalIgnoreCase)) continue;
                        string ad = Str(b, "bankAccountName");
                        if (string.IsNullOrEmpty(ad)) ad = Str(b, "name");
                        string kod = Str(b, "code");
                        decimal bakiye = Dec(b, "balance", "tryBalance", "amount");
                        if (!string.IsNullOrEmpty(kod)) forzaMap[kod] = new Tuple<string, decimal>(ad, Math.Round(bakiye, 2));
                        if (!string.IsNullOrEmpty(ad)) forzaMap[ad] = new Tuple<string, decimal>(ad, Math.Round(bakiye, 2));
                    }
                }

                if (dtVega != null)
                {
                    foreach (DataRow row in dtVega.Rows)
                    {
                        string kod = Convert.ToString(row["Kod"] ?? "").Trim();
                        string tanim = Convert.ToString(row["Tanim"] ?? "").Trim();
                        string pb = Convert.ToString(row["ParaBirimi"] ?? "TL");
                        decimal vegaVal = row["VegaBakiye"] != DBNull.Value ? Convert.ToDecimal(row["VegaBakiye"]) : 0m;

                        Tuple<string, decimal> fVal = null;
                        bool varMi = (!string.IsNullOrEmpty(kod) && forzaMap.TryGetValue(kod, out fVal)) ||
                                     (!string.IsNullOrEmpty(tanim) && forzaMap.TryGetValue(tanim, out fVal));
                        decimal forzaVal = varMi ? fVal.Item2 : 0m;
                        decimal fark = vegaVal - forzaVal;

                        MutabakatDurumu durum = !varMi ? MutabakatDurumu.ForzadaYok
                            : (Math.Abs(fark) < 0.01m ? MutabakatDurumu.Esit : MutabakatDurumu.FarkVar);
                        string durumMetni = !varMi ? "⚠️ Forza API'de Yok"
                            : (Math.Abs(fark) < 0.01m ? "✔ Uyuşuyor (API)" : string.Format("❌ Fark Var ({0:N2} {1})", fark, pb));

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Banka (API)",
                            Kod = kod,
                            Tanim = tanim,
                            EkBilgi = pb,
                            VegaDeger = vegaVal,
                            ForzaDeger = forzaVal,
                            Fark = fark,
                            Durum = durum,
                            DurumMetni = durumMetni
                        });
                    }
                }
            }
            catch { }
            return sonuclar;
        }

        public static List<MutabakatSatirModel> KasaBakiyeKontroluApi(ForzaApiClient api, string vegaDb, string firma, string donem, string businessId)
        {
            var sonuclar = new List<MutabakatSatirModel>();
            try
            {
                string vegaSql = string.Format(@"
                    SELECT 
                        ISNULL(NULLIF(RTRIM(LTRIM(KASAADI)), ''), 'MERKEZ') AS Kod,
                        ISNULL(PARABIRIMI, 'TL') AS ParaBirimi,
                        CAST(SUM(ISNULL(GELIR, 0) - ISNULL(GIDER, 0)) AS decimal(18,2)) AS VegaBakiye
                    FROM [{0}]..[{1}{2}TBLKASA] WITH (NOLOCK)
                    WHERE ISNULL(ISLEM, 0) > 0
                    GROUP BY ISNULL(NULLIF(RTRIM(LTRIM(KASAADI)), ''), 'MERKEZ'), PARABIRIMI", vegaDb, firma, donem);

                DataTable dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSql);

                var forzaMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                ForzaApiResponse resp = api.Get("/api/Cashiers/getall");
                if (resp.Success)
                {
                    foreach (JToken c in ExtractArray(resp.ResponseBody, "cashiers", "items"))
                    {
                        string ad = Str(c, "name");
                        if (string.IsNullOrEmpty(ad)) continue;
                        forzaMap[ad] = Math.Round(Dec(c, "balance", "tryBalance", "amount"), 2);
                    }
                }

                if (dtVega != null)
                {
                    foreach (DataRow row in dtVega.Rows)
                    {
                        string kod = Convert.ToString(row["Kod"] ?? "MERKEZ").Trim();
                        string pb = Convert.ToString(row["ParaBirimi"] ?? "TL");
                        decimal vegaVal = row["VegaBakiye"] != DBNull.Value ? Convert.ToDecimal(row["VegaBakiye"]) : 0m;

                        decimal forzaVal = 0m;
                        bool varMi = forzaMap.TryGetValue(kod, out forzaVal);
                        decimal fark = vegaVal - forzaVal;

                        MutabakatDurumu durum = !varMi ? MutabakatDurumu.ForzadaYok
                            : (Math.Abs(fark) < 0.01m ? MutabakatDurumu.Esit : MutabakatDurumu.FarkVar);
                        string durumMetni = !varMi ? "⚠️ Forza API'de Yok"
                            : (Math.Abs(fark) < 0.01m ? "✔ Uyuşuyor (API)" : string.Format("❌ Fark Var ({0:N2} {1})", fark, pb));

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = "Kasa (API)",
                            Kod = kod,
                            Tanim = kod,
                            EkBilgi = pb,
                            VegaDeger = vegaVal,
                            ForzaDeger = forzaVal,
                            Fark = fark,
                            Durum = durum,
                            DurumMetni = durumMetni
                        });
                    }
                }
            }
            catch { }
            return sonuclar;
        }

        public static List<MutabakatSatirModel> BelgeBazliKontrolApi(ForzaApiClient api, string vegaDb, string firma, string donem, string baslangicTarihi, string businessId)
        {
            var sonuclar = new List<MutabakatSatirModel>();
            try
            {
                string vegaSql = string.Format(@"
                    SELECT 'Satış Faturası' AS Tip, ISNULL(HR.BELGENO, '') AS EvrakNo, ISNULL(CAR.FIRMAADI, '') AS Cari, CAST(ISNULL(HR.TUTAR, 0) AS decimal(18,2)) AS Tutar
                    FROM [{0}]..[{1}{2}TBLSATFATBASLIK] HR WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{1}TBLCARI] CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
                    WHERE ISNULL(HR.IPTAL, 0) = 0 AND HR.TARIH >= '{3}'
                    UNION ALL
                    SELECT 'Alış Faturası', ISNULL(HR.BELGENO, ''), ISNULL(CAR.FIRMAADI, ''), CAST(ISNULL(HR.TUTAR, 0) AS decimal(18,2))
                    FROM [{0}]..[{1}{2}TBLALFATBASLIK] HR WITH (NOLOCK)
                    LEFT JOIN [{0}]..[{1}TBLCARI] CAR WITH (NOLOCK) ON CAR.IND = HR.FIRMANO
                    WHERE ISNULL(HR.IPTAL, 0) = 0 AND HR.TARIH >= '{3}'", vegaDb, firma, donem, baslangicTarihi);

                DataTable dtVega = SqlIslemleri.VerileriTabloyaDoldur(vegaSql);

                var forzaMap = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
                string flt = "[]";
                if (!string.IsNullOrEmpty(businessId))
                {
                    JObject f = new JObject();
                    JObject cBiz = new JObject();
                    cBiz["ColumnName"] = "businessId"; cBiz["Operator"] = "="; cBiz["Value"] = new JArray(businessId);
                    cBiz["AndOp"] = new JArray(); cBiz["OrOp"] = new JArray();
                    f["AndOp"] = new JArray(cBiz); f["OrOp"] = new JArray();
                    flt = Uri.EscapeDataString(f.ToString(Newtonsoft.Json.Formatting.None));
                }

                for (int page = 1; page <= 500; page++)
                {
                    string url = "/api/Documents/getalldocuments?pageNumber=" + page + "&viewCount=1000&filterParameters=" + flt + "&orderParameters=[]&search=";
                    ForzaApiResponse resp = api.Get(url);
                    if (!resp.Success) break;
                    JArray arr = ExtractArray(resp.ResponseBody, "documents", "items");
                    if (arr.Count == 0) break;
                    foreach (JToken d in arr)
                    {
                        string no = Str(d, "documentNumber");
                        if (string.IsNullOrEmpty(no)) continue;
                        forzaMap[no] = Math.Round(Dec(d, "grandTotal", "totalAmount", "netTotal"), 2);
                    }
                    if (arr.Count < 1000) break;
                }

                if (dtVega != null)
                {
                    foreach (DataRow row in dtVega.Rows)
                    {
                        string no = Convert.ToString(row["EvrakNo"] ?? "").Trim();
                        if (string.IsNullOrEmpty(no)) continue;
                        string tip = Convert.ToString(row["Tip"] ?? "");
                        string cari = Convert.ToString(row["Cari"] ?? "");
                        decimal vegaVal = row["Tutar"] != DBNull.Value ? Convert.ToDecimal(row["Tutar"]) : 0m;

                        decimal forzaVal = 0m;
                        bool varMi = forzaMap.TryGetValue(no, out forzaVal);
                        decimal fark = vegaVal - forzaVal;

                        MutabakatDurumu durum = !varMi ? MutabakatDurumu.ForzadaYok
                            : (Math.Abs(fark) < 0.01m ? MutabakatDurumu.Esit : MutabakatDurumu.FarkVar);
                        string durumMetni = !varMi ? "⚠️ Forza API'de Yok"
                            : (Math.Abs(fark) < 0.01m ? "✔ Uyuşuyor (API)" : string.Format("❌ Fark Var ({0:N2})", fark));

                        sonuclar.Add(new MutabakatSatirModel
                        {
                            Modul = tip + " (API)",
                            Kod = no,
                            Tanim = cari,
                            EkBilgi = tip,
                            VegaDeger = vegaVal,
                            ForzaDeger = forzaVal,
                            Fark = fark,
                            Durum = durum,
                            DurumMetni = durumMetni
                        });
                    }
                }
            }
            catch { }
            return sonuclar;
        }
    }
}
