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

                EkleBaslik("SÜRÜM v2.7.3 (25 Kasım 2026) - GÜNCEL SÜRÜM", Color.FromArgb(16, 185, 129), 11F, true);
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
