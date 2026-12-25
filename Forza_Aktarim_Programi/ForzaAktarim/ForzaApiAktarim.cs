using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace TrendyolProduct
{
    /// <summary>Bir aktarim adiminin sayisal sonucu.</summary>
    public class ApiAktarimSonuc
    {
        public int Basarili;
        public int Guncellenen;
        public int Hatali;
        public int Atlanan;
    }

    /// <summary>
    /// Vega / Arctos (A5) verilerini FORA-TEST Postman koleksiyonundaki toplu (createcards / generatecards)
    /// servisleri ile Forza'ya aktarir.
    ///   Cari    : POST /api/customers/createcards   (customer + customerAddresses ...)
    ///   Stok    : POST /api/products/createcards    (product + ProductUnits + Barcodes ...)
    ///   Banka   : POST /api/bankAccounts/add
    ///   Belge   : POST /api/Documents/generatecards (DocumentDetails ile birlikte)
    ///             POST /api/Orders/add + /api/OrderDetails/add (siparisler)
    /// Not: Proje C# 5 ile derlendigi icin yeni dil ozellikleri kullanilmamistir.
    /// </summary>
    internal class ForzaApiAktarim
    {
        const string BosGuid = "00000000-0000-0000-0000-000000000000";
        const int CariPaketBoyutu = 50;
        const int UrunPaketBoyutu = 50;
        const int SorguPaketBoyutu = 100;
        const int UrunSorguPaketBoyutu = 250;
        const int CariSorguPaketBoyutu = 150;
        const int ParalelIsParcacigi = 16;

        readonly object _sozlukKilit = new object();
        readonly ForzaApiClient _api;
        readonly Action<string, int> _log;          // seviye: 0 bilgi, 1 basari, 2 uyari, 3 hata
        readonly Action<string, string> _dosyaLog;  // metin, dosya adi
        readonly Action<int, int> _ilerleme;        // islenen, toplam
        readonly string _isletmeKodu;

        // ---- onbellekler ----
        string _isletmeId;
        string _kullaniciId;
        string _trYoId;
        string _turkiyeUlkeId;
        string _menseiId;
        Dictionary<string, string> _paraBirimleri;   // TRY/USD/EUR -> id
        Dictionary<string, string> _birimler;        // birim adi -> id
        Dictionary<string, string> _sehirler;        // sehir adi -> id
        Dictionary<string, List<JObject>> _ilceler;  // ilce adi -> kayitlar
        Dictionary<string, string> _subeler, _kasalar, _depolar, _belgeCinsleri, _kdvIstisna;
        List<JObject> _belgeTipleri;
        Dictionary<string, string> _musteriIdleri;   // musteri no -> id
        Dictionary<string, JObject> _musteriNesneleri; // musteri no -> tam JObject
        Dictionary<string, string> _musteriAdresIdleri; // musteri no -> varsayilan adres id
        Dictionary<string, JArray> _musteriIsletmeBaglari; // musteri id (lower) -> businessCustomers dizisi
        Dictionary<string, string> _urunIdleri;      // urun kodu -> id
        Dictionary<string, JObject> _urunNesneleri;  // urun kodu -> tam JObject
        Dictionary<string, JArray> _urunIsletmeBaglari; // urun id (lower) -> businessProducts dizisi
        Dictionary<string, List<JObject>> _urunBirimleri; // urun id -> birimler
        bool _urunBirimleriYuklendi;
        bool _urunBirimleriYenilendi;
        Dictionary<string, string> _kategoriEtiketleri;   // Norm(etiketAdi) -> CategoryLableId
        Dictionary<string, string> _stokKategorileri;     // labelId|Norm(kategoriAdi) -> CategoryId (Type=1)
        Dictionary<string, string> _cariKategorileri;     // labelId|Norm(kategoriAdi) -> CategoryId (Type=2)
        Dictionary<string, string> _kategoriIdToEtiketId; // CategoryId(lower) -> CategoryLableId(lower)
        Dictionary<string, List<JObject>> _mevcutCariKategorileri; // CustomerId(lower) -> CustomerCategories
        string _varsayilanSatisFiyatBaslikId;
        string _varsayilanAlisFiyatBaslikId;
        string _varsayilanBankaSubeId;
        string _varsayilanBankaHesapTipiId;
        HashSet<string> _mevcutGenelBarkodlar;
        bool _tumMusterilerYuklendi;

        public ForzaApiAktarim(ForzaApiClient api, string isletmeKodu, Action<string, int> log, Action<string, string> dosyaLog, Action<int, int> ilerleme)
        {
            _api = api;
            _isletmeKodu = (isletmeKodu ?? "").Trim();
            _log = log ?? delegate { };
            _dosyaLog = dosyaLog ?? delegate { };
            _ilerleme = ilerleme ?? delegate { };
        }

        // =====================================================================
        //  Genel yardimcilar
        // =====================================================================
        static string Norm(string s)
        {
            if (s == null) return "";
            return s.Trim().ToUpper(new CultureInfo("tr-TR"));
        }

        static string S(DataRow r, string kolon)
        {
            if (r == null || !r.Table.Columns.Contains(kolon)) return "";
            object v = r[kolon];
            if (v == null || v == DBNull.Value) return "";
            return Convert.ToString(v, CultureInfo.InvariantCulture).Trim();
        }

        static decimal D(DataRow r, string kolon)
        {
            if (r == null || !r.Table.Columns.Contains(kolon)) return 0m;
            object v = r[kolon];
            if (v == null || v == DBNull.Value) return 0m;
            try { return Convert.ToDecimal(v, CultureInfo.InvariantCulture); }
            catch { return 0m; }
        }

        static int I(DataRow r, string kolon)
        {
            return (int)D(r, kolon);
        }

        static bool B(DataRow r, string kolon, bool varsayilan)
        {
            if (r == null || !r.Table.Columns.Contains(kolon)) return varsayilan;
            object v = r[kolon];
            if (v == null || v == DBNull.Value) return varsayilan;
            try
            {
                if (v is bool) return (bool)v;
                return Convert.ToDecimal(v, CultureInfo.InvariantCulture) != 0m;
            }
            catch { return varsayilan; }
        }

        static string Kisalt(string s, int uzunluk)
        {
            if (s == null) return "";
            return s.Length > uzunluk ? s.Substring(0, uzunluk) : s;
        }

        static string Tarih(DateTime d)
        {
            return d.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture);
        }

        static string Str(JToken t, string alan)
        {
            if (t == null || t.Type != JTokenType.Object) return "";
            JToken v = ((JObject)t)[alan];
            if (v == null || v.Type == JTokenType.Null) return "";
            return v.ToString();
        }

        void Log(string mesaj, int seviye) { _log(mesaj, seviye); }

        static string Kisa(string s, int n)
        {
            if (s == null) return "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            return s.Length > n ? s.Substring(0, n) + "..." : s;
        }

        // ---- HTTP ----
        JToken GetJson(string endpoint)
        {
            string kullanilanToken = _api.Token;
            ForzaApiResponse r = _api.Get(endpoint);
            if (r.StatusCode == 401)
            {
                _api.EnsureReauthenticated(kullanilanToken);
                r = _api.Get(endpoint);
            }
            if (!r.Success || string.IsNullOrWhiteSpace(r.ResponseBody))
            {
                Log(string.Format("  ⚠️ [API] GET {0} basarisiz (HTTP {1}) {2}", Kisa(endpoint, 70), r.StatusCode, Kisa(r.ErrorMessage ?? r.ResponseBody, 120)), 2);
                return null;
            }
            try { return JToken.Parse(r.ResponseBody); }
            catch { return null; }
        }

        ForzaApiResponse PostJson(string endpoint, JToken govde)
        {
            string json = govde.ToString(Formatting.None);
            string kullanilanToken = _api.Token;
            ForzaApiResponse r = _api.Post(endpoint, json);
            if (r.StatusCode == 401)
            {
                _api.EnsureReauthenticated(kullanilanToken);
                r = _api.Post(endpoint, json);
            }
            return r;
        }

        static JArray Dizi(JToken t, params string[] anahtarlar)
        {
            if (t == null) return new JArray();
            if (t.Type == JTokenType.Array) return (JArray)t;
            if (t.Type == JTokenType.Object)
            {
                foreach (string a in anahtarlar)
                {
                    JToken x = ((JObject)t)[a];
                    if (x != null && x.Type == JTokenType.Array) return (JArray)x;
                }
                // ilk dizi alanini bul
                foreach (JProperty p in ((JObject)t).Properties())
                    if (p.Value.Type == JTokenType.Array) return (JArray)p.Value;
            }
            return new JArray();
        }

        string FiltreIn(string kolon, IEnumerable<string> degerler)
        {
            JObject f = new JObject();
            JObject kosul = new JObject();
            kosul["columnName"] = kolon;
            kosul["operator"] = "in";
            kosul["value"] = new JArray(degerler.Cast<object>().ToArray());
            kosul["andOp"] = new JArray();
            kosul["orOp"] = new JArray();
            f["andOp"] = new JArray(kosul);
            f["orOp"] = new JArray();
            return Uri.EscapeDataString(f.ToString(Formatting.None));
        }

        Dictionary<string, string> AdIdSozlugu(string endpoint, string adAlani)
        {
            Dictionary<string, string> sonuc = new Dictionary<string, string>();
            JArray arr = Dizi(GetJson(endpoint));
            foreach (JToken t in arr)
            {
                string ad = Norm(Str(t, adAlani));
                string id = Str(t, "id");
                if (ad.Length == 0 || id.Length == 0) continue;
                JToken st = ((JObject)t)["status"];
                if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                if (!sonuc.ContainsKey(ad)) sonuc[ad] = id;
            }
            return sonuc;
        }

        // =====================================================================
        //  Tanim / ID cozumleme
        // =====================================================================
        public string IsletmeId
        {
            get
            {
                if (_isletmeId != null) return _isletmeId;
                _isletmeId = "";
                JToken t = GetJson("/api/Businesses/getlist?pageNumber=1&viewCount=500&filterParameters=" + Uri.EscapeDataString("{\"andOp\":[],\"orOp\":[]}") + "&orderParameters=[]&search=");
                JArray arr = Dizi(t, "businesses");
                string ilk = "";
                foreach (JToken b in arr)
                {
                    string id = Str(b, "id");
                    if (id.Length == 0) continue;
                    if (ilk.Length == 0) ilk = id;
                    if (_isletmeKodu.Length > 0 && (Norm(Str(b, "code")) == Norm(_isletmeKodu) || Norm(Str(b, "name")) == Norm(_isletmeKodu)))
                    {
                        _isletmeId = id;
                        break;
                    }
                }
                if (_isletmeId.Length == 0 && ilk.Length > 0)
                {
                    _isletmeId = ilk;
                    Log(string.Format("  ⚠️ [API] '{0}' kodlu isletme bulunamadi, ilk isletme kullanilacak.", _isletmeKodu), 2);
                }
                return _isletmeId;
            }
        }

        public string KullaniciId
        {
            get
            {
                if (_kullaniciId != null) return _kullaniciId;
                _kullaniciId = "";
                JArray arr = Dizi(GetJson("/api/Users/getlist"));
                string yonetici = "", ilk = "";
                foreach (JToken u in arr)
                {
                    string id = Str(u, "id");
                    if (id.Length == 0) continue;
                    if (ilk.Length == 0) ilk = id;
                    if (Norm(Str(u, "email")) == Norm(_api.Username)) { _kullaniciId = id; break; }
                    JToken adm = ((JObject)u)["isAdmin"];
                    JToken st = ((JObject)u)["status"];
                    if (yonetici.Length == 0 && adm != null && adm.Type == JTokenType.Boolean && (bool)adm && (st == null || st.Type != JTokenType.Boolean || (bool)st))
                        yonetici = id;
                }
                if (_kullaniciId.Length == 0) _kullaniciId = yonetici.Length > 0 ? yonetici : ilk;
                return _kullaniciId;
            }
        }

        void ParaBirimleriniYukle()
        {
            if (_paraBirimleri != null) return;
            _paraBirimleri = new Dictionary<string, string>();
            JArray arr = Dizi(GetJson("/api/CurrencyUnits/getall"));
            foreach (JToken t in arr)
            {
                string id = Str(t, "id");
                if (id.Length == 0) continue;
                string ad = Norm(Str(t, "name")), kod = Norm(Str(t, "code"));
                foreach (string k in new string[] { ad, kod })
                {
                    string anahtar = k;
                    if (anahtar == "TL" || anahtar == "TÜRK LİRASI" || anahtar == "TURK LIRASI") anahtar = "TRY";
                    if (anahtar.Length > 0 && !_paraBirimleri.ContainsKey(anahtar)) _paraBirimleri[anahtar] = id;
                }
            }
            if (!_paraBirimleri.ContainsKey("TRY") && arr.Count > 0) _paraBirimleri["TRY"] = Str(arr[0], "id");
            _trYoId = _paraBirimleri.ContainsKey("TRY") ? _paraBirimleri["TRY"] : BosGuid;
        }

        /// <summary>Vega para birimi (TL, $, €, TRY...) icin Forza CurrencyUnit id'si.</summary>
        public string ParaBirimiId(string vegaParaBirimi)
        {
            ParaBirimleriniYukle();
            string k = Norm(vegaParaBirimi);
            if (k == "$" || k == "USD" || k == "DOLAR") k = "USD";
            else if (k == "€" || k == "EUR" || k == "EURO") k = "EUR";
            else k = "TRY";
            string id;
            if (_paraBirimleri.TryGetValue(k, out id)) return id;
            return _trYoId ?? BosGuid;
        }

        string TurkiyeUlkeId()
        {
            if (_turkiyeUlkeId != null) return _turkiyeUlkeId;
            _turkiyeUlkeId = BosGuid;
            JArray arr = Dizi(GetJson("/api/Countries/getall"));
            foreach (JToken t in arr)
            {
                string ad = Norm(Str(t, "name"));
                if (ad == "TÜRKİYE" || ad == "TURKIYE" || ad == "TÜRKIYE" || ad == "TR")
                {
                    _turkiyeUlkeId = Str(t, "id");
                    break;
                }
            }
            return _turkiyeUlkeId;
        }

        string MenseiId()
        {
            if (_menseiId != null) return _menseiId;
            _menseiId = BosGuid;
            JArray arr = Dizi(GetJson("/api/Origins/getall"));
            foreach (JToken t in arr)
            {
                string ad = Norm(Str(t, "name"));
                if (ad == "TÜRKİYE" || ad == "TURKIYE") { _menseiId = Str(t, "id"); return _menseiId; }
            }
            if (arr.Count > 0) _menseiId = Str(arr[0], "id");
            return _menseiId;
        }

        void SehirIlceYukle()
        {
            if (_sehirler != null) return;
            _sehirler = AdIdSozlugu("/api/Cities/getall", "name");
            _ilceler = new Dictionary<string, List<JObject>>();
            JArray arr = Dizi(GetJson("/api/Towns/getall"));
            foreach (JToken t in arr)
            {
                string ad = Norm(Str(t, "name"));
                if (ad.Length == 0) continue;
                if (!_ilceler.ContainsKey(ad)) _ilceler[ad] = new List<JObject>();
                _ilceler[ad].Add((JObject)t);
            }
        }

        string SehirId(string ad)
        {
            SehirIlceYukle();
            string id;
            if (_sehirler.TryGetValue(Norm(ad), out id)) return id;
            return BosGuid;
        }

        string IlceId(string ilce, string sehirId)
        {
            SehirIlceYukle();
            List<JObject> liste;
            if (!_ilceler.TryGetValue(Norm(ilce), out liste) || liste.Count == 0) return BosGuid;
            foreach (JObject o in liste)
                if (sehirId != BosGuid && Str(o, "cityId").ToLowerInvariant() == sehirId.ToLowerInvariant()) return Str(o, "id");
            return Str(liste[0], "id");
        }

        void BirimleriYukle()
        {
            _birimler = new Dictionary<string, string>();
            JToken t = GetJson("/api/Units/getlist?pageNumber=1&viewCount=5000&filterParameters=" + Uri.EscapeDataString("{\"andOp\":[],\"orOp\":[]}") + "&orderParameters=[]&search=");
            foreach (JToken u in Dizi(t, "unitList"))
            {
                string ad = Norm(Str(u, "name")), id = Str(u, "id");
                if (ad.Length > 0 && id.Length > 0 && !_birimler.ContainsKey(ad)) _birimler[ad] = id;
            }
        }

        string BirimId(string birimAdi, bool olusturBulunamazsa)
        {
            string ad = Norm(birimAdi);
            if (ad.Length == 0) ad = "ADET";
            string id;
            lock (_sozlukKilit)
            {
                if (_birimler == null) BirimleriYukle();
                if (_birimler.TryGetValue(ad, out id)) return id;
            }
            if (!olusturBulunamazsa) return null;

            lock (_sozlukKilit)
            {
                if (_birimler.TryGetValue(ad, out id)) return id;
                JObject govde = new JObject();
                govde["name"] = birimAdi;
                govde["code"] = Kisalt(birimAdi, 20);
                govde["isVisible"] = true;
                ForzaApiResponse r = PostJson("/api/Units/add", govde);
                if (r.Success)
                {
                    BirimleriYukle();
                    if (_birimler.TryGetValue(ad, out id)) return id;
                }
                Log(string.Format("  ⚠️ [API] Birim olusturulamadi: {0} (HTTP {1})", birimAdi, r.StatusCode), 2);
                return null;
            }
        }

        // =====================================================================
        //  Toplu createcards sonuc isleme
        // =====================================================================
        /// <summary>createcards yanitini ayristirir. Basarili kayitlarin id'leri (rowNumber -> id) doner.</summary>
        Dictionary<int, string> SonucAyristir(ForzaApiResponse r, int adet, string tur, Func<int, string> etiket, ApiAktarimSonuc sonuc)
        {
            Dictionary<int, string> idler = new Dictionary<int, string>();
            if (!r.Success)
            {
                string hata = r.ErrorMessage ?? r.ResponseBody;
                Log(string.Format("  ⚠️ [API] {0} paketi gonderilemedi (HTTP {1}) - {2}", tur, r.StatusCode, Kisa(hata, 300)), 3);
                _dosyaLog("PAKET HATA: " + r.StatusCode + " " + hata, tur + "ApiLog");
                sonuc.Hatali += adet;
                return idler;
            }

            JObject yanit = null;
            try { yanit = JObject.Parse(r.ResponseBody); } catch { }
            JToken veri = yanit != null ? yanit["data"] : null;
            JArray ok = veri != null ? veri["successDatas"] as JArray : null;
            JArray hata2 = veri != null ? veri["failureDatas"] as JArray : null;

            if (ok == null && hata2 == null)
            {
                // Beklenmeyen govde: HTTP 200 oldugu icin basarili kabul et ama logla
                JToken bas = yanit != null ? yanit["success"] : null;
                bool basarili = (bas == null) || (bas.Type == JTokenType.Boolean && (bool)bas);
                _dosyaLog("YANIT: " + r.ResponseBody, tur + "ApiLog");
                if (basarili) sonuc.Basarili += adet; else sonuc.Hatali += adet;
                return idler;
            }

            int okAdet = 0;
            if (ok != null)
            {
                foreach (JToken o in ok)
                {
                    int satir = 0;
                    int.TryParse(Str(o, "rowNumber"), out satir);
                    string id = Str(o, "id");
                    if (satir > 0 && satir <= adet && id.Length > 0) idler[satir - 1] = id;
                    okAdet++;
                }
            }
            sonuc.Basarili += okAdet;

            if (hata2 != null)
            {
                foreach (JToken h in hata2)
                {
                    int satir = 0;
                    int.TryParse(Str(h, "rowNumber"), out satir);
                    string mesaj = Str(h, "error");
                    string ad = (satir > 0 && satir <= adet) ? etiket(satir - 1) : "?";
                    if (ZatenKayitliMi(mesaj))
                    {
                        sonuc.Atlanan++;
                        Log(string.Format("  ℹ️ [API] {0} zaten kayitli, atlandi: {1}", tur, ad), 0);
                        continue;
                    }
                    Log(string.Format("  ⚠️ [API] {0} aktarilamadi: {1} - {2}", tur, ad, Kisa(mesaj, 300)), 3);
                    _dosyaLog("HATA " + ad + ": " + mesaj, tur + "ApiLog");
                    sonuc.Hatali++;
                }
            }
            return idler;
        }

        static bool ZatenKayitliMi(string mesaj)
        {
            if (string.IsNullOrEmpty(mesaj)) return false;
            string inv = mesaj.Trim().ToUpperInvariant();
            string tr = Norm(mesaj);
            return tr.Contains("ZATEN KAYITLI") || tr.Contains("ZATEN MEVCUT") || tr.Contains("MEVCUT KAYIT")
                || tr.Contains("TEKRARLANAN") || tr.Contains("AYNI İSİM") || tr.Contains("AYNI AD") || tr.Contains("AYNI KOD")
                || inv.Contains("ALREADY EXISTS") || inv.Contains("DUBLICATE") || inv.Contains("DUPLICATE");
        }

        // =====================================================================
        //  CARILER
        // =====================================================================
        /// <summary>Mevcut musterileri (musteri no -> kayit) genis paketlerle ve paralel olarak cache'e alir.</summary>
        void MusterileriGetir(IEnumerable<string> numaralar)
        {
            List<string> eksikler = new List<string>();
            HashSet<string> gorulen = new HashSet<string>();
            lock (_sozlukKilit)
            {
                if (_musteriIdleri == null) _musteriIdleri = new Dictionary<string, string>();
                if (_musteriNesneleri == null) _musteriNesneleri = new Dictionary<string, JObject>();
                if (_musteriAdresIdleri == null) _musteriAdresIdleri = new Dictionary<string, string>();
                if (_musteriIsletmeBaglari == null) _musteriIsletmeBaglari = new Dictionary<string, JArray>();

                foreach (string n in numaralar)
                {
                    if (string.IsNullOrEmpty(n)) continue;
                    string nk = Norm(n);
                    if (nk.Length > 0 && !_musteriIdleri.ContainsKey(nk) && gorulen.Add(nk))
                        eksikler.Add(n);
                }
            }
            if (eksikler.Count == 0) return;

            // Not: Forza API /api/Customers/getlist endpoint'inde customerNumber IN (...) filtresi 100 kodluk tek pakette bile ~2.7 sn surerken,
            // tum carileri sayfalayarak cekmek (viewCount=5000) yalnizca ~0.2-0.6 sn surer. Bu nedenle cok sayida cari sorgulandiginda
            // tek seferde sayfalayarak tum carileri onbellege aliriz (CariAktar + CariDevir + Cek/Senet Devir toplamda 0 ek sorgu yapar).
            if (eksikler.Count > CariSorguPaketBoyutu && !_tumMusterilerYuklendi)
            {
                string bosFiltre = Uri.EscapeDataString("{\"andOp\":[],\"orOp\":[]}");
                int sayfa = 1;
                const int SayfaBoyutu = 5000;
                while (sayfa <= 20)
                {
                    string url = "/api/Customers/getlist?pageNumber=" + sayfa.ToString(CultureInfo.InvariantCulture)
                        + "&viewCount=" + SayfaBoyutu.ToString(CultureInfo.InvariantCulture)
                        + "&filterParameters=" + bosFiltre + "&orderParameters=[]&search=";
                    JToken t = GetJson(url);
                    JArray liste = Dizi(t, "customerList");
                    if (liste == null || liste.Count == 0) break;

                    lock (_sozlukKilit)
                    {
                        foreach (JToken m in liste)
                        {
                            string no = Norm(Str(m, "customerNumber"));
                            string id = Str(m, "id");
                            if (no.Length == 0 || id.Length == 0) continue;
                            _musteriIdleri[no] = id;
                            if (m.Type == JTokenType.Object) _musteriNesneleri[no] = (JObject)m;
                            JArray bcArr = ((JObject)m)["businessCustomers"] as JArray;
                            if (bcArr != null) _musteriIsletmeBaglari[id.ToLowerInvariant()] = bcArr;
                            JArray adresler = ((JObject)m)["customerAddresses"] as JArray;
                            if (adresler != null && adresler.Count > 0)
                            {
                                string adresId = "";
                                foreach (JToken a in adresler)
                                {
                                    JToken vs = ((JObject)a)["isDefault"];
                                    if (adresId.Length == 0) adresId = Str(a, "id");
                                    if (vs != null && vs.Type == JTokenType.Boolean && (bool)vs) { adresId = Str(a, "id"); break; }
                                }
                                _musteriAdresIdleri[no] = adresId;
                            }
                        }
                    }

                    int toplamKayit = 0;
                    if (t != null && t.Type == JTokenType.Object)
                        int.TryParse(Str(t, "rowCount"), out toplamKayit);
                    if (liste.Count < SayfaBoyutu || (toplamKayit > 0 && sayfa * SayfaBoyutu >= toplamKayit))
                        break;
                    sayfa++;
                }
                lock (_sozlukKilit) { _tumMusterilerYuklendi = true; }
                return;
            }

            List<List<string>> paketler = new List<List<string>>();
            for (int i = 0; i < eksikler.Count; i += CariSorguPaketBoyutu)
                paketler.Add(eksikler.Skip(i).Take(CariSorguPaketBoyutu).ToList());

            Action<List<string>> paketSorgula = delegate(List<string> paket)
            {
                string url = "/api/Customers/getlist?pageNumber=1&viewCount=" + (CariSorguPaketBoyutu * 3) + "&filterParameters=" + FiltreIn("customerNumber", paket) + "&orderParameters=[]&search=";
                JToken t = GetJson(url);
                JArray liste = Dizi(t, "customerList");
                lock (_sozlukKilit)
                {
                    foreach (JToken m in liste)
                    {
                        string no = Norm(Str(m, "customerNumber"));
                        string id = Str(m, "id");
                        if (no.Length == 0 || id.Length == 0) continue;
                        _musteriIdleri[no] = id;
                        if (m.Type == JTokenType.Object) _musteriNesneleri[no] = (JObject)m;
                        JArray bcArr = ((JObject)m)["businessCustomers"] as JArray;
                        if (bcArr != null) _musteriIsletmeBaglari[id.ToLowerInvariant()] = bcArr;
                        JArray adresler = ((JObject)m)["customerAddresses"] as JArray;
                        if (adresler != null && adresler.Count > 0)
                        {
                            string adresId = "";
                            foreach (JToken a in adresler)
                            {
                                JToken vs = ((JObject)a)["isDefault"];
                                if (adresId.Length == 0) adresId = Str(a, "id");
                                if (vs != null && vs.Type == JTokenType.Boolean && (bool)vs) { adresId = Str(a, "id"); break; }
                            }
                            _musteriAdresIdleri[no] = adresId;
                        }
                    }
                }
            };

            if (paketler.Count == 1)
                paketSorgula(paketler[0]);
            else
                Parallel.ForEach(paketler, new ParallelOptions { MaxDegreeOfParallelism = 8 }, paketSorgula);
        }

        static bool MusteriTemelAlanlariDegistiMi(JObject mevcut, JObject yeni)
        {
            if (mevcut == null || yeni == null) return true;
            if (Str(mevcut, "name") != Str(yeni, "Name")) return true;
            if (Str(mevcut, "companyName") != Str(yeni, "CompanyName")) return true;
            if (Str(mevcut, "vkn") != Str(yeni, "Vkn")) return true;
            if (Str(mevcut, "tckn") != Str(yeni, "Tckn")) return true;
            if (Str(mevcut, "taxOffice") != Str(yeni, "TaxOffice")) return true;
            if (Str(mevcut, "email") != Str(yeni, "Email")) return true;
            if (Str(mevcut, "phone") != Str(yeni, "Phone")) return true;
            if (Str(mevcut, "fax") != Str(yeni, "Fax")) return true;
            if (Str(mevcut, "mobile") != Str(yeni, "Mobile")) return true;
            if (Str(mevcut, "customerType") != Str(yeni, "CustomerType")) return true;
            bool mSt = mevcut["status"] == null || mevcut["status"].Type != JTokenType.Boolean || (bool)mevcut["status"];
            bool ySt = yeni["Status"] == null || yeni["Status"].Type != JTokenType.Boolean || (bool)yeni["Status"];
            if (mSt != ySt) return true;
            return false;
        }

        JObject MusteriGovdesi(DataRow r, string paraBirimiId)
        {
            string kod = S(r, "FIRMAKODU");
            string ad = S(r, "FIRMAADI");
            string unvan = S(r, "UNVAN");

            int firmaTipi = I(r, "FIRMATIPI");
            int musteriTipi = firmaTipi == 1 ? 0 : (firmaTipi == 2 ? 1 : (firmaTipi == 9 ? 4 : (firmaTipi == 12 ? 3 : 0)));

            JObject c = new JObject();
            c["Name"] = ad.Length > 0 ? ad : kod;
            c["ShortName"] = Kisalt(ad.Length > 0 ? ad : kod, 20);
            c["CustomerNumber"] = kod;
            c["IsCompany"] = I(r, "ISLETMETURU") == 0;
            c["Vkn"] = S(r, "VERGINO");
            c["Tckn"] = S(r, "TCKN");
            c["TaxOffice"] = S(r, "VERGIDAIRESI");
            c["Email"] = Kisalt(S(r, "EMAIL"), 50);
            c["Phone"] = S(r, "TELEFON1");
            c["Fax"] = S(r, "TELEFON2");
            c["Mobile"] = S(r, "TELEFON3");
            c["FirstName"] = S(r, "ADI").Length > 0 ? S(r, "ADI") : "ADI";
            c["LastName"] = S(r, "SOYADI").Length > 0 ? S(r, "SOYADI") : "SOYADI";
            c["CompanyName"] = unvan;
            c["MainCustomerId"] = BosGuid;
            c["CurrencyUnitId"] = paraBirimiId;
            c["MaturityOption"] = "0";
            c["IsEBill"] = false;
            c["IsEWaybill"] = false;
            c["Scenario"] = S(r, "EFATURASENARYO");
            c["EArchiveDeliveryType"] = "ELEKTRONİK";
            c["CustomerType"] = musteriTipi;
            c["Status"] = B(r, "STATUS", true);
            return c;
        }

        JArray MusteriAdresleri(DataRow r)
        {
            JArray adresler = new JArray();
            string sehir = S(r, "SEHIR");
            string ilce = S(r, "IL");
            string sehirId = sehir.Length > 0 ? SehirId(sehir) : BosGuid;
            string ilceId = ilce.Length > 0 ? IlceId(ilce, sehirId) : BosGuid;
            string[][] kaynaklar = new string[][] {
                new string[] { "ADRESPOSTA", "ADRESPOSTA" },
                new string[] { "ADRESFATURA", "ADRESFATURA" },
                new string[] { "ADRESSEVK", "ADRESSEVK" }
            };
            foreach (string[] k in kaynaklar)
            {
                string adres = S(r, k[0]);
                if (adres.Length == 0) continue;
                JObject a = new JObject();
                a["AddressTitle"] = k[1];
                a["Address"] = adres;
                a["CountryId"] = TurkiyeUlkeId();
                a["CityId"] = sehirId;
                a["TownId"] = ilceId;
                a["EBillApk"] = S(r, "ALIAS");
                a["EWaybillApk"] = S(r, "EIRSALIYEALIAS");
                a["PostCode"] = S(r, "POSTAKODU");
                adresler.Add(a);
            }
            return adresler;
        }

        static string CariOzelKodEtiketi(int sira)
        {
            switch (sira)
            {
                case 1: return "CariTur";
                case 2: return "CariGrup";
                case 3: return "CariSınıf";
                case 4: return "4-ÖK (P)";
                case 5: return "5-ÖK (P)";
                case 6: return "6-ÖK";
                case 7: return "7-ÖK";
                default: return sira.ToString(CultureInfo.InvariantCulture) + "-ÖK";
            }
        }

        string CariKategoriEtiketIdGetirVeyaOlustur(int sira)
        {
            StokKategoriOnbelleginiYukle();
            // Forza'da yerlesik/yeniden adlandirilmis cari etiketleri varsa once onlari kontrol et (1: CARI ANA GRUBU / CariTur, 2: CARI ALT GRUBU / CariGrup, 3: CARI SINIFI / CariSinif)
            if (sira == 1)
            {
                string id1;
                if (_kategoriEtiketleri.TryGetValue(Norm("CariTur"), out id1)) return id1;
                if (_kategoriEtiketleri.TryGetValue(Norm("CARİ ANA GRUBU"), out id1)) return id1;
            }
            else if (sira == 2)
            {
                string id2;
                if (_kategoriEtiketleri.TryGetValue(Norm("CariGrup"), out id2)) return id2;
                if (_kategoriEtiketleri.TryGetValue(Norm("CARİ ALT GRUBU"), out id2)) return id2;
            }
            else if (sira == 3)
            {
                string id3;
                if (_kategoriEtiketleri.TryGetValue(Norm("CariSınıf"), out id3)) return id3;
                if (_kategoriEtiketleri.TryGetValue(Norm("CARİ SINIFI"), out id3)) return id3;
            }
            return StokKategoriEtiketIdGetirVeyaOlustur(CariOzelKodEtiketi(sira));
        }

        string CariKategoriIdGetirVeyaOlustur(int sira, string kategoriDegeri, out string etiketId)
        {
            etiketId = "";
            if (string.IsNullOrWhiteSpace(kategoriDegeri)) return "";
            etiketId = CariKategoriEtiketIdGetirVeyaOlustur(sira);
            if (string.IsNullOrEmpty(etiketId)) return "";

            string anahtar = etiketId.ToLowerInvariant() + "|" + Norm(kategoriDegeri);
            string katId = "";
            lock (_sozlukKilit)
            {
                if (_cariKategorileri != null && _cariKategorileri.TryGetValue(anahtar, out katId)) return katId;
            }

            lock (_sozlukKilit)
            {
                if (_cariKategorileri != null && _cariKategorileri.TryGetValue(anahtar, out katId)) return katId;

                JObject g = new JObject();
                g["ParentCategoryId"] = BosGuid;
                g["Name"] = kategoriDegeri.Trim();
                g["CategoryLableId"] = etiketId;
                g["Type"] = "2";

                ForzaApiResponse r = PostJson("/api/Categories/add", g);
                if (r.Success && !string.IsNullOrWhiteSpace(r.ResponseBody))
                {
                    try
                    {
                        JObject y = JObject.Parse(r.ResponseBody);
                        katId = Str(y["data"], "id");
                        if (katId.Length == 0) katId = Str(y, "id");
                    }
                    catch { }
                }
                if (string.IsNullOrEmpty(katId))
                {
                    _cariKategorileri = null;
                    StokKategoriOnbelleginiYukle();
                    _cariKategorileri.TryGetValue(anahtar, out katId);
                }
                else
                {
                    _cariKategorileri[anahtar] = katId;
                    if (_kategoriIdToEtiketId != null)
                        _kategoriIdToEtiketId[katId.ToLowerInvariant()] = etiketId.ToLowerInvariant();
                }
                return katId ?? "";
            }
        }

        void MevcutCariKategorileriniYukle()
        {
            lock (_sozlukKilit)
            {
                if (_mevcutCariKategorileri != null) return;
                _mevcutCariKategorileri = new Dictionary<string, List<JObject>>();
                foreach (JToken t in Dizi(GetJson("/api/CustomerCategories/getall")))
                {
                    JToken st = ((JObject)t)["status"];
                    if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                    string cid = Str(t, "customerId").ToLowerInvariant();
                    if (cid.Length == 0) continue;
                    List<JObject> liste;
                    if (!_mevcutCariKategorileri.TryGetValue(cid, out liste))
                    {
                        liste = new List<JObject>();
                        _mevcutCariKategorileri[cid] = liste;
                    }
                    liste.Add((JObject)t);
                }
            }
        }

        void CariOzelKodlariniAktar(string musteriId, string firmaKodu, DataRow cariSatiri)
        {
            if (string.IsNullOrEmpty(musteriId) || cariSatiri == null) return;

            bool herhangiOzelKodVar = false;
            for (int z = 1; z <= 7; z++)
            {
                if (S(cariSatiri, "KOD" + z).Length > 0) { herhangiOzelKodVar = true; break; }
            }
            if (!herhangiOzelKodVar) return;

            StokKategoriOnbelleginiYukle();
            MevcutCariKategorileriniYukle();

            string mKey = musteriId.ToLowerInvariant();
            List<JObject> mevcutListe;
            HashSet<string> mevcutCategoryIdler = new HashSet<string>();
            Dictionary<string, JObject> etiketBazliMevcut = new Dictionary<string, JObject>();

            lock (_sozlukKilit)
            {
                if (!_mevcutCariKategorileri.TryGetValue(mKey, out mevcutListe))
                {
                    mevcutListe = new List<JObject>();
                    _mevcutCariKategorileri[mKey] = mevcutListe;
                }
                foreach (JObject cc in mevcutListe)
                {
                    string katId = Str(cc, "categoryId").ToLowerInvariant();
                    if (katId.Length == 0) continue;
                    mevcutCategoryIdler.Add(katId);

                    string lblId = "";
                    if (_kategoriIdToEtiketId != null)
                        _kategoriIdToEtiketId.TryGetValue(katId, out lblId);
                    if (!string.IsNullOrEmpty(lblId) && !etiketBazliMevcut.ContainsKey(lblId))
                        etiketBazliMevcut[lblId] = cc;
                }
            }

            for (int z = 1; z <= 7; z++)
            {
                string deger = S(cariSatiri, "KOD" + z);
                if (deger.Length == 0) continue;

                string lblId;
                string katId = CariKategoriIdGetirVeyaOlustur(z, deger, out lblId);
                if (katId.Length == 0) continue;

                if (mevcutCategoryIdler.Contains(katId.ToLowerInvariant()))
                    continue; // zaten ayni ozel kod bagli

                JObject ayniEtikettekiKayit;
                if (!string.IsNullOrEmpty(lblId) && etiketBazliMevcut.TryGetValue(lblId.ToLowerInvariant(), out ayniEtikettekiKayit))
                {
                    string ccId = Str(ayniEtikettekiKayit, "id");
                    if (ccId.Length > 0)
                    {
                        JObject ug = new JObject();
                        ug["Id"] = ccId;
                        ug["CustomerId"] = musteriId;
                        ug["CategoryId"] = katId;
                        ForzaApiResponse ur = PostJson("/api/CustomerCategories/update", ug);
                        if (ur.Success)
                        {
                            lock (_sozlukKilit) { ayniEtikettekiKayit["categoryId"] = katId; }
                            mevcutCategoryIdler.Add(katId.ToLowerInvariant());
                            continue;
                        }
                    }
                }

                JObject yeniCc = new JObject();
                yeniCc["CustomerId"] = musteriId;
                yeniCc["CategoryId"] = katId;
                ForzaApiResponse r = PostJson("/api/CustomerCategories/add", yeniCc);
                if (r.Success)
                {
                    mevcutCategoryIdler.Add(katId.ToLowerInvariant());
                    string yeniId = "";
                    try
                    {
                        JObject y = JObject.Parse(r.ResponseBody);
                        yeniId = Str(y["data"], "id");
                        if (yeniId.Length == 0) yeniId = Str(y, "id");
                    }
                    catch { }
                    JObject eklenen = new JObject();
                    eklenen["id"] = yeniId;
                    eklenen["customerId"] = musteriId;
                    eklenen["categoryId"] = katId;
                    lock (_sozlukKilit) { mevcutListe.Add(eklenen); }
                    if (!string.IsNullOrEmpty(lblId) && !etiketBazliMevcut.ContainsKey(lblId.ToLowerInvariant()))
                        etiketBazliMevcut[lblId.ToLowerInvariant()] = eklenen;
                }
                else
                {
                    _dosyaLog("CustomerCategories/add (" + firmaKodu + " / KOD" + z + "=" + deger + ") HTTP " + r.StatusCode + ": " + Kisa(r.ResponseBody, 200), "CariApiLog");
                }
            }
        }

        /// <summary>
        /// DataTable kolonlari: FIRMAKODU, FIRMAADI, UNVAN, VERGINO, TCKN, VERGIDAIRESI, EMAIL, TELEFON1-3, ADI, SOYADI,
        /// ISLETMETURU, FIRMATIPI, EFATURASENARYO, STATUS, ADRESPOSTA, ADRESFATURA, ADRESSEVK, ALIAS, EIRSALIYEALIAS, SEHIR, IL, POSTAKODU, KOD1..KOD7
        /// </summary>
        public ApiAktarimSonuc CariAktar(DataTable dt, bool isletmeyeBagla = false)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak cari bulunamadi.", 0);
                return sonuc;
            }

            List<DataRow> satirlar = new List<DataRow>();
            foreach (DataRow r in dt.Rows)
                if (S(r, "FIRMAKODU").Length > 0) satirlar.Add(r);

            Log(string.Format("  ℹ️ [API] {0} cari kontrol ediliyor (createcards)...", satirlar.Count), 0);
            MusterileriGetir(satirlar.Select(x => S(x, "FIRMAKODU")));

            string tryId = ParaBirimiId("TL");
            string hedefIsletmeId = isletmeyeBagla ? IsletmeId : "";
            List<DataRow> yeniler = new List<DataRow>();
            List<DataRow> mevcutlar = new List<DataRow>();
            bool herhangiCariOzelKodVar = false;
            foreach (DataRow r in satirlar)
            {
                if (_musteriIdleri.ContainsKey(Norm(S(r, "FIRMAKODU")))) mevcutlar.Add(r);
                else yeniler.Add(r);
                if (!herhangiCariOzelKodVar)
                {
                    for (int z = 1; z <= 7; z++)
                        if (S(r, "KOD" + z).Length > 0) { herhangiCariOzelKodVar = true; break; }
                }
            }

            if (yeniler.Count > 0)
            {
                TurkiyeUlkeId();
                SehirIlceYukle();
            }

            if (herhangiCariOzelKodVar)
            {
                StokKategoriOnbelleginiYukle();
                MevcutCariKategorileriniYukle();
                HashSet<string> onHazirlik = new HashSet<string>();
                foreach (DataRow r in satirlar)
                {
                    for (int z = 1; z <= 7; z++)
                    {
                        string deg = S(r, "KOD" + z);
                        if (deg.Length > 0 && onHazirlik.Add(z + "|" + Norm(deg)))
                        {
                            string dummyLbl;
                            CariKategoriIdGetirVeyaOlustur(z, deg, out dummyLbl);
                        }
                    }
                }
            }

            // 1) Mevcut carileri paralel olarak senkronize et (yalnizca degisen alanlari update et)
            int guncelSira = 0;
            int guncellenenSayac = 0;
            int atlananSayac = 0;
            if (mevcutlar.Count > 0)
            {
                Parallel.ForEach(mevcutlar, new ParallelOptions { MaxDegreeOfParallelism = ParalelIsParcacigi }, delegate(DataRow r)
                {
                    int sira = Interlocked.Increment(ref guncelSira);
                    _ilerleme(sira, satirlar.Count);
                    string kod = S(r, "FIRMAKODU");
                    string ad = S(r, "FIRMAADI");
                    string normKod = Norm(kod);
                    string mevcutId;
                    JObject mevcutNesne = null;
                    JArray eskiCariBaglar = null;
                    lock (_sozlukKilit)
                    {
                        mevcutId = _musteriIdleri[normKod];
                        if (_musteriNesneleri != null) _musteriNesneleri.TryGetValue(normKod, out mevcutNesne);
                        if (_musteriIsletmeBaglari != null) _musteriIsletmeBaglari.TryGetValue(mevcutId.ToLowerInvariant(), out eskiCariBaglar);
                    }

                    if (!isletmeyeBagla && eskiCariBaglar != null && eskiCariBaglar.Count > 0)
                    {
                        foreach (JToken bc in eskiCariBaglar)
                        {
                            JToken bcSt = ((JObject)bc)["status"];
                            if (bcSt != null && bcSt.Type == JTokenType.Boolean && !(bool)bcSt) continue;
                            string bcId = Str(bc, "id");
                            if (bcId.Length > 0)
                                _api.Get("/api/BusinessCustomers/suspend?id=" + bcId);
                        }
                        lock (_sozlukKilit) { _musteriIsletmeBaglari[mevcutId.ToLowerInvariant()] = new JArray(); }
                    }
                    else if (isletmeyeBagla && hedefIsletmeId.Length > 0)
                    {
                        bool bagliMi = false;
                        if (eskiCariBaglar != null)
                        {
                            foreach (JToken bc in eskiCariBaglar)
                            {
                                JToken bcSt = ((JObject)bc)["status"];
                                if (bcSt != null && bcSt.Type == JTokenType.Boolean && !(bool)bcSt) continue;
                                if (Str(bc, "businessId").ToLowerInvariant() == hedefIsletmeId.ToLowerInvariant())
                                {
                                    bagliMi = true;
                                    break;
                                }
                            }
                        }
                        if (!bagliMi)
                        {
                            JObject bag = new JObject();
                            bag["BusinessId"] = hedefIsletmeId;
                            bag["CustomerId"] = mevcutId;
                            PostJson("/api/BusinessCustomers/add", bag);
                        }
                    }

                    JObject cg = MusteriGovdesi(r, tryId);
                    bool degistiMi = MusteriTemelAlanlariDegistiMi(mevcutNesne, cg);
                    bool basariliGuncelleme = true;
                    if (degistiMi)
                    {
                        cg["Id"] = mevcutId;
                        ForzaApiResponse ur = PostJson("/api/Customers/update", cg);
                        basariliGuncelleme = ur.Success;
                        if (!ur.Success)
                            _dosyaLog("Cari update uyari (" + kod + ") HTTP " + ur.StatusCode + ": " + Kisa(ur.ResponseBody, 200), "CariApiLog");
                    }

                    CariOzelKodlariniAktar(mevcutId, kod, r);

                    if (basariliGuncelleme)
                    {
                        int gSayi = Interlocked.Increment(ref guncellenenSayac);
                        if (gSayi % 25 == 0 || mevcutlar.Count <= 20)
                            Log(string.Format("  🔄 [API] Cari guncellendi ({0}/{1}): {2} - {3}", gSayi, mevcutlar.Count, kod, ad), 1);
                    }
                    else
                    {
                        Interlocked.Increment(ref atlananSayac);
                    }
                });
            }
            sonuc.Guncellenen += guncellenenSayac;
            sonuc.Atlanan += atlananSayac;

            int islenen = 0;
            for (int i = 0; i < yeniler.Count; i += CariPaketBoyutu)
            {
                List<DataRow> paket = yeniler.Skip(i).Take(CariPaketBoyutu).ToList();
                JArray govde = new JArray();
                foreach (DataRow r in paket)
                {
                    JObject kart = new JObject();
                    kart["customer"] = MusteriGovdesi(r, tryId);
                    kart["customerAddresses"] = MusteriAdresleri(r);
                    kart["customerBanks"] = new JArray();
                    kart["customerOfficials"] = new JArray();
                    govde.Add(kart);
                }

                ForzaApiResponse yanit = PostJson("/api/customers/createcards", govde);
                List<DataRow> p = paket;
                Dictionary<int, string> idler = SonucAyristir(yanit, paket.Count, "Cari", delegate(int idx) { return S(p[idx], "FIRMAKODU") + " - " + S(p[idx], "FIRMAADI"); }, sonuc);

                foreach (KeyValuePair<int, string> kv in idler)
                {
                    DataRow satir = paket[kv.Key];
                    string kod = S(satir, "FIRMAKODU");
                    lock (_sozlukKilit) { _musteriIdleri[Norm(kod)] = kv.Value; }
                }

                if ((isletmeyeBagla && hedefIsletmeId.Length > 0) || herhangiCariOzelKodVar)
                {
                    Parallel.ForEach(idler, new ParallelOptions { MaxDegreeOfParallelism = ParalelIsParcacigi }, delegate(KeyValuePair<int, string> kv)
                    {
                        DataRow satir = paket[kv.Key];
                        string kod = S(satir, "FIRMAKODU");
                        if (isletmeyeBagla && hedefIsletmeId.Length > 0)
                        {
                            JObject bag = new JObject();
                            bag["BusinessId"] = hedefIsletmeId;
                            bag["CustomerId"] = kv.Value;
                            ForzaApiResponse br = PostJson("/api/BusinessCustomers/add", bag);
                            if (!br.Success)
                                _dosyaLog("BusinessCustomers/add HTTP " + br.StatusCode + ": " + Kisa(br.ResponseBody, 200), "CariApiLog");
                        }
                        CariOzelKodlariniAktar(kv.Value, kod, satir);
                    });
                }

                islenen += paket.Count;
                _ilerleme(mevcutlar.Count + islenen, satirlar.Count);
                Log(string.Format("  ✅ [API] Cari paketi gonderildi ({0}/{1})", islenen, yeniler.Count), 1);
            }
            return sonuc;
        }

        // =====================================================================
        //  STOKLAR (Ozel Kodlar + Alis/Satis Fiyatlari + Birimler + Barkodlar)
        // =====================================================================
        static string StokOzelKodEtiketi(int sira)
        {
            switch (sira)
            {
                case 1: return "Tür";
                case 2: return "Sınıf";
                case 3: return "Grup";
                case 4: return "4-ÖK";
                case 5: return "5-ÖK";
                case 6: return "Sezon / Yıl";
                case 7: return "Marka";
                case 8: return "Model";
                case 9: return "Renk";
                case 10: return "Beden/No";
                default: return sira.ToString(CultureInfo.InvariantCulture) + "-ÖK";
            }
        }

        void StokKategoriOnbelleginiYukle()
        {
            lock (_sozlukKilit)
            {
                if (_kategoriEtiketleri == null)
                {
                    _kategoriEtiketleri = new Dictionary<string, string>();
                    foreach (JToken t in Dizi(GetJson("/api/CategoryLables/getall")))
                    {
                        JToken st = ((JObject)t)["status"];
                        if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                        string ad = Norm(Str(t, "name"));
                        string id = Str(t, "id");
                        if (ad.Length > 0 && id.Length > 0 && !_kategoriEtiketleri.ContainsKey(ad))
                            _kategoriEtiketleri[ad] = id;
                    }
                }
                if (_stokKategorileri == null || _cariKategorileri == null || _kategoriIdToEtiketId == null)
                {
                    _stokKategorileri = new Dictionary<string, string>();
                    _cariKategorileri = new Dictionary<string, string>();
                    _kategoriIdToEtiketId = new Dictionary<string, string>();
                    foreach (JToken t in Dizi(GetJson("/api/Categories/getall")))
                    {
                        JToken st = ((JObject)t)["status"];
                        if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                        string tip = Str(t, "type");
                        string lblId = Str(t, "categoryLableId").ToLowerInvariant();
                        string ad = Norm(Str(t, "name"));
                        string id = Str(t, "id");
                        if (lblId.Length == 0 || ad.Length == 0 || id.Length == 0) continue;
                        _kategoriIdToEtiketId[id.ToLowerInvariant()] = lblId;
                        string anahtar = lblId + "|" + ad;
                        if (tip == "1")
                        {
                            if (!_stokKategorileri.ContainsKey(anahtar)) _stokKategorileri[anahtar] = id;
                        }
                        else if (tip == "2")
                        {
                            if (!_cariKategorileri.ContainsKey(anahtar)) _cariKategorileri[anahtar] = id;
                        }
                    }
                }
            }
        }

        string StokKategoriEtiketIdGetirVeyaOlustur(string etiketAdi)
        {
            StokKategoriOnbelleginiYukle();
            string normAd = Norm(etiketAdi);
            string id;
            lock (_sozlukKilit)
            {
                if (_kategoriEtiketleri.TryGetValue(normAd, out id)) return id;

                JObject g = new JObject();
                g["Name"] = etiketAdi;
                ForzaApiResponse r = PostJson("/api/CategoryLables/add", g);
                if (r.Success && !string.IsNullOrWhiteSpace(r.ResponseBody))
                {
                    try
                    {
                        JObject y = JObject.Parse(r.ResponseBody);
                        id = Str(y["data"], "id");
                        if (id.Length == 0) id = Str(y, "id");
                    }
                    catch { }
                }
                if (string.IsNullOrEmpty(id))
                {
                    _kategoriEtiketleri = null;
                    StokKategoriOnbelleginiYukle();
                    _kategoriEtiketleri.TryGetValue(normAd, out id);
                }
                else
                {
                    _kategoriEtiketleri[normAd] = id;
                }
                return id ?? "";
            }
        }

        string StokKategoriIdGetirVeyaOlustur(string etiketAdi, string kategoriDegeri)
        {
            if (string.IsNullOrWhiteSpace(kategoriDegeri)) return "";
            string lblId = StokKategoriEtiketIdGetirVeyaOlustur(etiketAdi);
            if (string.IsNullOrEmpty(lblId)) return "";

            string anahtar = lblId.ToLowerInvariant() + "|" + Norm(kategoriDegeri);
            string katId;
            lock (_sozlukKilit)
            {
                if (_stokKategorileri.TryGetValue(anahtar, out katId)) return katId;

                JObject g = new JObject();
                g["ParentCategoryId"] = BosGuid;
                g["Name"] = kategoriDegeri.Trim();
                g["CategoryLableId"] = lblId;
                g["Type"] = "1";

                ForzaApiResponse r = PostJson("/api/Categories/add", g);
                if (r.Success && !string.IsNullOrWhiteSpace(r.ResponseBody))
                {
                    try
                    {
                        JObject y = JObject.Parse(r.ResponseBody);
                        katId = Str(y["data"], "id");
                        if (katId.Length == 0) katId = Str(y, "id");
                    }
                    catch { }
                }
                if (string.IsNullOrEmpty(katId))
                {
                    _stokKategorileri = null;
                    StokKategoriOnbelleginiYukle();
                    _stokKategorileri.TryGetValue(anahtar, out katId);
                }
                else
                {
                    _stokKategorileri[anahtar] = katId;
                }
                return katId ?? "";
            }
        }

        string VarsayilanFiyatBaslikId(bool satisFiyatiMi)
        {
            if (satisFiyatiMi && _varsayilanSatisFiyatBaslikId != null) return _varsayilanSatisFiyatBaslikId;
            if (!satisFiyatiMi && _varsayilanAlisFiyatBaslikId != null) return _varsayilanAlisFiyatBaslikId;

            string bulunan = "";
            if (IsletmeId.Length > 0)
            {
                JObject flt = new JObject();
                JArray andOp = new JArray();

                JObject cBiz = new JObject();
                cBiz["ColumnName"] = "businessId";
                cBiz["Operator"] = "=";
                cBiz["Value"] = new JArray(IsletmeId);
                cBiz["AndOp"] = new JArray();
                cBiz["OrOp"] = new JArray();
                andOp.Add(cBiz);

                JObject cBr = new JObject();
                cBr["ColumnName"] = "branchId";
                cBr["Operator"] = "is null";
                cBr["Value"] = new JArray();
                cBr["AndOp"] = new JArray();
                cBr["OrOp"] = new JArray();
                andOp.Add(cBr);

                JObject cSale = new JObject();
                cSale["ColumnName"] = "isSalePrice";
                cSale["Operator"] = "=";
                cSale["Value"] = new JArray(satisFiyatiMi);
                cSale["AndOp"] = new JArray();
                cSale["OrOp"] = new JArray();
                andOp.Add(cSale);

                JObject cDef = new JObject();
                cDef["ColumnName"] = "isDefault";
                cDef["Operator"] = "=";
                cDef["Value"] = new JArray(true);
                cDef["AndOp"] = new JArray();
                cDef["OrOp"] = new JArray();
                andOp.Add(cDef);

                JObject cInfo = new JObject();
                cInfo["ColumnName"] = "info";
                cInfo["Operator"] = "=";
                cInfo["Value"] = new JArray("VARSAYILAN");
                cInfo["AndOp"] = new JArray();
                cInfo["OrOp"] = new JArray();
                andOp.Add(cInfo);

                JObject cSt = new JObject();
                cSt["ColumnName"] = "status";
                cSt["Operator"] = "=";
                cSt["Value"] = new JArray(1);
                cSt["AndOp"] = new JArray();
                cSt["OrOp"] = new JArray();
                andOp.Add(cSt);

                flt["AndOp"] = andOp;
                flt["OrOp"] = new JArray();

                string url = "/api/PriceHeaders/getlist?pageNumber=1&viewCount=10&filterParameters="
                    + Uri.EscapeDataString(flt.ToString(Formatting.None)) + "&orderParameters=[]&search=";
                JArray phs = Dizi(GetJson(url), "priceHeaders");
                foreach (JToken p in phs)
                {
                    string br = Str(p, "branchId");
                    if (br.Length == 0 || br == BosGuid)
                    {
                        bulunan = Str(p, "id");
                        if (bulunan.Length > 0) break;
                    }
                }

                if (bulunan.Length == 0)
                {
                    JObject yeniPh = new JObject();
                    yeniPh["info"] = "VARSAYILAN";
                    yeniPh["startDate"] = "1999-01-01T00:00:00";
                    yeniPh["endDate"] = "2199-01-01T00:00:00";
                    yeniPh["isSalePrice"] = satisFiyatiMi;
                    yeniPh["isDefault"] = true;
                    yeniPh["applyAllProducts"] = false;
                    yeniPh["applyAllCustomers"] = false;
                    yeniPh["businessId"] = IsletmeId;
                    yeniPh["branchId"] = null;

                    ForzaApiResponse pr = PostJson("/api/PriceHeaders/add", yeniPh);
                    if (pr.Success && !string.IsNullOrWhiteSpace(pr.ResponseBody))
                    {
                        try
                        {
                            JObject py = JObject.Parse(pr.ResponseBody);
                            bulunan = Str(py["data"], "id");
                            if (bulunan.Length == 0) bulunan = Str(py, "id");
                        }
                        catch { }
                    }
                    else
                    {
                        _dosyaLog("PriceHeaders/add (satis=" + satisFiyatiMi + ") HTTP " + pr.StatusCode + ": " + Kisa(pr.ResponseBody, 250), "StokApiLog");
                    }
                }
            }

            if (satisFiyatiMi) _varsayilanSatisFiyatBaslikId = bulunan;
            else _varsayilanAlisFiyatBaslikId = bulunan;
            return bulunan;
        }

        void UrunOzelKodlariniAktar(string urunId, string kod, DataRow stokSatiri, JArray mevcutUrunKategorileri)
        {
            if (string.IsNullOrEmpty(urunId) || stokSatiri == null) return;

            bool herhangiOzelKodVar = false;
            for (int z = 1; z <= 20; z++)
            {
                if (S(stokSatiri, "KOD" + z).Length > 0) { herhangiOzelKodVar = true; break; }
            }
            if (!herhangiOzelKodVar) return;

            // Mevcut ProductCategories listesini al (varsa karttan, yoksa /api/ProductCategories/getbyproductid ile)
            JArray mevcutListe = mevcutUrunKategorileri;
            if (mevcutListe == null)
                mevcutListe = Dizi(GetJson("/api/ProductCategories/getbyproductid?productId=" + urunId));

            HashSet<string> mevcutCategoryIdler = new HashSet<string>();
            Dictionary<string, JObject> etiketBazliMevcut = new Dictionary<string, JObject>();
            foreach (JToken pc in mevcutListe)
            {
                JToken st = ((JObject)pc)["status"];
                if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                string cid = Str(pc, "categoryId").ToLowerInvariant();
                if (cid.Length > 0) mevcutCategoryIdler.Add(cid);

                string lblId = Str(pc, "categoryLableId").ToLowerInvariant();
                if (lblId.Length == 0 && pc["category"] != null && pc["category"].Type == JTokenType.Object)
                    lblId = Str(pc["category"], "categoryLableId").ToLowerInvariant();
                if (lblId.Length > 0 && !etiketBazliMevcut.ContainsKey(lblId))
                    etiketBazliMevcut[lblId] = (JObject)pc;
            }

            for (int z = 1; z <= 20; z++)
            {
                string deger = S(stokSatiri, "KOD" + z);
                if (deger.Length == 0) continue;

                string etiketAdi = StokOzelKodEtiketi(z);
                string lblId = StokKategoriEtiketIdGetirVeyaOlustur(etiketAdi);
                string katId = StokKategoriIdGetirVeyaOlustur(etiketAdi, deger);
                if (katId.Length == 0) continue;

                if (mevcutCategoryIdler.Contains(katId.ToLowerInvariant()))
                    continue; // zaten ayni kategori bagli

                JObject ayniEtikettekiKayit;
                if (lblId.Length > 0 && etiketBazliMevcut.TryGetValue(lblId.ToLowerInvariant(), out ayniEtikettekiKayit))
                {
                    string pcId = Str(ayniEtikettekiKayit, "id");
                    if (pcId.Length > 0)
                    {
                        JObject ug = new JObject();
                        ug["id"] = pcId;
                        ug["ProductId"] = urunId;
                        ug["CategoryId"] = katId;
                        ForzaApiResponse ur = PostJson("/api/ProductCategories/update", ug);
                        if (ur.Success)
                        {
                            mevcutCategoryIdler.Add(katId.ToLowerInvariant());
                            continue;
                        }
                    }
                }

                JObject yeniPc = new JObject();
                yeniPc["ProductId"] = urunId;
                yeniPc["CategoryId"] = katId;
                ForzaApiResponse r = PostJson("/api/ProductCategories/add", yeniPc);
                if (r.Success)
                    mevcutCategoryIdler.Add(katId.ToLowerInvariant());
                else
                    _dosyaLog("ProductCategories/add (" + kod + " / " + etiketAdi + "=" + deger + ") HTTP " + r.StatusCode + ": " + Kisa(r.ResponseBody, 200), "StokApiLog");
            }
        }

        void TekFiyatKaydetVeyaGuncelle(
            string urunKodu,
            string urunId,
            string productUnitId,
            bool satisFiyatiMi,
            int priceIndex,
            decimal fiyat,
            string paraBirimiId,
            bool kdvDahil,
            Dictionary<string, JObject> mevcutFiyatlar)
        {
            if (fiyat <= 0m || string.IsNullOrEmpty(urunId) || string.IsNullOrEmpty(productUnitId)) return;

            string anahtar = (satisFiyatiMi ? "S" : "A") + "|" + productUnitId.ToLowerInvariant() + "|" + priceIndex.ToString(CultureInfo.InvariantCulture);
            JObject mevcutFiyat;
            if (mevcutFiyatlar != null && mevcutFiyatlar.TryGetValue(anahtar, out mevcutFiyat))
            {
                decimal eskiFiyat = 0m;
                decimal.TryParse(Str(mevcutFiyat, "price"), NumberStyles.Any, CultureInfo.InvariantCulture, out eskiFiyat);
                string eskiPb = Str(mevcutFiyat, "currencyUnitId");
                JToken eskiKdvTok = mevcutFiyat["isValueAddedTaxIncuded"];
                bool eskiKdvDahil = (eskiKdvTok != null && eskiKdvTok.Type == JTokenType.Boolean) ? (bool)eskiKdvTok : kdvDahil;

                // Fiyat, para birimi ve KDV dahil ayari Forza'da zaten birebir ayniysa gereksiz HTTP POST atma!
                if (Math.Abs(eskiFiyat - fiyat) < 0.0001m
                    && (eskiPb.Length == 0 || string.Equals(eskiPb, paraBirimiId, StringComparison.OrdinalIgnoreCase))
                    && eskiKdvDahil == kdvDahil)
                {
                    return;
                }

                string fiyatId = Str(mevcutFiyat, "id");
                string phId = Str(mevcutFiyat, "priceHeaderId");
                if (phId.Length == 0) phId = VarsayilanFiyatBaslikId(satisFiyatiMi);
                if (fiyatId.Length > 0 && phId.Length > 0)
                {
                    JObject ug = new JObject();
                    ug["id"] = fiyatId;
                    ug["priceHeaderId"] = phId;
                    ug["productId"] = urunId;
                    ug["ProductUnitId"] = productUnitId;
                    ug["currencyUnitId"] = paraBirimiId;
                    ug["categoryId"] = null;
                    ug["discountId"] = null;
                    ug["price"] = fiyat;
                    ug["priceIndex"] = priceIndex;
                    ug["isValueAddedTaxIncuded"] = kdvDahil;
                    ug["isValueAddedTaxInWholesale"] = kdvDahil;
                    ug["status"] = true;

                    ForzaApiResponse ur = PostJson("/api/ProductPrices/update", ug);
                    if (!ur.Success)
                        _dosyaLog("ProductPrices/update (" + urunKodu + " idx=" + priceIndex + " satis=" + satisFiyatiMi + ") HTTP " + ur.StatusCode + ": " + Kisa(ur.ResponseBody, 250), "StokApiLog");
                    return;
                }
            }

            string baslikId = VarsayilanFiyatBaslikId(satisFiyatiMi);
            if (string.IsNullOrEmpty(baslikId)) return;

            JObject g = new JObject();
            g["priceHeaderId"] = baslikId;
            g["productId"] = urunId;
            g["ProductUnitId"] = productUnitId;
            g["currencyUnitId"] = paraBirimiId;
            g["categoryId"] = null;
            g["discountId"] = null;
            g["price"] = fiyat;
            g["priceIndex"] = priceIndex;
            g["isValueAddedTaxIncuded"] = kdvDahil;
            g["isValueAddedTaxInWholesale"] = kdvDahil;

            ForzaApiResponse r = PostJson("/api/ProductPrices/add", g);
            if (!r.Success)
                _dosyaLog("ProductPrices/add (" + urunKodu + " idx=" + priceIndex + " satis=" + satisFiyatiMi + ") HTTP " + r.StatusCode + ": " + Kisa(r.ResponseBody, 250), "StokApiLog");
        }

        void UrunFiyatlariniAktar(
            string urunId,
            string urunKodu,
            DataRow stokSatiri,
            List<DataRow> vegaBirimleri,
            Dictionary<string, string> unitIdToProductUnitId,
            string anaProductUnitId,
            Dictionary<string, JObject> mevcutFiyatlar)
        {
            if (string.IsNullOrEmpty(urunId)) return;

            // 1) Satis Fiyatlari (BR.SATISFIYATI1..6 -> IsSalePrice=true, PriceIndex=1..6)
            if (vegaBirimleri != null)
            {
                foreach (DataRow b in vegaBirimleri)
                {
                    string birimAdi = S(b, "BIRIMADI");
                    if (birimAdi.Length == 0) birimAdi = "ADET";
                    string unitId = BirimId(birimAdi, false);
                    string puId = "";
                    if (!string.IsNullOrEmpty(unitId) && unitIdToProductUnitId != null)
                        unitIdToProductUnitId.TryGetValue(unitId.ToLowerInvariant(), out puId);
                    if (string.IsNullOrEmpty(puId)) puId = anaProductUnitId;
                    if (string.IsNullOrEmpty(puId)) continue;

                    bool kdvDahil = B(b, "KDVDAHIL", false);
                    for (int f = 1; f <= 6; f++)
                    {
                        decimal satisFiyati = D(b, "SATISFIYATI" + f);
                        if (satisFiyati <= 0m) continue;
                        string pbId = ParaBirimiId(S(b, "PB" + f));
                        TekFiyatKaydetVeyaGuncelle(urunKodu, urunId, puId, true, f, satisFiyati, pbId, kdvDahil, mevcutFiyatlar);
                    }
                }
            }

            // 2) Alis Fiyati ve Maliyet (ST.ALISFIYATI -> PriceIndex=1, ST.MALIYET -> PriceIndex=2, IsSalePrice=false)
            if (!string.IsNullOrEmpty(anaProductUnitId) && stokSatiri != null)
            {
                string alisPbId = ParaBirimiId(S(stokSatiri, "APB"));
                decimal alisFiyati = D(stokSatiri, "ALISFIYATI");
                decimal maliyet = D(stokSatiri, "MALIYET");

                if (alisFiyati > 0m)
                    TekFiyatKaydetVeyaGuncelle(urunKodu, urunId, anaProductUnitId, false, 1, alisFiyati, alisPbId, true, mevcutFiyatlar);

                if (maliyet > 0m)
                {
                    // Eger ALISFIYATI bos/0 ise MALIYET'i hem 1. sirada ya da dogrudan 2. sirada saklayabiliriz;
                    // Forza SQL aktarimi ile birebir uyumlu olmasi icin ALISFIYATI varsa PriceIndex=2, yoksa PriceIndex=1 olarak yazariz.
                    int maliyetIndex = alisFiyati > 0m ? 2 : 1;
                    TekFiyatKaydetVeyaGuncelle(urunKodu, urunId, anaProductUnitId, false, maliyetIndex, maliyet, alisPbId, true, mevcutFiyatlar);
                }
            }
        }

        void UrunBirimOnbellegineKaydet(string urunId, string puId, string unitId, bool isMain)
        {
            if (string.IsNullOrEmpty(urunId) || string.IsNullOrEmpty(puId)) return;
            string anahtar = urunId.ToLowerInvariant();
            lock (_sozlukKilit)
            {
                if (_urunBirimleri == null) _urunBirimleri = new Dictionary<string, List<JObject>>();
                List<JObject> liste;
                if (!_urunBirimleri.TryGetValue(anahtar, out liste))
                {
                    liste = new List<JObject>();
                    _urunBirimleri[anahtar] = liste;
                }
                foreach (JObject mevcut in liste)
                {
                    if (string.Equals(Str(mevcut, "id"), puId, StringComparison.OrdinalIgnoreCase))
                        return;
                }
                JObject yeni = new JObject();
                yeni["id"] = puId;
                yeni["productId"] = urunId;
                yeni["unitId"] = unitId ?? "";
                yeni["isMainUnit"] = isMain;
                liste.Add(yeni);
            }
        }

        static bool UrunTemelAlanlariDegistiMi(JObject mevcut, string temizAd, int typeNo, int functionNo, decimal satisKdv, decimal alisKdv, bool aktif)
        {
            if (mevcut == null) return true;
            if (Str(mevcut, "name") != temizAd) return true;
            int mType = 0;
            int.TryParse(Str(mevcut, "typeNo"), out mType);
            if (mType != typeNo) return true;
            int mFunc = 0;
            int.TryParse(Str(mevcut, "functionNo"), out mFunc);
            if (mFunc != functionNo) return true;
            decimal mKdv = 0m, mAlisKdv = 0m;
            decimal.TryParse(Str(mevcut, "valueAddedTaxRate"), NumberStyles.Any, CultureInfo.InvariantCulture, out mKdv);
            decimal.TryParse(Str(mevcut, "purchaseValueAddedTaxRate"), NumberStyles.Any, CultureInfo.InvariantCulture, out mAlisKdv);
            if (Math.Abs(mKdv - satisKdv) > 0.001m || Math.Abs(mAlisKdv - alisKdv) > 0.001m) return true;
            bool mSt = mevcut["status"] == null || mevcut["status"].Type != JTokenType.Boolean || (bool)mevcut["status"];
            if (mSt != aktif) return true;
            return false;
        }

        void MevcutUrunDetaylariniSenkronla(DataRow stokSatiri, string urunId, List<DataRow> vegaBirimleri, string subeId, bool isletmeyeBagla, List<JObject> barkodHavuzu)
        {
            string kod = S(stokSatiri, "KOD");
            Dictionary<string, string> unitIdToPuId = new Dictionary<string, string>();
            Dictionary<string, JObject> mevcutFiyatlar = new Dictionary<string, JObject>();
            HashSet<string> mevcutBarkodlar = new HashSet<string>();
            JArray mevcutKategoriler = null;
            string anaPuId = "";
            bool isletmeBagli = false;

            JArray eskiBaglar = null;
            lock (_sozlukKilit)
            {
                if (_urunIsletmeBaglari != null)
                    _urunIsletmeBaglari.TryGetValue(urunId.ToLowerInvariant(), out eskiBaglar);
            }

            // Eger "Firma Bazli" secili DEGILSE (genel stok aktarimi), daha onceki testlerden kalmis BusinessProducts
            // kayitlari baska firmalarda stok kartinin ici bos ("") acilmasina yol actigi icin GetProductCard oncesi pasife al!
            if (!isletmeyeBagla && eskiBaglar != null && eskiBaglar.Count > 0)
            {
                foreach (JToken bp in eskiBaglar)
                {
                    JToken bpSt = ((JObject)bp)["status"];
                    if (bpSt != null && bpSt.Type == JTokenType.Boolean && !(bool)bpSt) continue;
                    string bpId = Str(bp, "id");
                    if (bpId.Length > 0)
                        _api.Get("/api/BusinessProducts/suspend?id=" + bpId);
                }
                lock (_sozlukKilit) { _urunIsletmeBaglari[urunId.ToLowerInvariant()] = new JArray(); }
            }
            else if (isletmeyeBagla && IsletmeId.Length > 0)
            {
                if (eskiBaglar != null)
                {
                    foreach (JToken bp in eskiBaglar)
                    {
                        JToken bpSt = ((JObject)bp)["status"];
                        if (bpSt != null && bpSt.Type == JTokenType.Boolean && !(bool)bpSt) continue;
                        if (Str(bp, "businessId").ToLowerInvariant() == IsletmeId.ToLowerInvariant())
                        {
                            isletmeBagli = true;
                            break;
                        }
                    }
                }
                if (!isletmeBagli)
                {
                    // GetProductCard cagrilmadan once hedef isletmeye bagla ki GetProductCard "" donmesin ve 23 MB ProductUnits/getall indirilmesin!
                    JObject ib = new JObject();
                    ib["businessId"] = IsletmeId;
                    ib["productId"] = urunId;
                    PostJson("/api/BusinessProducts/add", ib);
                    isletmeBagli = true;
                }
            }

            string kartUrl = "/api/Products/GetProductCard?branchId=" + (subeId ?? "") + "&businessId=" + IsletmeId + "&id=" + urunId;
            JToken kart = GetJson(kartUrl);
            JObject kartUrun = (kart != null && kart.Type == JTokenType.Object && kart["product"] != null && kart["product"].Type == JTokenType.Object)
                ? (JObject)kart["product"] : null;

            if (kartUrun != null)
            {
                if (kartUrun["productCategories"] != null && kartUrun["productCategories"].Type == JTokenType.Array)
                    mevcutKategoriler = (JArray)kartUrun["productCategories"];

                if (kartUrun["businessProducts"] != null && kartUrun["businessProducts"].Type == JTokenType.Array)
                {
                    foreach (JToken bp in (JArray)kartUrun["businessProducts"])
                    {
                        if (Str(bp, "businessId").ToLowerInvariant() == IsletmeId.ToLowerInvariant())
                        {
                            isletmeBagli = true;
                            break;
                        }
                    }
                }

                if (kartUrun["productUnits"] != null && kartUrun["productUnits"].Type == JTokenType.Array)
                {
                    foreach (JToken pu in (JArray)kartUrun["productUnits"])
                    {
                        string puId = Str(pu, "id");
                        string uId = Str(pu, "unitId").ToLowerInvariant();
                        if (puId.Length == 0) continue;
                        if (uId.Length > 0 && !unitIdToPuId.ContainsKey(uId))
                            unitIdToPuId[uId] = puId;

                        JToken isMain = ((JObject)pu)["isMainUnit"];
                        bool anaMi = (isMain != null && isMain.Type == JTokenType.Boolean && (bool)isMain);
                        if (anaPuId.Length == 0 || anaMi)
                            anaPuId = puId;

                        UrunBirimOnbellegineKaydet(urunId, puId, uId, anaMi);

                        if (pu["barcodes"] != null && pu["barcodes"].Type == JTokenType.Array)
                        {
                            foreach (JToken bc in (JArray)pu["barcodes"])
                            {
                                string bt = Norm(Str(bc, "barcodeText"));
                                if (bt.Length > 0) mevcutBarkodlar.Add(bt);
                            }
                        }

                        if (pu["priceLists"] != null && pu["priceLists"].Type == JTokenType.Array)
                        {
                            foreach (JToken pl in (JArray)pu["priceLists"])
                            {
                                JToken st = ((JObject)pl)["status"];
                                if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                                string plBiz = Str(pl, "businessId");
                                if (IsletmeId.Length > 0 && plBiz.Length > 0 && plBiz.ToLowerInvariant() != IsletmeId.ToLowerInvariant()) continue;
                                JToken isDef = ((JObject)pl)["isDefault"];
                                if (isDef != null && isDef.Type == JTokenType.Boolean && !(bool)isDef) continue;

                                JToken isSaleTok = ((JObject)pl)["isSalePrice"];
                                bool isSale = (isSaleTok != null && isSaleTok.Type == JTokenType.Boolean) ? (bool)isSaleTok : true;
                                string pIdx = Str(pl, "priceIndex");
                                if (pIdx.Length == 0) pIdx = "1";

                                string fAnahtar = (isSale ? "S" : "A") + "|" + puId.ToLowerInvariant() + "|" + pIdx;
                                if (!mevcutFiyatlar.ContainsKey(fAnahtar))
                                    mevcutFiyatlar[fAnahtar] = (JObject)pl;
                            }
                        }
                    }
                }
            }
            else
            {
                // Bellek icinde zaten birim onbellegi varsa kullan (23 MB /api/ProductUnits/getall indirmeden)
                List<JObject> yedekBirimler = null;
                lock (_sozlukKilit)
                {
                    if (_urunBirimleri != null)
                        _urunBirimleri.TryGetValue(urunId.ToLowerInvariant(), out yedekBirimler);
                }
                if (yedekBirimler != null)
                {
                    foreach (JObject pu in yedekBirimler)
                    {
                        string puId = Str(pu, "id");
                        string uId = Str(pu, "unitId").ToLowerInvariant();
                        if (puId.Length == 0) continue;
                        if (uId.Length > 0 && !unitIdToPuId.ContainsKey(uId))
                            unitIdToPuId[uId] = puId;
                        JToken isMain = pu["isMainUnit"];
                        if (anaPuId.Length == 0 || (isMain != null && isMain.Type == JTokenType.Boolean && (bool)isMain))
                            anaPuId = puId;
                    }
                }
            }

            // Eksik birimleri ekle, varsa yeni barkodlari kuyruga al
            if (vegaBirimleri != null)
            {
                foreach (DataRow b in vegaBirimleri)
                {
                    string birimAdi = S(b, "BIRIMADI");
                    if (birimAdi.Length == 0) continue;
                    string birimId = BirimId(birimAdi, true);
                    if (string.IsNullOrEmpty(birimId)) continue;

                    string puId;
                    if (!unitIdToPuId.TryGetValue(birimId.ToLowerInvariant(), out puId))
                    {
                        bool ana = (unitIdToPuId.Count == 0 && B(b, "ANABIRIMMI", false));
                        decimal carpan = D(b, "CARPAN");
                        if (ana || carpan <= 0m) carpan = 1m;

                        JObject bn = new JObject();
                        bn["ProductId"] = urunId;
                        bn["UnitId"] = birimId;
                        bn["Factor"] = carpan;
                        bn["Description"] = Kisalt(S(b, "ACIKLAMA2"), 100);
                        bn["IsMainUnit"] = ana;
                        bn["IsDefault"] = ana;
                        bn["Width"] = D(b, "EN");
                        bn["Length"] = D(b, "BOY");
                        bn["Height"] = D(b, "YUKSEKLIK");
                        bn["NetWeight"] = D(b, "ALAN");
                        bn["GrossWeight"] = D(b, "AGIRLIK");

                        ForzaApiResponse ur = PostJson("/api/ProductUnits/add", bn);
                        if (ur.Success && !string.IsNullOrWhiteSpace(ur.ResponseBody))
                        {
                            try
                            {
                                JObject uy = JObject.Parse(ur.ResponseBody);
                                puId = Str(uy["data"], "id");
                                if (puId.Length == 0) puId = Str(uy, "id");
                            }
                            catch { }
                        }
                        if (!string.IsNullOrEmpty(puId))
                        {
                            unitIdToPuId[birimId.ToLowerInvariant()] = puId;
                            if (anaPuId.Length == 0 || ana) anaPuId = puId;
                            UrunBirimOnbellegineKaydet(urunId, puId, birimId, ana);
                        }
                    }

                    string barkod = S(b, "BARCODE");
                    if (barkod.Length > 0 && !string.IsNullOrEmpty(puId) && !mevcutBarkodlar.Contains(Norm(barkod)) && barkodHavuzu != null)
                    {
                        int std = I(b, "BARCODESTD");
                        JObject bk = new JObject();
                        bk["productId"] = urunId;
                        bk["productUnitId"] = puId;
                        bk["barcodeText"] = barkod;
                        bk["type"] = std == 1 ? "EAN13" : (std == 2 ? "EANA8" : "CODE39");
                        lock (_sozlukKilit) { barkodHavuzu.Add(bk); }
                        mevcutBarkodlar.Add(Norm(barkod));
                    }
                }
            }

            if (anaPuId.Length == 0 && unitIdToPuId.Count == 0)
            {
                string adetId = BirimId("ADET", true);
                if (!string.IsNullOrEmpty(adetId))
                {
                    JObject bn = new JObject();
                    bn["ProductId"] = urunId;
                    bn["UnitId"] = adetId;
                    bn["Factor"] = 1m;
                    bn["Description"] = "";
                    bn["IsMainUnit"] = true;
                    bn["IsDefault"] = true;
                    bn["Width"] = 0;
                    bn["Length"] = 0;
                    bn["Height"] = 0;
                    bn["NetWeight"] = 0;
                    bn["GrossWeight"] = 0;
                    ForzaApiResponse ur = PostJson("/api/ProductUnits/add", bn);
                    if (ur.Success && !string.IsNullOrWhiteSpace(ur.ResponseBody))
                    {
                        try
                        {
                            JObject uy = JObject.Parse(ur.ResponseBody);
                            anaPuId = Str(uy["data"], "id");
                            if (anaPuId.Length == 0) anaPuId = Str(uy, "id");
                        }
                        catch { }
                    }
                    if (anaPuId.Length > 0)
                    {
                        unitIdToPuId[adetId.ToLowerInvariant()] = anaPuId;
                        UrunBirimOnbellegineKaydet(urunId, anaPuId, adetId, true);
                    }
                }
            }

            // Yalnizca "Firma Bazli" (isletmeyeBagla=true) isaretlendiginde BusinessProducts ekle;
            // genel stoklarda BusinessProducts bos kalmali ki Forza'daki tum firmalarda stok karti dolu acilsin!
            if (!isletmeyeBagla && kartUrun != null && kartUrun["businessProducts"] != null && kartUrun["businessProducts"].Type == JTokenType.Array)
            {
                foreach (JToken bp in (JArray)kartUrun["businessProducts"])
                {
                    JToken bpSt = ((JObject)bp)["status"];
                    if (bpSt != null && bpSt.Type == JTokenType.Boolean && !(bool)bpSt) continue;
                    string bpId = Str(bp, "id");
                    if (bpId.Length > 0)
                        _api.Get("/api/BusinessProducts/suspend?id=" + bpId);
                }
            }
            else if (isletmeyeBagla && !isletmeBagli && IsletmeId.Length > 0)
            {
                JObject ib = new JObject();
                ib["businessId"] = IsletmeId;
                ib["productId"] = urunId;
                PostJson("/api/BusinessProducts/add", ib);
            }

            // Ozel kodlari (KOD1..KOD20) ve fiyatlari (SATISFIYATI1..6, ALISFIYATI, MALIYET) aktar/guncelle
            UrunOzelKodlariniAktar(urunId, kod, stokSatiri, mevcutKategoriler);
            UrunFiyatlariniAktar(urunId, kod, stokSatiri, vegaBirimleri, unitIdToPuId, anaPuId, mevcutFiyatlar);
        }

        /// <summary>
        /// stoklar kolonlari: KOD, MALINCINSI, STOKTIPI, KDV, ALISKDVORANI, STATUS, ALISFIYATI, MALIYET, APB, KOD1..KOD20
        /// birimler kolonlari: KOD, BIRIMADI, CARPAN, ACIKLAMA2, ANABIRIMMI (0/1), VARSAYILAN, BARCODE, BARCODESTD, KDVDAHIL, SATISFIYATI1..6, PB1..6
        /// </summary>
        public ApiAktarimSonuc StokAktar(DataTable stoklar, DataTable birimler, string subeId, bool isletmeyeBagla = false)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (stoklar == null || stoklar.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak stok bulunamadi.", 0);
                return sonuc;
            }

            // Birimleri stok koduna gore grupla ve kullanilan tum birim/fiyat bayraklarini cikar
            Dictionary<string, List<DataRow>> birimSozlugu = new Dictionary<string, List<DataRow>>();
            HashSet<string> farkliBirimAdlari = new HashSet<string>();
            bool herhangiSatisFiyatiVar = false;
            if (birimler != null)
            {
                foreach (DataRow b in birimler.Rows)
                {
                    string k = Norm(S(b, "KOD"));
                    if (!birimSozlugu.ContainsKey(k)) birimSozlugu[k] = new List<DataRow>();
                    birimSozlugu[k].Add(b);

                    string bAd = S(b, "BIRIMADI");
                    if (bAd.Length > 0) farkliBirimAdlari.Add(bAd);

                    if (!herhangiSatisFiyatiVar)
                    {
                        for (int f = 1; f <= 6; f++)
                            if (D(b, "SATISFIYATI" + f) > 0m) { herhangiSatisFiyatiVar = true; break; }
                    }
                }
            }

            List<DataRow> satirlar = new List<DataRow>();
            bool herhangiAlisFiyatiVar = false;
            bool herhangiOzelKodVar = false;
            foreach (DataRow r in stoklar.Rows)
            {
                if (S(r, "KOD").Length == 0) continue;
                satirlar.Add(r);
                if (!herhangiAlisFiyatiVar && (D(r, "ALISFIYATI") > 0m || D(r, "MALIYET") > 0m))
                    herhangiAlisFiyatiVar = true;
                if (!herhangiOzelKodVar)
                {
                    for (int z = 1; z <= 20; z++)
                        if (S(r, "KOD" + z).Length > 0) { herhangiOzelKodVar = true; break; }
                }
            }

            Log(string.Format("  ℹ️ [API] {0} stok kontrol ediliyor...", satirlar.Count), 0);
            UrunleriGetir(satirlar.Select(x => S(x, "KOD")));

            // Paralel isleme gecmeden once ortak onbellekleri tek seferde hazirla (kilit beklemelerini sifirlar)
            string hedefIsletme = IsletmeId;
            string menseiId = MenseiId();
            ParaBirimleriniYukle();
            BirimId("ADET", true);
            foreach (string bAd in farkliBirimAdlari)
                BirimId(bAd, true);

            if (herhangiSatisFiyatiVar) VarsayilanFiyatBaslikId(true);
            if (herhangiAlisFiyatiVar) VarsayilanFiyatBaslikId(false);

            if (herhangiOzelKodVar)
            {
                StokKategoriOnbelleginiYukle();
                HashSet<string> onKat = new HashSet<string>();
                foreach (DataRow r in satirlar)
                {
                    for (int z = 1; z <= 20; z++)
                    {
                        string deg = S(r, "KOD" + z);
                        if (deg.Length > 0 && onKat.Add(z + "|" + Norm(deg)))
                            StokKategoriIdGetirVeyaOlustur(StokOzelKodEtiketi(z), deg);
                    }
                }
            }

            List<DataRow> yeniler = new List<DataRow>();
            List<DataRow> mevcutStoklar = new List<DataRow>();
            foreach (DataRow r in satirlar)
            {
                if (_urunIdleri.ContainsKey(Norm(S(r, "KOD")))) mevcutStoklar.Add(r);
                else yeniler.Add(r);
            }

            List<JObject> barkodHavuzu = new List<JObject>();

            // 1) Mevcut stoklari paralel guncelle (yalnizca temel alanlari degisenlere Products/update atilir)
            int guncelStokSira = 0;
            int guncellenenSayac = 0;
            int atlananSayac = 0;
            if (mevcutStoklar.Count > 0)
            {
                Parallel.ForEach(mevcutStoklar, new ParallelOptions { MaxDegreeOfParallelism = ParalelIsParcacigi }, delegate(DataRow r)
                {
                    int sira = Interlocked.Increment(ref guncelStokSira);
                    _ilerleme(sira, satirlar.Count);
                    string kod = S(r, "KOD");
                    string ad = S(r, "MALINCINSI");
                    string temizAd = ad.Length > 0 ? ad : kod;
                    int stokTipi = I(r, "STOKTIPI");
                    int typeNo = stokTipi == 0 ? 1 : (stokTipi == 3 ? 0 : (stokTipi == 18 ? 2 : (stokTipi == 21 ? 3 : (stokTipi == 19 ? 4 : 1))));
                    int functionNo = stokTipi == 100 ? 1 : (stokTipi == 29 ? 2 : (stokTipi == 35 ? 3 : 0));
                    decimal satisKdv = D(r, "KDV");
                    decimal alisKdv = D(r, "ALISKDVORANI");
                    bool aktifMi = B(r, "STATUS", true);

                    string normKod = Norm(kod);
                    string mevcutUrunId;
                    JObject mevcutNesne = null;
                    lock (_sozlukKilit)
                    {
                        mevcutUrunId = _urunIdleri[normKod];
                        if (_urunNesneleri != null) _urunNesneleri.TryGetValue(normKod, out mevcutNesne);
                    }

                    List<DataRow> mevcutUrunBirimleri;
                    birimSozlugu.TryGetValue(normKod, out mevcutUrunBirimleri);

                    bool temelAlanDegisti = UrunTemelAlanlariDegistiMi(mevcutNesne, temizAd, typeNo, functionNo, satisKdv, alisKdv, aktifMi);
                    bool updateBasarili = true;
                    if (temelAlanDegisti)
                    {
                        JObject ug = new JObject();
                        ug["Id"] = mevcutUrunId;
                        ug["parentId"] = null;
                        ug["code"] = kod;
                        ug["name"] = temizAd;
                        ug["shortName"] = Kisalt(temizAd, 20);
                        ug["typeNo"] = typeNo;
                        ug["isInventoryTrack"] = true;
                        ug["kindNo"] = 0;
                        ug["secretInfo"] = "";
                        ug["valueAddedTaxRate"] = satisKdv;
                        ug["valueAddedTaxRateForWholesale"] = satisKdv;
                        ug["specialCommunicationTaxRate"] = 0;
                        ug["exciseTaxRate"] = 0;
                        ug["isExciseTaxProportional"] = true;
                        ug["purchaseValueAddedTaxRate"] = alisKdv;
                        ug["originId"] = menseiId;
                        ug["functionNo"] = functionNo;
                        ug["eCommerce"] = true;
                        ug["status"] = aktifMi;

                        ForzaApiResponse ur = PostJson("/api/Products/update", ug);
                        updateBasarili = ur.Success;
                        if (!ur.Success)
                            _dosyaLog("Stok update uyari (" + kod + ") HTTP " + ur.StatusCode + ": " + Kisa(ur.ResponseBody, 200), "StokApiLog");
                    }

                    MevcutUrunDetaylariniSenkronla(r, mevcutUrunId, mevcutUrunBirimleri, subeId, isletmeyeBagla, barkodHavuzu);

                    if (updateBasarili)
                    {
                        int gSayi = Interlocked.Increment(ref guncellenenSayac);
                        if (gSayi % 25 == 0 || mevcutStoklar.Count <= 20)
                            Log(string.Format("  🔄 [API] Stok guncellendi ({0}/{1}): {2} - {3}", gSayi, mevcutStoklar.Count, kod, ad), 1);
                    }
                    else
                    {
                        Interlocked.Increment(ref atlananSayac);
                    }
                });
            }
            sonuc.Guncellenen += guncellenenSayac;
            sonuc.Atlanan += atlananSayac;

            // 2) Yeni stoklari paralel aktar (/api/Products/add -> /api/ProductUnits/add -> fiyat/ozel kod)
            int islenen = 0;
            int basariliYeni = 0;
            int atlananYeni = 0;
            int hataliYeni = 0;
            if (yeniler.Count > 0)
            {
                Parallel.ForEach(yeniler, new ParallelOptions { MaxDegreeOfParallelism = ParalelIsParcacigi }, delegate(DataRow r)
                {
                    int sira = Interlocked.Increment(ref islenen);
                    _ilerleme(mevcutStoklar.Count + sira, satirlar.Count);

                    string kod = S(r, "KOD");
                    string ad = S(r, "MALINCINSI");
                    List<DataRow> urunBirimSatirlari;
                    birimSozlugu.TryGetValue(Norm(kod), out urunBirimSatirlari);

                    string urunId;
                    string hataMetni;
                    if (!TekUrunAktar(r, urunBirimSatirlari, barkodHavuzu, out urunId, out hataMetni))
                    {
                        if (ZatenKayitliMi(hataMetni))
                        {
                            Interlocked.Increment(ref atlananYeni);
                            Log(string.Format("  ℹ️ [API] Stok zaten kayitli, atlandi: {0} - {1}", kod, ad), 0);
                            return;
                        }
                        Interlocked.Increment(ref hataliYeni);
                        Log(string.Format("  ⚠️ [API] Stok aktarilamadi: {0} - {1} -> {2}", kod, ad, Kisa(hataMetni, 300)), 3);
                        _dosyaLog("HATA " + kod + " - " + ad + ": " + hataMetni, "StokApiLog");
                        return;
                    }

                    lock (_sozlukKilit) { _urunIdleri[Norm(kod)] = urunId; }

                    if (!string.IsNullOrEmpty(subeId))
                    {
                        JObject sb = new JObject();
                        sb["branchId"] = subeId;
                        sb["productId"] = urunId;
                        ForzaApiResponse r1 = PostJson("/api/BranchProducts/add", sb);
                        if (!r1.Success) _dosyaLog("BranchProducts/add HTTP " + r1.StatusCode + ": " + Kisa(r1.ResponseBody, 200), "StokApiLog");
                    }
                    if (isletmeyeBagla && hedefIsletme.Length > 0)
                    {
                        JObject ib = new JObject();
                        ib["businessId"] = hedefIsletme;
                        ib["productId"] = urunId;
                        ForzaApiResponse r2 = PostJson("/api/BusinessProducts/add", ib);
                        if (!r2.Success) _dosyaLog("BusinessProducts/add HTTP " + r2.StatusCode + ": " + Kisa(r2.ResponseBody, 200), "StokApiLog");
                    }

                    int bSayi = Interlocked.Increment(ref basariliYeni);
                    if (bSayi % 25 == 0 || yeniler.Count <= 25)
                        Log(string.Format("  ✅ [API] Stok aktarildi ({0}/{1}): {2} - {3}", bSayi, yeniler.Count, kod, ad), 1);
                });
            }
            sonuc.Basarili += basariliYeni;
            sonuc.Atlanan += atlananYeni;
            sonuc.Hatali += hataliYeni;

            // Toplanan yeni barkodlari tekillestirip paketler halinde gonder
            if (barkodHavuzu.Count > 0)
            {
                // Cok sayida barkod gonderilecekse mevcut barkodlari tek seferde (~1 sn) bellege alip
                // "Gonderilen barcode da tanimli urun bulunmaktadir!" HTTP 400 geri-donuslerini bastan sifirla!
                if (barkodHavuzu.Count >= 20 && _mevcutGenelBarkodlar == null)
                {
                    MevcutGenelBarkodlariYukle();
                }

                List<JObject> tekilBarkodlar = new List<JObject>();
                HashSet<string> gorulenBarkodlar = new HashSet<string>();
                foreach (JObject bk in barkodHavuzu)
                {
                    string bt = Norm(Str(bk, "barcodeText"));
                    if (bt.Length == 0 || !gorulenBarkodlar.Add(bt)) continue;
                    if (_mevcutGenelBarkodlar != null && _mevcutGenelBarkodlar.Contains(bt)) continue;
                    tekilBarkodlar.Add(bk);
                }
                for (int bIdx = 0; bIdx < tekilBarkodlar.Count; bIdx += UrunPaketBoyutu)
                {
                    List<JObject> dilim = tekilBarkodlar.Skip(bIdx).Take(UrunPaketBoyutu).ToList();
                    BarkodListesiGonder(dilim);
                }
            }

            return sonuc;
        }

        void MevcutGenelBarkodlariYukle()
        {
            lock (_sozlukKilit)
            {
                if (_mevcutGenelBarkodlar != null) return;
                _mevcutGenelBarkodlar = new HashSet<string>();
                foreach (JToken b in Dizi(GetJson("/api/Barcodes/getall")))
                {
                    JToken st = ((JObject)b)["status"];
                    if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                    string bt = Norm(Str(b, "barcodeText"));
                    if (bt.Length > 0) _mevcutGenelBarkodlar.Add(bt);
                }
            }
        }

        void BarkodListesiGonder(List<JObject> barkodlar)
        {
            if (barkodlar == null || barkodlar.Count == 0) return;
            JArray paket = new JArray(barkodlar.ToArray());
            ForzaApiResponse r = PostJson("/api/Barcodes/generatecards", paket);
            if (r.Success)
            {
                if (_mevcutGenelBarkodlar != null)
                {
                    lock (_sozlukKilit)
                    {
                        foreach (JObject b in barkodlar)
                        {
                            string bt = Norm(Str(b, "barcodeText"));
                            if (bt.Length > 0) _mevcutGenelBarkodlar.Add(bt);
                        }
                    }
                }
                return;
            }

            // Ilk kez cakisma alindiysa mevcut barkod sozlugunu tek seferde indirip cakisani filtrele, kalanlari tek pakette gonder!
            if (_mevcutGenelBarkodlar == null)
            {
                MevcutGenelBarkodlariYukle();
                List<JObject> temiz = new List<JObject>();
                foreach (JObject b in barkodlar)
                {
                    string bt = Norm(Str(b, "barcodeText"));
                    if (bt.Length > 0 && !_mevcutGenelBarkodlar.Contains(bt))
                        temiz.Add(b);
                }
                if (temiz.Count == 0) return;
                if (temiz.Count < barkodlar.Count)
                {
                    BarkodListesiGonder(temiz);
                    return;
                }
            }

            // Pakette baska format/validasyon hatali barkod varsa ikiye bolerek (binary split) hatali olani izole et
            if (barkodlar.Count > 4)
            {
                int orta = barkodlar.Count / 2;
                BarkodListesiGonder(barkodlar.Take(orta).ToList());
                BarkodListesiGonder(barkodlar.Skip(orta).ToList());
                return;
            }

            Parallel.ForEach(barkodlar, new ParallelOptions { MaxDegreeOfParallelism = 4 }, delegate(JObject b)
            {
                ForzaApiResponse rb = PostJson("/api/Barcodes/Add", b);
                if (rb.Success && _mevcutGenelBarkodlar != null)
                {
                    string bt = Norm(Str(b, "barcodeText"));
                    if (bt.Length > 0) { lock (_sozlukKilit) { _mevcutGenelBarkodlar.Add(bt); } }
                }
                else if (!rb.Success && !ZatenKayitliMi(rb.ResponseBody) && !(rb.ResponseBody ?? "").Contains("tanımlı ürün"))
                    _dosyaLog("Barcodes/Add HTTP " + rb.StatusCode + ": " + Kisa(rb.ResponseBody, 200), "StokApiLog");
            });
        }

        bool TekUrunAktar(DataRow r, List<DataRow> birimler, List<JObject> barkodHavuzu, out string urunId, out string hata)
        {
            urunId = "";
            hata = "";
            string kod = S(r, "KOD");
            string ad = S(r, "MALINCINSI");
            string temizAd = ad.Length > 0 ? ad : kod;
            int stokTipi = I(r, "STOKTIPI");
            int typeNo = stokTipi == 0 ? 1 : (stokTipi == 3 ? 0 : (stokTipi == 18 ? 2 : (stokTipi == 21 ? 3 : (stokTipi == 19 ? 4 : 1))));
            int functionNo = stokTipi == 100 ? 1 : (stokTipi == 29 ? 2 : (stokTipi == 35 ? 3 : 0));

            // 1) Once birim ID'lerini hazirla (birim olusturulamazsa yarim urun acmayalim)
            List<JObject> birimListesi = new List<JObject>();
            List<string> barkodMetinleri = new List<string>();
            List<string> barkodTipleri = new List<string>();

            int anaSira = -1, gecerliSira = 0;
            if (birimler != null)
            {
                foreach (DataRow b in birimler)
                {
                    if (S(b, "BIRIMADI").Length == 0) continue;
                    if (anaSira < 0 && B(b, "ANABIRIMMI", false)) anaSira = gecerliSira;
                    gecerliSira++;
                }
                if (anaSira < 0) anaSira = 0;

                int sira = -1;
                foreach (DataRow b in birimler)
                {
                    string birimAdi = S(b, "BIRIMADI");
                    if (birimAdi.Length == 0) continue;
                    sira++;
                    string birimId = BirimId(birimAdi, true);
                    if (birimId == null)
                    {
                        hata = "'" + birimAdi + "' birimi Forza'da tanimlanamadi";
                        return false;
                    }
                    bool ana = (sira == anaSira);
                    decimal carpan = D(b, "CARPAN");
                    // Forza dogrulama kurali: "Main unit factor must be 1." ve "Factor sifirdan farkli olmalidir."
                    if (ana || carpan <= 0m) carpan = 1m;

                    JObject bn = new JObject();
                    bn["UnitId"] = birimId;
                    bn["Factor"] = carpan;
                    bn["Description"] = Kisalt(S(b, "ACIKLAMA2"), 100);
                    bn["IsMainUnit"] = ana;
                    bn["IsDefault"] = ana;
                    bn["Width"] = D(b, "EN");
                    bn["Length"] = D(b, "BOY");
                    bn["Height"] = D(b, "YUKSEKLIK");
                    bn["NetWeight"] = D(b, "ALAN");
                    bn["GrossWeight"] = D(b, "AGIRLIK");
                    birimListesi.Add(bn);

                    string barkod = S(b, "BARCODE");
                    int std = I(b, "BARCODESTD");
                    barkodMetinleri.Add(barkod);
                    barkodTipleri.Add(std == 1 ? "EAN13" : (std == 2 ? "EANA8" : "CODE39"));
                }
            }

            if (birimListesi.Count == 0)
            {
                string adetId = BirimId("ADET", true);
                if (adetId == null)
                {
                    hata = "'ADET' birimi Forza'da bulunamadi";
                    return false;
                }
                JObject bn = new JObject();
                bn["UnitId"] = adetId;
                bn["Factor"] = 1m;
                bn["Description"] = "";
                bn["IsMainUnit"] = true;
                bn["IsDefault"] = true;
                bn["Width"] = 0;
                bn["Length"] = 0;
                bn["Height"] = 0;
                bn["NetWeight"] = 0;
                bn["GrossWeight"] = 0;
                birimListesi.Add(bn);
                barkodMetinleri.Add("");
                barkodTipleri.Add("CODE39");
            }

            // 2) Urunu ekle: POST /api/Products/add
            JObject urun = new JObject();
            urun["parentId"] = null;
            urun["code"] = kod;
            urun["name"] = temizAd;
            urun["shortName"] = Kisalt(temizAd, 20);
            urun["typeNo"] = typeNo;
            urun["isInventoryTrack"] = true;
            urun["kindNo"] = 0;
            urun["secretInfo"] = "";
            urun["valueAddedTaxRate"] = D(r, "KDV");
            urun["valueAddedTaxRateForWholesale"] = D(r, "KDV");
            urun["specialCommunicationTaxRate"] = 0;
            urun["exciseTaxRate"] = 0;
            urun["isExciseTaxProportional"] = true;
            urun["purchaseValueAddedTaxRate"] = D(r, "ALISKDVORANI");
            urun["originId"] = MenseiId();
            urun["functionNo"] = functionNo;
            urun["eCommerce"] = true;
            urun["status"] = B(r, "STATUS", true);

            ForzaApiResponse pr = PostJson("/api/Products/add", urun);
            if (!pr.Success)
            {
                hata = "Products/add HTTP " + pr.StatusCode + " " + (pr.ErrorMessage ?? pr.ResponseBody);
                return false;
            }
            try
            {
                JObject py = JObject.Parse(pr.ResponseBody);
                JToken bas = py["success"];
                if (bas != null && bas.Type == JTokenType.Boolean && !(bool)bas)
                {
                    hata = Str(py, "message");
                    if (hata.Length == 0) hata = Kisa(pr.ResponseBody, 300);
                    return false;
                }
                urunId = Str(py["data"], "id");
                if (urunId.Length == 0) urunId = Str(py, "id");
            }
            catch { }

            if (urunId.Length == 0)
            {
                // Yanittan ID okunamadiysa kod ile sorgula
                UrunleriGetir(new string[] { kod });
                lock (_sozlukKilit) { _urunIdleri.TryGetValue(Norm(kod), out urunId); }
            }
            if (string.IsNullOrEmpty(urunId))
            {
                hata = "Urun eklendi ancak ID okunamadi: " + Kisa(pr.ResponseBody, 200);
                return false;
            }

            // 3) Birimleri ekle: POST /api/ProductUnits/add ve varsa barkodlari kuyruga al
            Dictionary<string, string> unitIdToPuId = new Dictionary<string, string>();
            string anaPuId = "";
            for (int u = 0; u < birimListesi.Count; u++)
            {
                JObject bn = birimListesi[u];
                bn["ProductId"] = urunId;
                string unitIdStr = Str(bn, "UnitId").ToLowerInvariant();
                JToken anaTok = bn["IsMainUnit"];
                bool anaBirimMi = (anaTok != null && anaTok.Type == JTokenType.Boolean && (bool)anaTok);

                ForzaApiResponse ur = PostJson("/api/ProductUnits/add", bn);
                string urunBirimId = "";
                if (ur.Success && !string.IsNullOrWhiteSpace(ur.ResponseBody))
                {
                    try
                    {
                        JObject uy = JObject.Parse(ur.ResponseBody);
                        urunBirimId = Str(uy["data"], "id");
                        if (urunBirimId.Length == 0) urunBirimId = Str(uy, "id");
                    }
                    catch { }
                }
                else
                {
                    _dosyaLog("ProductUnits/add (" + kod + ") HTTP " + ur.StatusCode + ": " + Kisa(ur.ResponseBody, 250), "StokApiLog");
                }

                if (urunBirimId.Length > 0)
                {
                    if (unitIdStr.Length > 0 && !unitIdToPuId.ContainsKey(unitIdStr))
                        unitIdToPuId[unitIdStr] = urunBirimId;
                    if (anaPuId.Length == 0 || anaBirimMi)
                        anaPuId = urunBirimId;
                    UrunBirimOnbellegineKaydet(urunId, urunBirimId, unitIdStr, anaBirimMi);
                }

                string barkod = barkodMetinleri[u];
                if (barkod.Length > 0 && urunBirimId.Length > 0 && barkodHavuzu != null)
                {
                    JObject bk = new JObject();
                    bk["productId"] = urunId;
                    bk["productUnitId"] = urunBirimId;
                    bk["barcodeText"] = barkod;
                    bk["type"] = barkodTipleri[u];
                    lock (_sozlukKilit) { barkodHavuzu.Add(bk); }
                }
            }

            // 4) Ozel Kodlari (KOD1..KOD20) ve Alis / Satis Fiyatlarini aktar
            UrunOzelKodlariniAktar(urunId, kod, r, new JArray());
            UrunFiyatlariniAktar(urunId, kod, r, birimler, unitIdToPuId, anaPuId, null);

            return true;
        }

        void UrunleriGetir(IEnumerable<string> kodlar)
        {
            List<string> eksikler = new List<string>();
            HashSet<string> gorulen = new HashSet<string>();
            lock (_sozlukKilit)
            {
                if (_urunIdleri == null) _urunIdleri = new Dictionary<string, string>();
                if (_urunNesneleri == null) _urunNesneleri = new Dictionary<string, JObject>();
                if (_urunIsletmeBaglari == null) _urunIsletmeBaglari = new Dictionary<string, JArray>();
                foreach (string k in kodlar)
                {
                    if (string.IsNullOrEmpty(k)) continue;
                    string nk = Norm(k);
                    if (nk.Length > 0 && !_urunIdleri.ContainsKey(nk) && gorulen.Add(nk))
                        eksikler.Add(k);
                }
            }
            if (eksikler.Count == 0) return;

            List<List<string>> paketler = new List<List<string>>();
            for (int i = 0; i < eksikler.Count; i += UrunSorguPaketBoyutu)
                paketler.Add(eksikler.Skip(i).Take(UrunSorguPaketBoyutu).ToList());

            Action<List<string>> paketSorgula = delegate(List<string> paket)
            {
                string url = "/api/Products/getlist?pageNumber=1&viewCount=" + (UrunSorguPaketBoyutu * 3) + "&filterParameters=" + FiltreIn("code", paket) + "&orderParameters=[]&search=";
                JToken t = GetJson(url);
                JArray liste = Dizi(t, "productList");
                lock (_sozlukKilit)
                {
                    foreach (JToken p in liste)
                    {
                        string kod = Norm(Str(p, "code"));
                        string id = Str(p, "id");
                        if (kod.Length > 0 && id.Length > 0)
                        {
                            _urunIdleri[kod] = id;
                            if (p.Type == JTokenType.Object) _urunNesneleri[kod] = (JObject)p;
                            JArray bpArr = ((JObject)p)["businessProducts"] as JArray;
                            if (bpArr != null) _urunIsletmeBaglari[id.ToLowerInvariant()] = bpArr;
                        }
                    }
                }
            };

            if (paketler.Count == 1)
                paketSorgula(paketler[0]);
            else
                Parallel.ForEach(paketler, new ParallelOptions { MaxDegreeOfParallelism = 8 }, paketSorgula);
        }

        void UrunBirimleriniYukle()
        {
            lock (_sozlukKilit)
            {
                if (_urunBirimleri == null)
                    _urunBirimleri = new Dictionary<string, List<JObject>>();
                JArray arr = Dizi(GetJson("/api/ProductUnits/getall"));
                foreach (JToken t in arr)
                {
                    string pid = Str(t, "productId").ToLowerInvariant();
                    if (pid.Length == 0) continue;
                    List<JObject> mevcutListe;
                    if (!_urunBirimleri.TryGetValue(pid, out mevcutListe))
                    {
                        mevcutListe = new List<JObject>();
                        _urunBirimleri[pid] = mevcutListe;
                    }
                    string puId = Str(t, "id");
                    bool varMi = false;
                    foreach (JObject m in mevcutListe)
                        if (string.Equals(Str(m, "id"), puId, StringComparison.OrdinalIgnoreCase)) { varMi = true; break; }
                    if (!varMi) mevcutListe.Add((JObject)t);
                }
                _urunBirimleriYuklendi = true;
            }
        }

        /// <summary>Urun + birim adi icin ProductUnit id'si (bulunamazsa urunun ana birimi).</summary>
        string UrunBirimId(string urunId, string birimAdi)
        {
            string anahtar = urunId.ToLowerInvariant();
            List<JObject> liste = null;
            lock (_sozlukKilit)
            {
                if (_urunBirimleri != null)
                    _urunBirimleri.TryGetValue(anahtar, out liste);
            }
            if (liste == null || liste.Count == 0)
            {
                if (!_urunBirimleriYuklendi)
                {
                    UrunBirimleriniYukle();
                    lock (_sozlukKilit) { _urunBirimleri.TryGetValue(anahtar, out liste); }
                }
                else if (!_urunBirimleriYenilendi)
                {
                    _urunBirimleriYenilendi = true;
                    UrunBirimleriniYukle();
                    lock (_sozlukKilit) { _urunBirimleri.TryGetValue(anahtar, out liste); }
                }
            }
            if (liste == null || liste.Count == 0) return null;

            string birimId = BirimId(birimAdi, false);
            if (birimId != null)
                foreach (JObject o in liste)
                    if (Str(o, "unitId").ToLowerInvariant() == birimId.ToLowerInvariant()) return Str(o, "id");
            foreach (JObject o in liste)
            {
                JToken ana = o["isMainUnit"];
                if (ana != null && ana.Type == JTokenType.Boolean && (bool)ana) return Str(o, "id");
            }
            return Str(liste[0], "id");
        }

        /// <summary>Secili isletmeye (BusinessId) ait varsayilan subeyi getirir; yoksa genel listeden bulur.</summary>
        public string VarsayilanSubeId(out string subeAdi)
        {
            subeAdi = "";
            if (IsletmeId.Length > 0)
            {
                JArray isSubeleri = Dizi(GetJson("/api/branches/getlistbybusinessid?businessId=" + IsletmeId));
                JToken secilen = null;
                foreach (JToken b in isSubeleri)
                {
                    if (secilen == null) secilen = b;
                    if (Norm(Str(b, "name")).Contains("MERKEZ")) { secilen = b; break; }
                }
                if (secilen != null && Str(secilen, "id").Length > 0)
                {
                    subeAdi = Str(secilen, "name");
                    return Str(secilen, "id");
                }
            }
            string yedek = _api.GetDefaultBranchId();
            subeAdi = _api.CurrentBranchName ?? "";
            return yedek;
        }

        // =====================================================================
        //  DEPOLAR, SUBELER & KASALAR, FIRMALAR
        // =====================================================================
        /// <summary>dt kolonlari: KOD, ADRES, STATUS</summary>
        public ApiAktarimSonuc DepoAktar(DataTable dt, bool isletmeyeBagla)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak depo bulunamadi.", 0);
                return sonuc;
            }

            Dictionary<string, JObject> mevcut = new Dictionary<string, JObject>();
            foreach (JToken t in Dizi(GetJson("/api/Warehouses/getall")))
            {
                string ad = Norm(Str(t, "name"));
                string id = Str(t, "id");
                if (ad.Length > 0 && id.Length > 0 && !mevcut.ContainsKey(ad)) mevcut[ad] = (JObject)t;
            }

            int sira = 0;
            foreach (DataRow r in dt.Rows)
            {
                sira++;
                _ilerleme(sira, dt.Rows.Count);
                string kod = S(r, "KOD");
                if (kod.Length == 0) continue;

                string normKod = Norm(kod);
                JObject mevcutKayit;
                if (mevcut.TryGetValue(normKod, out mevcutKayit))
                {
                    string yeniAdres = S(r, "ADRES");
                    bool yeniDurum = B(r, "STATUS", true);
                    bool mDurum = mevcutKayit["status"] == null || mevcutKayit["status"].Type != JTokenType.Boolean || (bool)mevcutKayit["status"];
                    if ((yeniAdres.Length == 0 || Str(mevcutKayit, "address") == yeniAdres) && mDurum == yeniDurum)
                    {
                        sonuc.Atlanan++;
                        continue;
                    }

                    JObject ug = (JObject)mevcutKayit.DeepClone();
                    ug["Id"] = Str(mevcutKayit, "id");
                    ug["Name"] = kod;
                    if (string.IsNullOrEmpty(Str(ug, "groupCode")) && string.IsNullOrEmpty(Str(ug, "GroupCode")))
                        ug["GroupCode"] = "1";
                    if (yeniAdres.Length > 0) ug["address"] = yeniAdres;
                    ug["status"] = yeniDurum;

                    ForzaApiResponse ur = PostJson("/api/Warehouses/update", ug);
                    if (ur.Success)
                    {
                        sonuc.Guncellenen++;
                        Log(string.Format("  🔄 [API] Depo guncellendi: {0}", kod), 1);
                    }
                    else
                    {
                        sonuc.Atlanan++;
                        Log(string.Format("  ℹ️ [API] Depo zaten kayitli, atlandi: {0}", kod), 0);
                    }
                    continue;
                }

                JObject g = new JObject();
                g["name"] = kod;
                g["groupCode"] = "1";
                g["address"] = S(r, "ADRES");
                g["status"] = B(r, "STATUS", true);

                ForzaApiResponse yanit = PostJson("/api/Warehouses/add", g);
                string hata = yanit.ErrorMessage ?? yanit.ResponseBody;
                if (yanit.Success)
                {
                    sonuc.Basarili++;
                    string yeniId = "";
                    try
                    {
                        JObject y = JObject.Parse(yanit.ResponseBody);
                        yeniId = Str(y["data"], "id");
                    }
                    catch { }
                    JObject yeniNesne = new JObject();
                    yeniNesne["id"] = yeniId;
                    yeniNesne["name"] = kod;
                    yeniNesne["groupCode"] = "1";
                    mevcut[normKod] = yeniNesne;
                    Log(string.Format("  ✅ [API] Depo aktarildi: {0}", kod), 1);

                    if (isletmeyeBagla && IsletmeId.Length > 0 && yeniId.Length > 0)
                    {
                        JObject bw = new JObject();
                        bw["BusinessId"] = IsletmeId;
                        bw["WarehouseId"] = yeniId;
                        bw["IsDefault"] = false;
                        PostJson("/api/BusinessWarehouses/add", bw);
                    }
                }
                else if (ZatenKayitliMi(hata))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ℹ️ [API] Depo zaten kayitli, atlandi: {0}", kod), 0);
                }
                else
                {
                    sonuc.Hatali++;
                    Log(string.Format("  ⚠️ [API] Depo aktarilamadi: {0} (HTTP {1}) - {2}", kod, yanit.StatusCode, Kisa(hata, 250)), 3);
                    _dosyaLog("HATA Depo " + kod + ": " + hata, "DepolarLog");
                }
            }
            return sonuc;
        }

        /// <summary>dt kolonlari: KOD (SubeAdi), DEPOADI (KasaAdi)</summary>
        public ApiAktarimSonuc SubeKasaAktar(DataTable dt)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak sube/kasa bulunamadi.", 0);
                return sonuc;
            }

            Dictionary<string, JObject> mevcutSubeler = new Dictionary<string, JObject>();
            foreach (JToken t in Dizi(GetJson("/api/Branches/getall")))
            {
                string ad = Norm(Str(t, "name"));
                string id = Str(t, "id");
                if (ad.Length > 0 && id.Length > 0 && !mevcutSubeler.ContainsKey(ad)) mevcutSubeler[ad] = (JObject)t;
            }

            Dictionary<string, JObject> mevcutKasalar = new Dictionary<string, JObject>();
            foreach (JToken t in Dizi(GetJson("/api/Cashiers/getall")))
            {
                string ad = Norm(Str(t, "name"));
                string id = Str(t, "id");
                if (ad.Length > 0 && id.Length > 0 && !mevcutKasalar.ContainsKey(ad)) mevcutKasalar[ad] = (JObject)t;
            }

            // Ayni satirlarda tekrar eden sube veya kasa adlarini tekillestir
            HashSet<string> islenenSubeler = new HashSet<string>();
            HashSet<string> islenenKasalar = new HashSet<string>();

            int sira = 0;
            foreach (DataRow r in dt.Rows)
            {
                sira++;
                _ilerleme(sira, dt.Rows.Count);
                string subeAdi = S(r, "KOD");
                string kasaAdi = S(r, "DEPOADI");

                if (subeAdi.Length > 0 && islenenSubeler.Add(Norm(subeAdi)))
                {
                    JObject mevcutSube;
                    if (mevcutSubeler.TryGetValue(Norm(subeAdi), out mevcutSube))
                    {
                        bool mSt = mevcutSube["status"] != null && mevcutSube["status"].Type == JTokenType.Boolean && (bool)mevcutSube["status"];
                        if (mSt)
                        {
                            sonuc.Atlanan++;
                        }
                        else
                        {
                            JObject ug = (JObject)mevcutSube.DeepClone();
                            ug["Id"] = Str(mevcutSube, "id");
                            ug["Name"] = subeAdi;
                            ug["status"] = true;
                            ForzaApiResponse ur = PostJson("/api/branches/update", ug);
                            if (ur.Success)
                            {
                                sonuc.Guncellenen++;
                                Log(string.Format("  🔄 [API] Sube guncellendi: {0}", subeAdi), 1);
                            }
                            else
                            {
                                sonuc.Atlanan++;
                                Log(string.Format("  ℹ️ [API] Sube zaten kayitli, atlandi: {0}", subeAdi), 0);
                            }
                        }
                    }
                    else
                    {
                        JObject sb = new JObject();
                        sb["name"] = subeAdi;
                        sb["status"] = true;
                        ForzaApiResponse rs = PostJson("/api/branches/add", sb);
                        string hs = rs.ErrorMessage ?? rs.ResponseBody;
                        if (rs.Success)
                        {
                            sonuc.Basarili++;
                            string yeniSubeId = "";
                            try { yeniSubeId = Str(JObject.Parse(rs.ResponseBody)["data"], "id"); } catch { }
                            JObject ys = new JObject();
                            ys["id"] = yeniSubeId;
                            ys["name"] = subeAdi;
                            mevcutSubeler[Norm(subeAdi)] = ys;
                            Log(string.Format("  ✅ [API] Sube aktarildi: {0}", subeAdi), 1);
                            if (IsletmeId.Length > 0 && yeniSubeId.Length > 0)
                            {
                                JObject bb = new JObject();
                                bb["BusinessId"] = IsletmeId;
                                bb["BranchId"] = yeniSubeId;
                                bb["IsDefault"] = false;
                                PostJson("/api/BusinessBranches/Add", bb);
                            }
                        }
                        else if (ZatenKayitliMi(hs))
                        {
                            sonuc.Atlanan++;
                            Log(string.Format("  ℹ️ [API] Sube zaten kayitli (gizli/pasif kayit), atlandi: {0}", subeAdi), 0);
                        }
                        else
                        {
                            sonuc.Hatali++;
                            Log(string.Format("  ⚠️ [API] Sube aktarilamadi: {0} (HTTP {1}) - {2}", subeAdi, rs.StatusCode, Kisa(hs, 250)), 3);
                            _dosyaLog("HATA Sube " + subeAdi + ": " + hs, "SubeKasaLog");
                        }
                    }
                }

                if (kasaAdi.Length > 0 && islenenKasalar.Add(Norm(kasaAdi)))
                {
                    JObject mevcutKasa;
                    if (mevcutKasalar.TryGetValue(Norm(kasaAdi), out mevcutKasa))
                    {
                        bool mSt = mevcutKasa["status"] != null && mevcutKasa["status"].Type == JTokenType.Boolean && (bool)mevcutKasa["status"];
                        if (mSt)
                        {
                            sonuc.Atlanan++;
                        }
                        else
                        {
                            JObject ug = (JObject)mevcutKasa.DeepClone();
                            ug["Id"] = Str(mevcutKasa, "id");
                            ug["Name"] = kasaAdi;
                            ug["Status"] = true;
                            ForzaApiResponse ur = PostJson("/api/Cashiers/update", ug);
                            if (ur.Success)
                            {
                                sonuc.Guncellenen++;
                                Log(string.Format("  🔄 [API] Kasa guncellendi: {0}", kasaAdi), 1);
                            }
                            else
                            {
                                sonuc.Atlanan++;
                                Log(string.Format("  ℹ️ [API] Kasa zaten kayitli, atlandi: {0}", kasaAdi), 0);
                            }
                        }
                    }
                    else
                    {
                        JObject ks = new JObject();
                        ks["Name"] = kasaAdi;
                        ks["Status"] = true;
                        ForzaApiResponse rk = PostJson("/api/Cashiers/add", ks);
                        string hk = rk.ErrorMessage ?? rk.ResponseBody;
                        if (rk.Success)
                        {
                            sonuc.Basarili++;
                            JObject yk = new JObject();
                            yk["name"] = kasaAdi;
                            mevcutKasalar[Norm(kasaAdi)] = yk;
                            Log(string.Format("  ✅ [API] Kasa aktarildi: {0}", kasaAdi), 1);
                        }
                        else if (ZatenKayitliMi(hk))
                        {
                            sonuc.Atlanan++;
                            Log(string.Format("  ℹ️ [API] Kasa zaten kayitli, atlandi: {0}", kasaAdi), 0);
                        }
                        else
                        {
                            sonuc.Hatali++;
                            Log(string.Format("  ⚠️ [API] Kasa aktarilamadi: {0} (HTTP {1}) - {2}", kasaAdi, rk.StatusCode, Kisa(hk, 250)), 3);
                            _dosyaLog("HATA Kasa " + kasaAdi + ": " + hk, "SubeKasaLog");
                        }
                    }
                }
            }
            return sonuc;
        }

        /// <summary>dt kolonlari: KOD, DEPOADI (FirmaAdi)</summary>
        public ApiAktarimSonuc FirmaAktar(DataTable dt)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0) return sonuc;

            HashSet<string> mevcut = new HashSet<string>();
            JToken t = GetJson("/api/Businesses/getlist?pageNumber=1&viewCount=500&filterParameters=" + Uri.EscapeDataString("{\"andOp\":[],\"orOp\":[]}") + "&orderParameters=[]&search=");
            foreach (JToken b in Dizi(t, "businesses"))
            {
                string kod = Norm(Str(b, "code"));
                string ad = Norm(Str(b, "name"));
                if (kod.Length > 0) mevcut.Add(kod);
                if (ad.Length > 0) mevcut.Add(ad);
            }

            int sira = 0;
            foreach (DataRow r in dt.Rows)
            {
                sira++;
                _ilerleme(sira, dt.Rows.Count);
                string kod = S(r, "KOD");
                string ad = S(r, "DEPOADI");
                if (kod.Length == 0) continue;

                if (mevcut.Contains(Norm(kod)) || (ad.Length > 0 && mevcut.Contains(Norm(ad))))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ℹ️ [API] Firma zaten kayitli, atlandi: {0}", kod), 0);
                    continue;
                }

                ForzaApiResponse yanit = _api.AddBusiness(ad.Length > 0 ? ad : kod, kod);
                string hata = yanit.ErrorMessage ?? yanit.ResponseBody;
                if (yanit.Success)
                {
                    sonuc.Basarili++;
                    mevcut.Add(Norm(kod));
                    Log(string.Format("  ✅ [API] Firma aktarildi: {0} - {1}", kod, ad), 1);
                }
                else if (ZatenKayitliMi(hata))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ℹ️ [API] Firma zaten kayitli, atlandi: {0}", kod), 0);
                }
                else
                {
                    sonuc.Hatali++;
                    Log(string.Format("  ⚠️ [API] Firma aktarilamadi: {0} (HTTP {1}) - {2}", kod, yanit.StatusCode, Kisa(hata, 250)), 3);
                }
            }
            return sonuc;
        }

        // =====================================================================
        //  BANKALAR
        // =====================================================================
        /// <summary>dt kolonlari: KOD, ADI, IBAN, HESAPNO, STATUS</summary>
        public ApiAktarimSonuc BankaAktar(DataTable dt)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak banka bulunamadi.", 0);
                return sonuc;
            }

            string hedefIsletmeId = IsletmeId;

            // Mevcut banka hesaplarini yalnizca hedef Forza firmasina (businessId) veya genel (BosGuid) hesaba gore onbellege al
            Dictionary<string, JObject> mevcut = new Dictionary<string, JObject>();
            foreach (JToken t in Dizi(GetJson("/api/bankAccounts/getall")))
            {
                JToken st = ((JObject)t)["status"];
                if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                string ad = Norm(Str(t, "bankAccountName"));
                string id = Str(t, "id");
                if (ad.Length == 0 || id.Length == 0) continue;

                string bBiz = Str(t, "businessId").ToLowerInvariant();
                bool ayniIsletme = (hedefIsletmeId.Length > 0 && bBiz == hedefIsletmeId.ToLowerInvariant());
                bool genelHesap = (bBiz.Length == 0 || bBiz == BosGuid);
                if (!ayniIsletme && !genelHesap) continue;

                // Ayni isimde hem genel hem hedef firmaya ozel hesap varsa hedef firmaya ozel olani tercih et
                if (!mevcut.ContainsKey(ad) || ayniIsletme)
                    mevcut[ad] = (JObject)t;
            }

            // Varsayilan banka subesi ve hesap tipini YALNIZCA yeni eklenecek banka varsa yukle (2 MB BankBranches/getall tasarrufu)
            bool yeniBankaVar = false;
            foreach (DataRow r in dt.Rows)
            {
                string k = S(r, "KOD");
                if (k.Length > 0 && !mevcut.ContainsKey(Norm(k))) { yeniBankaVar = true; break; }
            }

            if (yeniBankaVar)
            {
                if (string.IsNullOrEmpty(_varsayilanBankaSubeId))
                {
                    _varsayilanBankaSubeId = BosGuid;
                    JArray subeler = Dizi(GetJson("/api/BankBranches/getall"));
                    foreach (JToken t in subeler)
                    {
                        if (Str(t, "id").ToLowerInvariant() == "7fd3029a-ae0d-43a7-8791-005ba24fcb4b") { _varsayilanBankaSubeId = Str(t, "id"); break; }
                    }
                    if (_varsayilanBankaSubeId == BosGuid && subeler.Count > 0) _varsayilanBankaSubeId = Str(subeler[0], "id");
                }
                if (string.IsNullOrEmpty(_varsayilanBankaHesapTipiId))
                {
                    _varsayilanBankaHesapTipiId = BosGuid;
                    JArray tipler = Dizi(GetJson("/api/bankaccounttypes/getall"));
                    foreach (JToken t in tipler)
                    {
                        if (Str(t, "id").ToLowerInvariant() == "6b000522-1ec7-4aaf-b030-08da9ca021cd") { _varsayilanBankaHesapTipiId = Str(t, "id"); break; }
                    }
                    if (_varsayilanBankaHesapTipiId == BosGuid && tipler.Count > 0) _varsayilanBankaHesapTipiId = Str(tipler[0], "id");
                }
            }
            string bankaSubeId = _varsayilanBankaSubeId ?? BosGuid;
            string hesapTipiId = _varsayilanBankaHesapTipiId ?? BosGuid;

            string paraId = ParaBirimiId("TL");
            int sira = 0;
            foreach (DataRow r in dt.Rows)
            {
                sira++;
                _ilerleme(sira, dt.Rows.Count);
                string kod = S(r, "KOD");
                if (kod.Length == 0) continue;

                JObject mevcutBanka;
                if (mevcut.TryGetValue(Norm(kod), out mevcutBanka))
                {
                    string iban = S(r, "IBAN");
                    string hesapNo = S(r, "HESAPNO");
                    bool ibanAyni = (iban.Length == 0 || Str(mevcutBanka, "iban") == iban);
                    bool hesapAyni = (hesapNo.Length == 0 || Str(mevcutBanka, "accountNumber") == hesapNo);
                    if (ibanAyni && hesapAyni)
                    {
                        sonuc.Atlanan++;
                        continue;
                    }

                    JObject ug = (JObject)mevcutBanka.DeepClone();
                    ug["id"] = Str(mevcutBanka, "id");
                    ug["BankAccountName"] = kod;
                    if (iban.Length > 0) ug["iban"] = iban;
                    if (hesapNo.Length > 0) ug["accountNumber"] = hesapNo;

                    ForzaApiResponse ur = PostJson("/api/bankAccounts/update", ug);
                    if (ur.Success)
                    {
                        sonuc.Guncellenen++;
                        Log(string.Format("  🔄 [API] Banka guncellendi: {0}", kod), 1);
                    }
                    else
                    {
                        sonuc.Atlanan++;
                        Log(string.Format("  ℹ️ [API] Banka zaten kayitli, atlandi: {0}", kod), 0);
                    }
                    continue;
                }

                JObject b = new JObject();
                b["customerId"] = BosGuid;
                b["businessId"] = IsletmeId.Length > 0 ? IsletmeId : BosGuid;
                b["currencyUnitId"] = paraId;
                b["bankBranchId"] = bankaSubeId;
                b["iban"] = S(r, "IBAN");
                b["accountNumber"] = S(r, "HESAPNO");
                b["BankAccountName"] = kod;
                b["OpenDate"] = "0001-01-01T00:00:00";
                b["TotalBalance"] = 0;
                b["TotalCreditCardBalance"] = 0;
                b["TotalCreditBalance"] = 0;
                b["BlockBalanceLimit"] = 0;
                b["BlockCreditLimit"] = 0;
                b["IntegratorId"] = BosGuid;
                b["BankAccountTypeId"] = hesapTipiId;

                ForzaApiResponse yanit = PostJson("/api/bankAccounts/add", b);
                string hata = yanit.ErrorMessage ?? yanit.ResponseBody;
                if (yanit.Success)
                {
                    sonuc.Basarili++;
                    mevcut[Norm(kod)] = b;
                    Log(string.Format("  ✅ [API] Banka aktarildi: {0}", kod), 1);
                }
                else if (ZatenKayitliMi(hata))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ℹ️ [API] Banka zaten kayitli, atlandi: {0}", kod), 0);
                }
                else
                {
                    sonuc.Hatali++;
                    Log(string.Format("  ⚠️ [API] Banka aktarilamadi: {0} (HTTP {1}) - {2}", kod, yanit.StatusCode, Kisa(hata, 300)), 3);
                    _dosyaLog("HATA " + kod + ": " + yanit.ResponseBody, "BankaApiLog");
                }
            }
            return sonuc;
        }

        // =====================================================================
        //  BELGELER
        // =====================================================================
        /// <summary>Vega belge tipi -> Forza belge cinsi ve Vega tablo adi.</summary>
        public class BelgeTipiBilgi
        {
            public int JoinType;
            public string KisaAd;
            public string Tablo;
            public string FiyatKolonu;
            public bool SiparisMi;
            public BelgeTipiBilgi(int j, string k, string t, string f, bool s)
            {
                JoinType = j; KisaAd = k; Tablo = t; FiyatKolonu = f; SiparisMi = s;
            }
        }

        static readonly Dictionary<int, BelgeTipiBilgi> BelgeTipleri = new Dictionary<int, BelgeTipiBilgi>
        {
            { 11, new BelgeTipiBilgi(4, "CarÇık", "TBLCARCIK", "FIYATI", false) },
            { 12, new BelgeTipiBilgi(4, "CarÇıkİade", "TBLCARCIKIADE", "FIYATI", false) },
            { 13, new BelgeTipiBilgi(4, "CarGir", "TBLCARGIR", "FIYATI", false) },
            { 18, new BelgeTipiBilgi(4, "EvrDevGir", "TBLCARGIR", "FIYATI", false) },
            { 19, new BelgeTipiBilgi(4, "EvrDevCik", "TBLCARCIK", "FIYATI", false) },
            { 14, new BelgeTipiBilgi(4, "CarGirİade", "TBLCARGIRIADE", "FIYATI", false) },
            { 93, new BelgeTipiBilgi(77, "SayGir", "TBLSAYIMGIRIS", "AFIYATI", false) },
            { 94, new BelgeTipiBilgi(77, "SayÇık", "TBLSAYIMCIKIS", "FIYATI", false) },
            { 165, new BelgeTipiBilgi(86, "GidFat", "TBLALFAT", "AFIYATI", false) },
            { 21, new BelgeTipiBilgi(3, "SatFat", "TBLSATFAT", "FIYATI", false) },
            { 31, new BelgeTipiBilgi(3, "SatFat", "TBLSATFAT", "FIYATI", false) },
            { 46, new BelgeTipiBilgi(3, "SatFat", "TBLSATFAT", "FIYATI", false) },
            { 22, new BelgeTipiBilgi(3, "Alİade", "TBLALFAT", "FIYATI", false) },
            { 20, new BelgeTipiBilgi(3, "AlFat", "TBLALFAT", "AFIYATI", false) },
            { 30, new BelgeTipiBilgi(3, "AlFat", "TBLALFAT", "AFIYATI", false) },
            { 45, new BelgeTipiBilgi(3, "AlFat", "TBLALFAT", "AFIYATI", false) },
            { 23, new BelgeTipiBilgi(3, "SatIade", "TBLSATFAT", "AFIYATI", false) },
            { 26, new BelgeTipiBilgi(2, "Alİrs", "TBLALIRS", "AFIYATI", false) },
            { 27, new BelgeTipiBilgi(2, "Satİrs", "TBLSATIRS", "FIYATI", false) },
            { 28, new BelgeTipiBilgi(2, "Satİrsİade", "TBLALIRS", "AFIYATI", false) },
            { 29, new BelgeTipiBilgi(2, "Alİrsİade", "TBLSATIRS", "FIYATI", false) },
            { 32, new BelgeTipiBilgi(1, "StkGir", "TBLSTKGIR", "AFIYATI", false) },
            { 103, new BelgeTipiBilgi(4, "DevGir", "TBLSTKGIR", "AFIYATI", false) },
            { 104, new BelgeTipiBilgi(4, "DevÇık", "TBLSTKCIK", "FIYATI", false) },
            { 33, new BelgeTipiBilgi(1, "StkÇık", "TBLSTKCIK", "FIYATI", false) },
            { 34, new BelgeTipiBilgi(1, "StkGirİade", "TBLSTKGIR", "AFIYATI", false) },
            { 35, new BelgeTipiBilgi(1, "StkÇıkİade", "TBLSTKCIK", "FIYATI", false) },
            { 96, new BelgeTipiBilgi(88, "ÜrGir", "TBLS", "FIYATI", false) },
            { 97, new BelgeTipiBilgi(88, "ÜrÇık", "TBLS", "FIYATI", false) },
            { 101, new BelgeTipiBilgi(1, "PosFiş", "TBLSATFAT", "FIYATI", false) },
            { 102, new BelgeTipiBilgi(1, "PosIade", "TBLSATFAT", "FIYATI", false) },
            { 60, new BelgeTipiBilgi(8, "AlSip", "TBLALSIP", "FIYATI", true) },
            { 158, new BelgeTipiBilgi(8, "AlSip", "TBLALSIP", "FIYATI", true) },
            { 24, new BelgeTipiBilgi(8, "ProSip", "TBLPROFAT", "FIYATI", true) },
            { 61, new BelgeTipiBilgi(8, "VerSip", "TBLVERSIP", "AFIYATI", true) }
        };

        public static BelgeTipiBilgi BelgeTipiGetir(int vegaBelgeTipi)
        {
            BelgeTipiBilgi b;
            return BelgeTipleri.TryGetValue(vegaBelgeTipi, out b) ? b : null;
        }

        string BelgeCinsiId(BelgeTipiBilgi bilgi)
        {
            if (_belgeTipleri == null)
            {
                _belgeTipleri = new List<JObject>();
                foreach (JToken t in Dizi(GetJson("/api/DocumentTypes/getall")))
                    _belgeTipleri.Add((JObject)t);
            }
            foreach (JObject t in _belgeTipleri)
            {
                int join = 0;
                int.TryParse(Str(t, "joinType"), out join);
                if (join == bilgi.JoinType && Norm(Str(t, "shortName")) == Norm(bilgi.KisaAd)) return Str(t, "id");
            }
            return null;
        }

        string BelgeCinsiAdiIdBul(string ad)
        {
            if (_belgeCinsleri == null) _belgeCinsleri = AdIdSozlugu("/api/DocumentKinds/getall", "name");
            string id;
            if (string.IsNullOrEmpty(ad)) return BosGuid;
            if (_belgeCinsleri.TryGetValue(Norm(ad), out id)) return id;
            JObject g = new JObject();
            g["Name"] = ad;
            ForzaApiResponse r = PostJson("/api/DocumentKinds/add", g);
            if (r.Success)
            {
                _belgeCinsleri = AdIdSozlugu("/api/DocumentKinds/getall", "name");
                if (_belgeCinsleri.TryGetValue(Norm(ad), out id)) return id;
            }
            return BosGuid;
        }

        string KdvIstisnaId(string kod)
        {
            if (string.IsNullOrEmpty(kod)) return BosGuid;
            if (_kdvIstisna == null)
            {
                _kdvIstisna = new Dictionary<string, string>();
                foreach (JToken t in Dizi(GetJson("/api/ValueAddedTaxExemptionRates/getall")))
                {
                    string k = Norm(Str(t, "code")), id = Str(t, "id");
                    if (k.Length > 0 && id.Length > 0 && !_kdvIstisna.ContainsKey(k)) _kdvIstisna[k] = id;
                }
            }
            string sonuc;
            return _kdvIstisna.TryGetValue(Norm(kod), out sonuc) ? sonuc : BosGuid;
        }

        string AdlaId(ref Dictionary<string, string> sozluk, string endpoint, string ad)
        {
            if (sozluk == null) sozluk = AdIdSozlugu(endpoint, "name");
            string id;
            if (!string.IsNullOrEmpty(ad) && sozluk.TryGetValue(Norm(ad), out id)) return id;
            // MERKEZ ya da ilk kayit
            if (sozluk.TryGetValue("MERKEZ", out id)) return id;
            foreach (KeyValuePair<string, string> kv in sozluk) return kv.Value;
            return BosGuid;
        }

        /// <summary>
        /// Belge basliklarini Forza'ya gonderir. Basarili (veya zaten var olan) her belge icin onBasarili cagrilir
        /// (Vega'da FORZA=1 isaretlemek icin).
        /// vegaSorgu: Vega (kaynak) veritabaninda SELECT calistirir.
        /// </summary>
        public ApiAktarimSonuc BelgeAktar(List<BelgeClasss.Succe> belgeler, string vegaDb, string firma, string donem,
            Func<string, DataTable> vegaSorgu, Action<BelgeClasss.Succe, BelgeTipiBilgi> onBasarili)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (belgeler == null || belgeler.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak belge bulunamadi.", 0);
                return sonuc;
            }

            if (IsletmeId.Length == 0) Log("  ⚠️ [API] Isletme (businessId) bulunamadi, belgeler isletmesiz gonderilecek.", 2);
            string kullaniciId = KullaniciId;
            if (kullaniciId.Length == 0) kullaniciId = BosGuid;

            // Musterileri toplu cozumle
            List<string> musteriNolari = new List<string>();
            foreach (BelgeClasss.Succe b in belgeler)
                if (!string.IsNullOrEmpty(b.FIRMAKODU) && !musteriNolari.Contains(b.FIRMAKODU)) musteriNolari.Add(b.FIRMAKODU);
            MusterileriGetir(musteriNolari);

            // Mevcut belge kontrolu (ayni tip + numara + cari + gun)
            HashSet<string> mevcut = MevcutBelgeler(belgeler);

            int sira = 0;
            foreach (BelgeClasss.Succe b in belgeler)
            {
                sira++;
                _ilerleme(sira, belgeler.Count);

                BelgeTipiBilgi bilgi = BelgeTipiGetir(b.BELGETIPI);
                string belgeAdi = string.Format("{0} (tip {1}, no {2})", b.FIRMAKODU, b.BELGETIPI, b.BELGENO);
                if (bilgi == null)
                {
                    Log(string.Format("  ⚠️ [API] Desteklenmeyen belge tipi {0}: {1}", b.BELGETIPI, b.BELGENO), 2);
                    _dosyaLog("Belge Tipi:" + b.BELGETIPI + " No:" + b.BELGENO, "AktarilmayanBelgeler");
                    sonuc.Atlanan++;
                    continue;
                }

                string belgeCinsi = BelgeCinsiId(bilgi);
                if (belgeCinsi == null)
                {
                    Log(string.Format("  ⚠️ [API] Forza'da '{0}' belge cinsi (joinType {1}) tanimli degil: {2}", bilgi.KisaAd, bilgi.JoinType, b.BELGENO), 2);
                    _dosyaLog("Belge cinsi yok:" + bilgi.KisaAd + " No:" + b.BELGENO, "AktarilmayanBelgeler");
                    sonuc.Atlanan++;
                    continue;
                }

                string musteriNo = Norm(b.FIRMAKODU);
                string musteriId = BosGuid, adresId = BosGuid;
                if (musteriNo.Length > 0)
                {
                    if (!_musteriIdleri.TryGetValue(musteriNo, out musteriId))
                    {
                        Log(string.Format("  ⚠️ [API] Cari Forza'da yok: {0} (belge {1})", b.FIRMAKODU, b.BELGENO), 2);
                        _dosyaLog("Cari Yok:" + b.FIRMAKODU + " Belge:" + b.BELGENO, "AktarilmayanBelgeler");
                        sonuc.Atlanan++;
                        continue;
                    }
                    string a;
                    if (_musteriAdresIdleri.TryGetValue(musteriNo, out a)) adresId = a;
                }

                string anahtar = BelgeAnahtari(belgeCinsi, b.BELGENO, b.FIRMAKODU, b.TARIH);
                if (mevcut.Contains(anahtar))
                {
                    sonuc.Atlanan++;
                    continue;
                }

                // Satirlar
                DataTable satirTablosu = SatirlariGetir(vegaSorgu, vegaDb, firma, donem, bilgi, b.IND);
                List<JObject> satirlar;
                string eksik;
                if (!SatirlariHazirla(satirTablosu, b, bilgi, out satirlar, out eksik))
                {
                    Log(string.Format("  ⚠️ [API] Belge aktarilamadi (Forza'da olmayan stok: {0}): {1}", eksik, belgeAdi), 2);
                    _dosyaLog("Stok Yok:" + eksik + " Belge:" + b.BELGENO + " Cari:" + b.FIRMAKODU, "AktarilmayanBelgeler");
                    sonuc.Hatali++;
                    continue;
                }
                if (satirlar.Count == 0)
                {
                    Log(string.Format("  ⚠️ [API] Belgenin aktarilabilir satiri yok: {0}", belgeAdi), 2);
                    sonuc.Atlanan++;
                    continue;
                }

                string subeAdiDef;
                string subeId = VarsayilanSubeId(out subeAdiDef);
                if (!string.IsNullOrEmpty(b.OZELKOD1))
                {
                    string sbBul = AdlaId(ref _subeler, "/api/Branches/getall", b.OZELKOD1);
                    if (!string.IsNullOrEmpty(sbBul) && sbBul != BosGuid) subeId = sbBul;
                }
                if (string.IsNullOrEmpty(subeId)) subeId = AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
                string kasaId = AdlaId(ref _kasalar, "/api/Cashiers/getall", b.OZELKOD2);
                string depoId = DepoIdGetirVeyaOlustur(b.DEPOKODU);
                string paraId = ParaBirimiId(b.PARABIRIMI);

                JObject baslik = BelgeBasligi(b, belgeCinsi, musteriId, adresId, subeId, kasaId, depoId, kullaniciId, paraId);
                if (musteriNo.Length > 0 && _musteriNesneleri != null)
                {
                    JObject mObj;
                    if (_musteriNesneleri.TryGetValue(musteriNo, out mObj) && mObj != null && Str(mObj, "name").Length > 0)
                        baslik["customerName"] = Kisalt(Str(mObj, "name"), 150);
                }
                bool ok;
                string hataMetni = "";
                if (bilgi.SiparisMi) ok = SiparisGonder(baslik, satirlar, out hataMetni);
                else ok = BelgeGonder(baslik, satirlar, out hataMetni);

                if (ok)
                {
                    sonuc.Basarili++;
                    mevcut.Add(anahtar);
                    if (onBasarili != null) onBasarili(b, bilgi);
                    if (sonuc.Basarili % 25 == 0 || belgeler.Count < 30)
                        Log(string.Format("  ✅ [API] Belge aktarildi: {0} ({1} satir)", belgeAdi, satirlar.Count), 1);
                }
                else
                {
                    sonuc.Hatali++;
                    Log(string.Format("  ⚠️ [API] Belge aktarilamadi: {0} - {1}", belgeAdi, Kisa(hataMetni, 300)), 3);
                    _dosyaLog("HATA " + belgeAdi + ": " + hataMetni, "BelgelerApiLog");
                }
            }
            return sonuc;
        }

        static string BelgeAnahtari(string belgeCinsi, string numara, string musteriNo, DateTime tarih)
        {
            return belgeCinsi.ToLowerInvariant() + "|" + Norm(numara) + "|" + Norm(musteriNo) + "|" + tarih.ToString("yyyyMMdd");
        }

        HashSet<string> MevcutBelgeler(List<BelgeClasss.Succe> belgeler)
        {
            HashSet<string> sonuc = new HashSet<string>();
            List<string> numaralar = new List<string>();
            foreach (BelgeClasss.Succe b in belgeler)
                if (!string.IsNullOrEmpty(b.BELGENO) && !numaralar.Contains(b.BELGENO)) numaralar.Add(b.BELGENO);

            for (int i = 0; i < numaralar.Count; i += SorguPaketBoyutu)
            {
                List<string> paket = numaralar.Skip(i).Take(SorguPaketBoyutu).ToList();
                string filtreStr = FiltreIn("number", paket);
                foreach (string ep in new string[] { "/api/Documents/getalldocuments", "/api/Documents/getalldocumentsstockvouchers" })
                {
                    string url = ep + "?pageNumber=1&viewCount=2000&filterParameters=" + filtreStr + "&orderParameters=[]&search=";
                    JToken t = GetJson(url);
                    foreach (JToken d in Dizi(t, "documents"))
                    {
                        JToken st = ((JObject)d)["status"];
                        if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                        DateTime tarih;
                        DateTime.TryParse(Str(d, "date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out tarih);
                        sonuc.Add(BelgeAnahtari(Str(d, "documentTypeId"), Str(d, "number"), Str(d, "customerNumber"), tarih));
                    }
                }
            }
            return sonuc;
        }

        DataTable SatirlariGetir(Func<string, DataTable> vegaSorgu, string vegaDb, string firma, string donem, BelgeTipiBilgi bilgi, int evrakNo)
        {
            string tablo = vegaDb + ".." + firma + donem + bilgi.Tablo + "HAREKET";
            string stoklar = vegaDb + ".." + firma + "TBLSTOKLAR";
            string birimler = vegaDb + ".." + firma + "TBLBIRIMLEREX";
            string fiyat = bilgi.FiyatKolonu;
            string sql =
                "SELECT ISNULL(HR.SATIRNO,0) AS SATIRNO, REPLACE(ST.STOKKODU,CHAR(39),'') AS STOKKODU, " +
                "ISNULL(HR.MALINCINSI,'') AS MALINCINSI, ISNULL(CAST(HR.ACIKLAMA AS NVARCHAR(1000)),'') AS ACIKLAMA, " +
                "ISNULL(HR.STOKTIPI,0) AS STOKTIPI, ISNULL(HR.MIKTAR,0) AS MIKTAR, ISNULL(BR.BIRIMADI,'ADET') AS BIRIMADI, " +
                "ISNULL(HR." + fiyat + ",0) AS FIYAT, " +
                "ISNULL(HR.ISK1,0) AS ISK1, ISNULL(HR.ISK2,0) AS ISK2, ISNULL(HR.ISK3,0) AS ISK3, ISNULL(HR.ISK4,0) AS ISK4, ISNULL(HR.ISK5,0) AS ISK5, ISNULL(HR.ISK6,0) AS ISK6, " +
                "ISNULL(HR.GERCEKTOPLAM,0) AS GERCEKTOPLAM, ISNULL(HR.OIV,0) AS OIV, ISNULL(HR.OTV,0) AS OTV, ISNULL(HR.KDV,0) AS KDV, " +
                "ISNULL(HR.TEVKIFATKODU,'') AS TEVKIFATKODU, ISNULL(HR.TEVKIFATACIKLAMA,'') AS TEVKIFATACIKLAMA, " +
                "CASE WHEN ISNULL(HR.TEVKIFATTUTAR,0)>0 THEN HR.TEVKIFATTUTAR ELSE ISNULL((HR.KDVTUTAR*HR.TEVKIFATORAN)/100,0) END AS TEVKIFAT, " +
                "ISNULL(HR.MASRAF,0) AS MASRAF, ISNULL(HR.INDIRIM,0) AS INDIRIM, ISNULL(NULLIF(HR.KUR,0),1) AS KUR " +
                "FROM " + tablo + " AS HR " +
                "LEFT JOIN " + birimler + " AS BR ON BR.IND=HR.BIRIMEX " +
                "LEFT JOIN " + stoklar + " AS ST ON ST.IND=HR.STOKNO " +
                "WHERE HR.EVRAKNO=" + evrakNo.ToString(CultureInfo.InvariantCulture) + " ORDER BY ISNULL(HR.SATIRNO,0)";
            return vegaSorgu(sql);
        }

        bool SatirlariHazirla(DataTable dt, BelgeClasss.Succe b, BelgeTipiBilgi bilgi, out List<JObject> satirlar, out string eksikStok)
        {
            satirlar = new List<JObject>();
            eksikStok = "";
            if (dt == null) return true;

            List<string> kodlar = new List<string>();
            foreach (DataRow r in dt.Rows)
            {
                string k = S(r, "STOKKODU");
                if (k.Length > 0 && !kodlar.Contains(k)) kodlar.Add(k);
            }
            UrunleriGetir(kodlar);

            decimal baslikAlt = (decimal)(b.ALT1 + b.ALT2 + b.ALT3 + b.ALT4);
            string trId = ParaBirimiId("TL");
            string paraId = ParaBirimiId(b.PARABIRIMI);

            string baslikDepoId = AdlaId(ref _depolar, "/api/Warehouses/getall", b.DEPOKODU);
            List<string> eksikler = new List<string>();
            foreach (DataRow r in dt.Rows)
            {
                string kod = S(r, "STOKKODU");
                string urunId;
                if (kod.Length == 0 || !_urunIdleri.TryGetValue(Norm(kod), out urunId))
                {
                    if (!eksikler.Contains(kod)) eksikler.Add(kod.Length == 0 ? "(stoksuz satir)" : kod);
                    continue;
                }
                    string bAd = S(r, "BIRIMADI");
                    if (bAd.Length == 0) bAd = "ADET";
                    string birimId = UrunBirimId(urunId, bAd);
                    if (birimId == null)
                    {
                        string uId = BirimId(bAd, true);
                        if (!string.IsNullOrEmpty(uId))
                        {
                            JObject bn = new JObject();
                            bn["ProductId"] = urunId; bn["UnitId"] = uId; bn["Factor"] = 1m;
                            bn["Description"] = ""; bn["IsMainUnit"] = true; bn["IsDefault"] = true;
                            bn["Width"] = 0; bn["Length"] = 0; bn["Height"] = 0; bn["NetWeight"] = 0; bn["GrossWeight"] = 0;
                            if (PostJson("/api/ProductUnits/add", bn).Success)
                            {
                                lock (_sozlukKilit) { _urunBirimleri.Remove(urunId); }
                                birimId = UrunBirimId(urunId, bAd);
                            }
                        }
                    }
                    if (birimId == null)
                    {
                        if (!eksikler.Contains(kod + "[birim]")) eksikler.Add(kod + "[birim]");
                        continue;
                    }

                decimal miktar = D(r, "MIKTAR");
                decimal fiyat = D(r, "FIYAT");
                decimal kur = D(r, "KUR");
                if (kur <= 0m) kur = 1m;
                decimal gercek = D(r, "GERCEKTOPLAM");
                decimal kdv = D(r, "KDV");
                decimal tevkifat = D(r, "TEVKIFAT");
                decimal kdvTutar = (gercek * kdv) / 100m - tevkifat;

                JObject s = new JObject();
                s["recordState"] = 1;
                s["voucherId"] = BosGuid;
                s["waybillId"] = BosGuid;
                s["billId"] = BosGuid;
                s["rowNumber"] = I(r, "SATIRNO");
                s["productType"] = 0;
                s["productId"] = urunId;
                s["parentId"] = BosGuid;
                s["productName"] = S(r, "MALINCINSI");
                s["description1"] = Kisalt(S(r, "ACIKLAMA"), 500);
                s["description2"] = S(r, "STOKTIPI");
                s["quantity"] = miktar;
                s["quantityMF"] = miktar;
                s["quantityGM"] = miktar;
                s["productUnitId"] = birimId;
                s["warehouseId"] = baslikDepoId;
                s["targetWarehouseId"] = BosGuid;
                s["purchasePrice"] = Math.Round(fiyat / kur, 6);
                s["valueAddedTaxFreePrice"] = fiyat;
                s["valueAddedTaxFreeAmount"] = miktar * fiyat;
                s["discount1"] = D(r, "ISK1");
                s["discount2"] = D(r, "ISK2");
                s["discount3"] = D(r, "ISK3");
                s["discount4"] = D(r, "ISK4");
                s["discount5"] = D(r, "ISK5");
                s["discount6"] = D(r, "ISK6");
                s["discount7"] = 0;
                s["discount8"] = 0;
                s["discount9"] = 0;
                s["discount10"] = 0;
                s["discountAmountTotal"] = (fiyat * miktar - gercek) - baslikAlt;
                s["subDiscountTotalOnRow"] = baslikAlt;
                s["discountedAmount"] = gercek;
                s["specialCommunicationTaxRate"] = D(r, "OIV");
                s["specialCommunicationTaxAmount"] = 0;
                s["exciseTaxRate"] = D(r, "OTV");
                s["exciseTaxAmount"] = 0;
                s["valueAddedTaxBase"] = gercek;
                s["valueAddedTaxRate"] = kdv;
                s["valueAddedTaxAmount"] = kdvTutar;
                s["valueAddedTaxExemptionRateId"] = KdvIstisnaId(S(r, "TEVKIFATKODU"));
                s["valueAddedTaxDiscount"] = tevkifat;
                s["rowAmount"] = gercek + kdvTutar;
                s["specialExpenseAmount"] = D(r, "MASRAF");
                s["specialDiscountAmount"] = D(r, "INDIRIM");
                s["costAmount"] = gercek;
                s["unitCost"] = gercek;
                s["projectId"] = BosGuid;
                s["currencyUnitId"] = paraId;
                s["currencyUnitAmount"] = Math.Round(gercek / kur, 6);
                s["reportCurrencyUnitId"] = trId;
                s["reportCurrencyUnitAmount"] = gercek;
                s["currencyUnitRate"] = kur;
                s["reportCurrencyUnitRate"] = kur;
                s["isValueAddedTax"] = false;
                s["applyExemption"] = false;
                s["numberLine"] = 0;
                s["maturity"] = Tarih(b.TARIH);
                s["isWithHolding"] = false;
                s["withHoldingCode"] = S(r, "TEVKIFATKODU");
                s["withholdingRate"] = 0;
                s["withholdingDescription"] = S(r, "TEVKIFATACIKLAMA");
                s["withholdingAmount"] = tevkifat;
                s["purchasePriceWithTax"] = Math.Round((fiyat * (1m + kdv / 100m)) / kur, 6);
                s["expenseDiscountDetails"] = new JArray();
                s["DocumentOrders"] = new JArray();
                satirlar.Add(s);
            }

            if (eksikler.Count > 0)
            {
                eksikStok = string.Join(", ", eksikler.Take(5).ToArray());
                if (eksikler.Count > 5) eksikStok += " (+" + (eksikler.Count - 5) + ")";
                return false;
            }
            return true;
        }

        JObject BelgeBasligi(BelgeClasss.Succe b, string belgeCinsi, string musteriId, string adresId, string subeId, string kasaId, string depoId, string kullaniciId, string paraId)
        {
            JObject h = new JObject();
            h["documentTypeId"] = belgeCinsi;
            h["number"] = b.BELGENO;
            h["date"] = Tarih(b.CREDATE > DateTime.MinValue ? b.CREDATE : b.TARIH);
            h["customerId"] = musteriId;
            h["customerAddressId"] = adresId;
            h["customerName"] = b.FIRMAKODU ?? "";
            h["branchId"] = subeId;
            h["cashierId"] = kasaId;
            h["documentKindId"] = BelgeCinsiAdiIdBul(b.OZELKOD5);
            h["warehouseId"] = depoId;
            h["userId"] = kullaniciId;
            h["businessId"] = IsletmeId.Length > 0 ? IsletmeId : BosGuid;
            h["specialCode1"] = b.OZELKOD3 ?? "";
            h["specialCode2"] = b.OZELKOD4 ?? "";
            h["specialCode3"] = b.OZELKOD5 ?? "";
            h["specialCode4"] = b.OZELKOD6 ?? "";
            h["specialCode5"] = b.IND.ToString(CultureInfo.InvariantCulture);
            h["subDiscount1"] = b.ALT1ISKORANI;
            h["subDiscount2"] = b.ALT2ISKORANI;
            h["subDiscount3"] = b.ALT3ISKORANI;
            h["subDiscount4"] = b.ALT4ISKORANI;
            h["subTotal"] = (decimal)b.ARATOPLAM;
            h["rowDiscountTotal"] = (decimal)b.HISKONTO;
            h["subDiscountTotal"] = (decimal)b.TOPLAMISKONTO;
            h["discountTotal"] = (decimal)b.GT;
            h["midTotal"] = (decimal)b.GT1;
            h["specialCommunicationTaxTotal"] = 0;
            h["exciseTaxTotal"] = 0;
            h["valueAddedTaxTotal"] = (decimal)b.TOPKDV;
            h["valueAddedTaxDiscount"] = b.KDVISK;
            h["grandTotal"] = (decimal)b.TUTAR;
            h["specialExpenseAmountTotal"] = 0;
            h["specialDiscountAmountTotal"] = 0;
            h["isEWaybill"] = false;
            h["isEBill"] = false;
            h["isETrade"] = false;
            h["eWaybillStatus"] = 1;
            h["eBillStatus"] = 1;
            h["eTradeStatus"] = 1;
            h["eBillType"] = "";
            h["documentDescription"] = Kisalt(b.ACIKLAMA ?? "", 500);
            h["currencyUnitId"] = paraId;
            h["currencyUnitAmount"] = (decimal)b.DTUTAR;
            h["currencyUnitRate"] = b.KUR <= 0m ? 1m : b.KUR;
            h["isWriteToStock"] = b.STOKHAREKETEYAZ != 0;
            h["isWriteToCustomer"] = b.CARIHAREKETEYAZ != 0;
            h["isValueAddedTax"] = true;
            h["status"] = true;
            h["deletedDocumentDetailIds"] = new JArray();
            h["documentCategories"] = new JArray();
            return h;
        }

        bool BelgeGonder(JObject baslik, List<JObject> satirlar, out string hata)
        {
            baslik["DocumentDetails"] = new JArray(satirlar.ToArray());
            JArray govde = new JArray();
            govde.Add(baslik);
            ForzaApiResponse r = PostJson("/api/Documents/generatecards", govde);
            hata = "";
            if (!r.Success)
            {
                hata = "HTTP " + r.StatusCode + " " + (r.ErrorMessage ?? r.ResponseBody);
                return false;
            }
            try
            {
                JObject y = JObject.Parse(r.ResponseBody);
                JToken ok = y["success"];
                if (ok != null && ok.Type == JTokenType.Boolean && !(bool)ok)
                {
                    hata = Str(y, "message");
                    if (hata.Length == 0) hata = Kisa(r.ResponseBody, 300);
                    return false;
                }
            }
            catch { }
            return true;
        }

        bool SiparisGonder(JObject baslik, List<JObject> satirlar, out string hata)
        {
            hata = "";
            ForzaApiResponse r = PostJson("/api/Orders/add", baslik);
            if (!r.Success)
            {
                hata = "HTTP " + r.StatusCode + " " + (r.ErrorMessage ?? r.ResponseBody);
                return false;
            }
            string siparisId = "";
            try
            {
                JObject y = JObject.Parse(r.ResponseBody);
                JToken ok = y["success"];
                if (ok != null && ok.Type == JTokenType.Boolean && !(bool)ok)
                {
                    hata = Str(y, "message");
                    return false;
                }
                siparisId = Str(y["data"], "id");
            }
            catch { }
            if (siparisId.Length == 0)
            {
                hata = "Siparis olusturuldu ancak id okunamadi: " + Kisa(r.ResponseBody, 200);
                return false;
            }

            string baslikDepo = Str(baslik, "warehouseId");
            if (baslikDepo.Length == 0) baslikDepo = BosGuid;

            foreach (JObject s in satirlar)
            {
                JObject d = (JObject)s.DeepClone();
                d["orderId"] = siparisId;
                if (Str(d, "warehouseId").Length == 0) d["warehouseId"] = baslikDepo;
                if (Str(d, "targetWarehouseId").Length == 0) d["targetWarehouseId"] = BosGuid;
                d.Remove("billId");
                d.Remove("voucherId");
                d.Remove("waybillId");
                d.Remove("recordState");
                d.Remove("DocumentOrders");
                d.Remove("expenseDiscountDetails");
                ForzaApiResponse dr = PostJson("/api/OrderDetails/add", d);
                bool detayOk = dr.Success;
                if (detayOk && !string.IsNullOrWhiteSpace(dr.ResponseBody))
                {
                    try
                    {
                        JObject dy = JObject.Parse(dr.ResponseBody);
                        JToken dok = dy["success"];
                        if (dok != null && dok.Type == JTokenType.Boolean && !(bool)dok) detayOk = false;
                    }
                    catch { }
                }
                if (!detayOk)
                {
                    _api.Get("/api/Orders/suspend?id=" + siparisId);
                    hata = "Siparis satiri eklenemedi: HTTP " + dr.StatusCode + " " + Kisa(dr.ErrorMessage ?? dr.ResponseBody, 200);
                    return false;
                }
            }
            return true;
        }

        // =====================================================================
        //  STOK DEVIR VE CARI DEVIR (WEB API)
        // =====================================================================
        string BelgeTipiIdGetir(int joinType, string kisaAd)
        {
            if (_belgeTipleri == null)
            {
                _belgeTipleri = new List<JObject>();
                foreach (JToken t in Dizi(GetJson("/api/DocumentTypes/getall")))
                    _belgeTipleri.Add((JObject)t);
            }
            foreach (JObject t in _belgeTipleri)
            {
                int join = 0;
                int.TryParse(Str(t, "joinType"), out join);
                if (join == joinType && Norm(Str(t, "shortName")) == Norm(kisaAd))
                    return Str(t, "id");
            }
            return "";
        }

        string DepoIdGetirVeyaOlustur(string depoKodu)
        {
            string kod = string.IsNullOrWhiteSpace(depoKodu) ? "MERKEZ" : depoKodu.Trim();
            if (_depolar == null) _depolar = AdIdSozlugu("/api/Warehouses/getall", "name");
            string id;
            if (_depolar.TryGetValue(Norm(kod), out id) && !string.IsNullOrEmpty(id))
                return id;

            JObject g = new JObject();
            g["name"] = kod;
            g["groupCode"] = "1";
            g["address"] = "";
            g["status"] = true;
            ForzaApiResponse r = PostJson("/api/Warehouses/add", g);
            if (r.Success && !string.IsNullOrWhiteSpace(r.ResponseBody))
            {
                try
                {
                    JObject y = JObject.Parse(r.ResponseBody);
                    id = Str(y["data"], "id");
                    if (id.Length == 0) id = Str(y, "id");
                }
                catch { }
            }
            if (string.IsNullOrEmpty(id))
            {
                _depolar = AdIdSozlugu("/api/Warehouses/getall", "name");
                _depolar.TryGetValue(Norm(kod), out id);
            }
            else
            {
                _depolar[Norm(kod)] = id;
                Log(string.Format("  ℹ️ [API] '{0}' deposu Forza'da yoktu, devir icin otomatik olusturuldu.", kod), 0);
            }
            return !string.IsNullOrEmpty(id) ? id : AdlaId(ref _depolar, "/api/Warehouses/getall", kod);
        }

        /// <summary>
        /// dt kolonlari: DEPOKODU, STOKKODU, MALINCINSI, BIRIMADI, KDV, MALIYET, MIKTAR (pozitif -> StokDevGir, negatif -> StokDevCik)
        /// </summary>
        public ApiAktarimSonuc StokDevirAktar(DataTable dt, DateTime devirTarihi)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak stok devir bakiyesi bulunamadi.", 0);
                return sonuc;
            }

            string stokDevGirId = BelgeTipiIdGetir(76, "StokDevGir");
            string stokDevCikId = BelgeTipiIdGetir(76, "StokDevÇık");
            if (string.IsNullOrEmpty(stokDevCikId)) stokDevCikId = BelgeTipiIdGetir(76, "StokDevCik");

            if (string.IsNullOrEmpty(stokDevGirId) && string.IsNullOrEmpty(stokDevCikId))
            {
                Log("  ⚠️ [API] Forza'da Stok Devir (JoinType=76, StokDevGir/StokDevCik) belge tipleri bulunamadi!", 3);
                sonuc.Hatali++;
                return sonuc;
            }

            string subeAdi;
            string subeId = VarsayilanSubeId(out subeAdi);
            if (string.IsNullOrEmpty(subeId)) subeId = AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            string kasaId = AdlaId(ref _kasalar, "/api/Cashiers/getall", "MERKEZ");
            string kullaniciId = KullaniciId.Length > 0 ? KullaniciId : BosGuid;
            string trId = ParaBirimiId("TL");

            // Tum stok kodlarini onbellege al
            List<string> tumStokKodlari = new List<string>();
            foreach (DataRow r in dt.Rows)
            {
                string sk = S(r, "STOKKODU");
                if (sk.Length > 0 && !tumStokKodlari.Contains(sk)) tumStokKodlari.Add(sk);
            }
            Log(string.Format("  ℹ️ [API] {0} stok devir satiri kontrol ediliyor...", dt.Rows.Count), 0);
            UrunleriGetir(tumStokKodlari);

            // Mevcut StokDevir fis numaralarini kontrol et (mukerrer engelleme)
            // Not: Stok fisleri Forza'da /api/Documents/getalldocuments (Faturalar view'u) yerine /api/Documents/getalldocumentsstockvouchers altinda listelenir
            // ve search= parametresi kullanmadan joinType=76 filtresi ile ~1 sn icinde doner.
            HashSet<string> mevcutFisNumaralari = new HashSet<string>();
            if (IsletmeId.Length > 0)
            {
                JObject flt = new JObject();
                JObject cBiz = new JObject();
                cBiz["ColumnName"] = "businessId";
                cBiz["Operator"] = "=";
                cBiz["Value"] = new JArray(IsletmeId);
                cBiz["AndOp"] = new JArray();
                cBiz["OrOp"] = new JArray();
                JObject cJoin = new JObject();
                cJoin["ColumnName"] = "joinType";
                cJoin["Operator"] = "=";
                cJoin["Value"] = new JArray(76);
                cJoin["AndOp"] = new JArray();
                cJoin["OrOp"] = new JArray();
                flt["AndOp"] = new JArray(cBiz, cJoin);
                flt["OrOp"] = new JArray();
                string url = "/api/Documents/getalldocumentsstockvouchers?pageNumber=1&viewCount=500&filterParameters="
                    + Uri.EscapeDataString(flt.ToString(Formatting.None))
                    + "&orderParameters=" + Uri.EscapeDataString("[{\"ColumnName\":\"date\",\"OrderType\":\"Desc\"}]") + "&search=";
                JToken listTok = GetJson(url);
                foreach (JToken d in Dizi(listTok, "documents"))
                {
                    string no = Norm(Str(d, "number"));
                    if (no.Length > 0) mevcutFisNumaralari.Add(no);
                }
            }

            // Depo + Giris/Cikis bazinda grupla
            Dictionary<string, List<DataRow>> gruplar = new Dictionary<string, List<DataRow>>();
            foreach (DataRow r in dt.Rows)
            {
                decimal miktar = D(r, "MIKTAR");
                if (Math.Abs(miktar) <= 0.0001m) continue;
                string depoKodu = S(r, "DEPOKODU");
                if (depoKodu.Length == 0) depoKodu = "MERKEZ";
                string yon = miktar > 0m ? "G" : "C";
                string grupAnahtar = Norm(depoKodu) + "|" + yon;
                if (!gruplar.ContainsKey(grupAnahtar)) gruplar[grupAnahtar] = new List<DataRow>();
                gruplar[grupAnahtar].Add(r);
            }

            // Eger Stok Devir tek basina calistirildiysa ve birim onbellegi henuz bos ise,
            // <= 250 urun icin 23 MB ProductUnits/getall indirmek yerine paralel GetProductCard ile birimleri hizla doldur!
            HashSet<string> birimEksikUrunler = new HashSet<string>();
            lock (_sozlukKilit)
            {
                foreach (string sk in tumStokKodlari)
                {
                    string uId;
                    if (_urunIdleri != null && _urunIdleri.TryGetValue(Norm(sk), out uId) && !string.IsNullOrEmpty(uId))
                    {
                        if (_urunBirimleri == null || !_urunBirimleri.ContainsKey(uId.ToLowerInvariant()))
                            birimEksikUrunler.Add(uId);
                    }
                }
            }
            if (birimEksikUrunler.Count > 0 && birimEksikUrunler.Count <= 250 && !_urunBirimleriYuklendi)
            {
                BirimId("ADET", false);
                Parallel.ForEach(birimEksikUrunler, new ParallelOptions { MaxDegreeOfParallelism = ParalelIsParcacigi }, delegate(string uId)
                {
                    string kartUrl = "/api/Products/GetProductCard?branchId=" + (subeId ?? "") + "&businessId=" + IsletmeId + "&id=" + uId;
                    JToken kart = GetJson(kartUrl);
                    JObject kartUrun = (kart != null && kart.Type == JTokenType.Object && kart["product"] != null && kart["product"].Type == JTokenType.Object)
                        ? (JObject)kart["product"] : null;
                    if (kartUrun != null && kartUrun["productUnits"] != null && kartUrun["productUnits"].Type == JTokenType.Array)
                    {
                        foreach (JToken pu in (JArray)kartUrun["productUnits"])
                        {
                            string puId = Str(pu, "id");
                            string unitId = Str(pu, "unitId");
                            JToken isMain = ((JObject)pu)["isMainUnit"];
                            bool anaMi = (isMain != null && isMain.Type == JTokenType.Boolean && (bool)isMain);
                            UrunBirimOnbellegineKaydet(uId, puId, unitId, anaMi);
                        }
                    }
                });
            }

            int grupSira = 0;
            foreach (KeyValuePair<string, List<DataRow>> kv in gruplar)
            {
                grupSira++;
                _ilerleme(grupSira, gruplar.Count);

                string[] parcalar = kv.Key.Split('|');
                string depoKodu = S(kv.Value[0], "DEPOKODU");
                if (depoKodu.Length == 0) depoKodu = "MERKEZ";
                bool girisMi = (parcalar.Length > 1 && parcalar[1] == "G");
                string belgeTipId = girisMi ? stokDevGirId : stokDevCikId;
                string tipAdi = girisMi ? "Giris" : "Cikis";
                if (string.IsNullOrEmpty(belgeTipId))
                {
                    Log(string.Format("  ⚠️ [API] Stok Devir {0} belge tipi bulunamadi, atlandi ({1}).", tipAdi, depoKodu), 2);
                    sonuc.Atlanan += kv.Value.Count;
                    continue;
                }

                // Kisa ve deterministik fis numarasi: orn. SDGF20261213_MERKEZ (ayni gun ve depoda mukerrer atlanir)
                string temizDepoNo = Kisalt(Norm(depoKodu).Replace(" ", ""), 10);
                string fisNo = (girisMi ? "SDGF" : "SDCF") + devirTarihi.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "_" + temizDepoNo;
                if (mevcutFisNumaralari.Contains(Norm(fisNo)))
                {
                    sonuc.Atlanan += kv.Value.Count;
                    Log(string.Format("  ℹ️ [API] '{0}' deposu icin ({1}) Stok Devir {2} fisi ({3}) zaten mevcut, atlandi.",
                        depoKodu, devirTarihi.ToString("dd.MM.yyyy"), tipAdi, fisNo), 0);
                    continue;
                }

                string depoId = DepoIdGetirVeyaOlustur(depoKodu);
                if (string.IsNullOrEmpty(depoId) || depoId == BosGuid)
                {
                    Log(string.Format("  ⚠️ [API] '{0}' deposu Forza'da cozumlenemedi ({1} kalem atlandi).", depoKodu, kv.Value.Count), 3);
                    sonuc.Hatali += kv.Value.Count;
                    continue;
                }

                List<JObject> detaylar = new List<JObject>();
                decimal toplamTutar = 0m;
                int eksikStokSayisi = 0;
                int satirNo = 0;

                foreach (DataRow r in kv.Value)
                {
                    string stokKodu = S(r, "STOKKODU");
                    string urunId;
                    if (stokKodu.Length == 0 || !_urunIdleri.TryGetValue(Norm(stokKodu), out urunId))
                    {
                        eksikStokSayisi++;
                        _dosyaLog("Stok Forza'da yok (Devir atlandi): " + stokKodu + " Depo:" + depoKodu, "StokDevirLog");
                        continue;
                    }

                    string birimAdi = S(r, "BIRIMADI");
                    if (birimAdi.Length == 0) birimAdi = "ADET";
                    string puId = UrunBirimId(urunId, birimAdi);
                    if (string.IsNullOrEmpty(puId))
                    {
                        // Urun birimi bulunamazsa otomatik ADET birimi eklemeyi dene
                        string adetUnitId = BirimId(birimAdi, true);
                        if (!string.IsNullOrEmpty(adetUnitId))
                        {
                            JObject bn = new JObject();
                            bn["ProductId"] = urunId;
                            bn["UnitId"] = adetUnitId;
                            bn["Factor"] = 1m;
                            bn["Description"] = "";
                            bn["IsMainUnit"] = true;
                            bn["IsDefault"] = true;
                            bn["Width"] = 0;
                            bn["Length"] = 0;
                            bn["Height"] = 0;
                            bn["NetWeight"] = 0;
                            bn["GrossWeight"] = 0;
                            ForzaApiResponse ur = PostJson("/api/ProductUnits/add", bn);
                            if (ur.Success && !string.IsNullOrWhiteSpace(ur.ResponseBody))
                            {
                                try
                                {
                                    JObject uy = JObject.Parse(ur.ResponseBody);
                                    puId = Str(uy["data"], "id");
                                    if (puId.Length == 0) puId = Str(uy, "id");
                                }
                                catch { }
                            }
                        }
                    }
                    if (string.IsNullOrEmpty(puId))
                    {
                        eksikStokSayisi++;
                        _dosyaLog("Stok birimi bulunamadi (Devir atlandi): " + stokKodu, "StokDevirLog");
                        continue;
                    }

                    satirNo++;
                    decimal miktar = Math.Abs(D(r, "MIKTAR"));
                    decimal maliyet = Math.Max(0m, D(r, "MALIYET"));
                    decimal satirTutar = Math.Round(miktar * maliyet, 4);
                    toplamTutar += satirTutar;

                    JObject s = new JObject();
                    s["recordState"] = 1;
                    s["voucherId"] = BosGuid;
                    s["waybillId"] = BosGuid;
                    s["billId"] = BosGuid;
                    s["rowNumber"] = satirNo;
                    s["numberLine"] = satirNo;
                    s["productType"] = 0;
                    s["productId"] = urunId;
                    s["parentId"] = BosGuid;
                    s["productName"] = S(r, "MALINCINSI").Length > 0 ? S(r, "MALINCINSI") : stokKodu;
                    s["description1"] = "Stok Devir";
                    s["description2"] = "";
                    s["warehouseId"] = depoId;
                    s["targetWarehouseId"] = depoId;
                    s["warehouseTransactionState"] = 1;
                    s["quantity"] = miktar;
                    s["quantityMF"] = miktar;
                    s["quantityGM"] = miktar;
                    s["productUnitId"] = puId;
                    s["purchasePrice"] = maliyet;
                    s["purchasePriceWithTax"] = maliyet;
                    s["valueAddedTaxFreePrice"] = maliyet;
                    s["valueAddedTaxFreeAmount"] = satirTutar;
                    s["discount1"] = 0;
                    s["discount2"] = 0;
                    s["discount3"] = 0;
                    s["discount4"] = 0;
                    s["discount5"] = 0;
                    s["discount6"] = 0;
                    s["discount7"] = 0;
                    s["discount8"] = 0;
                    s["discount9"] = 0;
                    s["discount10"] = 0;
                    s["discountAmountTotal"] = 0;
                    s["subDiscountTotalOnRow"] = 0;
                    s["discountedAmount"] = satirTutar;
                    s["specialCommunicationTaxRate"] = 0;
                    s["specialCommunicationTaxAmount"] = 0;
                    s["exciseTaxRate"] = 0;
                    s["exciseTaxAmount"] = 0;
                    s["valueAddedTaxBase"] = satirTutar;
                    s["valueAddedTaxRate"] = 0;
                    s["valueAddedTaxAmount"] = 0;
                    s["valueAddedTaxExemptionRateId"] = BosGuid;
                    s["valueAddedTaxDiscount"] = 0;
                    s["rowAmount"] = satirTutar;
                    s["specialExpenseAmount"] = 0;
                    s["specialDiscountAmount"] = 0;
                    s["costAmount"] = satirTutar;
                    s["unitCost"] = maliyet;
                    s["projectId"] = BosGuid;
                    s["currencyUnitId"] = trId;
                    s["currencyUnitAmount"] = satirTutar;
                    s["reportCurrencyUnitId"] = trId;
                    s["reportCurrencyUnitAmount"] = satirTutar;
                    s["currencyUnitRate"] = 1m;
                    s["reportCurrencyUnitRate"] = 1m;
                    s["isValueAddedTax"] = false;
                    s["applyExemption"] = false;
                    s["maturity"] = Tarih(devirTarihi.Date);
                    s["isWithHolding"] = false;
                    s["withHoldingCode"] = "";
                    s["withholdingRate"] = 0;
                    s["withholdingDescription"] = "";
                    s["withholdingAmount"] = 0;
                    s["expenseDiscountDetails"] = new JArray();
                    s["DocumentOrders"] = new JArray();
                    detaylar.Add(s);
                }

                if (eksikStokSayisi > 0)
                {
                    sonuc.Atlanan += eksikStokSayisi;
                    Log(string.Format("  ⚠️ [API] '{0}' deposunda {1} stok Forza'da kayitli olmadigi icin atlandi (Once 'Stoklar' modulunu aktariniz).", depoKodu, eksikStokSayisi), 2);
                }

                if (detaylar.Count == 0)
                    continue;

                // Buyuk depolarda timeout yasanmamasi icin 250'ser satirlik paketler halinde gonder
                const int FisteMaksSatir = 250;
                int parcaSayisi = (detaylar.Count + FisteMaksSatir - 1) / FisteMaksSatir;
                for (int p = 0; p < parcaSayisi; p++)
                {
                    List<JObject> paketDetay = detaylar.Skip(p * FisteMaksSatir).Take(FisteMaksSatir).ToList();
                    decimal paketToplam = 0m;
                    int pSira = 0;
                    foreach (JObject pd in paketDetay)
                    {
                        pSira++;
                        pd["rowNumber"] = pSira;
                        pd["numberLine"] = pSira;
                        decimal ra = 0m;
                        decimal.TryParse(Str(pd, "rowAmount"), NumberStyles.Any, CultureInfo.InvariantCulture, out ra);
                        paketToplam += ra;
                    }

                    string parcaFisNo = parcaSayisi == 1 ? fisNo : (fisNo + "_" + (p + 1).ToString(CultureInfo.InvariantCulture));
                    if (mevcutFisNumaralari.Contains(Norm(parcaFisNo)))
                    {
                        sonuc.Atlanan += paketDetay.Count;
                        continue;
                    }

                    JObject baslik = new JObject();
                    baslik["documentTypeId"] = belgeTipId;
                    baslik["number"] = parcaFisNo;
                    baslik["date"] = Tarih(devirTarihi);
                    baslik["customerId"] = BosGuid;
                    baslik["customerAddressId"] = BosGuid;
                    baslik["customerName"] = "";
                    baslik["branchId"] = subeId;
                    baslik["cashierId"] = kasaId;
                    baslik["documentKindId"] = BosGuid;
                    baslik["warehouseId"] = depoId;
                    baslik["userId"] = kullaniciId;
                    baslik["businessId"] = IsletmeId.Length > 0 ? IsletmeId : BosGuid;
                    baslik["specialCode1"] = "StokDevir";
                    baslik["specialCode2"] = depoKodu;
                    baslik["specialCode3"] = "";
                    baslik["specialCode4"] = "";
                    baslik["specialCode5"] = "";
                    baslik["subDiscount1"] = 0;
                    baslik["subDiscount2"] = 0;
                    baslik["subDiscount3"] = 0;
                    baslik["subDiscount4"] = 0;
                    baslik["subTotal"] = paketToplam;
                    baslik["rowDiscountTotal"] = 0;
                    baslik["subDiscountTotal"] = 0;
                    baslik["discountTotal"] = 0;
                    baslik["midTotal"] = paketToplam;
                    baslik["specialCommunicationTaxTotal"] = 0;
                    baslik["exciseTaxTotal"] = 0;
                    baslik["valueAddedTaxTotal"] = 0;
                    baslik["valueAddedTaxDiscount"] = 0;
                    baslik["grandTotal"] = paketToplam;
                    baslik["specialExpenseAmountTotal"] = 0;
                    baslik["specialDiscountAmountTotal"] = 0;
                    baslik["isEWaybill"] = false;
                    baslik["isEBill"] = false;
                    baslik["isETrade"] = false;
                    baslik["eWaybillStatus"] = 1;
                    baslik["eBillStatus"] = 1;
                    baslik["eTradeStatus"] = 1;
                    baslik["eBillType"] = "";
                    baslik["documentDescription"] = "Vega Stok Devir (" + depoKodu + ")";
                    baslik["currencyUnitId"] = trId;
                    baslik["currencyUnitAmount"] = paketToplam;
                    baslik["currencyUnitRate"] = 1m;
                    baslik["isWriteToStock"] = true;
                    baslik["isWriteToCustomer"] = false;
                    baslik["isValueAddedTax"] = false;
                    baslik["isRetail"] = true;
                    baslik["status"] = true;
                    baslik["deletedDocumentDetailIds"] = new JArray();
                    baslik["documentCategories"] = new JArray();

                    string hataMetni;
                    if (BelgeGonder(baslik, paketDetay, out hataMetni))
                    {
                        sonuc.Basarili += paketDetay.Count;
                        mevcutFisNumaralari.Add(Norm(parcaFisNo));
                        Log(string.Format("  ✅ [API] Stok Devir {0} fisi aktarildi: Depo [{1}] - Fis [{2}] ({3} kalem)",
                            tipAdi, depoKodu, parcaFisNo, paketDetay.Count), 1);
                    }
                    else
                    {
                        sonuc.Hatali += paketDetay.Count;
                        Log(string.Format("  ⚠️ [API] Stok Devir {0} fisi aktarilamadi (Depo {1}): {2}",
                            tipAdi, depoKodu, Kisa(hataMetni, 300)), 3);
                        _dosyaLog("HATA StokDevir (" + depoKodu + " / " + parcaFisNo + "): " + hataMetni, "StokDevirLog");
                    }
                }
            }

            return sonuc;
        }

        /// <summary>
        /// dt kolonlari: KOD, FIRMAADI, PARABIRIMI, BAKIYE, GBAKIYE, KURGBAKIYE, KUR
        /// BAKIYE &lt; 0 -> Alacak Bakiyesi (Giris Bordrosu Devir / DevGir, IsInput=true)
        /// BAKIYE &gt; 0 -> Borc Bakiyesi (Cikis Bordrosu Devir / DevCik, IsInput=false)
        /// </summary>
        public ApiAktarimSonuc CariDevirAktar(DataTable dt, DateTime devirTarihi)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak cari devir bakiyesi bulunamadi.", 0);
                return sonuc;
            }

            string devGirId = BelgeTipiIdGetir(4, "DevGir");
            string devCikId = BelgeTipiIdGetir(4, "DevÇık");
            if (string.IsNullOrEmpty(devCikId)) devCikId = BelgeTipiIdGetir(4, "DevCik");

            if (string.IsNullOrEmpty(devGirId) || string.IsNullOrEmpty(devCikId))
            {
                Log("  ⚠️ [API] Forza'da Cari Devir (JoinType=4, DevGir/DevCik) belge tipleri bulunamadi!", 3);
                sonuc.Hatali++;
                return sonuc;
            }

            string subeAdi;
            string subeId = VarsayilanSubeId(out subeAdi);
            if (string.IsNullOrEmpty(subeId)) subeId = AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            string kasaId = AdlaId(ref _kasalar, "/api/Cashiers/getall", "MERKEZ");
            string kullaniciId = KullaniciId.Length > 0 ? KullaniciId : BosGuid;
            string isletmeId = IsletmeId.Length > 0 ? IsletmeId : BosGuid;

            // Tum cari kodlarini coz
            List<string> cariKodlari = new List<string>();
            foreach (DataRow r in dt.Rows)
            {
                string ck = S(r, "KOD");
                if (ck.Length > 0 && !cariKodlari.Contains(ck)) cariKodlari.Add(ck);
            }
            Log(string.Format("  ℹ️ [API] {0} cari devir bakiyesi kontrol ediliyor...", dt.Rows.Count), 0);
            MusterileriGetir(cariKodlari);

            // Mevcut devir bordrolarini kontrol et (joinType=4 tum tahsilatlari tarayip ~9 sn surdugu icin dogrudan documentTypeId in [devGirId, devCikId] ile ~120 ms'de getir!)
            HashSet<string> mevcutDevirAnahtarlari = new HashSet<string>();
            HashSet<string> mevcutPayNumaralari = new HashSet<string>();
            if (IsletmeId.Length > 0)
            {
                JObject flt = new JObject();
                JObject cBiz = new JObject();
                cBiz["ColumnName"] = "businessId";
                cBiz["Operator"] = "=";
                cBiz["Value"] = new JArray(IsletmeId);
                cBiz["AndOp"] = new JArray();
                cBiz["OrOp"] = new JArray();
                JObject cDoc = new JObject();
                cDoc["ColumnName"] = "documentTypeId";
                cDoc["Operator"] = "in";
                cDoc["Value"] = new JArray(devGirId, devCikId);
                cDoc["AndOp"] = new JArray();
                cDoc["OrOp"] = new JArray();
                flt["AndOp"] = new JArray(cBiz, cDoc);
                flt["OrOp"] = new JArray();

                string url = "/api/Payments/getlist?pageNumber=1&viewCount=2000&filterParameters="
                    + Uri.EscapeDataString(flt.ToString(Formatting.None)) + "&orderParameters=[]&search=";
                JToken listTok = GetJson(url);
                foreach (JToken p in Dizi(listTok, "payments"))
                {
                    JToken st = ((JObject)p)["status"];
                    if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                    string dtId = Str(p, "documentTypeId").ToLowerInvariant();
                    string cId = Str(p, "customerId").ToLowerInvariant();
                    string pbKod = Norm(Str(p, "currencyUnitCode"));
                    if (pbKod.Length == 0) pbKod = "TRY";
                    string payNo = Norm(Str(p, "payNumber"));
                    if (payNo.Length > 0) mevcutPayNumaralari.Add(payNo);

                    DateTime pTarih;
                    if (DateTime.TryParse(Str(p, "date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out pTarih))
                    {
                        string k = dtId + "|" + cId + "|" + pbKod + "|" + pTarih.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                        mevcutDevirAnahtarlari.Add(k);
                    }
                }
            }

            ParaBirimleriniYukle();
            DateTime bordroTarihi = new DateTime(devirTarihi.Year, devirTarihi.Month, devirTarihi.Day, 1, 0, 0);
            List<DataRow> gonderilecekSatirlar = new List<DataRow>();
            foreach (DataRow r in dt.Rows)
            {
                string kod = S(r, "KOD");
                string ad = S(r, "FIRMAADI");
                if (ad.Length == 0) ad = kod;
                decimal bakiye = D(r, "BAKIYE");
                if (kod.Length == 0 || Math.Abs(bakiye) < 0.01m) continue;

                string musteriId;
                if (!_musteriIdleri.TryGetValue(Norm(kod), out musteriId) || string.IsNullOrEmpty(musteriId))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ⚠️ [API] Cari Forza'da bulunamadi, devir atlandi: {0} - {1} (Once 'Cariler' modulunu aktariniz)", kod, ad), 2);
                    _dosyaLog("Cari Forza'da Yok (Devir atlandi): " + kod + " - " + ad, "CariDevirLog");
                    continue;
                }

                string vegaPb = S(r, "PARABIRIMI");
                string normPbKod = (Norm(vegaPb) == "$" || Norm(vegaPb) == "USD") ? "USD" : ((Norm(vegaPb) == "€" || Norm(vegaPb) == "EUR") ? "EUR" : "TRY");
                bool alacakMi = (bakiye < 0m);
                string docTypeId = alacakMi ? devGirId : devCikId;
                string mukerrerAnahtar = docTypeId.ToLowerInvariant() + "|" + musteriId.ToLowerInvariant() + "|" + normPbKod + "|" + devirTarihi.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                string payNumber = (alacakMi ? "CDGF" : "CDCF") + devirTarihi.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "_" + Kisalt(Norm(kod).Replace(" ", ""), 12);
                if (normPbKod != "TRY") payNumber += "_" + normPbKod;

                if (mevcutDevirAnahtarlari.Contains(mukerrerAnahtar) || mevcutPayNumaralari.Contains(Norm(payNumber)))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ℹ️ [API] Cari devir bordrosu zaten mevcut, atlandi: {0} ({1})", kod, normPbKod), 0);
                    continue;
                }

                mevcutDevirAnahtarlari.Add(mukerrerAnahtar);
                mevcutPayNumaralari.Add(Norm(payNumber));
                gonderilecekSatirlar.Add(r);
            }

            int islenenDevir = 0;
            int basariliDevir = 0;
            int hataliDevir = 0;
            if (gonderilecekSatirlar.Count > 0)
            {
                Parallel.ForEach(gonderilecekSatirlar, new ParallelOptions { MaxDegreeOfParallelism = 6 }, delegate(DataRow r)
                {
                    int siraNo = Interlocked.Increment(ref islenenDevir);
                    _ilerleme(siraNo, gonderilecekSatirlar.Count);

                    string kod = S(r, "KOD");
                    string ad = S(r, "FIRMAADI");
                    if (ad.Length == 0) ad = kod;
                    decimal bakiye = D(r, "BAKIYE");
                    string musteriId;
                    lock (_sozlukKilit) { musteriId = _musteriIdleri[Norm(kod)]; }

                    string vegaPb = S(r, "PARABIRIMI");
                    string paraId = ParaBirimiId(vegaPb);
                    string normPbKod = (Norm(vegaPb) == "$" || Norm(vegaPb) == "USD") ? "USD" : ((Norm(vegaPb) == "€" || Norm(vegaPb) == "EUR") ? "EUR" : "TRY");
                    bool alacakMi = (bakiye < 0m);
                    string docTypeId = alacakMi ? devGirId : devCikId;
                    string payNumber = (alacakMi ? "CDGF" : "CDCF") + devirTarihi.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "_" + Kisalt(Norm(kod).Replace(" ", ""), 12);
                    if (normPbKod != "TRY") payNumber += "_" + normPbKod;

                    decimal gBakiye = Math.Round(Math.Abs(D(r, "GBAKIYE")), 2);
                    decimal kurGBakiye = Math.Round(Math.Abs(D(r, "KURGBAKIYE")), 4);
                    decimal kur = D(r, "KUR");
                    if (kur <= 0m || normPbKod == "TRY")
                    {
                        kur = 1m;
                        kurGBakiye = gBakiye;
                    }

                    string hataMetni;
                    if (CariDevirBordrosuGonder(docTypeId, payNumber, bordroTarihi, isletmeId, subeId, kasaId, kullaniciId, musteriId, ad, paraId, gBakiye, kurGBakiye, kur, out hataMetni))
                    {
                        int bSay = Interlocked.Increment(ref basariliDevir);
                        if (bSay <= 25 || bSay % 25 == 0)
                        {
                            Log(string.Format("  ✅ [API] Cari devir aktarildi: {0} - {1} ({2}: {3:N2} {4})",
                                kod, ad, alacakMi ? "Alacak/Giris" : "Borc/Cikis", normPbKod == "TRY" ? gBakiye : kurGBakiye, normPbKod), 1);
                        }
                    }
                    else
                    {
                        Interlocked.Increment(ref hataliDevir);
                        Log(string.Format("  ⚠️ [API] Cari devir aktarilamadi: {0} - {1} -> {2}", kod, ad, Kisa(hataMetni, 280)), 3);
                        _dosyaLog("HATA CariDevir (" + kod + "): " + hataMetni, "CariDevirLog");
                    }
                });
            }
            sonuc.Basarili += basariliDevir;
            sonuc.Hatali += hataliDevir;

            return sonuc;
        }

        bool CariDevirBordrosuGonder(
            string docTypeId,
            string payNumber,
            DateTime tarih,
            string isletmeId,
            string subeId,
            string kasaId,
            string kullaniciId,
            string musteriId,
            string musteriAdi,
            string paraId,
            decimal tlTutar,
            decimal dovizTutar,
            decimal kur,
            out string hata)
        {
            hata = "";

            // Not: Canli Forza sunucusunda /api/Payments/generatecards endpoint'i zaman asimina ugradigindan,
            // dogrudan anlik yanit veren /api/Payments/add + /api/PaymentDetails/Add zinciri kullanilir.
            JObject p = new JObject();
            p["documentTypeId"] = docTypeId;
            p["payNumber"] = payNumber;
            p["date"] = Tarih(tarih);
            p["documentKindId"] = BosGuid;
            p["userId"] = kullaniciId;
            p["specialCode1"] = "Devir";
            p["specialCode2"] = "";
            p["specialCode3"] = "";
            p["specialCode4"] = "";
            p["specialCode5"] = "";
            p["businessId"] = isletmeId;
            p["branchId"] = subeId;
            p["grandTotal"] = tlTutar;
            p["currencyUnitId"] = paraId;
            p["currencyUnitAmount"] = dovizTutar;
            p["currencyUnitRate"] = kur;
            p["isWriteToCustomer"] = true;
            p["description1"] = "Vega Cari Devir";
            p["description2"] = "";

            ForzaApiResponse pr = PostJson("/api/Payments/add", p);
            if (!pr.Success)
            {
                hata = "Payments/add HTTP " + pr.StatusCode + ": " + (pr.ErrorMessage ?? pr.ResponseBody);
                return false;
            }

            string paymentId = "";
            try
            {
                JObject py = JObject.Parse(pr.ResponseBody);
                JToken ok = py["success"];
                if (ok != null && ok.Type == JTokenType.Boolean && !(bool)ok)
                {
                    hata = Str(py, "message");
                    if (hata.Length == 0) hata = Kisa(pr.ResponseBody, 250);
                    return false;
                }
                paymentId = Str(py["data"], "id");
                if (paymentId.Length == 0) paymentId = Str(py, "id");
            }
            catch { }

            if (string.IsNullOrEmpty(paymentId) || paymentId == BosGuid)
            {
                hata = "Payments/add yanitindan id okunamadi: " + Kisa(pr.ResponseBody, 200);
                return false;
            }

            JObject d = new JObject();
            d["paymentId"] = paymentId;
            d["description1"] = "Devir";
            d["description2"] = "";
            d["amount"] = tlTutar;
            d["currencyUnitId"] = paraId;
            d["currencyUnitAmount"] = dovizTutar;
            d["reportCurrencyUnitId"] = BosGuid;
            d["reportCurrencyUnitAmount"] = 0m;
            d["currencyUnitRate"] = kur;
            d["reportCurrencyUnitRate"] = 0m;
            d["projectId"] = BosGuid;
            d["bankAccountId"] = BosGuid;
            d["cashierId"] = kasaId;
            d["customerId"] = musteriId;
            d["customerName"] = Kisalt(musteriAdi, 150);
            d["paymentType"] = 6; // 6 = Dekont (canli Forza Devir bordrolarinda standart tip)
            d["trackKey"] = BosGuid;
            d["maturityDate"] = Tarih(tarih);
            d["bankCardContractDetailId"] = BosGuid;
            d["paymentTypeDescription"] = "";

            ForzaApiResponse dr = PostJson("/api/PaymentDetails/Add", d);
            bool detayBasarili = dr.Success;
            if (detayBasarili && !string.IsNullOrWhiteSpace(dr.ResponseBody))
            {
                try
                {
                    JObject dy = JObject.Parse(dr.ResponseBody);
                    JToken dok = dy["success"];
                    if (dok != null && dok.Type == JTokenType.Boolean && !(bool)dok)
                    {
                        detayBasarili = false;
                        hata = Str(dy, "message");
                    }
                }
                catch { }
            }

            if (!detayBasarili)
            {
                if (string.IsNullOrEmpty(hata))
                    hata = "PaymentDetails/Add HTTP " + dr.StatusCode + ": " + (dr.ErrorMessage ?? dr.ResponseBody);
                // Yetim baslik kalmamasi icin olusturulan Payment kaydini pasife al (suspend)
                _api.Get("/api/Payments/suspend?Id=" + paymentId);
                return false;
            }

            return true;
        }

        // =====================================================================
        //  KULLANICILAR, BANKA DEVIR, CEK DEVIR, SENET DEVIR, VISA DEVIR (API)
        // =====================================================================
        /// <summary>
        /// dt kolonlari: USERNAME, AD, SOYAD, SIFRE, STATUS, ISADMIN
        /// POST /api/Auth/register (yeni) ve POST /api/Users/update (mevcut) ile aktarir.
        /// </summary>
        public ApiAktarimSonuc KullaniciAktar(DataTable dt)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak kullanici bulunamadi.", 0);
                return sonuc;
            }

            Dictionary<string, JObject> mevcutlar = new Dictionary<string, JObject>();
            foreach (JToken u in Dizi(GetJson("/api/Users/getlist")))
            {
                string mail = Norm(Str(u, "email"));
                string id = Str(u, "id");
                if (mail.Length > 0 && id.Length > 0 && !mevcutlar.ContainsKey(mail))
                    mevcutlar[mail] = (JObject)u;
            }

            int sira = 0;
            foreach (DataRow r in dt.Rows)
            {
                sira++;
                _ilerleme(sira, dt.Rows.Count);

                string kullaniciAdi = S(r, "USERNAME");
                if (kullaniciAdi.Length == 0) continue;

                string ad = S(r, "AD");
                string soyad = S(r, "SOYAD");
                if (ad.Length == 0) ad = kullaniciAdi;
                if (soyad.Length == 0) soyad = kullaniciAdi;
                string sifre = S(r, "SIFRE");
                if (sifre.Length == 0) sifre = "123";

                int stInt = I(r, "STATUS");
                // Vega TBLUSERS'da STATUS=2 pasif, NULL veya 1 aktif kabul edilir
                bool aktifMi = (stInt != 2 && stInt != 0) || string.IsNullOrEmpty(S(r, "STATUS")) || stInt == 1;
                bool adminMi = B(r, "ISADMIN", false) || Norm(kullaniciAdi) == "ADMIN";

                JObject mevcut;
                if (mevcutlar.TryGetValue(Norm(kullaniciAdi), out mevcut))
                {
                    // Mevcut aktif admin kullanicisinin yetkisini yanlislikla dusurmemek icin koru
                    JToken mAdm = mevcut["isAdmin"];
                    bool mevcutAdmin = (mAdm != null && mAdm.Type == JTokenType.Boolean && (bool)mAdm);
                    if (mevcutAdmin) adminMi = true;
                    JToken mStTok = mevcut["status"];
                    bool mevcutAktif = (mStTok == null || mStTok.Type != JTokenType.Boolean || (bool)mStTok);

                    if (Str(mevcut, "firstName") == ad && Str(mevcut, "lastName") == soyad && mevcutAdmin == adminMi && mevcutAktif == aktifMi)
                    {
                        sonuc.Atlanan++;
                        continue;
                    }

                    JObject ug = new JObject();
                    ug["id"] = Str(mevcut, "id");
                    ug["email"] = Str(mevcut, "email").Length > 0 ? Str(mevcut, "email") : kullaniciAdi;
                    ug["firstName"] = ad;
                    ug["lastName"] = soyad;
                    ug["userType"] = I(r, "USERTYPE") > 0 ? I(r, "USERTYPE") : 1;
                    ug["isAdmin"] = adminMi;
                    ug["status"] = aktifMi;

                    ForzaApiResponse ur = PostJson("/api/Users/update", ug);
                    if (ur.Success)
                    {
                        sonuc.Guncellenen++;
                        Log(string.Format("  🔄 [API] Kullanici guncellendi: {0} ({1} {2})", kullaniciAdi, ad, soyad), 1);
                    }
                    else
                    {
                        sonuc.Atlanan++;
                        Log(string.Format("  ℹ️ [API] Kullanici zaten kayitli, atlandi: {0}", kullaniciAdi), 0);
                    }
                    continue;
                }

                JObject reg = new JObject();
                reg["Email"] = kullaniciAdi;
                reg["Password"] = sifre;
                reg["FirstName"] = ad;
                reg["LastName"] = soyad;
                reg["UserType"] = 1;

                ForzaApiResponse rr = PostJson("/api/Auth/register", reg);
                string hata = rr.ErrorMessage ?? rr.ResponseBody;
                if (rr.Success)
                {
                    sonuc.Basarili++;
                    JObject yeniU = new JObject();
                    yeniU["email"] = kullaniciAdi;
                    mevcutlar[Norm(kullaniciAdi)] = yeniU;
                    Log(string.Format("  ✅ [API] Kullanici aktarildi: {0} ({1} {2})", kullaniciAdi, ad, soyad), 1);
                }
                else if (ZatenKayitliMi(hata))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ℹ️ [API] Kullanici zaten kayitli, atlandi: {0}", kullaniciAdi), 0);
                }
                else
                {
                    sonuc.Hatali++;
                    Log(string.Format("  ⚠️ [API] Kullanici aktarilamadi: {0} (HTTP {1}) - {2}", kullaniciAdi, rr.StatusCode, Kisa(hata, 250)), 3);
                    _dosyaLog("HATA Kullanici " + kullaniciAdi + ": " + hata, "KullaniciLog");
                }
            }
            return sonuc;
        }

        Dictionary<string, string> BankaHesapSozluguGetir()
        {
            string hedefIsletmeId = IsletmeId.ToLowerInvariant();
            Dictionary<string, string> sozluk = new Dictionary<string, string>();
            HashSet<string> tamEslesenler = new HashSet<string>();
            foreach (JToken t in Dizi(GetJson("/api/bankAccounts/getall")))
            {
                JToken st = ((JObject)t)["status"];
                if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                string ad = Norm(Str(t, "bankAccountName"));
                string id = Str(t, "id");
                if (ad.Length == 0 || id.Length == 0) continue;

                string bBiz = Str(t, "businessId").ToLowerInvariant();
                bool ayniIsletme = (hedefIsletmeId.Length > 0 && bBiz == hedefIsletmeId);
                bool genelHesap = (bBiz.Length == 0 || bBiz == BosGuid);
                if (!ayniIsletme && !genelHesap) continue;

                if (ayniIsletme)
                {
                    sozluk[ad] = id;
                    tamEslesenler.Add(ad);
                }
                else if (!tamEslesenler.Contains(ad) && !sozluk.ContainsKey(ad))
                {
                    sozluk[ad] = id;
                }
            }
            return sozluk;
        }

        void VarsayilanBankaTanimlariniYukle()
        {
            if (string.IsNullOrEmpty(_varsayilanBankaSubeId))
            {
                _varsayilanBankaSubeId = BosGuid;
                JArray subeler = Dizi(GetJson("/api/BankBranches/getall"));
                foreach (JToken t in subeler)
                {
                    if (Str(t, "id").ToLowerInvariant() == "7fd3029a-ae0d-43a7-8791-005ba24fcb4b") { _varsayilanBankaSubeId = Str(t, "id"); break; }
                }
                if (_varsayilanBankaSubeId == BosGuid && subeler.Count > 0) _varsayilanBankaSubeId = Str(subeler[0], "id");
            }
            if (string.IsNullOrEmpty(_varsayilanBankaHesapTipiId))
            {
                _varsayilanBankaHesapTipiId = BosGuid;
                JArray tipler = Dizi(GetJson("/api/bankaccounttypes/getall"));
                foreach (JToken t in tipler)
                {
                    if (Str(t, "id").ToLowerInvariant() == "6b000522-1ec7-4aaf-b030-08da9ca021cd") { _varsayilanBankaHesapTipiId = Str(t, "id"); break; }
                }
                if (_varsayilanBankaHesapTipiId == BosGuid && tipler.Count > 0) _varsayilanBankaHesapTipiId = Str(tipler[0], "id");
            }
        }

        string BankaHesapIdGetirVeyaOlustur(Dictionary<string, string> bankaIdleri, string bankaKod, string paraId)
        {
            if (bankaIdleri == null) bankaIdleri = new Dictionary<string, string>();
            string temizKod = (bankaKod ?? "").Trim();
            if (temizKod.Length == 0) temizKod = "GENEL BANKA";
            string normKod = Norm(temizKod);

            string mevcutId;
            if (bankaIdleri.TryGetValue(normKod, out mevcutId) && !string.IsNullOrEmpty(mevcutId))
                return mevcutId;

            VarsayilanBankaTanimlariniYukle();

            JObject b = new JObject();
            b["customerId"] = BosGuid;
            b["businessId"] = IsletmeId.Length > 0 ? IsletmeId : BosGuid;
            b["currencyUnitId"] = !string.IsNullOrEmpty(paraId) ? paraId : ParaBirimiId("TL");
            b["bankBranchId"] = _varsayilanBankaSubeId ?? BosGuid;
            b["iban"] = "";
            b["accountNumber"] = "";
            b["BankAccountName"] = temizKod;
            b["OpenDate"] = "0001-01-01T00:00:00";
            b["TotalBalance"] = 0;
            b["TotalCreditCardBalance"] = 0;
            b["TotalCreditBalance"] = 0;
            b["BlockBalanceLimit"] = 0;
            b["BlockCreditLimit"] = 0;
            b["IntegratorId"] = BosGuid;
            b["BankAccountTypeId"] = _varsayilanBankaHesapTipiId ?? BosGuid;

            ForzaApiResponse yanit = PostJson("/api/bankAccounts/add", b);
            string yeniId = "";
            if (yanit.Success && !string.IsNullOrWhiteSpace(yanit.ResponseBody))
            {
                try
                {
                    JObject by = JObject.Parse(yanit.ResponseBody);
                    yeniId = Str(by["data"], "id");
                    if (yeniId.Length == 0) yeniId = Str(by, "id");
                }
                catch { }
            }

            if (string.IsNullOrEmpty(yeniId))
            {
                Dictionary<string, string> taze = BankaHesapSozluguGetir();
                foreach (KeyValuePair<string, string> kv in taze)
                    bankaIdleri[kv.Key] = kv.Value;
                bankaIdleri.TryGetValue(normKod, out yeniId);
            }

            if (!string.IsNullOrEmpty(yeniId))
            {
                bankaIdleri[normKod] = yeniId;
                Log(string.Format("  ℹ️ [API] '{0}' bankasi Forza'da yoktu, devir icin otomatik olusturuldu.", temizKod), 0);
                return yeniId;
            }
            return "";
        }

        string IslemDurumuIdGetir(string arananAciklama, string varsayilanGuid)
        {
            foreach (JToken t in Dizi(GetJson("/api/TransactionStates/getall")))
            {
                JToken st = ((JObject)t)["status"];
                if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                if (Norm(Str(t, "description")) == Norm(arananAciklama))
                {
                    string id = Str(t, "id");
                    if (id.Length > 0) return id;
                }
            }
            return varsayilanGuid;
        }

        /// <summary>
        /// dt kolonlari: KOD (BankaKodu), FIRMAADI, PARABIRIMI, BAKIYE, GBAKIYE, KBAKIYE, KUR
        /// BAKIYE &gt; 0 -> Gelir Bordrosu (JoinType=6, BaGelir, IsInput=true)
        /// BAKIYE &lt; 0 -> Gider Bordrosu (JoinType=6, Gider, IsInput=false)
        /// </summary>
        public ApiAktarimSonuc BankaDevirAktar(DataTable dt, DateTime devirTarihi)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak banka devir bakiyesi bulunamadi.", 0);
                return sonuc;
            }

            string baGelirId = BelgeTipiIdGetir(6, "BaGelir");
            string baGiderId = BelgeTipiIdGetir(6, "Gider");
            if (string.IsNullOrEmpty(baGelirId) || string.IsNullOrEmpty(baGiderId))
            {
                Log("  ⚠️ [API] Forza'da Banka Gelir/Gider (JoinType=6, BaGelir/Gider) belge tipleri bulunamadi!", 3);
                sonuc.Hatali++;
                return sonuc;
            }

            string subeAdi;
            string subeId = VarsayilanSubeId(out subeAdi);
            if (string.IsNullOrEmpty(subeId)) subeId = AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            string kasaId = AdlaId(ref _kasalar, "/api/Cashiers/getall", "MERKEZ");
            string kullaniciId = KullaniciId.Length > 0 ? KullaniciId : BosGuid;
            string isletmeId = IsletmeId.Length > 0 ? IsletmeId : BosGuid;

            Dictionary<string, string> bankaIdleri = BankaHesapSozluguGetir();

            // Mevcut banka devir bordrolarini (documentTypeId in [baGelirId, baGiderId] + specialCode1='Devir') hizla kontrol et
            HashSet<string> mevcutPayNumaralari = new HashSet<string>();
            if (IsletmeId.Length > 0)
            {
                JObject flt = new JObject();
                JObject cBiz = new JObject();
                cBiz["ColumnName"] = "businessId";
                cBiz["Operator"] = "=";
                cBiz["Value"] = new JArray(IsletmeId);
                cBiz["AndOp"] = new JArray();
                cBiz["OrOp"] = new JArray();
                JObject cDoc = new JObject();
                cDoc["ColumnName"] = "documentTypeId";
                cDoc["Operator"] = "in";
                cDoc["Value"] = new JArray(baGelirId, baGiderId);
                cDoc["AndOp"] = new JArray();
                cDoc["OrOp"] = new JArray();
                JObject cDev = new JObject();
                cDev["ColumnName"] = "specialCode1";
                cDev["Operator"] = "=";
                cDev["Value"] = new JArray("Devir");
                cDev["AndOp"] = new JArray();
                cDev["OrOp"] = new JArray();
                flt["AndOp"] = new JArray(cBiz, cDoc, cDev);
                flt["OrOp"] = new JArray();

                string url = "/api/Payments/getlist?pageNumber=1&viewCount=1000&filterParameters="
                    + Uri.EscapeDataString(flt.ToString(Formatting.None)) + "&orderParameters=[]&search=";
                foreach (JToken p in Dizi(GetJson(url), "payments"))
                {
                    JToken st = ((JObject)p)["status"];
                    if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                    string pNo = Norm(Str(p, "payNumber"));
                    if (pNo.Length > 0) mevcutPayNumaralari.Add(pNo);
                }
            }

            DateTime bordroTarihi = new DateTime(devirTarihi.Year, devirTarihi.Month, devirTarihi.Day, 1, 0, 0);
            int sira = 0;
            foreach (DataRow r in dt.Rows)
            {
                sira++;
                _ilerleme(sira, dt.Rows.Count);

                string bankaKod = S(r, "KOD");
                decimal bakiye = D(r, "BAKIYE");
                if (bankaKod.Length == 0 || Math.Abs(bakiye) < 0.01m) continue;

                string vegaPb = S(r, "PARABIRIMI");
                string paraId = ParaBirimiId(vegaPb);
                string normPbKod = (Norm(vegaPb) == "$" || Norm(vegaPb) == "USD") ? "USD" : ((Norm(vegaPb) == "€" || Norm(vegaPb) == "EUR") ? "EUR" : "TRY");

                string bankaHesapId = BankaHesapIdGetirVeyaOlustur(bankaIdleri, bankaKod, paraId);
                if (string.IsNullOrEmpty(bankaHesapId))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ⚠️ [API] Banka Forza'da bulunamadi ve olusturulamadi, devir atlandi: {0}", bankaKod), 2);
                    _dosyaLog("Banka Forza'da Yok (Devir atlandi): " + bankaKod, "BankaDevirLog");
                    continue;
                }

                bool pozitifMi = (bakiye > 0m);
                string docTypeId = pozitifMi ? baGelirId : baGiderId;
                string payNumber = (pozitifMi ? "BDGF" : "BDCF") + devirTarihi.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "_" + Kisalt(Norm(bankaKod).Replace(" ", ""), 10);
                if (normPbKod != "TRY") payNumber += "_" + normPbKod;

                if (mevcutPayNumaralari.Contains(Norm(payNumber)))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ℹ️ [API] Banka devir bordrosu zaten mevcut, atlandi: {0} ({1})", bankaKod, payNumber), 0);
                    continue;
                }

                decimal gBakiye = Math.Round(Math.Abs(D(r, "GBAKIYE")), 2);
                decimal kBakiye = Math.Round(Math.Abs(D(r, "KBAKIYE")), 4);
                decimal kur = D(r, "KUR");
                if (kur <= 0m || normPbKod == "TRY")
                {
                    kur = 1m;
                    kBakiye = gBakiye;
                }

                JObject p = new JObject();
                p["documentTypeId"] = docTypeId;
                p["payNumber"] = payNumber;
                p["date"] = Tarih(bordroTarihi);
                p["documentKindId"] = BosGuid;
                p["userId"] = kullaniciId;
                p["specialCode1"] = "Devir";
                p["specialCode2"] = "";
                p["specialCode3"] = "";
                p["specialCode4"] = "";
                p["specialCode5"] = "";
                p["businessId"] = isletmeId;
                p["branchId"] = subeId;
                p["grandTotal"] = gBakiye;
                p["currencyUnitId"] = paraId;
                p["currencyUnitAmount"] = kBakiye;
                p["currencyUnitRate"] = kur;
                p["isWriteToCustomer"] = true;
                p["description1"] = "Vega Banka Devir (" + bankaKod + ")";
                p["description2"] = "";

                ForzaApiResponse pr = PostJson("/api/Payments/add", p);
                string paymentId = "";
                if (pr.Success && !string.IsNullOrWhiteSpace(pr.ResponseBody))
                {
                    try
                    {
                        JObject py = JObject.Parse(pr.ResponseBody);
                        paymentId = Str(py["data"], "id");
                        if (paymentId.Length == 0) paymentId = Str(py, "id");
                    }
                    catch { }
                }
                if (string.IsNullOrEmpty(paymentId))
                {
                    sonuc.Hatali++;
                    string h = pr.ErrorMessage ?? pr.ResponseBody;
                    Log(string.Format("  ⚠️ [API] Banka devir basligi olusturulamadi: {0} -> {1}", bankaKod, Kisa(h, 250)), 3);
                    _dosyaLog("HATA BankaDevir Payments/add (" + bankaKod + "): " + h, "BankaDevirLog");
                    continue;
                }

                JObject d = new JObject();
                d["paymentId"] = paymentId;
                d["description1"] = "BankaDevir";
                d["description2"] = "";
                d["amount"] = gBakiye;
                d["currencyUnitId"] = paraId;
                d["currencyUnitAmount"] = kBakiye;
                d["reportCurrencyUnitId"] = BosGuid;
                d["reportCurrencyUnitAmount"] = 0m;
                d["currencyUnitRate"] = kur;
                d["reportCurrencyUnitRate"] = 0m;
                d["projectId"] = BosGuid;
                d["bankAccountId"] = bankaHesapId;
                d["cashierId"] = kasaId;
                d["customerId"] = BosGuid;
                d["customerName"] = Kisalt(bankaKod, 150);
                d["paymentType"] = 6; // Dekont
                d["trackKey"] = BosGuid;
                d["maturityDate"] = Tarih(bordroTarihi);
                d["bankCardContractDetailId"] = BosGuid;
                d["paymentTypeDescription"] = "";

                ForzaApiResponse dr = PostJson("/api/PaymentDetails/Add", d);
                if (dr.Success)
                {
                    sonuc.Basarili++;
                    mevcutPayNumaralari.Add(Norm(payNumber));
                    Log(string.Format("  ✅ [API] Banka devir aktarildi: {0} ({1}: {2:N2} {3})",
                        bankaKod, pozitifMi ? "Gelir/Borc" : "Gider/Alacak", normPbKod == "TRY" ? gBakiye : kBakiye, normPbKod), 1);
                }
                else
                {
                    _api.Get("/api/Payments/suspend?Id=" + paymentId);
                    sonuc.Hatali++;
                    string hd = dr.ErrorMessage ?? dr.ResponseBody;
                    Log(string.Format("  ⚠️ [API] Banka devir detayi eklenemedi: {0} -> {1}", bankaKod, Kisa(hd, 250)), 3);
                    _dosyaLog("HATA BankaDevir PaymentDetails/Add (" + bankaKod + "): " + hd, "BankaDevirLog");
                }
            }

            return sonuc;
        }

        /// <summary>
        /// Cek Devir (paymentType=2), Senet Devir (paymentType=3), Visa/Pos Devir (paymentType=4) kayitlarini
        /// Giris Bordrosu (EvrakDevir) [JoinType=4, ShortName=EvrDevGir, IsWriteToCustomer=false] + PaymentDetails + Transactions ile aktarir.
        /// dt kolonlari: HRK_IND, IND, FIRMAKODU, FIRMAADI, KOD (BankaKodu), TUTAR, KUR, PARABIRIMI, VADE, BELGENO, KESIDEYERI, TAKIPNO, ACIKLAMA
        /// </summary>
        public ApiAktarimSonuc EvrakDevirAktar(DataTable dt, int odemeTipi, DateTime devirTarihi, string modulEtiketi)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log(string.Format("  ℹ️ [API] Aktarilacak {0} kaydi bulunamadi.", modulEtiketi), 0);
                return sonuc;
            }

            string evrDevGirId = BelgeTipiIdGetir(4, "EvrDevGir");
            if (string.IsNullOrEmpty(evrDevGirId))
            {
                Log("  ⚠️ [API] Forza'da Evrak Devir Giris (JoinType=4, EvrDevGir) belge tipi bulunamadi!", 3);
                sonuc.Hatali++;
                return sonuc;
            }

            // Durum: Cek/Senet icin "Portfoyde" (6b400cf3-...), Visa icin "Tahsil Edilecek" (1ea79e85-...)
            string durumId = (odemeTipi == 4)
                ? IslemDurumuIdGetir("Tahsil Edilecek", "1ea79e85-f85a-41fd-ba30-334bcf9ada18")
                : IslemDurumuIdGetir("Portföyde", "6b400cf3-d1ae-4ccc-b27d-08da9d3f6938");

            string subeAdi;
            string subeId = VarsayilanSubeId(out subeAdi);
            if (string.IsNullOrEmpty(subeId)) subeId = AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            string kasaId = AdlaId(ref _kasalar, "/api/Cashiers/getall", "MERKEZ");
            string kullaniciId = KullaniciId.Length > 0 ? KullaniciId : BosGuid;
            string isletmeId = IsletmeId.Length > 0 ? IsletmeId : BosGuid;

            // Cari ve Banka sozluklerini hazirla
            List<string> cariKodlari = new List<string>();
            foreach (DataRow r in dt.Rows)
            {
                string ck = S(r, "FIRMAKODU");
                if (ck.Length > 0 && !cariKodlari.Contains(ck)) cariKodlari.Add(ck);
            }
            MusterileriGetir(cariKodlari);
            Dictionary<string, string> bankaIdleri = (odemeTipi == 2 || odemeTipi == 4) ? BankaHesapSozluguGetir() : new Dictionary<string, string>();

            // Mevcut EvrDevGir bordrolarini kontrol et (mukerrer engelleme)
            HashSet<string> mevcutPayNumaralari = new HashSet<string>();
            if (IsletmeId.Length > 0)
            {
                JObject flt = new JObject();
                JObject cBiz = new JObject();
                cBiz["ColumnName"] = "businessId";
                cBiz["Operator"] = "=";
                cBiz["Value"] = new JArray(IsletmeId);
                cBiz["AndOp"] = new JArray();
                cBiz["OrOp"] = new JArray();
                JObject cDoc = new JObject();
                cDoc["ColumnName"] = "documentTypeId";
                cDoc["Operator"] = "=";
                cDoc["Value"] = new JArray(evrDevGirId);
                cDoc["AndOp"] = new JArray();
                cDoc["OrOp"] = new JArray();
                flt["AndOp"] = new JArray(cBiz, cDoc);
                flt["OrOp"] = new JArray();

                string url = "/api/Payments/getlist?pageNumber=1&viewCount=2000&filterParameters="
                    + Uri.EscapeDataString(flt.ToString(Formatting.None)) + "&orderParameters=[]&search=";
                foreach (JToken p in Dizi(GetJson(url), "payments"))
                {
                    JToken st = ((JObject)p)["status"];
                    if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                    string pNo = Norm(Str(p, "payNumber"));
                    if (pNo.Length > 0) mevcutPayNumaralari.Add(pNo);
                }
            }

            string onEk = odemeTipi == 2 ? "CEKD" : (odemeTipi == 3 ? "SEND" : "VISD");
            DateTime bordroTarihi = new DateTime(devirTarihi.Year, devirTarihi.Month, devirTarihi.Day, 1, 0, 0);
            ParaBirimleriniYukle();

            // Paralel gonderim oncesi eksik banka kodlarini tek seferde hazirla ve on-filtrelemeyi tamamla
            List<DataRow> gonderilecekEvraklar = new List<DataRow>();
            foreach (DataRow r in dt.Rows)
            {
                string cariKod = S(r, "FIRMAKODU");
                decimal tutar = Math.Round(Math.Abs(D(r, "TUTAR")), 2);
                if (tutar <= 0m) continue;

                string musteriId = BosGuid;
                if (cariKod.Length == 0 || !_musteriIdleri.TryGetValue(Norm(cariKod), out musteriId) || string.IsNullOrEmpty(musteriId))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ⚠️ [API] Cari Forza'da bulunamadi, {0} atlandi: {1} (Once 'Cariler Genel' modulunu aktariniz)", modulEtiketi, cariKod), 2);
                    _dosyaLog(modulEtiketi + " - Cari Forza'da Yok: " + cariKod, "CariEvrakDevirBelgesi");
                    continue;
                }

                string hrkInd = S(r, "HRK_IND");
                if (hrkInd.Length == 0) hrkInd = (gonderilecekEvraklar.Count + 1).ToString(CultureInfo.InvariantCulture);
                string payNumber = onEk + "_" + hrkInd;
                if (mevcutPayNumaralari.Contains(Norm(payNumber)))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ℹ️ [API] {0} kaydi zaten mevcut, atlandi: {1} ({2})", modulEtiketi, payNumber, cariKod), 0);
                    continue;
                }

                if (odemeTipi == 2 || odemeTipi == 4)
                {
                    string bankaKod = S(r, "KOD");
                    if (bankaKod.Length == 0) bankaKod = "GENEL BANKA";
                    string paraId = ParaBirimiId(S(r, "PARABIRIMI"));
                    string bHesapId = BankaHesapIdGetirVeyaOlustur(bankaIdleri, bankaKod, paraId);
                    if (string.IsNullOrEmpty(bHesapId))
                    {
                        sonuc.Atlanan++;
                        Log(string.Format("  ⚠️ [API] Banka Forza'da bulunamadi ve olusturulamadi, {0} atlandi: Banka [{1}] / Cari [{2}]", modulEtiketi, bankaKod, cariKod), 2);
                        _dosyaLog(modulEtiketi + " - Banka Forza'da Yok: " + bankaKod + " Cari: " + cariKod, "CariEvrakDevirBelgesi");
                        continue;
                    }
                }

                mevcutPayNumaralari.Add(Norm(payNumber));
                gonderilecekEvraklar.Add(r);
            }

            int islenenEvrak = 0;
            int basariliEvrak = 0;
            int hataliEvrak = 0;
            if (gonderilecekEvraklar.Count > 0)
            {
                Parallel.ForEach(gonderilecekEvraklar, new ParallelOptions { MaxDegreeOfParallelism = 8 }, delegate(DataRow r)
                {
                    int sira = Interlocked.Increment(ref islenenEvrak);
                    _ilerleme(sira, gonderilecekEvraklar.Count);

                    string cariKod = S(r, "FIRMAKODU");
                    string cariAd = S(r, "FIRMAADI");
                    if (cariAd.Length == 0) cariAd = cariKod;
                    decimal tutar = Math.Round(Math.Abs(D(r, "TUTAR")), 2);

                    string musteriId;
                    lock (_sozlukKilit) { _musteriIdleri.TryGetValue(Norm(cariKod), out musteriId); }

                    string hrkInd = S(r, "HRK_IND");
                    if (hrkInd.Length == 0) hrkInd = sira.ToString(CultureInfo.InvariantCulture);
                    string payNumber = onEk + "_" + hrkInd;

                    string vegaPb = S(r, "PARABIRIMI");
                    string paraId = ParaBirimiId(vegaPb);
                    string normPbKod = (Norm(vegaPb) == "$" || Norm(vegaPb) == "USD") ? "USD" : ((Norm(vegaPb) == "€" || Norm(vegaPb) == "EUR") ? "EUR" : "TRY");
                    decimal kur = D(r, "KUR");
                    if (kur <= 0m || normPbKod == "TRY") kur = 1m;
                    decimal dovizTutar = normPbKod == "TRY" ? tutar : Math.Round(tutar / kur, 4);

                    string bankaHesapId = BosGuid;
                    if (odemeTipi == 2 || odemeTipi == 4)
                    {
                        string bankaKod = S(r, "KOD");
                        if (bankaKod.Length == 0) bankaKod = "GENEL BANKA";
                        bankaIdleri.TryGetValue(Norm(bankaKod), out bankaHesapId);
                        if (string.IsNullOrEmpty(bankaHesapId)) bankaHesapId = BosGuid;
                    }

                    string belgeNo = S(r, "BELGENO");
                    string kesideYeri = S(r, "KESIDEYERI");
                    string takipNo = S(r, "TAKIPNO");
                    if (odemeTipi == 2 || odemeTipi == 3)
                    {
                        // Forza API FluentValidation: Cek (2) ve Senet (3) icin Number, Location ve TrackNumber bos olamaz
                        if (belgeNo.Length == 0) belgeNo = takipNo.Length > 0 ? takipNo : hrkInd;
                        if (takipNo.Length == 0) takipNo = belgeNo.Length > 0 ? belgeNo : hrkInd;
                        if (kesideYeri.Length == 0) kesideYeri = "MERKEZ";
                    }

                    DateTime vadeTarihi = bordroTarihi;
                    if (r.Table.Columns.Contains("VADE") && r["VADE"] != null && r["VADE"] != DBNull.Value)
                    {
                        try { vadeTarihi = Convert.ToDateTime(r["VADE"], CultureInfo.InvariantCulture); }
                        catch { vadeTarihi = bordroTarihi; }
                    }

                    JObject p = new JObject();
                    p["documentTypeId"] = evrDevGirId;
                    p["payNumber"] = payNumber;
                    p["date"] = Tarih(bordroTarihi);
                    p["documentKindId"] = BosGuid;
                    p["userId"] = kullaniciId;
                    p["specialCode1"] = "Devir";
                    p["specialCode2"] = modulEtiketi;
                    p["specialCode3"] = "";
                    p["specialCode4"] = "";
                    p["specialCode5"] = hrkInd;
                    p["businessId"] = isletmeId;
                    p["branchId"] = subeId;
                    p["grandTotal"] = tutar;
                    p["currencyUnitId"] = paraId;
                    p["currencyUnitAmount"] = dovizTutar;
                    p["currencyUnitRate"] = kur;
                    p["isWriteToCustomer"] = false; // Cari Devir bakiyeyi zaten tasidigi icin evrak devri cariyi ikinci kez etkilemez (SQL ile birebir ayni)
                    p["description1"] = Kisalt(S(r, "ACIKLAMA").Length > 0 ? S(r, "ACIKLAMA") : ("Vega " + modulEtiketi), 200);
                    p["description2"] = "";

                    ForzaApiResponse pr = PostJson("/api/Payments/add", p);
                    string paymentId = "";
                    if (pr.Success && !string.IsNullOrWhiteSpace(pr.ResponseBody))
                    {
                        try
                        {
                            JObject py = JObject.Parse(pr.ResponseBody);
                            paymentId = Str(py["data"], "id");
                            if (paymentId.Length == 0) paymentId = Str(py, "id");
                        }
                        catch { }
                    }
                    if (string.IsNullOrEmpty(paymentId))
                    {
                        Interlocked.Increment(ref hataliEvrak);
                        string hp = pr.ErrorMessage ?? pr.ResponseBody;
                        Log(string.Format("  ⚠️ [API] {0} basligi olusturulamadi ({1}): {2}", modulEtiketi, cariKod, Kisa(hp, 250)), 3);
                        _dosyaLog("HATA " + modulEtiketi + " Payments/add (" + cariKod + "): " + hp, "CariEvrakDevirBelgesi");
                        return;
                    }

                    string trackKey = Guid.NewGuid().ToString();
                    JObject d = new JObject();
                    d["paymentId"] = paymentId;
                    d["description1"] = Kisalt(S(r, "ACIKLAMA").Length > 0 ? S(r, "ACIKLAMA") : "BankaDevir", 200);
                    d["description2"] = "";
                    d["amount"] = tutar;
                    d["currencyUnitId"] = paraId;
                    d["currencyUnitAmount"] = dovizTutar;
                    d["reportCurrencyUnitId"] = BosGuid;
                    d["reportCurrencyUnitAmount"] = 0m;
                    d["currencyUnitRate"] = kur;
                    d["reportCurrencyUnitRate"] = 0m;
                    d["projectId"] = BosGuid;
                    d["bankAccountId"] = bankaHesapId;
                    d["cashierId"] = kasaId;
                    d["customerId"] = musteriId;
                    d["customerName"] = Kisalt(cariAd, 150);
                    d["paymentType"] = odemeTipi; // 2=Cek, 3=Senet, 4=Kredi Karti (Visa)
                    d["trackKey"] = trackKey;
                    d["maturityDate"] = Tarih(vadeTarihi);
                    d["checkPromissoryNoteNumber"] = belgeNo;
                    d["checkPromissoryNoteLocation"] = kesideYeri;
                    d["checkPromissoryNoteTrackNumber"] = takipNo;
                    d["bankCardContractDetailId"] = BosGuid;
                    d["paymentTypeDescription"] = "";
                    if (odemeTipi == 4)
                    {
                        d["creditCardNumber"] = belgeNo;
                        d["creditCardExpirationDate"] = "0001-01-01T00:00:00";
                        d["creditCardConfirmationCode"] = "";
                        d["creditCardInstallmentsNumber"] = "";
                    }

                    ForzaApiResponse dr = PostJson("/api/PaymentDetails/Add", d);
                    string paymentDetailId = "";
                    if (dr.Success && !string.IsNullOrWhiteSpace(dr.ResponseBody))
                    {
                        try
                        {
                            JObject dy = JObject.Parse(dr.ResponseBody);
                            JToken dok = dy["success"];
                            if (dok == null || dok.Type != JTokenType.Boolean || (bool)dok)
                            {
                                paymentDetailId = Str(dy["data"], "id");
                                if (paymentDetailId.Length == 0) paymentDetailId = Str(dy, "id");
                            }
                        }
                        catch { }
                    }

                    if (string.IsNullOrEmpty(paymentDetailId) && dr.Success)
                    {
                        // Yanitta id donmediyse getbypaymentid ile bul
                        foreach (JToken pd in Dizi(GetJson("/api/PaymentDetails/getbypaymentid?paymentid=" + paymentId)))
                        {
                            paymentDetailId = Str(pd, "id");
                            if (paymentDetailId.Length > 0) break;
                        }
                    }

                    if (!dr.Success || string.IsNullOrEmpty(paymentDetailId))
                    {
                        _api.Get("/api/Payments/suspend?Id=" + paymentId);
                        Interlocked.Increment(ref hataliEvrak);
                        string hd = dr.ErrorMessage ?? dr.ResponseBody;
                        Log(string.Format("  ⚠️ [API] {0} detayi eklenemedi ({1}): {2}", modulEtiketi, cariKod, Kisa(hd, 250)), 3);
                        _dosyaLog("HATA " + modulEtiketi + " PaymentDetails/Add (" + cariKod + "): " + hd, "CariEvrakDevirBelgesi");
                        return;
                    }

                    // Portfoy / Tahsil Edilecek durum hareketini (Transactions/add) ekle
                    JObject tr = new JObject();
                    tr["PaymentDetailId"] = paymentDetailId;
                    tr["Date"] = Tarih(bordroTarihi);
                    tr["TransactionStateId"] = durumId;
                    tr["BankAccountId"] = bankaHesapId;
                    tr["CashierId"] = kasaId;
                    tr["TrackKey"] = trackKey;
                    ForzaApiResponse trResp = PostJson("/api/Transactions/add", tr);
                    if (!trResp.Success)
                    {
                        _dosyaLog("Transactions/add uyari (" + payNumber + ") HTTP " + trResp.StatusCode + ": " + Kisa(trResp.ResponseBody, 200), "CariEvrakDevirBelgesi");
                    }

                    int bSayi = Interlocked.Increment(ref basariliEvrak);
                    if (bSayi <= 25 || bSayi % 25 == 0)
                    {
                        Log(string.Format("  ✅ [API] {0} aktarildi: {1} - {2:N2} {3} (Vade: {4:dd.MM.yyyy})",
                            modulEtiketi, cariKod, tutar, normPbKod, vadeTarihi), 1);
                    }
                });
            }
            sonuc.Basarili += basariliEvrak;
            sonuc.Hatali += hataliEvrak;

            return sonuc;
        }

        class SiparisBaslikGrubu
        {
            public string SiparisYonu;
            public string TabloAdi;
            public string DocTypeId;
            public int EvrakInd;
            public string BelgeNo;
            public DateTime Tarih;
            public string FirmaKodu;
            public string FirmaAdi;
            public string BaslikDepoKodu;
            public string ParaBirimi;
            public decimal BaslikKur;
            public string OzelKod1;
            public string OzelKod2;
            public string OzelKod3;
            public string OzelKod4;
            public string OzelKod5;
            public string OzelKod6;
            public string Aciklama;
            public bool StokHareketYaz;
            public bool CariHareketYaz;
            public List<DataRow> Satirlar = new List<DataRow>();
        }

        /// <summary>
        /// Acik (AK=0, IPTAL=0) alinan (TBLALSIPBASLIK) ve verilen (TBLVERSIPBASLIK) siparislerin
        /// yalnizca sevk edilmemis kalan miktarlarini (KALAN_MIKTAR &gt; 0) /api/Orders/add + /api/OrderDetails/add ile aktarir.
        /// </summary>
        public ApiAktarimSonuc KalanSiparisAktar(DataTable dtAlinan, DataTable dtVerilen, Action<string, int> onBasariliBaslik)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            int alinanSatir = dtAlinan != null ? dtAlinan.Rows.Count : 0;
            int verilenSatir = dtVerilen != null ? dtVerilen.Rows.Count : 0;
            if (alinanSatir == 0 && verilenSatir == 0)
            {
                Log("  ℹ️ [API] Aktarilacak acik / kalan siparis bulunamadi.", 0);
                return sonuc;
            }

            string alSipId = BelgeTipiIdGetir(8, "AlSip");
            string verSipId = BelgeTipiIdGetir(8, "VerSip");
            if (string.IsNullOrEmpty(alSipId) && string.IsNullOrEmpty(verSipId))
            {
                Log("  ⚠️ [API] Forza'da Alinan/Verilen Siparis (JoinType=8, AlSip/VerSip) belge tipleri bulunamadi!", 3);
                sonuc.Hatali++;
                return sonuc;
            }

            string subeAdi;
            string varsayilanSubeId = VarsayilanSubeId(out subeAdi);
            if (string.IsNullOrEmpty(varsayilanSubeId)) varsayilanSubeId = AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            string varsayilanKasaId = IsletmeVarsayilanKasaIdGetir();
            string kullaniciId = KullaniciId.Length > 0 ? KullaniciId : BosGuid;
            string isletmeId = IsletmeId.Length > 0 ? IsletmeId : BosGuid;
            ParaBirimleriniYukle();
            string trId = ParaBirimiId("TL");

            // Satirlari siparis basligina gore grupla
            List<SiparisBaslikGrubu> tumGruplar = new List<SiparisBaslikGrubu>();
            Dictionary<string, SiparisBaslikGrubu> grupHaritasi = new Dictionary<string, SiparisBaslikGrubu>();

            Action<DataTable, string, string, string> tabloGrupla = delegate(DataTable dt, string yon, string tabloAdi, string docTypeId)
            {
                if (dt == null || dt.Rows.Count == 0 || string.IsNullOrEmpty(docTypeId)) return;
                foreach (DataRow r in dt.Rows)
                {
                    decimal kalan = D(r, "KALAN_MIKTAR");
                    if (kalan <= 0.0001m) continue;
                    int evrakInd = I(r, "EVRAK_IND");
                    string anahtar = yon + "|" + evrakInd.ToString(CultureInfo.InvariantCulture);
                    SiparisBaslikGrubu g;
                    if (!grupHaritasi.TryGetValue(anahtar, out g))
                    {
                        DateTime trh = DateTime.Today;
                        if (r.Table.Columns.Contains("TARIH") && r["TARIH"] != null && r["TARIH"] != DBNull.Value)
                        {
                            try { trh = Convert.ToDateTime(r["TARIH"], CultureInfo.InvariantCulture); }
                            catch { trh = DateTime.Today; }
                        }
                        string bNo = S(r, "BELGENO");
                        if (bNo.Length == 0) bNo = (yon == "ALSIP" ? "ASIP_" : "VSIP_") + evrakInd.ToString(CultureInfo.InvariantCulture);

                        g = new SiparisBaslikGrubu();
                        g.SiparisYonu = yon;
                        g.TabloAdi = tabloAdi;
                        g.DocTypeId = docTypeId;
                        g.EvrakInd = evrakInd;
                        g.BelgeNo = bNo;
                        g.Tarih = trh;
                        g.FirmaKodu = S(r, "FIRMAKODU");
                        g.FirmaAdi = S(r, "FIRMAADI");
                        g.BaslikDepoKodu = S(r, "BASLIK_DEPOKODU");
                        g.ParaBirimi = S(r, "PARABIRIMI");
                        g.BaslikKur = D(r, "BASLIK_KUR");
                        if (g.BaslikKur <= 0m) g.BaslikKur = 1m;
                        g.OzelKod1 = S(r, "OZELKOD1");
                        g.OzelKod2 = S(r, "OZELKOD2");
                        g.OzelKod3 = S(r, "OZELKOD3");
                        g.OzelKod4 = S(r, "OZELKOD4");
                        g.OzelKod5 = S(r, "OZELKOD5");
                        g.OzelKod6 = S(r, "OZELKOD6");
                        g.Aciklama = S(r, "BASLIK_ACIKLAMA");
                        g.StokHareketYaz = I(r, "STOKHAREKETEYAZ") != 0;
                        g.CariHareketYaz = I(r, "CARIHAREKETEYAZ") != 0;
                        grupHaritasi[anahtar] = g;
                        tumGruplar.Add(g);
                    }
                    g.Satirlar.Add(r);
                }
            };

            tabloGrupla(dtAlinan, "ALSIP", "TBLALSIPBASLIK", alSipId);
            tabloGrupla(dtVerilen, "VERSIP", "TBLVERSIPBASLIK", verSipId);

            if (tumGruplar.Count == 0)
            {
                Log("  ℹ️ [API] Kalan miktari 0'dan buyuk acik siparis bulunamadi.", 0);
                return sonuc;
            }

            Log(string.Format("  ℹ️ [API] {0} acik siparis basligi ({1} kalan kalem) kontrol ediliyor...", tumGruplar.Count, alinanSatir + verilenSatir), 0);

            // Tum cari, stok, depo, sube, kasa ve belge cinslerini paralel islem oncesi tek seferde hazirla
            List<string> cariKodlari = new List<string>();
            List<string> stokKodlari = new List<string>();
            HashSet<string> depoKodlari = new HashSet<string>();
            HashSet<string> belgeCinsAdlari = new HashSet<string>();
            depoKodlari.Add("MERKEZ");

            foreach (SiparisBaslikGrubu g in tumGruplar)
            {
                if (g.FirmaKodu.Length > 0 && !cariKodlari.Contains(g.FirmaKodu)) cariKodlari.Add(g.FirmaKodu);
                if (g.BaslikDepoKodu.Length > 0) depoKodlari.Add(g.BaslikDepoKodu);
                if (g.OzelKod5.Length > 0) belgeCinsAdlari.Add(g.OzelKod5);
                foreach (DataRow r in g.Satirlar)
                {
                    string sk = S(r, "STOKKODU");
                    if (sk.Length > 0 && !stokKodlari.Contains(sk)) stokKodlari.Add(sk);
                    string dk = S(r, "SATIR_DEPOKODU");
                    if (dk.Length > 0) depoKodlari.Add(dk);
                    string tk = S(r, "TEVKIFATKODU");
                    if (tk.Length > 0) KdvIstisnaId(tk);
                }
            }

            MusterileriGetir(cariKodlari);
            UrunleriGetir(stokKodlari);
            AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            AdlaId(ref _kasalar, "/api/Cashiers/getall", "MERKEZ");
            foreach (string dk in depoKodlari) DepoIdGetirVeyaOlustur(dk);
            foreach (string bc in belgeCinsAdlari) BelgeCinsiAdiIdBul(bc);

            // Mevcut siparisleri Forza'dan (/api/Orders/getorderlist) cekip mukerrer aktarmayi onle
            HashSet<string> mevcutSiparisAnahtarlari = new HashSet<string>();
            HashSet<string> mevcutOzelKodAnahtarlari = new HashSet<string>();
            if (IsletmeId.Length > 0)
            {
                JArray docIds = new JArray();
                if (!string.IsNullOrEmpty(alSipId)) docIds.Add(alSipId);
                if (!string.IsNullOrEmpty(verSipId)) docIds.Add(verSipId);

                JObject flt = new JObject();
                JObject cBiz = new JObject();
                cBiz["ColumnName"] = "businessId";
                cBiz["Operator"] = "=";
                cBiz["Value"] = new JArray(IsletmeId);
                cBiz["AndOp"] = new JArray();
                cBiz["OrOp"] = new JArray();
                JObject cDoc = new JObject();
                cDoc["ColumnName"] = "documentTypeId";
                cDoc["Operator"] = "in";
                cDoc["Value"] = docIds;
                cDoc["AndOp"] = new JArray();
                cDoc["OrOp"] = new JArray();
                flt["AndOp"] = new JArray(cBiz, cDoc);
                flt["OrOp"] = new JArray();

                int sayfa = 1;
                while (sayfa <= 10)
                {
                    string url = "/api/Orders/getorderlist?pageNumber=" + sayfa.ToString(CultureInfo.InvariantCulture)
                        + "&viewCount=2000&filterParameters=" + Uri.EscapeDataString(flt.ToString(Formatting.None)) + "&orderParameters=[]&search=";
                    JArray sipDizi = Dizi(GetJson(url), "orders");
                    if (sipDizi.Count == 0) break;

                    foreach (JToken o in sipDizi)
                    {
                        JToken st = ((JObject)o)["status"];
                        if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                        string dtId = Str(o, "documentTypeId").ToLowerInvariant();
                        string no = Norm(Str(o, "number"));
                        string cId = Str(o, "customerId").ToLowerInvariant();
                        string sp5 = Norm(Str(o, "specialCode5"));
                        if (sp5.Length > 0) mevcutOzelKodAnahtarlari.Add(dtId + "|IND:" + sp5);

                        DateTime oTrh;
                        if (DateTime.TryParse(Str(o, "date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out oTrh))
                            mevcutSiparisAnahtarlari.Add(dtId + "|" + no + "|" + cId + "|" + oTrh.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
                        else
                            mevcutSiparisAnahtarlari.Add(dtId + "|" + no + "|" + cId);
                    }
                    if (sipDizi.Count < 2000) break;
                    sayfa++;
                }
            }

            // Eksik urun birimlerini (ProductUnits) otomatik tamamla ve gonderilecek siparisleri filtrele
            List<SiparisBaslikGrubu> gonderilecekGruplar = new List<SiparisBaslikGrubu>();
            foreach (SiparisBaslikGrubu g in tumGruplar)
            {
                if (g.FirmaKodu.Length == 0)
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ⚠️ [API] Siparisin carisi bos oldugu icin atlandi: {0} ({1})", g.BelgeNo, g.SiparisYonu), 2);
                    _dosyaLog("Carisiz Siparis Atlandi: " + g.BelgeNo + " (" + g.SiparisYonu + ")", "KalanSiparisLog");
                    continue;
                }

                string musteriId;
                if (!_musteriIdleri.TryGetValue(Norm(g.FirmaKodu), out musteriId) || string.IsNullOrEmpty(musteriId))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ⚠️ [API] Cari Forza'da bulunamadi, kalan siparis atlandi: {0} - Belge [{1}] (Once 'Cariler Genel' modulunu aktariniz)", g.FirmaKodu, g.BelgeNo), 2);
                    _dosyaLog("Cari Forza'da Yok: " + g.FirmaKodu + " Siparis: " + g.BelgeNo, "KalanSiparisLog");
                    continue;
                }

                string dtLow = g.DocTypeId.ToLowerInvariant();
                string cLow = musteriId.ToLowerInvariant();
                string mukerrer1 = dtLow + "|" + Norm(g.BelgeNo) + "|" + cLow + "|" + g.Tarih.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                string mukerrer2 = dtLow + "|" + Norm(g.BelgeNo) + "|" + cLow;
                string mukerrerInd = dtLow + "|IND:" + g.EvrakInd.ToString(CultureInfo.InvariantCulture);

                if (mevcutSiparisAnahtarlari.Contains(mukerrer1) || mevcutSiparisAnahtarlari.Contains(mukerrer2) || mevcutOzelKodAnahtarlari.Contains(mukerrerInd))
                {
                    sonuc.Atlanan++;
                    if (onBasariliBaslik != null) onBasariliBaslik(g.TabloAdi, g.EvrakInd);
                    if (tumGruplar.Count <= 30)
                        Log(string.Format("  ℹ️ [API] Siparis Forza'da zaten mevcut, atlandi: {0} ({1})", g.BelgeNo, g.FirmaKodu), 0);
                    continue;
                }

                // Stok ve birim dogrulamasi
                List<string> eksikStoklar = new List<string>();
                foreach (DataRow r in g.Satirlar)
                {
                    string sk = S(r, "STOKKODU");
                    string urunId;
                    if (sk.Length == 0 || !_urunIdleri.TryGetValue(Norm(sk), out urunId) || string.IsNullOrEmpty(urunId))
                    {
                        string etk = sk.Length == 0 ? "(stoksuz satir)" : sk;
                        if (!eksikStoklar.Contains(etk)) eksikStoklar.Add(etk);
                        continue;
                    }

                    string birimAdi = S(r, "BIRIMADI");
                    if (birimAdi.Length == 0) birimAdi = "ADET";
                    string puId = UrunBirimId(urunId, birimAdi);
                    if (string.IsNullOrEmpty(puId))
                    {
                        string unitId = BirimId(birimAdi, true);
                        if (!string.IsNullOrEmpty(unitId))
                        {
                            JObject bn = new JObject();
                            bn["ProductId"] = urunId;
                            bn["UnitId"] = unitId;
                            bn["Factor"] = 1m;
                            bn["Description"] = "";
                            bn["IsMainUnit"] = true;
                            bn["IsDefault"] = true;
                            bn["Width"] = 0;
                            bn["Length"] = 0;
                            bn["Height"] = 0;
                            bn["NetWeight"] = 0;
                            bn["GrossWeight"] = 0;
                            ForzaApiResponse ur = PostJson("/api/ProductUnits/add", bn);
                            if (ur.Success)
                            {
                                lock (_sozlukKilit) { _urunBirimleri.Remove(urunId); }
                                puId = UrunBirimId(urunId, birimAdi);
                            }
                        }
                    }
                    if (string.IsNullOrEmpty(puId))
                    {
                        string etk = sk + "[" + birimAdi + "]";
                        if (!eksikStoklar.Contains(etk)) eksikStoklar.Add(etk);
                    }
                }

                if (eksikStoklar.Count > 0)
                {
                    sonuc.Atlanan++;
                    string eksStr = string.Join(", ", eksikStoklar.Take(4).ToArray());
                    if (eksikStoklar.Count > 4) eksStr += " (+" + (eksikStoklar.Count - 4) + ")";
                    Log(string.Format("  ⚠️ [API] Siparis atlandi (Forza'da olmayan stok: {0}) -> Belge [{1}] / Cari [{2}]", eksStr, g.BelgeNo, g.FirmaKodu), 2);
                    _dosyaLog("Stok Forza'da Yok (" + eksStr + ") -> Siparis: " + g.BelgeNo + " Cari: " + g.FirmaKodu, "KalanSiparisLog");
                    continue;
                }

                mevcutSiparisAnahtarlari.Add(mukerrer1);
                mevcutOzelKodAnahtarlari.Add(mukerrerInd);
                gonderilecekGruplar.Add(g);
            }

            int islenenSiparis = 0;
            int basariliSiparis = 0;
            int hataliSiparis = 0;
            if (gonderilecekGruplar.Count > 0)
            {
                Parallel.ForEach(gonderilecekGruplar, new ParallelOptions { MaxDegreeOfParallelism = 6 }, delegate(SiparisBaslikGrubu g)
                {
                    int sira = Interlocked.Increment(ref islenenSiparis);
                    _ilerleme(sira, gonderilecekGruplar.Count);

                    string musteriId = BosGuid;
                    string adresId = BosGuid;
                    string musteriGercekAd = g.FirmaAdi;
                    lock (_sozlukKilit)
                    {
                        string nk = Norm(g.FirmaKodu);
                        _musteriIdleri.TryGetValue(nk, out musteriId);
                        _musteriAdresIdleri.TryGetValue(nk, out adresId);
                        JObject mObj;
                        if (_musteriNesneleri.TryGetValue(nk, out mObj) && mObj != null)
                        {
                            string mAd = Str(mObj, "name");
                            if (mAd.Length > 0) musteriGercekAd = mAd;
                        }
                    }
                    if (string.IsNullOrEmpty(adresId)) adresId = BosGuid;
                    if (string.IsNullOrEmpty(musteriGercekAd)) musteriGercekAd = g.FirmaKodu;

                    string subeId = varsayilanSubeId;
                    if (g.OzelKod1.Length > 0 && _subeler != null)
                    {
                        string sb;
                        if (_subeler.TryGetValue(Norm(g.OzelKod1), out sb) && sb.Length > 0) subeId = sb;
                    }
                    string kasaId = varsayilanKasaId;
                    if (g.OzelKod2.Length > 0 && _kasalar != null)
                    {
                        string ks;
                        if (_kasalar.TryGetValue(Norm(g.OzelKod2), out ks) && ks.Length > 0) kasaId = ks;
                    }
                    string baslikDepoId = BosGuid;
                    if (_depolar != null)
                    {
                        string dpKod = g.BaslikDepoKodu.Length > 0 ? g.BaslikDepoKodu : "MERKEZ";
                        if (!_depolar.TryGetValue(Norm(dpKod), out baslikDepoId) || string.IsNullOrEmpty(baslikDepoId))
                        {
                            if (!_depolar.TryGetValue("MERKEZ", out baslikDepoId))
                            {
                                foreach (KeyValuePair<string, string> kv in _depolar) { baslikDepoId = kv.Value; break; }
                            }
                        }
                    }
                    if (string.IsNullOrEmpty(baslikDepoId)) baslikDepoId = BosGuid;

                    string docKindId = BosGuid;
                    if (g.OzelKod5.Length > 0 && _belgeCinsleri != null)
                    {
                        string dkId;
                        if (_belgeCinsleri.TryGetValue(Norm(g.OzelKod5), out dkId) && dkId.Length > 0) docKindId = dkId;
                    }

                    string paraId = ParaBirimiId(g.ParaBirimi);
                    string normPb = (Norm(g.ParaBirimi) == "$" || Norm(g.ParaBirimi) == "USD") ? "USD" : ((Norm(g.ParaBirimi) == "€" || Norm(g.ParaBirimi) == "EUR") ? "EUR" : "TRY");
                    decimal baslikKur = (normPb == "TRY" || g.BaslikKur <= 0m) ? 1m : g.BaslikKur;

                    List<JObject> detaylar = new List<JObject>();
                    decimal topBrut = 0m;
                    decimal topSatirIsk = 0m;
                    decimal topNet = 0m;
                    decimal topKdv = 0m;
                    decimal topTevkifat = 0m;
                    decimal topOiv = 0m;
                    decimal topOtv = 0m;
                    decimal topMasraf = 0m;
                    decimal topIndirim = 0m;
                    int satirSira = 0;

                    foreach (DataRow r in g.Satirlar)
                    {
                        satirSira++;
                        string sk = S(r, "STOKKODU");
                        string urunId;
                        lock (_sozlukKilit) { _urunIdleri.TryGetValue(Norm(sk), out urunId); }
                        string birimAdi = S(r, "BIRIMADI");
                        if (birimAdi.Length == 0) birimAdi = "ADET";
                        string puId = UrunBirimId(urunId, birimAdi);

                        string satirDepoKod = S(r, "SATIR_DEPOKODU");
                        string satirDepoId = baslikDepoId;
                        if (satirDepoKod.Length > 0 && _depolar != null)
                        {
                            string sdp;
                            if (_depolar.TryGetValue(Norm(satirDepoKod), out sdp) && sdp.Length > 0) satirDepoId = sdp;
                        }

                        decimal sipMiktar = D(r, "SIPARIS_MIKTAR");
                        decimal kalanMiktar = D(r, "KALAN_MIKTAR");
                        decimal oran = (sipMiktar > 0m && kalanMiktar < sipMiktar) ? (kalanMiktar / sipMiktar) : 1m;

                        decimal birimFiyat = D(r, "BIRIM_FIYAT");
                        decimal satirKur = D(r, "SATIR_KUR");
                        if (normPb == "TRY" || satirKur <= 0m) satirKur = baslikKur;

                        decimal brutTutar = Math.Round(kalanMiktar * birimFiyat, 4);
                        decimal hamGercek = D(r, "GERCEKTOPLAM");
                        decimal gercekTutar = hamGercek > 0m ? Math.Round(hamGercek * oran, 4) : brutTutar;
                        decimal iskTutar = brutTutar > gercekTutar ? Math.Round(brutTutar - gercekTutar, 4) : 0m;

                        decimal kdvOran = D(r, "KDV");
                        decimal tevkifat = Math.Round(D(r, "TEVKIFAT") * oran, 4);
                        decimal kdvTutar = Math.Round((gercekTutar * kdvOran) / 100m - tevkifat, 4);
                        if (kdvTutar < 0m) kdvTutar = 0m;
                        decimal satirToplam = Math.Round(gercekTutar + kdvTutar, 4);

                        decimal masraf = Math.Round(D(r, "MASRAF") * oran, 4);
                        decimal indirim = Math.Round(D(r, "INDIRIM") * oran, 4);

                        topBrut += brutTutar;
                        topSatirIsk += iskTutar;
                        topNet += gercekTutar;
                        topKdv += kdvTutar;
                        topTevkifat += tevkifat;
                        topMasraf += masraf;
                        topIndirim += indirim;

                        string tevKod = S(r, "TEVKIFATKODU");
                        string istisnaId = BosGuid;
                        if (tevKod.Length > 0 && _kdvIstisna != null)
                        {
                            string kId;
                            if (_kdvIstisna.TryGetValue(Norm(tevKod), out kId) && kId.Length > 0) istisnaId = kId;
                        }

                        JObject d = new JObject();
                        d["rowNumber"] = satirSira;
                        d["numberLine"] = satirSira;
                        d["productType"] = 0;
                        d["productId"] = urunId;
                        d["parentId"] = BosGuid;
                        d["productName"] = Kisalt(S(r, "MALINCINSI").Length > 0 ? S(r, "MALINCINSI") : sk, 200);
                        d["description1"] = Kisalt(S(r, "SATIR_ACIKLAMA"), 500);
                        d["description2"] = S(r, "STOKTIPI");
                        d["quantity"] = kalanMiktar;
                        d["quantityMF"] = kalanMiktar;
                        d["quantityGM"] = kalanMiktar;
                        d["productUnitId"] = puId;
                        d["warehouseId"] = satirDepoId;
                        d["targetWarehouseId"] = BosGuid;
                        d["purchasePrice"] = Math.Round(birimFiyat / satirKur, 6);
                        d["purchasePriceWithTax"] = Math.Round((birimFiyat * (1m + kdvOran / 100m)) / satirKur, 6);
                        d["valueAddedTaxFreePrice"] = birimFiyat;
                        d["valueAddedTaxFreeAmount"] = brutTutar;
                        d["discount1"] = D(r, "ISK1");
                        d["discount2"] = D(r, "ISK2");
                        d["discount3"] = D(r, "ISK3");
                        d["discount4"] = D(r, "ISK4");
                        d["discount5"] = D(r, "ISK5");
                        d["discount6"] = D(r, "ISK6");
                        d["discount7"] = 0m;
                        d["discount8"] = 0m;
                        d["discount9"] = 0m;
                        d["discount10"] = 0m;
                        d["discountAmountTotal"] = iskTutar;
                        d["subDiscountTotalOnRow"] = 0m;
                        d["discountedAmount"] = gercekTutar;
                        d["specialCommunicationTaxRate"] = D(r, "OIV");
                        d["specialCommunicationTaxAmount"] = 0m;
                        d["exciseTaxRate"] = D(r, "OTV");
                        d["exciseTaxAmount"] = 0m;
                        d["valueAddedTaxBase"] = gercekTutar;
                        d["valueAddedTaxRate"] = kdvOran;
                        d["valueAddedTaxAmount"] = kdvTutar;
                        d["valueAddedTaxExemptionRateId"] = istisnaId;
                        d["valueAddedTaxDiscount"] = tevkifat;
                        d["rowAmount"] = satirToplam;
                        d["specialExpenseAmount"] = masraf;
                        d["specialDiscountAmount"] = indirim;
                        d["costAmount"] = gercekTutar;
                        d["unitCost"] = kalanMiktar > 0m ? Math.Round(gercekTutar / kalanMiktar, 6) : gercekTutar;
                        d["projectId"] = BosGuid;
                        d["currencyUnitId"] = paraId;
                        d["currencyUnitAmount"] = normPb == "TRY" ? satirToplam : Math.Round(satirToplam / satirKur, 4);
                        d["currencyUnitRate"] = satirKur;
                        d["reportCurrencyUnitId"] = trId;
                        d["reportCurrencyUnitAmount"] = satirToplam;
                        d["reportCurrencyUnitRate"] = 1m;
                        d["maturity"] = Tarih(g.Tarih);
                        d["isValueAddedTax"] = false;
                        d["applyExemption"] = false;
                        d["isWithholding"] = tevkifat > 0m;
                        d["withholdingCode"] = tevKod;
                        d["withholdingRate"] = D(r, "TEVKIFATORAN");
                        d["withholdingDescription"] = S(r, "TEVKIFATACIKLAMA");
                        d["withholdingAmount"] = tevkifat;
                        detaylar.Add(d);
                    }

                    decimal genelToplam = Math.Round(topNet + topKdv + topOiv + topOtv + topMasraf - topIndirim, 2);
                    decimal dovizToplam = normPb == "TRY" ? genelToplam : Math.Round(genelToplam / baslikKur, 4);

                    JObject h = new JObject();
                    h["documentTypeId"] = g.DocTypeId;
                    h["number"] = g.BelgeNo;
                    h["date"] = Tarih(g.Tarih);
                    h["customerId"] = musteriId;
                    h["customerAddressId"] = adresId;
                    h["customerName"] = Kisalt(musteriGercekAd, 150);
                    h["branchId"] = subeId;
                    h["cashierId"] = kasaId;
                    h["documentKindId"] = docKindId;
                    h["warehouseId"] = baslikDepoId;
                    h["userId"] = kullaniciId;
                    h["businessId"] = isletmeId;
                    h["specialCode1"] = g.OzelKod3;
                    h["specialCode2"] = g.OzelKod4;
                    h["specialCode3"] = g.OzelKod5;
                    h["specialCode4"] = g.OzelKod6;
                    h["specialCode5"] = g.EvrakInd.ToString(CultureInfo.InvariantCulture);
                    h["subDiscount1"] = 0m;
                    h["subDiscount2"] = 0m;
                    h["subDiscount3"] = 0m;
                    h["subDiscount4"] = 0m;
                    h["subTotal"] = Math.Round(topBrut, 2);
                    h["rowDiscountTotal"] = Math.Round(topSatirIsk, 2);
                    h["subDiscountTotal"] = 0m;
                    h["discountTotal"] = Math.Round(topSatirIsk, 2);
                    h["midTotal"] = Math.Round(topNet, 2);
                    h["specialCommunicationTaxTotal"] = Math.Round(topOiv, 2);
                    h["exciseTaxTotal"] = Math.Round(topOtv, 2);
                    h["valueAddedTaxTotal"] = Math.Round(topKdv, 2);
                    h["valueAddedTaxDiscount"] = Math.Round(topTevkifat, 2);
                    h["grandTotal"] = genelToplam;
                    h["specialExpenseAmountTotal"] = Math.Round(topMasraf, 2);
                    h["specialDiscountAmountTotal"] = Math.Round(topIndirim, 2);
                    h["isEWaybill"] = false;
                    h["isEBill"] = false;
                    h["isETrade"] = false;
                    h["eWaybillStatus"] = 1;
                    h["eBillStatus"] = 1;
                    h["eTradeStatus"] = 1;
                    h["integrationStatusType"] = 2;
                    h["documentDescription"] = Kisalt(g.Aciklama.Length > 0 ? g.Aciklama : ("Vega Kalan Siparis (" + g.BelgeNo + ")"), 500);
                    h["currencyUnitId"] = paraId;
                    h["currencyUnitAmount"] = dovizToplam;
                    h["currencyUnitRate"] = baslikKur;
                    h["isPrinted"] = false;
                    h["isWriteToStock"] = g.StokHareketYaz;
                    h["isWriteToCustomer"] = g.CariHareketYaz;
                    h["status"] = true;

                    string hataMetni;
                    if (SiparisGonder(h, detaylar, out hataMetni))
                    {
                        int bSay = Interlocked.Increment(ref basariliSiparis);
                        if (onBasariliBaslik != null) onBasariliBaslik(g.TabloAdi, g.EvrakInd);
                        if (bSay <= 25 || bSay % 25 == 0)
                        {
                            Log(string.Format("  ✅ [API] Kalan siparis aktarildi ({0}): {1} - {2} ({3} kalem, {4:N2} {5})",
                                g.SiparisYonu == "ALSIP" ? "Alinan" : "Verilen", g.BelgeNo, g.FirmaKodu, detaylar.Count, normPb == "TRY" ? genelToplam : dovizToplam, normPb), 1);
                        }
                    }
                    else
                    {
                        Interlocked.Increment(ref hataliSiparis);
                        Log(string.Format("  ⚠️ [API] Kalan siparis aktarilamadi ({0} - {1}): {2}", g.BelgeNo, g.FirmaKodu, Kisa(hataMetni, 250)), 3);
                        _dosyaLog("HATA KalanSiparis (" + g.SiparisYonu + " " + g.BelgeNo + " / " + g.FirmaKodu + "): " + hataMetni, "KalanSiparisLog");
                    }
                });
            }

            sonuc.Basarili += basariliSiparis;
            sonuc.Hatali += hataliSiparis;
            return sonuc;
        }

        /// <summary>
        /// Proforma Faturalari (TBLPROFATBASLIK + TBLPROFATHAREKET, tip 24)
        /// Forza Siparis Proforma (JoinType=8, ShortName=ProSip) olarak /api/Orders/add + /api/OrderDetails/add ile aktarir.
        /// </summary>
        public ApiAktarimSonuc ProformaFaturaAktar(DataTable dtProforma, Action<int> onBasariliBaslik)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dtProforma == null || dtProforma.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak proforma fatura bulunamadi.", 0);
                return sonuc;
            }

            string proSipId = BelgeTipiIdGetir(8, "ProSip");
            if (string.IsNullOrEmpty(proSipId))
            {
                Log("  ⚠️ [API] Forza'da Siparis Proforma (JoinType=8, ProSip) belge tipi bulunamadi!", 3);
                sonuc.Hatali++;
                return sonuc;
            }

            string subeAdi;
            string varsayilanSubeId = VarsayilanSubeId(out subeAdi);
            if (string.IsNullOrEmpty(varsayilanSubeId)) varsayilanSubeId = AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            string varsayilanKasaId = IsletmeVarsayilanKasaIdGetir();
            string kullaniciId = KullaniciId.Length > 0 ? KullaniciId : BosGuid;
            string isletmeId = IsletmeId.Length > 0 ? IsletmeId : BosGuid;
            ParaBirimleriniYukle();
            string trId = ParaBirimiId("TL");

            List<SiparisBaslikGrubu> tumGruplar = new List<SiparisBaslikGrubu>();
            Dictionary<int, SiparisBaslikGrubu> grupHaritasi = new Dictionary<int, SiparisBaslikGrubu>();
            foreach (DataRow r in dtProforma.Rows)
            {
                decimal miktar = D(r, "KALAN_MIKTAR");
                if (miktar <= 0.0001m) continue;
                int evrakInd = I(r, "EVRAK_IND");
                SiparisBaslikGrubu g;
                if (!grupHaritasi.TryGetValue(evrakInd, out g))
                {
                    DateTime trh = DateTime.Today;
                    if (r.Table.Columns.Contains("TARIH") && r["TARIH"] != null && r["TARIH"] != DBNull.Value)
                    {
                        try { trh = Convert.ToDateTime(r["TARIH"], CultureInfo.InvariantCulture); }
                        catch { trh = DateTime.Today; }
                    }
                    string bNo = S(r, "BELGENO");
                    if (bNo.Length == 0) bNo = "PROF_" + evrakInd.ToString(CultureInfo.InvariantCulture);

                    g = new SiparisBaslikGrubu();
                    g.SiparisYonu = "PROSIP";
                    g.TabloAdi = "TBLPROFATBASLIK";
                    g.DocTypeId = proSipId;
                    g.EvrakInd = evrakInd;
                    g.BelgeNo = bNo;
                    g.Tarih = trh;
                    g.FirmaKodu = S(r, "FIRMAKODU");
                    g.FirmaAdi = S(r, "FIRMAADI");
                    g.BaslikDepoKodu = S(r, "BASLIK_DEPOKODU");
                    g.ParaBirimi = S(r, "PARABIRIMI");
                    g.BaslikKur = D(r, "BASLIK_KUR");
                    if (g.BaslikKur <= 0m) g.BaslikKur = 1m;
                    g.OzelKod1 = S(r, "OZELKOD1");
                    g.OzelKod2 = S(r, "OZELKOD2");
                    g.OzelKod3 = S(r, "OZELKOD3");
                    g.OzelKod4 = S(r, "OZELKOD4");
                    g.OzelKod5 = S(r, "OZELKOD5");
                    g.OzelKod6 = S(r, "OZELKOD6");
                    g.Aciklama = S(r, "BASLIK_ACIKLAMA");
                    g.StokHareketYaz = false;
                    g.CariHareketYaz = false;
                    grupHaritasi[evrakInd] = g;
                    tumGruplar.Add(g);
                }
                g.Satirlar.Add(r);
            }

            if (tumGruplar.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilabilir satiri olan proforma fatura bulunamadi.", 0);
                return sonuc;
            }

            Log(string.Format("  ℹ️ [API] {0} proforma fatura ({1} kalem) kontrol ediliyor...", tumGruplar.Count, dtProforma.Rows.Count), 0);

            List<string> cariKodlari = new List<string>();
            List<string> stokKodlari = new List<string>();
            HashSet<string> depoKodlari = new HashSet<string>();
            depoKodlari.Add("MERKEZ");
            foreach (SiparisBaslikGrubu g in tumGruplar)
            {
                if (g.FirmaKodu.Length > 0 && !cariKodlari.Contains(g.FirmaKodu)) cariKodlari.Add(g.FirmaKodu);
                if (g.BaslikDepoKodu.Length > 0) depoKodlari.Add(g.BaslikDepoKodu);
                foreach (DataRow r in g.Satirlar)
                {
                    string sk = S(r, "STOKKODU");
                    if (sk.Length > 0 && !stokKodlari.Contains(sk)) stokKodlari.Add(sk);
                    string dk = S(r, "SATIR_DEPOKODU");
                    if (dk.Length > 0) depoKodlari.Add(dk);
                }
            }
            MusterileriGetir(cariKodlari);
            UrunleriGetir(stokKodlari);
            AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            AdlaId(ref _kasalar, "/api/Cashiers/getall", "MERKEZ");
            foreach (string dk in depoKodlari) DepoIdGetirVeyaOlustur(dk);

            // Mevcut Proforma siparisleri kontrol et
            HashSet<string> mevcutAnahtarlar = new HashSet<string>();
            if (IsletmeId.Length > 0)
            {
                JObject flt = new JObject();
                JObject cBiz = new JObject();
                cBiz["ColumnName"] = "businessId";
                cBiz["Operator"] = "=";
                cBiz["Value"] = new JArray(IsletmeId);
                cBiz["AndOp"] = new JArray();
                cBiz["OrOp"] = new JArray();
                JObject cDoc = new JObject();
                cDoc["ColumnName"] = "documentTypeId";
                cDoc["Operator"] = "=";
                cDoc["Value"] = new JArray(proSipId);
                cDoc["AndOp"] = new JArray();
                cDoc["OrOp"] = new JArray();
                flt["AndOp"] = new JArray(cBiz, cDoc);
                flt["OrOp"] = new JArray();

                string url = "/api/Orders/getorderlist?pageNumber=1&viewCount=2000&filterParameters="
                    + Uri.EscapeDataString(flt.ToString(Formatting.None)) + "&orderParameters=[]&search=";
                foreach (JToken o in Dizi(GetJson(url), "orders"))
                {
                    JToken st = ((JObject)o)["status"];
                    if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                    string no = Norm(Str(o, "number"));
                    string cId = Str(o, "customerId").ToLowerInvariant();
                    string sp5 = Norm(Str(o, "specialCode5"));
                    if (sp5.Length > 0) mevcutAnahtarlar.Add("IND:" + sp5);
                    if (no.Length > 0) mevcutAnahtarlar.Add(no + "|" + cId);
                }
            }

            List<SiparisBaslikGrubu> gonderilecekler = new List<SiparisBaslikGrubu>();
            foreach (SiparisBaslikGrubu g in tumGruplar)
            {
                string musteriId;
                if (g.FirmaKodu.Length == 0 || !_musteriIdleri.TryGetValue(Norm(g.FirmaKodu), out musteriId) || string.IsNullOrEmpty(musteriId))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ⚠️ [API] Cari Forza'da bulunamadi, proforma atlandi: {0} - Belge [{1}]", g.FirmaKodu, g.BelgeNo), 2);
                    continue;
                }
                string mk1 = Norm(g.BelgeNo) + "|" + musteriId.ToLowerInvariant();
                string mk2 = "IND:" + g.EvrakInd.ToString(CultureInfo.InvariantCulture);
                if (mevcutAnahtarlar.Contains(mk1) || mevcutAnahtarlar.Contains(mk2))
                {
                    sonuc.Atlanan++;
                    if (onBasariliBaslik != null) onBasariliBaslik(g.EvrakInd);
                    continue;
                }

                bool stokEksik = false;
                foreach (DataRow r in g.Satirlar)
                {
                    string sk = S(r, "STOKKODU");
                    string urunId;
                    if (sk.Length == 0 || !_urunIdleri.TryGetValue(Norm(sk), out urunId) || string.IsNullOrEmpty(urunId))
                    {
                        stokEksik = true;
                        Log(string.Format("  ⚠️ [API] Proforma atlandi (Forza'da olmayan stok: {0}) -> Belge [{1}]", sk, g.BelgeNo), 2);
                        break;
                    }
                    string bAd = S(r, "BIRIMADI");
                    if (bAd.Length == 0) bAd = "ADET";
                    if (string.IsNullOrEmpty(UrunBirimId(urunId, bAd)))
                    {
                        string uId = BirimId(bAd, true);
                        if (!string.IsNullOrEmpty(uId))
                        {
                            JObject bn = new JObject();
                            bn["ProductId"] = urunId; bn["UnitId"] = uId; bn["Factor"] = 1m;
                            bn["Description"] = ""; bn["IsMainUnit"] = true; bn["IsDefault"] = true;
                            bn["Width"] = 0; bn["Length"] = 0; bn["Height"] = 0; bn["NetWeight"] = 0; bn["GrossWeight"] = 0;
                            if (PostJson("/api/ProductUnits/add", bn).Success)
                                lock (_sozlukKilit) { _urunBirimleri.Remove(urunId); }
                        }
                    }
                }
                if (stokEksik) { sonuc.Atlanan++; continue; }

                mevcutAnahtarlar.Add(mk1);
                mevcutAnahtarlar.Add(mk2);
                gonderilecekler.Add(g);
            }

            int islenen = 0, basarili = 0, hatali = 0;
            if (gonderilecekler.Count > 0)
            {
                Parallel.ForEach(gonderilecekler, new ParallelOptions { MaxDegreeOfParallelism = 6 }, delegate(SiparisBaslikGrubu g)
                {
                    int sira = Interlocked.Increment(ref islenen);
                    _ilerleme(sira, gonderilecekler.Count);

                    string musteriId = BosGuid, adresId = BosGuid, musteriAd = g.FirmaAdi;
                    lock (_sozlukKilit)
                    {
                        string nk = Norm(g.FirmaKodu);
                        _musteriIdleri.TryGetValue(nk, out musteriId);
                        _musteriAdresIdleri.TryGetValue(nk, out adresId);
                        JObject mo;
                        if (_musteriNesneleri.TryGetValue(nk, out mo) && mo != null && Str(mo, "name").Length > 0)
                            musteriAd = Str(mo, "name");
                    }
                    if (string.IsNullOrEmpty(adresId)) adresId = BosGuid;
                    if (string.IsNullOrEmpty(musteriAd)) musteriAd = g.FirmaKodu;

                    string baslikDepoId = BosGuid;
                    if (_depolar != null)
                    {
                        string dk = g.BaslikDepoKodu.Length > 0 ? g.BaslikDepoKodu : "MERKEZ";
                        if (!_depolar.TryGetValue(Norm(dk), out baslikDepoId) && !_depolar.TryGetValue("MERKEZ", out baslikDepoId))
                            foreach (KeyValuePair<string, string> kv in _depolar) { baslikDepoId = kv.Value; break; }
                    }
                    if (string.IsNullOrEmpty(baslikDepoId)) baslikDepoId = BosGuid;

                    string paraId = ParaBirimiId(g.ParaBirimi);
                    string normPb = (Norm(g.ParaBirimi) == "$" || Norm(g.ParaBirimi) == "USD") ? "USD" : ((Norm(g.ParaBirimi) == "€" || Norm(g.ParaBirimi) == "EUR") ? "EUR" : "TRY");
                    decimal baslikKur = (normPb == "TRY" || g.BaslikKur <= 0m) ? 1m : g.BaslikKur;

                    List<JObject> detaylar = new List<JObject>();
                    decimal topBrut = 0m, topIsk = 0m, topNet = 0m, topKdv = 0m;
                    int satirNo = 0;
                    foreach (DataRow r in g.Satirlar)
                    {
                        satirNo++;
                        string sk = S(r, "STOKKODU");
                        string urunId;
                        lock (_sozlukKilit) { _urunIdleri.TryGetValue(Norm(sk), out urunId); }
                        string bAd = S(r, "BIRIMADI"); if (bAd.Length == 0) bAd = "ADET";
                        string puId = UrunBirimId(urunId, bAd);
                        string sDepoId = baslikDepoId;
                        string sdk = S(r, "SATIR_DEPOKODU");
                        if (sdk.Length > 0 && _depolar != null && _depolar.ContainsKey(Norm(sdk))) sDepoId = _depolar[Norm(sdk)];

                        decimal miktar = D(r, "KALAN_MIKTAR");
                        decimal fiyat = D(r, "BIRIM_FIYAT");
                        decimal kur = D(r, "SATIR_KUR"); if (normPb == "TRY" || kur <= 0m) kur = baslikKur;
                        decimal brut = Math.Round(miktar * fiyat, 4);
                        decimal net = D(r, "GERCEKTOPLAM") > 0m ? Math.Round(D(r, "GERCEKTOPLAM"), 4) : brut;
                        decimal isk = brut > net ? Math.Round(brut - net, 4) : 0m;
                        decimal kdv = D(r, "KDV");
                        decimal kdvTutar = Math.Round((net * kdv) / 100m, 4);
                        decimal satirTop = Math.Round(net + kdvTutar, 4);

                        topBrut += brut; topIsk += isk; topNet += net; topKdv += kdvTutar;

                        JObject d = new JObject();
                        d["rowNumber"] = satirNo; d["numberLine"] = satirNo; d["productType"] = 0;
                        d["productId"] = urunId; d["parentId"] = BosGuid;
                        d["productName"] = Kisalt(S(r, "MALINCINSI").Length > 0 ? S(r, "MALINCINSI") : sk, 200);
                        d["description1"] = Kisalt(S(r, "SATIR_ACIKLAMA"), 500); d["description2"] = "";
                        d["quantity"] = miktar; d["quantityMF"] = miktar; d["quantityGM"] = miktar;
                        d["productUnitId"] = puId; d["warehouseId"] = sDepoId; d["targetWarehouseId"] = BosGuid;
                        d["purchasePrice"] = Math.Round(fiyat / kur, 6);
                        d["purchasePriceWithTax"] = Math.Round((fiyat * (1m + kdv / 100m)) / kur, 6);
                        d["valueAddedTaxFreePrice"] = fiyat; d["valueAddedTaxFreeAmount"] = brut;
                        d["discount1"] = D(r, "ISK1"); d["discount2"] = D(r, "ISK2"); d["discount3"] = D(r, "ISK3");
                        d["discount4"] = D(r, "ISK4"); d["discount5"] = D(r, "ISK5"); d["discount6"] = D(r, "ISK6");
                        d["discount7"] = 0m; d["discount8"] = 0m; d["discount9"] = 0m; d["discount10"] = 0m;
                        d["discountAmountTotal"] = isk; d["subDiscountTotalOnRow"] = 0m; d["discountedAmount"] = net;
                        d["specialCommunicationTaxRate"] = 0m; d["specialCommunicationTaxAmount"] = 0m;
                        d["exciseTaxRate"] = 0m; d["exciseTaxAmount"] = 0m;
                        d["valueAddedTaxBase"] = net; d["valueAddedTaxRate"] = kdv; d["valueAddedTaxAmount"] = kdvTutar;
                        d["valueAddedTaxExemptionRateId"] = BosGuid; d["valueAddedTaxDiscount"] = 0m;
                        d["rowAmount"] = satirTop; d["specialExpenseAmount"] = 0m; d["specialDiscountAmount"] = 0m;
                        d["costAmount"] = net; d["unitCost"] = miktar > 0m ? Math.Round(net / miktar, 6) : net;
                        d["projectId"] = BosGuid; d["currencyUnitId"] = paraId;
                        d["currencyUnitAmount"] = normPb == "TRY" ? satirTop : Math.Round(satirTop / kur, 4);
                        d["currencyUnitRate"] = kur; d["reportCurrencyUnitId"] = trId;
                        d["reportCurrencyUnitAmount"] = satirTop; d["reportCurrencyUnitRate"] = 1m;
                        d["maturity"] = Tarih(g.Tarih); d["isValueAddedTax"] = false; d["applyExemption"] = false;
                        d["isWithholding"] = false; d["withholdingCode"] = ""; d["withholdingRate"] = 0m;
                        d["withholdingDescription"] = ""; d["withholdingAmount"] = 0m;
                        detaylar.Add(d);
                    }

                    decimal genelToplam = Math.Round(topNet + topKdv, 2);
                    JObject h = new JObject();
                    h["documentTypeId"] = proSipId; h["number"] = g.BelgeNo; h["date"] = Tarih(g.Tarih);
                    h["customerId"] = musteriId; h["customerAddressId"] = adresId; h["customerName"] = Kisalt(musteriAd, 150);
                    h["branchId"] = varsayilanSubeId; h["cashierId"] = varsayilanKasaId; h["documentKindId"] = BosGuid;
                    h["warehouseId"] = baslikDepoId; h["userId"] = kullaniciId; h["businessId"] = isletmeId;
                    h["specialCode1"] = g.OzelKod3; h["specialCode2"] = g.OzelKod4; h["specialCode3"] = g.OzelKod5;
                    h["specialCode4"] = g.OzelKod6; h["specialCode5"] = g.EvrakInd.ToString(CultureInfo.InvariantCulture);
                    h["subDiscount1"] = 0m; h["subDiscount2"] = 0m; h["subDiscount3"] = 0m; h["subDiscount4"] = 0m;
                    h["subTotal"] = Math.Round(topBrut, 2); h["rowDiscountTotal"] = Math.Round(topIsk, 2);
                    h["subDiscountTotal"] = 0m; h["discountTotal"] = Math.Round(topIsk, 2);
                    h["midTotal"] = Math.Round(topNet, 2); h["specialCommunicationTaxTotal"] = 0m; h["exciseTaxTotal"] = 0m;
                    h["valueAddedTaxTotal"] = Math.Round(topKdv, 2); h["valueAddedTaxDiscount"] = 0m;
                    h["grandTotal"] = genelToplam; h["specialExpenseAmountTotal"] = 0m; h["specialDiscountAmountTotal"] = 0m;
                    h["isEWaybill"] = false; h["isEBill"] = false; h["isETrade"] = false;
                    h["eWaybillStatus"] = 1; h["eBillStatus"] = 1; h["eTradeStatus"] = 1; h["integrationStatusType"] = 2;
                    h["documentDescription"] = Kisalt(g.Aciklama.Length > 0 ? g.Aciklama : ("Vega Proforma (" + g.BelgeNo + ")"), 500);
                    h["currencyUnitId"] = paraId;
                    h["currencyUnitAmount"] = normPb == "TRY" ? genelToplam : Math.Round(genelToplam / baslikKur, 4);
                    h["currencyUnitRate"] = baslikKur; h["isPrinted"] = false;
                    h["isWriteToStock"] = false; h["isWriteToCustomer"] = false; h["status"] = true;

                    string hata;
                    if (SiparisGonder(h, detaylar, out hata))
                    {
                        int bSay = Interlocked.Increment(ref basarili);
                        if (onBasariliBaslik != null) onBasariliBaslik(g.EvrakInd);
                        if (bSay <= 25 || bSay % 25 == 0)
                            Log(string.Format("  ✅ [API] Proforma aktarildi: {0} - {1} ({2} kalem, {3:N2} {4})", g.BelgeNo, g.FirmaKodu, detaylar.Count, genelToplam, normPb), 1);
                    }
                    else
                    {
                        Interlocked.Increment(ref hatali);
                        Log(string.Format("  ⚠️ [API] Proforma aktarilamadi ({0}): {1}", g.BelgeNo, Kisa(hata, 250)), 3);
                        _dosyaLog("HATA Proforma (" + g.BelgeNo + "): " + hata, "ProformaApiLog");
                    }
                });
            }
            sonuc.Basarili += basarili;
            sonuc.Hatali += hatali;
            return sonuc;
        }

        /// <summary>
        /// Banka Genel Hareketlerini (TBLBANKAGENELHAREKET: Gelir, Gider, Nakit Yatirma/Cekme, Banka Virman)
        /// /api/Payments/add + /api/PaymentDetails/Add ile aktarir.
        /// </summary>
        public ApiAktarimSonuc BankaHareketAktar(DataTable dt, Action<int> onBasariliInd)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak banka hareketi bulunamadi.", 0);
                return sonuc;
            }

            string baGelirId = BelgeTipiIdGetir(6, "BaGelir");
            string baGiderId = BelgeTipiIdGetir(6, "Gider");
            string nakGirId = BelgeTipiIdGetir(6, "NakGir");
            string nakCikId = BelgeTipiIdGetir(6, "NakÇık");
            if (string.IsNullOrEmpty(nakCikId)) nakCikId = BelgeTipiIdGetir(6, "NakCik");
            string virGirId = BelgeTipiIdGetir(12, "BankVirGir");
            string virCikId = BelgeTipiIdGetir(12, "BankVirÇık");
            if (string.IsNullOrEmpty(virCikId)) virCikId = BelgeTipiIdGetir(12, "BankVirCik");

            string subeAdi;
            string subeId = VarsayilanSubeId(out subeAdi);
            if (string.IsNullOrEmpty(subeId)) subeId = AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            string kasaId = AdlaId(ref _kasalar, "/api/Cashiers/getall", "MERKEZ");
            string kullaniciId = KullaniciId.Length > 0 ? KullaniciId : BosGuid;
            string isletmeId = IsletmeId.Length > 0 ? IsletmeId : BosGuid;
            ParaBirimleriniYukle();

            Dictionary<string, string> bankaIdleri = BankaHesapSozluguGetir();

            // Mevcut banka hareketlerini specialCode5 (IND) ve payNumber bazli kontrol et
            HashSet<string> mevcutIndler = new HashSet<string>();
            if (IsletmeId.Length > 0)
            {
                JArray docIds = new JArray();
                foreach (string dId in new string[] { baGelirId, baGiderId, nakGirId, nakCikId, virGirId, virCikId })
                    if (!string.IsNullOrEmpty(dId)) docIds.Add(dId);

                if (docIds.Count > 0)
                {
                    JObject flt = new JObject();
                    JObject cBiz = new JObject();
                    cBiz["ColumnName"] = "businessId"; cBiz["Operator"] = "="; cBiz["Value"] = new JArray(IsletmeId);
                    cBiz["AndOp"] = new JArray(); cBiz["OrOp"] = new JArray();
                    JObject cDoc = new JObject();
                    cDoc["ColumnName"] = "documentTypeId"; cDoc["Operator"] = "in"; cDoc["Value"] = docIds;
                    cDoc["AndOp"] = new JArray(); cDoc["OrOp"] = new JArray();
                    flt["AndOp"] = new JArray(cBiz, cDoc);
                    flt["OrOp"] = new JArray();

                    string url = "/api/Payments/getlist?pageNumber=1&viewCount=3000&filterParameters="
                        + Uri.EscapeDataString(flt.ToString(Formatting.None)) + "&orderParameters=[]&search=";
                    foreach (JToken p in Dizi(GetJson(url), "payments"))
                    {
                        JToken st = ((JObject)p)["status"];
                        if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                        string sp5 = Norm(Str(p, "specialCode5"));
                        if (sp5.Length > 0) mevcutIndler.Add("BH:" + sp5);
                        string pNo = Norm(Str(p, "payNumber"));
                        if (pNo.Length > 0) mevcutIndler.Add("NO:" + Str(p, "documentTypeId").ToLowerInvariant() + "|" + pNo);
                    }
                }
            }

            // Eksik bankalari paralel oncesi olustur
            List<DataRow> gonderilecekler = new List<DataRow>();
            foreach (DataRow r in dt.Rows)
            {
                string bankaKod = S(r, "KOD");
                decimal tutar = Math.Round(Math.Abs(D(r, "TUTAR")), 2);
                if (bankaKod.Length == 0 || tutar < 0.01m) continue;

                string indStr = S(r, "IND");
                if (mevcutIndler.Contains("BH:" + Norm(indStr)))
                {
                    sonuc.Atlanan++;
                    int indVal;
                    if (onBasariliInd != null && int.TryParse(indStr, out indVal)) onBasariliInd(indVal);
                    continue;
                }

                string paraId = ParaBirimiId(S(r, "PARABIRIMI"));
                string bHesapId = BankaHesapIdGetirVeyaOlustur(bankaIdleri, bankaKod, paraId);
                if (string.IsNullOrEmpty(bHesapId))
                {
                    sonuc.Atlanan++;
                    continue;
                }
                mevcutIndler.Add("BH:" + Norm(indStr));
                gonderilecekler.Add(r);
            }

            Log(string.Format("  ℹ️ [API] {0} banka hareketi gonderiliyor...", gonderilecekler.Count), 0);

            int islenen = 0, basarili = 0, hatali = 0;
            if (gonderilecekler.Count > 0)
            {
                Parallel.ForEach(gonderilecekler, new ParallelOptions { MaxDegreeOfParallelism = 8 }, delegate(DataRow r)
                {
                    int sira = Interlocked.Increment(ref islenen);
                    _ilerleme(sira, gonderilecekler.Count);

                    string bankaKod = S(r, "KOD");
                    string bankaHesapId;
                    bankaIdleri.TryGetValue(Norm(bankaKod), out bankaHesapId);
                    if (string.IsNullOrEmpty(bankaHesapId)) return;

                    int izahat = I(r, "BELGEIZAHAT");
                    decimal borc = D(r, "BORC");
                    decimal alacak = D(r, "ALACAK");
                    decimal tutar = Math.Round(Math.Abs(D(r, "TUTAR")), 2);

                    string docTypeId = "";
                    int paymentType = 6; // Dekont
                    if (izahat == 79 || izahat == 76 || izahat == 113) { docTypeId = baGelirId; paymentType = 6; }
                    else if (izahat == 80 || izahat == 114) { docTypeId = baGiderId; paymentType = 6; }
                    else if (izahat == 81 || izahat == 82)
                    {
                        docTypeId = alacak > 0m ? virCikId : virGirId;
                        paymentType = 5; // Havale/Virman
                    }
                    else if (izahat == 70 || izahat == 72 || izahat == 74) { docTypeId = nakGirId; paymentType = 1; }
                    else if (izahat == 71 || izahat == 73 || izahat == 75) { docTypeId = nakCikId; paymentType = 1; }
                    else { docTypeId = borc >= alacak ? baGelirId : baGiderId; paymentType = 6; }

                    if (string.IsNullOrEmpty(docTypeId)) docTypeId = baGelirId;

                    string vegaPb = S(r, "PARABIRIMI");
                    string paraId = ParaBirimiId(vegaPb);
                    string normPb = (Norm(vegaPb) == "$" || Norm(vegaPb) == "USD") ? "USD" : ((Norm(vegaPb) == "€" || Norm(vegaPb) == "EUR") ? "EUR" : "TRY");
                    decimal kur = D(r, "KUR");
                    if (kur <= 0m || normPb == "TRY") kur = 1m;
                    decimal dovizTutar = normPb == "TRY" ? tutar : Math.Round(tutar / kur, 4);

                    DateTime trh = DateTime.Today;
                    if (r.Table.Columns.Contains("TARIH") && r["TARIH"] != null && r["TARIH"] != DBNull.Value)
                        try { trh = Convert.ToDateTime(r["TARIH"], CultureInfo.InvariantCulture); } catch { }

                    string indStr = S(r, "IND");
                    string evrakNo = S(r, "EVRAKNO");
                    if (evrakNo.Length == 0) evrakNo = "BNK_" + indStr;

                    JObject p = new JObject();
                    p["documentTypeId"] = docTypeId;
                    p["payNumber"] = Kisalt(evrakNo, 50);
                    p["date"] = Tarih(trh);
                    p["documentKindId"] = BosGuid;
                    p["userId"] = kullaniciId;
                    p["specialCode1"] = S(r, "OZELKOD1");
                    p["specialCode2"] = S(r, "OZELKOD2");
                    p["specialCode3"] = "";
                    p["specialCode4"] = S(r, "BELGEIND");
                    p["specialCode5"] = "KSA_" + indStr;
                    p["businessId"] = isletmeId;
                    p["branchId"] = subeId;
                    p["grandTotal"] = tutar;
                    p["currencyUnitId"] = paraId;
                    p["currencyUnitAmount"] = dovizTutar;
                    p["currencyUnitRate"] = kur;
                    p["isWriteToCustomer"] = true;
                    p["description1"] = Kisalt(S(r, "ACIKLAMA").Length > 0 ? S(r, "ACIKLAMA") : ("Vega Banka Hareket (" + bankaKod + ")"), 200);
                    p["description2"] = "";

                    ForzaApiResponse pr = PostJson("/api/Payments/add", p);
                    string paymentId = "";
                    if (pr.Success && !string.IsNullOrWhiteSpace(pr.ResponseBody))
                    {
                        try { JObject py = JObject.Parse(pr.ResponseBody); paymentId = Str(py["data"], "id"); if (paymentId.Length == 0) paymentId = Str(py, "id"); }
                        catch { }
                    }
                    if (string.IsNullOrEmpty(paymentId))
                    {
                        Interlocked.Increment(ref hatali);
                        _dosyaLog("HATA BankaHareket Payments/add (" + bankaKod + " / " + indStr + "): " + (pr.ErrorMessage ?? pr.ResponseBody), "BankaHareketLog");
                        return;
                    }

                    JObject d = new JObject();
                    d["paymentId"] = paymentId;
                    d["description1"] = Kisalt(S(r, "ACIKLAMA").Length > 0 ? S(r, "ACIKLAMA") : "Banka Hareketi", 200);
                    d["description2"] = "";
                    d["amount"] = tutar;
                    d["currencyUnitId"] = paraId;
                    d["currencyUnitAmount"] = dovizTutar;
                    d["reportCurrencyUnitId"] = BosGuid;
                    d["reportCurrencyUnitAmount"] = 0m;
                    d["currencyUnitRate"] = kur;
                    d["reportCurrencyUnitRate"] = 0m;
                    d["projectId"] = BosGuid;
                    d["bankAccountId"] = bankaHesapId;
                    d["cashierId"] = kasaId;
                    d["customerId"] = BosGuid;
                    d["customerName"] = Kisalt(bankaKod, 150);
                    d["paymentType"] = paymentType;
                    d["trackKey"] = BosGuid;
                    d["maturityDate"] = Tarih(trh);
                    d["bankCardContractDetailId"] = BosGuid;
                    d["paymentTypeDescription"] = "";

                    ForzaApiResponse dr = PostJson("/api/PaymentDetails/Add", d);
                    if (dr.Success)
                    {
                        int bSay = Interlocked.Increment(ref basarili);
                        int indVal;
                        if (onBasariliInd != null && int.TryParse(indStr, out indVal)) onBasariliInd(indVal);
                        if (bSay <= 20 || bSay % 25 == 0)
                            Log(string.Format("  ✅ [API] Banka hareketi aktarildi: {0} - {1} ({2:N2} {3})", bankaKod, evrakNo, tutar, normPb), 1);
                    }
                    else
                    {
                        _api.Get("/api/Payments/suspend?Id=" + paymentId);
                        Interlocked.Increment(ref hatali);
                        Log(string.Format("  ⚠️ [API] Banka hareketi detayi eklenemedi ({0}): {1}", bankaKod, Kisa(dr.ErrorMessage ?? dr.ResponseBody, 250)), 3);
                        _dosyaLog("HATA BankaHareket PaymentDetails/Add (" + bankaKod + "): " + (dr.ErrorMessage ?? dr.ResponseBody), "BankaHareketLog");
                    }
                });
            }
            sonuc.Basarili += basarili;
            sonuc.Hatali += hatali;
            return sonuc;
        }

        /// <summary>
        /// Kasa Hareketlerini (TBLKASA, ISLEMTIPI=1, ISLEM>0)
        /// Forza Kasa Tahsil (Tahsil) / Odeme (Ödeme) bordrosu olarak /api/Payments/add + /api/PaymentDetails/Add ile aktarir.
        /// </summary>
        private string IsletmeVarsayilanKasaIdGetir()
        {
            if (!string.IsNullOrEmpty(IsletmeId))
            {
                try
                {
                    JToken j = GetJson("/api/Cashiers/getlistbybusinessid?businessId=" + Uri.EscapeDataString(IsletmeId));
                    if (j != null)
                    {
                        foreach (JToken b in Dizi(j, "cashiers", "items", "data"))
                        {
                            // CashierBusinessGetListDto icinde cashiers listesi olabilir veya dogrudan kasa nesnesi olabilir
                            JArray altKasalar = b["cashiers"] as JArray;
                            if (altKasalar != null && altKasalar.Count > 0)
                            {
                                foreach (JToken k in altKasalar)
                                {
                                    string kId = Str(k, "id");
                                    if (string.IsNullOrEmpty(kId)) kId = Str(k, "cashierId");
                                    if (!string.IsNullOrEmpty(kId) && kId != BosGuid) return kId;
                                }
                            }
                            string id = Str(b, "id");
                            if (string.IsNullOrEmpty(id)) id = Str(b, "cashierId");
                            if (!string.IsNullOrEmpty(id) && id != BosGuid) return id;
                        }
                    }
                }
                catch { }
            }
            return AdlaId(ref _kasalar, "/api/Cashiers/getall", "MERKEZ");
        }

        public ApiAktarimSonuc KasaHareketAktar(DataTable dt, Action<int> onBasariliInd)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            if (dt == null || dt.Rows.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilacak kasa hareketi bulunamadi.", 0);
                return sonuc;
            }

            string tahsilId = BelgeTipiIdGetir(5, "Tahsil");
            if (string.IsNullOrEmpty(tahsilId)) tahsilId = BelgeTipiIdGetir(6, "NakGir");
            string odemeId = BelgeTipiIdGetir(5, "Ödeme");
            if (string.IsNullOrEmpty(odemeId)) odemeId = BelgeTipiIdGetir(6, "NakÇık");
            if (string.IsNullOrEmpty(tahsilId) || string.IsNullOrEmpty(odemeId))
            {
                Log("  ⚠️ [API] Forza'da Kasa Tahsil/Odeme belge tipleri bulunamadi!", 3);
                sonuc.Hatali++;
                return sonuc;
            }

            string subeAdi;
            string varsayilanSubeId = VarsayilanSubeId(out subeAdi);
            if (string.IsNullOrEmpty(varsayilanSubeId)) varsayilanSubeId = AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            string varsayilanKasaId = IsletmeVarsayilanKasaIdGetir();
            string kullaniciId = KullaniciId.Length > 0 ? KullaniciId : BosGuid;
            string isletmeId = IsletmeId.Length > 0 ? IsletmeId : BosGuid;
            ParaBirimleriniYukle();

            HashSet<string> mevcutIndler = new HashSet<string>();
            if (IsletmeId.Length > 0)
            {
                JObject flt = new JObject();
                JObject cBiz = new JObject();
                cBiz["ColumnName"] = "businessId"; cBiz["Operator"] = "="; cBiz["Value"] = new JArray(IsletmeId);
                cBiz["AndOp"] = new JArray(); cBiz["OrOp"] = new JArray();
                JObject cDoc = new JObject();
                cDoc["ColumnName"] = "documentTypeId"; cDoc["Operator"] = "in"; cDoc["Value"] = new JArray(tahsilId, odemeId);
                cDoc["AndOp"] = new JArray(); cDoc["OrOp"] = new JArray();
                flt["AndOp"] = new JArray(cBiz, cDoc);
                flt["OrOp"] = new JArray();

                string url = "/api/Payments/getlist?pageNumber=1&viewCount=3000&filterParameters="
                    + Uri.EscapeDataString(flt.ToString(Formatting.None)) + "&orderParameters=[]&search=";
                foreach (JToken p in Dizi(GetJson(url), "payments"))
                {
                    JToken st = ((JObject)p)["status"];
                    if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                    string sp5 = Norm(Str(p, "specialCode5"));
                    if (sp5.Length > 0) mevcutIndler.Add(sp5);
                }
            }

            List<DataRow> gonderilecekler = new List<DataRow>();
            foreach (DataRow r in dt.Rows)
            {
                decimal gelir = D(r, "GELIR");
                decimal gider = D(r, "GIDER");
                decimal tutar = Math.Round(gelir > 0m ? gelir : gider, 2);
                if (tutar < 0.01m) continue;

                string indStr = S(r, "IND");
                if (mevcutIndler.Contains("KSA_" + Norm(indStr)) || mevcutIndler.Contains(Norm(indStr)))
                {
                    sonuc.Atlanan++;
                    int indVal;
                    if (onBasariliInd != null && int.TryParse(indStr, out indVal)) onBasariliInd(indVal);
                    continue;
                }
                mevcutIndler.Add(Norm(indStr));
                gonderilecekler.Add(r);
            }

            Log(string.Format("  ℹ️ [API] {0} kasa hareketi gonderiliyor...", gonderilecekler.Count), 0);

            int islenen = 0, basarili = 0, hatali = 0;
            if (gonderilecekler.Count > 0)
            {
                Parallel.ForEach(gonderilecekler, new ParallelOptions { MaxDegreeOfParallelism = 8 }, delegate(DataRow r)
                {
                    int sira = Interlocked.Increment(ref islenen);
                    _ilerleme(sira, gonderilecekler.Count);

                    decimal gelir = D(r, "GELIR");
                    decimal gider = D(r, "GIDER");
                    bool girisMi = gelir > 0m;
                    decimal tutar = Math.Round(girisMi ? gelir : gider, 2);
                    string docTypeId = girisMi ? tahsilId : odemeId;

                    string subeAd = S(r, "SUBEADI");
                    string subeId = varsayilanSubeId;
                    if (subeAd.Length > 0 && _subeler != null && _subeler.ContainsKey(Norm(subeAd))) subeId = _subeler[Norm(subeAd)];

                    string kasaAd = S(r, "KASAADI");
                    string kasaId = varsayilanKasaId;

                    string vegaPb = S(r, "PARABIRIMI");
                    string paraId = ParaBirimiId(vegaPb);
                    string normPb = (Norm(vegaPb) == "$" || Norm(vegaPb) == "USD") ? "USD" : ((Norm(vegaPb) == "€" || Norm(vegaPb) == "EUR") ? "EUR" : "TRY");
                    decimal kur = D(r, "KUR");
                    if (kur <= 0m || normPb == "TRY") kur = 1m;
                    decimal dovizTutar = normPb == "TRY" ? tutar : Math.Round(tutar / kur, 4);

                    DateTime trh = DateTime.Today;
                    if (r.Table.Columns.Contains("TARIH") && r["TARIH"] != null && r["TARIH"] != DBNull.Value)
                        try { trh = Convert.ToDateTime(r["TARIH"], CultureInfo.InvariantCulture); } catch { }

                    string indStr = S(r, "IND");
                    string evrakNo = S(r, "EVRAKNO");
                    if (evrakNo.Length == 0) evrakNo = "KSA_" + indStr;
                    string aciklama = S(r, "ACIKLAMA");
                    if (aciklama.Length == 0) aciklama = girisMi ? "Kasa Gelir" : "Kasa Gider";

                    JObject p = new JObject();
                    p["documentTypeId"] = docTypeId;
                    p["payNumber"] = Kisalt(evrakNo, 50);
                    p["date"] = Tarih(trh);
                    p["documentKindId"] = BosGuid;
                    p["userId"] = kullaniciId;
                    p["specialCode1"] = "KasaHareket";
                    p["specialCode2"] = kasaAd;
                    p["specialCode3"] = "";
                    p["specialCode4"] = "";
                    p["specialCode5"] = indStr;
                    p["businessId"] = isletmeId;
                    p["branchId"] = subeId;
                    p["grandTotal"] = tutar;
                    p["currencyUnitId"] = paraId;
                    p["currencyUnitAmount"] = dovizTutar;
                    p["currencyUnitRate"] = kur;
                    p["isWriteToCustomer"] = false;
                    p["description1"] = Kisalt(aciklama, 200);
                    p["description2"] = "";

                    ForzaApiResponse pr = PostJson("/api/Payments/add", p);
                    string paymentId = "";
                    if (pr.Success && !string.IsNullOrWhiteSpace(pr.ResponseBody))
                    {
                        try { JObject py = JObject.Parse(pr.ResponseBody); paymentId = Str(py["data"], "id"); if (paymentId.Length == 0) paymentId = Str(py, "id"); }
                        catch { }
                    }
                    if (string.IsNullOrEmpty(paymentId))
                    {
                        Interlocked.Increment(ref hatali);
                        _dosyaLog("HATA KasaHareket Payments/add (" + evrakNo + "): " + (pr.ErrorMessage ?? pr.ResponseBody), "KasaHareketleriLog");
                        return;
                    }

                    JObject d = new JObject();
                    d["paymentId"] = paymentId;
                    d["description1"] = Kisalt(aciklama, 200);
                    d["description2"] = girisMi ? "Kasa Gelir" : "Kasa Gider";
                    d["amount"] = tutar;
                    d["currencyUnitId"] = paraId;
                    d["currencyUnitAmount"] = dovizTutar;
                    d["reportCurrencyUnitId"] = BosGuid;
                    d["reportCurrencyUnitAmount"] = 0m;
                    d["currencyUnitRate"] = kur;
                    d["reportCurrencyUnitRate"] = 0m;
                    d["projectId"] = BosGuid;
                    d["bankAccountId"] = BosGuid;
                    d["cashierId"] = kasaId;
                    d["customerId"] = BosGuid;
                    d["customerName"] = Kisalt(kasaAd.Length > 0 ? kasaAd : "MERKEZ", 150);
                    d["paymentType"] = 1; // Nakit
                    d["trackKey"] = BosGuid;
                    d["maturityDate"] = Tarih(trh);
                    d["bankCardContractDetailId"] = BosGuid;
                    d["paymentTypeDescription"] = "";

                    ForzaApiResponse dr = PostJson("/api/PaymentDetails/Add", d);
                    if (dr.Success)
                    {
                        int bSay = Interlocked.Increment(ref basarili);
                        int indVal;
                        if (onBasariliInd != null && int.TryParse(indStr, out indVal)) onBasariliInd(indVal);
                        if (bSay <= 20 || bSay % 25 == 0)
                            Log(string.Format("  ✅ [API] Kasa hareketi aktarildi: {0} ({1}: {2:N2} {3})", evrakNo, girisMi ? "Gelir" : "Gider", tutar, normPb), 1);
                    }
                    else
                    {
                        _api.Get("/api/Payments/suspend?Id=" + paymentId);
                        Interlocked.Increment(ref hatali);
                        Log(string.Format("  ⚠️ [API] Kasa hareketi detayi eklenemedi ({0}): {1}", evrakNo, Kisa(dr.ErrorMessage ?? dr.ResponseBody, 250)), 3);
                        _dosyaLog("HATA KasaHareket PaymentDetails/Add (" + evrakNo + "): " + (dr.ErrorMessage ?? dr.ResponseBody), "KasaHareketleriLog");
                    }
                });
            }
            sonuc.Basarili += basarili;
            sonuc.Hatali += hatali;
            return sonuc;
        }

        class CariBordroGrubu
        {
            public string Yon; // CARGIR, CARCIK, CARGIRIADE, CARCIKIADE
            public string DocTypeId;
            public int BaslikInd;
            public string BelgeNo;
            public DateTime Tarih;
            public string FirmaKodu;
            public string FirmaAdi;
            public string ParaBirimi;
            public decimal BaslikKur;
            public string OzelKod1;
            public string OzelKod2;
            public string OzelKod3;
            public string OzelKod4;
            public string Aciklama;
            public List<DataRow> Satirlar = new List<DataRow>();
        }

        /// <summary>
        /// Cari Belge Hareketlerini (TBLCARGIR, TBLCARCIK, TBLCARGIRIADE, TBLCARCIKIADE)
        /// Nakit(1), Cek(2), Senet(3), Visa(4), Havale(5), Virman/Dekont(6) satirlariyla
        /// /api/Payments/add + /api/PaymentDetails/Add + /api/Transactions/add uzerinden aktarir.
        /// </summary>
        public ApiAktarimSonuc CariBelgeHareketAktar(DataTable dtGir, DataTable dtCik, DataTable dtGirIade, DataTable dtCikIade, DataTable dtHavGir = null, DataTable dtHavCik = null, Action<string, int> onBasariliBordro = null)
        {
            ApiAktarimSonuc sonuc = new ApiAktarimSonuc();
            int topSatir = (dtGir != null ? dtGir.Rows.Count : 0)
                         + (dtCik != null ? dtCik.Rows.Count : 0)
                         + (dtGirIade != null ? dtGirIade.Rows.Count : 0)
                         + (dtCikIade != null ? dtCikIade.Rows.Count : 0)
                         + (dtHavGir != null ? dtHavGir.Rows.Count : 0)
                         + (dtHavCik != null ? dtHavCik.Rows.Count : 0);
            if (topSatir == 0)
            {
                Log("  ℹ️ [API] Aktarilacak cari belge hareketi bulunamadi.", 0);
                return sonuc;
            }

            string carGirId = BelgeTipiIdGetir(4, "CarGir");
            string carCikId = BelgeTipiIdGetir(4, "CarÇık");
            if (string.IsNullOrEmpty(carCikId)) carCikId = BelgeTipiIdGetir(4, "CarCik");
            string carGirIadeId = BelgeTipiIdGetir(4, "CarGirİade");
            string carCikIadeId = BelgeTipiIdGetir(4, "CarÇıkİade");
            string havGirId = BelgeTipiIdGetir(6, "HavGir");
            string havCikId = BelgeTipiIdGetir(6, "HavÇık");
            if (string.IsNullOrEmpty(havCikId)) havCikId = BelgeTipiIdGetir(6, "HavCik");

            string portfoyDurumId = IslemDurumuIdGetir("Portföyde", "6b400cf3-d1ae-4ccc-b27d-08da9d3f6938");
            string tahsilEdilecekId = IslemDurumuIdGetir("Tahsil Edilecek", "1ea79e85-f85a-41fd-ba30-334bcf9ada18");
            string tahsilEdildiId = IslemDurumuIdGetir("Tahsil Edildi", "d96942ee-6652-4609-838e-70040ed09653");

            string subeAdi;
            string varsayilanSubeId = VarsayilanSubeId(out subeAdi);
            if (string.IsNullOrEmpty(varsayilanSubeId)) varsayilanSubeId = AdlaId(ref _subeler, "/api/Branches/getall", "MERKEZ");
            string varsayilanKasaId = IsletmeVarsayilanKasaIdGetir();
            string kullaniciId = KullaniciId.Length > 0 ? KullaniciId : BosGuid;
            string isletmeId = IsletmeId.Length > 0 ? IsletmeId : BosGuid;
            ParaBirimleriniYukle();

            List<CariBordroGrubu> tumGruplar = new List<CariBordroGrubu>();
            Dictionary<string, CariBordroGrubu> grupMap = new Dictionary<string, CariBordroGrubu>();

            Action<DataTable, string, string> tabloEkle = delegate(DataTable dt, string yon, string docTypeId)
            {
                if (dt == null || dt.Rows.Count == 0 || string.IsNullOrEmpty(docTypeId)) return;
                foreach (DataRow r in dt.Rows)
                {
                    decimal tutar = Math.Abs(D(r, "TUTAR"));
                    if (tutar < 0.01m) continue;
                    int evrInd = I(r, "EVRAK_IND");
                    string key = yon + "|" + evrInd.ToString(CultureInfo.InvariantCulture);
                    CariBordroGrubu g;
                    if (!grupMap.TryGetValue(key, out g))
                    {
                        DateTime trh = DateTime.Today;
                        if (r.Table.Columns.Contains("TARIH") && r["TARIH"] != null && r["TARIH"] != DBNull.Value)
                            try { trh = Convert.ToDateTime(r["TARIH"], CultureInfo.InvariantCulture); } catch { }
                        string bNo = S(r, "EVRAKNO");
                        if (bNo.Length == 0) bNo = yon + "_" + evrInd.ToString(CultureInfo.InvariantCulture);

                        g = new CariBordroGrubu();
                        g.Yon = yon;
                        g.DocTypeId = docTypeId;
                        g.BaslikInd = evrInd;
                        g.BelgeNo = bNo;
                        g.Tarih = trh;
                        g.FirmaKodu = S(r, "FIRMAKODU");
                        g.FirmaAdi = S(r, "FIRMAADI");
                        g.ParaBirimi = S(r, "PARABIRIMI");
                        g.BaslikKur = D(r, "KUR");
                        if (g.BaslikKur <= 0m) g.BaslikKur = 1m;
                        g.OzelKod1 = S(r, "OZELKOD1");
                        g.OzelKod2 = S(r, "OZELKOD2");
                        g.OzelKod3 = S(r, "OZELKOD3");
                        g.OzelKod4 = S(r, "OZELKOD4");
                        g.Aciklama = S(r, "BASLIK_ACIKLAMA");
                        grupMap[key] = g;
                        tumGruplar.Add(g);
                    }
                    g.Satirlar.Add(r);
                }
            };

            tabloEkle(dtGir, "CARGIR", carGirId);
            tabloEkle(dtCik, "CARCIK", carCikId);
            tabloEkle(dtGirIade, "CARGIRIADE", carGirIadeId);
            tabloEkle(dtCikIade, "CARCIKIADE", carCikIadeId);
            tabloEkle(dtHavGir, "HAVGIR", havGirId);
            tabloEkle(dtHavCik, "HAVCIK", havCikId);

            if (tumGruplar.Count == 0)
            {
                Log("  ℹ️ [API] Aktarilabilir cari belge hareketi bulunamadi.", 0);
                return sonuc;
            }

            Log(string.Format("  ℹ️ [API] {0} cari bordro ({1} hareket satiri) kontrol ediliyor...", tumGruplar.Count, topSatir), 0);

            List<string> cariKodlari = new List<string>();
            foreach (CariBordroGrubu g in tumGruplar)
                if (g.FirmaKodu.Length > 0 && !cariKodlari.Contains(g.FirmaKodu)) cariKodlari.Add(g.FirmaKodu);
            MusterileriGetir(cariKodlari);
            Dictionary<string, string> bankaIdleri = BankaHesapSozluguGetir();

            // Mevcut cari bordrolarini kontrol et
            HashSet<string> mevcutAnahtarlar = new HashSet<string>();
            if (IsletmeId.Length > 0)
            {
                JArray dIds = new JArray();
                foreach (string dId in new string[] { carGirId, carCikId, carGirIadeId, carCikIadeId, havGirId, havCikId })
                    if (!string.IsNullOrEmpty(dId)) dIds.Add(dId);

                if (dIds.Count > 0)
                {
                    JObject flt = new JObject();
                    JObject cBiz = new JObject();
                    cBiz["ColumnName"] = "businessId"; cBiz["Operator"] = "="; cBiz["Value"] = new JArray(IsletmeId);
                    cBiz["AndOp"] = new JArray(); cBiz["OrOp"] = new JArray();
                    JObject cDoc = new JObject();
                    cDoc["ColumnName"] = "documentTypeId"; cDoc["Operator"] = "in"; cDoc["Value"] = dIds;
                    cDoc["AndOp"] = new JArray(); cDoc["OrOp"] = new JArray();
                    flt["AndOp"] = new JArray(cBiz, cDoc);
                    flt["OrOp"] = new JArray();

                    string url = "/api/Payments/getlist?pageNumber=1&viewCount=3000&filterParameters="
                        + Uri.EscapeDataString(flt.ToString(Formatting.None)) + "&orderParameters=[]&search=";
                    foreach (JToken p in Dizi(GetJson(url), "payments"))
                    {
                        JToken st = ((JObject)p)["status"];
                        if (st != null && st.Type == JTokenType.Boolean && !(bool)st) continue;
                        string dtLow = Str(p, "documentTypeId").ToLowerInvariant();
                        string sp5 = Norm(Str(p, "specialCode5"));
                        if (sp5.Length > 0) mevcutAnahtarlar.Add(dtLow + "|IND:" + sp5);
                        string pNo = Norm(Str(p, "payNumber"));
                        DateTime pTrh;
                        if (pNo.Length > 0 && DateTime.TryParse(Str(p, "date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out pTrh))
                            mevcutAnahtarlar.Add(dtLow + "|NO:" + pNo + "|" + pTrh.ToString("yyyyMMdd", CultureInfo.InvariantCulture));
                    }
                }
            }

            List<CariBordroGrubu> gonderilecekler = new List<CariBordroGrubu>();
            foreach (CariBordroGrubu g in tumGruplar)
            {
                string musteriId;
                if (g.FirmaKodu.Length == 0 || !_musteriIdleri.TryGetValue(Norm(g.FirmaKodu), out musteriId) || string.IsNullOrEmpty(musteriId))
                {
                    sonuc.Atlanan++;
                    Log(string.Format("  ⚠️ [API] Cari Forza'da bulunamadi, bordro atlandi: {0} ({1})", g.FirmaKodu, g.BelgeNo), 2);
                    continue;
                }

                string dtLow = g.DocTypeId.ToLowerInvariant();
                string mk1 = dtLow + "|IND:" + g.BaslikInd.ToString(CultureInfo.InvariantCulture);
                string mk2 = dtLow + "|NO:" + Norm(g.BelgeNo) + "|" + g.Tarih.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                if (mevcutAnahtarlar.Contains(mk1) || mevcutAnahtarlar.Contains(mk2))
                {
                    sonuc.Atlanan++;
                    continue;
                }

                // Eksik bankalari paralel oncesi hazirla
                foreach (DataRow r in g.Satirlar)
                {
                    int hrkIzahat = I(r, "HRK_IZAHAT");
                    if (hrkIzahat == 2 || hrkIzahat == 4 || hrkIzahat == 9 || hrkIzahat == 13)
                    {
                        string bKod = S(r, "BANKAKODU");
                        if (bKod.Length == 0) bKod = "GENEL BANKA";
                        BankaHesapIdGetirVeyaOlustur(bankaIdleri, bKod, ParaBirimiId(S(r, "PARABIRIMI")));
                    }
                }

                mevcutAnahtarlar.Add(mk1);
                mevcutAnahtarlar.Add(mk2);
                gonderilecekler.Add(g);
            }

            int islenen = 0, basarili = 0, hatali = 0;
            if (gonderilecekler.Count > 0)
            {
                Parallel.ForEach(gonderilecekler, new ParallelOptions { MaxDegreeOfParallelism = 6 }, delegate(CariBordroGrubu g)
                {
                    int sira = Interlocked.Increment(ref islenen);
                    _ilerleme(sira, gonderilecekler.Count);

                    string musteriId = BosGuid, musteriAd = g.FirmaAdi;
                    lock (_sozlukKilit)
                    {
                        string nk = Norm(g.FirmaKodu);
                        _musteriIdleri.TryGetValue(nk, out musteriId);
                        JObject mo;
                        if (_musteriNesneleri.TryGetValue(nk, out mo) && mo != null && Str(mo, "name").Length > 0)
                            musteriAd = Str(mo, "name");
                    }
                    if (string.IsNullOrEmpty(musteriAd)) musteriAd = g.FirmaKodu;

                    string subeId = varsayilanSubeId;
                    if (g.OzelKod1.Length > 0 && _subeler != null && _subeler.ContainsKey(Norm(g.OzelKod1))) subeId = _subeler[Norm(g.OzelKod1)];
                    string kasaId = varsayilanKasaId;
                    if (g.OzelKod2.Length > 0 && _kasalar != null && _kasalar.ContainsKey(Norm(g.OzelKod2))) kasaId = _kasalar[Norm(g.OzelKod2)];

                    decimal topTutar = 0m;
                    foreach (DataRow r in g.Satirlar) topTutar += Math.Round(Math.Abs(D(r, "TUTAR")), 2);

                    string paraId = ParaBirimiId(g.ParaBirimi);
                    string normPb = (Norm(g.ParaBirimi) == "$" || Norm(g.ParaBirimi) == "USD") ? "USD" : ((Norm(g.ParaBirimi) == "€" || Norm(g.ParaBirimi) == "EUR") ? "EUR" : "TRY");
                    decimal bKur = (normPb == "TRY" || g.BaslikKur <= 0m) ? 1m : g.BaslikKur;
                    decimal dovizTop = normPb == "TRY" ? topTutar : Math.Round(topTutar / bKur, 4);

                    JObject p = new JObject();
                    p["documentTypeId"] = g.DocTypeId;
                    p["payNumber"] = Kisalt(g.BelgeNo, 50);
                    p["date"] = Tarih(g.Tarih);
                    p["documentKindId"] = BosGuid;
                    p["userId"] = kullaniciId;
                    p["specialCode1"] = g.OzelKod1;
                    p["specialCode2"] = g.OzelKod2;
                    p["specialCode3"] = g.OzelKod3;
                    p["specialCode4"] = g.OzelKod4;
                    p["specialCode5"] = g.BaslikInd.ToString(CultureInfo.InvariantCulture);
                    p["businessId"] = isletmeId;
                    p["branchId"] = subeId;
                    p["grandTotal"] = topTutar;
                    p["currencyUnitId"] = paraId;
                    p["currencyUnitAmount"] = dovizTop;
                    p["currencyUnitRate"] = bKur;
                    p["isWriteToCustomer"] = true;
                    p["description1"] = Kisalt(g.Aciklama.Length > 0 ? g.Aciklama : ("Vega " + g.Yon + " (" + g.BelgeNo + ")"), 200);
                    p["description2"] = "";

                    ForzaApiResponse pr = PostJson("/api/Payments/add", p);
                    string paymentId = "";
                    if (pr.Success && !string.IsNullOrWhiteSpace(pr.ResponseBody))
                    {
                        try { JObject py = JObject.Parse(pr.ResponseBody); paymentId = Str(py["data"], "id"); if (paymentId.Length == 0) paymentId = Str(py, "id"); }
                        catch { }
                    }
                    if (string.IsNullOrEmpty(paymentId))
                    {
                        Interlocked.Increment(ref hatali);
                        _dosyaLog("HATA CariBordro Payments/add (" + g.BelgeNo + "): " + (pr.ErrorMessage ?? pr.ResponseBody), "CariBelgeHareketLog");
                        return;
                    }

                    bool tumDetayOk = true;
                    string ilkDetayHata = "";
                    foreach (DataRow r in g.Satirlar)
                    {
                        int hrkIzahat = I(r, "HRK_IZAHAT");
                        int paymentType = 1;
                        if (hrkIzahat == 1) paymentType = 1; // Nakit
                        else if (hrkIzahat == 2) paymentType = 2; // Cek
                        else if (hrkIzahat == 3) paymentType = 3; // Senet
                        else if (hrkIzahat == 4) paymentType = 4; // Visa
                        else if (hrkIzahat == 13) paymentType = 25; // Sahsi Visa
                        else if (hrkIzahat == 9 || g.Yon == "HAVGIR" || g.Yon == "HAVCIK") paymentType = 5; // Havale
                        else paymentType = 6; // Virman / Dekont / Diger

                        decimal sTutar = Math.Round(Math.Abs(D(r, "TUTAR")), 2);
                        string sPb = S(r, "PARABIRIMI");
                        string sParaId = ParaBirimiId(sPb);
                        string sNormPb = (Norm(sPb) == "$" || Norm(sPb) == "USD") ? "USD" : ((Norm(sPb) == "€" || Norm(sPb) == "EUR") ? "EUR" : "TRY");
                        decimal sKur = D(r, "KUR");
                        if (sKur <= 0m || sNormPb == "TRY") sKur = 1m;
                        decimal sDoviz = sNormPb == "TRY" ? sTutar : Math.Round(sTutar / sKur, 4);

                        DateTime vade = g.Tarih;
                        if (r.Table.Columns.Contains("VADE") && r["VADE"] != null && r["VADE"] != DBNull.Value)
                            try { vade = Convert.ToDateTime(r["VADE"], CultureInfo.InvariantCulture); } catch { }

                        string bankaHesapId = BosGuid;
                        if (paymentType == 2 || paymentType == 4 || paymentType == 5 || paymentType == 25)
                        {
                            string bKod = S(r, "BANKAKODU");
                            if (bKod.Length == 0) bKod = "GENEL BANKA";
                            bankaIdleri.TryGetValue(Norm(bKod), out bankaHesapId);
                            if (string.IsNullOrEmpty(bankaHesapId)) bankaHesapId = BosGuid;
                        }

                        string hrkInd = S(r, "HRK_IND");
                        string belgeNo = S(r, "BELGENO");
                        if (belgeNo.Length == 0) belgeNo = S(r, "SATIRBELGENO");
                        string kesideYeri = S(r, "KESIDEYERI");
                        string takipNo = S(r, "TAKIPNO");
                        if (paymentType == 2 || paymentType == 3)
                        {
                            if (belgeNo.Length == 0) belgeNo = takipNo.Length > 0 ? takipNo : (hrkInd.Length > 0 ? hrkInd : g.BelgeNo);
                            if (takipNo.Length == 0) takipNo = belgeNo.Length > 0 ? belgeNo : (g.BelgeNo + "-" + sira.ToString(CultureInfo.InvariantCulture));
                            if (kesideYeri.Length == 0) kesideYeri = "MERKEZ";
                        }

                        string trackKey = (paymentType == 2 || paymentType == 3 || paymentType == 4) ? Guid.NewGuid().ToString() : BosGuid;
                        JObject d = new JObject();
                        d["paymentId"] = paymentId;
                        d["description1"] = Kisalt(S(r, "ACIKLAMA").Length > 0 ? S(r, "ACIKLAMA") : g.Yon, 200);
                        d["description2"] = "";
                        d["amount"] = sTutar;
                        d["currencyUnitId"] = sParaId;
                        d["currencyUnitAmount"] = sDoviz;
                        d["reportCurrencyUnitId"] = BosGuid;
                        d["reportCurrencyUnitAmount"] = 0m;
                        d["currencyUnitRate"] = sKur;
                        d["reportCurrencyUnitRate"] = 0m;
                        d["projectId"] = BosGuid;
                        d["bankAccountId"] = bankaHesapId;
                        d["cashierId"] = kasaId;
                        d["customerId"] = musteriId;
                        d["customerName"] = Kisalt(musteriAd, 150);
                        d["paymentType"] = paymentType;
                        d["trackKey"] = trackKey;
                        d["maturityDate"] = Tarih(vade);
                        d["checkPromissoryNoteNumber"] = belgeNo;
                        d["checkPromissoryNoteLocation"] = kesideYeri;
                        d["checkPromissoryNoteTrackNumber"] = takipNo;
                        d["bankCardContractDetailId"] = BosGuid;
                        d["paymentTypeDescription"] = "";
                        if (paymentType == 4)
                        {
                            d["creditCardNumber"] = belgeNo;
                            d["creditCardExpirationDate"] = "0001-01-01T00:00:00";
                            d["creditCardConfirmationCode"] = "";
                            d["creditCardInstallmentsNumber"] = "";
                        }

                        ForzaApiResponse dr = PostJson("/api/PaymentDetails/Add", d);
                        string pdId = "";
                        if (dr.Success && !string.IsNullOrWhiteSpace(dr.ResponseBody))
                        {
                            try
                            {
                                JObject dy = JObject.Parse(dr.ResponseBody);
                                JToken dok = dy["success"];
                                if (dok == null || dok.Type != JTokenType.Boolean || (bool)dok)
                                {
                                    pdId = Str(dy["data"], "id");
                                    if (pdId.Length == 0) pdId = Str(dy, "id");
                                }
                            }
                            catch { }
                        }
                        if (!dr.Success || string.IsNullOrEmpty(pdId))
                        {
                            tumDetayOk = false;
                            ilkDetayHata = dr.ErrorMessage ?? dr.ResponseBody;
                            break;
                        }

                        if (paymentType == 2 || paymentType == 3 || paymentType == 4)
                        {
                            int stCode = I(r, "STATUS");
                            string durumId = (paymentType == 4) ? tahsilEdilecekId : ((stCode == 4 || stCode == 5 || stCode == 6 || stCode == 7 || stCode == 11 || stCode == 12) ? tahsilEdildiId : portfoyDurumId);
                            JObject tr = new JObject();
                            tr["PaymentDetailId"] = pdId;
                            tr["Date"] = Tarih(g.Tarih);
                            tr["TransactionStateId"] = durumId;
                            tr["BankAccountId"] = bankaHesapId;
                            tr["CashierId"] = kasaId;
                            tr["TrackKey"] = trackKey;
                            PostJson("/api/Transactions/add", tr);
                        }
                    }

                    if (tumDetayOk)
                    {
                        if (onBasariliBordro != null && g.BaslikInd > 0)
                        {
                            try { onBasariliBordro(g.Yon, g.BaslikInd); } catch { }
                        }
                        int bSay = Interlocked.Increment(ref basarili);
                        if (bSay <= 20 || bSay % 25 == 0)
                            Log(string.Format("  ✅ [API] Cari bordro aktarildi ({0}): {1} - {2} ({3:N2} {4})", g.Yon, g.BelgeNo, g.FirmaKodu, topTutar, normPb), 1);
                    }
                    else
                    {
                        _api.Get("/api/Payments/suspend?Id=" + paymentId);
                        Interlocked.Increment(ref hatali);
                        Log(string.Format("  ⚠️ [API] Cari bordro detayi eklenemedi ({0}): {1}", g.BelgeNo, Kisa(ilkDetayHata, 250)), 3);
                        _dosyaLog("HATA CariBordro PaymentDetails/Add (" + g.BelgeNo + "): " + ilkDetayHata, "CariBelgeHareketLog");
                    }
                });
            }

            sonuc.Basarili += basarili;
            sonuc.Hatali += hatali;
            return sonuc;
        }
    }
}

