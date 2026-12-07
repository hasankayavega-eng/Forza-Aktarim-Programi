using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ForzaSetup
{
    public partial class SetupForm : Form
    {
        public SetupForm()
        {
            InitializeComponent();
        }

        private void SetupForm_Load(object sender, EventArgs e)
        {
            cmbDogrulama.SelectedIndex = 0; // SQL Server Authentication

            // Varsayılan hedef dizin
            string defaultPath = @"C:\ForzaAktarimProgrami";
            txtHedefKlasor.Text = defaultPath;

            // Var olan UDL varsa değerleri okumayı dene
            try
            {
                string kaynakKlasor = KaynakDiziniBul();
                string udlYolu = Path.Combine(kaynakKlasor, "ForzaSqlConnect.udl");
                if (!File.Exists(udlYolu))
                    udlYolu = Path.Combine(kaynakKlasor, "Program.udl");

                if (File.Exists(udlYolu))
                {
                    string[] satirlar = File.ReadAllLines(udlYolu);
                    foreach (string satir in satirlar)
                    {
                        if (satir.Contains("Provider"))
                        {
                            string temiz = satir.Replace("Provider=SQLOLEDB.1;", "");
                            SqlConnectionStringBuilder b = new SqlConnectionStringBuilder(temiz);
                            if (!string.IsNullOrEmpty(b.DataSource)) txtSunucu.Text = b.DataSource;
                            if (!string.IsNullOrEmpty(b.UserID)) txtKullanici.Text = b.UserID;
                            if (!string.IsNullOrEmpty(b.Password)) txtSifre.Text = b.Password;
                            cmbDogrulama.SelectedIndex = b.IntegratedSecurity ? 1 : 0;
                            if (!string.IsNullOrEmpty(b.InitialCatalog))
                            {
                                cmbForzaDb.Text = b.InitialCatalog;
                            }
                            break;
                        }
                    }
                }
            }
            catch { }

            ArayuzGuncelle();

            // Forza veritabanlarını listelemeyi dene
            try
            {
                ForzaVeritabanlariniYukle(false);
            }
            catch { }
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

        private void btnGozat_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "Forza Aktarım Programının kurulacağı klasörü seçiniz:";
                fbd.SelectedPath = txtHedefKlasor.Text;
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtHedefKlasor.Text = fbd.SelectedPath;
                }
            }
        }

        private void btnBaglantiTest_Click(object sender, EventArgs e)
        {
            lblDurum.Text = "SQL bağlantısı test ediliyor...";
            lblDurum.ForeColor = Color.DarkBlue;
            lblDurum.Refresh();

            string hata;
            bool basarili = BaglantiTestEt(out hata);

            if (basarili)
            {
                lblDurum.Text = "✓ SQL Server bağlantısı başarılı.";
                lblDurum.ForeColor = Color.DarkGreen;
                MessageBox.Show("SQL Server bağlantısı başarıyla sağlandı!", "Bağlantı Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Forza DB'leri otomatik listele
                ForzaVeritabanlariniYukle(false);
            }
            else
            {
                lblDurum.Text = "✗ Bağlantı başarısız: " + hata;
                lblDurum.ForeColor = Color.Red;
                MessageBox.Show("Bağlantı başarısız:\n" + hata, "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDbYenile_Click(object sender, EventArgs e)
        {
            ForzaVeritabanlariniYukle(true);
        }

        private void ForzaVeritabanlariniYukle(bool kullaniciyaUyar)
        {
            string sunucu = txtSunucu.Text.Trim();
            bool windowsDogrulama = cmbDogrulama.SelectedIndex == 1;
            string kullanici = txtKullanici.Text.Trim();
            string sifre = txtSifre.Text;

            string mevcutSecim = cmbForzaDb.Text;
            string hata;
            List<string> dbs = ForzaVeritabanlariniGetir(sunucu, kullanici, sifre, windowsDogrulama, out hata);

            if (dbs != null && dbs.Count > 0)
            {
                cmbForzaDb.Items.Clear();
                foreach (string db in dbs)
                {
                    cmbForzaDb.Items.Add(db);
                }

                if (!string.IsNullOrEmpty(mevcutSecim) && cmbForzaDb.Items.Contains(mevcutSecim))
                {
                    cmbForzaDb.SelectedItem = mevcutSecim;
                }
                else if (cmbForzaDb.Items.Count > 0)
                {
                    cmbForzaDb.SelectedIndex = 0;
                }

                lblDurum.Text = string.Format("✓ {0} adet veritabanı listelendi.", dbs.Count);
                lblDurum.ForeColor = Color.DarkGreen;
            }
            else
            {
                if (kullaniciyaUyar)
                {
                    MessageBox.Show("Uygun veritabanı bulunamadı:\n" + hata, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private bool BaglantiTestEt(out string hataMesaji)
        {
            hataMesaji = string.Empty;
            try
            {
                SqlConnectionStringBuilder b = new SqlConnectionStringBuilder();
                b.DataSource = txtSunucu.Text.Trim();
                b.IntegratedSecurity = cmbDogrulama.SelectedIndex == 1;
                if (!b.IntegratedSecurity)
                {
                    b.UserID = txtKullanici.Text.Trim();
                    b.Password = txtSifre.Text;
                }
                b.ConnectTimeout = 4;

                using (SqlConnection conn = new SqlConnection(b.ConnectionString))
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

        private List<string> ForzaVeritabanlariniGetir(string sunucu, string kullanici, string sifre, bool windowsDogrulama, out string hataMesaji)
        {
            List<string> dbs = new List<string>();
            hataMesaji = string.Empty;
            try
            {
                SqlConnectionStringBuilder b = new SqlConnectionStringBuilder();
                b.DataSource = sunucu;
                b.InitialCatalog = "master";
                b.IntegratedSecurity = windowsDogrulama;
                if (!windowsDogrulama)
                {
                    b.UserID = kullanici;
                    b.Password = sifre;
                }
                b.ConnectTimeout = 4;

                using (SqlConnection conn = new SqlConnection(b.ConnectionString))
                {
                    conn.Open();

                    // TBLFIRMA (Vega Db) veya Products (Forza Db) içeren veritabanlarını listele
                    string sql = @"SELECT name FROM sys.databases 
WHERE state_desc = 'ONLINE' 
  AND (OBJECT_ID(QUOTENAME(name) + '.[dbo].[TBLFIRMA]', 'U') IS NOT NULL 
       OR OBJECT_ID(QUOTENAME(name) + '.[dbo].[Products]', 'U') IS NOT NULL 
       OR OBJECT_ID(QUOTENAME(name) + '.[dbo].[Product]', 'U') IS NOT NULL)
ORDER BY name";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            dbs.Add(r.GetString(0));
                        }
                    }

                    if (dbs.Count == 0)
                    {
                        // Fallback
                        string sqlAll = "SELECT name FROM sys.databases WHERE state_desc = 'ONLINE' AND name NOT IN ('master','tempdb','model','msdb') ORDER BY name";
                        using (SqlCommand cmdAll = new SqlCommand(sqlAll, conn))
                        using (SqlDataReader rAll = cmdAll.ExecuteReader())
                        {
                            while (rAll.Read())
                            {
                                dbs.Add(rAll.GetString(0));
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

        private void btnKur_Click(object sender, EventArgs e)
        {
            string hedefKlasor = txtHedefKlasor.Text.Trim();
            string sunucu = txtSunucu.Text.Trim();
            string forzaDb = cmbForzaDb.Text.Trim();
            bool windowsDogrulama = cmbDogrulama.SelectedIndex == 1;
            string kullanici = txtKullanici.Text.Trim();
            string sifre = txtSifre.Text;

            if (string.IsNullOrWhiteSpace(hedefKlasor))
            {
                MessageBox.Show("Lütfen kurulum yapılacak hedef klasörü belirtiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtHedefKlasor.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(sunucu))
            {
                MessageBox.Show("Lütfen SQL Server sunucu adını giriniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSunucu.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(forzaDb))
            {
                MessageBox.Show("Lütfen Vega Db (TBLFIRMA) seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbForzaDb.Focus();
                return;
            }

            // Kuruluma başla
            btnKur.Enabled = false;
            prgKurulum.Visible = true;
            prgKurulum.Value = 10;
            lblDurum.Text = "Hedef klasör hazırlanıyor...";
            lblDurum.Refresh();

            try
            {
                if (!Directory.Exists(hedefKlasor))
                {
                    Directory.CreateDirectory(hedefKlasor);
                }

                prgKurulum.Value = 30;
                lblDurum.Text = "Program dosyaları kopyalanıyor...";
                lblDurum.Refresh();

                string kaynakDizin = KaynakDiziniBul();

                // Kopyalanacak dosyalar
                string[] dosyalar = new string[]
                {
                    "ForzaAktarimProgrami.exe",
                    "ForzaAktarimProgrami.exe.config",
                    "ForzaVegaSql.dll",
                    "Newtonsoft.Json.dll",
                    "forza_solmenu_ust_icon.d80cc44d.ico"
                };

                foreach (string dosya in dosyalar)
                {
                    string kaynakDosya = Path.Combine(kaynakDizin, dosya);
                    if (!File.Exists(kaynakDosya))
                    {
                        // Üst dizin veya yan klasörlerden ara
                        kaynakDosya = DosyaAra(dosya);
                    }

                    if (File.Exists(kaynakDosya))
                    {
                        string hedefDosya = Path.Combine(hedefKlasor, dosya);
                        File.Copy(kaynakDosya, hedefDosya, true);
                    }
                }

                prgKurulum.Value = 60;
                lblDurum.Text = "SQL bağlantı dosyaları (Program.udl & ForzaSqlConnect.udl) oluşturuluyor...";
                lblDurum.Refresh();

                // UDL İçeriği Oluştur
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
                sb.Append("Initial Catalog=" + forzaDb + ";");
                sb.Append("Data Source=" + sunucu);
                sb.AppendLine();

                string udlIcerik = sb.ToString();

                // ForzaVega.udl yaz (ForzaVegaSql.dll için zorunlu)
                string vegaUdl = Path.Combine(hedefKlasor, "ForzaVega.udl");
                File.WriteAllText(vegaUdl, udlIcerik, Encoding.Unicode);

                // ForzaSqlConnect.udl yaz
                string forzUdl = Path.Combine(hedefKlasor, "ForzaSqlConnect.udl");
                File.WriteAllText(forzUdl, udlIcerik, Encoding.Unicode);

                // Program.udl yaz
                string progUdl = Path.Combine(hedefKlasor, "Program.udl");
                File.WriteAllText(progUdl, udlIcerik, Encoding.Unicode);

                prgKurulum.Value = 85;

                // Masaüstü kısayolu oluştur
                string hedefExe = Path.Combine(hedefKlasor, "ForzaAktarimProgrami.exe");
                string iconYolu = Path.Combine(hedefKlasor, "forza_solmenu_ust_icon.d80cc44d.ico");

                if (chkMasaustu.Checked)
                {
                    lblDurum.Text = "Masaüstü kısayolu oluşturuluyor...";
                    lblDurum.Refresh();
                    MasaustuKisayolOlustur(hedefExe, "Forza Aktarım Programı", iconYolu);
                }

                prgKurulum.Value = 100;
                lblDurum.Text = "✓ Kurulum başarıyla tamamlandı!";
                lblDurum.ForeColor = Color.DarkGreen;

                DialogResult dr = MessageBox.Show(
                    "Kurulum başarıyla tamamlandı!\n\nHedef: " + hedefKlasor + "\nVeritabanı: " + forzaDb + "\n\nProgramı şimdi başlatmak ister misiniz?",
                    "Kurulum Tamamlandı",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information);

                if (dr == DialogResult.Yes)
                {
                    if (File.Exists(hedefExe))
                    {
                        Process.Start(hedefExe);
                    }
                }

                this.Close();
            }
            catch (Exception ex)
            {
                prgKurulum.Visible = false;
                btnKur.Enabled = true;
                lblDurum.Text = "✗ Kurulum hatası: " + ex.Message;
                lblDurum.ForeColor = Color.Red;
                MessageBox.Show("Kurulum sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnIptal_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private string KaynakDiziniBul()
        {
            string asmDir = string.Empty;
            try
            {
                asmDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            }
            catch { }

            string baseDir = string.IsNullOrEmpty(asmDir) ? AppDomain.CurrentDomain.BaseDirectory : asmDir;

            // 1. Aynı klasör
            if (File.Exists(Path.Combine(baseDir, "ForzaAktarimProgrami.exe")))
                return baseDir;

            // 2. ..\ForzaAktarim\bin\Debug
            string p1 = Path.GetFullPath(Path.Combine(baseDir, @"..\ForzaAktarim\bin\Debug"));
            if (File.Exists(Path.Combine(p1, "ForzaAktarimProgrami.exe")))
                return p1;

            // 3. ..\..\ForzaAktarim\bin\Debug
            string p2 = Path.GetFullPath(Path.Combine(baseDir, @"..\..\ForzaAktarim\bin\Debug"));
            if (File.Exists(Path.Combine(p2, "ForzaAktarimProgrami.exe")))
                return p2;

            // 4. ..\..\..\ForzaAktarim\bin\Debug
            string p3 = Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\ForzaAktarim\bin\Debug"));
            if (File.Exists(Path.Combine(p3, "ForzaAktarimProgrami.exe")))
                return p3;

            return baseDir;
        }

        private string DosyaAra(string dosyaAdi)
        {
            string asmDir = string.Empty;
            try
            {
                asmDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location);
            }
            catch { }

            string baseDir = string.IsNullOrEmpty(asmDir) ? AppDomain.CurrentDomain.BaseDirectory : asmDir;
            string[] adayKlasorler = new string[]
            {
                baseDir,
                Path.GetFullPath(Path.Combine(baseDir, @"..\ForzaAktarim\bin\Debug")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\ForzaAktarim\bin\Debug")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\..\ForzaAktarim\bin\Debug")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\ForzaAktarim")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\..\ForzaAktarim")),
                Path.GetFullPath(Path.Combine(baseDir, @"..")),
                Path.GetFullPath(Path.Combine(baseDir, @"..\.."))
            };

            foreach (string k in adayKlasorler)
            {
                try
                {
                    string dosya = Path.Combine(k, dosyaAdi);
                    if (File.Exists(dosya))
                        return dosya;
                }
                catch { }
            }
            return Path.Combine(baseDir, dosyaAdi);
        }

        private void MasaustuKisayolOlustur(string hedefExeYolu, string kisayolAdi, string iconYolu)
        {
            try
            {
                string masaustuYolu = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string kisayolYolu = Path.Combine(masaustuYolu, kisayolAdi + ".lnk");

                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType != null)
                {
                    dynamic shell = Activator.CreateInstance(shellType);
                    dynamic shortcut = shell.CreateShortcut(kisayolYolu);
                    shortcut.TargetPath = hedefExeYolu;
                    shortcut.WorkingDirectory = Path.GetDirectoryName(hedefExeYolu);
                    shortcut.Description = "Forza Aktarım Programı";
                    if (File.Exists(iconYolu))
                    {
                        shortcut.IconLocation = iconYolu;
                    }
                    shortcut.Save();
                }
            }
            catch { }
        }
    }
}
