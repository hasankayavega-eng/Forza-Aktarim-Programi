using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ForzaServis
{
    public class KullanimKilavuzuForm : Form
    {
        private Panel pnlHeader;
        private Label lblHeaderTitle;
        private Label lblHeaderSub;
        private Label lblBadge;
        private Panel pnlNavBar;
        private Button btnBolumTumu;
        private Button btnBolumYontem;
        private Button btnBolumApi;
        private Button btnBolumSql;
        private Button btnBolumSss;
        private TextBox txtArama;
        private Button btnAra;
        private Panel pnlFooter;
        private Label lblFooterInfo;
        private Button btnDisaAktar;
        private Button btnKopyala;
        private Button btnKapat;
        private RichTextBox rtbKilavuz;
        private int _sonAramaKonumu = 0;
        private string _aktifBolum = "TUMU";

        public KullanimKilavuzuForm()
        {
            BilesenleriOlustur();
        }

        private void BilesenleriOlustur()
        {
            this.Text = "Forza Aktarım Programı v2.8.0 - Bayi Kullanım Kılavuzu";
            this.ClientSize = new Size(880, 660);
            this.MinimumSize = new Size(760, 540);
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.White;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            this.ShowInTaskbar = false;

            // Üst Başlık Paneli
            pnlHeader = new Panel();
            pnlHeader.Dock = DockStyle.Top;
            pnlHeader.Height = 76;
            pnlHeader.BackColor = Color.FromArgb(30, 41, 59);

            lblHeaderTitle = new Label();
            lblHeaderTitle.AutoSize = true;
            lblHeaderTitle.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblHeaderTitle.ForeColor = Color.White;
            lblHeaderTitle.Location = new Point(18, 14);
            lblHeaderTitle.Text = "📖 Forza Aktarım Programı — Bayi Kullanım Kılavuzu";

            lblHeaderSub = new Label();
            lblHeaderSub.AutoSize = true;
            lblHeaderSub.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            lblHeaderSub.ForeColor = Color.FromArgb(148, 163, 184);
            lblHeaderSub.Location = new Point(20, 44);
            lblHeaderSub.Text = "Bulut (Web API) Aktarımı, Yerel SQL Aktarımı, Vepos / Şefim Eşleştirme ve Sık Sorulan Sorular";

            lblBadge = new Label();
            lblBadge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblBadge.BackColor = Color.FromArgb(79, 70, 229);
            lblBadge.ForeColor = Color.White;
            lblBadge.Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold);
            lblBadge.Size = new Size(138, 28);
            lblBadge.Location = new Point(724, 24);
            lblBadge.TextAlign = ContentAlignment.MiddleCenter;
            lblBadge.Text = "SAHA REHBERİ v2.8.0";

            pnlHeader.Controls.Add(lblBadge);
            pnlHeader.Controls.Add(lblHeaderSub);
            pnlHeader.Controls.Add(lblHeaderTitle);

            // Bölüm Seçim ve Arama Çubuğu
            pnlNavBar = new Panel();
            pnlNavBar.Dock = DockStyle.Top;
            pnlNavBar.Height = 46;
            pnlNavBar.BackColor = Color.FromArgb(241, 245, 249);
            pnlNavBar.Padding = new Padding(12, 7, 12, 7);

            btnBolumTumu = SekmeButonuOlustur("📚 Tüm Kılavuz", 12, 118);
            btnBolumTumu.Click += delegate { BolumGoster("TUMU", btnBolumTumu); };

            btnBolumYontem = SekmeButonuOlustur("🧭 Yöntem & Hazırlık", 136, 142);
            btnBolumYontem.Click += delegate { BolumGoster("YONTEM", btnBolumYontem); };

            btnBolumApi = SekmeButonuOlustur("🌐 Bulut API (17 Modül)", 284, 156);
            btnBolumApi.Click += delegate { BolumGoster("API", btnBolumApi); };

            btnBolumSql = SekmeButonuOlustur("🗄️ Yerel SQL & POS", 446, 134);
            btnBolumSql.Click += delegate { BolumGoster("SQL", btnBolumSql); };

            btnBolumSss = SekmeButonuOlustur("💡 Saha SSS", 586, 96);
            btnBolumSss.Click += delegate { BolumGoster("SSS", btnBolumSss); };

            btnAra = new Button();
            btnAra.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnAra.BackColor = Color.FromArgb(79, 70, 229);
            btnAra.ForeColor = Color.White;
            btnAra.FlatStyle = FlatStyle.Flat;
            btnAra.FlatAppearance.BorderSize = 0;
            btnAra.Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold);
            btnAra.Cursor = Cursors.Hand;
            btnAra.Size = new Size(52, 28);
            btnAra.Location = new Point(814, 9);
            btnAra.Text = "Bul";
            btnAra.Click += btnAra_Click;

            txtArama = new TextBox();
            txtArama.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            txtArama.Font = new Font("Segoe UI", 9F);
            txtArama.Size = new Size(116, 24);
            txtArama.Location = new Point(692, 11);
            txtArama.KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    btnAra_Click(s, EventArgs.Empty);
                }
            };

            pnlNavBar.Controls.Add(btnBolumTumu);
            pnlNavBar.Controls.Add(btnBolumYontem);
            pnlNavBar.Controls.Add(btnBolumApi);
            pnlNavBar.Controls.Add(btnBolumSql);
            pnlNavBar.Controls.Add(btnBolumSss);
            pnlNavBar.Controls.Add(txtArama);
            pnlNavBar.Controls.Add(btnAra);

            // Alt Panel
            pnlFooter = new Panel();
            pnlFooter.Dock = DockStyle.Bottom;
            pnlFooter.Height = 54;
            pnlFooter.BackColor = Color.FromArgb(248, 250, 252);

            lblFooterInfo = new Label();
            lblFooterInfo.AutoSize = true;
            lblFooterInfo.Font = new Font("Segoe UI", 8.25F);
            lblFooterInfo.ForeColor = Color.FromArgb(100, 116, 139);
            lblFooterInfo.Location = new Point(18, 19);
            lblFooterInfo.Text = "İpucu: Üstteki sekmelerden istediğiniz konuya geçebilir veya sağ üstten kelime araması yapabilirsiniz.";

            btnDisaAktar = new Button();
            btnDisaAktar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnDisaAktar.BackColor = Color.White;
            btnDisaAktar.ForeColor = Color.FromArgb(51, 65, 85);
            btnDisaAktar.FlatStyle = FlatStyle.Flat;
            btnDisaAktar.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnDisaAktar.Font = new Font("Segoe UI", 8.5F);
            btnDisaAktar.Cursor = Cursors.Hand;
            btnDisaAktar.Size = new Size(134, 32);
            btnDisaAktar.Location = new Point(518, 11);
            btnDisaAktar.Text = "💾 Dosyaya Kaydet";
            btnDisaAktar.Click += btnDisaAktar_Click;

            btnKopyala = new Button();
            btnKopyala.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnKopyala.BackColor = Color.White;
            btnKopyala.ForeColor = Color.FromArgb(51, 65, 85);
            btnKopyala.FlatStyle = FlatStyle.Flat;
            btnKopyala.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnKopyala.Font = new Font("Segoe UI", 8.5F);
            btnKopyala.Cursor = Cursors.Hand;
            btnKopyala.Size = new Size(112, 32);
            btnKopyala.Location = new Point(660, 11);
            btnKopyala.Text = "📋 Kopyala";
            btnKopyala.Click += btnKopyala_Click;

            btnKapat = new Button();
            btnKapat.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnKapat.BackColor = Color.FromArgb(79, 70, 229);
            btnKapat.ForeColor = Color.White;
            btnKapat.FlatStyle = FlatStyle.Flat;
            btnKapat.FlatAppearance.BorderSize = 0;
            btnKapat.Font = new Font("Segoe UI Semibold", 8.75F, FontStyle.Bold);
            btnKapat.Cursor = Cursors.Hand;
            btnKapat.Size = new Size(86, 32);
            btnKapat.Location = new Point(780, 11);
            btnKapat.Text = "Kapat";
            btnKapat.Click += delegate { this.Close(); };

            pnlFooter.Controls.Add(lblFooterInfo);
            pnlFooter.Controls.Add(btnDisaAktar);
            pnlFooter.Controls.Add(btnKopyala);
            pnlFooter.Controls.Add(btnKapat);

            // İçerik RichTextBox
            rtbKilavuz = new RichTextBox();
            rtbKilavuz.Dock = DockStyle.Fill;
            rtbKilavuz.BorderStyle = BorderStyle.None;
            rtbKilavuz.BackColor = Color.White;
            rtbKilavuz.ReadOnly = true;
            rtbKilavuz.ScrollBars = RichTextBoxScrollBars.Vertical;
            rtbKilavuz.DetectUrls = false;

            this.Controls.Add(rtbKilavuz);
            this.Controls.Add(pnlFooter);
            this.Controls.Add(pnlNavBar);
            this.Controls.Add(pnlHeader);

            this.Load += delegate { BolumGoster("TUMU", btnBolumTumu); };
        }

        private Button SekmeButonuOlustur(string metin, int sol, int genislik)
        {
            Button btn = new Button();
            btn.Location = new Point(sol, 8);
            btn.Size = new Size(genislik, 30);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btn.FlatAppearance.BorderSize = 1;
            btn.BackColor = Color.White;
            btn.ForeColor = Color.FromArgb(51, 65, 85);
            btn.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular);
            btn.Cursor = Cursors.Hand;
            btn.Text = metin;
            return btn;
        }

        private void AktifSekmeBoyama(Button aktif)
        {
            Button[] tumu = new Button[] { btnBolumTumu, btnBolumYontem, btnBolumApi, btnBolumSql, btnBolumSss };
            for (int i = 0; i < tumu.Length; i++)
            {
                if (tumu[i] == aktif)
                {
                    tumu[i].BackColor = Color.FromArgb(79, 70, 229);
                    tumu[i].ForeColor = Color.White;
                    tumu[i].Font = new Font("Segoe UI Semibold", 8.25F, FontStyle.Bold);
                }
                else
                {
                    tumu[i].BackColor = Color.White;
                    tumu[i].ForeColor = Color.FromArgb(51, 65, 85);
                    tumu[i].Font = new Font("Segoe UI", 8.25F, FontStyle.Regular);
                }
            }
        }

        private void BolumGoster(string bolum, Button aktifButon)
        {
            _aktifBolum = bolum;
            _sonAramaKonumu = 0;
            AktifSekmeBoyama(aktifButon);

            rtbKilavuz.SuspendLayout();
            rtbKilavuz.Clear();

            if (bolum == "TUMU" || bolum == "YONTEM")
            {
                YazBolumYontemVeHazirlik();
            }
            if (bolum == "TUMU" || bolum == "API")
            {
                YazBolumApiAktarim();
            }
            if (bolum == "TUMU" || bolum == "SQL")
            {
                YazBolumSqlVePos();
            }
            if (bolum == "TUMU" || bolum == "SSS")
            {
                YazBolumSss();
            }

            rtbKilavuz.SelectionStart = 0;
            rtbKilavuz.SelectionLength = 0;
            rtbKilavuz.ScrollToCaret();
            rtbKilavuz.ResumeLayout();
        }

        private void YazBolumYontemVeHazirlik()
        {
            EkleAnaBaslik("1. HANGİ AKTARIM YÖNTEMİNİ SEÇMELİYİM?", Color.FromArgb(79, 70, 229));
            EkleMadde("🌐 Web Servis (Forza API) — Bulut / Uzak Forza Sunucusu:",
                "Müşteri Forza Bulut kullanıyorsa ve Forza SQL veritabanına doğrudan erişiminiz yoksa bu yöntemi seçin. Yalnızca yerel Vega SQL bağlantısı + Forza API adresi ve kullanıcı/şifre bilgisi yeterlidir. Temel kartlar, fiyatlar, özel kodlar, tüm devirler, açık siparişler, proformalar ve tüm ticari/cari/banka/kasa hareketleri (toplam 17 modül) doğrudan REST API üzerinden aktarılır.");
            EkleMadde("🗄️ Doğrudan SQL Insert — Yerel / Aynı Ağdaki Forza SQL Sunucusu:",
                "Hem Vega hem de Forza SQL veritabanı aynı SQL Server üzerinde veya yerel ağda erişilebilirse bu yöntemi seçin. Tüm 21 modül (geçmiş fatura/irsaliye belgeleri, kasa ve banka hareketleri dahil) yüksek hızda SQL üzerinden aktarılır.");

            EkleBosluk();
            EkleAnaBaslik("2. AKTARIM ÖNCESİ 1 DAKİKALIK VERİ KONTROLÜ (ÖNERİLEN)", Color.FromArgb(16, 185, 129));
            EkleParagraf("Aktarıma başlamadan önce Vega veritabanındaki olası veri eksiklerini tek tıkla temizlemek için:");
            EkleAdim("1", "Ana ekranda kaynak 'Arctos/A5 Db' ve 'Vega Dönem' seçiminizi yapın.");
            EkleAdim("2", "Ortadaki sarı '🔍 Hatalı Belge & Çarpan Kontrol' butonuna tıklayın.");
            EkleAdim("3", "Stok Birim Çarpanı 0/Boş Olanlar varsa 'Seçilenleri Onar (CARPAN = 1)' butonuna basın.");
            EkleAdim("4", "Kuru 0 Olan Belgeler varsa 'Kuru 0 Olanları Onar (KUR = 1)' butonuna basın.");
            EkleAdim("5", "Stok kodu veya cari kodu boş satırlar ya da miktarı 0 olan hareketler listelenirse kontrol edip gerekirse Excel'e aktarın.");
            EkleBosluk();
        }

        private void YazBolumApiAktarim()
        {
            EkleAnaBaslik("3. ADIM ADIM WEB SERVİS (FORZA API) İLE BULUT AKTARIMI", Color.FromArgb(79, 70, 229));

            EkleAltBaslik("Adım 1 — Forza API Bağlantısını Doğrulama");
            EkleAdim("•", "Sol menüden '🌐 Forza API Bağlantısı' sekmesine girin.");
            EkleAdim("•", "API Base URL (ör. https://forza.vegayazilim.com.tr:8805), Kullanıcı Adı ve Şifre bilgilerini girip '🔑 Bağlan / Token Al' butonuna tıklayın.");
            EkleAdim("•", "'🟢 Bağlandı' durumunu gördüğünüzde adres ve kullanıcı bilgileriniz otomatik olarak kaydedilir.");

            EkleAltBaslik("Adım 2 — Kaynak Dönem, Hedef Firma ve Devir Tarihi Seçimi");
            EkleAdim("•", "'Veri Aktarımı' ekranına dönüp Yöntem olarak '🌐 Web Servis (Forza API)' seçeneğini işaretleyin.");
            EkleAdim("•", "'Arctos/A5 Db' ve 'Vega Dönem' seçimlerinizi yapın.");
            EkleAdim("•", "'Forza Firma' açılır listesinden hedef Forza firmasını seçin (liste API sunucusundan otomatik yüklenir; yenilemek isterseniz yanındaki 'Firma Seç' butonuna tıklayın).");
            EkleAdim("•", "'Devir Tarihi' alanından hangi tarihe kadar olan stok/cari/banka bakiyelerinin devir fişi olarak toplanacağını belirleyin (ör. 31.12.2026).");
            EkleAdim("•", "'Firma Bazlı' kutucuğu İŞARETSİZ bırakılırsa (Önerilen - Genel Kart) açılan stok ve cari kartlar Forza'daki tüm grup firmalarında ortak ve dolu görünür. İşaretlenirse yalnızca seçili firmaya bağlanır.");

            EkleAltBaslik("Adım 3 — API Modunda Otomatik Seçilen 17 Modül ve Görevleri");
            EkleParagraf("API moduna geçtiğinizde desteklenen 17 modül otomatik işaretli gelir (istediğinizin işaretini kaldırabilirsiniz; örneğin yalnızca devir yapacaksanız hareket modüllerinin işaretini kaldırabilirsiniz):");
            EkleAdim("1. Kullancilar", "Vega kullanıcılarını Forza'ya açar veya günceller.");
            EkleAdim("2. Depolar", "Vega depolarını Forza'ya açar veya günceller.");
            EkleAdim("3. Subeler/Kasalar", "Vega şube ve kasa kartlarını Forza'ya açar.");
            EkleAdim("4. Bankalar", "Hedef Forza firması altında banka hesaplarını IBAN ve hesap numarasıyla açar / günceller.");
            EkleAdim("5. Cariler Genel", "Cari kartlar, adresler, vergi bilgileri ve Özel Kod 1..7 kategorilerini aktarır.");
            EkleAdim("6. Stoklar Genel", "Stok kartları, birimler, barkodlar, Özel Kod 1..20, Satış Fiyatı 1..6, Alış Fiyatı ve Maliyet bilgilerini aktarır.");
            EkleAdim("7. Stok Devir", "Devir tarihine kadar olan net depo envanterini depo bazında Stok Devir Giriş / Çıkış Fişi olarak aktarır.");
            EkleAdim("8. Cari Devir", "Devir tarihine kadar olan net cari borç/alacak bakiyelerini döviz ve TL bazında Giriş / Çıkış Bordrosu (Devir) olarak aktarır.");
            EkleAdim("9. Belgeler", "Devir tarihinden itibaren Satış/Alış/İade/Gider Faturaları, İrsaliyeler, Stok/Sayım/Üretim/POS Fişleri ile Cari Giriş/Çıkış/İade Bordrolarını (Nakit, Çek, Senet, Visa, Havale, Virman) aktarır.");
            EkleAdim("10. Banka Devir", "Banka hesap bakiyelerini Banka Gelir / Gider Bordrosu olarak aktarır.");
            EkleAdim("11. Banka Hareketleri", "Devir tarihinden itibaren Banka Gelir/Gider, Nakit Yatırma/Çekme ve Banka Virman hareketlerini aktarır.");
            EkleAdim("12. Çek Devir", "Portföydeki müşteri çeklerini (STATUS=1) Evrak Devir Giriş Bordrosu ('Portföyde') olarak aktarır.");
            EkleAdim("13. Senet Devir", "Portföydeki müşteri senetlerini (STATUS=8) Evrak Devir Giriş Bordrosu ('Portföyde') olarak aktarır.");
            EkleAdim("14. Visa Devir", "Tahsil edilmemiş POS / kredi kartı sliplerini (IZAHAT=4, STATUS=27) Evrak Devir Giriş Bordrosu ('Tahsil Edilecek') olarak aktarır.");
            EkleAdim("15. Kalan Siparişler", "Açık (AK=0) alınan ve verilen siparişlerin (e-ticaret siparişleri dahil) yalnızca sevk edilmemiş kalan miktarlarını Forza Alınan / Verilen Sipariş olarak aktarır.");
            EkleAdim("16. Kasa Hareketleri", "Devir tarihinden itibaren TBLKASA gelir/gider hareketlerini Kasa Tahsil / Ödeme bordrosu olarak aktarır.");
            EkleAdim("17. Proforma Fatura", "Vega Proforma Faturalarını (TBLPROFATBASLIK) Forza Sipariş Proforma (ProSip) olarak aktarır.");

            EkleAltBaslik("Adım 4 — Onay ve Canlı Takip");
            EkleAdim("•", "'🚀 Web Servis ile Aktar' butonuna bastığınızda açılan onay penceresinden özet bilgileri kontrol edip 'Evet' diyerek işlemi başlatın.");
            EkleAdim("•", "Alt bölümdeki 'Canlı İşlem Logu' ekranından her adımı takip edebilir, bitimde '📁 Log Klasörünü Aç' veya '📊 Excel'e Aktar' butonlarıyla rapor alabilirsiniz.");
            EkleBosluk();
        }

        private void YazBolumSqlVePos()
        {
            EkleAnaBaslik("4. YEREL SQL AKTARIMI, VEPOS VE ŞEFİM POS ENTEGRASYONU", Color.FromArgb(30, 64, 175));

            EkleAltBaslik("🗄️ Doğrudan SQL Insert ile Yerel Aktarım");
            EkleAdim("1", "Sol menüden 'SQL Bağlantısı' ekranına girip SQL Server bağlantısını kaydedin.");
            EkleAdim("2", "'Veri Aktarımı' ekranında '🗄️ Doğrudan SQL Insert' yöntemini seçin.");
            EkleAdim("3", "Hem 'Arctos/A5 Db + Vega Dönem' hem de 'Forza Db + Forza Firma' seçimlerini yapın.");
            EkleAdim("4", "Sağdaki 21 modülden aktarmak istediklerinizi seçip '🚀 SQL ile Aktar' butonuna basın.");
            EkleAdim("5", "Aktarım bittiğinde Forza Redis önbelleği otomatik temizlenir. İhtiyaç halinde sol menüdeki veya üst bardaki '⚡ Redis Temizle' butonunu kullanabilirsiniz.");

            EkleAltBaslik("🔗 Forza ↔ Vepos (Market / Mağaza POS) Stok ve Cari Eşleştirme");
            EkleAdim("•", "Sol menüdeki 'Forza & Vepos Eşleme' sekmesinden Forza veritabanı ile Vepos veritabanını seçin.");
            EkleAdim("•", "Hem Stoklar (Products ↔ TBLSPOSSTOKLAR) hem de Cariler (Customers ↔ TBLSPOSCARILER) için kod bazlı karşılaştırma yapabilir ve tek tıkla güvenli ID Swap işlemini çalıştırabilirsiniz.");

            EkleAltBaslik("🍽️ Vega Şefim Restoran POS Aktarımı");
            EkleAdim("•", "Sol menüdeki 'Şefim POS Aktarımı' sekmesinden kaynak Şefim DB ve hedef Forza DB seçerek Şubeleri, Menü Ürünlerini, Porsiyon/Varyant Seçeneklerini (Choices) ve Ekstra Malzemeleri (Options) Forza'ya aktarabilirsiniz.");

            EkleAltBaslik("📊 Mutabakat & Kontrol Raporu");
            EkleAdim("•", "Aktarım tamamlandıktan sonra sol menüdeki 'Mutabakat & Kontrol' ekranından Vega ile Forza bakiyelerini karşılaştırabilir, fark olan kayıtları inceleyip Excel'e aktarabilirsiniz.");

            EkleAltBaslik("🤖 Çoklu Firma Otomatik Aktarım Servisi (Ayrı Sekme)");
            EkleAdim("1", "Sol menüden '🤖 Otomatik Servis' sekmesine girin.");
            EkleAdim("2", "İsterseniz '📥 Ana Ekrandan Doldur' diyerek veya doğrudan Kaynak Vega DB, Dönem, Hedef Forza Firma, Yöntem (API/SQL), Periyot (dk), Başlangıç Tarihi (>=) ve Modülleri seçip '💾 Görevi Ekle / Kaydet' ile birden fazla firma görevi tanımlayın.");
            EkleAdim("3", "Üst bardan '▶ Servisi Başlat' butonuna basın; her firma kendi belirlenen dakika periyodunda ve başlangıç tarihinden sonraki kayıtları sessizce aktarır.");
            EkleAdim("4", "Windows açılışında otomatik başlama (--servis) ve küçültülünce sağ alt sistem tepsisinde çalışma seçenekleriyle 7/24 arka planda çalışabilir.");
            EkleBosluk();
        }

        private void YazBolumSss()
        {
            EkleAnaBaslik("5. SAHA İPUÇLARI VE SIK SORULAN SORULAR (SSS)", Color.FromArgb(180, 83, 9));

            EkleSoruCevap(
                "Soru 1: Aktarımı yanlışlıkla iki kez çalıştırırsam kayıtlar çiftlenir mi?",
                "Hayır. API aktarımında mevcut Stok, Cari, Banka, Depo, Şube/Kasa ve Kullanıcı kartları güncellenir veya atlanır. Devir fişleri, bordrolar (SDGF..., CDGF..., BDGF..., CEKD..., SEND..., VISD...) ve Kalan Siparişler mükerrer kontrolünden geçer; daha önce aktarılmışsa 'zaten mevcut, atlandı' bilgisi verir ve çift kayıt açmaz.");

            EkleSoruCevap(
                "Soru 2: Devir veya Kalan Sipariş aktarırken ilgili Depo ya da Banka henüz Forza'da açılmamışsa hata verir mi?",
                "Vermez. Stok Devir ve Kalan Siparişler sırasında eksik depo varsa, Çek / Visa / Banka Devir sırasında seçili Forza firmasına ait banka hesabı yoksa program ilgili Depo veya Banka kartını seçili Forza firması altında otomatik oluşturur ve kaydı kesintisiz işler. (Not: Öncesinde 'Stoklar Genel' ve 'Cariler Genel' modüllerinin aktarılmış olması gerekir.)");

            EkleSoruCevap(
                "Soru 3: Vega'da müşterinin çek veya senedinde Takip No, Belge No ya da Keşide Yeri boş bırakılmışsa ne olur?",
                "Forza Web API bu alanları zorunlu tutar. Program boş bırakılan Takip No / Belge No alanlarını otomatik tamamlar, boş Keşide Yeri / Şehir alanına ise 'MERKEZ' atayarak validasyon hatası oluşmasını engeller.");

            EkleSoruCevap(
                "Soru 4: Forza Web arayüzünde stok listesinde görünen eski bir stoğun içine girince kart boş açılıyorsa ne yapmalıyım?",
                "Stok daha önce farklı bir firmaya 'Firma Bazlı' olarak bağlandığı için diğer firmalarda içeriği kısıtlı görünüyordur. 'Firma Bazlı' kutucuğunun işaretini kaldırıp 'Stoklar Genel' modülünü bir kez çalıştırdığınızda eski firma kısıtları otomatik temizlenir ve tüm kartlar dolu açılır.");

            EkleSoruCevap(
                "Soru 5: Kalan Siparişler aktarımında kısmi sevk edilmiş siparişlerin tamamı mı yoksa kalanı mı aktarılır?",
                "Yalnızca sevk edilmemiş kalan miktarı (KALAN_MIKTAR > 0) olan açık (AK=0, IPTAL=0) sipariş kalemleri aktarılır; satır tutarı, iskonto ve KDV rakamları kalan miktara göre orantılı hesaplanır.");
        }

        private void EkleAnaBaslik(string metin, Color renk)
        {
            rtbKilavuz.SelectionStart = rtbKilavuz.TextLength;
            rtbKilavuz.SelectionLength = 0;
            rtbKilavuz.SelectionIndent = 14;
            rtbKilavuz.SelectionRightIndent = 14;
            rtbKilavuz.SelectionFont = new Font("Segoe UI", 11.25F, FontStyle.Bold);
            rtbKilavuz.SelectionColor = renk;
            rtbKilavuz.AppendText(metin + "\n");

            rtbKilavuz.SelectionStart = rtbKilavuz.TextLength;
            rtbKilavuz.SelectionFont = new Font("Segoe UI", 7.5F, FontStyle.Regular);
            rtbKilavuz.SelectionColor = Color.FromArgb(203, 213, 225);
            rtbKilavuz.AppendText(new string('─', 88) + "\n");
        }

        private void EkleAltBaslik(string metin)
        {
            rtbKilavuz.SelectionStart = rtbKilavuz.TextLength;
            rtbKilavuz.SelectionLength = 0;
            rtbKilavuz.SelectionIndent = 14;
            rtbKilavuz.SelectionRightIndent = 14;
            rtbKilavuz.SelectionFont = new Font("Segoe UI Semibold", 9.75F, FontStyle.Bold);
            rtbKilavuz.SelectionColor = Color.FromArgb(15, 23, 42);
            rtbKilavuz.AppendText("\n" + metin + "\n");
        }

        private void EkleParagraf(string metin)
        {
            rtbKilavuz.SelectionStart = rtbKilavuz.TextLength;
            rtbKilavuz.SelectionLength = 0;
            rtbKilavuz.SelectionIndent = 18;
            rtbKilavuz.SelectionRightIndent = 18;
            rtbKilavuz.SelectionFont = new Font("Segoe UI", 9F, FontStyle.Regular);
            rtbKilavuz.SelectionColor = Color.FromArgb(51, 65, 85);
            rtbKilavuz.AppendText(metin + "\n");
        }

        private void EkleMadde(string baslik, string aciklama)
        {
            rtbKilavuz.SelectionStart = rtbKilavuz.TextLength;
            rtbKilavuz.SelectionLength = 0;
            rtbKilavuz.SelectionIndent = 20;
            rtbKilavuz.SelectionRightIndent = 18;
            rtbKilavuz.SelectionFont = new Font("Segoe UI Semibold", 9.25F, FontStyle.Bold);
            rtbKilavuz.SelectionColor = Color.FromArgb(30, 41, 59);
            rtbKilavuz.AppendText("• " + baslik + "\n");

            rtbKilavuz.SelectionStart = rtbKilavuz.TextLength;
            rtbKilavuz.SelectionIndent = 32;
            rtbKilavuz.SelectionFont = new Font("Segoe UI", 9F, FontStyle.Regular);
            rtbKilavuz.SelectionColor = Color.FromArgb(51, 65, 85);
            rtbKilavuz.AppendText(aciklama + "\n");
        }

        private void EkleAdim(string etiket, string aciklama)
        {
            rtbKilavuz.SelectionStart = rtbKilavuz.TextLength;
            rtbKilavuz.SelectionLength = 0;
            rtbKilavuz.SelectionIndent = 24;
            rtbKilavuz.SelectionRightIndent = 18;
            rtbKilavuz.SelectionFont = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
            rtbKilavuz.SelectionColor = Color.FromArgb(79, 70, 229);
            rtbKilavuz.AppendText(etiket + (etiket == "•" ? " " : ": "));

            rtbKilavuz.SelectionStart = rtbKilavuz.TextLength;
            rtbKilavuz.SelectionFont = new Font("Segoe UI", 9F, FontStyle.Regular);
            rtbKilavuz.SelectionColor = Color.FromArgb(51, 65, 85);
            rtbKilavuz.AppendText(aciklama + "\n");
        }

        private void EkleSoruCevap(string soru, string cevap)
        {
            rtbKilavuz.SelectionStart = rtbKilavuz.TextLength;
            rtbKilavuz.SelectionLength = 0;
            rtbKilavuz.SelectionIndent = 18;
            rtbKilavuz.SelectionRightIndent = 18;
            rtbKilavuz.SelectionFont = new Font("Segoe UI Semibold", 9.25F, FontStyle.Bold);
            rtbKilavuz.SelectionColor = Color.FromArgb(180, 83, 9);
            rtbKilavuz.AppendText("❓ " + soru + "\n");

            rtbKilavuz.SelectionStart = rtbKilavuz.TextLength;
            rtbKilavuz.SelectionIndent = 34;
            rtbKilavuz.SelectionFont = new Font("Segoe UI", 9F, FontStyle.Regular);
            rtbKilavuz.SelectionColor = Color.FromArgb(30, 41, 59);
            rtbKilavuz.AppendText("✔ " + cevap + "\n\n");
        }

        private void EkleBosluk()
        {
            rtbKilavuz.AppendText("\n");
        }

        private void btnAra_Click(object sender, EventArgs e)
        {
            string aranan = (txtArama.Text ?? "").Trim();
            if (aranan.Length == 0) return;

            int konum = rtbKilavuz.Find(aranan, _sonAramaKonumu, RichTextBoxFinds.None);
            if (konum < 0 && _sonAramaKonumu > 0)
            {
                konum = rtbKilavuz.Find(aranan, 0, RichTextBoxFinds.None);
            }

            if (konum >= 0)
            {
                rtbKilavuz.Focus();
                rtbKilavuz.Select(konum, aranan.Length);
                rtbKilavuz.ScrollToCaret();
                _sonAramaKonumu = konum + aranan.Length;
            }
            else
            {
                if (_aktifBolum != "TUMU")
                {
                    BolumGoster("TUMU", btnBolumTumu);
                    konum = rtbKilavuz.Find(aranan, 0, RichTextBoxFinds.None);
                    if (konum >= 0)
                    {
                        rtbKilavuz.Focus();
                        rtbKilavuz.Select(konum, aranan.Length);
                        rtbKilavuz.ScrollToCaret();
                        _sonAramaKonumu = konum + aranan.Length;
                        return;
                    }
                }
                MessageBox.Show("'" + aranan + "' ifadesi kılavuz içinde bulunamadı.", "Kılavuzda Ara", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void btnKopyala_Click(object sender, EventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(rtbKilavuz.Text))
                {
                    Clipboard.SetText(rtbKilavuz.Text);
                    MessageBox.Show("Kullanım kılavuzu metni panoya kopyalandı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kopyalama hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDisaAktar_Click(object sender, EventArgs e)
        {
            try
            {
                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Title = "Bayi Kullanım Kılavuzunu Kaydet";
                    sfd.Filter = "Metin Dosyası (*.txt)|*.txt|Zengin Metin Belgesi (*.rtf)|*.rtf";
                    sfd.FileName = "Forza_Aktarim_Bayi_Kullanim_Kilavuzu_v2.8.0.txt";
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        if (sfd.FileName.EndsWith(".rtf", StringComparison.OrdinalIgnoreCase))
                            rtbKilavuz.SaveFile(sfd.FileName, RichTextBoxStreamType.RichText);
                        else
                            File.WriteAllText(sfd.FileName, rtbKilavuz.Text, Encoding.UTF8);

                        MessageBox.Show("Kullanım kılavuzu başarıyla kaydedildi:\n" + sfd.FileName, "Kaydedildi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Dosya kaydedilirken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
