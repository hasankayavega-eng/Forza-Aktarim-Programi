using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ForzaServis
{
    public partial class SqlAyarForm : Form
    {
        public class UdlAyar
        {
            public string Sunucu { get; set; }
            public string Veritabani { get; set; }
            public string KullaniciAdi { get; set; }
            public string Sifre { get; set; }
            public bool WindowsDogrulama { get; set; }

            public UdlAyar()
            {
                Sunucu = ".";
                Veritabani = "";
                KullaniciAdi = "sa";
                Sifre = "";
                WindowsDogrulama = false;
            }
        }

        public static string AktifUdlVeritabani()
        {
            try
            {
                string yol = UdlDosyaYolu;
                if (string.IsNullOrEmpty(yol) || !File.Exists(yol)) return "";
                string icerik = File.ReadAllText(yol);
                foreach (string parca in icerik.Split(';'))
                {
                    int eq = parca.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = parca.Substring(0, eq).Trim();
                    if (string.Equals(k, "Initial Catalog", StringComparison.OrdinalIgnoreCase) || string.Equals(k, "Database", StringComparison.OrdinalIgnoreCase))
                        return parca.Substring(eq + 1).Trim();
                }
            }
            catch { }
            return "";
        }

        public static string UdlDosyaYolu
        {
            get
            {
                string[] udlAdlari = new[] { "ForzaVega.udl", "ForzaSqlConnect.udl", "Program.udl" };

                try
                {
                    string asmDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
                    if (!string.IsNullOrEmpty(asmDir))
                    {
                        foreach (var ad in udlAdlari)
                        {
                            string p = Path.Combine(asmDir, ad);
                            if (File.Exists(p)) return p;
                        }
                    }
                }
                catch { }

                foreach (var ad in udlAdlari)
                {
                    string p1 = Path.Combine(Application.StartupPath, ad);
                    if (File.Exists(p1)) return p1;
                }

                foreach (var ad in udlAdlari)
                {
                    string p2 = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ad);
                    if (File.Exists(p2)) return p2;
                }

                return Path.Combine(Application.StartupPath, "ForzaVega.udl");
            }
        }

        public SqlAyarForm()
        {
            InitializeComponent();
            try
            {
                Button btnUdlOku = new Button();
                btnUdlOku.Text = "UDL Oku";
                btnUdlOku.Size = new Size(88, btnTest.Height);
                btnUdlOku.Location = new Point(btnTest.Right + 8, btnTest.Top);
                btnUdlOku.BackColor = Color.FromArgb(241, 245, 249);
                btnUdlOku.FlatStyle = FlatStyle.Flat;
                btnUdlOku.FlatAppearance.BorderColor = Color.FromArgb(148, 163, 184);
                btnUdlOku.Cursor = Cursors.Hand;
                btnUdlOku.Click += btnUdlOku_Click;
                this.Controls.Add(btnUdlOku);
            }
            catch { }
        }

        private void btnUdlOku_Click(object sender, EventArgs e)
        {
            string varsayilanYol = @"C:\Program Files\Common Files\System\Ole DB\Data Links\vegacon.udl";
            string varsayilanYol86 = @"C:\Program Files (x86)\Common Files\System\Ole DB\Data Links\vegacon.udl";
            string secilenDosya = null;

            if (File.Exists(varsayilanYol))
                secilenDosya = varsayilanYol;
            else if (File.Exists(varsayilanYol86))
                secilenDosya = varsayilanYol86;
            else
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Title = "UDL Dosyası Seç (vegacon.udl)";
                    ofd.Filter = "UDL Dosyaları (*.udl)|*.udl|Tüm Dosyalar (*.*)|*.*";
                    ofd.FileName = "vegacon.udl";
                    if (Directory.Exists(@"C:\Program Files\Common Files\System\Ole DB\Data Links"))
                        ofd.InitialDirectory = @"C:\Program Files\Common Files\System\Ole DB\Data Links";
                    else if (Directory.Exists(@"C:\ARCTOS"))
                        ofd.InitialDirectory = @"C:\ARCTOS";

                    if (ofd.ShowDialog(this) != DialogResult.OK) return;
                    secilenDosya = ofd.FileName;
                }
            }

            try
            {
                string icerik = File.ReadAllText(secilenDosya);
                    string sunucu = "", db = "", kul = "sa", sifre = "";
                    bool winAuth = false;

                    foreach (string satir in icerik.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (satir.IndexOf("Data Source", StringComparison.OrdinalIgnoreCase) < 0 &&
                            satir.IndexOf("Server", StringComparison.OrdinalIgnoreCase) < 0 &&
                            satir.IndexOf("Provider=", StringComparison.OrdinalIgnoreCase) < 0)
                            continue;

                        foreach (string parca in satir.Split(';'))
                        {
                            int eq = parca.IndexOf('=');
                            if (eq <= 0) continue;
                            string k = parca.Substring(0, eq).Trim();
                            string v = parca.Substring(eq + 1).Trim().Trim('"');

                            if (string.Equals(k, "Data Source", StringComparison.OrdinalIgnoreCase) || string.Equals(k, "Server", StringComparison.OrdinalIgnoreCase))
                                sunucu = v;
                            else if (string.Equals(k, "Initial Catalog", StringComparison.OrdinalIgnoreCase) || string.Equals(k, "Database", StringComparison.OrdinalIgnoreCase))
                                db = v;
                            else if (string.Equals(k, "User ID", StringComparison.OrdinalIgnoreCase) || string.Equals(k, "UID", StringComparison.OrdinalIgnoreCase))
                                kul = v;
                            else if (string.Equals(k, "Password", StringComparison.OrdinalIgnoreCase) || string.Equals(k, "PWD", StringComparison.OrdinalIgnoreCase))
                                sifre = v;
                            else if (string.Equals(k, "Integrated Security", StringComparison.OrdinalIgnoreCase) &&
                                     (v.Equals("SSPI", StringComparison.OrdinalIgnoreCase) || v.Equals("True", StringComparison.OrdinalIgnoreCase)))
                                winAuth = true;
                        }
                    }

                    if (!string.IsNullOrEmpty(sunucu)) txtSunucu.Text = sunucu;
                    cmbDogrulama.SelectedIndex = winAuth ? 1 : 0;
                    ArayuzGuncelle();
                    if (!winAuth)
                    {
                        txtKullanici.Text = kul;
                        txtSifre.Text = sifre;
                    }
                    if (!string.IsNullOrEmpty(db))
                    {
                        if (!cmbVeritabani.Items.Contains(db)) cmbVeritabani.Items.Add(db);
                        cmbVeritabani.Text = db;
                    }

                    lblDurum.Text = "✓ " + Path.GetFileName(secilenDosya) + " okundu. 'Kaydet ve Bağlan' ile uygulayabilirsiniz.";
                    lblDurum.ForeColor = Color.DarkGreen;
                }
                catch (Exception ex)
                {
                    lblDurum.Text = "✗ UDL okunamadı: " + ex.Message;
                    lblDurum.ForeColor = Color.Red;
                }
        }

        private void SqlAyarForm_Load(object sender, EventArgs e)
        {
            cmbDogrulama.SelectedIndex = 0; // Default: SQL Server Authentication

            // Mevcut UDL dosyası varsa değerleri yükle
            UdlAyar ayar = UdlOku();
            if (ayar != null)
            {
                txtSunucu.Text = string.IsNullOrEmpty(ayar.Sunucu) ? "." : ayar.Sunucu;
                txtKullanici.Text = string.IsNullOrEmpty(ayar.KullaniciAdi) ? "sa" : ayar.KullaniciAdi;
                txtSifre.Text = ayar.Sifre ?? "";
                if (!string.IsNullOrEmpty(ayar.Veritabani))
                {
                    cmbVeritabani.Text = ayar.Veritabani;
                }
                cmbDogrulama.SelectedIndex = ayar.WindowsDogrulama ? 1 : 0;
            }

            ArayuzGuncelle();

            // Forza veritabanlarını otomatik listelemeyi dene
            try
            {
                string sunucu = txtSunucu.Text.Trim();
                bool windowsDogrulama = cmbDogrulama.SelectedIndex == 1;
                string kullanici = txtKullanici.Text.Trim();
                string sifre = txtSifre.Text;
                VeritabanlariniDoldur(sunucu, kullanici, sifre, windowsDogrulama);
            }
            catch { }

            if (File.Exists(UdlDosyaYolu))
            {
                lblDurum.Text = "Mevcut ForzaSqlConnect.udl ayarları yüklendi. Sadece TBLFIRMA tablosu olan Vega DB'ler listelenir.";
                lblDurum.ForeColor = Color.DarkBlue;
            }
            else
            {
                lblDurum.Text = "ForzaSqlConnect.udl bulunamadı. Lütfen SQL Server bilgilerinizi giriniz.";
                lblDurum.ForeColor = Color.DarkOrange;
            }
        }

        private void cmbDogrulama_SelectedIndexChanged(object sender, EventArgs e)
        {
            ArayuzGuncelle();
        }

        private void ArayuzGuncelle()
        {
            bool sqlAuth = cmbDogrulama.SelectedIndex == 0;
            txtKullanici.Enabled = sqlAuth;
            txtSifre.Enabled = sqlAuth;
        }

        private void btnTest_Click(object sender, EventArgs e)
        {
            lblDurum.Text = "Bağlantı test ediliyor, lütfen bekleyiniz...";
            lblDurum.ForeColor = Color.DarkBlue;
            lblDurum.Refresh();

            string sunucu = txtSunucu.Text.Trim();
            string veritabani = cmbVeritabani.Text.Trim();
            bool windowsDogrulama = cmbDogrulama.SelectedIndex == 1;
            string kullanici = txtKullanici.Text.Trim();
            string sifre = txtSifre.Text;

            string hataMesaji;
            bool basarili = BaglantiTestEt(sunucu, veritabani, kullanici, sifre, windowsDogrulama, out hataMesaji);

            if (basarili)
            {
                lblDurum.Text = "✓ SQL Server bağlantısı BAŞARILI.";
                lblDurum.ForeColor = Color.DarkGreen;
                MessageBox.Show("SQL Server bağlantısı başarıyla sağlandı!", "Bağlantı Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Veritabanı listesini otomatik çekmeyi dene
                VeritabanlariniDoldur(sunucu, kullanici, sifre, windowsDogrulama);
            }
            else
            {
                lblDurum.Text = "✗ Bağlantı başarısız: " + hataMesaji;
                lblDurum.ForeColor = Color.Red;
                MessageBox.Show("Bağlantı başarısız:\n" + hataMesaji, "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDbYenile_Click(object sender, EventArgs e)
        {
            string sunucu = txtSunucu.Text.Trim();
            bool windowsDogrulama = cmbDogrulama.SelectedIndex == 1;
            string kullanici = txtKullanici.Text.Trim();
            string sifre = txtSifre.Text;

            VeritabanlariniDoldur(sunucu, kullanici, sifre, windowsDogrulama);
        }

        private void VeritabanlariniDoldur(string sunucu, string kullanici, string sifre, bool windowsDogrulama)
        {
            string mevcutSecim = cmbVeritabani.Text;
            string hata;
            List<string> dbs = VeritabanlariniGetir(sunucu, kullanici, sifre, windowsDogrulama, out hata);

            if (dbs != null && dbs.Count > 0)
            {
                cmbVeritabani.Items.Clear();
                foreach (string db in dbs)
                {
                    cmbVeritabani.Items.Add(db);
                }

                if (!string.IsNullOrEmpty(mevcutSecim) && cmbVeritabani.Items.Contains(mevcutSecim))
                {
                    cmbVeritabani.SelectedItem = mevcutSecim;
                }
                else if (cmbVeritabani.Items.Count > 0)
                {
                    cmbVeritabani.SelectedIndex = 0;
                }

                lblDurum.Text = string.Format("✓ {0} adet Vega veritabanı başarıyla listelendi.", dbs.Count);
                lblDurum.ForeColor = Color.DarkGreen;
            }
            else
            {
                lblDurum.Text = string.IsNullOrEmpty(hata) ? "TBLFIRMA tablosu olan veritabanı bulunamadı." : ("Veritabanı listeleme hatası: " + hata);
                lblDurum.ForeColor = Color.Red;
            }
        }

        private void btnKaydet_Click(object sender, EventArgs e)
        {
            string sunucu = txtSunucu.Text.Trim();
            string veritabani = cmbVeritabani.Text.Trim();
            bool windowsDogrulama = cmbDogrulama.SelectedIndex == 1;
            string kullanici = txtKullanici.Text.Trim();
            string sifre = txtSifre.Text;

            if (string.IsNullOrWhiteSpace(sunucu))
            {
                MessageBox.Show("Lütfen sunucu adını giriniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSunucu.Focus();
                return;
            }

            if (!windowsDogrulama && string.IsNullOrWhiteSpace(kullanici))
            {
                MessageBox.Show("Lütfen kullanıcı adını giriniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtKullanici.Focus();
                return;
            }

            // Bağlantıyı test et
            lblDurum.Text = "Kaydetmeden önce bağlantı test ediliyor...";
            lblDurum.ForeColor = Color.DarkBlue;
            lblDurum.Refresh();

            string hataMesaji;
            bool testSonuc = BaglantiTestEt(sunucu, veritabani, kullanici, sifre, windowsDogrulama, out hataMesaji);
            if (!testSonuc)
            {
                DialogResult dr = MessageBox.Show(
                    "SQL bağlantısı kurulamadı:\n" + hataMesaji + "\n\nYine de bu ayarları kaydetmek istiyor musunuz?",
                    "Bağlantı Uyarısı",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (dr != DialogResult.Yes)
                {
                    lblDurum.Text = "Bağlantı kurulamadığı için kayıt iptal edildi.";
                    lblDurum.ForeColor = Color.Red;
                    return;
                }
            }

            try
            {
                UdlKaydet(sunucu, veritabani, kullanici, sifre, windowsDogrulama);
                lblDurum.Text = "✓ Ayarlar başarıyla ForzaVega.udl ve bağlantı dosyalarına kaydedildi.";
                lblDurum.ForeColor = Color.DarkGreen;

                MessageBox.Show("SQL bağlantı ayarları başarıyla kaydedildi (ForzaVega.udl güncellendi).", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("UDL dosyası kaydedilirken hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnIptal_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        #region Statik Yardımcı Metotlar

        public static void UdlDosyalariniSenkronizeEt()
        {
            try
            {
                string[] dirList = new[]
                {
                    Application.StartupPath,
                    AppDomain.CurrentDomain.BaseDirectory,
                    Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location)
                };

                foreach (string dir in dirList)
                {
                    if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) continue;

                    string vegaUdl = Path.Combine(dir, "ForzaVega.udl");
                    string sqlConnectUdl = Path.Combine(dir, "ForzaSqlConnect.udl");
                    string progUdl = Path.Combine(dir, "Program.udl");

                    string kaynak = null;
                    if (File.Exists(vegaUdl)) kaynak = vegaUdl;
                    else if (File.Exists(sqlConnectUdl)) kaynak = sqlConnectUdl;
                    else if (File.Exists(progUdl)) kaynak = progUdl;

                    if (kaynak != null)
                    {
                        string icerik = File.ReadAllText(kaynak, Encoding.Unicode);
                        if (!File.Exists(vegaUdl)) File.WriteAllText(vegaUdl, icerik, Encoding.Unicode);
                        if (!File.Exists(sqlConnectUdl)) File.WriteAllText(sqlConnectUdl, icerik, Encoding.Unicode);
                        if (!File.Exists(progUdl)) File.WriteAllText(progUdl, icerik, Encoding.Unicode);
                    }
                }
            }
            catch { }
        }

        public static bool BaglantiGecerliMi()
        {
            UdlDosyalariniSenkronizeEt();

            if (!File.Exists(UdlDosyaYolu))
                return false;

            UdlAyar ayar = UdlOku();
            if (ayar == null || string.IsNullOrWhiteSpace(ayar.Sunucu))
                return false;

            string hata;
            bool gecerli = BaglantiTestEt(ayar.Sunucu, ayar.Veritabani, ayar.KullaniciAdi, ayar.Sifre, ayar.WindowsDogrulama, out hata);
            if (!gecerli && !ayar.WindowsDogrulama)
            {
                // Sunucu erişilemezse (ağ/timeout hatası) şifre varyasyonlarını deneyip açılışı dondurma
                bool sifreHatasi = !string.IsNullOrEmpty(hata) &&
                    (hata.IndexOf("Login failed", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     hata.IndexOf("oturum", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     hata.IndexOf("18456", StringComparison.OrdinalIgnoreCase) >= 0);
                if (!sifreHatasi)
                    return false;

                // Fallback 1: Şifre büyük/küçük harf varyasyonları (örn. Vega1234 <-> vega1234)
                if (!string.IsNullOrEmpty(ayar.Sifre))
                {
                    string lowerSifre = ayar.Sifre.ToLowerInvariant();
                    if (lowerSifre != ayar.Sifre && BaglantiTestEt(ayar.Sunucu, ayar.Veritabani, ayar.KullaniciAdi, lowerSifre, false, out hata))
                    {
                        ayar.Sifre = lowerSifre;
                        try { UdlKaydet(ayar.Sunucu, ayar.Veritabani, ayar.KullaniciAdi, lowerSifre, false); } catch { }
                        return true;
                    }

                    string upperSifre = ayar.Sifre.ToUpperInvariant();
                    if (upperSifre != ayar.Sifre && BaglantiTestEt(ayar.Sunucu, ayar.Veritabani, ayar.KullaniciAdi, upperSifre, false, out hata))
                    {
                        ayar.Sifre = upperSifre;
                        try { UdlKaydet(ayar.Sunucu, ayar.Veritabani, ayar.KullaniciAdi, upperSifre, false); } catch { }
                        return true;
                    }
                }

                // Fallback 2: Windows Authentication dene
                if (BaglantiTestEt(ayar.Sunucu, ayar.Veritabani, "", "", true, out hata))
                {
                    ayar.WindowsDogrulama = true;
                    try { UdlKaydet(ayar.Sunucu, ayar.Veritabani, "", "", true); } catch { }
                    return true;
                }
            }
            return gecerli;
        }

        public static UdlAyar UdlOku()
        {
            UdlDosyalariniSenkronizeEt();

            UdlAyar ayar = new UdlAyar();
            string dosyaYolu = UdlDosyaYolu;
            if (!File.Exists(dosyaYolu))
                return ayar;

            try
            {
                string[] satirlar = File.ReadAllLines(dosyaYolu);
                foreach (string satir in satirlar)
                {
                    if (satir.Contains("Provider"))
                    {
                        string temizSatir = satir.Replace("Provider=SQLOLEDB.1;", "");
                        SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(temizSatir);
                        ayar.Sunucu = builder.DataSource;
                        ayar.Veritabani = builder.InitialCatalog;
                        ayar.WindowsDogrulama = builder.IntegratedSecurity;
                        ayar.KullaniciAdi = builder.UserID;
                        ayar.Sifre = builder.Password;
                        return ayar;
                    }
                }
            }
            catch { }

            return ayar;
        }

        public static void UdlKaydet(string sunucu, string veritabani, string kullanici, string sifre, bool windowsDogrulama)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[oledb]");
            sb.AppendLine("; Everything after this line is an OLE DB initstring");
            sb.Append("Provider=SQLOLEDB.1;");
            if (windowsDogrulama)
            {
                sb.Append("Integrated Security=SSPI;");
            }
            else
            {
                sb.Append("Password=" + sifre + ";");
                sb.Append("Persist Security Info=True;");
                sb.Append("User ID=" + kullanici + ";");
            }
            if (!string.IsNullOrEmpty(veritabani))
            {
                sb.Append("Initial Catalog=" + veritabani + ";");
            }
            sb.Append("Data Source=" + sunucu);
            sb.AppendLine();

            string udlIcerik = sb.ToString();

            string dir = Path.GetDirectoryName(UdlDosyaYolu);
            if (string.IsNullOrEmpty(dir)) dir = Application.StartupPath;

            // ForzaVega.udl yaz (ForzaVegaSql.dll için zorunlu)
            string vegaUdl = Path.Combine(dir, "ForzaVega.udl");
            File.WriteAllText(vegaUdl, udlIcerik, Encoding.Unicode);

            // ForzaSqlConnect.udl yaz
            string sqlConnectUdl = Path.Combine(dir, "ForzaSqlConnect.udl");
            File.WriteAllText(sqlConnectUdl, udlIcerik, Encoding.Unicode);

            // Program.udl yaz
            string progUdl = Path.Combine(dir, "Program.udl");
            File.WriteAllText(progUdl, udlIcerik, Encoding.Unicode);
        }

        public static bool BaglantiTestEt(string sunucu, string veritabani, string kullanici, string sifre, bool windowsDogrulama, out string hataMesaji)
        {
            hataMesaji = string.Empty;
            try
            {
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder();
                builder.DataSource = sunucu;
                if (!string.IsNullOrWhiteSpace(veritabani))
                {
                    builder.InitialCatalog = veritabani;
                }
                builder.IntegratedSecurity = windowsDogrulama;
                if (!windowsDogrulama)
                {
                    builder.UserID = kullanici;
                    builder.Password = sifre;
                }
                builder.ConnectTimeout = 4;

                using (SqlConnection conn = new SqlConnection(builder.ConnectionString))
                {
                    conn.Open();
                }
                return true;
            }
            catch (Exception ex)
            {
                hataMesaji = ex.Message;
                return false;
            }
        }

        public static List<string> VeritabanlariniGetir(string sunucu, string kullanici, string sifre, bool windowsDogrulama, out string hataMesaji)
        {
            List<string> dbs = new List<string>();
            hataMesaji = string.Empty;
            try
            {
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder();
                builder.DataSource = sunucu;
                builder.InitialCatalog = "master";
                builder.IntegratedSecurity = windowsDogrulama;
                if (!windowsDogrulama)
                {
                    builder.UserID = kullanici;
                    builder.Password = sifre;
                }
                builder.ConnectTimeout = 4;

                using (SqlConnection conn = new SqlConnection(builder.ConnectionString))
                {
                    conn.Open();

                    // Sadece TBLFIRMA tablosu içeren Vega veritabanlarını güvenli şekilde listele
                    string queryVegaSafe = @"SET NOCOUNT ON;
DECLARE @dbs TABLE (name NVARCHAR(128));
DECLARE @dbName NVARCHAR(128);

DECLARE db_cursor CURSOR LOCAL FAST_FORWARD FOR
SELECT name FROM sys.databases WHERE state_desc = 'ONLINE' AND name NOT IN ('master','tempdb','model','msdb');

OPEN db_cursor;
FETCH NEXT FROM db_cursor INTO @dbName;

WHILE @@FETCH_STATUS = 0
BEGIN
    BEGIN TRY
        IF OBJECT_ID(QUOTENAME(@dbName) + '.[dbo].[TBLFIRMA]', 'U') IS NOT NULL
        BEGIN
            INSERT INTO @dbs VALUES (@dbName);
        END
    END TRY
    BEGIN CATCH
    END CATCH
    FETCH NEXT FROM db_cursor INTO @dbName;
END

CLOSE db_cursor;
DEALLOCATE db_cursor;

SELECT name FROM @dbs ORDER BY name;";

                    using (SqlCommand cmd = new SqlCommand(queryVegaSafe, conn))
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            dbs.Add(reader.GetString(0));
                        }
                    }

                    // Eğer TBLFIRMA içeren veritabanı bulunamazsa diğer sistem dışı veritabanlarını güvenle getir
                    if (dbs.Count == 0)
                    {
                        string queryAll = "SELECT name FROM sys.databases WHERE state_desc = 'ONLINE' AND name NOT IN ('master','tempdb','model','msdb') ORDER BY name";
                        using (SqlCommand cmd = new SqlCommand(queryAll, conn))
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                dbs.Add(reader.GetString(0));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                hataMesaji = ex.Message;
            }
            return dbs;
        }

        #endregion
    }
}
