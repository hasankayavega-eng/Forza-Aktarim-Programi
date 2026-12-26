using System;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ForzaServis
{
    public partial class SurumGecmisiForm : Form
    {
        public SurumGecmisiForm()
        {
            InitializeComponent();
            try
            {
                Button btnKilavuzAc = new Button();
                btnKilavuzAc.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnKilavuzAc.BackColor = Color.FromArgb(238, 242, 255);
                btnKilavuzAc.ForeColor = Color.FromArgb(79, 70, 229);
                btnKilavuzAc.FlatStyle = FlatStyle.Flat;
                btnKilavuzAc.FlatAppearance.BorderColor = Color.FromArgb(199, 210, 254);
                btnKilavuzAc.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
                btnKilavuzAc.Cursor = Cursors.Hand;
                btnKilavuzAc.Size = new Size(148, 32);
                btnKilavuzAc.Location = new Point(306, 12);
                btnKilavuzAc.Text = "📖 Kullanım Kılavuzu";
                btnKilavuzAc.Click += delegate
                {
                    using (var frm = new KullanimKilavuzuForm())
                    {
                        frm.ShowDialog(this);
                    }
                };
                this.pnlFooter.Controls.Add(btnKilavuzAc);

                Button btnGuncelleKontrol = new Button();
                btnGuncelleKontrol.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnGuncelleKontrol.BackColor = Color.FromArgb(16, 185, 129);
                btnGuncelleKontrol.ForeColor = Color.White;
                btnGuncelleKontrol.FlatStyle = FlatStyle.Flat;
                btnGuncelleKontrol.FlatAppearance.BorderSize = 0;
                btnGuncelleKontrol.Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold);
                btnGuncelleKontrol.Cursor = Cursors.Hand;
                btnGuncelleKontrol.Size = new Size(165, 32);
                btnGuncelleKontrol.Location = new Point(132, 12);
                btnGuncelleKontrol.Text = "🔄 Güncelleme Kontrol Et";
                btnGuncelleKontrol.Click += delegate
                {
                    GitHubGuncelleme.GuncellemeKontrolEtAsync(this, false);
                };
                this.pnlFooter.Controls.Add(btnGuncelleKontrol);
                btnGuncelleKontrol.BringToFront();
            }
            catch { }
        }

        private void SurumGecmisiForm_Load(object sender, EventArgs e)
        {
            DoldurSurumGecmisi();
        }

        private void DoldurSurumGecmisi()
        {
            try
            {
                rtbHistory.Clear();
                rtbHistory.Margin = new Padding(12);

                EkleBaslik("SÜRÜM v2.8.12 (26 Aralık 2026) - GÜNCEL SÜRÜM", Color.FromArgb(16, 185, 129), 11F, true);
                EkleSatir("• [DÜZELTME] Açılış Devri Çift Yazım Koruması (Cari Devir + Belgeler):", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Belgeler ile Cari Devir birlikte seçildiğinde 01.01 tarihli 103/104 açılış devirlerinin 2 kez yazılması engellendi.\n");

                EkleBaslik("SÜRÜM v2.8.11 (26 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [DÜZELTME] Banka Devir Mükerrer Kayıt Koruması:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Banka Devir (SQL) ikinci kez çalıştırıldığında aynı banka ve tarihe mükerrer devir bordrosu yazılmasını engelleyen kontrol eklendi.\n");

                EkleBaslik("SÜRÜM v2.8.10 (26 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [DÜZELTME] SeriNumaralar Devir & Mutabakat Kontrol:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - SeriNumaralar Devir ön kontrolü TBLSERINUMARALARI tablosuna ve H.LN=S.GIRBELGEIND bağlantısına geçirildi; seri nolu tüm stoklar eksiksiz aktarılır.");
                EkleSatir("    - Mutabakat Kontrol cari sorgusundaki cr.Status=1 kısıtı kaldırılarak DEVİR/PEŞİN gibi pasif carilerin de doğru eşleşmesi sağlandı.\n");

                EkleBaslik("SÜRÜM v2.8.9 (26 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [DÜZELTME] Cari Devir Bakiye Hesaplama (FORZA=0 Filtresi Kaldırıldı):", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - CariDevirSorgusuOlustur içindeki FORZA=0 filtresi kaldırılarak hem Doğrudan SQL hem Web API modunda seçilen Devir Tarihine kadar gerçek net cari bakiyenin aktarılması sağlandı.\n");

                EkleBaslik("SÜRÜM v2.8.8 (26 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [DÜZELTME] Tüm Modüllerde Seçili Forza Firma (BusinessId) Standardı:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Stok Devir, Cari Devir, SeriNumaralar Devir, Belgeler ve Banka/Kasa modüllerinin tamamı artık ekranda seçili Forza Firma'ya yazar.");
                EkleSatir("• [DÜZELTME] Stok Devir Şube (BranchId='Hata') ve SeriNo Doğrudan Okuma:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - BusinessBranches boş döndüğünde oluşan BranchId='Hata' sorunu giderildi.");
                EkleSatir("    - SeriNumaralar Devir artık view'a ihtiyaç duymadan doğrudan TBLSERINUMARALARI tablosundan okur.\n");

                EkleBaslik("SÜRÜM v2.8.7 (26 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [DÜZELTME] Seri Numaraları Devir Otomatik View Oluşturma:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Kaynak Vega veritabanında VSERINUMARALITICARIMALLAR view'ı bulunmadığında TBLSERINUMARALARI üzerinden otomatik oluşturulur; seri nolu stoklar (STOKTIPI=100) eksiksiz aktarılır.\n");

                EkleBaslik("SÜRÜM v2.8.6 (26 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [YENİ] Gider Faturası (BELGETIPI = 165 -> GidFat) Hızlı Batch SQL Desteği:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - TBLALFAT içindeki 165 numaralı Gider Faturaları artık Hızlı Aktarım (Batch SQL) motorunda da GidFat (JoinType=86) olarak eksiksiz aktarılır.\n");

                EkleBaslik("SÜRÜM v2.8.5 (26 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [DÜZELTME] Stok Devir ve Cari Devir Cari Eşleştirme:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Stok Devir ('DEVİR' carisi) ve Cari Devir (Customers) sorgularındaki Status=1 şartı kaldırılarak pasif/arşiv carilerin de sorunsuz eşleşmesi sağlandı.\n");

                EkleBaslik("SÜRÜM v2.8.4 (25 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [YENİ] Bağımsız Windows Servisi (ForzaAktarimService.exe):", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Otomatik Aktarım Servisi artık gerçek bir Windows Hizmeti (services.msc -> ForzaAktarimService) olarak 7/24 bağımsız çalışır.");
                EkleSatir("    - Görevler ana ekrana hiç dokunmadan gizli arka plan süreci (--otogorev) olarak yürütülür; ana ekran asla donmaz.");
                EkleSatir("• [YENİ] Ana Ekran Güncelleme Uyarı Bandı & Arayüz İyileştirmeleri:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Yeni sürüm yayınlandığında ana pencerenin en üstünde sabit uyarı bandı ve tek tıkla 'Şimdi Güncelle' butonu görünür.");
                EkleSatir("    - Sürüm Geçmişi ve Otomatik Servis üst panelindeki buton/yazı çakışmaları temizlendi.\n");

                EkleBaslik("SÜRÜM v2.8.3 (25 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [YENİ] GitHub Otomatik Güncelleme Sistemi:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Program açılışında arka planda GitHub Releases üzerinden yeni sürüm kontrol edilir; yeni sürüm varsa sürüm notlarıyla birlikte tek tıkla otomatik indirip günceller.");
                EkleSatir("    - Sürüm Geçmişi penceresine '🔄 Güncelleme Kontrol Et' butonu eklendi.");
                EkleSatir("• [YENİ] ⚡ Hızlı Aktarım (Set-Based Batch SQL) Motoru:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Milyonluk veritabanları için Belgeler, Cari Bordrolar, Depo Hareket Fişi, Stok Devir ve Cari Devir modülleri 10.000 / 50.000'lik atomik SQL paketleriyle 100x hızlandırıldı.");
                EkleSatir("    - Otomatik Transaction Log Koruması: Hedef Forza DB otomatik SIMPLE moda alınır ve her 5 pakette bir CHECKPOINT + DBCC SHRINKFILE çalıştırılır.");
                EkleSatir("• [YENİ] Depo Hareket Fişi, UDL Oku & Mutabakat Fark Teşhis Ekranı:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Depo Hareket Fişi (TBLDEPOHARBASLIK/HAREKET -> DepÇık) çift taraflı depo giriş/çıkış ve SqlTransaction Rollback koruması ile eklendi.");
                EkleSatir("    - SQL Bağlantısı ekranına tek tıkla vegacon.udl okuyan 'UDL Oku' butonu ve Mutabakat ekranına çift tıkla fark teşhis penceresi eklendi.");
                EkleSatir("• [DÜZELTME] Evrensel Null / KUR=0 Koruması ve Belge Tipi Doğrulaması:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Normal SQL, Hızlı Batch SQL, Web API ve Otomatik Servis genelinde NULL string, boş PARABIRIMI (-> TL) ve KUR=0 (-> 1) koruması ile Banka Hareketleri satır bazlı hata izolasyonu eklendi.");
                EkleSatir("    - Tüm DocumentTypes.ShortName eşleştirmeleri (SatFat, AlFat, Alİade, SatIade, CarGir, CarÇık vb.) birebir doğrulandı.\n");

                EkleBaslik("SÜRÜM v2.8.2 (17 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [DÜZELTME] SQL Cari Devir ve Banka Devir Yönlendirmesi:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Doğrudan SQL Insert modunda 'Cari Devir' seçildiğinde CariBakiye yerine BankaBakiye çağrılmasına yol açan switch hatası giderildi.");
                EkleSatir("    - Ana aktarım akışında eksik olan 'Banka Devir' bloğu hem SQL (BankaBakiye) hem Web Servis (BankaDevirAktar) için ayrı ayrı devreye alındı.");
                EkleSatir("• [YENİ] API Tarafında Eksik Modül Bağlantıları Tamamlandı:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Web Servis (Forza API) modunda 'Kullanıcılar' (KullaniciAktar), 'Banka Devir' (BankaDevirAktar), 'Çek Devir' (EvrakDevirAktar / IZAHAT=2) ve 'Senet Devir' (EvrakDevirAktar / IZAHAT=3) doğrudan gerçek API uçlarına bağlandı.");
                EkleSatir("• [DÜZELTME] API Mutabakat Sayfalama Limiti Kaldırıldı:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Büyük veritabanlarında Cari ve Stok API mutabakatındaki 10.000 kayıt ve Belge mutabakatındaki 3.000 kayıt sınırı kaldırılarak 500 sayfaya kadar (500.000 kayıt) otomatik sayfalamalı hale getirildi.");
                EkleSatir("• [DÜZELTME] Otomatik Servis Çakışma Koruması:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Otomatik Servis görevleri çalışırken Application.DoEvents sırasında ikinci bir görevin üst üste başlamasını engelleyen '_aktarimDevamEdiyor' kilidi aktif edildi.\n");

                EkleBaslik("SÜRÜM v2.8.0 (13 Aralık 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [YENİ] Forza Bulut / Web Servis (REST API) Tam Kapsamlı Aktarım Motoru:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Forza veritabanına doğrudan SQL erişimi olmayan bulut ve uzak sunucular için '🌐 Web Servis (Forza API)' yöntemi uçtan uca yenilendi.");
                EkleSatir("    - 17 aktarım modülü doğrudan Forza Web API üzerinden çalışır: Kullanıcılar, Depolar, Şubeler/Kasalar, Bankalar, Cariler Genel, Stoklar Genel, Stok Devir, Cari Devir, Belgeler (Fatura/İrsaliye/Stok Fişleri + Cari Bordro Hareketleri), Banka Devir, Banka Hareketleri, Çek Devir, Senet Devir, Visa Devir, Kalan Siparişler, Kasa Hareketleri ve Proforma Fatura.");
                EkleSatir("    - Akıllı Modül Kilidi: 'Web Servis (Forza API)' seçildiğinde desteklenen 17 modül otomatik aktif gelir; 'Doğrudan SQL Insert' moduna geçildiğinde tüm 21 modül serbestçe seçilebilir.");
                EkleSatir("• [YENİ] Stok ve Cari Kartlarda Özel Kodlar, Birimler, Barkodlar ve Fiyatlar (API):", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Stok Özel Kod 1..20 ve Cari Özel Kod 1..7 değerleri Forza Kategori Etiketleri (CategoryLables) ve Kategorileri (Categories) altında otomatik açılıp kartlara bağlanır.");
                EkleSatir("    - Stok birimlerine ait 6 kademe Satış Fiyatı (SATISFIYATI1..6), Alış Fiyatı ve Maliyet bilgileri varsayılan fiyat listelerine otomatik aktarılır.");
                EkleSatir("    - 'Firma Bazlı' işaretlenmediğinde stok ve cari kartlar tüm Forza firmalarında dolu ve ortak açılacak şekilde senkronize edilir.");
                EkleSatir("• [YENİ] Stok, Cari, Banka, Çek, Senet, Visa Devir ve Kalan Siparişler (API & SQL):", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Eksik Tanım Otomatik Açma: Devir ve sipariş aktarımları sırasında Forza'da henüz açılmamış Depo, Birim veya Banka kodu varsa aktarım durmaz; ilgili depo/banka otomatik oluşturulup işlem tamamlanır.");
                EkleSatir("    - Çek, Senet ve Visa Devir: Vega'da Takip No, Belge No veya Keşide Yeri boş bırakılmış çek-senet kayıtlarına otomatik yedek değer atanır; tahsil edilmemiş POS/Visa alacakları (STATUS=27) 'Tahsil Edilecek' durumu ile aktarılır.");
                EkleSatir("    - Kalan Siparişler (API): Açık (AK=0) alınan ve verilen siparişlerin (e-ticaret siparişleri dahil) yalnızca sevk edilmemiş kalan miktarları orantılı tutar/KDV hesabıyla Forza Alınan/Verilen Sipariş kartlarına aktarılır.");
                EkleSatir("    - Mükerrer Koruma (Idempotent Aktarım): Aynı aktarım tekrar çalıştırıldığında mevcut kartlar güncellenir, daha önce aktarılmış devir fişleri/bordroları ve siparişler mükerrer kayıt açmadan güvenle atlanır.");
                EkleSatir("• [PERFORMANS] Yüksek Hızlı Paralel API Gönderimi ve Aktarım Öncesi Onay:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - 16 kanallı paralel gönderim (Parallel.ForEach), 128 HTTP bağlantı havuzu, toplu cari sayfalama ve barkod önbellekleme ile büyük veritabanlarında API aktarım hızı katlandı.");
                EkleSatir("    - Aktarım başlamadan önce Kaynak DB, Dönem, Hedef Firma, Yöntem, Devir Tarihi ve Seçili Modülleri özetleyen güvenlik onay penceresi eklendi.");
                EkleSatir("• [YENİ] Çoklu Firma Forza Otomatik Aktarım Servisi (Ayrı Sekme & Zamanlayıcı):", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Sol menüye '🤖 Otomatik Servis' sekmesi eklendi; birden fazla firma / veritabanı için ayrı ayrı Kaynak Vega DB, Dönem, Hedef Forza Firma, Yöntem (API/SQL), Dakika Periyodu, Başlangıç Tarihi (>=) ve Modül listesi tanımlanabilir.");
                EkleSatir("    - Görev listesi 'OtomatikServisGorevleri.json' dosyasında saklanır; belirlenen dakikalarda her firma sırayla ve sessizce (onay sormadan) aktarılır.");
                EkleSatir("    - Windows açılışında otomatik başlama (--servis) ve küçültüldüğünde sağ alt sistem tepsisinde arka planda çalışma desteği eklendi.");
                EkleSatir("• [YENİ] Forza ↔ Vepos Cari Eşleştirme & Tek Tırnak / Sıfır Kur Koruması:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Forza Vepos Eşleme ekranına Stok eşleştirmenin yanı sıra Cari (Customers ↔ TBLSPOSCARILER) eşleştirme ve ID Swap desteği eklendi.");
                EkleSatir("    - Hatalı Belge Kontrol ekranına miktar=0 hareket kontrolü, boş/null cari ve stok kodu tespiti; SQL aktarımlarına tek tırnak (') kaçırma ve sıfır kur (KUR=0 -> 1) koruması eklendi.\n");

                EkleBaslik("SÜRÜM v2.7.3 (25 Kasım 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [YENİ] Vega Hatalı Belge ve Stok Çarpan Kontrolü & Otomatik Onarım Modülü:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Ana ekranda (Veri Aktarımı) seçili Vega Veritabanı, Firma ve Dönem için '🔍 Hatalı Belge & Çarpan Kontrol' butonu eklendi.");
                EkleSatir("    - Stok Birim Çarpan Kontrolü: TBLBIRIMLEREX tablosunda CARPAN <= 0 veya NULL olan kayıtları tespit etme, arama ve tek tıkla 1 yapma (otomatik onar).");
                EkleSatir("    - Hatalı / Eksik Belgeler: 10 farklı Vega belge tablosunda (Satış/Alış Faturaları, İrsaliyeler, Sayım Fişleri, Siparişler vb.) satırsız belgeleri, kuru 0 olan belgeleri ve tanımsız cari/depo bağlantılarını denetleme.");
                EkleSatir("    - Kuru 0 Olan Belgeleri Otomatik Onar (KUR = 1) butonu ile tek tıkla toplu düzeltme.");
                EkleSatir("    - Hatalı kayıtları UTF-8 Türkçe Excel (CSV) formatında tek tıkla dışa aktarma.\n");

                EkleBaslik("SÜRÜM v2.7.2 (19 Kasım 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [DÜZELTME] Forza ↔ Vepos ID Swap Mükerrer Kayıt Hatası Giderildi:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Vepos TBLSPOSSTOKLAR tablosunda birden fazla aynı stok koduna sahip kayıtlar nedeniyle oluşan 'Violation of PRIMARY KEY constraint #TmpVeposSwap' hatası giderildi.");
                EkleSatir("    - SQL CTE ROW_NUMBER() ile 1-e-1 tekilleştirme yapıldı, 28.000+ ürünün ID güncellemesi 1 saniyenin altında hatasız ve güvenle tamamlanacak hale getirildi.");
                EkleSatir("    - Foreign Key kısıtlamaları güvenle yönetilerek işlem sonrası kısıtlamaların sorunsuz geri açılması sağlandı.");
                EkleSatir("• [DÜZELTME] Şefim POS Aktarımında Null Çevirme Hatası Giderildi:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Ürün Seçenekleri (ProductChoices ve ProductOptions) aktarımındaki 'Error converting value {null} to type System.Int32' hatası kökten çözüldü.");
                EkleSatir("    - DataTable doğrudan bellekten işlenerek JSON serileştirme/deserileştirme bağımlılığı ve null int dönüşüm hataları tamamen kaldırıldı.");
                EkleSatir("• [YENİ] Entegre Redis Önbellek Yönetimi & Otomatik Temizleme (Auto-Flush):", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Forza ERP web servislerinin önbelleğini (Redis Cache) sıfırlamak için servisi manuel kapatıp açma zorunluluğu kaldırıldı.");
                EkleSatir("    - Tüm aktarımların bitiminde arka planda TCP soket üzerinden otomatik 'FLUSHALL' çalıştırılır; sol menüde '⚡ Redis Temizle' butonu yer alır.\n");

                EkleBaslik("SÜRÜM v2.7.0 (18 Kasım 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);

                EkleBaslik("SÜRÜM v2.6.0 (17 Kasım 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [YENİ] Vega Şefim Restoran POS Entegrasyonu Modülü:", Color.FromArgb(30, 41, 59), true);
                EkleSatir("    - Şefim POS veritabanındaki şubeleri [Branches] ve [PriceHeaders] tablolarına otomatik aktarma altyapısı kuruldu.");
                EkleSatir("    - Menü Ürünleri, 'ADET' birimleri ve satış fiyatları Forza [Products], [ProductUnits] ve [ProductPrices] tablolarına eksiksiz aktarılmaktadır.");
                EkleSatir("    - Ürün Seçenekleri (Choice1 / Choice2 porsiyon, boyut, hamur varyantları) [ProductChoices] ve [ProductChoicePrices] olarak aktarılmaktadır.");
                EkleSatir("    - Ekstra Ürün Opsiyonları (Options sos, malzeme ekstraları ve OptionCats kategorileri) Forza [ProductOptions] olarak aktarılmaktadır.");
                EkleSatir("• [DÜZELTME] SQL ve Null Değer Güvenliği:");
                EkleSatir("    - Choice2 veya boş seçenek tablolarında SQL Server'ın 'ISNULL(Id, '')' ifadesini integer 0'a çevirerek oluşturduğu deserialization hatası giderildi (WHERE C2.Id IS NOT NULL).");
                EkleSatir("    - Sefim DTO veri modelindeki Id, Price ve VatRate alanları nullable (int?, decimal?) yapılarak olası boş verilerde sıfır hata toleransı sağlandı.");
                EkleSatir("• [YENİ] Program İçi Sürüm Geçmişi (Changelog) Penceresi:");
                EkleSatir("    - Kullanıcıların ve teknik ekibin tüm versiyon güncellemelerini detaylarıyla takip edebileceği bu pencere entegre edildi.\n");

                EkleBaslik("SÜRÜM v2.5.0 (17 Kasım 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [YENİ] Forza ↔ Vepos Gelişmiş Ürün Eşleştirme ve Swap:");
                EkleSatir("    - Forza Products.Code ile Vepos TBLSPOSSTOKLAR.KODU alanları arasında FULL OUTER JOIN ile tam kapsamlı çapraz tarama sağlandı.");
                EkleSatir("    - Eşleşen ürünlerin yanı sıra 'Sadece Forza\\'da Var' ve 'Sadece Vepos\\'ta Var' ürünleri tek ekranda renk kodlu olarak listelendi.");
                EkleSatir("    - 8 farklı akıllı durum filtresi eklendi (Tüm Ürünler, Kayıtlı, Yeni, ID Değişenler, Değişmeyenler, Sadece Forza, Sadece Vepos).");
                EkleSatir("• [YENİ] Vepos ID Değiştirme (Swap) & Log Raporu:");
                EkleSatir("    - Forza ID'sini Vepos Stock Ind ile güvenle değiştiren, eski ID'yi saklayan ve ProductVeposMappingLogs tablosunda tarihçeyi tutan altyapı oluşturuldu.");
                EkleSatir("    - Yapılan ID değişikliklerinin incelenebildiği 'ID Değişiklik Logu' penceresi (VeposLogForm) ve Excel dışa aktarım özelliği eklendi.\n");

                EkleBaslik("SÜRÜM v2.4.0 (9 Kasım 2026)", Color.FromArgb(79, 70, 229), 10.5F, true);
                EkleSatir("• [YENİ] Mutabakat & Kontrol Raporlama Motoru:");
                EkleSatir("    - Vega (Arctos / A5 / VegaWin) ERP ile Forza Bulut veritabanları arasında Stok, Cari, Fatura, Kasa ve Banka devir kayıtlarının canlı mutabakatı sağlandı.");
                EkleSatir("    - Fark tespit edilen kalemlerde detaylı mutabakat kartları ve renkli uyarılar getirildi.");
                EkleSatir("• [YENİ] Mutabakat Canlı SQL Sorgu Görüntüleyici (MutabakatSqlGosterForm):");
                EkleSatir("    - Kontrol panelinde hesaplama yapan SQL sorgularının kullanıcı tarafından canlı incelenmesi ve panoya kopyalanması sağlandı.\n");

                EkleBaslik("SÜRÜM v2.0.0 (Ekim 2026)", Color.FromArgb(100, 116, 139), 10F, true);
                EkleSatir("• [YENİ] Modern Arayüz ve Navigasyon Tasarımı:");
                EkleSatir("    - Sol sidebar menü yapısı, durum rozetleri, sekmeli organizasyon ve profesyonel kart tasarımları entegre edildi.");
                EkleSatir("• [GELİŞTİRME] Çoklu Firma ve Dönem Desteği:");
                EkleSatir("    - Dinamik firma ve dönem seçimi, UDL tabanlı SQL bağlantı sihirbazı (SqlAyarForm) güncellendi.");
                EkleSatir("• [GELİŞTİRME] Belge ve Kasa Devirleri:");
                EkleSatir("    - Fatura, İrsaliye, Sipariş, Kasa Hareketleri ve Banka Hareketleri aktarım algoritmaları hızlandırıldı.\n");

                EkleBaslik("SÜRÜM v1.0.0 (İlk Sürüm)", Color.FromArgb(100, 116, 139), 10F, true);
                EkleSatir("• Vega ERP (Stok, Cari, Fatura) temel aktarım fonksiyonları.");
                EkleSatir("• Forza REST API Entegrasyon modülleri.");

                rtbHistory.SelectionStart = 0;
                rtbHistory.ScrollToCaret();
            }
            catch { }
        }

        private void EkleBaslik(string baslik, Color renk, float boyut, bool cizgiKoy = false)
        {
            rtbHistory.SelectionStart = rtbHistory.TextLength;
            rtbHistory.SelectionLength = 0;
            rtbHistory.SelectionFont = new Font("Segoe UI Semibold", boyut, FontStyle.Bold);
            rtbHistory.SelectionColor = renk;
            rtbHistory.AppendText(baslik + "\n");

            if (cizgiKoy)
            {
                rtbHistory.SelectionStart = rtbHistory.TextLength;
                rtbHistory.SelectionLength = 0;
                rtbHistory.SelectionFont = new Font("Segoe UI", 7.5F, FontStyle.Regular);
                rtbHistory.SelectionColor = Color.FromArgb(226, 232, 240);
                rtbHistory.AppendText(new string('─', 75) + "\n\n");
            }
        }

        private void EkleSatir(string satir, Color? renk = null, bool bold = false)
        {
            rtbHistory.SelectionStart = rtbHistory.TextLength;
            rtbHistory.SelectionLength = 0;
            rtbHistory.SelectionFont = new Font("Segoe UI", 8.75F, bold ? FontStyle.Bold : FontStyle.Regular);
            rtbHistory.SelectionColor = renk ?? Color.FromArgb(51, 65, 85);
            rtbHistory.AppendText(satir + "\n");
        }

        private void btnKapat_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnKopyala_Click(object sender, EventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(rtbHistory.Text))
                {
                    Clipboard.SetText(rtbHistory.Text);
                    MessageBox.Show("Sürüm geçmişi panoya kopyalandı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kopyalama hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
