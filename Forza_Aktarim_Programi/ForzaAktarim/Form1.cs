using TrendyolProduct.Models;
using TrendyolProduct;
using System.Data.OracleClient;
using System.Net.Http;
using Newtonsoft.Json;
using System.Collections.Specialized;
using System.Configuration;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using VeriVegaBaglanti;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net;
using System.IO;
using System.Data.SqlClient;
using TrendyolProduct;

namespace ForzaServis
{
    public partial class Form1 : Form
    {

        private static string m_exePath = string.Empty;
        string _storecode;
        string firma;
        string yazi;
        string value;
        string _tabloadi;
        string _tabloadigiris;
        string _birimadi;
        string _hatakodu;
        string _apikey;
        string __forzacariind;
        string _apiScret;
        String _LinkPrice;
        string __stringJSON;
        string __forzabelgetipi = "65BFB3C2-9C3E-4A5F-AF4B-936E5D0A8966";
        string __forzabelgetipiinput = "1";
        string baglantiCumlesi;
        string _kod;
        String _LinkStatus;
        String _Link;
        String _SqlTipi;
        String _sqlstr;
        String _KullaniciAdi;
        String _Sifire;
        String _SqlFiyat;
        string _tipi;
        string __cekdurum;
        string __CariKart;
        string __StokKart;
        string __BankaKart;


        string Donem;
        String _SqlEnvanter;
        string __forzakullaniciind;
        string _token;
        String __time;
        string _gönderim;
        string _forzakullaniciind;
        string _forzakullanicipassword;
        string _forzakullaniciPasswordSalt;
        string __parabirimi;
        string __parabirimidolar;
        string __parabirimieuro;
        SqlDataAdapter da;
        string _ks;
        int _gönderimt;
        string _gönderimFor;
        string _sart;
        string _Authorization;
        string _password;
        string __firmaind;
        string __satisfiyatid;
        string __alisfiyatid;
        string __subeind;
        string __kasaind;
        string __userind;
        string __caridevirgiris;
        SqlConnection contest;
        string __caridevircikis;
        string __forzaindmax;
        string __forzaindmaxsatfat;
        string __forzaindmaxsatirs;
        string __forzaindmaxstkcik;
        string _türkiyeid;

        string __stokdevirgiris;
        string __stokdevircikis;
        int _gönderimint;
        string _bkod1;
        string _bkod2;
        string _bkod3;
        string _bkod4;
        string _bkod5;
        string __IsWriteToCustomer;

        public class LogKayitModel
        {
            public DateTime TarihSaat { get; set; }
            public string KaynakDb { get; set; }
            public string HedefDb { get; set; }
            public string Seviye { get; set; }
            public string Adim { get; set; }
            public string Mesaj { get; set; }
            public string TarihSaatMetni
            {
                get { return TarihSaat.ToString("dd.MM.yyyy HH:mm:ss"); }
            }
        }

        private List<string> _hataliAdimlar = new List<string>();
        private List<string> _basariliAdimlar = new List<string>();
        private List<LogKayitModel> _logListesi = new List<LogKayitModel>();
        private string _aktifAdim = "";
        private string _oturumLogKlasoru = "";
        private string _oturumOzetLogDosyasi = "";

        public void LogEkle(string mesaj, Color? renk = null, bool bold = false)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(() => LogEkle(mesaj, renk, bold)));
                return;
            }

            try
            {
                DateTime simdi = DateTime.Now;
                if (_otomatikAktarimModu && !string.IsNullOrWhiteSpace(mesaj))
                {
                    OtoServisLogYaz("  " + mesaj);
                }
                string seviye = "BİLGİ";
                if (bold || (renk.HasValue && renk.Value.R > 180 && renk.Value.G < 100))
                {
                    seviye = (mesaj != null && mesaj.Contains("HATA")) ? "HATA" : "UYARI";
                }
                else if (renk.HasValue && renk.Value.G > 120 && renk.Value.R < 100)
                {
                    seviye = "BAŞARILI";
                }

                string kDb = !string.IsNullOrEmpty(comboBox2.Text) ? comboBox2.Text : "Arctos/A5";
                string hDb = !string.IsNullOrEmpty(comboBox1.Text) ? comboBox1.Text : "Forza";

                lock (_logListesi)
                {
                    _logListesi.Add(new LogKayitModel
                    {
                        TarihSaat = simdi,
                        KaynakDb = kDb,
                        HedefDb = hDb,
                        Seviye = seviye,
                        Adim = string.IsNullOrEmpty(_aktifAdim) ? "-" : _aktifAdim,
                        Mesaj = mesaj ?? ""
                    });
                }

                if (rtbLog == null) return;

                Color yaziRengi = renk ?? Color.FromArgb(30, 41, 59);
                string zaman = simdi.ToString("dd.MM.yyyy HH:mm:ss");
                string satir = string.Format("[{0}] [{1} DB] {2}\r\n", zaman, kDb, mesaj);

                rtbLog.SelectionStart = rtbLog.TextLength;
                rtbLog.SelectionLength = 0;
                rtbLog.SelectionColor = yaziRengi;
                rtbLog.SelectionFont = new Font("Consolas", 9F, bold ? FontStyle.Bold : FontStyle.Regular);
                rtbLog.AppendText(satir);
                rtbLog.SelectionColor = rtbLog.ForeColor;

                rtbLog.ScrollToCaret();
                Application.DoEvents();

                // Dosyaya da anlık ekle (Tüm Ana Ekran ve Aktarım İşlemleri)
                DosyayaLogSatiriYaz(string.Format("[{0}] [Arctos/A5 DB: {1}] [{2}] [{3}] {4}", simdi.ToString("dd.MM.yyyy HH:mm:ss"), kDb, seviye, string.IsNullOrEmpty(_aktifAdim) ? "-" : _aktifAdim, mesaj ?? ""));
            }
            catch { }
        }

        public void HataKaydet(Exception ex, string logKategori = "HataLog")
        {
            try
            {
                string adim = string.IsNullOrEmpty(_aktifAdim) ? "İşlem" : _aktifAdim;
                string msg = ex != null ? ex.Message : "Bilinmeyen hata";

                if (!_hataliAdimlar.Contains(adim))
                    _hataliAdimlar.Add(adim);

                LogEkle(string.Format("❌ [{0}] ADIMINDA HATA OLUŞTU! Kaldığı check: [{0}]", adim), Color.FromArgb(220, 38, 38), true);
                if (ex != null)
                {
                    LogEkle("   Hata Detayı: " + ex.Message, Color.FromArgb(185, 28, 28));
                }

                label2.Text = string.Format("Kaldığı Yer: [{0}] - {1}", adim, msg);
                label2.ForeColor = Color.Red;
                label2.Refresh();

                label8.Text = string.Format("Kaldığı Yer: [{0}] (HATA)", adim);
                label8.ForeColor = Color.Red;
                if (lblKpiDurum != null)
                {
                    lblKpiDurum.Text = "Hata Oluştu!";
                    lblKpiDurum.ForeColor = Color.FromArgb(220, 38, 38);
                }
                label8.Refresh();

                WriteLog(ex != null ? ex.ToString() : "", "SerVisHataLog");
                if (!string.IsNullOrEmpty(logKategori) && logKategori != "SerVisHataLog")
                    WriteLog(ex != null ? ex.ToString() : "", logKategori);
            }
            catch { }
        }

        private void btnLogKopyala_Click(object sender, EventArgs e)
        {
            try
            {
                if (rtbLog != null && !string.IsNullOrEmpty(rtbLog.Text))
                {
                    Clipboard.SetText(rtbLog.Text);
                    MessageBox.Show("İşlem logları panoya kopyalandı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kopyalama hatası: " + ex.Message);
            }
        }

        private void btnLogTemizle_Click(object sender, EventArgs e)
        {
            if (rtbLog != null)
            {
                rtbLog.Clear();
                lock (_logListesi)
                {
                    _logListesi.Clear();
                }
                LogEkle("Log temizlendi. Yeni aktarım için hazır.", Color.FromArgb(100, 116, 139));
            }
        }

        private void btnLogExcel_Click(object sender, EventArgs e)
        {
            try
            {
                if (rtbLog == null || (rtbLog.TextLength == 0 && _logListesi.Count == 0))
                {
                    MessageBox.Show("Dışa aktarılacak log kaydı bulunmuyor.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.Title = "İşlem Loglarını Excel Formatında Kaydet";
                    sfd.Filter = "Excel CSV Dosyası (*.csv)|*.csv|Excel XML Tablosu (*.xml)|*.xml|Tüm Dosyalar (*.*)|*.*";
                    sfd.DefaultExt = "csv";
                    sfd.FileName = string.Format("Forza_Aktarim_Log_{0}.csv", DateTime.Now.ToString("yyyyMMdd_HHmmss"));

                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        string ext = System.IO.Path.GetExtension(sfd.FileName).ToLowerInvariant();

                        if (ext == ".xml")
                        {
                            LoglariExcelXmlOlarakKaydet(sfd.FileName);
                        }
                        else
                        {
                            LoglariExcelCsvOlarakKaydet(sfd.FileName);
                        }

                        DialogResult dr = MessageBox.Show(
                            "Log kayıtları başarıyla Excel formatında kaydedildi:\r\n\r\n" + sfd.FileName + "\r\n\r\nDosyayı şimdi açmak istiyor musunuz?",
                            "Excel'e Aktarma Başarılı",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);

                        if (dr == DialogResult.Yes)
                        {
                            try
                            {
                                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                                {
                                    FileName = sfd.FileName,
                                    UseShellExecute = true
                                });
                            }
                            catch (Exception exLaunch)
                            {
                                MessageBox.Show("Dosya açılırken hata: " + exLaunch.Message);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Excel aktarımı sırasında hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoglariExcelCsvOlarakKaydet(string dosyaYolu)
        {
            var sb = new StringBuilder();
            // Türkçe Excel noktalı virgül (;) ayırıcısını doğrudan sütun olarak açar
            sb.AppendLine("Tarih;Saat;Kaynak Db (Arctos/A5);Hedef Db (Forza);Seviye;Adım / Modül;Mesaj");

            lock (_logListesi)
            {
                if (_logListesi.Count > 0)
                {
                    foreach (var kayit in _logListesi)
                    {
                        string temizMesaj = (kayit.Mesaj ?? "")
                            .Replace("\"", "\"\"")
                            .Replace("\r", " ")
                            .Replace("\n", " ");

                        sb.AppendLine(string.Format("{0};{1};\"{2}\";\"{3}\";\"{4}\";\"{5}\";\"{6}\"",
                            kayit.TarihSaat.ToString("dd.MM.yyyy"),
                            kayit.TarihSaat.ToString("HH:mm:ss"),
                            kayit.KaynakDb,
                            kayit.HedefDb,
                            kayit.Seviye,
                            kayit.Adim,
                            temizMesaj));
                    }
                }
                else
                {
                    foreach (string rawLine in rtbLog.Lines)
                    {
                        if (string.IsNullOrWhiteSpace(rawLine)) continue;
                        string satir = rawLine.Trim();
                        string saat = DateTime.Now.ToString("HH:mm:ss");
                        string mesaj = satir;
                        if (satir.StartsWith("[") && satir.Length > 10 && satir[9] == ']')
                        {
                            saat = satir.Substring(1, 8);
                            mesaj = satir.Substring(10).Trim();
                        }
                        string seviye = mesaj.Contains("HATA") ? "HATA" : (mesaj.Contains("başarıyla") ? "BAŞARILI" : "BİLGİ");
                        string temizMesaj = mesaj.Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ");

                        sb.AppendLine(string.Format("{0};{1};\"{2}\";\"-\";\"{3}\"",
                            DateTime.Now.ToString("dd.MM.yyyy"),
                            saat,
                            seviye,
                            temizMesaj));
                    }
                }
            }

            // UTF-8 with BOM: Excel'de Türkçe karakterlerin (ı, İ, ş, Ş, ğ, Ğ, vb.) kusursuz görünmesi için gereklidir
            System.IO.File.WriteAllText(dosyaYolu, sb.ToString(), new UTF8Encoding(true));
        }

        private void LoglariExcelXmlOlarakKaydet(string dosyaYolu)
        {
            var sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            sb.AppendLine("<?mso-application progid=\"Excel.Sheet\"?>");
            sb.AppendLine("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\"");
            sb.AppendLine(" xmlns:o=\"urn:schemas-microsoft-com:office:office\"");
            sb.AppendLine(" xmlns:x=\"urn:schemas-microsoft-com:office:excel\"");
            sb.AppendLine(" xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
            sb.AppendLine(" <Styles>");
            sb.AppendLine("  <Style ss:ID=\"Default\" ss:Name=\"Normal\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\"/></Style>");
            sb.AppendLine("  <Style ss:ID=\"Header\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\" ss:Color=\"#FFFFFF\"/><Interior ss:Color=\"#1E293B\" ss:Pattern=\"Solid\"/><Alignment ss:Horizontal=\"Center\"/></Style>");
            sb.AppendLine("  <Style ss:ID=\"Hata\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Bold=\"1\" ss:Color=\"#DC2626\"/></Style>");
            sb.AppendLine("  <Style ss:ID=\"Basarili\"><Font ss:FontName=\"Segoe UI\" ss:Size=\"10\" ss:Color=\"#16A34A\"/></Style>");
            sb.AppendLine(" </Styles>");
            sb.AppendLine(" <Worksheet ss:Name=\"Aktarim Loglari\">");
            sb.AppendLine("  <Table>");
            sb.AppendLine("   <Column ss:Width=\"85\"/>");
            sb.AppendLine("   <Column ss:Width=\"75\"/>");
            sb.AppendLine("   <Column ss:Width=\"80\"/>");
            sb.AppendLine("   <Column ss:Width=\"140\"/>");
            sb.AppendLine("   <Column ss:Width=\"450\"/>");
            sb.AppendLine("   <Row ss:StyleID=\"Header\">");
            sb.AppendLine("    <Cell><Data ss:Type=\"String\">Tarih</Data></Cell>");
            sb.AppendLine("    <Cell><Data ss:Type=\"String\">Saat</Data></Cell>");
            sb.AppendLine("    <Cell><Data ss:Type=\"String\">Seviye</Data></Cell>");
            sb.AppendLine("    <Cell><Data ss:Type=\"String\">Adım / Modül</Data></Cell>");
            sb.AppendLine("    <Cell><Data ss:Type=\"String\">Mesaj</Data></Cell>");
            sb.AppendLine("   </Row>");

            lock (_logListesi)
            {
                foreach (var k in _logListesi)
                {
                    string styleId = k.Seviye == "HATA" ? " ss:StyleID=\"Hata\"" : (k.Seviye == "BAŞARILI" ? " ss:StyleID=\"Basarili\"" : "");
                    string xmlMesaj = System.Security.SecurityElement.Escape(k.Mesaj ?? "");
                    string xmlAdim = System.Security.SecurityElement.Escape(k.Adim ?? "");

                    sb.AppendLine(string.Format("   <Row{0}>", styleId));
                    sb.AppendLine(string.Format("    <Cell><Data ss:Type=\"String\">{0}</Data></Cell>", k.TarihSaat.ToString("dd.MM.yyyy")));
                    sb.AppendLine(string.Format("    <Cell><Data ss:Type=\"String\">{0}</Data></Cell>", k.TarihSaat.ToString("HH:mm:ss")));
                    sb.AppendLine(string.Format("    <Cell><Data ss:Type=\"String\">{0}</Data></Cell>", k.Seviye));
                    sb.AppendLine(string.Format("    <Cell><Data ss:Type=\"String\">{0}</Data></Cell>", xmlAdim));
                    sb.AppendLine(string.Format("    <Cell><Data ss:Type=\"String\">{0}</Data></Cell>", xmlMesaj));
                    sb.AppendLine("   </Row>");
                }
            }

            sb.AppendLine("  </Table>");
            sb.AppendLine(" </Worksheet>");
            sb.AppendLine("</Workbook>");

            System.IO.File.WriteAllText(dosyaYolu, sb.ToString(), new UTF8Encoding(true));
        }


        private void btnLogKlasorAc_Click(object sender, EventArgs e)
        {
            try
            {
                string hedefKlasor = !string.IsNullOrEmpty(_oturumLogKlasoru) && Directory.Exists(_oturumLogKlasoru)
                    ? _oturumLogKlasoru
                    : Path.Combine(Application.StartupPath, "Loglar");

                if (!Directory.Exists(hedefKlasor))
                {
                    Directory.CreateDirectory(hedefKlasor);
                }

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = hedefKlasor,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Log klasörü açılırken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DosyayaLogSatiriYaz(string satir)
        {
            try
            {
                if (string.IsNullOrEmpty(_oturumOzetLogDosyasi))
                {
                    string anaLogKlasoru = Path.Combine(Application.StartupPath, "Loglar");
                    if (!Directory.Exists(anaLogKlasoru)) Directory.CreateDirectory(anaLogKlasoru);
                    _oturumOzetLogDosyasi = Path.Combine(anaLogKlasoru, "GenelLog_" + DateTime.Now.ToString("yyyyMMdd") + ".txt");
                }

                string dir = Path.GetDirectoryName(_oturumOzetLogDosyasi);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                File.AppendAllText(_oturumOzetLogDosyasi, satir + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }

        private void btnNavLogReport_Click(object sender, EventArgs e)
        {
            try
            {
                tabControl1.SelectedTab = tabLogReport;
                if (lblHeaderBreadcrumb != null)
                    lblHeaderBreadcrumb.Text = "🏠 Ana Sayfa  ›  📋 İşlem Log Raporu (Arctos / A5 ⟷ Forza)";
                HighlightNavButton(btnNavLogReport);
                GuncelleLogReportGrid();
            }
            catch { }
        }

        private void GuncelleLogReportGrid()
        {
            try
            {
                string arctosDb = !string.IsNullOrEmpty(comboBox2.Text) ? comboBox2.Text : "(Seçilmedi)";
                string forzaDb = !string.IsNullOrEmpty(comboBox1.Text) ? comboBox1.Text : "(Seçilmedi)";

                if (lblLogReportKaynakBadge != null)
                    lblLogReportKaynakBadge.Text = string.Format("🗄️ Kaynak (Arctos / A5) Db: [{0}]", arctosDb);
                if (lblLogReportHedefBadge != null)
                    lblLogReportHedefBadge.Text = string.Format("🎯 Hedef (Forza) Db: [{0}]", forzaDb);

                List<LogKayitModel> kopya;
                lock (_logListesi)
                {
                    kopya = new List<LogKayitModel>(_logListesi);
                }

                int toplam = kopya.Count;
                int basarili = kopya.Count(x => x.Seviye == "BAŞARILI");
                int hatali = kopya.Count(x => x.Seviye == "HATA" || x.Seviye == "UYARI");

                if (lblLogKpi1Val != null) lblLogKpi1Val.Text = toplam.ToString("N0");
                if (lblLogKpi2Val != null) lblLogKpi2Val.Text = basarili.ToString("N0");
                if (lblLogKpi3Val != null) lblLogKpi3Val.Text = hatali.ToString("N0");
                if (lblLogKpi4Val != null) lblLogKpi4Val.Text = arctosDb;

                IEnumerable<LogKayitModel> sorgu = kopya;

                if (cmbLogReportSeviye != null && cmbLogReportSeviye.SelectedIndex > 0)
                {
                    if (cmbLogReportSeviye.SelectedIndex == 1)
                        sorgu = sorgu.Where(x => x.Seviye == "HATA" || x.Seviye == "UYARI");
                    else if (cmbLogReportSeviye.SelectedIndex == 2)
                        sorgu = sorgu.Where(x => x.Seviye == "BAŞARILI");
                    else if (cmbLogReportSeviye.SelectedIndex == 3)
                        sorgu = sorgu.Where(x => x.Seviye == "BİLGİ");
                }

                if (txtLogReportArama != null)
                {
                    string arama = (txtLogReportArama.Text ?? "").Trim().ToLower();
                    if (!string.IsNullOrEmpty(arama))
                    {
                        sorgu = sorgu.Where(x =>
                            (!string.IsNullOrEmpty(x.Mesaj) && x.Mesaj.ToLower().Contains(arama)) ||
                            (!string.IsNullOrEmpty(x.Adim) && x.Adim.ToLower().Contains(arama)) ||
                            (!string.IsNullOrEmpty(x.KaynakDb) && x.KaynakDb.ToLower().Contains(arama)));
                    }
                }

                List<LogKayitModel> sonuc = sorgu.OrderByDescending(x => x.TarihSaat).ToList();
                if (dgvLogReport != null)
                {
                    dgvLogReport.DataSource = null;
                    dgvLogReport.DataSource = sonuc;
                }
            }
            catch { }
        }

        private void dgvLogReport_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            try
            {
                if (e.RowIndex < 0 || dgvLogReport == null || e.RowIndex >= dgvLogReport.Rows.Count) return;
                DataGridViewRow row = dgvLogReport.Rows[e.RowIndex];
                LogKayitModel item = row.DataBoundItem as LogKayitModel;
                if (item != null)
                {
                    if (item.Seviye == "HATA")
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242);
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(185, 28, 28);
                    }
                    else if (item.Seviye == "UYARI")
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(255, 251, 235);
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(180, 83, 9);
                    }
                    else if (item.Seviye == "BAŞARILI")
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(240, 253, 244);
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(22, 101, 52);
                    }
                }
            }
            catch { }
        }

        private void txtLogReportArama_TextChanged(object sender, EventArgs e)
        {
            GuncelleLogReportGrid();
        }

        private void cmbLogReportSeviye_SelectedIndexChanged(object sender, EventArgs e)
        {
            GuncelleLogReportGrid();
        }

        private void btnLogReportYenile_Click(object sender, EventArgs e)
        {
            GuncelleLogReportGrid();
        }

        private void btnNavAktarim_Click(object sender, EventArgs e)
        {
            try
            {
                tabControl1.SelectedTab = tabAktarim;
                if (lblHeaderBreadcrumb != null)
                    lblHeaderBreadcrumb.Text = "🏠 Ana Sayfa  ›  Veri Aktarım Paneli";
                if (dgvKontrol != null)
                {
                    dgvKontrol.AutoGenerateColumns = false;
                    dgvKontrol.RowPrePaint -= dgvKontrol_RowPrePaint;
                    dgvKontrol.RowPrePaint += new DataGridViewRowPrePaintEventHandler(dgvKontrol_RowPrePaint);
                    dgvKontrol.ColumnHeaderMouseClick -= dgvKontrol_ColumnHeaderMouseClick;
                    dgvKontrol.ColumnHeaderMouseClick += new DataGridViewCellMouseEventHandler(dgvKontrol_ColumnHeaderMouseClick);
                    dgvKontrol.CellDoubleClick -= dgvKontrol_CellDoubleClick;
                    dgvKontrol.CellDoubleClick += new DataGridViewCellEventHandler(dgvKontrol_CellDoubleClick);
                    foreach (DataGridViewColumn col in dgvKontrol.Columns)
                    {
                        col.SortMode = DataGridViewColumnSortMode.Programmatic;
                    }
                }
                if (dgvLogReport != null)
                {
                    dgvLogReport.AutoGenerateColumns = false;
                    dgvLogReport.RowPrePaint += new DataGridViewRowPrePaintEventHandler(dgvLogReport_RowPrePaint);
                }
                if (cmbLogReportSeviye != null && cmbLogReportSeviye.SelectedIndex < 0 && cmbLogReportSeviye.Items.Count > 0)
                {
                    cmbLogReportSeviye.SelectedIndex = 0;
                }
                if (cmbKontrolModul != null && cmbKontrolModul.SelectedIndex < 0 && cmbKontrolModul.Items.Count > 0)
                {
                    cmbKontrolModul.SelectedIndex = 0;
                }
                if (cmbFarkTolerans != null && cmbFarkTolerans.Items.Count > 1 && cmbFarkTolerans.SelectedIndex < 0)
                {
                    cmbFarkTolerans.SelectedIndex = 1; // Varsayılan: 1,00 ₺ (Kuruşları Yoksay)
                }

                HighlightNavButton(btnNavAktarim);
            }
            catch { }
        }

        private void btnNavKontrol_Click(object sender, EventArgs e)
        {
            try
            {
                tabControl1.SelectedTab = tabKontrol;
                if (lblHeaderBreadcrumb != null)
                    lblHeaderBreadcrumb.Text = "🏠 Ana Sayfa  ›  📊 Mutabakat & Kontrol Raporu";
                HighlightNavButton(btnNavKontrol);
                YukleMutabakatFirmaVeDonemleri(false);
            }
            catch { }
        }


        private void btnNavApi_Click(object sender, EventArgs e)
        {
            try
            {
                tabControl1.SelectedTab = tabApi;
                if (lblHeaderBreadcrumb != null)
                    lblHeaderBreadcrumb.Text = "🏠 Ana Sayfa  ›  🌐 Forza API Test & Entegrasyon";
                HighlightNavButton(btnNavApi);
            }
            catch { }
        }

        private void btnNavAyarlar_Click(object sender, EventArgs e)
        {
            try
            {
                tabControl1.SelectedTab = tabAyarlar;
                if (lblHeaderBreadcrumb != null)
                    lblHeaderBreadcrumb.Text = "🏠 Ana Sayfa  ›  App.config Yapılandırması";
                HighlightNavButton(btnNavAyarlar);
            }
            catch { }
        }

        private void btnNavSql_Click(object sender, EventArgs e)
        {
            buttonSqlAyar_Click(sender, e);
        }

        private void btnNavSurumGecmisi_Click(object sender, EventArgs e)
        {
            try
            {
                using (var frm = new SurumGecmisiForm())
                {
                    frm.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Sürüm geçmişi açılırken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnNavKapat_Click(object sender, EventArgs e)
        {
            button2_Click(sender, e);
        }

        private void lblHeaderSqlBadge_Click(object sender, EventArgs e)
        {
            buttonSqlAyar_Click(sender, e);
        }

        private void btnHeaderRedis_Click(object sender, EventArgs e)
        {
            try
            {
                ContextMenuStrip cms = new ContextMenuStrip();
                cms.Font = new Font("Segoe UI", 9F);

                int currentKeys = RedisYardimcisi.GetDbSize();
                bool isRunning = RedisYardimcisi.Ping();
                string statusText = currentKeys >= 0
                    ? string.Format("🟢 Redis Aktif ({0} önbellek anahtarı)", currentKeys)
                    : (isRunning ? "🟢 Redis Aktif (Bağlı)" : "🔴 Redis'e Bağlanılamadı");

                ToolStripMenuItem itemHeader = new ToolStripMenuItem(statusText);
                itemHeader.Enabled = false;
                itemHeader.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
                itemHeader.ForeColor = isRunning ? Color.FromArgb(22, 101, 52) : Color.Red;
                cms.Items.Add(itemHeader);
                cms.Items.Add(new ToolStripSeparator());

                ToolStripMenuItem itemFlush = new ToolStripMenuItem("⚡ Önbelleği Temizle (Flushall - Hızlı & Kesintisiz)");
                itemFlush.Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold);
                itemFlush.Click += (s, ev) =>
                {
                    string msg;
                    bool ok = RedisYardimcisi.FlushAll(out msg);
                    if (ok)
                    {
                        LogEkle(msg, Color.FromArgb(22, 101, 52), true);
                        MessageBox.Show(msg + "\n\nForza SQL veritabanındaki en güncel verileri doğrudan okuyacaktır.", "Redis Önbelleği Temizlendi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        LogEkle("⛔ " + msg, Color.Red, true);
                        MessageBox.Show(msg, "Redis Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                cms.Items.Add(itemFlush);

                ToolStripMenuItem itemRestart = new ToolStripMenuItem("🔄 Redis Servisini Yeniden Başlat (Restart Service)");
                itemRestart.Click += (s, ev) =>
                {
                    DialogResult dr = MessageBox.Show("Windows Redis servisi durdurulup yeniden başlatılacaktır.\nDevam etmek istiyor musunuz?", "Redis Servisi Yeniden Başlat", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (dr == DialogResult.Yes)
                    {
                        string msg;
                        bool ok = RedisYardimcisi.RestartService(out msg);
                        if (ok)
                        {
                            LogEkle(msg, Color.FromArgb(22, 101, 52), true);
                            MessageBox.Show(msg, "Redis Servisi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            LogEkle("⛔ " + msg, Color.Red, true);
                            MessageBox.Show(msg, "Redis Servisi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                };
                cms.Items.Add(itemRestart);

                Control anchorCtrl = (sender as Control) ?? btnHeaderRedis;
                cms.Show(anchorCtrl, new Point(0, anchorCtrl.Height + 2));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Redis işlemi sırasında hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void HighlightNavButton(Button activeButton)
        {
            try
            {
                if (btnNavAktarim != null)
                {
                    btnNavAktarim.BackColor = Color.White;
                    btnNavAktarim.ForeColor = Color.FromArgb(71, 85, 105);
                    btnNavAktarim.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                }

                if (btnNavLogReport != null)
                {
                    btnNavLogReport.BackColor = Color.White;
                    btnNavLogReport.ForeColor = Color.FromArgb(71, 85, 105);
                    btnNavLogReport.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                }

                if (btnNavKontrol != null)
                {
                    btnNavKontrol.BackColor = Color.White;
                    btnNavKontrol.ForeColor = Color.FromArgb(71, 85, 105);
                    btnNavKontrol.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                }

                if (btnNavVepos != null)
                {
                    btnNavVepos.BackColor = Color.White;
                    btnNavVepos.ForeColor = Color.FromArgb(71, 85, 105);
                    btnNavVepos.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                }

                if (btnNavSefim != null)
                {
                    btnNavSefim.BackColor = Color.White;
                    btnNavSefim.ForeColor = Color.FromArgb(71, 85, 105);
                    btnNavSefim.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                }

                if (btnNavApi != null)
                {
                    btnNavApi.BackColor = Color.White;
                    btnNavApi.ForeColor = Color.FromArgb(71, 85, 105);
                    btnNavApi.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                }

                if (btnNavAyarlar != null)
                {
                    btnNavAyarlar.BackColor = Color.White;
                    btnNavAyarlar.ForeColor = Color.FromArgb(71, 85, 105);
                    btnNavAyarlar.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                }

                if (btnNavSql != null)
                {
                    btnNavSql.BackColor = Color.White;
                    btnNavSql.ForeColor = Color.FromArgb(71, 85, 105);
                    btnNavSql.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                }

                if (btnNavSurumGecmisi != null)
                {
                    btnNavSurumGecmisi.BackColor = Color.White;
                    btnNavSurumGecmisi.ForeColor = Color.FromArgb(71, 85, 105);
                    btnNavSurumGecmisi.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                }

                if (activeButton != null)
                {
                    activeButton.BackColor = Color.FromArgb(238, 242, 255);
                    activeButton.ForeColor = Color.FromArgb(79, 70, 229);
                    activeButton.Font = new Font("Segoe UI Semibold", 9.25F, FontStyle.Bold);
                }
            }
            catch { }
        }

        public Form1()
        {
            InitializeComponent();
            try
            {
                if (btnNavSurumGecmisi != null)
                    btnNavSurumGecmisi.Click += btnNavSurumGecmisi_Click;
                if (lblSidebarLogoVer != null)
                    lblSidebarLogoVer.Click += btnNavSurumGecmisi_Click;
                if (btnBelgeCarpanKontrol != null)
                    btnBelgeCarpanKontrol.Click += btnBelgeCarpanKontrol_Click;
            }
            catch { }
            try
            {
                if (comboBox4.Items.Count > 0)
                    comboBox4.SelectedIndex = 0;
            }
            catch { }
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            this.Text = "Forza Aktarım Programı v2.8.2 (Vega ERP + Vepos + Şefim POS)";
            try
            {
                // Program seçimi doğrudan Vega/Arctos gelsin
                if (comboBox4.Items.Count == 0)
                    comboBox4.Items.Add("Vega/Arctos");
                comboBox4.SelectedIndex = 0;

                // Aktarım yöntemi varsayılan olarak Doğrudan SQL Insert gelsin
                if (rbAktarimSql != null)
                {
                    rbAktarimSql.Checked = true;
                    GuncelleAktarimYoluArayuz();
                }

                SqlAyarForm.UdlDosyalariniSenkronizeEt();
                AyarlariArayuzeYukle();

                bool baglantiVar = SqlAyarForm.BaglantiGecerliMi();
                if (baglantiVar)
                {
                    bağlan();
                    VeritabanlariniDoldur();
                    SqlBilgisiniGuncelle();
                }
                else
                {
                    SqlBilgisiniGuncelle();
                    LogEkle("SQL Server bağlantısı henüz kurulamadı. Sol menüdeki 'SQL Bağlantısı'ndan ayarlarınızı kontrol edebilirsiniz.", Color.FromArgb(220, 38, 38));
                }

                checkedListBox1.MouseUp += (s, ev) => GuncelleSeciliBilgisi();
                checkedListBox1.KeyUp += (s, ev) => GuncelleSeciliBilgisi();
                GuncelleSeciliBilgisi();

                try
                {
                    ToolTip ttSifirla = new ToolTip();
                    ttSifirla.SetToolTip(btnForzaBayrakSifirla, "Seçili firma ve döneme ait tüm aktarım tablolarının bayraklarını sıfırlar (SET FORZA = 0). Kayıtlar yeniden aktarılabilir.");
                }
                catch { }

                InitializeApiTab();

                InitializeOtomatikServisArayuzu();
                InitializeHizliTopluSqlArayuzu();

                OtomatikServisAyarlariniYukle();
                if (dgvKontrol != null)
                {
                    dgvKontrol.AutoGenerateColumns = false;
                    dgvKontrol.RowPrePaint -= dgvKontrol_RowPrePaint;
                    dgvKontrol.RowPrePaint += new DataGridViewRowPrePaintEventHandler(dgvKontrol_RowPrePaint);
                    dgvKontrol.ColumnHeaderMouseClick -= dgvKontrol_ColumnHeaderMouseClick;
                    dgvKontrol.ColumnHeaderMouseClick += new DataGridViewCellMouseEventHandler(dgvKontrol_ColumnHeaderMouseClick);
                    dgvKontrol.CellDoubleClick -= dgvKontrol_CellDoubleClick;
                    dgvKontrol.CellDoubleClick += new DataGridViewCellEventHandler(dgvKontrol_CellDoubleClick);
                    foreach (DataGridViewColumn col in dgvKontrol.Columns)
                    {
                        col.SortMode = DataGridViewColumnSortMode.Programmatic;
                    }
                }
                if (cmbKontrolModul != null && cmbKontrolModul.SelectedIndex < 0 && cmbKontrolModul.Items.Count > 0)
                {
                    cmbKontrolModul.SelectedIndex = 0;
                }
                if (cmbFarkTolerans != null && cmbFarkTolerans.Items.Count > 1 && cmbFarkTolerans.SelectedIndex < 0)
                {
                    cmbFarkTolerans.SelectedIndex = 1; // Varsayılan: 1,00 ₺ (Kuruşları Yoksay)
                }
                if (cmbKontrolVegaFirma != null)
                {
                    cmbKontrolVegaFirma.SelectedIndexChanged += new EventHandler(cmbKontrolVegaFirma_SelectedIndexChanged);
                }
                if (dtpKontrolTarih != null)
                {
                    dtpKontrolTarih.Value = new DateTime(DateTime.Now.Year, 1, 1);
                }
                YukleMutabakatFirmaVeDonemleri(false);

                HighlightNavButton(btnNavAktarim);
                LogEkle("Program hazır. Aktarım seçeneklerini belirleyip 'Verileri Aktar'a basınız.", Color.FromArgb(71, 85, 105));
            }
            catch (Exception ex)
            {
                LogEkle("Açılış hatası: " + ex.Message, Color.Red);
            }
        }

        public void SqlBilgisiniGuncelle()
        {
            try
            {
                SqlAyarForm.UdlAyar ayar = SqlAyarForm.UdlOku();
                if (ayar != null && !string.IsNullOrEmpty(ayar.Sunucu))
                {
                    string auth = ayar.WindowsDogrulama ? "Windows Auth" : ("Kullanıcı: " + ayar.KullaniciAdi);
                    string db = string.IsNullOrEmpty(ayar.Veritabani) ? "(Db Seçilmedi)" : ayar.Veritabani;
                    label10.Text = string.Format("SQL Bağlantısı: Sunucu: {0}  |  Vega Db: {1}  |  {2}", ayar.Sunucu, db, auth);
                    label10.ForeColor = Color.FromArgb(0, 102, 204);

                    if (lblHeaderSqlBadge != null)
                    {
                        lblHeaderSqlBadge.Text = string.Format("🟢 SQL: {0} ({1})", ayar.Sunucu, db);
                        lblHeaderSqlBadge.BackColor = Color.FromArgb(220, 252, 231);
                        lblHeaderSqlBadge.ForeColor = Color.FromArgb(22, 101, 52);
                    }
                    if (lblKpiVegaDb != null)
                    {
                        lblKpiVegaDb.Text = db;
                    }
                    GuncelleKpiDbBilgileri();
                }
                else
                {
                    label10.Text = "SQL bağlantı bilgisi bulunamadı. Lütfen sağ alttaki 'SQL Ayarları' butonuna tıklayınız.";
                    label10.ForeColor = Color.DarkRed;

                    if (lblHeaderSqlBadge != null)
                    {
                        lblHeaderSqlBadge.Text = "🔴 SQL: Bağlantı Yok";
                        lblHeaderSqlBadge.BackColor = Color.FromArgb(254, 226, 226);
                        lblHeaderSqlBadge.ForeColor = Color.FromArgb(185, 28, 28);
                    }
                    if (lblKpiVegaDb != null)
                    {
                        lblKpiVegaDb.Text = "(Yok)";
                    }
                }
            }
            catch
            {
                label10.Text = "SQL bağlantı bilgisi okunamadı.";
            }
        }

        private bool _isUpdatingUi = false;

        public void AyarlariArayuzeYukle()
        {
            try
            {
                _isUpdatingUi = true;

                // AppSettings'ten runtime değişkenlerini yükle
                _Link = ConfigurationManager.AppSettings.Get("WebServis") ?? "";
                __time = ConfigurationManager.AppSettings.Get("TimeGönderim") ?? "6000";
                _KullaniciAdi = ConfigurationManager.AppSettings.Get("grant_type") ?? "";
                _Sifire = ConfigurationManager.AppSettings.Get("password") ?? "";
                _password = ConfigurationManager.AppSettings.Get("SqlFiyat") ?? "";
                _SqlEnvanter = ConfigurationManager.AppSettings.Get("SqlEnvanter") ?? "";
                _gönderim = ConfigurationManager.AppSettings.Get("Gönderim") ?? "";
                _gönderimFor = ConfigurationManager.AppSettings.Get("GönderimFor") ?? "";
                _Authorization = ConfigurationManager.AppSettings.Get("Authorization") ?? "";
                _sart = ConfigurationManager.AppSettings.Get("Sart") ?? "";
                __CariKart = ConfigurationManager.AppSettings.Get("CariKart") ?? "1=1";
                __StokKart = ConfigurationManager.AppSettings.Get("StokKart") ?? "2=2";
                __BankaKart = ConfigurationManager.AppSettings.Get("BankaKart") ?? "3=3";

                // Hızlı ayarlar kutularına yaz
                txtCfgCariKart.Text = string.IsNullOrEmpty(__CariKart) ? "1=1" : __CariKart;
                txtCfgStokKart.Text = string.IsNullOrEmpty(__StokKart) ? "2=2" : __StokKart;
                txtCfgBankaKart.Text = string.IsNullOrEmpty(__BankaKart) ? "3=3" : __BankaKart;
                txtCfgWebServis.Text = _Link ?? "";

                int intervalMs;
                if (int.TryParse(__time, out intervalMs) && intervalMs >= 1000)
                {
                    numCfgTimeGonderim.Value = Math.Min(numCfgTimeGonderim.Maximum, Math.Max(numCfgTimeGonderim.Minimum, intervalMs));
                    timer1.Interval = (int)numCfgTimeGonderim.Value;
                }
                else
                {
                    numCfgTimeGonderim.Value = 6000;
                    timer1.Interval = 6000;
                }

                // Gelişmiş grid tablosunu doldur
                dgvAppSettings.Rows.Clear();
                foreach (string key in ConfigurationManager.AppSettings.AllKeys)
                {
                    if (string.IsNullOrEmpty(key)) continue;
                    string val = ConfigurationManager.AppSettings.Get(key) ?? "";
                    dgvAppSettings.Rows.Add(key, val);
                }

                string cfgFile = AppDomain.CurrentDomain.SetupInformation.ConfigurationFile;
                lblAyarDurum.Text = "Ayarlar yüklendi. (Dosya: " + Path.GetFileName(cfgFile) + ")";
                lblAyarDurum.ForeColor = Color.DarkSlateGray;
            }
            catch (Exception ex)
            {
                lblAyarDurum.Text = "Ayar yükleme hatası: " + ex.Message;
                lblAyarDurum.ForeColor = Color.Red;
            }
            finally
            {
                _isUpdatingUi = false;
            }
        }

        private void GridAyarGuncelleVeyaEkle(string key, string val)
        {
            foreach (DataGridViewRow row in dgvAppSettings.Rows)
            {
                if (row.IsNewRow) continue;
                if (row.Cells["colKey"].Value != null && string.Equals(row.Cells["colKey"].Value.ToString().Trim(), key, StringComparison.OrdinalIgnoreCase))
                {
                    row.Cells["colValue"].Value = val;
                    return;
                }
            }
            dgvAppSettings.Rows.Add(key, val);
        }

        private void AyarlariKaydet()
        {
            try
            {
                string cariKart = txtCfgCariKart.Text.Trim();
                string stokKart = txtCfgStokKart.Text.Trim();
                string bankaKart = txtCfgBankaKart.Text.Trim();
                string timeGonderim = numCfgTimeGonderim.Value.ToString();
                string webServis = txtCfgWebServis.Text.Trim();

                // 1. Grid ile hızlı alanları senkronize et
                GridAyarGuncelleVeyaEkle("CariKart", cariKart);
                GridAyarGuncelleVeyaEkle("StokKart", stokKart);
                GridAyarGuncelleVeyaEkle("BankaKart", bankaKart);
                GridAyarGuncelleVeyaEkle("TimeGönderim", timeGonderim);
                if (!string.IsNullOrEmpty(webServis))
                {
                    GridAyarGuncelleVeyaEkle("WebServis", webServis);
                }

                // 2. ConfigurationManager üzerinden exe.config dosyasını güncelle
                Configuration config = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                Dictionary<string, string> ayarlarDict = new Dictionary<string, string>();

                foreach (DataGridViewRow row in dgvAppSettings.Rows)
                {
                    if (row.IsNewRow) continue;
                    string key = row.Cells["colKey"].Value != null ? row.Cells["colKey"].Value.ToString().Trim() : "";
                    string val = row.Cells["colValue"].Value != null ? row.Cells["colValue"].Value.ToString() : "";
                    if (!string.IsNullOrEmpty(key))
                    {
                        ayarlarDict[key] = val;
                        if (config.AppSettings.Settings[key] != null)
                        {
                            config.AppSettings.Settings[key].Value = val;
                        }
                        else
                        {
                            config.AppSettings.Settings.Add(key, val);
                        }
                    }
                }

                config.Save(ConfigurationSaveMode.Modified);
                ConfigurationManager.RefreshSection("appSettings");

                // 3. Varsa kaynak App.config XML dosyasını da güncelle (Visual Studio derleme kalıcılığı için)
                AppConfigXmlGuncelle(ayarlarDict);

                // 4. Çalışma zamanı değişkenlerini anında güncelle
                __CariKart = cariKart;
                __StokKart = stokKart;
                __BankaKart = bankaKart;
                __time = timeGonderim;
                _Link = webServis;
                int intervalMs;
                if (int.TryParse(timeGonderim, out intervalMs) && intervalMs >= 1000)
                {
                    timer1.Interval = intervalMs;
                }

                lblAyarDurum.Text = "✓ Ayarlar başarıyla kaydedildi (" + DateTime.Now.ToLongTimeString() + ")";
                lblAyarDurum.ForeColor = Color.DarkGreen;

                MessageBox.Show("Ayarlar başarıyla kaydedildi ve yürürlüğe girdi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                lblAyarDurum.Text = "Hata: " + ex.Message;
                lblAyarDurum.ForeColor = Color.Red;
                MessageBox.Show("Ayarlar kaydedilirken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void AppConfigXmlGuncelle(Dictionary<string, string> ayarlar)
        {
            string[] olasiYollar = new string[]
            {
                Path.Combine(Application.StartupPath, "App.config"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\App.config")
            };

            foreach (string yol in olasiYollar)
            {
                try
                {
                    if (File.Exists(yol))
                    {
                        System.Xml.XmlDocument doc = new System.Xml.XmlDocument();
                        doc.Load(yol);
                        System.Xml.XmlNode appSettingsNode = doc.SelectSingleNode("//appSettings");
                        if (appSettingsNode != null)
                        {
                            foreach (KeyValuePair<string, string> kvp in ayarlar)
                            {
                                System.Xml.XmlNode addNode = appSettingsNode.SelectSingleNode(string.Format("add[@key='{0}']", kvp.Key));
                                if (addNode != null)
                                {
                                    if (addNode.Attributes["value"] != null)
                                        addNode.Attributes["value"].Value = kvp.Value;
                                }
                                else
                                {
                                    System.Xml.XmlElement newElem = doc.CreateElement("add");
                                    newElem.SetAttribute("key", kvp.Key);
                                    newElem.SetAttribute("value", kvp.Value);
                                    appSettingsNode.AppendChild(newElem);
                                }
                            }
                            doc.Save(yol);
                        }
                    }
                }
                catch { }
            }
        }

        private void btnAyarlariKaydet_Click(object sender, EventArgs e)
        {
            AyarlariKaydet();
        }

        private void btnAyarlariYenile_Click(object sender, EventArgs e)
        {
            ConfigurationManager.RefreshSection("appSettings");
            AyarlariArayuzeYukle();
            lblAyarDurum.Text = "Ayarlar dosyadan yeniden yüklendi (" + DateTime.Now.ToLongTimeString() + ")";
            lblAyarDurum.ForeColor = Color.DarkBlue;
        }

        private void btnCfgSatirEkle_Click(object sender, EventArgs e)
        {
            int idx = dgvAppSettings.Rows.Add("YeniAyar", "");
            dgvAppSettings.CurrentCell = dgvAppSettings.Rows[idx].Cells["colKey"];
            dgvAppSettings.BeginEdit(true);
        }

        private void btnCfgSatirSil_Click(object sender, EventArgs e)
        {
            if (dgvAppSettings.SelectedRows.Count > 0)
            {
                foreach (DataGridViewRow row in dgvAppSettings.SelectedRows)
                {
                    if (!row.IsNewRow)
                        dgvAppSettings.Rows.Remove(row);
                }
            }
            else if (dgvAppSettings.CurrentRow != null && !dgvAppSettings.CurrentRow.IsNewRow)
            {
                dgvAppSettings.Rows.Remove(dgvAppSettings.CurrentRow);
            }
        }

        private void btnCfgDosyaAc_Click(object sender, EventArgs e)
        {
            try
            {
                string cfgPath = AppDomain.CurrentDomain.SetupInformation.ConfigurationFile;
                if (File.Exists(cfgPath))
                {
                    System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + cfgPath + "\"");
                }
                else
                {
                    System.Diagnostics.Process.Start("explorer.exe", Application.StartupPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Klasör açılamadı: " + ex.Message);
            }
        }

        private void dgvAppSettings_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_isUpdatingUi) return;
            if (e.RowIndex < 0 || e.RowIndex >= dgvAppSettings.Rows.Count) return;

            var row = dgvAppSettings.Rows[e.RowIndex];
            if (row.Cells["colKey"].Value == null) return;
            string key = row.Cells["colKey"].Value.ToString().Trim();
            string val = row.Cells["colValue"].Value != null ? row.Cells["colValue"].Value.ToString() : "";

            if (string.Equals(key, "CariKart", StringComparison.OrdinalIgnoreCase))
            {
                txtCfgCariKart.Text = val;
            }
            else if (string.Equals(key, "StokKart", StringComparison.OrdinalIgnoreCase))
            {
                txtCfgStokKart.Text = val;
            }
            else if (string.Equals(key, "BankaKart", StringComparison.OrdinalIgnoreCase))
            {
                txtCfgBankaKart.Text = val;
            }
            else if (string.Equals(key, "TimeGönderim", StringComparison.OrdinalIgnoreCase) || string.Equals(key, "TimeGonderim", StringComparison.OrdinalIgnoreCase))
            {
                decimal d;
                if ((decimal.TryParse(val, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out d) ||
                     decimal.TryParse(val, out d)) &&
                    d >= numCfgTimeGonderim.Minimum && d <= numCfgTimeGonderim.Maximum)
                {
                    numCfgTimeGonderim.Value = d;
                }
            }
            else if (string.Equals(key, "WebServis", StringComparison.OrdinalIgnoreCase))
            {
                txtCfgWebServis.Text = val;
            }
        }

        public void VeritabanlariniDoldur()
        {
            try
            {
                // Forza veritabanları (BranchWarehouses veya Warehouses tablosu içeren)
                // Forza veritabanları (Businesses ve Products/Customers tablolarını içeren gerçek Forza DB'leri)
                string qForzaSafe = @"SET NOCOUNT ON;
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
        IF OBJECT_ID(QUOTENAME(@dbName) + '.[dbo].[Businesses]', 'U') IS NOT NULL
           AND (OBJECT_ID(QUOTENAME(@dbName) + '.[dbo].[Products]', 'U') IS NOT NULL
                OR OBJECT_ID(QUOTENAME(@dbName) + '.[dbo].[BranchWarehouses]', 'U') IS NOT NULL)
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

                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(qForzaSafe);
                if (dt == null || dt.Rows.Count == 0)
                {
                    dt = SqlIslemleri.VerileriTabloyaDoldur("SELECT name AS ACIKLAMA, database_id AS IND FROM sys.databases WHERE state_desc = 'ONLINE' AND name NOT IN ('master','tempdb','model','msdb') ORDER BY name");
                }
                comboBox1.DisplayMember = "ACIKLAMA";
                comboBox1.ValueMember = "IND";
                comboBox1.DataSource = dt;

                // Vega veritabanları (TBLFIRMA tablosu içeren)
                string qVegaSafe = @"SET NOCOUNT ON;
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
        IF OBJECT_ID(QUOTENAME(@dbNameV) + '.[dbo].[TBLFIRMA]', 'U') IS NOT NULL AND OBJECT_ID(QUOTENAME(@dbNameV) + '.[dbo].[TBLDONEM]', 'U') IS NOT NULL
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

                DataTable dt1 = SqlIslemleri.VerileriTabloyaDoldur(qVegaSafe);
                if (dt1 == null || dt1.Rows.Count == 0)
                {
                    dt1 = SqlIslemleri.VerileriTabloyaDoldur("SELECT name AS ACIKLAMA, database_id AS IND FROM sys.databases WHERE state_desc = 'ONLINE' AND name NOT IN ('master','tempdb','model','msdb') ORDER BY name");
                }
                comboBox2.DisplayMember = "ACIKLAMA";
                comboBox2.ValueMember = "IND";
                comboBox2.DataSource = dt1;

                try
                {
                    SqlAyarForm.UdlAyar ayar = SqlAyarForm.UdlOku();
                    if (ayar != null && !string.IsNullOrEmpty(ayar.Veritabani))
                    {
                        int idx = comboBox2.FindStringExact(ayar.Veritabani);
                        if (idx >= 0)
                            comboBox2.SelectedIndex = idx;
                    }
                    if (comboBox1.SelectedIndex < 0 && comboBox1.Items.Count > 0)
                    {
                        int fIdx = comboBox1.FindString("FORZA");
                        if (fIdx >= 0)
                            comboBox1.SelectedIndex = fIdx;
                        else
                            comboBox1.SelectedIndex = 0;
                    }
                }
                catch { }

                GuncelleKpiDbBilgileri();
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "SqlHata");
                LogEkle("Veritabanı listesi alınamadı: " + ex.Message, Color.FromArgb(220, 38, 38));
            }
        }

        private void GuncelleKpiDbBilgileri()
        {
            try
            {
                if (lblKpiVegaDb != null)
                {
                    lblKpiVegaDb.Text = string.IsNullOrEmpty(comboBox2.Text) ? "(Vega Db)" : comboBox2.Text;
                }
                if (lblKpiForzaDb != null)
                {
                    if (rbAktarimServis != null && rbAktarimServis.Checked)
                    {
                        lblKpiForzaDb.Text = "🌐 Web API (Aktif)";
                    }
                    else
                    {
                        lblKpiForzaDb.Text = string.IsNullOrEmpty(comboBox1.Text) ? "(Db Seçilmedi)" : comboBox1.Text;
                    }
                }
            }
            catch { }
        }

        #region Forza Web API Entegrasyonu & Test Paneli

        private void rbAktarimServis_CheckedChanged(object sender, EventArgs e)
        {
            GuncelleAktarimYoluArayuz();
        }

        private void rbAktarimSql_CheckedChanged(object sender, EventArgs e)
        {
            GuncelleAktarimYoluArayuz();
        }

        private void GuncelleAktarimYoluArayuz()
        {
            try
            {
                if (rbAktarimServis != null && rbAktarimServis.Checked)
                {
                    if (lblKpi3Title != null) lblKpi3Title.Text = "HEDEF FORZA SERVİSİ";
                    if (lblKpiForzaDb != null) lblKpiForzaDb.Text = "🌐 Web API (Aktif)";
                    if (pnlKpi3Bar != null) pnlKpi3Bar.BackColor = Color.FromArgb(79, 70, 229);
                    if (button4 != null) button4.Text = "🚀  Web Servis ile Aktar";
                    // API modunda Forza veritabanı seçimi kullanılmaz; Forza firma listesi API'den gelir
                    if (comboBox1 != null) comboBox1.Enabled = false;
                    if (label4 != null) label4.Text = "Forza API:";
                    if (comboBox5 != null && !_otomatikAktarimModu) ApiFirmalariYukle(false);
                }
                else
                {
                    if (lblKpi3Title != null) lblKpi3Title.Text = "HEDEF FORZA DB";
                    if (lblKpiForzaDb != null) lblKpiForzaDb.Text = string.IsNullOrEmpty(comboBox1.Text) ? "(Db Seçilmedi)" : comboBox1.Text;
                    if (pnlKpi3Bar != null) pnlKpi3Bar.BackColor = Color.FromArgb(59, 130, 246);
                    if (button4 != null) button4.Text = "🚀  SQL ile Aktar";
                    if (comboBox1 != null) comboBox1.Enabled = true;
                    if (label4 != null) label4.Text = "Forza Db:";
                }
            }
            catch { }
        }

        private Dictionary<string, EndpointTemplate> _apiTemplates;

        private void InitializeApiTab()
        {
            try
            {
                _apiTemplates = ForzaApiClient.GetPostmanTemplates();
                cmbApiTemplates.Items.Clear();
                foreach (var key in _apiTemplates.Keys)
                {
                    cmbApiTemplates.Items.Add(key);
                }
                if (cmbApiTemplates.Items.Count > 1)
                {
                    cmbApiTemplates.SelectedIndex = 1; // 2. Depo Ekle (Warehouses Add)
                }
                else if (cmbApiTemplates.Items.Count > 0)
                {
                    cmbApiTemplates.SelectedIndex = 0;
                }

                if (cmbApiMethod.Items.Count > 0 && cmbApiMethod.SelectedIndex < 0)
                    cmbApiMethod.SelectedIndex = 0; // POST

                // AppSettings'te kayıtlı Forza API ayarları varsa yükle
                string savedUrl = ConfigurationManager.AppSettings.Get("ForzaApiUrl");
                if (!string.IsNullOrEmpty(savedUrl)) txtApiUrl.Text = savedUrl;

                string savedUser = ConfigurationManager.AppSettings.Get("ForzaApiUser");
                if (!string.IsNullOrEmpty(savedUser)) txtApiUser.Text = savedUser;

                string savedPass = ConfigurationManager.AppSettings.Get("ForzaApiPass");
                if (!string.IsNullOrEmpty(savedPass)) txtApiPass.Text = savedPass;
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "ApiTabHata");
            }
        }

        private void cmbApiTemplates_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                string selectedKey = cmbApiTemplates.SelectedItem as string;
                if (selectedKey != null && _apiTemplates != null && _apiTemplates.ContainsKey(selectedKey))
                {
                    var tpl = _apiTemplates[selectedKey];
                    txtApiEndpoint.Text = tpl.Endpoint;
                    int mIdx = cmbApiMethod.FindStringExact(tpl.Method);
                    if (mIdx >= 0)
                        cmbApiMethod.SelectedIndex = mIdx;
                    txtApiRequestBody.Text = tpl.Payload;
                }
            }
            catch { }
        }

        private void btnApiLogin_Click(object sender, EventArgs e)
        {
            try
            {
                lblApiStatus.Text = "⏳ Bağlanılıyor...";
                lblApiStatus.BackColor = Color.FromArgb(254, 240, 138);
                lblApiStatus.ForeColor = Color.FromArgb(133, 77, 14);
                lblApiStatus.Refresh();

                var client = ForzaApiClient.Instance;
                var res = client.Login(txtApiUrl.Text, txtApiUser.Text, txtApiPass.Text);

                if (res.Success)
                {
                    lblApiStatus.Text = string.Format("🟢 Bağlandı ({0} ms)", res.ElapsedMilliseconds);
                    lblApiStatus.BackColor = Color.FromArgb(220, 252, 231);
                    lblApiStatus.ForeColor = Color.FromArgb(22, 101, 52);
                    txtApiToken.Text = res.Token;

                    string expInfo = res.Expiration.HasValue ? res.Expiration.Value.ToString("yyyy-MM-dd HH:mm:ss") : "Belirtilmedi";
                    txtApiResponse.Text = string.Format("// GİRİŞ BAŞARILI (200 OK)\r\n// Token Bitiş: {0}\r\n// Süre: {1} ms\r\n\r\n{2}",
                        expInfo, res.ElapsedMilliseconds, res.RawResponse);
                    lblApiResponseStatus.Text = string.Format("Durum: ✅ 200 OK | Giriş Başarılı | Süre: {0} ms", res.ElapsedMilliseconds);
                    lblApiResponseStatus.ForeColor = Color.FromArgb(22, 101, 52);

                    LogEkle(string.Format("Forza API girişi başarılı. Token alındı ({0} ms).", res.ElapsedMilliseconds), Color.FromArgb(22, 101, 52));
                }
                else
                {
                    lblApiStatus.Text = "🔴 Giriş Hatası";
                    lblApiStatus.BackColor = Color.FromArgb(254, 226, 226);
                    lblApiStatus.ForeColor = Color.FromArgb(185, 28, 28);
                    txtApiToken.Text = "";
                    txtApiResponse.Text = string.Format("// GİRİŞ BAŞARISIZ\r\n// Mesaj: {0}\r\n\r\n{1}", res.Message, res.RawResponse);
                    lblApiResponseStatus.Text = string.Format("Durum: ❌ {0} | Süre: {1} ms", res.Message, res.ElapsedMilliseconds);
                    lblApiResponseStatus.ForeColor = Color.FromArgb(185, 28, 28);

                    LogEkle(string.Format("Forza API giriş hatası: {0}", res.Message), Color.FromArgb(185, 28, 28));
                }
            }
            catch (Exception ex)
            {
                lblApiStatus.Text = "🔴 Hata: " + ex.Message;
                lblApiStatus.BackColor = Color.FromArgb(254, 226, 226);
                lblApiStatus.ForeColor = Color.FromArgb(185, 28, 28);
                txtApiResponse.Text = ex.ToString();
            }
        }

        private void btnApiSendPost_Click(object sender, EventArgs e)
        {
            try
            {
                string endpoint = (txtApiEndpoint.Text ?? "").Trim();
                string method = (cmbApiMethod.Text ?? "POST").Trim();
                string payload = txtApiRequestBody.Text;

                if (string.IsNullOrEmpty(endpoint))
                {
                    MessageBox.Show("Lütfen bir endpoint URL giriniz.", "Forza API", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                lblApiResponseStatus.Text = "⏳ İstek gönderiliyor...";
                lblApiResponseStatus.ForeColor = Color.FromArgb(79, 70, 229);
                lblApiResponseStatus.Refresh();

                var client = ForzaApiClient.Instance;
                client.BaseUrl = ForzaApiClient.NormalizeUrl(txtApiUrl.Text);
                client.Username = txtApiUser.Text.Trim();
                client.Password = txtApiPass.Text.Trim();

                var resp = client.Send(endpoint, method, payload);

                if (resp.Success)
                {
                    lblApiResponseStatus.Text = string.Format("Durum: ✅ HTTP {0} {1} | Süre: {2} ms", resp.StatusCode, resp.StatusDescription, resp.ElapsedMilliseconds);
                    lblApiResponseStatus.ForeColor = Color.FromArgb(22, 101, 52);
                    LogEkle(string.Format("Forza API isteği başarılı: {0} {1} ({2} ms)", method, endpoint, resp.ElapsedMilliseconds), Color.FromArgb(22, 101, 52));
                }
                else
                {
                    lblApiResponseStatus.Text = string.Format("Durum: ⚠️ HTTP {0} {1} | Süre: {2} ms", resp.StatusCode, resp.StatusDescription ?? resp.ErrorMessage, resp.ElapsedMilliseconds);
                    lblApiResponseStatus.ForeColor = Color.FromArgb(185, 28, 28);
                    LogEkle(string.Format("Forza API yanıt hatası: HTTP {0} {1}", resp.StatusCode, resp.StatusDescription ?? resp.ErrorMessage), Color.FromArgb(185, 28, 28));
                }

                txtApiResponse.Text = resp.GetFormattedJson();
            }
            catch (Exception ex)
            {
                lblApiResponseStatus.Text = "Durum: ❌ Hata: " + ex.Message;
                lblApiResponseStatus.ForeColor = Color.FromArgb(185, 28, 28);
                txtApiResponse.Text = ex.ToString();
            }
        }

        private void btnApiFormatJson_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtApiRequestBody.Text)) return;
                var parsed = JsonConvert.DeserializeObject(txtApiRequestBody.Text);
                txtApiRequestBody.Text = JsonConvert.SerializeObject(parsed, Formatting.Indented);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Geçersiz JSON formatı: " + ex.Message, "JSON Formatlama", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void btnApiClearRequest_Click(object sender, EventArgs e)
        {
            txtApiRequestBody.Clear();
        }

        private void btnApiCopyResponse_Click(object sender, EventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(txtApiResponse.Text))
                {
                    Clipboard.SetText(txtApiResponse.Text);
                    MessageBox.Show("API yanıtı panoya kopyalandı.", "Forza API", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch { }
        }

        private void btnApiClearResponse_Click(object sender, EventArgs e)
        {
            txtApiResponse.Clear();
            lblApiResponseStatus.Text = "Durum: Temizlendi";
            lblApiResponseStatus.ForeColor = Color.FromArgb(100, 116, 139);
        }

        private void btnApiCopyToken_Click(object sender, EventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(txtApiToken.Text))
                {
                    Clipboard.SetText(txtApiToken.Text);
                    MessageBox.Show("Bearer Token panoya kopyalandı.", "Forza API", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch { }
        }

        /// <summary>
        /// Depo verisini doğrudan SQL yerine Forza Web API (/api/Warehouses/add) üzerinden gönderir
        /// </summary>
        public bool DepoAktarApi(string depoKodu, string depoAdi, string adres)
        {
            try
            {
                var payloadObj = new
                {
                    name = depoAdi ?? depoKodu,
                    groupCode = "1",
                    address = adres ?? "",
                    status = true
                };
                string json = JsonConvert.SerializeObject(payloadObj);
                var resp = ForzaApiClient.Instance.Post("/api/Warehouses/add", json);
                WriteLog("API Depo Aktarım: " + resp.StatusCode + " - " + resp.ResponseBody, "DepolarLog");
                return resp.Success;
            }
            catch (Exception ex)
            {
                WriteLog("API Depo Hata: " + ex.ToString(), "DepolarLog");
                return false;
            }
        }

        /// <summary>
        /// Cari verisini doğrudan SQL yerine Forza Web API (/api/Customers/add) üzerinden gönderir
        /// </summary>
        public bool CariAktarApi(string cariKodu, string cariUnvan, string vergiDairesi, string vergiNo, string telefon, string email, string adres)
        {
            try
            {
                var payloadObj = new
                {
                    Name = cariUnvan,
                    ShortName = cariUnvan != null && cariUnvan.Length > 20 ? cariUnvan.Substring(0, 20) : cariUnvan,
                    CustomerNumber = cariKodu,
                    TaxOffice = vergiDairesi ?? "",
                    Vkn = vergiNo ?? "",
                    Phone = telefon ?? "",
                    Email = email ?? "",
                    IsCompany = true
                };
                string json = JsonConvert.SerializeObject(payloadObj);
                var resp = ForzaApiClient.Instance.Post("/api/Customers/add", json);
                WriteLog("API Cari Aktarım: " + resp.StatusCode + " - " + resp.ResponseBody, "CarilerLog");
                return resp.Success;
            }
            catch (Exception ex)
            {
                WriteLog("API Cari Hata: " + ex.ToString(), "CarilerLog");
                return false;
            }
        }

        /// <summary>
        /// Stok verisini doğrudan SQL yerine Forza Web API (/api/Products/add) üzerinden gönderir
        /// </summary>
        public bool StokAktarApi(string stokKodu, string stokAdi, double kdvOrani)
        {
            try
            {
                var payloadObj = new
                {
                    code = stokKodu,
                    name = stokAdi,
                    shortName = stokAdi != null && stokAdi.Length > 20 ? stokAdi.Substring(0, 20) : stokAdi,
                    typeNo = 1,
                    isInventoryTrack = true,
                    valueAddedTaxRate = kdvOrani,
                    purchaseValueAddedTaxRate = kdvOrani
                };
                string json = JsonConvert.SerializeObject(payloadObj);
                var resp = ForzaApiClient.Instance.Post("/api/Products/add", json);
                WriteLog("API Stok Aktarım: " + resp.StatusCode + " - " + resp.ResponseBody, "StoklarLog");
                return resp.Success;
            }
            catch (Exception ex)
            {
                WriteLog("API Stok Hata: " + ex.ToString(), "StoklarLog");
                return false;
            }
        }

        #endregion

        private void buttonSqlAyar_Click(object sender, EventArgs e)
        {
            using (SqlAyarForm frm = new SqlAyarForm())
            {
                if (frm.ShowDialog(this) == DialogResult.OK)
                {
                    bağlan();
                    SqlBilgisiniGuncelle();
                    VeritabanlariniDoldur();
                }
            }
        }

        private void label10_Click(object sender, EventArgs e)
        {
            buttonSqlAyar_Click(sender, e);
        }


        void tokenal()
        {
            int toplammiktar;
            string _özellik;
            string SiparisBelgeno;
            string kontrol;
            string kontrol1;
            string _result;
            WebClient wc = new WebClient();
            wc.Encoding = Encoding.UTF8;
            wc.Encoding = UTF8Encoding.UTF8;

            dateTimePicker1.Value = DateTime.Now;


            String strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("dd-MM-yyyy");

            DateTime dt1 = Convert.ToDateTime(strStartDate);

            Int32 timeStamp1 = (Int32)(dt1.Subtract(new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc))).TotalSeconds;


        }

        public DataSet SorguCalistir(string query)
        {
            string yazi;

            yazi = _sqlstr;
            SqlConnection con = new SqlConnection(yazi.Replace("\\", ""));
            con.Open();
            SqlDataAdapter da = new SqlDataAdapter(query, con);
            da.SelectCommand.ExecuteNonQuery();
            DataSet dt = new DataSet();
            da.Fill(dt);
            return dt;
        }


        private void notifyIcon2_MouseDoubleClick(object sender, MouseEventArgs e)
        {

        }

        private void Form1_Resize(object sender, EventArgs e)
        {



        }

        private void notifyIcon1_MouseDoubleClick(object sender, MouseEventArgs e)
        {

        }

        private void exitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            System.Environment.Exit(0);
        }

        private void notifyIcon1_MouseDoubleClick_1(object sender, MouseEventArgs e)
        {

        }

        private void menuStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {

        }

        private void timer1_Tick(object sender, EventArgs e)
        {

            try


            {

            }

            catch (Exception ex)
            {





            }
        }


        public void WriteLog(string strLog, string dosya)
        {
            try
            {
                StreamWriter log;
                FileStream fileStream = null;
                DirectoryInfo logDirInfo = null;
                FileInfo logFileInfo;

                string anaKlasor = !string.IsNullOrEmpty(_oturumLogKlasoru) && Directory.Exists(_oturumLogKlasoru)
                    ? _oturumLogKlasoru
                    : Path.Combine(Application.StartupPath, "Loglar", string.IsNullOrEmpty(value) ? "" : value.Replace("|", "_").Trim());

                string dosyaAdi = (dosya ?? "Genel").Replace("/", "_").Replace("\\", "_") + ".txt";
                string logFilePath = Path.Combine(anaKlasor, dosyaAdi);

                logFileInfo = new FileInfo(logFilePath);
                logDirInfo = logFileInfo.Directory;
                if (logDirInfo != null && !logDirInfo.Exists) logDirInfo.Create();

                if (!logFileInfo.Exists)
                {
                    fileStream = logFileInfo.Create();
                }
                else
                {
                    fileStream = new FileStream(logFilePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                }
                log = new StreamWriter(fileStream, Encoding.UTF8);
                log.WriteLine("----------------------------------------");
                log.WriteLine(System.DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss.fff"));
                log.WriteLine(strLog);
                log.WriteLine("----------------------------------------");
                log.Close();
            }
            catch { }
        }

        private void button2_Click(object sender, EventArgs e)
        {

            System.Environment.Exit(0);
        }

        private void button1_Click(object sender, EventArgs e)
        {





        }

        void NotifyBildirim(string baslik, string mesaj)
        {

        }
        public static String GetTimestamp(DateTime value)
        {
            return value.ToString("yyyyMMddHHmmssffff");
        }
        //  ...later on in the code







        private void button5_Click(object sender, EventArgs e)
        {


            string json = @"
                {
                  ""grant_type"": ""password"",
                  ""username"": ""kasa"",
                  ""password"": ""81dc9bdb52d04dc20036dbd8313ed055""
                }";

            _Link = ConfigurationManager.AppSettings.Get("WebServis");
            string jsonText = json;

            _Link = _Link.ToString() + "/token/get-json";
            WriteLog(_Link, "NcrLog");

            WriteLog(json, "NcrLog");

            Uri url = new Uri(_Link);
            using (var client = new WebClient())
            {


                client.Encoding = Encoding.UTF8;
                client.Encoding = UTF8Encoding.UTF8;

                ServicePointManager.Expect100Continue = true;
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;

                client.Headers.Add("accept", "application/json");
                client.Headers.Add("content-type", "application/json-patch+json");


                string responseFromServer = client.UploadString(_Link, "POST", json);
                label1.Text = responseFromServer;

                TokenJson.RootTokenJson RootJsonClass = JsonConvert.DeserializeObject<TokenJson.RootTokenJson>(label1.Text);
                _token = RootJsonClass.token;
                label1.Text = RootJsonClass.token;
                WriteLog(responseFromServer, "NcrLog");

            }


        }


        void depolar(string firma, string donem)
        {

            try
            {
                if (rbAktarimServis != null && rbAktarimServis.Checked)
                {
                    string depoSql = "SELECT DEPOKODU AS KOD, ISNULL(CAST(ADRES AS NVARCHAR(300)),'') AS ADRES, ISNULL(STATUS,1) AS STATUS FROM " + comboBox2.Text + ".." + firma + "TBLDEPOLAR WHERE LEN(DEPOKODU)>0";
                    DataTable depoTablo = SqlIslemleri.VerileriTabloyaDoldur(depoSql);
                    ApiAktarimSonuc depoSonuc = ApiAktarimciOlustur().DepoAktar(depoTablo, checkBox1 != null && checkBox1.Checked);
                    ApiAdimSonucu("Depolar", "Depo", depoSonuc);
                    return;
                }

                string _sqlkodu = "SELECT DEPOKODU AS KOD,DEPOKODU AS DEPOADI,ISNULL(STATUS,1) AS STATUS FROM " + comboBox2.Text + ".." + firma + "TBLDEPOLAR WHERE LEN(DEPOKODU)>0 ";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);
                /*WriteLog(jsonString, "DepolarLog");*/
                progressBar1.Maximum = TanimRootClass.Succes.Count();

                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;
                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Warehouses] WHERE  [Name]='" + TanimRootClass.Succes[i].KOD + "'");
                    switch (_ks)
                    {
                        case "0":
                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[Warehouses] ([Name],[GroupCode],[Address],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) select DEPOKODU,1,ADRES,ISNULL(STATUS,1),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE() FROM " + comboBox2.Text + ".." + firma + "TBLDEPOLAR WHERE DEPOKODU='" + TanimRootClass.Succes[i].KOD + "'");
                            WriteLog(_kod, "DepolarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);

                            switch (checkBox1.Checked)
                            {
                                case true:
                                    _ks = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Warehouses] WHERE  [Name]='" + TanimRootClass.Succes[i].KOD + "'");
                                    __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                    _kod = ("INSERT INTO    [" + comboBox1.Text + "].[dbo].[BusinessWarehouses] ([BusinessId],[WarehouseId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])  SELECT '" + __firmaind + "','" + _ks + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1");
                                    WriteLog(_kod, "DepolarLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                    break;
                                default:
                                    break;
                            }




                            break;
                        default:
                            break;
                    }

                }
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "SerVisHataLog");
                HataKaydet(ex);

                WriteLog(ex.ToString(), "DepolarLog");

            }



        }

        void StokDevir(string firma, string donem, string Tip)
        {
            string _number;
            try
            {
                bool belgelerSeciliStok = (checkedListBox1 != null && checkedListBox1.CheckedItems.Contains("Belgeler")); string devirGunSonu = belgelerSeciliStok ? Convert.ToDateTime(this.dateTimePicker1.Value).Date.AddSeconds(-1).ToString("yyyy-MM-dd HH:mm:ss") : Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd 23:59:59");
                string devirTarihSaat = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd HH:mm:ss");
                string devirGun = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy.MM.dd");
                string belgeTipId = (Tip == "32") ? __stokdevirgiris : __stokdevircikis;
                string tipEtiket = (Tip == "32") ? "Giriş" : "Çıkış";
                string isInputBit = (Tip == "32") ? "1" : "0";
                string numPrefix = (Tip == "32") ? ("SDGF" + Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy") + "_") : ("SDCF" + Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy") + "_");
                string havingKosul = (Tip == "32") ? "HAVING SUM(ENVANTER) > 0" : "HAVING SUM(ENVANTER) < 0";
                string qtyExpr = (Tip == "32") ? "SUM(ENVANTER)" : "ABS(SUM(ENVANTER))";

                if (string.IsNullOrEmpty(belgeTipId))
                {
                    LogEkle(string.Format("  ⚠️ [SQL] Forza'da Stok Devir {0} belge tipi (JoinType=76) bulunamadı!", tipEtiket), Color.FromArgb(185, 28, 28));
                    return;
                }

                string devirCariId = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Customers] WHERE ([CustomerNumber]='DEVİR' OR [CustomerNumber]='DEVIR' OR [Name]='DEVİR')");
                string devirCariAdiSql = "NULL";
                if (string.IsNullOrEmpty(devirCariId))
                {
                    devirCariId = "00000000-0000-0000-0000-000000000000";
                }
                else
                {
                    devirCariAdiSql = "'DEVİR'";
                }

                if (string.IsNullOrEmpty(__parabirimi))
                    __parabirimi = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[CurrencyUnits] WHERE Code='TRY' OR Name='TRY'");

                string depoEnvTabloVar = SqlIslemleri.TekVeriOku("SELECT CASE WHEN OBJECT_ID('[" + comboBox2.Text + "].[dbo].[" + firma + donem + "TBLDEPOENVANTER]', 'U') IS NOT NULL THEN '1' ELSE '0' END");
                string depoEnvSayi = (depoEnvTabloVar == "1")
                    ? SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM [" + comboBox2.Text + "]..[" + firma + donem + "TBLDEPOENVANTER] WHERE TARIH <= '" + devirGunSonu + "'")
                    : "0";
                bool depoEnvKullan = (depoEnvTabloVar == "1" && depoEnvSayi != "0" && !string.IsNullOrEmpty(depoEnvSayi));

                string hareketTabloSql = depoEnvKullan
                    ? ("[" + comboBox2.Text + "]..[" + firma + donem + "TBLDEPOENVANTER] AS HR")
                    : ("(SELECT STOKNO, DEPO, TARIH, (ISNULL(GIREN,0) - ISNULL(CIKAN,0)) AS ENVANTER FROM [" + comboBox2.Text + "]..[" + firma + donem + "TBLSTOKHAREKETLERI]) AS HR");

                string _sqlkodu = "SELECT DEPOKODU AS KOD, ISNULL(DEPOADI, DEPOKODU) AS DEPOADI, ISNULL(STATUS,1) AS STATUS FROM [" + comboBox2.Text + "]..[" + firma + "TBLDEPOLAR]";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + JsonConvert.SerializeObject(dt) + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);

                int toplamAktarilanKalem = 0;
                int toplamBelge = 0;
                progressBar1.Maximum = TanimRootClass.Succes.Count > 0 ? TanimRootClass.Succes.Count : 1;

                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;
                    string depoKodu = (TanimRootClass.Succes[i].KOD ?? "").Trim();
                    if (string.IsNullOrEmpty(depoKodu)) continue;

                    // Bu depoda devir bakiyesi veren stok sayisini ve Forza'da eksik olan stok sayisini kontrol et
                    string vegaKalemSayisiStr = SqlIslemleri.TekVeriOku(
                        "SELECT COUNT(*) FROM (" +
                        "SELECT REPLACE(ST.STOKKODU,CHAR(39),'') AS KOD " +
                        "FROM [" + comboBox2.Text + "]..[" + firma + "TBLSTOKLAR] AS ST " +
                        "INNER JOIN " + hareketTabloSql + " ON HR.STOKNO = ST.IND " +
                        "LEFT JOIN [" + comboBox2.Text + "]..[" + firma + "TBLDEPOLAR] AS DEP ON DEP.IND = HR.DEPO " +
                        "WHERE HR.TARIH <= '" + devirGunSonu + "' AND ST.STOKTIPI NOT IN (100,35,29,30,31,24) AND ISNULL(DEP.DEPOKODU,'MERKEZ') = '" + depoKodu + "' " +
                        "GROUP BY REPLACE(ST.STOKKODU,CHAR(39),'') " + havingKosul + ") AS T");

                    int vegaKalemSayisi = 0;
                    int.TryParse(vegaKalemSayisiStr, out vegaKalemSayisi);
                    if (vegaKalemSayisi <= 0)
                        continue; // Bu depoda bu yonde (pozitif/negatif) stok devri yok -> bos baslik olusturma!

                    // Depo Forza'da var mi kontrol et; yoksa otomatik olustur ki devir sessizce atlanmasin
                    _ks = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Warehouses] WHERE Status=1 AND [Name]='" + depoKodu + "'");
                    if (string.IsNullOrEmpty(_ks))
                    {
                        string otomatikDepoSql = "INSERT INTO [" + comboBox1.Text + "]..[Warehouses] ([Name],[GroupCode],[Address],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[IsActive]) VALUES ('" + depoKodu + "','1','','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,1)";
                        SqlIslemleri.InsertUpdateDeleteYap(otomatikDepoSql);
                        _ks = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Warehouses] WHERE Status=1 AND [Name]='" + depoKodu + "'");
                        if (!string.IsNullOrEmpty(_ks))
                        {
                            LogEkle(string.Format("  ℹ️ [SQL] '{0}' deposu Forza'da yoktu, devir için otomatik oluşturuldu.", depoKodu), Color.FromArgb(30, 64, 175));
                        }
                        else
                        {
                            LogEkle(string.Format("  ⚠️ [SQL] '{0}' deposu Forza'da bulunamadı ({1} kalem devir atlandı). Önce 'Depolar' modülünü aktarınız.", depoKodu, vegaKalemSayisi), Color.FromArgb(180, 83, 9));
                            continue;
                        }
                    }

                    // Ayni isletme + depo + belge tipi icin daha once aktarilmis aktif StokDevir fisi varsa mukerrer olusturma
                    string mevcutDevirSayisi = SqlIslemleri.TekVeriOku(
                        "SELECT COUNT(DISTINCT D.Id) FROM [" + comboBox1.Text + "]..[Documents] D " +
                        "INNER JOIN [" + comboBox1.Text + "]..[DocumentDetails] DD ON DD.VoucherId = D.Id AND DD.Status = 1 " +
                        "WHERE D.Status = 1 AND D.DocumentTypeId = '" + belgeTipId + "' AND D.BusinessId = '" + __firmaind + "' " +
                        "AND D.SpecialCode1 = 'StokDevir' AND DD.WarehouseId = '" + _ks + "' AND CONVERT(nvarchar(10), D.Date, 102) = '" + devirGun + "'");
                    if (mevcutDevirSayisi != "0" && !string.IsNullOrEmpty(mevcutDevirSayisi))
                    {
                        LogEkle(string.Format("  ℹ️ [SQL] '{0}' deposu için ({1}) Stok Devir {2} fişi zaten mevcut, mükerrer kayıt atlandı.", depoKodu, this.dateTimePicker1.Value.ToString("dd.MM.yyyy"), tipEtiket), Color.FromArgb(100, 116, 139));
                        continue;
                    }

                    // Forza'da eslesen stok sayisi kontrolu
                    string eslesenKalemStr = SqlIslemleri.TekVeriOku(
                        "SELECT COUNT(*) FROM (" +
                        "SELECT REPLACE(ST.STOKKODU,CHAR(39),'') AS KOD " +
                        "FROM [" + comboBox2.Text + "]..[" + firma + "TBLSTOKLAR] AS ST " +
                        "INNER JOIN " + hareketTabloSql + " ON HR.STOKNO = ST.IND " +
                        "LEFT JOIN [" + comboBox2.Text + "]..[" + firma + "TBLDEPOLAR] AS DEP ON DEP.IND = HR.DEPO " +
                        "WHERE (SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Products] WHERE Status=1 AND Code=REPLACE(ST.STOKKODU,CHAR(39),'')) IS NOT NULL " +
                        "AND HR.TARIH <= '" + devirGunSonu + "' AND ST.STOKTIPI NOT IN (100,35,29,30,31,24) AND ISNULL(DEP.DEPOKODU,'MERKEZ') = '" + depoKodu + "' " +
                        "GROUP BY REPLACE(ST.STOKKODU,CHAR(39),'') " + havingKosul + ") AS T");

                    int eslesenKalem = 0;
                    int.TryParse(eslesenKalemStr, out eslesenKalem);
                    if (eslesenKalem < vegaKalemSayisi)
                    {
                        LogEkle(string.Format("  ⚠️ [SQL] '{0}' deposunda {1} stok kartı henüz Forza'da kayıtlı olmadığı için atlandı (Önce 'Stoklar' modülünü aktarınız).", depoKodu, vegaKalemSayisi - eslesenKalem), Color.FromArgb(180, 83, 9));
                    }
                    if (eslesenKalem <= 0)
                        continue;

                    _number = SqlIslemleri.TekVeriOku("SELECT '" + numPrefix + "' + CAST(COUNT(*)+1 AS nvarchar(100)) FROM [" + comboBox1.Text + "]..[Documents] WHERE DocumentTypeId='" + belgeTipId + "'");
                    _kod = "INSERT INTO [" + comboBox1.Text + "]..[Documents] ([DocumentTypeId],[Number],[Date],[CustomerId],[CustomerAddressId],[CustomerName],[BranchId],[CashierId],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[SubDiscount1],[SubDiscount2],[SubDiscount3],[SubDiscount4],[SubTotal],[RowDiscountTotal],[SubDiscountTotal],[DiscountTotal],[MidTotal],[SpecialCommunicationTaxTotal],[ExciseTaxTotal],[ValueAddedTaxTotal],[ValueAddedTaxDiscount],[GrandTotal],[SpecialExpenseAmountTotal],[SpecialDiscountAmountTotal],[IsEWaybill],[EWaybillAlias],[EWaybillId],[EWaybillStatus],[EWaybillDescription],[IsEBill],[EBillAlias],[EBillId],[EBillStatus],[EBillDescription],[IsETrade],[ETradeId],[ETradeStatus],[ETradeDescription],[BusinessId],[EBillType],[DocumentDescription],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IntegrationStatusType],[EBillResponseId],[EBillResponse],[EBillResponseMessage],[EWaybillResponseId],[EWaybillResponse],[EWaybillResponseMessage],[ETradeResponseId],[ETradeResponse],[ETradeResponseMessage],[WarehouseTransactionId],[EBillScenario],[EArchiveDeliveryType],[IsLocked],[IsPrinted],[IsWriteToStock],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[AdditionalTaxTotal],[DeductedTotal],[IsOpen]) " +
                        "SELECT '" + belgeTipId + "','" + _number + "','" + devirTarihSaat + "','" + devirCariId + "','00000000-0000-0000-0000-000000000000'," + devirCariAdiSql + ",'" + __subeind + "','" + __kasaind + "','00000000-0000-0000-0000-000000000000','" + _forzakullaniciind + "','StokDevir','" + depoKodu + "',NULL,NULL,NULL,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,NULL,'00000000-0000-0000-0000-000000000000',1,'',0,'','00000000-0000-0000-0000-000000000000',1,'',0,'',1,'','" + __firmaind + "','',NULL,'" + __parabirimi + "',0,1,2,'00000000-0000-0000-0000-000000000000',0,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000',0,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000',1,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000','','',NULL,0,1,0,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,NULL,NULL,NULL";
                    WriteLog(_kod, "StokDevirLog");
                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                    __forzaindmax = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Documents] WHERE Number='" + _number + "' AND DocumentTypeId='" + belgeTipId + "' ORDER BY CreatedAt DESC");
                    if (string.IsNullOrEmpty(__forzaindmax))
                        __forzaindmax = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Documents] ORDER BY CreatedAt DESC");

                    string productIdSubSql = "(SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Products] WHERE Status=1 AND Code=REPLACE(ST.STOKKODU,CHAR(39),''))";
                    string productUnitIdSubSql = "COALESCE(" +
                        "(SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[ProductUnits] AS tt WHERE tt.Status=1 AND tt.ProductId=" + productIdSubSql + " AND tt.UnitId=(SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Units] WHERE Name=ISNULL(BR.BIRIMADI,'ADET')))," +
                        "(SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[ProductUnits] AS tt WHERE tt.Status=1 AND tt.ProductId=" + productIdSubSql + " ORDER BY tt.IsMainUnit DESC, tt.CreatedAt ASC))";

                    _kod = "INSERT INTO [" + comboBox1.Text + "].[dbo].[DocumentDetails] ([VoucherId],[WaybillId],[BillId],[RowNumber],[ProductType],[ProductId],[ParentId],[ProductName],[Description1],[Description2],[Quantity],[ProductUnitId],[PurchasePrice],[ValueAddedTaxFreePrice],[ValueAddedTaxFreeAmount],[Discount1],[Discount2],[Discount3],[Discount4],[Discount5],[Discount6],[Discount7],[Discount8],[Discount9],[Discount10],[DiscountAmountTotal],[SubDiscountTotalOnRow],[DiscountedAmount],[SpecialCommunicationTaxRate],[SpecialCommunicationTaxAmount],[ExciseTaxRate],[ExciseTaxAmount],[ValueAddedTaxBase],[ValueAddedTaxRate],[ValueAddedTaxAmount],[ValueAddedTaxExemptionRateId],[ValueAddedTaxDiscount],[RowAmount],[SpecialExpenseAmount],[SpecialDiscountAmount],[CostAmount],[UnitCost],[UnitCostCode],[ProjectId],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[IsValueAddedTax],[ExemptionCode],[ApplyExemption],[NumberLine],[Maturity],[DeadLine],[IsWithholding],[WithholdingCode],[WithholdingRate],[WithholdingDescription],[WithholdingAmount],[GvsTopjRate],[KvsTopajRate],[ExchangeRegistrationRate],[RangeFundRate],[StampTaxRate],[OrderTransactionId],[QuantityMF],[QuantityGM],[PurchasePriceWithTax],[ExemptionInfo],[WarehouseTransactionState],[Cost],[CostWithVat],[CostCurrency],[CostCurrencyWithVat],[CostCurrencyRate],[CostCurrencyUnitId],[MergeId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ExciseTaxBase],[WarehouseId],[TargetWarehouseId]) " +
                        "SELECT '" + __forzaindmax + "','00000000-0000-0000-0000-000000000000','00000000-0000-0000-0000-000000000000'," +
                        "ROW_NUMBER() OVER (ORDER BY REPLACE(ST.STOKKODU,CHAR(39),'')),0," + productIdSubSql + ",'00000000-0000-0000-0000-000000000000',ST.MALINCINSI,'Stok Devir',''," +
                        qtyExpr + "," + productUnitIdSubSql + "," +
                        "ISNULL(NULLIF(ST.MALIYET,0), ISNULL(ST.ALISFIYATI,0)),ISNULL(NULLIF(ST.MALIYET,0), ISNULL(ST.ALISFIYATI,0)),0," +
                        "0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,ISNULL(BR.KDV,0),0,'00000000-0000-0000-0000-000000000000',0,0,0,0,0,0,NULL,'00000000-0000-0000-0000-000000000000','" + __parabirimi + "',0,'" + __parabirimi + "',0,1,1,0,NULL,0,ROW_NUMBER() OVER (ORDER BY REPLACE(ST.STOKKODU,CHAR(39),'')),'" + devirTarihSaat + "',NULL,0,'',0,'',0,0,0,0,0,0,NULL," +
                        qtyExpr + "," + qtyExpr + ",ISNULL(NULLIF(ST.MALIYET,0), ISNULL(ST.ALISFIYATI,0)),NULL,1,0,0,0,0,1,NULL,NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,NULL,'" + _ks + "','" + _ks + "' " +
                        "FROM [" + comboBox2.Text + "]..[" + firma + "TBLSTOKLAR] AS ST " +
                        "LEFT JOIN [" + comboBox2.Text + "]..[" + firma + "TBLBIRIMLEREX] AS BR ON ST.ANABIRIM = BR.IND " +
                        "INNER JOIN " + hareketTabloSql + " ON HR.STOKNO = ST.IND " +
                        "LEFT JOIN [" + comboBox2.Text + "]..[" + firma + "TBLDEPOLAR] AS DEP ON DEP.IND = HR.DEPO " +
                        "WHERE " + productIdSubSql + " IS NOT NULL AND " + productUnitIdSubSql + " IS NOT NULL " +
                        "AND HR.TARIH <= '" + devirGunSonu + "' AND ST.STOKTIPI NOT IN (100,35,29,30,31,24) AND ISNULL(DEP.DEPOKODU,'MERKEZ') = '" + depoKodu + "' " +
                        "GROUP BY REPLACE(ST.STOKKODU,CHAR(39),''), ISNULL(NULLIF(ST.MALIYET,0), ISNULL(ST.ALISFIYATI,0)), ST.MALINCINSI, BR.KDV, BR.BIRIMADI " + havingKosul;
                    WriteLog(_kod, "StokDevirLog");
                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                    _kod = "UPDATE [" + comboBox1.Text + "]..[DocumentDetails] SET " +
                        "ValueAddedTaxFreeAmount = Quantity * PurchasePrice, " +
                        "DiscountedAmount = Quantity * PurchasePrice, " +
                        "SpecialCommunicationTaxRate = 0, " +
                        "ValueAddedTaxRate = 0, " +
                        "ValueAddedTaxBase = Quantity * PurchasePrice, " +
                        "ValueAddedTaxAmount = 0, " +
                        "RowAmount = Quantity * PurchasePrice, " +
                        "CostAmount = Quantity * PurchasePrice, " +
                        "UnitCost = PurchasePrice, " +
                        "CurrencyUnitAmount = Quantity * PurchasePrice, " +
                        "ReportCurrencyUnitAmount = Quantity * PurchasePrice, " +
                        "Maturity = '" + devirTarihSaat + "', " +
                        "PurchasePriceWithTax = PurchasePrice " +
                        "WHERE VoucherId = '" + __forzaindmax + "'";
                    WriteLog(_kod, "StokDevirLog");
                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                    _kod = "UPDATE [" + comboBox1.Text + "]..[Documents] SET " +
                        "GrandTotal = ISNULL((SELECT SUM(RowAmount) FROM [" + comboBox1.Text + "]..[DocumentDetails] AS tt WHERE tt.VoucherId = Documents.Id), 0), " +
                        "CurrencyUnitAmount = ISNULL((SELECT SUM(RowAmount) FROM [" + comboBox1.Text + "]..[DocumentDetails] AS tt WHERE tt.VoucherId = Documents.Id), 0), " +
                        "SubTotal = ISNULL((SELECT SUM(ValueAddedTaxFreeAmount) FROM [" + comboBox1.Text + "]..[DocumentDetails] AS tt WHERE tt.VoucherId = Documents.Id), 0), " +
                        "MidTotal = ISNULL((SELECT SUM(ValueAddedTaxFreeAmount) FROM [" + comboBox1.Text + "]..[DocumentDetails] AS tt WHERE tt.VoucherId = Documents.Id), 0), " +
                        "ValueAddedTaxTotal = 0, RowDiscountTotal = 0, SubDiscountTotal = 0, DiscountTotal = 0, ExciseTaxTotal = 0, ValueAddedTaxDiscount = 0, SpecialCommunicationTaxTotal = 0 " +
                        "WHERE Id = '" + __forzaindmax + "'";
                    WriteLog(_kod, "StokDevirLog");
                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                    _kod = "INSERT INTO [" + comboBox1.Text + "]..[Inventories] ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price]) " +
                        "SELECT hr.ProductId, hr.Quantity, ISNULL((SELECT TOP 1 pu.UnitId FROM [" + comboBox1.Text + "]..[ProductUnits] pu WHERE pu.Id = hr.ProductUnitId), hr.ProductUnitId), 1, hr.Quantity, " + isInputBit + ", '" + _ks + "', '" + devirTarihSaat + "', " +
                        "ISNULL((SELECT TOP 1 pu.UnitId FROM [" + comboBox1.Text + "]..[ProductUnits] pu WHERE pu.Id = hr.ProductUnitId), hr.ProductUnitId), " +
                        "hr.VoucherId, hr.Id, hr.CreatedUserId, hr.CreatedAt, hr.UpdatedUserId, hr.UpdatedAt, hr.Status, hr.ProductUnitId, hr.Quantity, hr.PurchasePrice " +
                        "FROM [" + comboBox1.Text + "]..[DocumentDetails] AS hr WHERE hr.VoucherId = '" + __forzaindmax + "'";
                    WriteLog(_kod, "StokDevirLog");
                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                    _kod = "INSERT INTO [" + comboBox1.Text + "].[dbo].[UnitCostByDates] ([Date],[BusinessId],[WarehouseId],[ProductId],[Price],[BranchId],[UnitId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                        "SELECT Date, '" + __firmaind + "', WarehouseId, ProductId, Price, '" + __subeind + "', MainUnitId, CreatedUserId, CreatedAt, UpdatedUserId, UpdatedAt, Status " +
                        "FROM [" + comboBox1.Text + "]..[Inventories] WHERE DocumentId = '" + __forzaindmax + "'";
                    WriteLog(_kod, "StokDevirLog");
                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                    string eklenenStr = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM [" + comboBox1.Text + "]..[DocumentDetails] WHERE VoucherId = '" + __forzaindmax + "'");
                    int eklenenAdet = 0;
                    int.TryParse(eklenenStr, out eklenenAdet);
                    toplamAktarilanKalem += eklenenAdet;
                    toplamBelge++;
                    LogEkle(string.Format("  ✅ [SQL] Stok Devir {0} fişi oluşturuldu: Depo [{1}] - Fiş [{2}] ({3} kalem)", tipEtiket, depoKodu, _number, eklenenAdet), Color.FromArgb(22, 101, 52));
                }

                if (toplamBelge == 0)
                {
                    LogEkle(string.Format("  ℹ️ [SQL] Aktarılacak Stok Devir {0} bakiyesi bulunamadı.", tipEtiket), Color.FromArgb(100, 116, 139));
                }
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "SerVisHataLog");
                HataKaydet(ex);
                WriteLog(ex.ToString(), "StokDevirLog");
                LogEkle("  ⛔ [SQL] Stok Devir hatası: " + ex.Message, Color.FromArgb(185, 28, 28));
            }
        }


        void SeriNoStokDevir(string firma, string donem, string Tip)
        {
            string _number;
            try
            {
                String strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");
                if (checkedListBox1 != null && checkedListBox1.CheckedItems.Contains("Belgeler")) SeriNoBelgeyeBagla(firma, donem); string _seriFiltre = SeriNoDevirTarihFiltresi(firma, donem); string _seriKaynak = "(SELECT S.IND, S.SERINO, S.STOKNO, S.STOKTA, S.ACIKLAMA, S.GIRBELGETIPI AS GIRISBELGETIPI, ISNULL((SELECT TOP 1 H.DEPO FROM [" + comboBox2.Text + "]..[" + firma + donem + "TBLSTOKHAREKETLERI] H WHERE H.STOKNO=S.STOKNO AND H.LN=S.GIRBELGEIND), (SELECT TOP 1 IND FROM [" + comboBox2.Text + "]..[" + firma + "TBLDEPOLAR])) AS GIRISDEPOSU, ISNULL((SELECT TOP 1 H.DEPO FROM [" + comboBox2.Text + "]..[" + firma + donem + "TBLSTOKHAREKETLERI] H WHERE H.STOKNO=S.STOKNO AND H.LN=S.GIRBELGEIND), (SELECT TOP 1 IND FROM [" + comboBox2.Text + "]..[" + firma + "TBLDEPOLAR])) AS ALISDEPOSU FROM [" + comboBox2.Text + "]..[" + firma + donem + "TBLSERINUMARALARI] S" + _seriFiltre + ")";
                string _sqlkodu = "select ISNULL(DEPOKODU,'MERKEZ') AS KOD,ISNULL(DEPOKODU,'MERKEZ') AS DEPOADI,ISNULL(1,1) AS STATUS  from " + _seriKaynak + " AS HR LEFT JOIN [" + comboBox2.Text + "]..[" + firma + "TBLDEPOLAR] AS DEP ON DEP.IND=  CASE WHEN GIRISBELGETIPI='37' THEN GIRISDEPOSU ELSE ALISDEPOSU END where STOKTA='E' GROUP BY ISNULL(DEPOKODU,'MERKEZ')";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                if (dt == null || dt.Rows.Count == 0) return;
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);
                /*WriteLog(jsonString, "StokDevirLog");*/
                progressBar1.Maximum = TanimRootClass.Succes.Count();
                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;
                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Warehouses] WHERE  [Name]='" + TanimRootClass.Succes[i].KOD + "'");

                    switch (_ks)
                    {
                        case "0":
                            break;
                        default:


                            if (Tip == "32")
                            {
                                _number = SqlIslemleri.TekVeriOku("select 'SDFBG2024_'+CAST(COUNT(*)+1 AS nvarchar(100)) from " + comboBox1.Text + "..Documents WHERE DocumentTypeId='" + __stokdevirgiris + "' ");
                                _ks = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Warehouses] WHERE  [Name]='" + TanimRootClass.Succes[i].KOD + "'");
                                _kod = "INSERT INTO " + comboBox1.Text + "..Documents ([DocumentTypeId],[Number],[Date],[CustomerId],[CustomerAddressId],[CustomerName],[BranchId],[CashierId],[DocumentKindId],[UserId]  ,[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[SubDiscount1],[SubDiscount2],[SubDiscount3],[SubDiscount4],[SubTotal],[RowDiscountTotal],[SubDiscountTotal],[DiscountTotal],[MidTotal],[SpecialCommunicationTaxTotal],[ExciseTaxTotal],[ValueAddedTaxTotal],[ValueAddedTaxDiscount],[GrandTotal],[SpecialExpenseAmountTotal],[SpecialDiscountAmountTotal],[IsEWaybill],[EWaybillAlias],[EWaybillId],[EWaybillStatus],[EWaybillDescription],[IsEBill],[EBillAlias],[EBillId],[EBillStatus],[EBillDescription],[IsETrade],[ETradeId],[ETradeStatus],[ETradeDescription],[BusinessId],[EBillType],[DocumentDescription],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IntegrationStatusType],[EBillResponseId],[EBillResponse],[EBillResponseMessage],[EWaybillResponseId],[EWaybillResponse],[EWaybillResponseMessage],[ETradeResponseId],[ETradeResponse],[ETradeResponseMessage],[WarehouseTransactionId],[EBillScenario],[EArchiveDeliveryType],[IsLocked],[IsPrinted],[IsWriteToStock],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[AdditionalTaxTotal],[DeductedTotal],[IsOpen]) select '" + __stokdevirgiris + "','" + _number + "','" + strStartDate + "','AFE52AFF-71D4-43C9-A053-EADA7E14D928','00000000-0000-0000-0000-000000000000',NULL,'" + __subeind + "','" + __kasaind + "','00000000-0000-0000-0000-000000000000','" + _forzakullaniciind + "','StokDevir',NULL,NULL,NULL,NULL,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,NULL,'00000000-0000-0000-0000-000000000000',1,'',0,'','00000000-0000-0000-0000-000000000000',1,'',0,'',1,'','" + __firmaind + "','',NULL,'" + __parabirimi + "',0,NULL,2,'00000000-0000-0000-0000-000000000000',0,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000',0,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000',1,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000','','',NULL,0,1,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,NULL,NULL,NULL";

                                WriteLog(_kod, "SeriNoStokDevirLog");
                                SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                __forzaindmax = SqlIslemleri.TekVeriOku("SELECT Top 1 Id FROM " + comboBox1.Text + "..Documents Order By CreatedAt desc");


                                string _sqlkoduSeri = "SELECT * FROM (select COUNT(*) AS KS, STOKKODU,HR.SERINO, ISNULL(DEPOKODU,'MERKEZ') AS DEPOKODU,ISNULL(DEPOKODU,'MERKEZ') AS DEPOADI,ISNULL(1,1) AS STATUS,LEFT(ISNULL(HR.ACIKLAMA,''),200) AS ACIKLAMA,HR.STOKNO  from " + _seriKaynak + " AS HR LEFT JOIN [" + comboBox2.Text + "]..[" + firma + "TBLDEPOLAR] AS DEP ON DEP.IND=  CASE WHEN GIRISBELGETIPI='37' THEN GIRISDEPOSU ELSE ALISDEPOSU END  LEFT JOIN [" + comboBox2.Text + "]..[" + firma + "TBLSTOKLAR] AS ST ON ST.IND=HR.STOKNO where STOKTA='E' GROUP BY ISNULL(DEPOKODU,'MERKEZ'),LEFT(ISNULL(HR.ACIKLAMA,''),200),HR.STOKNO,STOKKODU,HR.SERINO) AS T WHERE T.DEPOKODU='" + TanimRootClass.Succes[i].KOD + "'";
                                DataTable dts = SqlIslemleri.VerileriTabloyaDoldur(_sqlkoduSeri);
                                TirnakKacir(dts);
                                string jsonStringSeri = JsonConvert.SerializeObject(dts);
                                jsonStringSeri = jsonStringSeri.ToString();
                                jsonStringSeri = "{" + (char)34 + "SeriNo" + (char)34 + ":" + jsonStringSeri.ToString() + "}";

                                TrendyolProduct.ProductSeriNo.ProductSeriNoRoot TanimRootClassSeri = JsonConvert.DeserializeObject<TrendyolProduct.ProductSeriNo.ProductSeriNoRoot>(jsonStringSeri);


                                for (int z = 0; z < TanimRootClassSeri.SeriNo.Count(); z++)
                                {




                                    _kod = "INSERT INTO   [" + comboBox1.Text + "].[dbo].[DocumentDetails] ([VoucherId],[WaybillId],[BillId],[RowNumber],[ProductType],[ProductId],[ParentId],[ProductName],[Description1],[Description2],[Quantity],[ProductUnitId],[PurchasePrice],[ValueAddedTaxFreePrice],[ValueAddedTaxFreeAmount],[Discount1],[Discount2],[Discount3],[Discount4],[Discount5],[Discount6],[Discount7],[Discount8],[Discount9],[Discount10],[DiscountAmountTotal],[SubDiscountTotalOnRow],[DiscountedAmount],[SpecialCommunicationTaxRate] ,[SpecialCommunicationTaxAmount],[ExciseTaxRate],[ExciseTaxAmount],[ValueAddedTaxBase],[ValueAddedTaxRate],[ValueAddedTaxAmount]     ,[ValueAddedTaxExemptionRateId],[ValueAddedTaxDiscount],[RowAmount],[SpecialExpenseAmount],[SpecialDiscountAmount],[CostAmount],[UnitCost],[UnitCostCode],[ProjectId],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId]   ,[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[IsValueAddedTax],[ExemptionCode],[ApplyExemption],[NumberLine],[Maturity],[DeadLine],[IsWithholding],[WithholdingCode],[WithholdingRate],[WithholdingDescription],[WithholdingAmount],[GvsTopjRate],[KvsTopajRate],[ExchangeRegistrationRate],[RangeFundRate],[StampTaxRate],[OrderTransactionId],[QuantityMF],[QuantityGM],[PurchasePriceWithTax],[ExemptionInfo],[WarehouseTransactionState],[Cost],[CostWithVat],[CostCurrency],[CostCurrencyWithVat],[CostCurrencyRate],[CostCurrencyUnitId],[MergeId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ExciseTaxBase],WarehouseId,TargetWarehouseId)  SELECT '" + __forzaindmax + "','00000000-0000-0000-0000-000000000000', '00000000-0000-0000-0000-000000000000',0,0,(SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')),'00000000-0000-0000-0000-000000000000',ST.MALINCINSI,'','','" + TanimRootClassSeri.SeriNo[z].KS + "' AS ENVATER,(SELECT Top 1 Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId IN (SELECT Id FROM " + comboBox1.Text + "..Units WHERE Name=ISNULL(BR.BIRIMADI,'ADET')) and  ProductId=(SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),''))),ISNULL(ST.MALIYET,0),ISNULL(ST.MALIYET,0),ISNULL(ST.MALIYET,0),0,0,0,0,0,0,0,0,0,0,0,0,0,ISNULL(BR.KDV,0),0,0,0,0,0,ISNULL(ST.MALIYET,0),'00000000-0000-0000-0000-000000000000',0,0,0,0,0,0,NULL,'00000000-0000-0000-0000-000000000000','" + __parabirimi + "',ISNULL(ST.MALIYET,0),'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB',ISNULL(ST.MALIYET,0),1,1,0,NULL,0,0,NULL,NULL,0,'',0,'',0,0,0,0,0,0,NULL,'" + TanimRootClassSeri.SeriNo[z].KS + "','" + TanimRootClassSeri.SeriNo[z].KS + "',ISNULL(ST.MALIYET,0),NULL,NULL,0,0,0,0,0,NULL,null,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,NULL,'" + _ks + "','" + _ks + "' FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND  LEFT JOIN " + comboBox2.Text + ".." + firma + donem + "TBLDEPOENVANTER AS HR ON HR.STOKNO=ST.IND  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLDEPOLAR AS DEP ON DEP.IND=HR.DEPO  WHERE ST.STOKTIPI  IN (100) AND  ST.STOKKODU='" + TanimRootClassSeri.SeriNo[z].STOKKODU + "' AND DEP.DEPOKODU='" + TanimRootClassSeri.SeriNo[z].DEPOKODU + "' GROUP BY   REPLACE(ST.STOKKODU,CHAR(39),''),ISNULL(ST.MALIYET,0),ST.MALINCINSI,BR.KDV,BR.BIRIMADI   HAVING   SUM(ENVANTER)>0";
                                    WriteLog(_kod, "SeriNoStokDevirLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);


                                    _kod = "update  " + comboBox1.Text + "..DocumentDetails  set ValueAddedTaxFreeAmount=Quantity*PurchasePrice,  DiscountedAmount=Quantity*PurchasePrice,  SpecialCommunicationTaxRate=0,  ValueAddedTaxRate=SpecialCommunicationTaxRate,  ValueAddedTaxBase=Quantity*PurchasePrice,  ValueAddedTaxAmount=(((Quantity*PurchasePrice)*SpecialCommunicationTaxRate)/100),  RowAmount=(Quantity*PurchasePrice)+(((Quantity*PurchasePrice)*SpecialCommunicationTaxRate)/100) ,  CostAmount=Quantity*PurchasePrice,UnitCost=PurchasePrice,  CurrencyUnitAmount=Quantity*PurchasePrice,  Maturity='" + strStartDate + "',PurchasePriceWithTax=PurchasePrice*(1+CAST(SpecialCommunicationTaxRate as float)/100) where VoucherId='" + __forzaindmax + "'";
                                    WriteLog(_kod, "StokDevirLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);



                                    _kod = "update   " + comboBox1.Text + "..Documents set CustomerName='DEVİR',CustomerId='C08FCFF6-8B2A-465C-8E43-D559B07A508D',GrandTotal=(SELECT SUM(RowAmount) from  " + comboBox1.Text + "..DocumentDetails as tt where tt.VoucherId=Documents.Id), subtotal=(SELECT SUM(ValueAddedTaxFreeAmount) from  " + comboBox1.Text + "..DocumentDetails as tt where tt.VoucherId=Documents.Id), MidTotal=(SELECT SUM(ValueAddedTaxFreeAmount) from  " + comboBox1.Text + "..DocumentDetails as tt where tt.VoucherId=Documents.Id), ValueAddedTaxTotal=(SELECT SUM(tt.ValueAddedTaxAmount ) from  " + comboBox1.Text + "..DocumentDetails as tt where tt.VoucherId=Documents.Id), RowDiscountTotal =0, SubDiscountTotal =0, DiscountTotal =0, ExciseTaxTotal=0, ValueAddedTaxDiscount =0, SpecialCommunicationTaxTotal=0 where Id='" + __forzaindmax + "'";
                                    WriteLog(_kod, "StokDevirLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);






                                    _kod = "INSERT INTO " + comboBox1.Text + "..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price]) SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,ISNULL((SELECT TOP 1 Factor FROM " + comboBox1.Text + "..ProductUnits WHERE Id=hr.ProductUnitId),1),hr.Quantity*ISNULL((SELECT TOP 1 Factor FROM " + comboBox1.Text + "..ProductUnits WHERE Id=hr.ProductUnitId),1),1, '" + _ks + "',hr.CreatedAt,ProductUnitId,hr.VoucherId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,hr.PurchasePrice FROM " + comboBox1.Text + ".. DocumentDetails as hr WHERE hr.VoucherId='" + __forzaindmax + "' AND hr.Id=(SELECT top 1 Id  from  " + comboBox1.Text + ".[dbo].DocumentDetails  order by CreatedAt desc)";
                                    WriteLog(_kod, "SeriNoStokDevirLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                    _kod = "INSERT INTO " + comboBox1.Text + ".[dbo].[UnitCostByDates] ([Date],[BusinessId],[WarehouseId],[ProductId],[Price],[BranchId],[UnitId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT Date,'" + __firmaind + "',WarehouseId,ProductId,Price,'" + __subeind + "',ProcessUnitId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status FROM " + comboBox1.Text + "..Inventories as hr WHERE DocumentId='" + __forzaindmax + "' and  hr.Id=(SELECT top 1 Id  from  " + comboBox1.Text + ".[dbo].Inventories  order by CreatedAt desc)";
                                    WriteLog(_kod, "SeriNoStokDevirLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                    _kod = "INSERT INTO " + comboBox1.Text + ".[dbo].[ProductSeries] ([ProductUnitId],[SeriesNumber],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select ProductUnitId,'" + TanimRootClassSeri.SeriNo[z].SERINO + "',Id,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status from " + comboBox1.Text + "..DocumentDetails where Id=(SELECT top 1 Id  from  " + comboBox1.Text + ".[dbo].DocumentDetails  order by CreatedAt desc)";
                                    WriteLog(_kod, "SeriNoStokDevirLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                    _kod = "INSERT INTO " + comboBox1.Text + ".[dbo].[InventoryProductSeries] ([InventoryId],[ProductSeriesId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status] ) select tt.Id, (SELECT Top 1  Id FROM " + comboBox1.Text + "..ProductSeries ORDER BY CreatedAt DESC),CreatedUserId,GETDATE(),UpdatedUserId,GETDATE(),Status  from " + comboBox1.Text + "..Inventories as tt  WHERE tt.Id IN (SELECT TOP 1 Id from " + comboBox1.Text + "..Inventories order by CreatedAt desc)";
                                    WriteLog(_kod, "SeriNoStokDevirLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);


                                }




                            }
                            break;
                    }



                }
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "SerVisHataLog");
                HataKaydet(ex);

                WriteLog(ex.ToString(), "SeriNoStokDevirLog");

            }



        }

        void belgegönder(string belgetipi)
        {
            switch (belgetipi)
            {



                case "11":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  JoinType=4 AND IsInput=0 AND ShortName LIKE 'Car%' AND LEN(ShortName)=6 and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  JoinType=4 AND IsInput=0 AND ShortName LIKE 'Car%' AND LEN(ShortName)=6 and Status=1");
                    _tabloadi = "TBLCARCIK";
                    _tabloadigiris = "CIKIS";
                    __IsWriteToCustomer = "1";

                    break;
                case "12":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='CarÇıkİade' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='CarÇıkİade' and Status=1");
                    _tabloadi = "TBLCARCIKIADE";
                    _tabloadigiris = "GIRIS";
                    __IsWriteToCustomer = "1";
                    break;
                case "13":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  JoinType=4 AND IsInput=1 AND ShortName='CarGir' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  JoinType=4 AND IsInput=1 AND ShortName='CarGir' and Status=1");
                    _tabloadi = "TBLCARGIR";
                    _tabloadigiris = "GIRIS";
                    __IsWriteToCustomer = "1";
                    break;
                case "18":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='EvrDevGir' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='EvrDevGir' and Status=1");
                    _tabloadi = "TBLCARGIR";
                    _tabloadigiris = "GIRIS";
                    __IsWriteToCustomer = "0";
                    break;
                case "19":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='EvrDevCik' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='EvrDevCik' and Status=1");
                    _tabloadi = "TBLCARCIK";
                    _tabloadigiris = "CIKIS";
                    __IsWriteToCustomer = "0";
                    break;
                case "14":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='CarGirİade' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='CarGirİade' and Status=1");
                    _tabloadi = "TBLCARGIRIADE";
                    _tabloadigiris = "CIKIS";
                    __IsWriteToCustomer = "1";
                    break;
                case "83":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 6 and  ShortName='HavGir' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 6 and  ShortName='HavGir' and Status=1");
                    _tabloadi = "TBLBANKGIR";
                    __IsWriteToCustomer = "1";
                    break;
                case "84":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 6 and  ShortName='HavÇık' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 6 and  ShortName='HavÇık' and Status=1");
                    _tabloadi = "TBLBANKCIK";
                    __IsWriteToCustomer = "1";
                    break;
                case "126":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 6 and  ShortName='HavÇık' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 6 and  ShortName='HavÇık' and Status=1");
                    _tabloadi = "TBLBANKCIK";
                    __IsWriteToCustomer = "1";
                    break;

                case "102":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='PosIade' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='PosIade' and Status=1");
                    _tabloadi = "TBLSATFAT";
                    _tipi = "FIYATI";
                    break;

                case "101":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='PosFiş' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='PosFiş' and Status=1");
                    _tabloadi = "TBLSATFAT";
                    _tipi = "FIYATI";
                    break;


                case "93":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 77 and  ShortName='SayGir' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 77 and  ShortName='SayGir' and Status=1");
                    _tabloadi = "TBLSAYIMGIRIS";
                    _tipi = "AFIYATI";
                    break;

                case "94":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 77 and  ShortName='SayÇık' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from  " + comboBox1.Text + "..DocumentTypes where JoinType= 77 and  ShortName='SayÇık' and Status=1");
                    _tabloadi = "TBLSAYIMCIKIS";
                    _tipi = "FIYATI";
                    break;



                case "25":
                case "150":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='SatFat' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='SatFat' and Status=1");
                    _tabloadi = "TBLSATFAT";
                    _tipi = "FIYATI";
                    break;
                case "149":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='AlFat' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='AlFat' and Status=1");
                    _tabloadi = "TBLALFAT";
                    _tipi = "AFIYATI";
                    break;
                case "90":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='StkGir' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='StkGir' and Status=1");
                    _tabloadi = "TBLDEVGIR";
                    _tipi = "AFIYATI";
                    break;
                case "136":
                case "147":
                case "165":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 86 and  ShortName='GidFat' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 86 and  ShortName='GidFat' and Status=1");
                    _tabloadi = "TBLALFAT";
                    _tipi = "AFIYATI";
                    break;
                case "21":
                case "31":
                case "46":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='SatFat' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select  IsInput  from " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='SatFat' and Status=1");
                    _tabloadi = "TBLSATFAT";
                    _tipi = "FIYATI";
                    break;

                case "22":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='Alİade' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from  " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='Alİade' and Status=1");
                    _tabloadi = "TBLALFAT";
                    _tipi = "FIYATI";
                    break;


                case "20":
                case "30":
                case "45":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='AlFat' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='AlFat' and Status=1");
                    _tabloadi = "TBLALFAT";
                    _tipi = "AFIYATI";
                    break;


                case "23":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='SatIade' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 3 and  ShortName='SatIade' and Status=1");
                    _tabloadi = "TBLSATFAT";
                    _tipi = "AFIYATI";
                    break;




                case "26":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 2 and  ShortName='Alİrs' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from  " + comboBox1.Text + "..DocumentTypes where JoinType= 2 and  ShortName='Alİrs' and Status=1");
                    _tabloadi = "TBLALIRS";
                    _tipi = "AFIYATI";
                    break;

                case "27":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 2 and  ShortName='Satİrs' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from  " + comboBox1.Text + "..DocumentTypes where JoinType= 2 and  ShortName='Satİrs' and Status=1");
                    _tabloadi = "TBLSATIRS";
                    _tipi = "FIYATI";
                    break;


                case "28":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 2 and  ShortName='Satİrsİade' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from  " + comboBox1.Text + "..DocumentTypes where JoinType= 2 and  ShortName='Satİrsİade' and Status=1");
                    _tabloadi = "TBLALIRS";
                    _tipi = "AFIYATI";
                    break;

                case "29":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 2 and  ShortName='Alİrsİade' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 2 and  ShortName='Alİrsİade' and Status=1");
                    _tabloadi = "TBLSATIRS";
                    _tipi = "FIYATI";
                    break;





                case "32":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='StkGir' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='StkGir' and Status=1");
                    _tabloadi = "TBLSTKGIR";
                    _tipi = "AFIYATI";
                    break;

                case "103":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='DevGir' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='DevGir' and Status=1");
                    _tabloadi = "TBLSTKGIR";
                    _tipi = "AFIYATI";
                    break;

                case "104":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='DevÇık' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 4 and  ShortName='DevÇık' and Status=1");
                    _tabloadi = "TBLSTKCIK";
                    _tipi = "FIYATI";
                    break;
                case "60":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 8 and  ShortName='AlSip' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 8 and  ShortName='AlSip' and Status=1");
                    _tabloadi = "TBLALSIP";
                    _tipi = "FIYATI";
                    break;
                case "24":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 8 and  ShortName='ProSip' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 8 and  ShortName='ProSip' and Status=1");
                    _tabloadi = "TBLPROFAT";
                    _tipi = "FIYATI";
                    break;
                case "61":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 8 and  ShortName='VerSip' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 8 and  ShortName='VerSip' and Status=1");
                    _tabloadi = "TBLVERSIP";
                    _tipi = "AFIYATI";
                    break;

                case "33":

                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='StkÇık' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 1     and  ShortName='StkÇık' and Status=1");
                    _tabloadi = "TBLSTKCIK";
                    _tipi = "FIYATI";
                    break;


                case "34":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='StkGirİade' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='StkGirİade' and Status=1");
                    _tabloadi = "TBLSTKGIR";
                    _tipi = "AFIYATI";
                    break;

                case "35":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='StkÇıkİade' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from  " + comboBox1.Text + "..DocumentTypes where JoinType= 1 and  ShortName='StkÇıkİade' and Status=1");
                    _tabloadi = "TBLSTKCIK";
                    _tipi = "FIYATI";
                    break;

                case "96":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 88 and  ShortName='ÜrGir' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 88    and  ShortName='ÜrGir' and Status=1");
                    _tabloadi = "TBLS";
                    _tipi = "FIYATI";
                    break;

                case "97":
                    __forzabelgetipi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..DocumentTypes where JoinType= 88 and  ShortName='ÜrÇık' and Status=1");
                    __forzabelgetipiinput = SqlIslemleri.TekVeriOku("select IsInput from   " + comboBox1.Text + "..DocumentTypes where JoinType= 88     and  ShortName='ÜrÇık' and Status=1");
                    _tabloadi = "TBLS";
                    _tipi = "FIYATI";
                    break;






                default:
                    __IsWriteToCustomer = "1";
                    break;
            }


        }

        // Vega'dan gelen metin alanlardaki tek tirnagi (') SQL icin kacirir ('').
        // API (servis) modunda dokunmaz, cunku veri JSON olarak gonderilir.
        void TirnakKacir(DataTable tablo)
        {
            if (tablo == null) return;
            bool sqlMod = (rbAktarimServis == null || !rbAktarimServis.Checked);
            foreach (DataColumn kol in tablo.Columns)
            {
                if (kol.ReadOnly) continue;
                string colUp = (kol.ColumnName ?? "").ToUpperInvariant();
                if (kol.DataType == typeof(string))
                {
                    foreach (DataRow satir in tablo.Rows)
                    {
                        object v = satir[kol];
                        if (v == null || v == DBNull.Value)
                        {
                            satir[kol] = (colUp == "PARABIRIMI") ? "TL" : "";
                            continue;
                        }
                        string s = (string)v;
                        if (colUp == "PARABIRIMI" && string.IsNullOrWhiteSpace(s)) s = "TL";
                        if (sqlMod && s.IndexOf('\'') >= 0) s = s.Replace("'", "''");
                        satir[kol] = s;
                    }
                }
                else if (kol.DataType == typeof(decimal) || kol.DataType == typeof(double) || kol.DataType == typeof(float))
                {
                    bool isKur = (colUp == "KUR");
                    foreach (DataRow satir in tablo.Rows)
                    {
                        object v = satir[kol];
                        if (v == null || v == DBNull.Value)
                        {
                            satir[kol] = Convert.ChangeType(isKur ? 1 : 0, kol.DataType);
                        }
                        else if (isKur && Convert.ToDecimal(v) == 0m)
                        {
                            satir[kol] = Convert.ChangeType(1, kol.DataType);
                        }
                    }
                }
            }
        }

        // =====================================================================
        //  API (Web Servis) aktarim yardimcilari  -  FORA-TEST Postman koleksiyonuna gore
        // =====================================================================
        /// <summary>API modunda Forza firmalarını (Businesses) Web API'den alıp "Forza Firma" listesine doldurur.</summary>
        private void ApiFirmalariYukle(bool mesajGoster)
        {
            try
            {
                if (!ForzaApiClient.Instance.IsAuthenticated)
                {
                    var giris = ForzaApiClient.Instance.Login(txtApiUrl.Text, txtApiUser.Text, txtApiPass.Text);
                    if (!giris.Success)
                    {
                        if (mesajGoster)
                            MessageBox.Show("Forza Web API'ye bağlanılamadı!\r\nHata: " + giris.Message + "\r\n\r\n'Forza API Test' sekmesinden bağlantı bilgilerini kontrol ediniz.", "API Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }
                    txtApiToken.Text = giris.Token;
                }

                string url = "/api/Businesses/getlist?pageNumber=1&viewCount=500&filterParameters=" + Uri.EscapeDataString("{\"andOp\":[],\"orOp\":[]}") + "&orderParameters=[]&search=";
                var yanit = ForzaApiClient.Instance.Get(url);
                if (!yanit.Success || string.IsNullOrWhiteSpace(yanit.ResponseBody))
                {
                    if (mesajGoster)
                        MessageBox.Show("Forza firma listesi alınamadı (HTTP " + yanit.StatusCode + ").\r\n" + (yanit.ErrorMessage ?? yanit.ResponseBody), "Forza Firma", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var kok = Newtonsoft.Json.Linq.JToken.Parse(yanit.ResponseBody);
                Newtonsoft.Json.Linq.JArray liste = kok as Newtonsoft.Json.Linq.JArray;
                if (liste == null && kok.Type == Newtonsoft.Json.Linq.JTokenType.Object)
                    liste = ((Newtonsoft.Json.Linq.JObject)kok)["businesses"] as Newtonsoft.Json.Linq.JArray;

                DataTable dt = new DataTable();
                dt.Columns.Add("ACIKLAMA", typeof(string));
                dt.Columns.Add("IND", typeof(string));
                if (liste != null)
                {
                    foreach (var b in liste)
                    {
                        string kod = (string)b["code"];
                        if (string.IsNullOrEmpty(kod)) kod = (string)b["name"];
                        string id = (string)b["id"];
                        if (!string.IsNullOrEmpty(kod) && !string.IsNullOrEmpty(id)) dt.Rows.Add(kod, id);
                    }
                }
                VeriBaglayici.ComboBoxDoldur(comboBox5, dt, "ACIKLAMA", "IND");
                LogEkle(string.Format("🌐 [API] {0} Forza firması listelendi.", dt.Rows.Count), Color.FromArgb(79, 70, 229));
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "SerVisHataLog");
                if (mesajGoster) MessageBox.Show("Forza firma listesi okunamadı: " + ex.Message, "Forza Firma", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private ForzaApiAktarim ApiAktarimciOlustur()
        {
            string firmaKodu = (comboBox5.Text ?? "").Trim();
            return new ForzaApiAktarim(ForzaApiClient.Instance, firmaKodu,
                delegate (string mesaj, int seviye)
                {
                    Color renk = seviye == 1 ? Color.FromArgb(22, 101, 52)
                               : (seviye == 2 ? Color.FromArgb(234, 88, 12)
                               : (seviye == 3 ? Color.FromArgb(185, 28, 28) : Color.FromArgb(79, 70, 229)));
                    LogEkle(mesaj, renk);
                },
                delegate (string metin, string dosya) { WriteLog(metin, dosya); },
                delegate (int islenen, int toplam)
                {
                    try
                    {
                        if (toplam > 0)
                        {
                            progressBar1.Maximum = toplam;
                            progressBar1.Value = Math.Min(islenen, toplam);
                        }
                    }
                    catch { }
                });
        }

        private void ApiAdimSonucu(string adim, string tur, ApiAktarimSonuc s)
        {
            if (s.Hatali > 0 && s.Basarili == 0 && s.Guncellenen == 0)
            {
                if (!_hataliAdimlar.Contains(adim)) _hataliAdimlar.Add(adim);
                LogEkle(string.Format("⛔ [API] {0} aktarımı başarısız! {1} kayıt aktarılamadı (ayrıntı için ApiLog dosyalarına bakınız).", tur, s.Hatali), Color.FromArgb(220, 38, 38), true);
            }
            else if (s.Hatali > 0)
            {
                if (!_hataliAdimlar.Contains(adim)) _hataliAdimlar.Add(adim);
                LogEkle(string.Format("⚠️ [API] {0} aktarımı kısmi tamamlandı: {1} yeni, {2} güncellendi, {3} hatalı, {4} atlandı.", tur, s.Basarili, s.Guncellenen, s.Hatali, s.Atlanan), Color.FromArgb(234, 88, 12), true);
            }
            else
            {
                LogEkle(string.Format("🎉 [API] {0} aktarımı tamamlandı: {1} yeni eklendi, {2} güncellendi, {3} atlandı.", tur, s.Basarili, s.Guncellenen, s.Atlanan), Color.FromArgb(22, 101, 52), true);
            }
        }

        private void ApiStokAktar(string firma, string adimAdi)
        {
            string db = comboBox2.Text;
            StringBuilder kodKolonlari = new StringBuilder();
            for (int k = 1; k <= 20; k++)
                kodKolonlari.Append(", ISNULL(ST.KOD").Append(k).Append(",'') AS KOD").Append(k);

            string stokSql = "SELECT REPLACE(ST.STOKKODU,CHAR(39),'') AS KOD, ISNULL(ST.MALINCINSI,'') AS MALINCINSI, ISNULL(ST.STOKTIPI,0) AS STOKTIPI, "
                + "ISNULL(BR.KDV,0) AS KDV, ISNULL(ST.ALISKDVORANI,0) AS ALISKDVORANI, ISNULL(ST.STATUS,1) AS STATUS, "
                + "ISNULL(ST.ALISFIYATI,0) AS ALISFIYATI, ISNULL(ST.MALIYET,0) AS MALIYET, ISNULL(ST.APB,'TL') AS APB"
                + kodKolonlari.ToString() + " "
                + "FROM " + db + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + db + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND "
                + "WHERE BR.IND IS NOT NULL AND (" + __StokKart + ")";

            string birimSql = "SELECT REPLACE(ST.STOKKODU,CHAR(39),'') AS KOD, BR.BIRIMADI, ISNULL(BR.CARPAN,1) AS CARPAN, ISNULL(CAST(BR.ACIKLAMA2 AS NVARCHAR(200)),'') AS ACIKLAMA2, "
                + "CASE WHEN BR.IND=ST.ANABIRIM THEN 1 ELSE 0 END AS ANABIRIMMI, ISNULL(BR.VARSAYILAN,0) AS VARSAYILAN, ISNULL(BR.BARCODE,'') AS BARCODE, ISNULL(BR.BARCODESTD,0) AS BARCODESTD, "
                + "ISNULL(BR.KDVDAHIL,0) AS KDVDAHIL, "
                + "ISNULL(BR.EN,0) AS EN, ISNULL(BR.BOY,0) AS BOY, ISNULL(BR.YUKSEKLIK,0) AS YUKSEKLIK, ISNULL(BR.ALAN,0) AS ALAN, ISNULL(BR.AGIRLIK,0) AS AGIRLIK, "
                + "ISNULL(BR.SATISFIYATI1,0) AS SATISFIYATI1, ISNULL(BR.SATISFIYATI2,0) AS SATISFIYATI2, ISNULL(BR.SATISFIYATI3,0) AS SATISFIYATI3, "
                + "ISNULL(BR.SATISFIYATI4,0) AS SATISFIYATI4, ISNULL(BR.SATISFIYATI5,0) AS SATISFIYATI5, ISNULL(BR.SATISFIYATI6,0) AS SATISFIYATI6, "
                + "ISNULL(BR.PB1,'TL') AS PB1, ISNULL(BR.PB2,'TL') AS PB2, ISNULL(BR.PB3,'TL') AS PB3, "
                + "ISNULL(BR.PB4,'TL') AS PB4, ISNULL(BR.PB5,'TL') AS PB5, ISNULL(BR.PB6,'TL') AS PB6 "
                + "FROM " + db + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + db + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO "
                + "WHERE BR.IND IS NOT NULL AND (" + __StokKart + ")";

            DataTable stoklar = CalistirApiGorevi(() => SqlIslemleri.VerileriTabloyaDoldur(stokSql));
            DataTable birimler = CalistirApiGorevi(() => SqlIslemleri.VerileriTabloyaDoldur(birimSql));

            ForzaApiAktarim aktarimci = ApiAktarimciOlustur();
            string subeAdi;
            string subeId = aktarimci.VarsayilanSubeId(out subeAdi);
            LogEkle(string.Format("  ℹ️ [API] Hedef Şube: {0} ({1})", !string.IsNullOrEmpty(subeAdi) ? subeAdi : "Varsayılan Şube", subeId ?? "Belirtilmedi"), Color.FromArgb(79, 70, 229));

            bool firmaBazli = (this.checkBox1 != null && this.checkBox1.Checked);
            ApiAktarimSonuc sonuc = aktarimci.StokAktar(stoklar, birimler, subeId, firmaBazli);
            ApiAdimSonucu(adimAdi, "Stok", sonuc);
        }

        private void ApiFORZAKolonlariniHazirla(string firma, string donem)
        {
            string[] tablolar = new string[] {
                "TBLPROFATBASLIK", "TBLSAYIMGIRISBASLIK", "TBLSAYIMCIKISBASLIK", "TBLSATFATBASLIK", "TBLALSIPBASLIK",
                "TBLVERSIPBASLIK", "TBLALFATBASLIK", "TBLSTKGIRBASLIK", "TBLSTKCIKBASLIK", "TBLSATIRSBASLIK",
                "TBLALIRSBASLIK", "TBLSBASLIK", "TBLDEVGIRBASLIK"
            };
            foreach (string tablo in tablolar)
            {
                try
                {
                    SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF OBJECT_ID('" + firma + donem + tablo + "') IS NOT NULL AND COL_LENGTH('" + firma + donem + tablo + "', 'FORZA') IS NULL BEGIN ALTER TABLE " + firma + donem + tablo + " ADD FORZA BIT END");
                }
                catch (Exception ex)
                {
                    WriteLog("FORZA kolonu hazırlanamadı (" + tablo + "): " + ex.Message, "BelgelerLog");
                }
            }
        }

        void BelgeAktarim(string firma, string donem, string Tip)
        {
            bool apiModu = (rbAktarimServis != null && rbAktarimServis.Checked);
            if (apiModu)
            {
                // API modunda Vega tarafina FORZA isaret kolonlari ve gerekli kalan siparis view'lari hazirlanir
                ApiFORZAKolonlariniHazirla(firma, donem);
                try
                {
                    SqlIslemleri.InsertUpdateDeleteYap("USE [" + comboBox2.Text + "]; IF OBJECT_ID('dbo.[" + firma + donem + "TBLALSIPKALANSIPARIS]') IS NULL EXEC('CREATE VIEW dbo.[" + firma + donem + "TBLALSIPKALANSIPARIS] AS SELECT IND AS BSIPIND FROM dbo.[" + firma + donem + "TBLALSIPBASLIK] WHERE 1=0')");
                    SqlIslemleri.InsertUpdateDeleteYap("USE [" + comboBox2.Text + "]; IF OBJECT_ID('dbo.[" + firma + donem + "TBLVERSIPKALANSIPARIS]') IS NULL EXEC('CREATE VIEW dbo.[" + firma + donem + "TBLVERSIPKALANSIPARIS] AS SELECT IND AS BSIPIND FROM dbo.[" + firma + donem + "TBLVERSIPBASLIK] WHERE 1=0')");
                }
                catch { }
            }

            string _belgekontrol = "";
                if (Tip == "0" && (rbAktarimServis == null || !rbAktarimServis.Checked) && chkHizliTopluSql != null && chkHizliTopluSql.Checked) { BelgelerTopluSqlBatch(firma, donem); return; }
            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF OBJECT_ID('TBLANLIKVIEW', 'U') IS NOT NULL drop table TBLANLIKVIEW ");


            string _anlikveri = @"AKTIFfirma SELECT * INTO TBLANLIKVIEW  FROM (
         
                    
                            select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLPROFATHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSATFATHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*FIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSATFATHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU, HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLPROFATBASLIK AS HR  LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU WHERE ISNULL(CONVERTED,0)=0 AND ISNULL(FORZA,'0')=0 AND IPTAL=0  AND IADE=0
                             UNION
         
                              select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLSATFATHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSATFATHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*FIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSATFATHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU, HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLSATFATBASLIK AS HR  LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU WHERE ISNULL(CONVERTED,0)=0 AND ISNULL(FORZA,'0')=0 AND IPTAL=0  AND IADE=0 AND ISNULL(HR.BELGETIPI,0) NOT IN (151)
                                UNION
                            select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLSAYIMGIRISHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSAYIMGIRISHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*FIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSAYIMGIRISHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU, HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLSAYIMGIRISBASLIK AS HR  LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU WHERE ISNULL(CONVERTED,0)=0 AND ISNULL(FORZA,'0')=0 AND IPTAL=0  AND IADE=0
                            
                             UNION
                            select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLSAYIMCIKISHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSAYIMCIKISHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*FIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSAYIMCIKISHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU, HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLSAYIMCIKISBASLIK AS HR  LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU WHERE ISNULL(CONVERTED,0)=0 AND ISNULL(FORZA,'0')=0 AND IPTAL=0  AND IADE=0
                            
                            UNION
                            select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLSHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*FIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,'ÜRETİMCARİ' AS FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU, HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLSBASLIK AS HR  LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU WHERE ISNULL(CONVERTED,0)=0 AND  ISNULL(FORZA,'0')=0 AND IPTAL=0  AND IADE=0
                             UNION
                            
                            select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLSATFATHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSATFATHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*AFIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSATFATHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU, HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLSATFATBASLIK AS HR  LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU WHERE ISNULL(CONVERTED,0)=0 AND  ISNULL(FORZA,'0')=0 AND IPTAL=0  AND IADE=1 AND ISNULL(HR.BELGETIPI,0) NOT IN (151)
                            UNION
                             select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLALFATHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLALFATHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*AFIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLALFATHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU,HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLALFATBASLIK AS HR LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO  LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU WHERE ISNULL(CONVERTED,0)=0 AND  ISNULL(FORZA,'0')=0 AND IPTAL=0 AND IADE=0 
                            UNION
                             select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLALFATHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLALFATHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*FIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLALFATHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU,HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLALFATBASLIK AS HR LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO  LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU WHERE ISNULL(CONVERTED,0)=0 AND  ISNULL(FORZA,'0')=0 AND IPTAL=0 AND IADE=1 
                              
                            UNION
                             select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLSTKGIRHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSTKGIRHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*AFIYATI)-SUM(GERCEKTOPLAM) FROM F0101D0001TBLSTKGIRHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU,HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLSTKGIRBASLIK AS HR LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU  WHERE CAR.IND>0 AND  ISNULL(CONVERTED,0)=0 AND  ISNULL(FORZA,'0')=0 AND IPTAL=0 
                             UNION
                             select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLDEVGIRHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLDEVGIRHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*AFIYATI)-SUM(GERCEKTOPLAM) FROM F0101D0001TBLDEVGIRHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU,HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLDEVGIRBASLIK AS HR LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU  WHERE  ISNULL(CONVERTED,0)=0 AND  ISNULL(FORZA,'0')=0 AND IPTAL=0 
                             UNION
                             select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLSTKCIKHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSTKCIKHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*FIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSTKCIKHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU,HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLSTKCIKBASLIK AS HR LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU  WHERE CAR.IND>0 AND  ISNULL(CONVERTED,0)=0 AND  ISNULL(FORZA,'0')=0 AND IPTAL=0 
                             UNION
                             select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLSATIRSHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSATIRSHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*FIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLSATIRSHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU,HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM F0101D0001TBLSATIRSBASLIK AS HR LEFT JOIN F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU WHERE ISNULL(CONVERTED,0)=0 AND  ISNULL(FORZA,'0')=0 AND IPTAL=0 AND ISNULL(HR.BELGETIPI, 0) NOT IN (151) 
                             UNION
                             select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLALIRSHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM   F0101D0001TBLALIRSHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*AFIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLALIRSHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU,HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM  F0101D0001TBLALIRSBASLIK AS HR LEFT JOIN  F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU  WHERE ISNULL(CONVERTED,0)=0 AND  ISNULL(FORZA,'0')=0 AND IPTAL=0 AND ISNULL(HR.BELGETIPI, 0) NOT IN (151) 
                             UNION
                             select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLALSIPHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM   F0101D0001TBLALSIPHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*AFIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLALSIPHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU,HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM  F0101D0001TBLALSIPBASLIK AS HR LEFT JOIN  F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU  WHERE ISNULL(FORZA,'0')=0 AND IPTAL=0 AND HR.IND IN (SELECT BSIPIND FROM F0101D0001TBLALSIPKALANSIPARIS) 
                             UNION
                             select ISNULL(STOKHAREKETEYAZ,1) AS STOKHAREKETEYAZ,ISNULL(CARIHAREKETEYAZ,1) AS CARIHAREKETEYAZ,CAST(CONVERT(nvarchar(10),TARIH,102)+'  '+CONVERT(nvarchar(10),CREDATE,108) AS datetime) AS CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL((SELECT SUM((GERCEKTOPLAM*KDV)/100) FROM  F0101D0001TBLVERSIPHAREKET WHERE EVRAKNO=HR.IND),0) AS TOPKDV,ISNULL((SELECT SUM(GERCEKTOPLAM) FROM   F0101D0001TBLVERSIPHAREKET WHERE EVRAKNO=HR.IND),0) AS GT1,ISNULL((SELECT SUM(MIKTAR*AFIYATI)-SUM(GERCEKTOPLAM) FROM  F0101D0001TBLVERSIPHAREKET WHERE EVRAKNO=HR.IND),0) AS GT,HR.IND,CAR.FIRMAKODU,ISNULL(DEP.DEPOKODU,'MERKEZ') AS DEPOKODU,HR.TARIH,ISNULL(HR.BELGENO,'BOS') AS BELGENO,HR.BELGETIPI,ISNULL(CAST(HR.ALTNOT AS nvarchar(4000)),'') AS ACIKLAMA,ISNULL(HR.OZELKOD1,'') AS OZELKOD1,ISNULL(HR.OZELKOD2,'') AS OZELKOD2,ISNULL(HR.OZELKOD3,'') AS OZELKOD3,ISNULL(HR.OZELKOD4,'') AS OZELKOD4,ISNULL(HR.OZELKOD5,'') AS OZELKOD5,ISNULL(HR.OZELKOD6,'') AS OZELKOD6, ISNULL(HR.OZELKOD7,'') AS OZELKOD7, ISNULL(HR.OZELKOD8,'') AS OZELKOD8, ISNULL(HR.OZELKOD9,'') AS OZELKOD9, ISNULL(IADE,0) AS IADE,ISNULL(KDV,0) AS KDV,ISNULL(CONVERTED,0) AS CONVERTED,HR.ARATOPLAM,HR.PARABIRIMI,HR.KUR,HR.TUTAR,ALT1,ALT2,ALT3,ALT4,NEWID() AS TEKIL   FROM  F0101D0001TBLVERSIPBASLIK AS HR LEFT JOIN  F0101TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN F0101TBLDEPOLAR AS DEP ON DEP.IND=HR.HAREKETDEPOSU  WHERE ISNULL(FORZA,'0')=0 AND IPTAL=0  AND HR.IND IN (SELECT BSIPIND FROM F0101D0001TBLVERSIPKALANSIPARIS)                            
                             ) AS T";

            _anlikveri = _anlikveri.ToString().Replace("F0101", firma).Replace("D0001", donem).Replace("AKTIFfirma", "USE " + comboBox2.Text + " ");
            SqlIslemleri.InsertUpdateDeleteYap(_anlikveri);
            if (rbAktarimSql != null && rbAktarimSql.Checked)
            {
                _bkod1 = SqlIslemleri.TekVeriOku("select Top 1 Id from " + comboBox1.Text + "..CategoryLables where Name='BelgeÖK1' and Status=1");

                _bkod2 = SqlIslemleri.TekVeriOku("select Top 1 Id from " + comboBox1.Text + "..CategoryLables where Name='BelgeÖK1' and Status=1");
                _bkod3 = SqlIslemleri.TekVeriOku("select Top 1 Id from " + comboBox1.Text + "..CategoryLables where Name='BelgeÖK2' and Status=1");
                _bkod4 = SqlIslemleri.TekVeriOku("select Top 1 Id from " + comboBox1.Text + "..CategoryLables where Name='BelgeÖK3' and Status=1");
                _bkod5 = SqlIslemleri.TekVeriOku("select Top 1 Id from " + comboBox1.Text + "..CategoryLables where Name='BelgeÖK4' and Status=1");




                _kod = ("INSERT INTO  " + comboBox1.Text + "..DocumentKinds  (Name,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT OZELKOD5,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + "..TBLANLIKVIEW WHERE len(OZELKOD5)>0 and OZELKOD5 NOT IN (SELECT Name FROM " + comboBox1.Text + "..DocumentKinds) GROUP BY OZELKOD5");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);


                _kod = ("INSERT INTO  " + comboBox1.Text + "..Categories (ParentCategoryId, [Name],CategoryLableId,Type,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) select '00000000-0000-0000-0000-000000000000',OZELKOD6,'" + _bkod2 + "',3,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + "..TBLANLIKVIEW WHERE len(OZELKOD6)>0 and OZELKOD6 NOT IN (SELECT Name FROM " + comboBox1.Text + "..Categories where CategoryLableId='" + _bkod2 + "' AND Type=3) GROUP BY OZELKOD6");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);

                _kod = ("INSERT INTO  " + comboBox1.Text + "..Categories (ParentCategoryId, [Name],CategoryLableId,Type,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) select '00000000-0000-0000-0000-000000000000',OZELKOD7,'" + _bkod3 + "',3,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + "..TBLANLIKVIEW WHERE len(OZELKOD7)>0 and OZELKOD7 NOT IN (SELECT Name FROM " + comboBox1.Text + "..Categories where CategoryLableId='" + _bkod3 + "' AND Type=3) GROUP BY OZELKOD7");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);

                _kod = ("INSERT INTO  " + comboBox1.Text + "..Categories (ParentCategoryId, [Name],CategoryLableId,Type,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) select '00000000-0000-0000-0000-000000000000',OZELKOD8,'" + _bkod4 + "',3,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + "..TBLANLIKVIEW WHERE len(OZELKOD8)>0 and OZELKOD8 NOT IN (SELECT Name FROM " + comboBox1.Text + "..Categories where CategoryLableId='" + _bkod4 + "' AND Type=3) GROUP BY OZELKOD8");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);

                _kod = ("INSERT INTO  " + comboBox1.Text + "..Categories (ParentCategoryId, [Name],CategoryLableId,Type,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) select '00000000-0000-0000-0000-000000000000',OZELKOD9,'" + _bkod5 + "',3,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + "..TBLANLIKVIEW WHERE len(OZELKOD9)>0 and OZELKOD9 NOT IN (SELECT Name FROM " + comboBox1.Text + "..Categories where CategoryLableId='" + _bkod5 + "' AND Type=3) GROUP BY OZELKOD9");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);
            }






            string _ks1;
            string _number;
            try
            {
                string _sqlkodu;
                String strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");



                if (Tip == "0" && !apiModu && chkHizliTopluSql != null && chkHizliTopluSql.Checked) { BelgelerTopluSqlBatch(firma, donem); return; }
                switch (Tip)
                {
                    case "0":
                        _sqlkodu = @"SELECT CAST(CASE WHEN BELGETIPI IN (149,150) THEN 0 ELSE STOKHAREKETEYAZ END AS INT)  AS STOKHAREKETEYAZ,CAST(CASE WHEN BELGETIPI IN (149,150) THEN 0 ELSE CARIHAREKETEYAZ END AS INT) AS CARIHAREKETEYAZ,CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT1/GT1)*100 END,0) AS ALT1ISKORANI,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT2/GT1)*100 END,0) AS ALT2ISKORANI,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT3/GT1)*100 END,0) AS ALT3ISKORANI,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT4/GT1)*100 END,0) AS ALT4ISKORANI,CAST(GT-(ISNULL(ALT1,0)+ISNULL(ALT2,0)+ISNULL(ALT3,0)+ISNULL(ALT4,0)) AS decimal(28,2)) AS HISKONTO,ISNULL(ALT1,0)+ISNULL(ALT2,0)+ISNULL(ALT3,0)+ISNULL(ALT4,0) AS TOPLAMISKONTO,ISNULL([TOPKDV],0)-ISNULL([KDVISK],0) AS TOPKDV,CAST([GT1] AS decimal(28,4)) AS GT1,CAST([GT] AS decimal(28,4)) AS GT,[IND],[FIRMAKODU],[DEPOKODU],[TARIH],[BELGENO],[BELGETIPI],[ACIKLAMA],[OZELKOD1],[OZELKOD2],[OZELKOD3],[OZELKOD4],[OZELKOD5],[OZELKOD6],[OZELKOD7],[OZELKOD8],[OZELKOD9],[IADE],[KDV],[CONVERTED],CAST([GT1] AS decimal(28,4))+CAST([GT] AS decimal(28,4)) AS ARATOPLAM,[PARABIRIMI],ISNULL([KUR],0) AS KUR,ISNULL([TUTAR],0) AS TUTAR,ISNULL([ALT1],0) AS ALT1,ISNULL([ALT2],0) AS ALT2,ISNULL([ALT3],0) AS ALT3,ISNULL([ALT4],0) AS ALT4,[TEKIL] ,ISNULL([TUTAR],0)/ISNULL(NULLIF([KUR],0),1) AS DTUTAR FROM " + comboBox2.Text + "..[TBLANLIKVIEW] WHERE TARIH>='" + strStartDate + "' AND BELGETIPI IN (30,20,21,22,23,26,27,28,29,31,32,33,34,35,96,97,45,46,93,94,103,104,165,25,136,147,149,150,90) ";
                        break;
                    case "2":
                        _sqlkodu = @"SELECT CAST(CASE WHEN BELGETIPI IN (149,150) THEN 0 ELSE STOKHAREKETEYAZ END AS INT)  AS STOKHAREKETEYAZ,CAST(CASE WHEN BELGETIPI IN (149,150) THEN 0 ELSE CARIHAREKETEYAZ END AS INT) AS CARIHAREKETEYAZ,CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT1/GT1)*100 END,0) AS ALT1ISKORANI,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT2/GT1)*100 END,0) AS ALT2ISKORANI,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT3/GT1)*100 END,0) AS ALT3ISKORANI,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT4/GT1)*100 END,0) AS ALT4ISKORANI,CAST(GT-(ISNULL(ALT1,0)+ISNULL(ALT2,0)+ISNULL(ALT3,0)+ISNULL(ALT4,0)) AS decimal(28,2)) AS HISKONTO,ISNULL(ALT1,0)+ISNULL(ALT2,0)+ISNULL(ALT3,0)+ISNULL(ALT4,0) AS TOPLAMISKONTO,ISNULL([TOPKDV],0)-ISNULL([KDVISK],0) AS TOPKDV,CAST([GT1] AS decimal(28,4)) AS GT1,CAST([GT] AS decimal(28,4)) AS GT,[IND],[FIRMAKODU],[DEPOKODU],[TARIH],[BELGENO],[BELGETIPI],[ACIKLAMA],[OZELKOD1],[OZELKOD2],[OZELKOD3],[OZELKOD4],[OZELKOD5],[OZELKOD6],[OZELKOD7],[OZELKOD8],[OZELKOD9],[IADE],[KDV],[CONVERTED],CAST([GT1] AS decimal(28,4))+CAST([GT] AS decimal(28,4)) AS ARATOPLAM,[PARABIRIMI],ISNULL([KUR],0) AS KUR,ISNULL([TUTAR],0) AS TUTAR,ISNULL([ALT1],0) AS ALT1,ISNULL([ALT2],0) AS ALT2,ISNULL([ALT3],0) AS ALT3,ISNULL([ALT4],0) AS ALT4,[TEKIL] ,ISNULL([TUTAR],0)/ISNULL(NULLIF([KUR],0),1) AS DTUTAR FROM " + comboBox2.Text + "..[TBLANLIKVIEW] WHERE TARIH>='" + strStartDate + "' AND BELGETIPI IN (24) ";
                        break;
                    default:
                        _sqlkodu = @"SELECT CAST(CASE WHEN BELGETIPI IN (149,150) THEN 0 ELSE STOKHAREKETEYAZ END AS INT)  AS STOKHAREKETEYAZ,CAST(CASE WHEN BELGETIPI IN (149,150) THEN 0 ELSE CARIHAREKETEYAZ END AS INT) AS CARIHAREKETEYAZ,CREDATE,ISNULL(KDVISK,0) AS KDVISK,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT1/GT1)*100 END,0) AS ALT1ISKORANI,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT2/GT1)*100 END,0) AS ALT2ISKORANI,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT3/GT1)*100 END,0) AS ALT3ISKORANI,ISNULL(case WHEN GT1=0 THEN 0 ELSE (ALT4/GT1)*100 END,0) AS ALT4ISKORANI,CAST(GT-(ISNULL(ALT1,0)+ISNULL(ALT2,0)+ISNULL(ALT3,0)+ISNULL(ALT4,0)) AS decimal(28,2)) AS HISKONTO,ISNULL(ALT1,0)+ISNULL(ALT2,0)+ISNULL(ALT3,0)+ISNULL(ALT4,0) AS TOPLAMISKONTO,ISNULL([TOPKDV],0)-ISNULL([KDVISK],0) AS TOPKDV,CAST([GT1] AS decimal(28,4)) AS GT1,CAST([GT] AS decimal(28,4)) AS GT,[IND],[FIRMAKODU],[DEPOKODU],[TARIH],[BELGENO],[BELGETIPI],[ACIKLAMA],[OZELKOD1],[OZELKOD2],[OZELKOD3],[OZELKOD4],[OZELKOD5],[OZELKOD6],[OZELKOD7],[OZELKOD8],[OZELKOD9],[IADE],[KDV],[CONVERTED],CAST([GT1] AS decimal(28,4))+CAST([GT] AS decimal(28,4)) AS ARATOPLAM,[PARABIRIMI],ISNULL([KUR],0) AS KUR,ISNULL([TUTAR],0) AS TUTAR,ISNULL([ALT1],0) AS ALT1,ISNULL([ALT2],0) AS ALT2,ISNULL([ALT3],0) AS ALT3,ISNULL([ALT4],0) AS ALT4,[TEKIL],ISNULL([TUTAR],0)/ISNULL(NULLIF([KUR],0),1) AS DTUTAR FROM " + comboBox2.Text + "..[TBLANLIKVIEW] WHERE TARIH>='" + strStartDate + "' AND BELGETIPI IN (60,61)";
                        break;
                }



                _sqlkodu = _sqlkodu.ToString().Replace("F0101", firma).Replace("D0001", donem);
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                // RAM/Disk optimizasyonu: dev JSON logu kapatildi
                TrendyolProduct.BelgeClasss.RootBelge TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.BelgeClasss.RootBelge>(jsonString); jsonString = null;
                /*WriteLog(jsonString, "StokDevirLog");*/
                if (TanimRootClass == null || TanimRootClass.Succes == null || TanimRootClass.Succes.Count == 0)
                {
                    LogEkle("  ℹ️ Aktarılacak kriterlere uygun belge bulunamadı veya sonuç boş döndü.", Color.FromArgb(100, 116, 139), true);
                    return;
                }
                if (apiModu)
                {
                    ApiAktarimSonuc belgeSonuc = ApiAktarimciOlustur().BelgeAktar(TanimRootClass.Succes, comboBox2.Text, firma, donem,
                        delegate (string vegaSql) { return SqlIslemleri.VerileriTabloyaDoldur(vegaSql); },
                        delegate (TrendyolProduct.BelgeClasss.Succe belge, ForzaApiAktarim.BelgeTipiBilgi bilgi)
                        {
                            SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + comboBox2.Text + ".." + firma + donem + bilgi.Tablo + "BASLIK SET FORZA=1 WHERE BELGETIPI='" + belge.BELGETIPI + "' AND IND='" + belge.IND + "'");
                        });
                    ApiAdimSonucu(_aktifAdim ?? "Belgeler", "Belge", belgeSonuc);
                    return;
                }
                // Performans: Sabit tablolari (Para Birimi, Sube, Kasa, Depo, Cari) tek seferde RAM onbellegine al
                Dictionary<string, string> _cacheCurrency = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                DataTable _dtCur = SqlIslemleri.VerileriTabloyaDoldur("SELECT Name, CAST(Id AS NVARCHAR(50)) AS Id FROM " + comboBox1.Text + "..CurrencyUnits");
                if (_dtCur != null) foreach (DataRow r in _dtCur.Rows) { string k = Convert.ToString(r["Name"]).Trim(); if (!_cacheCurrency.ContainsKey(k)) _cacheCurrency[k] = Convert.ToString(r["Id"]); }

                Dictionary<string, string> _cacheBranches = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                DataTable _dtBr = SqlIslemleri.VerileriTabloyaDoldur("SELECT Name, CAST(Id AS NVARCHAR(50)) AS Id FROM " + comboBox1.Text + "..Branches WHERE Status=1");
                if (_dtBr != null) foreach (DataRow r in _dtBr.Rows) { string k = Convert.ToString(r["Name"]).Trim(); if (!_cacheBranches.ContainsKey(k)) _cacheBranches[k] = Convert.ToString(r["Id"]); }
                string _defaultMerkezBranch = _cacheBranches.ContainsKey("MERKEZ") ? _cacheBranches["MERKEZ"] : (_cacheBranches.Count > 0 ? _cacheBranches.Values.First() : "00000000-0000-0000-0000-000000000000");

                Dictionary<string, string> _cacheCashiers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                DataTable _dtCs = SqlIslemleri.VerileriTabloyaDoldur("SELECT Name, CAST(Id AS NVARCHAR(50)) AS Id FROM " + comboBox1.Text + "..Cashiers WHERE Status=1");
                if (_dtCs != null) foreach (DataRow r in _dtCs.Rows) { string k = Convert.ToString(r["Name"]).Trim(); if (!_cacheCashiers.ContainsKey(k)) _cacheCashiers[k] = Convert.ToString(r["Id"]); }

                Dictionary<string, string> _cacheWarehouses = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                DataTable _dtWh = SqlIslemleri.VerileriTabloyaDoldur("SELECT Name, CAST(Id AS NVARCHAR(50)) AS Id FROM " + comboBox1.Text + "..Warehouses");
                if (_dtWh != null) foreach (DataRow r in _dtWh.Rows) { string k = Convert.ToString(r["Name"]).Trim(); if (!_cacheWarehouses.ContainsKey(k)) _cacheWarehouses[k] = Convert.ToString(r["Id"]); }

                Dictionary<string, string> _cacheCustomers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                DataTable _dtCust = SqlIslemleri.VerileriTabloyaDoldur("SELECT CustomerNumber, CAST(Id AS NVARCHAR(50)) AS Id FROM " + comboBox1.Text + "..Customers");
                if (_dtCust != null) foreach (DataRow r in _dtCust.Rows) { string k = Convert.ToString(r["CustomerNumber"]).Trim(); if (!_cacheCustomers.ContainsKey(k)) _cacheCustomers[k] = Convert.ToString(r["Id"]); }

                progressBar1.Maximum = TanimRootClass.Succes.Count();
                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    string _pbKey = "TRY";
                    if (TanimRootClass.Succes[i].PARABIRIMI == "$") _pbKey = "USD";
                    else if (TanimRootClass.Succes[i].PARABIRIMI == "€") _pbKey = "EUR";
                    __parabirimi = _cacheCurrency.ContainsKey(_pbKey) ? _cacheCurrency[_pbKey] : (_cacheCurrency.ContainsKey("TRY") ? _cacheCurrency["TRY"] : "");

                    string _ok1 = TanimRootClass.Succes[i].OZELKOD1 != null ? TanimRootClass.Succes[i].OZELKOD1.ToString().Trim() : "";
                    string _ok2 = TanimRootClass.Succes[i].OZELKOD2 != null ? TanimRootClass.Succes[i].OZELKOD2.ToString().Trim() : "";
                    __subeind = (!string.IsNullOrEmpty(_ok1) && _cacheBranches.ContainsKey(_ok1)) ? _cacheBranches[_ok1] : _defaultMerkezBranch;
                    __kasaind = (!string.IsNullOrEmpty(_ok2) && _cacheCashiers.ContainsKey(_ok2)) ? _cacheCashiers[_ok2] : _defaultMerkezBranch;

                    _number = TanimRootClass.Succes[i].BELGENO;
                    progressBar1.Value = i;

                    string _depoKodu = TanimRootClass.Succes[i].DEPOKODU != null ? TanimRootClass.Succes[i].DEPOKODU.ToString().Replace("'", "").Trim() : "MERKEZ";
                    string _firmaKodu = TanimRootClass.Succes[i].FIRMAKODU != null ? TanimRootClass.Succes[i].FIRMAKODU.ToString().Replace("'", "").Trim() : "";

                    string _depoIdCache = _cacheWarehouses.ContainsKey(_depoKodu) ? _cacheWarehouses[_depoKodu] : "";
                    string _cariIdCache = (!string.IsNullOrEmpty(_firmaKodu) && _cacheCustomers.ContainsKey(_firmaKodu)) ? _cacheCustomers[_firmaKodu] : "";

                    _ks = string.IsNullOrEmpty(_depoIdCache) ? "0" : _depoIdCache;
                    __forzacariind = string.IsNullOrEmpty(_cariIdCache) ? "0" : _cariIdCache;

                    belgegönder(TanimRootClass.Succes[i].BELGETIPI.ToString());

                    switch (_ks)
                    {
                        case "0":
                            WriteLog("Depo Yok:" + _depoKodu, "AktarilmayanBelgeler");
                            WriteLog(_number, "AktarilmayanBelgeler");
                            break;
                        default:

                            switch (__forzacariind)
                            {
                                case "0":
                                    WriteLog("Cari Yok:" + (_firmaKodu != "" ? _firmaKodu : "BOŞ"), "AktarilmayanBelgeler");
                                    WriteLog(_number, "AktarilmayanBelgeler");
                                    break;
                                default:
                                    strStartDate = Convert.ToDateTime(TanimRootClass.Succes[i].CREDATE).ToString("yyyy-MM-dd HH:mm:ss");
                                    _kod = "";


                                    _ks1 = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM " + comboBox2.Text + ".." + firma + donem + _tabloadi + "HAREKET AS HR  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON BR.IND=HR.BIRIMEX  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST ON ST.IND=HR.STOKNO WHERE EVRAKNO='" + TanimRootClass.Succes[i].IND + "' AND (SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')) IS  NULL");

                                    switch (_ks1)
                                    {
                                        case "0":
                                            switch (TanimRootClass.Succes[i].BELGETIPI.ToString())
                                            {


                                                case "24":

                                                    // _ks zaten _cacheWarehouses onbelleginden alindi
                                                    _belgekontrol = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM " + comboBox1.Text + "..Orders WHERE Status=1 and Number='" + TanimRootClass.Succes[i].BELGENO + "' AND CustomerId='" + __forzacariind + "' AND CONVERT(nvarchar(10),date,102)='" + Convert.ToDateTime(strStartDate).ToString("yyyy.MM.dd") + "'");
                                                    if (_belgekontrol != "0")
                                                    {
                                                        continue;
                                                    }
                                                    _kod = "INSERT INTO " + comboBox1.Text + "..Orders ([DocumentTypeId],[Number],[Date],[CustomerId],[CustomerAddressId],[CustomerName],[BranchId],[CashierId],[DocumentKindId],[UserId]  ,[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[SubDiscount1],[SubDiscount2],[SubDiscount3],[SubDiscount4],[SubTotal],[RowDiscountTotal],[SubDiscountTotal],[DiscountTotal],[MidTotal],[SpecialCommunicationTaxTotal],[ExciseTaxTotal],[ValueAddedTaxTotal],[ValueAddedTaxDiscount],[GrandTotal],[SpecialExpenseAmountTotal],[SpecialDiscountAmountTotal],[IsEWaybill],[EWaybillAlias],[EWaybillId],[EWaybillStatus],[EWaybillDescription],[IsEBill],[EBillAlias],[EBillId],[EBillStatus],[EBillDescription],[IsETrade],[ETradeId],[ETradeStatus],[ETradeDescription],[BusinessId],[EBillType],[DocumentDescription],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IntegrationStatusType],[EBillResponseId],[EBillResponse],[EBillResponseMessage],[EWaybillResponseId],[EWaybillResponse],[EWaybillResponseMessage],[ETradeResponseId],[ETradeResponse],[ETradeResponseMessage],[WarehouseTransactionId],[EBillScenario],[EArchiveDeliveryType],[IsLocked],[IsPrinted],[IsWriteToStock],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select '" + __forzabelgetipi + "','" + _number + "','" + strStartDate + "','" + __forzacariind + "',ISNULL((SELECT max(Id) from " + comboBox1.Text + "..CustomerAddresses where CustomerId='" + __forzacariind + "'),'00000000-0000-0000-0000-000000000000'),ISNULL((SELECT Name from " + comboBox1.Text + "..Customers where CustomerNumber='" + TanimRootClass.Succes[i].FIRMAKODU + "'),'00000000-0000-0000-0000-000000000000'),'" + __subeind + "','" + __kasaind + "','00000000-0000-0000-0000-000000000000','" + _forzakullaniciind + "','" + TanimRootClass.Succes[i].OZELKOD3 + "','" + TanimRootClass.Succes[i].OZELKOD4 + "','" + TanimRootClass.Succes[i].OZELKOD5 + "','" + TanimRootClass.Succes[i].OZELKOD6 + "','" + TanimRootClass.Succes[i].IND + "','" + TanimRootClass.Succes[i].ALT1ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ALT2ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ALT3ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ALT4ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ARATOPLAM.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].GT1.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].TOPLAMISKONTO.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].GT.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].TOPLAMISKONTO.ToString().Replace(",", ".") + "',0,0,'" + TanimRootClass.Succes[i].TOPKDV.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].KDVISK.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "',0,0,0,NULL,'00000000-0000-0000-0000-000000000000',1,'',0,'','00000000-0000-0000-0000-000000000000',1,'',0,'',1,'','" + __firmaind + "','',NULL,'" + __parabirimi + "','" + TanimRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "',2,'00000000-0000-0000-0000-000000000000',0,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000',0,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000',1,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000','','',NULL,0,1,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1";
                                                    // BelgelerLog disk I/O optimizasyonu
                                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                                    __forzaindmax = SqlIslemleri.TekVeriOku("SELECT Top 1 Id FROM " + comboBox1.Text + "..Orders Order By CreatedAt desc");
                                                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + comboBox1.Text + "..Orders SET  RowDiscountTotal='" + TanimRootClass.Succes[i].HISKONTO.ToString().Replace(",", ".") + "',DiscountTotal='" + TanimRootClass.Succes[i].GT.ToString().Replace(",", ".") + "',SubDiscountTotal='" + TanimRootClass.Succes[i].TOPLAMISKONTO.ToString().Replace(",", ".") + "',MidTotal='" + TanimRootClass.Succes[i].GT1.ToString().Replace(",", ".") + "' WHERE Id='" + __forzaindmax + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(TanimRootClass.Succes[i].OZELKOD6))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD6 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD6)>0 AND  BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(TanimRootClass.Succes[i].OZELKOD7))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD7 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD7)>0 AND  BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(TanimRootClass.Succes[i].OZELKOD8))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD8 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD8)>0 AND   BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(dt.Rows[i]["OZELKOD9"]))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD9 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD9)>0 AND   BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    _kod = "INSERT INTO   [" + comboBox1.Text + "].[dbo].[OrderDetails] (OrderId,[RowNumber],[ProductType],[ProductId],[ParentId],[ProductName],[Description1],[Description2],[Quantity],[ProductUnitId],[PurchasePrice],[ValueAddedTaxFreePrice],[ValueAddedTaxFreeAmount],[Discount1],[Discount2],[Discount3],[Discount4],[Discount5],[Discount6],[Discount7],[Discount8],[Discount9],[Discount10],[DiscountAmountTotal],[SubDiscountTotalOnRow],[DiscountedAmount],[SpecialCommunicationTaxRate] ,[SpecialCommunicationTaxAmount],[ExciseTaxRate],[ExciseTaxAmount],[ValueAddedTaxBase],[ValueAddedTaxRate],[ValueAddedTaxAmount]     ,[ValueAddedTaxExemptionRateId],[ValueAddedTaxDiscount],[RowAmount],[SpecialExpenseAmount],[SpecialDiscountAmount],[CostAmount],[UnitCost],[UnitCostCode],[ProjectId],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId]   ,[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[IsValueAddedTax],[ExemptionCode],[ApplyExemption],[NumberLine],[Maturity],[DeadLine],[IsWithholding],[WithholdingCode],[WithholdingRate],[WithholdingDescription],[WithholdingAmount],[GvsTopjRate],[KvsTopajRate],[ExchangeRegistrationRate],[RangeFundRate],[StampTaxRate],[QuantityMF],[QuantityGM],[PurchasePriceWithTax],[ExemptionInfo],[Cost],[CostWithVat],[CostCurrency],[CostCurrencyWithVat],[CostCurrencyRate],[CostCurrencyUnitId],[MergeId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],WarehouseId,TargetWarehouseId)  SELECT '" + __forzaindmax + "',ISNULL(SATIRNO,0) SATIRNO,0,(SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')),'00000000-0000-0000-0000-000000000000',LEFT(ISNULL(HR.MALINCINSI,''),200),'','',HR.MIKTAR AS ENVATER,(SELECT Top 1 Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId IN (SELECT Id FROM " + comboBox1.Text + "..Units WHERE Name=ISNULL(BR.BIRIMADI,'ADET')) and  ProductId=(SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),''))),ISNULL(HR." + _tipi + ",0)/ISNULL(NULLIF(HR.KUR,0),1),ISNULL(HR." + _tipi + ",0),MIKTAR*ISNULL(HR." + _tipi + ",0),ISNULL(ISK1,0),ISNULL(ISK2,0),ISNULL(ISK3,0),ISNULL(ISK4,0),ISNULL(ISK5,0),ISNULL(ISK6,0),0,0,0,0,((ISNULL(HR." + _tipi + ",0)*HR.MIKTAR)-HR.GERCEKTOPLAM)-ISNULL((SELECT SUM(ALT1+ALT2+ALT3+ALT4) FROM " + firma + donem + _tabloadi + "BASLIK WHERE IND=EVRAKNO),0),ISNULL((SELECT SUM(ALT1+ALT2+ALT3+ALT4) FROM " + firma + donem + _tabloadi + "BASLIK WHERE IND=EVRAKNO),0) AS ALT1,GERCEKTOPLAM,ISNULL(HR.OIV,0),0,ISNULL(HR.OTV,0),0,GERCEKTOPLAM,ISNULL(HR.KDV,0),((GERCEKTOPLAM*HR.KDV)/100)-CASE WHEN TEVKIFATTUTAR>0 THEN TEVKIFATTUTAR ELSE ISNULL((KDVTUTAR*HR.TEVKIFATORAN)/100,0) END ,ISNULL((SELECT Id  FROM [" + comboBox1.Text + "].[dbo].[ValueAddedTaxExemptionRates] WHERE CODE=HR.TEVKIFATKODU),'00000000-0000-0000-0000-000000000000'),0,GERCEKTOPLAM+((GERCEKTOPLAM*HR.KDV)/100)-(ISNULL(CASE WHEN TEVKIFATTUTAR>0 THEN TEVKIFATTUTAR ELSE ISNULL((KDVTUTAR*HR.TEVKIFATORAN)/100,0) END,0)),0,0,GERCEKTOPLAM,GERCEKTOPLAM,NULL,'00000000-0000-0000-0000-000000000000','" + __parabirimi + "',GERCEKTOPLAM,'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB',GERCEKTOPLAM,'" + TanimRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "',0,NULL,0,0,NULL,NULL,0,LEFT(ISNULL(HR.TEVKIFATKODU,''),50),0,LEFT(ISNULL(HR.TEVKIFATACIKLAMA,''),50),CASE WHEN ISNULL(TEVKIFATTUTAR,0)>0 THEN TEVKIFATTUTAR ELSE ISNULL((KDVTUTAR*HR.TEVKIFATORAN)/100,0) END ,0,0,0,0,0,HR.MIKTAR,HR.MIKTAR,(ISNULL(HR." + _tipi + ",0)*(1+CAST(HR.KDV AS FLOAT)/100))/ISNULL(NULLIF(HR.KUR,0),1),NULL,0,0,0,0,0,NULL,null,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + _ks + "','" + _ks + "' FROM " + comboBox2.Text + ".." + firma + donem + _tabloadi + "TBLPROFATHAREKET AS HR  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON BR.IND=HR.BIRIMEX  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST ON ST.IND=HR.STOKNO WHERE EVRAKNO='" + TanimRootClass.Succes[i].IND + "' AND (SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')) IS  NOT NULL";
                                                    // BelgelerLog disk I/O optimizasyonu
                                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + firma + donem + _tabloadi + "BASLIK SET FORZA=1 WHERE BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND  IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    break;

                                                case "60":
                                                case "61":
                                                    // _ks zaten _cacheWarehouses onbelleginden alindi
                                                    _belgekontrol = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM " + comboBox1.Text + "..Orders WHERE Status=1 and Number='" + TanimRootClass.Succes[i].BELGENO + "' AND CustomerId='" + __forzacariind + "' AND CONVERT(nvarchar(10),date,102)='" + Convert.ToDateTime(strStartDate).ToString("yyyy.MM.dd") + "'");
                                                    if (_belgekontrol != "0")
                                                    {
                                                        continue;
                                                    }
                                                    _kod = "INSERT INTO " + comboBox1.Text + "..Orders ([DocumentTypeId],[Number],[Date],[CustomerId],[CustomerAddressId],[CustomerName],[BranchId],[CashierId],[DocumentKindId],[UserId]  ,[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[SubDiscount1],[SubDiscount2],[SubDiscount3],[SubDiscount4],[SubTotal],[RowDiscountTotal],[SubDiscountTotal],[DiscountTotal],[MidTotal],[SpecialCommunicationTaxTotal],[ExciseTaxTotal],[ValueAddedTaxTotal],[ValueAddedTaxDiscount],[GrandTotal],[SpecialExpenseAmountTotal],[SpecialDiscountAmountTotal],[IsEWaybill],[EWaybillAlias],[EWaybillId],[EWaybillStatus],[EWaybillDescription],[IsEBill],[EBillAlias],[EBillId],[EBillStatus],[EBillDescription],[IsETrade],[ETradeId],[ETradeStatus],[ETradeDescription],[BusinessId],[EBillType],[DocumentDescription],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IntegrationStatusType],[EBillResponseId],[EBillResponse],[EBillResponseMessage],[EWaybillResponseId],[EWaybillResponse],[EWaybillResponseMessage],[ETradeResponseId],[ETradeResponse],[ETradeResponseMessage],[WarehouseTransactionId],[EBillScenario],[EArchiveDeliveryType],[IsLocked],[IsPrinted],[IsWriteToStock],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select '" + __forzabelgetipi + "','" + _number + "','" + strStartDate + "','" + __forzacariind + "',ISNULL((SELECT max(Id) from " + comboBox1.Text + "..CustomerAddresses where CustomerId='" + __forzacariind + "'),'00000000-0000-0000-0000-000000000000'),ISNULL((SELECT Name from " + comboBox1.Text + "..Customers where CustomerNumber='" + TanimRootClass.Succes[i].FIRMAKODU + "'),'00000000-0000-0000-0000-000000000000'),'" + __subeind + "','" + __kasaind + "','00000000-0000-0000-0000-000000000000','" + _forzakullaniciind + "','" + TanimRootClass.Succes[i].OZELKOD3 + "','" + TanimRootClass.Succes[i].OZELKOD4 + "','" + TanimRootClass.Succes[i].OZELKOD5 + "','" + TanimRootClass.Succes[i].OZELKOD6 + "','" + TanimRootClass.Succes[i].IND + "','" + TanimRootClass.Succes[i].ALT1ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ALT2ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ALT3ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ALT4ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ARATOPLAM.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].GT1.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].TOPLAMISKONTO.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].GT.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].TOPLAMISKONTO.ToString().Replace(",", ".") + "',0,0,'" + TanimRootClass.Succes[i].TOPKDV.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].KDVISK.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "',0,0,0,NULL,'00000000-0000-0000-0000-000000000000',1,'',0,'','00000000-0000-0000-0000-000000000000',1,'',0,'',1,'','" + __firmaind + "','',NULL,'" + __parabirimi + "','" + TanimRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "',2,'00000000-0000-0000-0000-000000000000',0,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000',0,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000',1,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000','','',NULL,0,1,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1";
                                                    // BelgelerLog disk I/O optimizasyonu
                                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                                    __forzaindmax = SqlIslemleri.TekVeriOku("SELECT Top 1 Id FROM " + comboBox1.Text + "..Orders Order By CreatedAt desc");
                                                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + comboBox1.Text + "..Orders SET  RowDiscountTotal='" + TanimRootClass.Succes[i].HISKONTO.ToString().Replace(",", ".") + "',DiscountTotal='" + TanimRootClass.Succes[i].GT.ToString().Replace(",", ".") + "',SubDiscountTotal='" + TanimRootClass.Succes[i].TOPLAMISKONTO.ToString().Replace(",", ".") + "',MidTotal='" + TanimRootClass.Succes[i].GT1.ToString().Replace(",", ".") + "' WHERE Id='" + __forzaindmax + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(TanimRootClass.Succes[i].OZELKOD6))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD6 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD6)>0 AND  BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(TanimRootClass.Succes[i].OZELKOD7))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD7 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD7)>0 AND  BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(TanimRootClass.Succes[i].OZELKOD8))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD8 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD8)>0 AND   BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(dt.Rows[i]["OZELKOD9"]))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD9 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD9)>0 AND   BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    _kod = "INSERT INTO   [" + comboBox1.Text + "].[dbo].[OrderDetails] (OrderId,[RowNumber],[ProductType],[ProductId],[ParentId],[ProductName],[Description1],[Description2],[Quantity],[ProductUnitId],[PurchasePrice],[ValueAddedTaxFreePrice],[ValueAddedTaxFreeAmount],[Discount1],[Discount2],[Discount3],[Discount4],[Discount5],[Discount6],[Discount7],[Discount8],[Discount9],[Discount10],[DiscountAmountTotal],[SubDiscountTotalOnRow],[DiscountedAmount],[SpecialCommunicationTaxRate] ,[SpecialCommunicationTaxAmount],[ExciseTaxRate],[ExciseTaxAmount],[ValueAddedTaxBase],[ValueAddedTaxRate],[ValueAddedTaxAmount]     ,[ValueAddedTaxExemptionRateId],[ValueAddedTaxDiscount],[RowAmount],[SpecialExpenseAmount],[SpecialDiscountAmount],[CostAmount],[UnitCost],[UnitCostCode],[ProjectId],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId]   ,[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[IsValueAddedTax],[ExemptionCode],[ApplyExemption],[NumberLine],[Maturity],[DeadLine],[IsWithholding],[WithholdingCode],[WithholdingRate],[WithholdingDescription],[WithholdingAmount],[GvsTopjRate],[KvsTopajRate],[ExchangeRegistrationRate],[RangeFundRate],[StampTaxRate],[QuantityMF],[QuantityGM],[PurchasePriceWithTax],[ExemptionInfo],[Cost],[CostWithVat],[CostCurrency],[CostCurrencyWithVat],[CostCurrencyRate],[CostCurrencyUnitId],[MergeId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],WarehouseId,TargetWarehouseId)  SELECT '" + __forzaindmax + "',ISNULL(SATIRNO,0) SATIRNO,0,(SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')),'00000000-0000-0000-0000-000000000000',LEFT(ISNULL(HR.MALINCINSI,''),200),'','',HR.MIKTAR AS ENVATER,(SELECT Top 1 Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId IN (SELECT Id FROM " + comboBox1.Text + "..Units WHERE Name=ISNULL(BR.BIRIMADI,'ADET')) and  ProductId=(SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),''))),ISNULL(HR." + _tipi + ",0)/ISNULL(NULLIF(HR.KUR,0),1),ISNULL(HR." + _tipi + ",0),MIKTAR*ISNULL(HR." + _tipi + ",0),ISNULL(ISK1,0),ISNULL(ISK2,0),ISNULL(ISK3,0),ISNULL(ISK4,0),ISNULL(ISK5,0),ISNULL(ISK6,0),0,0,0,0,((ISNULL(HR." + _tipi + ",0)*HR.MIKTAR)-HR.GERCEKTOPLAM)-ISNULL((SELECT SUM(ALT1+ALT2+ALT3+ALT4) FROM " + firma + donem + _tabloadi + "BASLIK WHERE IND=EVRAKNO),0),ISNULL((SELECT SUM(ALT1+ALT2+ALT3+ALT4) FROM " + firma + donem + _tabloadi + "BASLIK WHERE IND=EVRAKNO),0) AS ALT1,GERCEKTOPLAM,ISNULL(HR.OIV,0),0,ISNULL(HR.OTV,0),0,GERCEKTOPLAM,ISNULL(HR.KDV,0),((GERCEKTOPLAM*HR.KDV)/100)-CASE WHEN TEVKIFATTUTAR>0 THEN TEVKIFATTUTAR ELSE ISNULL((KDVTUTAR*HR.TEVKIFATORAN)/100,0) END ,ISNULL((SELECT Id  FROM [" + comboBox1.Text + "].[dbo].[ValueAddedTaxExemptionRates] WHERE CODE=HR.TEVKIFATKODU),'00000000-0000-0000-0000-000000000000'),0,GERCEKTOPLAM+((GERCEKTOPLAM*HR.KDV)/100)-(ISNULL(CASE WHEN TEVKIFATTUTAR>0 THEN TEVKIFATTUTAR ELSE ISNULL((KDVTUTAR*HR.TEVKIFATORAN)/100,0) END,0)),0,0,GERCEKTOPLAM,GERCEKTOPLAM,NULL,'00000000-0000-0000-0000-000000000000','" + __parabirimi + "',GERCEKTOPLAM,'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB',GERCEKTOPLAM,'" + TanimRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "',0,NULL,0,0,NULL,NULL,0,LEFT(ISNULL(HR.TEVKIFATKODU,''),50),0,LEFT(ISNULL(HR.TEVKIFATACIKLAMA,''),50),CASE WHEN ISNULL(TEVKIFATTUTAR,0)>0 THEN TEVKIFATTUTAR ELSE ISNULL((KDVTUTAR*HR.TEVKIFATORAN)/100,0) END ,0,0,0,0,0,HR.MIKTAR,HR.MIKTAR,(ISNULL(HR." + _tipi + ",0)*(1+CAST(HR.KDV AS FLOAT)/100))/ISNULL(NULLIF(HR.KUR,0),1),NULL,0,0,0,0,0,NULL,null,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + _ks + "','" + _ks + "' FROM " + comboBox2.Text + ".." + firma + donem + _tabloadi + "KALANSIPARIS AS HR  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON BR.IND=HR.BIRIMEX  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST ON ST.IND=HR.STOKNO WHERE EVRAKNO='" + TanimRootClass.Succes[i].IND + "' AND (SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')) IS  NOT NULL";
                                                    // BelgelerLog disk I/O optimizasyonu
                                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + firma + donem + _tabloadi + "BASLIK SET FORZA=1 WHERE BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND  IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    break;
                                                default:


                                                    // _ks zaten _cacheWarehouses onbelleginden alindi
                                                    _belgekontrol = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM " + comboBox1.Text + "..Documents WHERE DocumentTypeId='" + __forzabelgetipi + "' AND  Status=1 and Number='" + TanimRootClass.Succes[i].BELGENO + "' AND CustomerId='" + __forzacariind + "' AND CONVERT(nvarchar(10),date,102)='" + Convert.ToDateTime(strStartDate).ToString("yyyy.MM.dd") + "' AND ISNULL(SpecialCode5,'')='" + TanimRootClass.Succes[i].IND + "'");

                                                    if (_belgekontrol != "0")

                                                    {
                                                        _belgekontrol = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM " + comboBox1.Text + "..Documents WHERE DocumentTypeId='" + __forzabelgetipi + "' AND  Status=1 and Number='" + TanimRootClass.Succes[i].BELGENO + "' AND CustomerId='" + __forzacariind + "' AND CONVERT(nvarchar(10),date,102)='" + Convert.ToDateTime(strStartDate).ToString("yyyy.MM.dd") + "' AND ISNULL(SpecialCode5,'')='" + TanimRootClass.Succes[i].IND + "'");
                                                        SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + comboBox1.Text + "..Documents  set  IsWriteToCustomer='" + TanimRootClass.Succes[i].CARIHAREKETEYAZ + "',IsWriteToStock='" + TanimRootClass.Succes[i].STOKHAREKETEYAZ + "' WHERE Id='" + _belgekontrol + "'");
                                                        continue; // Bu kaydı atlar, sonraki satıra geçer
                                                    }

                                                    _kod = "INSERT INTO " + comboBox1.Text + "..Documents ([DocumentTypeId],[Number],[Date],[CustomerId],[CustomerAddressId],[CustomerName],[BranchId],[CashierId],[DocumentKindId],[UserId]  ,[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[SubDiscount1],[SubDiscount2],[SubDiscount3],[SubDiscount4],[SubTotal],[RowDiscountTotal],[SubDiscountTotal],[DiscountTotal],[MidTotal],[SpecialCommunicationTaxTotal],[ExciseTaxTotal],[ValueAddedTaxTotal],[ValueAddedTaxDiscount],[GrandTotal],[SpecialExpenseAmountTotal],[SpecialDiscountAmountTotal],[IsEWaybill],[EWaybillAlias],[EWaybillId],[EWaybillStatus],[EWaybillDescription],[IsEBill],[EBillAlias],[EBillId],[EBillStatus],[EBillDescription],[IsETrade],[ETradeId],[ETradeStatus],[ETradeDescription],[BusinessId],[EBillType],[DocumentDescription],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IntegrationStatusType],[EBillResponseId],[EBillResponse],[EBillResponseMessage],[EWaybillResponseId],[EWaybillResponse],[EWaybillResponseMessage],[ETradeResponseId],[ETradeResponse],[ETradeResponseMessage],[WarehouseTransactionId],[EBillScenario],[EArchiveDeliveryType],[IsLocked],[IsPrinted],[IsWriteToStock],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[AdditionalTaxTotal],[DeductedTotal],[IsOpen]) select '" + __forzabelgetipi + "','" + _number + "','" + strStartDate + "','" + __forzacariind + "',ISNULL((SELECT Id from " + comboBox1.Text + "..DocumentKinds where Name='" + TanimRootClass.Succes[i].OZELKOD5 + "'),'00000000-0000-0000-0000-000000000000'),NULL,'" + __subeind + "','" + __kasaind + "','00000000-0000-0000-0000-000000000000','" + _forzakullaniciind + "','" + TanimRootClass.Succes[i].OZELKOD3 + "','" + TanimRootClass.Succes[i].OZELKOD4 + "','" + TanimRootClass.Succes[i].OZELKOD5 + "','" + TanimRootClass.Succes[i].OZELKOD6 + "','" + TanimRootClass.Succes[i].IND + "','" + TanimRootClass.Succes[i].ALT1ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ALT2ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ALT3ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ALT4ISKORANI.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].ARATOPLAM.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].GT1.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].TOPLAMISKONTO.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].GT.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].TOPLAMISKONTO.ToString().Replace(",", ".") + "',0,0,'" + TanimRootClass.Succes[i].TOPKDV.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].KDVISK.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "',0,0,0,NULL,'00000000-0000-0000-0000-000000000000',1,'',0,'','00000000-0000-0000-0000-000000000000',1,'',0,'',1,'','" + __firmaind + "','',NULL,'" + __parabirimi + "','" + TanimRootClass.Succes[i].DTUTAR.ToString().Replace(",", ".") + "','" + TanimRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "',2,'00000000-0000-0000-0000-000000000000',0,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000',0,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000',1,'Yanıtlanmadı','00000000-0000-0000-0000-000000000000','','',NULL,0,'" + TanimRootClass.Succes[i].STOKHAREKETEYAZ.ToString() + "','" + TanimRootClass.Succes[i].CARIHAREKETEYAZ.ToString() + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,NULL,NULL,NULL";


                                                    // BelgelerLog disk I/O optimizasyonu
                                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                                    __forzaindmax = SqlIslemleri.TekVeriOku("SELECT Top 1 Id FROM " + comboBox1.Text + "..Documents Order By CreatedAt desc");
                                                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + comboBox1.Text + "..Documents SET  RowDiscountTotal='" + TanimRootClass.Succes[i].HISKONTO.ToString().Replace(",", ".") + "',DiscountTotal='" + TanimRootClass.Succes[i].GT.ToString().Replace(",", ".") + "',SubDiscountTotal='" + TanimRootClass.Succes[i].TOPLAMISKONTO.ToString().Replace(",", ".") + "',MidTotal='" + TanimRootClass.Succes[i].GT1.ToString().Replace(",", ".") + "' WHERE Id='" + __forzaindmax + "'");
                                                    switch (TanimRootClass.Succes[i].BELGETIPI.ToString())
                                                    {
                                                        case "20":
                                                        case "165":
                                                        case "25":
                                                        case "136":
                                                        case "147":
                                                        case "149":
                                                        case "150":
                                                        case "21":
                                                        case "30":
                                                        case "22":
                                                        case "23":
                                                        case "45":
                                                        case "46":
                                                            __forzaindmaxsatfat = __forzaindmax;
                                                            __forzaindmaxsatirs = "00000000-0000-0000-0000-000000000000";
                                                            __forzaindmaxstkcik = "00000000-0000-0000-0000-000000000000";
                                                            break;

                                                        case "26":
                                                        case "27":
                                                        case "28":
                                                        case "29":
                                                            __forzaindmaxsatirs = __forzaindmax;
                                                            __forzaindmaxsatfat = "00000000-0000-0000-0000-000000000000";
                                                            __forzaindmaxstkcik = "00000000-0000-0000-0000-000000000000";
                                                            break;


                                                        case "31":
                                                        case "90":
                                                        case "32":
                                                        case "33":
                                                        case "35":
                                                        case "34":
                                                        case "93":
                                                        case "94":
                                                        case "96":
                                                        case "97":
                                                            __forzaindmaxsatirs = "00000000-0000-0000-0000-000000000000";
                                                            __forzaindmaxsatfat = "00000000-0000-0000-0000-000000000000";
                                                            __forzaindmaxstkcik = __forzaindmax;
                                                            break;
                                                        default:
                                                            __forzaindmaxsatfat = __forzaindmax;
                                                            __forzaindmaxsatirs = "00000000-0000-0000-0000-000000000000";
                                                            __forzaindmaxstkcik = "00000000-0000-0000-0000-000000000000";
                                                            break;
                                                    }

                                                    if (!string.IsNullOrEmpty(Convert.ToString(TanimRootClass.Succes[i].OZELKOD6))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD6 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD6)>0 AND  BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(TanimRootClass.Succes[i].OZELKOD7))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD7 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD7)>0 AND  BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(TanimRootClass.Succes[i].OZELKOD8))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD8 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD8)>0 AND   BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    if (!string.IsNullOrEmpty(Convert.ToString(dt.Rows[i]["OZELKOD9"]))) SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO " + comboBox1.Text + "..DocumentCategories (DocumentId,CategoryId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) SELECT '" + _ks + "',(SELECT Top 1 Id FROM " + comboBox1.Text + "..Categories where Name=OZELKOD9 AND Type=3),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + "..TBLANLIKVIEW WHERE  LEN(OZELKOD9)>0 AND   BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND IND='" + TanimRootClass.Succes[i].IND + "'");
                                                    _kod = "INSERT INTO   [" + comboBox1.Text + "].[dbo].[DocumentDetails] ([VoucherId],[WaybillId],[BillId],[RowNumber],[ProductType],[ProductId],[ParentId],[ProductName],[Description1],[Description2],[Quantity],[ProductUnitId],[PurchasePrice],[ValueAddedTaxFreePrice],[ValueAddedTaxFreeAmount],[Discount1],[Discount2],[Discount3],[Discount4],[Discount5],[Discount6],[Discount7],[Discount8],[Discount9],[Discount10],[DiscountAmountTotal],[SubDiscountTotalOnRow],[DiscountedAmount],[SpecialCommunicationTaxRate] ,[SpecialCommunicationTaxAmount],[ExciseTaxRate],[ExciseTaxAmount],[ValueAddedTaxBase],[ValueAddedTaxRate],[ValueAddedTaxAmount],[ValueAddedTaxExemptionRateId],[ValueAddedTaxDiscount],[RowAmount],[SpecialExpenseAmount],[SpecialDiscountAmount],[CostAmount],[UnitCost],[UnitCostCode],[ProjectId],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId]  ,[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[IsValueAddedTax],[ExemptionCode],[ApplyExemption],[NumberLine],[Maturity],[DeadLine],[IsWithholding],[WithholdingCode],[WithholdingRate],[WithholdingDescription],[WithholdingAmount],[GvsTopjRate],[KvsTopajRate],[ExchangeRegistrationRate],[RangeFundRate],[StampTaxRate],[OrderTransactionId],[QuantityMF],[QuantityGM],[PurchasePriceWithTax],[ExemptionInfo],[WarehouseTransactionState],[Cost],[CostWithVat],[CostCurrency],[CostCurrencyWithVat],[CostCurrencyRate],[CostCurrencyUnitId],[MergeId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ExciseTaxBase],WarehouseId,TargetWarehouseId)  SELECT '" + __forzaindmaxstkcik + "','" + __forzaindmaxsatirs + "', '" + __forzaindmaxsatfat + "',ISNULL(SATIRNO,0) SATIRNO,0,(SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')),'00000000-0000-0000-0000-000000000000',LEFT(ISNULL(HR.MALINCINSI,''),200),LEFT(ISNULL(HR.ACIKLAMA,''),200),HR.STOKTIPI,HR.MIKTAR AS ENVATER,(SELECT Top 1 Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId IN (SELECT Id FROM " + comboBox1.Text + "..Units WHERE Name=ISNULL(BR.BIRIMADI,'ADET')) and  ProductId=(SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),''))),ISNULL(HR." + _tipi + ",0)/ISNULL(NULLIF(HR.KUR,0),1),ISNULL(HR." + _tipi + ",0),MIKTAR*ISNULL(HR." + _tipi + ",0),ISNULL(ISK1,0),ISNULL(ISK2,0),ISNULL(ISK3,0),ISNULL(ISK4,0),ISNULL(ISK5,0),ISNULL(ISK6,0),0,0,0,0,((ISNULL(HR." + _tipi + ",0)*HR.MIKTAR)-HR.GERCEKTOPLAM)-ISNULL((SELECT SUM(ALT1+ALT2+ALT3+ALT4) FROM " + firma + donem + _tabloadi + "BASLIK WHERE IND=EVRAKNO),0),ISNULL((SELECT SUM(ALT1+ALT2+ALT3+ALT4) FROM " + firma + donem + _tabloadi + "BASLIK WHERE IND=EVRAKNO),0) AS ALT1,GERCEKTOPLAM,ISNULL(HR.OIV,0),0,ISNULL(HR.OTV,0),0,GERCEKTOPLAM,ISNULL(HR.KDV,0),((GERCEKTOPLAM*HR.KDV)/100)-CASE WHEN TEVKIFATTUTAR>0 THEN TEVKIFATTUTAR ELSE ISNULL((KDVTUTAR*HR.TEVKIFATORAN)/100,0) END ,ISNULL((SELECT Id  FROM [" + comboBox1.Text + "].[dbo].[ValueAddedTaxExemptionRates] WHERE CODE=HR.TEVKIFATKODU),'00000000-0000-0000-0000-000000000000'),CASE WHEN ISNULL(TEVKIFATTUTAR,0)>0 THEN TEVKIFATTUTAR ELSE ISNULL((KDVTUTAR*HR.TEVKIFATORAN)/100,0) END,GERCEKTOPLAM+((GERCEKTOPLAM*HR.KDV)/100)-(ISNULL(CASE WHEN TEVKIFATTUTAR>0 THEN TEVKIFATTUTAR ELSE ISNULL((KDVTUTAR*HR.TEVKIFATORAN)/100,0) END,0)),ISNULL(MASRAF,0),ISNULL(INDIRIM,0),GERCEKTOPLAM,GERCEKTOPLAM,NULL,'00000000-0000-0000-0000-000000000000','" + __parabirimi + "',GERCEKTOPLAM/ISNULL(NULLIF(HR.KUR,0),1),'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB',GERCEKTOPLAM,HR.KUR,HR.KUR,0,NULL,0,0,NULL,NULL,0,LEFT(ISNULL(HR.TEVKIFATKODU,''),50),0,LEFT(ISNULL(HR.TEVKIFATACIKLAMA,''),50),CASE WHEN ISNULL(TEVKIFATTUTAR,0)>0 THEN TEVKIFATTUTAR ELSE ISNULL((KDVTUTAR*HR.TEVKIFATORAN)/100,0) END ,0,0,0,0,0,NULL,HR.MIKTAR,HR.MIKTAR,(ISNULL(HR." + _tipi + ",0)*(1+CAST(HR.KDV AS FLOAT)/100))/ISNULL(NULLIF(HR.KUR,0),1),NULL,NULL,0,0,0,0,0,NULL,null,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,NULL,'" + _ks + "','" + _ks + "' FROM " + comboBox2.Text + ".." + firma + donem + _tabloadi + "HAREKET AS HR  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON BR.IND=HR.BIRIMEX  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST ON ST.IND=HR.STOKNO WHERE ISNULL(KUR,0)<>0 AND  EVRAKNO='" + TanimRootClass.Succes[i].IND + "' AND (SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')) IS  NOT NULL AND (SELECT Top 1 Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId IN (SELECT Id FROM " + comboBox1.Text + "..Units WHERE Name=ISNULL(BR.BIRIMADI,'ADET')) and  ProductId=(SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),''))) IS NOT NULL";
                                                    // BelgelerLog disk I/O optimizasyonu
                                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                                    // Atomik butunluk korumasi: Detay satiri yazilmadiysa yarim belge basligini geri al (Rollback) ve FORZA=1 isaretleme
                                                    string _detKontrol = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM " + comboBox1.Text + "..DocumentDetails WHERE BillId='" + __forzaindmax + "' OR WaybillId='" + __forzaindmax + "' OR VoucherId='" + __forzaindmax + "'");
                                                    if (_detKontrol == "0")
                                                    {
                                                        SqlIslemleri.InsertUpdateDeleteYap("DELETE FROM " + comboBox1.Text + "..DocumentCategories WHERE DocumentId='" + __forzaindmax + "'");
                                                        SqlIslemleri.InsertUpdateDeleteYap("DELETE FROM " + comboBox1.Text + "..Documents WHERE Id='" + __forzaindmax + "'");
                                                        WriteLog("ROLLBACK (Detaysiz yarim belge silindi): " + _number, "AktarilmayanBelgeler");
                                                        continue;
                                                    }

                                                    /*_kod = "update  " + comboBox1.Text + "..DocumentDetails  set ValueAddedTaxDiscount='"+TanimRootClass.Succes[i].IND.ToString().Replace(",",".TanimRootClass.Succes[i].IND")+"'  where VoucherId='" + __forzaindmax + "' AND ISNULL(ValueAddedTaxDiscount,0)=0";
                                                        SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                                     */


                                                    // BelgelerLog disk I/O optimizasyonu




                                                    switch (TanimRootClass.Succes[i].BELGETIPI.ToString())
                                                    {
                                                        case "20":
                                                        case "165":
                                                        case "25":
                                                        case "136":
                                                        case "147":
                                                        case "21":
                                                        case "30":
                                                        case "22":
                                                        case "23":
                                                        case "45":
                                                        case "46":

                                                            _kod = "INSERT INTO " + comboBox1.Text + "..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price]) SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,ISNULL((SELECT TOP 1 Factor FROM " + comboBox1.Text + "..ProductUnits WHERE Id=hr.ProductUnitId),1),hr.Quantity*ISNULL((SELECT TOP 1 Factor FROM " + comboBox1.Text + "..ProductUnits WHERE Id=hr.ProductUnitId),1),'" + __forzabelgetipiinput + "', '" + _ks + "',hr.CreatedAt,(select UnitId from " + comboBox1.Text + ".. ProductUnits where Id=hr.ProductUnitId),hr.BillId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,hr.PurchasePrice FROM " + comboBox1.Text + ".. DocumentDetails as hr WHERE hr.BillId='" + __forzaindmaxsatfat + "'";
                                                            // BelgelerLog disk I/O optimizasyonu
                                                            SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                                            break;

                                                        case "26":
                                                        case "27":
                                                        case "28":
                                                        case "29":

                                                            _kod = "INSERT INTO " + comboBox1.Text + "..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price]) SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,ISNULL((SELECT TOP 1 Factor FROM " + comboBox1.Text + "..ProductUnits WHERE Id=hr.ProductUnitId),1),hr.Quantity*ISNULL((SELECT TOP 1 Factor FROM " + comboBox1.Text + "..ProductUnits WHERE Id=hr.ProductUnitId),1),'" + __forzabelgetipiinput + "', '" + _ks + "',hr.CreatedAt,(select UnitId from " + comboBox1.Text + ".. ProductUnits where Id=hr.ProductUnitId),hr.WaybillId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,hr.PurchasePrice FROM " + comboBox1.Text + ".. DocumentDetails as hr WHERE hr.WaybillId='" + __forzaindmaxsatirs + "'";
                                                            // BelgelerLog disk I/O optimizasyonu
                                                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                                            break;
                                                        case "31":
                                                        case "90":
                                                        case "32":
                                                        case "33":
                                                        case "35":
                                                        case "34":
                                                        case "93":
                                                        case "94":
                                                        case "95":
                                                        case "96":
                                                        case "97":
                                                            __forzaindmax = __forzaindmaxstkcik;
                                                            _kod = "INSERT INTO " + comboBox1.Text + "..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price]) SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,ISNULL((SELECT TOP 1 Factor FROM " + comboBox1.Text + "..ProductUnits WHERE Id=hr.ProductUnitId),1),hr.Quantity*ISNULL((SELECT TOP 1 Factor FROM " + comboBox1.Text + "..ProductUnits WHERE Id=hr.ProductUnitId),1),'" + __forzabelgetipiinput + "', '" + _ks + "',hr.CreatedAt,(select UnitId from " + comboBox1.Text + ".. ProductUnits where Id=hr.ProductUnitId),hr.VoucherId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,hr.PurchasePrice FROM " + comboBox1.Text + ".. DocumentDetails as hr WHERE hr.VoucherId='" + __forzaindmaxstkcik + "'";
                                                            // BelgelerLog disk I/O optimizasyonu
                                                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                                            break;
                                                        case "149":
                                                        case "150":
                                                            break;
                                                        default:
                                                            __forzaindmax = __forzaindmaxsatfat;
                                                            _kod = "INSERT INTO " + comboBox1.Text + "..Inventories ([ProductId],[ProcessQuantity],[ProcessUnitId],[Factor],[InventoryQuantity],[IsInput],[WarehouseId],[Date],[MainUnitId],[DocumentId],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[ProductUnitId],[Remainder],[Price]) SELECT hr.ProductId,hr.Quantity,hr.ProductUnitId,ISNULL((SELECT TOP 1 Factor FROM " + comboBox1.Text + "..ProductUnits WHERE Id=hr.ProductUnitId),1),hr.Quantity*ISNULL((SELECT TOP 1 Factor FROM " + comboBox1.Text + "..ProductUnits WHERE Id=hr.ProductUnitId),1),'" + __forzabelgetipiinput + "', '" + _ks + "',hr.CreatedAt,(select UnitId from " + comboBox1.Text + ".. ProductUnits where Id=hr.ProductUnitId),hr.BillId,hr.Id,hr.CreatedUserId,hr.CreatedAt,hr.UpdatedUserId,hr.UpdatedAt,hr.Status,hr.ProductUnitId,hr.Quantity,hr.PurchasePrice FROM " + comboBox1.Text + ".. DocumentDetails as hr WHERE hr.BillId='" + __forzaindmaxsatfat + "'";
                                                            // BelgelerLog disk I/O optimizasyonu
                                                            SqlIslemleri.InsertUpdateDeleteYap(_kod);


                                                            break;
                                                    }





                                                    /*_kod = "INSERT INTO " + comboBox1.Text + ".[dbo].[UnitCostByDates] ([Date],[BusinessId],[WarehouseId],[ProductId],[Price],[BranchId],[UnitId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT Date,'" + __firmaind + "',WarehouseId,ProductId,Price,'" + __subeind + "',ProcessUnitId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status FROM " + comboBox1.Text + "..Inventories as hr WHERE DocumentId='" + __forzaindmax + "' and  hr.Id=(SELECT top 1 Id  from  " + comboBox1.Text + ".[dbo].Inventories  order by CreatedAt desc)";*/
                                                    _kod = "INSERT INTO " + comboBox1.Text + ".[dbo].[UnitCostByDates] ([Date],[BusinessId],[WarehouseId],[ProductId],[Price],[BranchId],[UnitId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT Date,'" + __firmaind + "',WarehouseId,ProductId,Price,'" + __subeind + "',ProcessUnitId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status FROM " + comboBox1.Text + "..Inventories as hr WHERE DocumentId='" + __forzaindmax + "'";
                                                    // BelgelerLog disk I/O optimizasyonu
                                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);





                                                    string __lotnumara = SqlIslemleri.TekVeriOku("select COUNT(*) from " + comboBox1.Text + "..DocumentDetails where Description2='29' and  Id=(SELECT top 1 Id  from  " + comboBox1.Text + ".[dbo].DocumentDetails  order by CreatedAt desc)");

                                                    WriteLog("Lot Sayisi:" + __lotnumara, "BelgelerLog");
                                                    if (__lotnumara != "0")
                                                    {

                                                        _kod = "INSERT INTO " + comboBox1.Text + ".[dbo].[ProductSeries] ([ProductUnitId],[LotNumber],[DocumentDetailId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],quantity,LotDate) select ProductUnitId,Description1,Id,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status,quantity,CASE  WHEN Description1 LIKE '%¦%'  AND ISDATE(SUBSTRING(Description1, CHARINDEX('¦',Description1)+1,10)) = 1  THEN CONVERT(date, SUBSTRING(Description1, CHARINDEX('¦',Description1)+1,10),104)  ELSE '2026-01-01' END  from " + comboBox1.Text + "..DocumentDetails where Description2='29' and  Id=(SELECT top 1 Id  from  " + comboBox1.Text + ".[dbo].DocumentDetails  order by CreatedAt desc)";
                                                        WriteLog(_kod, "SeriNoStokDevirLog");
                                                        SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                                        _kod = "INSERT INTO " + comboBox1.Text + ".[dbo].[InventoryProductSeries] ([InventoryId],[ProductSeriesId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status] ) select tt.Id, (SELECT Top 1  Id FROM " + comboBox1.Text + "..ProductSeries ORDER BY CreatedAt DESC),CreatedUserId,GETDATE(),UpdatedUserId,GETDATE(),Status  from " + comboBox1.Text + "..Inventories as tt  WHERE tt.Id IN (SELECT TOP 1 Id from " + comboBox1.Text + "..Inventories order by CreatedAt desc)";
                                                        WriteLog(_kod, "SeriNoStokDevirLog");
                                                        SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                                    }







                                                    _kod = "UPDATE " + firma + donem + _tabloadi + "BASLIK SET FORZA=1 WHERE BELGETIPI='" + TanimRootClass.Succes[i].BELGETIPI + "' AND  IND='" + TanimRootClass.Succes[i].IND + "'";
                                                    // BelgelerLog disk I/O optimizasyonu
                                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                                    break;
                                            }
                                            break;

                                        default:
                                            WriteLog("Belge Tipi:" + TanimRootClass.Succes[i].BELGETIPI.ToString(), "AktarilmayanBelgeler");
                                            belgegönder(TanimRootClass.Succes[i].BELGETIPI.ToString());
                                            string _ks2 = ("SELECT ST.STOKKODU,ST.MALINCINSI FROM " + comboBox2.Text + ".." + firma + donem + _tabloadi + "HAREKET AS HR  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON BR.IND=HR.BIRIMEX  LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST ON ST.IND=HR.STOKNO WHERE EVRAKNO='" + TanimRootClass.Succes[i].IND + "' AND (SELECT Top 1 Id FROM " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')) IS NULL");
                                            DataTable dt1 = SqlIslemleri.VerileriTabloyaDoldur(_ks2);
                                            string jsonString1 = JsonConvert.SerializeObject(dt1);
                                            jsonString1 = jsonString1.ToString();
                                            jsonString1 = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString1.ToString() + "}";

                                            WriteLog(_number, "AktarilmayanBelgeler");
                                            WriteLog(jsonString1, "AktarilmayanBelgeler");
                                            break;
                                    }

                                    break;
                            }


                            break;

                    }


                    SqlIslemleri.InsertUpdateDeleteYap("update " + comboBox1.Text + ".[dbo].DocumentDetails set Maturity=(select Date from " + comboBox1.Text + ".[dbo].Documents where Id=" + comboBox1.Text + ".[dbo].DocumentDetails.BillId)");
                }
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "SerVisHataLog");
                HataKaydet(ex);

                WriteLog(ex.ToString(), "BelgelerLog");

            }



        }

        void bankalar(string firma, string donem)
        {

            try
            {
                if (rbAktarimServis != null && rbAktarimServis.Checked)
                {
                    string bankaSql = "SELECT KOD, ISNULL(ADI,KOD) AS ADI, ISNULL(IBAN,'') AS IBAN, ISNULL(HESAPNO,'') AS HESAPNO, ISNULL(STATUS,1) AS STATUS FROM " + comboBox2.Text + ".." + firma + "TBLBANKALAR WHERE " + __BankaKart + "";
                    DataTable bankaTablo = SqlIslemleri.VerileriTabloyaDoldur(bankaSql);
                    ApiAktarimSonuc bankaSonuc = ApiAktarimciOlustur().BankaAktar(bankaTablo);
                    ApiAdimSonucu("Bankalar", "Banka", bankaSonuc);
                    return;
                }

                string _sqlkodu = "SELECT KOD AS KOD,ADI AS DEPOADI,ISNULL(STATUS,1) AS STATUS FROM " + comboBox2.Text + ".." + firma + "TBLBANKALAR WHERE " + __BankaKart + "";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);
                /*WriteLog(jsonString, "BankalarLog");*/
                progressBar1.Maximum = TanimRootClass.Succes.Count();

                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;
                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[BankAccounts] WHERE  [BankAccountName]='" + TanimRootClass.Succes[i].KOD + "' AND ISNULL(CustomerId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000'");
                    switch (_ks)
                    {
                        case "0":
                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[BankAccounts] ([CustomerId],[BusinessId],[CurrencyUnitId],[BankBranchId],[Iban],[AccountNumber],[BankAccountName],[OpenDate],[TotalBalance],[TotalCreditBalance],[TotalCreditCardBalance],[BlockBalanceLimit],[BlockCreditLimit],[IntegratorId],[BankAccountTypeId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select '00000000-0000-0000-0000-000000000000','" + __firmaind + "','" + __parabirimi + "','7FD3029A-AE0D-43A7-8791-005BA24FCB4B',IBAN,HESAPNO,KOD,'0001-01-01 00:00:00.0000000',0,0, 0,0,0,'00000000-0000-0000-0000-000000000000','6B000522-1EC7-4AAF-B030-08DA9CA021CD','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLBANKALAR WHERE KOD   ='" + TanimRootClass.Succes[i].KOD + "'");
                            WriteLog(_kod, "BankalarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);






                            break;
                        default:
                            break;
                    }

                }
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "SerVisHataLog");
                HataKaydet(ex);

                WriteLog(ex.ToString(), "BankalarLog");

            }



        }



        void Cariler(string firma, string donem, string genel)
        {

            string _özelkod;

            try
            {
                if (rbAktarimServis != null && rbAktarimServis.Checked)
                {
                    string cariSql = "SELECT CAR.FIRMAKODU, CAR.FIRMAADI, ISNULL(CAR.UNVAN,'') AS UNVAN, ISNULL(CAR.VERGINO,'') AS VERGINO, ISNULL((SELECT TOP 1 TCKIMLIKNO FROM " + comboBox2.Text + ".." + firma + "TBLKREMUSCUZDAN WHERE MUSTERINO=CAR.IND),'') AS TCKN, ISNULL(CAR.VERGIDAIRESI,'') AS VERGIDAIRESI, LEFT(ISNULL(CAR.EMAIL,''),50) AS EMAIL, ISNULL(CAR.TELEFON1,'') AS TELEFON1, ISNULL(CAR.TELEFON2,'') AS TELEFON2, ISNULL(CAR.TELEFON3,'') AS TELEFON3, ISNULL(CAR.ADI,'') AS ADI, ISNULL(CAR.SOYADI,'') AS SOYADI, ISNULL(CAR.ISLETMETURU,0) AS ISLETMETURU, ISNULL(CAR.FIRMATIPI,0) AS FIRMATIPI, ISNULL(CAR.EFATURASENARYO,'') AS EFATURASENARYO, ISNULL(CAR.STATUS,1) AS STATUS, ISNULL(CAST(CAR.ADRESPOSTA AS NVARCHAR(500)),'') AS ADRESPOSTA, ISNULL(CAST(CAR.ADRESFATURA AS NVARCHAR(500)),'') AS ADRESFATURA, ISNULL(CAST(CAR.ADRESSEVK AS NVARCHAR(500)),'') AS ADRESSEVK, ISNULL(CAR.ALIAS,'') AS ALIAS, ISNULL(CAR.EIRSALIYEALIAS,'') AS EIRSALIYEALIAS, ISNULL(CAR.SEHIR,'') AS SEHIR, ISNULL(CAR.IL,'') AS IL, ISNULL(CAR.POSTAKODU,'') AS POSTAKODU, ISNULL(CAR.KOD1,'') AS KOD1, ISNULL(CAR.KOD2,'') AS KOD2, ISNULL(CAR.KOD3,'') AS KOD3, ISNULL(CAR.KOD4,'') AS KOD4, ISNULL(CAR.KOD5,'') AS KOD5, ISNULL(CAR.KOD6,'') AS KOD6, ISNULL(CAR.KOD7,'') AS KOD7 FROM " + comboBox2.Text + ".." + firma + "TBLCARI AS CAR WHERE (" + __CariKart + ") AND LEN(CAR.FIRMAKODU)>0";
                    DataTable cariTablo = CalistirApiGorevi(() => SqlIslemleri.VerileriTabloyaDoldur(cariSql));
                    bool firmaBazliCari = (this.checkBox1 != null && this.checkBox1.Checked);
                    ForzaApiAktarim cariAktarimci = ApiAktarimciOlustur();
                    ApiAktarimSonuc cariSonuc = CalistirApiGorevi(() => cariAktarimci.CariAktar(cariTablo, firmaBazliCari));
                    ApiAdimSonucu((genel == "1") ? "Cariler Genel" : "Cariler", "Cari", cariSonuc);
                    return;
                }

                string _sqlkodu = "SELECT FIRMAKODU AS KOD,FIRMAADI AS DEPOADI,ISNULL(STATUS,1) AS STATUS FROM " + comboBox2.Text + ".." + firma + "TBLCARI WHERE " + __CariKart + "";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);
                /*WriteLog(jsonString, "CarilerLog");*/
                progressBar1.Maximum = TanimRootClass.Succes.Count();

                for (int i = 1; i < 8; i++)
                {

                    switch (i)
                    {
                        case 1:
                            _özelkod = "CariTur";
                            break;
                        case 2:
                            _özelkod = "CariGrup";
                            break;
                        case 3:
                            _özelkod = "CariSınıf";
                            break;
                        case 4:
                            _özelkod = "4-ÖK (P)";
                            break;
                        case 5:
                            _özelkod = "5-ÖK (P)";
                            break;
                        case 6:
                            _özelkod = "6-ÖK";
                            break;
                        case 7:
                            _özelkod = "7-ÖK";
                            break;

                        default:
                            _özelkod = "Bos";
                            break;
                    }



                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(*) AS KS  FROM " + comboBox1.Text + "..CategoryLables where Name='" + _özelkod + "'");
                    switch (_ks)
                    {
                        case "0":
                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[CategoryLables] ([Name],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) select '" + _özelkod + "',1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE()");
                            WriteLog(_kod, "CarilerLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            _ks = SqlIslemleri.TekVeriOku("SELECT MAX(Id)  FROM " + comboBox1.Text + "..CategoryLables where Name='" + _özelkod + "'");
                            _kod = ("INSERT INTO  " + comboBox1.Text + "..Categories (ParentCategoryId, [Name],CategoryLableId,Type,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) select '00000000-0000-0000-0000-000000000000',ISNULL(KOD" + i + ",'') AS KOD1,'" + _ks + "',2,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLCARI WHERE KOD" + i + " NOT IN (SELECT Name FROM " + comboBox1.Text + "..Categories where CategoryLableId='" + _ks + "' AND Type=2) GROUP BY KOD" + i + "");
                            WriteLog(_kod, "CarilerLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                        default:
                            _ks = SqlIslemleri.TekVeriOku("SELECT MAX(Id)  FROM " + comboBox1.Text + "..CategoryLables where Name='" + _özelkod + "'");
                            _kod = ("INSERT INTO  " + comboBox1.Text + "..Categories (ParentCategoryId, [Name],CategoryLableId,Type,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) select '00000000-0000-0000-0000-000000000000',ISNULL(KOD" + i + ",'') AS KOD1,'" + _ks + "',2,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLCARI WHERE KOD" + i + " NOT IN (SELECT Name FROM " + comboBox1.Text + "..Categories where CategoryLableId='" + _ks + "' AND Type=2) GROUP BY KOD" + i + "");
                            WriteLog(_kod, "CarilerLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;


                    }

                }



                if (genel == "0")
                {


                    yazi = baglantiCumlesi;
                    contest = new SqlConnection(yazi.Replace("\\", ""));
                    contest.Open();

                    _kod = ("INSERT INTO  [" + comboBox1.Text + "].[dbo].[Customers] ([CustomerNumber],[Name],[ShortName],[IsCompany],[Vkn],[Tckn],[TaxOffice],[Email],[Phone],[Fax],[SecretInfo],[MainCustomerId],[CurrencyUnitId],[MaturityOption],[FirstName],[LastName],[Mobile],[IsEBill],[IsEWaybill]  ,[Scenario],[EArchiveDeliveryType],[CustomerType],[CompanyName],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])  select FIRMAKODU,FIRMAADI,FIRMAADI,CASE WHEN ISNULL(ISLETMETURU,0)=0 THEN 1 ELSE 0 END,ISNULL(VERGINO,''),ISNULL((SELECT TOP 1  TCKIMLIKNO FROM " + comboBox2.Text + ".." + firma + "TBLKREMUSCUZDAN WHERE MUSTERINO=CAR.IND),''),ISNULL(VERGIDAIRESI,''),LEFT(EMAIL,50),TELEFON1,TELEFON2,NULL,NULL,'" + __parabirimi + "',0,ISNULL(ADI,'ADI'),ISNULL(SOYADI,'SOYADI'),TELEFON3,NULL,NULL,CAR.EFATURASENARYO,'ELEKTRONİK',CASE WHEN FIRMATIPI=1 THEN 0 WHEN FIRMATIPI=2 THEN 1 WHEN  FIRMATIPI=9 THEN  4 WHEN FIRMATIPI=12 THEN 3   ELSE 0 END,UNVAN,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),CASE WHEN ISNULL(CAR.STATUS,1)=1 THEN 1 ELSE 0 END  AS STATUS FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE " + __CariKart + "  AND LEN(CAR.FIRMAKODU)>0 AND  CAR.FIRMAKODU NOT IN ( SELECT CustomerNumber FROM [" + comboBox1.Text + "].[dbo].[Customers])");
                    WriteLog(_kod, "CarilerLog");
                    da = new SqlDataAdapter(_kod, contest);
                    da.SelectCommand.ExecuteNonQuery();


                    SqlIslemleri.InsertUpdateDeleteYap("DELETE  " + comboBox1.Text + "..CustomerAddresses");
                    SqlIslemleri.InsertUpdateDeleteYap("DELETE  " + comboBox1.Text + "..CustomerCategories");


                    _kod = "";

                    _kod = " INSERT INTO [" + comboBox1.Text + "].[dbo].[CustomerAddresses] ([CustomerId],[AddressTitle],[Address],[CreatedUserId],[CreatedAt],[UpdatedUserId] ,[UpdatedAt],[Status],EbillApk,Ewaybillapk,CountryId,CityId,TownId,PostCode) SELECT (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),'ADRESPOSTA',ADRESPOSTA,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1, ISNULL(ALIAS,''),ISNULL(EIRSALIYEALIAS,''),'" + _türkiyeid + "',ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Cities where Name=CAR.SEHIR),'00000000-0000-0000-0000-000000000000'),ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Towns where Name=CAR.IL),'00000000-0000-0000-0000-000000000000'),ISNULL(POSTAKODU,'') FROM " + comboBox2.Text + ".." + firma + "TBLCARI AS CAR WHERE ISNULL(CAST(ADRESPOSTA AS NVARCHAR(100)),'')<>'' ";
                    _kod = _kod + " INSERT INTO [" + comboBox1.Text + "].[dbo].[CustomerAddresses] ([CustomerId],[AddressTitle],[Address],[CreatedUserId],[CreatedAt],[UpdatedUserId] ,[UpdatedAt],[Status],EbillApk,Ewaybillapk,CountryId,CityId,TownId,PostCode ) SELECT (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),'ADRESFATURA',ADRESFATURA,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1, ISNULL(ALIAS,''),ISNULL(EIRSALIYEALIAS,''),'" + _türkiyeid + "',ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Cities where Name=CAR.SEHIR),'00000000-0000-0000-0000-000000000000'),ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Towns where Name=CAR.IL),'00000000-0000-0000-0000-000000000000'),ISNULL(POSTAKODU,'') FROM " + comboBox2.Text + ".." + firma + "TBLCARI AS CAR WHERE ISNULL(CAST(ADRESFATURA AS NVARCHAR(100)),'')<>'' ";
                    _kod = _kod + " INSERT INTO [" + comboBox1.Text + "].[dbo].[CustomerAddresses] ([CustomerId],[AddressTitle],[Address],[CreatedUserId],[CreatedAt],[UpdatedUserId] ,[UpdatedAt],[Status],EbillApk,Ewaybillapk,CountryId,CityId,TownId,PostCode ) SELECT (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),'ADRESSEVK',ADRESSEVK,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1, ISNULL(ALIAS,''),ISNULL(EIRSALIYEALIAS,''),'" + _türkiyeid + "',ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Cities where Name=CAR.SEHIR),'00000000-0000-0000-0000-000000000000'),ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Towns where Name=CAR.IL),'00000000-0000-0000-0000-000000000000'),ISNULL(POSTAKODU,'') FROM " + comboBox2.Text + ".." + firma + "TBLCARI AS CAR WHERE ISNULL(CAST(ADRESSEVK AS NVARCHAR(100)),'')<>'' ";
                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),(SELECT  TOP 1 Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD1 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='CariTur')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU) IS NOT NULL AND LEN(ISNULL(CAR.KOD1,''))>0  ";
                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD2 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='CariGrup')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU) IS NOT NULL AND   LEN(ISNULL(CAR.KOD2,''))>0  ";
                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD3 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='CariSınıf')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU) IS NOT NULL AND   LEN(ISNULL(CAR.KOD3,''))>0 ";
                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD4 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='4-ÖK (P)')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU) IS NOT NULL AND  LEN(ISNULL(CAR.KOD4,''))>0 ";
                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD5 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='5-ÖK (P)')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU) IS NOT NULL AND  LEN(ISNULL(CAR.KOD5,''))>0 ";
                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD6 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='6-ÖK')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU) IS NOT NULL AND  LEN(ISNULL(CAR.KOD6,''))>0  ";
                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD7 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='7-ÖK')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE (SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU) IS NOT NULL AND   LEN(ISNULL(CAR.KOD7,''))>0  ";

                    WriteLog(_kod, "CarilerLog");
                    da = new SqlDataAdapter(_kod, contest);
                    da.SelectCommand.ExecuteNonQuery();


                    switch (checkBox1.Checked)
                    {
                        case true:

                            __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                            _kod = ("INSERT INTO    [" + comboBox1.Text + "].[dbo].[BusinessCustomers] ([BusinessId],[CustomerId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])  SELECT '" + __firmaind + "',(SELECT Top 1 Id from [" + comboBox1.Text + "].[dbo].[Customers] where CustomerNumber=CAR.FIRMAKODU),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR");
                            WriteLog(_kod, "CarilerLog");
                            da = new SqlDataAdapter(_kod, contest);
                            da.SelectCommand.ExecuteNonQuery();

                            break;
                        default:
                            break;
                    }


                    contest.Close();



                }

                if (genel == "1")
                {



                    for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                    {

                        try
                        {
                            progressBar1.Value = i;
                            _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Customers] WHERE  [CustomerNumber]='" + TanimRootClass.Succes[i].KOD + "'");
                            switch (_ks)
                            {
                                case "0":

                                    _kod = ("INSERT INTO  [" + comboBox1.Text + "].[dbo].[Customers] ([CustomerNumber],[Name],[ShortName],[IsCompany],[Vkn],[Tckn],[TaxOffice],[Email],[Phone],[Fax],[SecretInfo],[MainCustomerId],[CurrencyUnitId],[MaturityOption],[FirstName],[LastName],[Mobile],[IsEBill],[IsEWaybill]  ,[Scenario],[EArchiveDeliveryType],[CustomerType],[CompanyName],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])  select FIRMAKODU,FIRMAADI,FIRMAADI,0,ISNULL(VERGINO,''),ISNULL((SELECT TOP 1  TCKIMLIKNO FROM " + comboBox2.Text + ".." + firma + "TBLKREMUSCUZDAN WHERE MUSTERINO=CAR.IND),''),ISNULL(VERGIDAIRESI,''),LEFT(EMAIL,50),TELEFON1,TELEFON2,NULL,NULL,'" + __parabirimi + "',0,ISNULL(ADI,'ADI'),ISNULL(SOYADI,'SOYADI'),TELEFON3,NULL,NULL,CAR.EFATURASENARYO,'ELEKTRONİK',CASE WHEN FIRMATIPI=1 THEN 0 WHEN FIRMATIPI=2 THEN 1 WHEN  FIRMATIPI=9 THEN  4 WHEN FIRMATIPI=12 THEN 3   ELSE 0 END,UNVAN,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),ISNULL(STATUS,1) FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE CAR.FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'");
                                    WriteLog(_kod, "CarilerLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                    _ks = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Customers] WHERE  [CustomerNumber]='" + TanimRootClass.Succes[i].KOD + "'");
                                    _kod = "";

                                    _kod = " INSERT INTO [" + comboBox1.Text + "].[dbo].[CustomerAddresses] ([CustomerId],[AddressTitle],[Address],[CreatedUserId],[CreatedAt],[UpdatedUserId] ,[UpdatedAt],[Status],EbillApk,Ewaybillapk,CountryId,CityId,TownId,PostCode) SELECT '" + _ks + "','ADRESPOSTA',ADRESPOSTA,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1, ISNULL(ALIAS,''),ISNULL(EIRSALIYEALIAS,''),'" + _türkiyeid + "',ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Cities where Name=CAR.SEHIR),'00000000-0000-0000-0000-000000000000'),ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Towns where Name=CAR.IL),'00000000-0000-0000-0000-000000000000'),ISNULL(POSTAKODU,'') FROM " + comboBox2.Text + ".." + firma + "TBLCARI AS CAR WHERE ISNULL(CAST(ADRESPOSTA AS NVARCHAR(100)),'')<>'' AND CAR.FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'";
                                    _kod = _kod + " INSERT INTO [" + comboBox1.Text + "].[dbo].[CustomerAddresses] ([CustomerId],[AddressTitle],[Address],[CreatedUserId],[CreatedAt],[UpdatedUserId] ,[UpdatedAt],[Status],EbillApk,Ewaybillapk,CountryId,CityId,TownId,PostCode ) SELECT '" + _ks + "','ADRESFATURA',ADRESFATURA,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1, ISNULL(ALIAS,''),ISNULL(EIRSALIYEALIAS,''),'" + _türkiyeid + "',ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Cities where Name=CAR.SEHIR),'00000000-0000-0000-0000-000000000000'),ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Towns where Name=CAR.IL),'00000000-0000-0000-0000-000000000000'),ISNULL(POSTAKODU,'') FROM " + comboBox2.Text + ".." + firma + "TBLCARI AS CAR WHERE ISNULL(CAST(ADRESFATURA AS NVARCHAR(100)),'')<>'' AND CAR.FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'";
                                    _kod = _kod + " INSERT INTO [" + comboBox1.Text + "].[dbo].[CustomerAddresses] ([CustomerId],[AddressTitle],[Address],[CreatedUserId],[CreatedAt],[UpdatedUserId] ,[UpdatedAt],[Status],EbillApk,Ewaybillapk,CountryId,CityId,TownId,PostCode ) SELECT '" + _ks + "','ADRESSEVK',ADRESSEVK,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1, ISNULL(ALIAS,''),ISNULL(EIRSALIYEALIAS,''),'" + _türkiyeid + "',ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Cities where Name=CAR.SEHIR),'00000000-0000-0000-0000-000000000000'),ISNULL((select TOP 1 Id from " + comboBox1.Text + "..Towns where Name=CAR.IL),'00000000-0000-0000-0000-000000000000'),ISNULL(POSTAKODU,'') FROM " + comboBox2.Text + ".." + firma + "TBLCARI AS CAR WHERE ISNULL(CAST(ADRESSEVK AS NVARCHAR(100)),'')<>'' AND  CAR.FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'";
                                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + _ks + "',(SELECT  TOP 1 Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD1 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='CariTur')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE LEN(ISNULL(CAR.KOD1,''))>0 AND FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'";
                                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + _ks + "',(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD2 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='CariGrup')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE LEN(ISNULL(CAR.KOD2,''))>0 AND FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'";
                                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + _ks + "',(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD3 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='CariSınıf')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE LEN(ISNULL(CAR.KOD3,''))>0 AND  FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'";
                                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + _ks + "',(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD4 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='4-ÖK (P)')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE LEN(ISNULL(CAR.KOD4,''))>0 AND FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'";
                                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + _ks + "',(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD5 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='5-ÖK (P)')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE LEN(ISNULL(CAR.KOD5,''))>0 AND FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'";
                                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + _ks + "',(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD6 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='6-ÖK')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE LEN(ISNULL(CAR.KOD6,''))>0 AND FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'";
                                    _kod = _kod + " INSERT INTO   [" + comboBox1.Text + "].[dbo].[CustomerCategories] ([CustomerId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + _ks + "',(SELECT TOP 1  Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD7 and CategoryLableId=(SELECT Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='7-ÖK')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLCARI  AS CAR WHERE LEN(ISNULL(CAR.KOD7,''))>0 AND FIRMAKODU='" + TanimRootClass.Succes[i].KOD + "'";

                                    WriteLog(_kod, "CarilerLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                    break;
                                default:
                                    break;
                            }

                            switch (checkBox1.Checked)
                            {
                                case true:
                                    _ks = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Customers] WHERE  [CustomerNumber]='" + TanimRootClass.Succes[i].KOD + "'");
                                    __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                    _kod = ("INSERT INTO    [" + comboBox1.Text + "].[dbo].[BusinessCustomers] ([BusinessId],[CustomerId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])  SELECT '" + __firmaind + "','" + _ks + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1");
                                    WriteLog(_kod, "CarilerLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                    break;
                                default:
                                    break;
                            }
                        }
                        catch (Exception ex1)
                        {

                            WriteLog(ex1.Message, "CarilerLog");
                        }


                    }
                }
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "CarilerLog");
                WriteLog(ex.ToString(), "SerVisHataLog");
                HataKaydet(ex);

            }



        }

        void Stoklar(string firma, string donem)
        {

            string _özelkod;

            try
            {
                if (rbAktarimServis != null && rbAktarimServis.Checked)
                {
                    ApiStokAktar(firma, "Stoklar");
                    return;
                }



                _kod = "INSERT INTO " + comboBox1.Text + "..Units (Name,Code,IsVisible,[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])  SELECT BIRIMADI,BIRIMADI,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX where BIRIMADI NOT IN (SELECT [Name] FROM " + comboBox1.Text + "..Units)   GROUP BY  BIRIMADI,BIRIMADI";
                WriteLog(_kod, "StoklarLog");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);

                _kod = "DECLARE @KS INT=ISNULL((select COUNT(*) from  " + comboBox1.Text + "..PriceHeaders where BusinessId='" + __firmaind + "' and  Info='VARSAYILAN' and IsSalePrice=0 and IsDefault=1 and Status=1),0) SELECT @KS 	IF @KS=0  BEGIN 	 	INSERT INTO " + comboBox1.Text + "..PriceHeaders (Info,StartDate,EndDate,IsSalePrice,IsDefault,ApplyAllProducts,ApplyAllCustomers,BusinessId,BranchId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) 	SELECT 'VARSAYILAN',NULL,NULL,0,1,0,0,'" + __firmaind + "',NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 END ";
                WriteLog(_kod, "StoklarLog");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);
                __satisfiyatid = SqlIslemleri.TekVeriOku("select Max(Id) from " + comboBox1.Text + "..PriceHeaders where BusinessId='" + __firmaind + "' and  Info='VARSAYILAN' and IsSalePrice=0 and IsDefault=1 and Status=1");

                _kod = "DECLARE @KS INT=ISNULL((select COUNT(*) from  " + comboBox1.Text + "..PriceHeaders where BusinessId='" + __firmaind + "' and  Info='VARSAYILAN' and IsSalePrice=1 and IsDefault=1 and Status=1),0) SELECT @KS 	IF @KS=0  BEGIN 	 	INSERT INTO " + comboBox1.Text + "..PriceHeaders (Info,StartDate,EndDate,IsSalePrice,IsDefault,ApplyAllProducts,ApplyAllCustomers,BusinessId,BranchId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) 	SELECT 'VARSAYILAN',NULL,NULL,1,1,0,0,'" + __firmaind + "',NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 END ";
                WriteLog(_kod, "StoklarLog");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);
                __alisfiyatid = SqlIslemleri.TekVeriOku("select Max(Id) from " + comboBox1.Text + "..PriceHeaders where BusinessId='" + __firmaind + "' and  Info='VARSAYILAN' and IsSalePrice=1 and IsDefault=1 and Status=1");


                string _sqlkodu = "SELECT REPLACE(ST.STOKKODU,CHAR(39),'') AS KOD,MALINCINSI AS DEPOADI,ISNULL(STATUS,1) AS STATUS FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND WHERE BR.IND IS NOT NULL";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);
                WriteLog(jsonString, "StoklarLog");
                progressBar1.Maximum = TanimRootClass.Succes.Count();


                for (int i = 1; i < 21; i++)
                {

                    switch (i)
                    {
                        case 1:
                            _özelkod = "Tür";
                            break;
                        case 2:
                            _özelkod = "Sınıf";
                            break;
                        case 3:
                            _özelkod = "Grup";
                            break;
                        case 4:
                            _özelkod = "4-ÖK";
                            break;
                        case 5:
                            _özelkod = "5-ÖK";
                            break;
                        case 6:
                            _özelkod = "Sezon / Yıl";
                            break;
                        case 7:
                            _özelkod = "Marka";
                            break;
                        case 8:
                            _özelkod = "Model";
                            break;
                        case 9:
                            _özelkod = "Renk";
                            break;
                        case 10:
                            _özelkod = "Beden/No";
                            break;
                        case 11:
                            _özelkod = "11-ÖK";
                            break;

                        case 12:
                            _özelkod = "12-ÖK";
                            break;
                        case 13:
                            _özelkod = "13-ÖK";
                            break;
                        case 14:
                            _özelkod = "14-ÖK";
                            break;
                        case 15:
                            _özelkod = "15-ÖK";
                            break;
                        case 16:
                            _özelkod = "16-ÖK";
                            break;
                        case 17:
                            _özelkod = "17-ÖK";
                            break;
                        case 18:
                            _özelkod = "18-ÖK";
                            break;
                        case 19:
                            _özelkod = "19-ÖK";
                            break;
                        case 20:
                            _özelkod = "20-ÖK";
                            break;
                        default:
                            _özelkod = "Bos";
                            break;
                    }



                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(*) AS KS  FROM " + comboBox1.Text + "..CategoryLables where Name='" + _özelkod + "'");
                    switch (_ks)
                    {
                        case "0":
                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[CategoryLables] ([Name],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) select '" + _özelkod + "',1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE()");
                            WriteLog(_kod, "CarilerLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            _ks = SqlIslemleri.TekVeriOku("SELECT MAX(Id)  FROM " + comboBox1.Text + "..CategoryLables where Name='" + _özelkod + "'");
                            _kod = ("INSERT INTO  " + comboBox1.Text + "..Categories (ParentCategoryId, [Name],CategoryLableId,Type,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) select '00000000-0000-0000-0000-000000000000',ISNULL(KOD" + i + ",'') AS KOD1,'" + _ks + "',1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR WHERE KOD" + i + " NOT IN (SELECT Name FROM " + comboBox1.Text + "..Categories where CategoryLableId='" + _ks + "' AND Type=1) GROUP BY KOD" + i + "");
                            WriteLog(_kod, "StoklarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                        default:
                            _ks = SqlIslemleri.TekVeriOku("SELECT MAX(Id)  FROM " + comboBox1.Text + "..CategoryLables where Name='" + _özelkod + "'");
                            _kod = ("INSERT INTO  " + comboBox1.Text + "..Categories (ParentCategoryId, [Name],CategoryLableId,Type,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) select '00000000-0000-0000-0000-000000000000',ISNULL(KOD" + i + ",'') AS KOD1,'" + _ks + "',1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR WHERE KOD" + i + " NOT IN (SELECT Name FROM " + comboBox1.Text + "..Categories where CategoryLableId='" + _ks + "' AND Type=1) GROUP BY KOD" + i + "");
                            WriteLog(_kod, "StoklarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                    }

                }



                yazi = baglantiCumlesi;
                contest = new SqlConnection(yazi.Replace("\\", ""));

                contest.Open();

                _kod = "INSERT INTO " + comboBox1.Text + "..Products ([ParentId],[Code],[Name],[ShortName],[TypeNo],[IsInventoryTrack],[KindNo],[SecretInfo],[ValueAddedTaxRate],[ValueAddedTaxRateForWholesale],[SpecialCommunicationTaxRate],[ExciseTaxRate],[IsExciseTaxProportional],[PurchaseValueAddedTaxRate],[OriginId],[ExceptionCode],[Gtip],[UblTr],[ExportRegistered],[PrivateBasis],[Withdrawal],[Cparew],[BuyerProductCode],[ProducerProductCode],[FunctionNo],[ECommerce],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[IntegrationType]) select NULL,REPLACE(ST.STOKKODU,CHAR(39),''),ST.MALINCINSI,ST.MALINCINSI,CASE WHEN STOKTIPI=0 THEN 1 WHEN STOKTIPI=3 THEN 0 WHEN STOKTIPI=18 THEN 2 WHEN STOKTIPI=21 THEN 3WHEN STOKTIPI=19 THEN 4 ELSE 1 END,1,NULL,NULL,ISNULL(BR.KDV,0),ISNULL(BR.KDV,0),0,0,1,ISNULL(ST.ALISKDVORANI,0),'74A45147-C6D7-4F71-A166-9459C6707BE7',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,CASE WHEN STOKTIPI=100 THEN 1 WHEN STOKTIPI=29 THEN 2 WHEN STOKTIPI=35 THEN 3 ELSE 0 END ,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),CASE WHEN ISNULL(ST.STATUS,1)=1 THEN 1 ELSE 0 END  AS STATUS,NULL from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND WHERE ST.IND IN (SELECT MIN(IND) FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR GROUP BY REPLACE(STOKKODU,CHAR(39),'')) AND " + __StokKart + " AND REPLACE(ST.STOKKODU,CHAR(39),'') NOT IN (SELECT Code FROM " + comboBox1.Text + "..Products )";
                WriteLog(_kod, "StoklarLog");
                da = new SqlDataAdapter(_kod, contest);
                da.SelectCommand.CommandTimeout = 90000;
                da.SelectCommand.ExecuteNonQuery();

                string _unitsSub = "(SELECT Name, CAST(MAX(CAST(Id AS NVARCHAR(36))) AS UNIQUEIDENTIFIER) AS Id FROM " + comboBox1.Text + "..Units GROUP BY Name)";
                string _prodUnitsSub = "(SELECT ProductId, UnitId, CAST(MAX(CAST(Id AS NVARCHAR(36))) AS UNIQUEIDENTIFIER) AS Id FROM " + comboBox1.Text + "..ProductUnits GROUP BY ProductId, UnitId)";

                _kod = "INSERT INTO " + comboBox1.Text + "..ProductUnits ([ProductId],[UnitId],[Factor],[Description],[IsMainUnit],[IsDefault],[Width],[Length],[Height],[NetWeight],[GrossWeight],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                       "SELECT P.Id, U.Id, BR.CARPAN, BR.ACIKLAMA2, ISNULL(BR.VARSAYILAN,0), ISNULL(BR.ANABIRIM,0), BR.EN, BR.BOY, BR.YUKSEKLIK, BR.ALAN, BR.AGIRLIK, '163670c3-5604-41d7-25ee-08d9d1b8c1f0', GETDATE(), '163670c3-5604-41d7-25ee-08d9d1b8c1f0', GETDATE(), ISNULL(BR.BIRIMSTATUS,1) " +
                       "FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST " +
                       "INNER JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO " +
                       "INNER JOIN " + comboBox1.Text + "..Products AS P ON P.Code=REPLACE(ST.STOKKODU,CHAR(39),'') " +
                       "INNER JOIN " + _unitsSub + " AS U ON U.Name=ISNULL(BR.BIRIMADI,'ADET') " +
                       "LEFT JOIN " + comboBox1.Text + "..ProductUnits AS Pro ON Pro.ProductId=P.Id AND Pro.UnitId=U.Id " +
                       "WHERE BR.IND>0 AND Pro.Id IS NULL";
                da = new SqlDataAdapter(_kod, contest);
                da.SelectCommand.CommandTimeout = 90000;
                da.SelectCommand.ExecuteNonQuery();

                _kod = "INSERT INTO " + comboBox1.Text + "..Barcodes ([ProductId],[ProductUnitId],[BarcodeText],[Type],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                       "SELECT P.Id, PU.Id, BR.BARCODE, CASE WHEN BR.BARCODESTD=1 THEN 'EAN13' WHEN BR.BARCODESTD=2 THEN 'EANA8' ELSE 'CODE39' END, '" + _forzakullaniciind + "', GETDATE(), '" + _forzakullaniciind + "', GETDATE(), 1 " +
                       "FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST " +
                       "INNER JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO " +
                       "INNER JOIN " + comboBox1.Text + "..Products AS P ON P.Code=REPLACE(ST.STOKKODU,CHAR(39),'') " +
                       "INNER JOIN " + _unitsSub + " AS U ON U.Name=ISNULL(BR.BIRIMADI,'ADET') " +
                       "INNER JOIN " + _prodUnitsSub + " AS PU ON PU.ProductId=P.Id AND PU.UnitId=U.Id " +
                       "LEFT JOIN " + comboBox1.Text + "..Barcodes AS BC ON BC.BarcodeText=BR.BARCODE " +
                       "WHERE BC.Id IS NULL AND LEN(ISNULL(BR.BARCODE,''))>0 AND BR.IND IN (SELECT MIN(IND) FROM " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX WHERE LEN(ISNULL(BARCODE,''))>0 GROUP BY BARCODE)";
                da = new SqlDataAdapter(_kod, contest);
                da.SelectCommand.CommandTimeout = 9000000;
                da.SelectCommand.ExecuteNonQuery();

                SqlIslemleri.InsertUpdateDeleteYap("DELETE " + comboBox1.Text + "..ProductPrices");
                SqlIslemleri.InsertUpdateDeleteYap("DELETE " + comboBox1.Text + "..ProductCategories");

                for (int f = 1; f < 7; f++)
                {
                    _kod = "INSERT INTO " + comboBox1.Text + "..ProductPrices ([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                           "SELECT '" + __alisfiyatid + "', P.Id, PU.Id, '" + __parabirimi + "', NULL, NULL, BR.SATISFIYATI" + f + ", " + f + ", ISNULL(BR.KDVDAHIL,0), NULL, '" + _forzakullaniciind + "', GETDATE(), '" + _forzakullaniciind + "', GETDATE(), 1 " +
                           "FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST " +
                           "INNER JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO " +
                           "INNER JOIN " + comboBox1.Text + "..Products AS P ON P.Code=REPLACE(ST.STOKKODU,CHAR(39),'') " +
                           "INNER JOIN " + _unitsSub + " AS U ON U.Name=ISNULL(BR.BIRIMADI,'ADET') " +
                           "INNER JOIN " + _prodUnitsSub + " AS PU ON PU.ProductId=P.Id AND PU.UnitId=U.Id " +
                           "WHERE ISNULL(BR.SATISFIYATI" + f + ",0)>0";
                    da = new SqlDataAdapter(_kod, contest);
                    da.SelectCommand.CommandTimeout = 90000;
                    da.SelectCommand.ExecuteNonQuery();
                }

                _kod = "INSERT INTO " + comboBox1.Text + "..ProductPrices ([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                       "SELECT '" + __satisfiyatid + "', P.Id, PU.Id, '" + __parabirimi + "', NULL, NULL, ST.ALISFIYATI, 1, 1, NULL, '" + _forzakullaniciind + "', GETDATE(), '" + _forzakullaniciind + "', GETDATE(), 1 " +
                       "FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST " +
                       "INNER JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND " +
                       "INNER JOIN " + comboBox1.Text + "..Products AS P ON P.Code=REPLACE(ST.STOKKODU,CHAR(39),'') " +
                       "INNER JOIN " + _unitsSub + " AS U ON U.Name=ISNULL(BR.BIRIMADI,'ADET') " +
                       "INNER JOIN " + _prodUnitsSub + " AS PU ON PU.ProductId=P.Id AND PU.UnitId=U.Id " +
                       "WHERE ISNULL(ST.ALISFIYATI,0)>0";
                da = new SqlDataAdapter(_kod, contest);
                da.SelectCommand.CommandTimeout = 90000;
                da.SelectCommand.ExecuteNonQuery();

                _kod = "INSERT INTO " + comboBox1.Text + "..ProductPrices ([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                       "SELECT '" + __satisfiyatid + "', P.Id, PU.Id, '" + __parabirimi + "', NULL, NULL, ST.MALIYET, 1, 1, NULL, '" + _forzakullaniciind + "', GETDATE(), '" + _forzakullaniciind + "', GETDATE(), 1 " +
                       "FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST " +
                       "INNER JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND " +
                       "INNER JOIN " + comboBox1.Text + "..Products AS P ON P.Code=REPLACE(ST.STOKKODU,CHAR(39),'') " +
                       "INNER JOIN " + _unitsSub + " AS U ON U.Name=ISNULL(BR.BIRIMADI,'ADET') " +
                       "INNER JOIN " + _prodUnitsSub + " AS PU ON PU.ProductId=P.Id AND PU.UnitId=U.Id " +
                       "WHERE ISNULL(ST.MALIYET,0)>0";
                da = new SqlDataAdapter(_kod, contest);
                da.SelectCommand.CommandTimeout = 90000;
                da.SelectCommand.ExecuteNonQuery();

                string[] _ozelKodAdlari = new string[] { "", "Tür", "Sınıf", "Grup", "4-ÖK", "5-ÖK", "Sezon / Yıl", "Marka", "Model", "Renk", "Beden/No", "11-ÖK", "12-ÖK", "13-ÖK", "14-ÖK", "15-ÖK", "16-ÖK", "17-ÖK", "18-ÖK", "19-ÖK", "20-ÖK" };
                for (int z = 1; z < 21; z++)
                {
                    _özelkod = _ozelKodAdlari[z];
                    _kod = "INSERT INTO [" + comboBox1.Text + "].[dbo].[ProductCategories] ([ProductId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                           "SELECT DISTINCT P.Id, C.Id, '" + _forzakullaniciind + "', GETDATE(), '" + _forzakullaniciind + "', GETDATE(), 1 " +
                           "FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS CAR " +
                           "INNER JOIN " + comboBox1.Text + "..Products AS P ON P.Code=REPLACE(CAR.STOKKODU,CHAR(39),'') " +
                           "INNER JOIN (SELECT Name, CAST(MAX(CAST(Id AS NVARCHAR(36))) AS UNIQUEIDENTIFIER) AS Id FROM " + comboBox1.Text + "..CategoryLables GROUP BY Name) AS CL ON CL.Name='" + _özelkod + "' " +
                           "INNER JOIN (SELECT Name, CategoryLableId, CAST(MAX(CAST(Id AS NVARCHAR(36))) AS UNIQUEIDENTIFIER) AS Id FROM " + comboBox1.Text + "..Categories GROUP BY Name, CategoryLableId) AS C ON C.Name=CAR.KOD" + z + " AND C.CategoryLableId=CL.Id " +
                           "WHERE LEN(ISNULL(CAR.KOD" + z + ",''))>0 AND CAR.STOKKODU IS NOT NULL";
                    da = new SqlDataAdapter(_kod, contest);
                    da.SelectCommand.CommandTimeout = 900000;
                    da.SelectCommand.ExecuteNonQuery();
                }

                switch (checkBox1.Checked)
                {
                    case true:
                        __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE [Code]='" + comboBox5.Text + "'");
                        _kod = "INSERT INTO [" + comboBox1.Text + "].[dbo].[BusinessProducts] ([BusinessId],[ProductId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                               "SELECT DISTINCT '" + __firmaind + "', P.Id, '" + _forzakullaniciind + "', GETDATE(), '" + _forzakullaniciind + "', GETDATE(), 1 " +
                               "FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS CAR " +
                               "INNER JOIN " + comboBox1.Text + "..Products AS P ON P.Code=REPLACE(CAR.STOKKODU,CHAR(39),'') " +
                               "LEFT JOIN [" + comboBox1.Text + "].[dbo].[BusinessProducts] AS BP ON BP.BusinessId='" + __firmaind + "' AND BP.ProductId=P.Id " +
                               "WHERE BP.Id IS NULL";
                        da = new SqlDataAdapter(_kod, contest);
                        da.SelectCommand.CommandTimeout = 900000;
                        da.SelectCommand.ExecuteNonQuery();
                        break;
                    default:
                        break;
                }

                contest.Close();




                /*
                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;
                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Products] WHERE  [Code]='" + TanimRootClass.Succes[i].KOD + "'");
                    switch (_ks)
                    {
                        case "0":


                            _kod = "INSERT INTO " + comboBox1.Text + "..Products ([ParentId],[Code],[Name],[ShortName],[TypeNo],[IsInventoryTrack],[KindNo],[SecretInfo],[ValueAddedTaxRate],[ValueAddedTaxRateForWholesale],[SpecialCommunicationTaxRate],[ExciseTaxRate],[IsExciseTaxProportional],[PurchaseValueAddedTaxRate],[OriginId],[ExceptionCode],[Gtip],[UblTr],[ExportRegistered],[PrivateBasis],[Withdrawal],[Cparew],[BuyerProductCode],[ProducerProductCode],[FunctionNo],[ECommerce],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[IntegrationType]) select NULL,REPLACE(ST.STOKKODU,CHAR(39),''),ST.MALINCINSI,ST.MALINCINSI,CASE WHEN STOKTIPI=0 THEN 1 WHEN STOKTIPI=3 THEN 0 WHEN STOKTIPI=18 THEN 2 WHEN STOKTIPI=21 THEN 3WHEN STOKTIPI=19 THEN 4 ELSE 1 END,1,NULL,NULL,ISNULL(BR.KDV,0),ISNULL(BR.KDV,0),0,0,1,ISNULL(ST.ALISKDVORANI,0),'74A45147-C6D7-4F71-A166-9459C6707BE7',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,CASE WHEN STOKTIPI=100 THEN 1 WHEN STOKTIPI=29 THEN 2 WHEN STOKTIPI=35 THEN 3 ELSE 0 END ,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,NULL from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND WHERE REPLACE(ST.STOKKODU,CHAR(39),'')='" + TanimRootClass.Succes[i].KOD + "'";
                                da = new SqlDataAdapter(_kod, contest);
                                da.SelectCommand.ExecuteNonQuery();

                                _ks = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM " + comboBox1.Text + "..[Products] WHERE  [Code]='" + TanimRootClass.Succes[i].KOD + "'");



                            _kod = "";
                            _kod = _kod + " INSERT INTO " + comboBox1.Text + "..ProductUnits ([ProductId],[UnitId],[Factor],[Description],[IsMainUnit],[IsDefault],[Width],[Length],[Height],[NetWeight],[GrossWeight],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + _ks + "',(SELECT TOP 1 Br1.Id from " + comboBox1.Text + "..Units as Br1 where Br1.Name=BR.BIRIMADI) AS UntIdiy,BR.CARPAN,BR.ACIKLAMA2,ISNULL(BR.VARSAYILAN,0),ISNULL(BR.ANABIRIM,0),BR.EN,BR.BOY,BR.YUKSEKLIK,BR.ALAN,BR.AGIRLIK,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),ISNULL(BR.BIRIMSTATUS,1) AS ST FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO WHERE REPLACE(ST.STOKKODU,CHAR(39),'')='" + TanimRootClass.Succes[i].KOD + "'";



                            _kod =_kod+ " INSERT INTO " + comboBox1.Text + "..Barcodes ([ProductId],[ProductUnitId],[BarcodeText],[Type],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select  '" + _ks + "', (SELECT Top 1 Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId=(SELECT Top 1 Id FROM " + comboBox1.Text + "..Units WHERE Name=BR.BIRIMADI) and  ProductId='" + _ks + "'), BR.BARCODE,CASE WHEN BARCODESTD=1 THEN 'EAN13' WHEN BARCODESTD=2 THEN 'EANA8' ELSE 'CODE39' END, '" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO WHERE REPLACE(ST.STOKKODU,CHAR(39),'')='" + TanimRootClass.Succes[i].KOD + "'";






                            for (int f = 1; f < 7; f++)
                            {
                                _kod = _kod + "INSERT INTO " + comboBox1.Text + "..ProductPrices ([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select '" + __alisfiyatid + "', '" + _ks + "', (SELECT Top 1 Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId=(SELECT Top 1 Id FROM " + comboBox1.Text + "..Units WHERE Name=BR.BIRIMADI) and  ProductId='" + _ks + "'), '" + __parabirimi + "',NULL,NULL,BR.SATISFIYATI" + f + "," + f + ",ISNULL(BR.KDVDAHIL,0),NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO WHERE REPLACE(ST.STOKKODU,CHAR(39),'')='" + TanimRootClass.Succes[i].KOD + "'  AND BR.SATISFIYATI" + f + ">0";

                            }


                            _kod = _kod + "INSERT INTO " + comboBox1.Text + "..ProductPrices ([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select '" + __satisfiyatid + "', '" + _ks + "', (SELECT Top 1  Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId=(SELECT  Top 1 Id FROM " + comboBox1.Text + "..Units WHERE Name=BR.BIRIMADI) and  ProductId='" + _ks + "'), '" + __parabirimi + "',NULL,NULL,ST.ALISFIYATI,1,1,NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND WHERE REPLACE(ST.STOKKODU,CHAR(39),'')='" + TanimRootClass.Succes[i].KOD + "'  AND ST.ALISFIYATI>0";

                            _kod = _kod + "INSERT INTO " + comboBox1.Text + "..ProductPrices ([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select '" + __satisfiyatid + "', '" + _ks + "', (SELECT Top 1  Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId=(SELECT  Top 1 Id FROM " + comboBox1.Text + "..Units WHERE Name=BR.BIRIMADI) and  ProductId='" + _ks + "'), '" + __parabirimi + "',NULL,NULL,ISNULL(ST.MALIYET,0),2,1,NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND WHERE REPLACE(ST.STOKKODU,CHAR(39),'')='" + TanimRootClass.Succes[i].KOD + "'  AND ISNULL(ST.MALIYET,0)>0";


                            switch (checkBox1.Checked)
                            {
                                case true:
                                    _ks = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM " + comboBox1.Text + "..[Products] WHERE  [Code]='" + TanimRootClass.Succes[i].KOD + "'");
                                    __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                    _kod = ("INSERT INTO    [" + comboBox1.Text + "].[dbo].[BusinessProducts] ([BusinessId],[ProductId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])  SELECT '" + __firmaind + "','" + _ks + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1");
                                    WriteLog(_kod, "DepolarLog");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                    break;
                                default:
                                    break;
                            }




                            _kod = _kod + ("INSERT INTO   [" + comboBox1.Text + "].[dbo].[ProductCategories] ([ProductId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) ");                            

                            for (int z = 1; z < 21; z++)
                            {
                                switch (z)
                                {
                                    case 1:
                                        _özelkod = "Tür";
                                        break;
                                    case 2:
                                        _özelkod = "Sınıf";
                                        break;
                                    case 3:
                                        _özelkod = "Grup";
                                        break;
                                    case 4:
                                        _özelkod = "4-ÖK";
                                        break;
                                    case 5:
                                        _özelkod = "5-ÖK";
                                        break;
                                    case 6:
                                        _özelkod = "Sezon / Yıl";
                                        break;
                                    case 7:
                                        _özelkod = "Marka";
                                        break;
                                    case 8:
                                        _özelkod = "Model";
                                        break;
                                    case 9:
                                        _özelkod = "Renk";
                                        break;
                                    case 10:
                                        _özelkod = "Beden/No";
                                        break;
                                    case 11:
                                        _özelkod = "11-ÖK";
                                        break;

                                    case 12:
                                        _özelkod = "12-ÖK";
                                        break;
                                    case 13:
                                        _özelkod = "13-ÖK";
                                        break;
                                    case 14:
                                        _özelkod = "14-ÖK";
                                        break;
                                    case 15:
                                        _özelkod = "15-ÖK";
                                        break;
                                    case 16:
                                        _özelkod = "16-ÖK";
                                        break;
                                    case 17:
                                        _özelkod = "17-ÖK";
                                        break;
                                    case 18:
                                        _özelkod = "18-ÖK";
                                        break;
                                    case 19:
                                        _özelkod = "19-ÖK";
                                        break;
                                    case 20:
                                        _özelkod = "20-ÖK";
                                        break;
                                    default:
                                        _özelkod = "Bos";
                                        break;
                                }


                                switch (z)
                                {
                                    case 20:
                                        _kod = _kod + ("SELECT '" + _ks + "',(SELECT  TOP 1 Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD" + z + " and CategoryLableId=(SELECT Top 1  Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='" + _özelkod + "')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR  AS CAR WHERE LEN(ISNULL(CAR.KOD" + z + ",''))>0 AND STOKKODU='" + TanimRootClass.Succes[i].KOD + "' ");                            
                                        break;
                                    default:
                                        _kod = _kod + ("SELECT '" + _ks + "',(SELECT  TOP 1 Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD" + z + " and CategoryLableId=(SELECT Top 1  Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='" + _özelkod + "')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR  AS CAR WHERE LEN(ISNULL(CAR.KOD" + z + ",''))>0 AND STOKKODU='" + TanimRootClass.Succes[i].KOD + "' UNION ");                            
                                        break;
                                }



                            }


                                da = new SqlDataAdapter(_kod, contest);
                                da.SelectCommand.ExecuteNonQuery();


                            break;
                        default:
                            break;
                    }


                }*/


            }
            catch (Exception ex)
            {
                WriteLog(_kod, "StoklarLog");
                WriteLog(_kod, "SerVisHataLog");
                WriteLog(ex.ToString(), "StoklarLog");
                WriteLog(ex.ToString(), "SerVisHataLog");
                HataKaydet(ex);

            }



        }

        void StoklarGenel(string firma, string donem)
        {

            string _özelkod;

            try
            {
                if (rbAktarimServis != null && rbAktarimServis.Checked)
                {
                    ApiStokAktar(firma, "Stoklar  Genel");
                    return;
                }



                _kod = "INSERT INTO " + comboBox1.Text + "..Units (Name,Code,IsVisible,[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])  SELECT BIRIMADI,BIRIMADI,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX where BIRIMADI NOT IN (SELECT [Name] FROM " + comboBox1.Text + "..Units)   GROUP BY  BIRIMADI,BIRIMADI";
                WriteLog(_kod, "StoklarLog");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);

                _kod = "DECLARE @KS INT=ISNULL((select COUNT(*) from  " + comboBox1.Text + "..PriceHeaders where BusinessId='" + __firmaind + "' and  Info='VARSAYILAN' and IsSalePrice=0 and IsDefault=1 and Status=1),0) SELECT @KS 	IF @KS=0  BEGIN 	 	INSERT INTO " + comboBox1.Text + "..PriceHeaders (Info,StartDate,EndDate,IsSalePrice,IsDefault,ApplyAllProducts,ApplyAllCustomers,BusinessId,BranchId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) 	SELECT 'VARSAYILAN',NULL,NULL,0,1,0,0,'" + __firmaind + "',NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 END ";
                WriteLog(_kod, "StoklarLog");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);
                __satisfiyatid = SqlIslemleri.TekVeriOku("select Max(Id) from " + comboBox1.Text + "..PriceHeaders where BusinessId='" + __firmaind + "' and  Info='VARSAYILAN' and IsSalePrice=0 and IsDefault=1 and Status=1");

                _kod = "DECLARE @KS INT=ISNULL((select COUNT(*) from  " + comboBox1.Text + "..PriceHeaders where BusinessId='" + __firmaind + "' and  Info='VARSAYILAN' and IsSalePrice=1 and IsDefault=1 and Status=1),0) SELECT @KS 	IF @KS=0  BEGIN 	 	INSERT INTO " + comboBox1.Text + "..PriceHeaders (Info,StartDate,EndDate,IsSalePrice,IsDefault,ApplyAllProducts,ApplyAllCustomers,BusinessId,BranchId,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) 	SELECT 'VARSAYILAN',NULL,NULL,1,1,0,0,'" + __firmaind + "',NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 END ";
                WriteLog(_kod, "StoklarLog");
                SqlIslemleri.InsertUpdateDeleteYap(_kod);
                __alisfiyatid = SqlIslemleri.TekVeriOku("select Max(Id) from " + comboBox1.Text + "..PriceHeaders where BusinessId='" + __firmaind + "' and  Info='VARSAYILAN' and IsSalePrice=1 and IsDefault=1 and Status=1");


                string _sqlkodu = "SELECT REPLACE(ST.STOKKODU,CHAR(39),'') AS KOD,MALINCINSI AS DEPOADI,ISNULL(STATUS,1) AS STATUS FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND WHERE BR.IND IS NOT NULL and " + __StokKart + "";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);
                progressBar1.Maximum = TanimRootClass.Succes.Count();


                for (int i = 1; i < 21; i++)
                {

                    switch (i)
                    {
                        case 1:
                            _özelkod = "Tür";
                            break;
                        case 2:
                            _özelkod = "Sınıf";
                            break;
                        case 3:
                            _özelkod = "Grup";
                            break;
                        case 4:
                            _özelkod = "4-ÖK";
                            break;
                        case 5:
                            _özelkod = "5-ÖK";
                            break;
                        case 6:
                            _özelkod = "Sezon / Yıl";
                            break;
                        case 7:
                            _özelkod = "Marka";
                            break;
                        case 8:
                            _özelkod = "Model";
                            break;
                        case 9:
                            _özelkod = "Renk";
                            break;
                        case 10:
                            _özelkod = "Beden/No";
                            break;
                        case 11:
                            _özelkod = "11-ÖK";
                            break;

                        case 12:
                            _özelkod = "12-ÖK";
                            break;
                        case 13:
                            _özelkod = "13-ÖK";
                            break;
                        case 14:
                            _özelkod = "14-ÖK";
                            break;
                        case 15:
                            _özelkod = "15-ÖK";
                            break;
                        case 16:
                            _özelkod = "16-ÖK";
                            break;
                        case 17:
                            _özelkod = "17-ÖK";
                            break;
                        case 18:
                            _özelkod = "18-ÖK";
                            break;
                        case 19:
                            _özelkod = "19-ÖK";
                            break;
                        case 20:
                            _özelkod = "20-ÖK";
                            break;
                        default:
                            _özelkod = "Bos";
                            break;
                    }



                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(*) AS KS  FROM " + comboBox1.Text + "..CategoryLables where Name='" + _özelkod + "'");
                    switch (_ks)
                    {
                        case "0":
                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[CategoryLables] ([Name],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) select '" + _özelkod + "',1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE()");
                            WriteLog(_kod, "CarilerLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            _ks = SqlIslemleri.TekVeriOku("SELECT MAX(Id)  FROM " + comboBox1.Text + "..CategoryLables where Name='" + _özelkod + "'");
                            _kod = ("INSERT INTO  " + comboBox1.Text + "..Categories (ParentCategoryId, [Name],CategoryLableId,Type,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) select '00000000-0000-0000-0000-000000000000',ISNULL(KOD" + i + ",'') AS KOD1,'" + _ks + "',1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR WHERE KOD" + i + " NOT IN (SELECT Name FROM " + comboBox1.Text + "..Categories where CategoryLableId='" + _ks + "' AND Type=1) GROUP BY KOD" + i + "");
                            WriteLog(_kod, "StoklarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                        default:
                            _ks = SqlIslemleri.TekVeriOku("SELECT MAX(Id)  FROM " + comboBox1.Text + "..CategoryLables where Name='" + _özelkod + "'");
                            _kod = ("INSERT INTO  " + comboBox1.Text + "..Categories (ParentCategoryId, [Name],CategoryLableId,Type,CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,Status) select '00000000-0000-0000-0000-000000000000',ISNULL(KOD" + i + ",'') AS KOD1,'" + _ks + "',1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR WHERE KOD" + i + " NOT IN (SELECT Name FROM " + comboBox1.Text + "..Categories where CategoryLableId='" + _ks + "' AND Type=1) GROUP BY KOD" + i + "");
                            WriteLog(_kod, "StoklarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                    }

                }



                yazi = baglantiCumlesi;





                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;

                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Products] WHERE  [Code]='" + TanimRootClass.Succes[i].KOD + "'");

                    /*if (_ks!="0")
                    {

                        _ks = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Products] WHERE  [Code]='" + TanimRootClass.Succes[i].KOD + "'");
                        SqlIslemleri.InsertUpdateDeleteYap("delete  " + comboBox1.Text + "..[Products] where Id='" + _ks + "'");
                        SqlIslemleri.InsertUpdateDeleteYap("delete  " + comboBox1.Text + "..[ProductUnits] where ProductId='" + _ks + "'");
                        SqlIslemleri.InsertUpdateDeleteYap("delete  " + comboBox1.Text + "..[ProductPrices] where ProductId='" + _ks + "'");
                        SqlIslemleri.InsertUpdateDeleteYap("delete  " + comboBox1.Text + "..[Barcodes] where ProductId='" + _ks + "'");
                        SqlIslemleri.InsertUpdateDeleteYap("delete  " + comboBox1.Text + "..[ProductCategories] where ProductId='" + _ks + "'");
                        _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Products] WHERE  [Code]='" + TanimRootClass.Succes[i].KOD + "'");

                    }*/


                    switch (_ks)
                    {

                        case "0":



                            _kod = "INSERT INTO " + comboBox1.Text + "..Products ([ParentId],[Code],[Name],[ShortName],[TypeNo],[IsInventoryTrack],[KindNo],[SecretInfo],[ValueAddedTaxRate],[ValueAddedTaxRateForWholesale],[SpecialCommunicationTaxRate],[ExciseTaxRate],[IsExciseTaxProportional],[PurchaseValueAddedTaxRate],[OriginId],[ExceptionCode],[Gtip],[UblTr],[ExportRegistered],[PrivateBasis],[Withdrawal],[Cparew],[BuyerProductCode],[ProducerProductCode],[FunctionNo],[ECommerce],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[IntegrationType]) select NULL,REPLACE(ST.STOKKODU,CHAR(39),''),ST.MALINCINSI,ST.MALINCINSI,CASE WHEN STOKTIPI=0 THEN 1 WHEN STOKTIPI=3 THEN 0 WHEN STOKTIPI=18 THEN 2 WHEN STOKTIPI=21 THEN 3WHEN STOKTIPI=19 THEN 4 ELSE 1 END,1,NULL,NULL,ISNULL(BR.KDV,0),ISNULL(BR.KDV,0),0,0,1,ISNULL(ST.ALISKDVORANI,0),'74A45147-C6D7-4F71-A166-9459C6707BE7',NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,NULL,CASE WHEN STOKTIPI=100 THEN 1 WHEN STOKTIPI=29 THEN 2 WHEN STOKTIPI=35 THEN 3 ELSE 0 END ,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),CASE WHEN ISNULL(ST.STATUS,1)=1 THEN 1 ELSE 0 END  AS STATUS,NULL from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND WHERE ST.STOKKODU='" + TanimRootClass.Succes[i].KOD + "' AND  " + __StokKart + " AND REPLACE(ST.STOKKODU,CHAR(39),'') NOT IN (SELECT Code FROM " + comboBox1.Text + "..Products )";
                            WriteLog(_kod, "StoklarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);

                            _kod = "";
                            /*_kod = _kod + " INSERT INTO " + comboBox1.Text + "..ProductUnits ([ProductId],[UnitId],[Factor],[Description],[IsMainUnit],[IsDefault],[Width],[Length],[Height],[NetWeight],[GrossWeight],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT (SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')),(SELECT TOP 1 Br1.Id from " + comboBox1.Text + "..Units as Br1 where Br1.Name=BR.BIRIMADI) AS UntIdiy,BR.CARPAN,BR.ACIKLAMA2,ISNULL(BR.VARSAYILAN,0),ISNULL(BR.ANABIRIM,0),BR.EN,BR.BOY,BR.YUKSEKLIK,BR.ALAN,BR.AGIRLIK,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),ISNULL(BR.BIRIMSTATUS,1) AS ST FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO WHERE BR.IND>0";*/
                            _kod = _kod + " INSERT INTO " + comboBox1.Text + "..ProductUnits ([ProductId],[UnitId],[Factor],[Description],[IsMainUnit],[IsDefault],[Width],[Length],[Height],[NetWeight],[GrossWeight],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])  SELECT T.* FROM ( SELECT (SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')) AS ProductId, (SELECT TOP 1 Br1.Id from " + comboBox1.Text + "..Units as Br1 where Br1.Name=ISNULL(BR.BIRIMADI,'ADET')) AS UntIdiy, BR.CARPAN,BR.ACIKLAMA2,ISNULL(BR.VARSAYILAN,0) AS VARSAYILAN,ISNULL(BR.ANABIRIM,0) AS ANABIRIM,BR.EN,BR.BOY,BR.YUKSEKLIK,BR.ALAN,BR.AGIRLIK,'163670c3-5604-41d7-25ee-08d9d1b8c1f0' as U1,GETDATE() as t2,'163670c3-5604-41d7-25ee-08d9d1b8c1f0' as t3,GETDATE() as t4,ISNULL(BR.BIRIMSTATUS,1) AS ST FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO WHERE BR.IND>0 and ST.STOKKODU='" + TanimRootClass.Succes[i].KOD + "') AS T LEFT JOIN " + comboBox1.Text + "..ProductUnits AS Pro ON Pro.ProductId=T.ProductId AND Pro.UnitId=T.UntIdiy WHERE Pro.Id  IS NULL ";
                            WriteLog(_kod, "StoklarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);


                            _kod = "";
                            _kod = " INSERT INTO " + comboBox1.Text + "..Barcodes ([ProductId],[ProductUnitId],[BarcodeText],[Type],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select  (SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')), (SELECT Top 1 Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId IN (SELECT Id FROM " + comboBox1.Text + "..Units WHERE Name=ISNULL(BR.BIRIMADI,'ADET')) and  ProductId=(SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),''))), BR.BARCODE,CASE WHEN BARCODESTD=1 THEN 'EAN13' WHEN BARCODESTD=2 THEN 'EANA8' ELSE 'CODE39' END, '" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO where ST.STOKKODU='" + TanimRootClass.Succes[i].KOD + "' AND  REPLACE(BR.BARCODE,CHAR(39),'') NOT IN (SELECT ISNULL(BarcodeText,'') FROM " + comboBox1.Text + "..Barcodes ) and  LEN(BR.BARCODE)>0 AND BR.IND IN (SELECT MIN(IND) FROM " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX WHERE LEN(ISNULL(BARCODE,''))>0 GROUP BY BARCODE) ";
                            WriteLog(_kod, "StoklarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);

                            _kod = "";
                            _kod = " INSERT INTO " + comboBox1.Text + "..Barcodes ([ProductId],[ProductUnitId],[BarcodeText],[Type],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT (SELECT TOP 1 Id FROM " + comboBox1.Text + "..Products WHERE Code=REPLACE(ST.STOKKODU,CHAR(39),'')),(SELECT TOP 1 Id FROM " + comboBox1.Text + "..ProductUnits AS tt WHERE tt.UnitId=(SELECT TOP 1 Id FROM " + comboBox1.Text + "..Units WHERE Name='ADET') AND ProductId=(SELECT TOP 1 Id FROM " + comboBox1.Text + "..Products WHERE Code=REPLACE(ST.STOKKODU,CHAR(39),''))),BR.KOD,CASE WHEN LEN(BR.KOD)=13 THEN 'EAN13' WHEN LEN(BR.KOD)=8 THEN 'EANA8' ELSE 'CODE39' END,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLMUASTOKKODU AS BR ON ST.IND=BR.STOKNO WHERE ST.STOKKODU='" + TanimRootClass.Succes[i].KOD + "' AND (SELECT TOP 1 Id FROM " + comboBox1.Text + "..ProductUnits AS tt WHERE tt.UnitId=(SELECT TOP 1 Id FROM " + comboBox1.Text + "..Units WHERE Name='ADET') AND ProductId=(SELECT TOP 1 Id FROM " + comboBox1.Text + "..Products WHERE Code=REPLACE(ST.STOKKODU,CHAR(39),''))) IS NOT NULL AND REPLACE(BR.KOD,CHAR(39),'') NOT IN (SELECT ISNULL(BarcodeText,'') FROM " + comboBox1.Text + "..Barcodes) AND LEN(BR.KOD)>0 AND BR.KOD IN (SELECT KOD FROM " + comboBox2.Text + ".." + firma + "TBLMUASTOKKODU GROUP BY KOD HAVING COUNT(*)=1);";
                            WriteLog(_kod, "StoklarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);



                            _kod = "";
                            for (int f = 1; f < 7; f++)
                            {


                                _kod = _kod + "INSERT INTO " + comboBox1.Text + "..ProductPrices ([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select '" + __alisfiyatid + "', (SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')), (SELECT Top 1 Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId IN (SELECT Id FROM " + comboBox1.Text + "..Units WHERE Name=ISNULL(BR.BIRIMADI,'ADET')) and  ProductId=(SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),''))), case WHEN   BR.PB" + f + "='TL' THEN 'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB'  WHEN   BR.PB" + f + "='$' THEN '6FC103FD-34D6-4E41-6BED-08DADEA9075A'  WHEN   BR.PB" + f + "='€' THEN 'AED5498A-84C3-4FDF-6BF0-08DADEA9075A' ELSE 'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB' END ,NULL,NULL,BR.SATISFIYATI" + f + "," + f + ",ISNULL(BR.KDVDAHIL,0),NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.IND=BR.STOKNO  WHERE ST.STOKKODU='" + TanimRootClass.Succes[i].KOD + "' AND ISNULL(BR.SATISFIYATI" + f + ",0)>0";


                            }

                            _kod = _kod + "INSERT INTO " + comboBox1.Text + "..ProductPrices ([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select '" + __satisfiyatid + "', (SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')), (SELECT Top 1  Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId=(SELECT  Top 1 Id FROM " + comboBox1.Text + "..Units WHERE Name=ISNULL(BR.BIRIMADI,'ADET')) and  ProductId=(SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),''))), case WHEN   ST.APB='TL' THEN 'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB'  WHEN   ST.APB='$' THEN '6FC103FD-34D6-4E41-6BED-08DADEA9075A'  WHEN   ST.APB='€' THEN 'AED5498A-84C3-4FDF-6BF0-08DADEA9075A' ELSE 'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB' END ,NULL,NULL,ST.ALISFIYATI,1,1,NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND WHERE ST.STOKKODU='" + TanimRootClass.Succes[i].KOD + "' AND  ISNULL(ST.ALISFIYATI,0)>0";
                            _kod = _kod + "INSERT INTO " + comboBox1.Text + "..ProductPrices ([PriceHeaderId],[ProductId],[ProductUnitId],[CurrencyUnitId],[CategoryId],[DiscountId],[Price],[PriceIndex],[IsValueAddedTaxIncuded],[IsValueAddedTaxInWholesale],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select '" + __satisfiyatid + "', (SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),'')), (SELECT Top 1  Id from " + comboBox1.Text + "..ProductUnits as tt where tt.UnitId=(SELECT  Top 1 Id FROM " + comboBox1.Text + "..Units WHERE Name=ISNULL(BR.BIRIMADI,'ADET')) and  ProductId=(SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(ST.STOKKODU,CHAR(39),''))), case WHEN   ST.APB='TL' THEN 'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB'  WHEN   ST.APB='$' THEN '6FC103FD-34D6-4E41-6BED-08DADEA9075A'  WHEN   ST.APB='€' THEN 'AED5498A-84C3-4FDF-6BF0-08DADEA9075A' ELSE 'D702AA40-A61B-47CE-A0FE-5B16ECA0ABEB' END,NULL,NULL,ST.MALIYET,1,1,NULL,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 from " + comboBox2.Text + ".." + firma + "TBLSTOKLAR AS ST LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBIRIMLEREX AS BR ON ST.ANABIRIM=BR.IND WHERE ST.STOKKODU='" + TanimRootClass.Succes[i].KOD + "' AND ISNULL(ST.MALIYET,0)>0";

                            WriteLog(_kod, "StoklarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);


                            _kod = "";
                            _kod = _kod + ("INSERT INTO   [" + comboBox1.Text + "].[dbo].[ProductCategories] ([ProductId],[CategoryId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) ");

                            for (int z = 1; z < 21; z++)
                            {
                                switch (z)
                                {
                                    case 1:
                                        _özelkod = "Tür";
                                        break;
                                    case 2:
                                        _özelkod = "Sınıf";
                                        break;
                                    case 3:
                                        _özelkod = "Grup";
                                        break;
                                    case 4:
                                        _özelkod = "4-ÖK";
                                        break;
                                    case 5:
                                        _özelkod = "5-ÖK";
                                        break;
                                    case 6:
                                        _özelkod = "Sezon / Yıl";
                                        break;
                                    case 7:
                                        _özelkod = "Marka";
                                        break;
                                    case 8:
                                        _özelkod = "Model";
                                        break;
                                    case 9:
                                        _özelkod = "Renk";
                                        break;
                                    case 10:
                                        _özelkod = "Beden/No";
                                        break;
                                    case 11:
                                        _özelkod = "11-ÖK";
                                        break;

                                    case 12:
                                        _özelkod = "12-ÖK";
                                        break;
                                    case 13:
                                        _özelkod = "13-ÖK";
                                        break;
                                    case 14:
                                        _özelkod = "14-ÖK";
                                        break;
                                    case 15:
                                        _özelkod = "15-ÖK";
                                        break;
                                    case 16:
                                        _özelkod = "16-ÖK";
                                        break;
                                    case 17:
                                        _özelkod = "17-ÖK";
                                        break;
                                    case 18:
                                        _özelkod = "18-ÖK";
                                        break;
                                    case 19:
                                        _özelkod = "19-ÖK";
                                        break;
                                    case 20:
                                        _özelkod = "20-ÖK";
                                        break;
                                    default:
                                        _özelkod = "Bos";
                                        break;
                                }


                                switch (z)
                                {
                                    case 20:
                                        _kod = _kod + ("SELECT (SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(CAR.STOKKODU,CHAR(39),'')),(SELECT  TOP 1 Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD" + z + " and CategoryLableId=(SELECT Top 1  Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='" + _özelkod + "')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR  AS CAR WHERE CAR.STOKKODU='" + TanimRootClass.Succes[i].KOD + "' AND LEN(ISNULL(CAR.KOD" + z + ",''))>0 AND STOKKODU IS NOT NULL");
                                        break;
                                    default:
                                        _kod = _kod + ("SELECT (SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(CAR.STOKKODU,CHAR(39),'')),(SELECT  TOP 1 Id FROM " + comboBox1.Text + "..Categories WHERE name=CAR.KOD" + z + " and CategoryLableId=(SELECT Top 1  Id FROM " + comboBox1.Text + "..CategoryLables WHERE Name='" + _özelkod + "')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR  AS CAR WHERE CAR.STOKKODU='" + TanimRootClass.Succes[i].KOD + "' AND LEN(ISNULL(CAR.KOD" + z + ",''))>0 AND STOKKODU IS NOT NULL UNION ");
                                        break;
                                }

                            }
                            WriteLog(_kod, "StoklarLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);

                            switch (checkBox1.Checked)
                            {
                                case true:

                                    __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                    _kod = ("INSERT INTO    [" + comboBox1.Text + "].[dbo].[BusinessProducts] ([BusinessId],[ProductId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])  SELECT '" + __firmaind + "',(SELECT Top 1 Id From " + comboBox1.Text + "..Products where Code=REPLACE(CAR.STOKKODU,CHAR(39),'')),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 FROM " + comboBox2.Text + ".." + firma + "TBLSTOKLAR  AS CAR WHERE CAR.STOKKODU='" + TanimRootClass.Succes[i].KOD + "'");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                    break;
                                default:
                                    break;
                            }





                            break;
                        default:
                            break;


                    }

                }

            }
            catch (Exception ex)
            {
                WriteLog(_kod, "StoklarLog");
                WriteLog(_kod, "SerVisHataLog");
                WriteLog(ex.ToString(), "StoklarLog");
                WriteLog(ex.ToString(), "SerVisHataLog");
                HataKaydet(ex);

            }



        }

        void subekasa(string firma, string donem)
        {

            try
            {
                string _sqlkodu = "select SUB.SUBEADI AS KOD,ISNULL(KAS.KASAADI,'') AS DEPOADI,ISNULL(1,1) AS STATUS  from " + comboBox2.Text + ".." + firma + "TBLKRDSUBELER AS SUB LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLKRDKASALAR AS KAS ON KAS.SUBENO=SUB.IND ";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                if (rbAktarimServis != null && rbAktarimServis.Checked)
                {
                    ForzaApiAktarim skAktarimci = ApiAktarimciOlustur();
                    ApiAktarimSonuc skSonuc = CalistirApiGorevi(() => skAktarimci.SubeKasaAktar(dt));
                    ApiAdimSonucu("Subeler/Kasalar", "Şube/Kasa", skSonuc);
                    return;
                }

                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);
                WriteLog(jsonString, "SubeKasaLog");
                progressBar1.Maximum = TanimRootClass.Succes.Count();

                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;
                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Branches] WHERE  [Name]='" + TanimRootClass.Succes[i].KOD + "'");
                    switch (_ks)
                    {
                        case "0":
                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[Branches] ([Name],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) select TOP 1  SUBEADI,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE() FROM " + comboBox2.Text + ".." + firma + "TBLKRDSUBELER WHERE SUBEADI='" + TanimRootClass.Succes[i].KOD + "'");
                            WriteLog(_kod, "SubeKasaLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                        default:
                            break;
                    }


                    progressBar1.Value = i;
                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Cashiers] WHERE  [Name]='" + TanimRootClass.Succes[i].DEPOADI + "'");
                    switch (_ks)
                    {
                        case "0":
                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[Cashiers] ([Name],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) select TOP 1  KASAADI,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE() FROM " + comboBox2.Text + ".." + firma + "TBLKRDKASALAR WHERE KASAADI='" + TanimRootClass.Succes[i].DEPOADI + "'");
                            WriteLog(_kod, "SubeKasaLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                        default:
                            break;
                    }

                }
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "SubeKasaLog");
                WriteLog(ex.ToString(), "ServisHataLog");
                HataKaydet(ex);

            }



        }

        void subekasacaribazli(string firma, string donem)
        {
            if (rbAktarimServis != null && rbAktarimServis.Checked)
            {
                return;
            }

            try
            {
                string _sqlkodu = "";
                _sqlkodu = "select OZELKOD1 as KOD,OZELKOD2 AS DEPOADI,ISNULL(1,1) AS STATUS from " + comboBox2.Text + ".." + firma + donem + "VBASLIKLAR where LEN(OZELKOD1)>0  AND LEN(OZELKOD2)>0  GROUP BY OZELKOD1,OZELKOD2";
                DataTable dt = null;
                try { dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu); }
                catch
                {
                    _sqlkodu = "SELECT OZELKOD1 AS KOD, OZELKOD2 AS DEPOADI, 1 AS STATUS FROM " + comboBox2.Text + ".." + firma + donem + "TBLCARIHAREKETLERI WHERE LEN(ISNULL(OZELKOD1,''))>0 AND LEN(ISNULL(OZELKOD2,''))>0 GROUP BY OZELKOD1, OZELKOD2";
                    try { dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu); } catch { dt = null; }
                }
                if (dt == null || dt.Rows.Count == 0)
                {
                    dt = new DataTable();
                    dt.Columns.Add("KOD", typeof(string));
                    dt.Columns.Add("DEPOADI", typeof(string));
                    dt.Columns.Add("STATUS", typeof(int));
                    dt.Rows.Add("MERKEZ", "MERKEZ", 1);
                }
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);
                WriteLog(jsonString, "SubeKasaLog");
                progressBar1.Maximum = TanimRootClass.Succes.Count();
                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;
                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Branches] WHERE  [Name]='" + TanimRootClass.Succes[i].KOD + "'");
                    switch (_ks)
                    {
                        case "0":
                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[Branches] ([Name],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) select TOP 1  '" + TanimRootClass.Succes[i].KOD + "',1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE() ");
                            WriteLog(_kod, "SubeKasaLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                        default:
                            break;
                    }


                    progressBar1.Value = i;
                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Cashiers] WHERE  [Name]='" + TanimRootClass.Succes[i].DEPOADI + "'");
                    switch (_ks)
                    {
                        case "0":
                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[Cashiers] ([Name],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt) select TOP 1  '" + TanimRootClass.Succes[i].DEPOADI + "',1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE() ");
                            WriteLog(_kod, "SubeKasaLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                        default:
                            break;
                    }

                }
            }
            catch (Exception ex)
            {
                WriteLog(ex.ToString(), "SubeKasaLog");
                WriteLog(ex.ToString(), "ServisHataLog");
                HataKaydet(ex);

            }



        }

        void Kullanciliar(string firma, string donem)
        {

            try
            {
                string _sqlkodu = "select USERNAME AS KOD,USERNAME AS DEPOADI,ISNULL(STATUS,1) AS STATUS from " + comboBox2.Text + "..TBLUSERS";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);
                /*WriteLog(jsonString, "KullaniciLog");*/
                progressBar1.Maximum = TanimRootClass.Succes.Count();
                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;
                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Users] WHERE  [Email]='" + TanimRootClass.Succes[i].KOD + "'");
                    switch (_ks)
                    {
                        case "0":

                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[Users] ([FirstName],[LastName],[Email],[Status],CreatedUserId,CreatedAt,UpdatedUserId,UpdatedAt,PasswordHash,PasswordSalt,UserType,IsAdmin) select ISNULL(AD,USERNAME),ISNULL(SOYAD,USERNAME),USERNAME,ISNULL(STATUS,1),'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),(SELECT TOP 1 [PasswordHash] FROM " + comboBox1.Text + "..Users where Status=1 and IsAdmin=1),(SELECT TOP 1 PasswordSalt FROM " + comboBox1.Text + "..Users where Status=1 and IsAdmin=1),1,1 FROM " + comboBox2.Text + "..TBLUSERS WHERE USERNAME='" + TanimRootClass.Succes[i].KOD + "'");
                            WriteLog(_kod, "KullaniciLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                        default:
                            break;
                    }

                }
            }
            catch (Exception ex)
            {
                HataKaydet(ex);
                WriteLog(ex.ToString(), "ServisHataLog");
                WriteLog(ex.ToString(), "KullaniciLog");

            }



        }

        void kasahareketleri(string firma, string donem)
        {
            string __subeind;
            string __kasaind;
            string __parabirimi;
            try
            {
                String strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");
                string _sqlkodu = "SELECT * FROM " + firma + donem + "TBLKASA WITH (NOLOCK) WHERE ISLEMTIPI=1 AND ISNULL(FORZA,0)=0 AND ISLEM>0 AND TARIH>='" + strStartDate + "'";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                if (dt == null || dt.Rows.Count == 0)
                {
                    WriteLog("Aktarılacak kasa hareketi bulunamadı.", "KasaHareketleriLog");
                    return;
                }

                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString + "}";

                WriteLog(jsonString, "KasaHareketleriLog");
                TrendyolProduct.KasaHareketleri.KasaHareketleriRoot KasaHareketClass = JsonConvert.DeserializeObject<TrendyolProduct.KasaHareketleri.KasaHareketleriRoot>(jsonString);

                if (KasaHareketClass == null || KasaHareketClass.Succes == null || KasaHareketClass.Succes.Count == 0)
                {
                    WriteLog("Kasa hareketleri listesi boş.", "KasaHareketleriLog");
                    return;
                }

                progressBar1.Maximum = KasaHareketClass.Succes.Count;

                string forzaDb = (this.comboBox1.Text ?? "").Trim();
                string vegaDb = (this.comboBox2.Text ?? "").Trim();

                string defaultUserId = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..Users WITH (NOLOCK) WHERE Status=1");
                if (string.IsNullOrEmpty(defaultUserId)) defaultUserId = "00000000-0000-0000-0000-000000000000";
                if (string.IsNullOrEmpty(_forzakullaniciind)) _forzakullaniciind = defaultUserId;

                string businessId = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..Businesses WITH (NOLOCK) WHERE Code='" + (this.comboBox5.Text ?? "").Trim() + "'");

                int aktarilanSayisi = 0;

                for (int i = 0; i < KasaHareketClass.Succes.Count; i++)
                {
                    var item = KasaHareketClass.Succes[i];
                    if (item == null) continue;

                    progressBar1.Value = i;

                    decimal gelir = item.GELIR.HasValue ? Convert.ToDecimal(item.GELIR.Value) : 0m;
                    decimal gider = item.GIDER.HasValue ? Convert.ToDecimal(item.GIDER.Value) : 0m;
                    decimal tutar = gelir > 0 ? gelir : gider;
                    if (tutar <= 0) continue;

                    bool isGiris = gelir > 0;

                    string subeAdi = !string.IsNullOrEmpty(item.SUBEADI) ? item.SUBEADI.Trim() : "MERKEZ";
                    string kasaAdi = !string.IsNullOrEmpty(item.KASAADI) ? item.KASAADI.Trim() : "MERKEZ";

                    __subeind = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..Branches WITH (NOLOCK) WHERE Name='" + subeAdi + "' AND Status=1");
                    if (string.IsNullOrEmpty(__subeind))
                        __subeind = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..Branches WITH (NOLOCK) WHERE Status=1");

                    __kasaind = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..Cashiers WITH (NOLOCK) WHERE Name='" + kasaAdi + "' AND Status=1");
                    if (string.IsNullOrEmpty(__kasaind))
                        __kasaind = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..Cashiers WITH (NOLOCK) WHERE Status=1");

                    switch (item.PARABIRIMI)
                    {
                        case "TL":
                            __parabirimi = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..CurrencyUnits WITH (NOLOCK) WHERE Name='TRY'");
                            break;
                        case "$":
                            __parabirimi = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..CurrencyUnits WITH (NOLOCK) WHERE Name='USD'");
                            break;
                        case "€":
                            __parabirimi = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..CurrencyUnits WITH (NOLOCK) WHERE Name='EUR'");
                            break;
                        default:
                            __parabirimi = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..CurrencyUnits WITH (NOLOCK) WHERE Name='TRY'");
                            break;
                    }
                    if (string.IsNullOrEmpty(__parabirimi))
                        __parabirimi = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..CurrencyUnits WITH (NOLOCK)");

                    string docTypeShort = isGiris ? "NakGir" : "NakÇık";
                    string docTypeId = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..DocumentTypes WITH (NOLOCK) WHERE JoinType=6 AND ShortName LIKE '" + docTypeShort + "%'");
                    if (string.IsNullOrEmpty(docTypeId))
                        docTypeId = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM " + forzaDb + "..DocumentTypes WITH (NOLOCK) WHERE JoinType=6 AND IsInput=" + (isGiris ? "1" : "0"));

                    decimal kur = item.KUR.HasValue && item.KUR.Value > 0 ? Convert.ToDecimal(item.KUR.Value) : 1m;
                    decimal dtutar = kur > 0 ? Math.Round(tutar / kur, 2) : tutar;

                    string tarihStr = item.TARIH.HasValue ? item.TARIH.Value.ToString("yyyy-MM-dd") : strStartDate;
                    string evrakNo = item.EVRAKNO != null && !string.IsNullOrEmpty(item.EVRAKNO.ToString()) ? item.EVRAKNO.ToString().Trim() : ("KSA" + item.IND);
                    string aciklama = !string.IsNullOrEmpty(item.ACIKLAMA) ? item.ACIKLAMA.Replace("'", "''").Trim() : (isGiris ? "Kasa Gelir" : "Kasa Gider");

                    string varMi = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM " + forzaDb + "..Payments WITH (NOLOCK) WHERE Status=1 AND SpecialCode5='KS_" + item.IND + "' AND BusinessId='" + businessId + "'");
                    if (varMi != "0")
                    {
                        SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + vegaDb + "]..[" + firma + donem + "TBLKASA] SET FORZA=1 WHERE IND='" + item.IND + "'");
                        continue;
                    }

                    string newPayId = Guid.NewGuid().ToString();
                    string tutarSql = tutar.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string dtutarSql = dtutar.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string kurSql = kur.ToString(System.Globalization.CultureInfo.InvariantCulture);

                    string sqlPayment = string.Format(@"
                    INSERT INTO [{0}]..[Payments] 
                    ([Id], [DocumentTypeId],[PayNumber],[Date],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[BusinessId],[BranchId],[GrandTotal],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IsLocked],[DocumentId],[PaymentId],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status])
                    VALUES ('{1}', '{2}', '{3}', '{4}', '00000000-0000-0000-0000-000000000000', '{5}', 'Kasa', '{6}', '{7}', '', '{8}', '{9}', '{10}', {11}, '{12}', {13}, {14}, NULL, NULL, NULL, 0, '{5}', GETDATE(), '{5}', GETDATE(), 1)",
                        forzaDb, newPayId, docTypeId, evrakNo, tarihStr, _forzakullaniciind, subeAdi, kasaAdi, "KS_" + item.IND, businessId, __subeind, tutarSql, __parabirimi, dtutarSql, kurSql);

                    SqlIslemleri.InsertUpdateDeleteYap(sqlPayment);

                    string newDetailId = Guid.NewGuid().ToString();
                    string sqlDetail = string.Format(@"
                    INSERT INTO [{0}]..[PaymentDetails]
                    ([Id], [PaymentId],[Description1],[Description2],[Amount],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[ProjectId],[CashierId],[CustomerId],[CustomerName],[PaymentType],[TrackKey],[MaturityDate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[BankAccountId],[BankCardContractDetailId])
                    VALUES ('{1}', '{2}', '{3}', '{4}', {5}, '{6}', {7}, '00000000-0000-0000-0000-000000000000', {7}, {8}, {8}, '00000000-0000-0000-0000-000000000000', '{9}', '00000000-0000-0000-0000-000000000000', '{10}', 1, '00000000-0000-0000-0000-000000000000', '{11}', '{12}', GETDATE(), '{12}', GETDATE(), 1, '00000000-0000-0000-0000-000000000000', '00000000-0000-0000-0000-000000000000')",
                        forzaDb, newDetailId, newPayId, aciklama, (isGiris ? "Kasa Gelir" : "Kasa Gider"), tutarSql, __parabirimi, dtutarSql, kurSql, __kasaind, kasaAdi, tarihStr, _forzakullaniciind);

                    SqlIslemleri.InsertUpdateDeleteYap(sqlDetail);

                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + vegaDb + "]..[" + firma + donem + "TBLKASA] SET FORZA=1 WHERE IND='" + item.IND + "'");

                    aktarilanSayisi++;
                }

                WriteLog(string.Format("Kasa hareketleri aktarımı tamamlandı. Toplam {0} hareket aktarıldı.", aktarilanSayisi), "KasaHareketleriLog");
            }
            catch (Exception ex)
            {
                HataKaydet(ex);
                WriteLog(ex.ToString(), "ServisHataLog");
                WriteLog(ex.ToString(), "KasaHareketleriLog");
            }
        }

        private string CariDevirSorgusuOlustur(string vegaDb, string firma, string donem, DateTime devirTarihi, bool belgelerAktariliyor)
        {
            string strGun = devirTarihi.ToString("yyyy-MM-dd");
            string strGunSonu = devirTarihi.ToString("yyyy-MM-dd 23:59:59");
            string tarihKosulu = belgelerAktariliyor
                ? ("(HR.TARIH < '" + strGun + "')")
                : ("(HR.TARIH <= '" + strGunSonu + "')");

            return
                "SELECT REPLACE(LTRIM(RTRIM(CAR.FIRMAKODU)),CHAR(39),'') AS KOD, " +
                "ISNULL(CAR.FIRMAADI, CAR.FIRMAKODU) AS FIRMAADI, " +
                "CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(HR.PARABIRIMI,'TL')))) IN ('','TL','TRY','TRL') THEN 'TL' " +
                "     WHEN UPPER(LTRIM(RTRIM(ISNULL(HR.PARABIRIMI,'TL')))) IN ('$','USD','DOLAR') THEN '$' " +
                "     WHEN UPPER(LTRIM(RTRIM(ISNULL(HR.PARABIRIMI,'TL')))) IN ('€','EUR','EURO') THEN '€' " +
                "     ELSE LTRIM(RTRIM(ISNULL(HR.PARABIRIMI,'TL'))) END AS PARABIRIMI, " +
                "SUM(ISNULL(HR.BORC,0) - ISNULL(HR.ALACAK,0)) AS BAKIYE, " +
                "ABS(SUM(ISNULL(HR.BORC,0) - ISNULL(HR.ALACAK,0))) AS GBAKIYE, " +
                "ABS(SUM((ISNULL(HR.BORC,0) - ISNULL(HR.ALACAK,0)) / CASE WHEN ISNULL(HR.KUR,0) <= 0 THEN 1 ELSE HR.KUR END)) AS KURGBAKIYE, " +
                "CASE WHEN ABS(SUM((ISNULL(HR.BORC,0) - ISNULL(HR.ALACAK,0)) / CASE WHEN ISNULL(HR.KUR,0) <= 0 THEN 1 ELSE HR.KUR END)) > 0 " +
                "     THEN ABS(SUM(ISNULL(HR.BORC,0) - ISNULL(HR.ALACAK,0))) / ABS(SUM((ISNULL(HR.BORC,0) - ISNULL(HR.ALACAK,0)) / CASE WHEN ISNULL(HR.KUR,0) <= 0 THEN 1 ELSE HR.KUR END)) " +
                "     ELSE 1 END AS KUR " +
                "FROM [" + vegaDb + "]..[" + firma + donem + "TBLCARIHAREKETLERI] AS HR " +
                "INNER JOIN [" + vegaDb + "]..[" + firma + "TBLCARI] AS CAR ON CAR.IND = HR.FIRMANO " +
                "WHERE CAR.FIRMAKODU IS NOT NULL AND LTRIM(RTRIM(CAR.FIRMAKODU)) <> '' AND " + tarihKosulu + " " +
                "GROUP BY REPLACE(LTRIM(RTRIM(CAR.FIRMAKODU)),CHAR(39),''), ISNULL(CAR.FIRMAADI, CAR.FIRMAKODU), " +
                "CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(HR.PARABIRIMI,'TL')))) IN ('','TL','TRY','TRL') THEN 'TL' " +
                "     WHEN UPPER(LTRIM(RTRIM(ISNULL(HR.PARABIRIMI,'TL')))) IN ('$','USD','DOLAR') THEN '$' " +
                "     WHEN UPPER(LTRIM(RTRIM(ISNULL(HR.PARABIRIMI,'TL')))) IN ('€','EUR','EURO') THEN '€' " +
                "     ELSE LTRIM(RTRIM(ISNULL(HR.PARABIRIMI,'TL'))) END " +
                "HAVING ABS(SUM(ISNULL(HR.BORC,0) - ISNULL(HR.ALACAK,0))) >= 0.01";
        }

        private DataTable StokDevirTablosuGetir(string vegaDb, string firma, string donem, DateTime devirTarihi)
        {
            string devirGunSonu = devirTarihi.ToString("yyyy-MM-dd 23:59:59");
            string depoEnvTabloVar = SqlIslemleri.TekVeriOku("SELECT CASE WHEN OBJECT_ID('[" + vegaDb + "].[dbo].[" + firma + donem + "TBLDEPOENVANTER]', 'U') IS NOT NULL THEN '1' ELSE '0' END");
            string depoEnvSayi = (depoEnvTabloVar == "1")
                ? SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM [" + vegaDb + "]..[" + firma + donem + "TBLDEPOENVANTER] WHERE TARIH <= '" + devirGunSonu + "'")
                : "0";
            bool depoEnvKullan = (depoEnvTabloVar == "1" && depoEnvSayi != "0" && !string.IsNullOrEmpty(depoEnvSayi));

            string hareketTabloSql = depoEnvKullan
                ? ("[" + vegaDb + "]..[" + firma + donem + "TBLDEPOENVANTER] AS HR")
                : ("(SELECT STOKNO, DEPO, TARIH, (ISNULL(GIREN,0) - ISNULL(CIKAN,0)) AS ENVANTER FROM [" + vegaDb + "]..[" + firma + donem + "TBLSTOKHAREKETLERI]) AS HR");

            string sql =
                "SELECT ISNULL(NULLIF(LTRIM(RTRIM(DEP.DEPOKODU)),''), 'MERKEZ') AS DEPOKODU, " +
                "REPLACE(LTRIM(RTRIM(ST.STOKKODU)), CHAR(39), '') AS STOKKODU, " +
                "ISNULL(ST.MALINCINSI, ST.STOKKODU) AS MALINCINSI, " +
                "ISNULL(NULLIF(LTRIM(RTRIM(BR.BIRIMADI)),''), 'ADET') AS BIRIMADI, " +
                "ISNULL(BR.KDV, 0) AS KDV, " +
                "ISNULL(NULLIF(ST.MALIYET, 0), ISNULL(ST.ALISFIYATI, 0)) AS MALIYET, " +
                "SUM(ISNULL(HR.ENVANTER, 0)) AS MIKTAR " +
                "FROM [" + vegaDb + "]..[" + firma + "TBLSTOKLAR] AS ST " +
                "LEFT JOIN [" + vegaDb + "]..[" + firma + "TBLBIRIMLEREX] AS BR ON ST.ANABIRIM = BR.IND " +
                "INNER JOIN " + hareketTabloSql + " ON HR.STOKNO = ST.IND " +
                "LEFT JOIN [" + vegaDb + "]..[" + firma + "TBLDEPOLAR] AS DEP ON DEP.IND = HR.DEPO " +
                "WHERE ST.STOKKODU IS NOT NULL AND LTRIM(RTRIM(ST.STOKKODU)) <> '' " +
                "AND HR.TARIH <= '" + devirGunSonu + "' AND ISNULL(ST.STOKTIPI, 0) NOT IN (100,35,29,30,31,24) " +
                "GROUP BY ISNULL(NULLIF(LTRIM(RTRIM(DEP.DEPOKODU)),''), 'MERKEZ'), " +
                "REPLACE(LTRIM(RTRIM(ST.STOKKODU)), CHAR(39), ''), " +
                "ISNULL(ST.MALINCINSI, ST.STOKKODU), " +
                "ISNULL(NULLIF(LTRIM(RTRIM(BR.BIRIMADI)),''), 'ADET'), " +
                "ISNULL(BR.KDV, 0), " +
                "ISNULL(NULLIF(ST.MALIYET, 0), ISNULL(ST.ALISFIYATI, 0)) " +
                "HAVING ABS(SUM(ISNULL(HR.ENVANTER, 0))) > 0.0001";

            return SqlIslemleri.VerileriTabloyaDoldur(sql);
        }

        void CariBakiye(string firma, string donem)
        {
            try
            {
                bool belgelerSecili = false;
                for (int c = 0; c < checkedListBox1.Items.Count; c++)
                {
                    if (checkedListBox1.GetItemChecked(c) && checkedListBox1.Items[c].ToString() == "Belgeler")
                    {
                        belgelerSecili = true;
                        break;
                    }
                }

                string _sqlkodu = CariDevirSorgusuOlustur(comboBox2.Text, firma, donem, Convert.ToDateTime(this.dateTimePicker1.Value), belgelerSecili);
                String strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd 01:00:00");
                string devirGun = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy.MM.dd");

                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + JsonConvert.SerializeObject(dt) + "}";
                TrendyolProduct.CaridevirClass.CariDevirRoot CariDevirRootClass = JsonConvert.DeserializeObject<TrendyolProduct.CaridevirClass.CariDevirRoot>(jsonString);
                WriteLog(jsonString, "CariDevirLog");

                if (CariDevirRootClass == null || CariDevirRootClass.Succes == null || CariDevirRootClass.Succes.Count == 0)
                {
                    LogEkle("  ℹ️ [SQL] Aktarılacak cari devir bakiyesi bulunamadı.", Color.FromArgb(100, 116, 139));
                    return;
                }

                int aktarilan = 0;
                int atlananMevcut = 0;
                int bulunamayanCari = 0;
                string tryId = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[CurrencyUnits] WHERE Code='TRY' OR Name='TRY'");
                string usdId = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[CurrencyUnits] WHERE Code='USD' OR Name='USD'");
                string eurId = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[CurrencyUnits] WHERE Code='EUR' OR Name='EUR'");

                progressBar1.Maximum = CariDevirRootClass.Succes.Count();
                for (int i = 0; i < CariDevirRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;
                    var item = CariDevirRootClass.Succes[i];
                    string cariKod = (item.KOD ?? "").Trim();
                    if (string.IsNullOrEmpty(cariKod)) continue;

                    switch ((item.PARABIRIMI ?? "TL").Trim())
                    {
                        case "$":
                        case "USD":
                            __parabirimi = !string.IsNullOrEmpty(usdId) ? usdId : tryId;
                            break;
                        case "€":
                        case "EUR":
                            __parabirimi = !string.IsNullOrEmpty(eurId) ? eurId : tryId;
                            break;
                        default:
                            __parabirimi = tryId;
                            break;
                    }

                    string musteriId = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Customers] WHERE [CustomerNumber]='" + cariKod + "'");
                    if (string.IsNullOrEmpty(musteriId))
                    {
                        bulunamayanCari++;
                        WriteLog("Cari firma Kodu Forza'da Yok:" + cariKod, "CariDevirLog");
                        LogEkle(string.Format("  ⚠️ [SQL] Cari Forza'da bulunamadı, devir atlandı: {0} - {1} (Önce 'Cariler' modülünü aktarınız)", cariKod, item.FIRMAADI), Color.FromArgb(180, 83, 9));
                        continue;
                    }

                    string musteriAdi = SqlIslemleri.TekVeriOku("SELECT TOP 1 REPLACE(ISNULL(Name,''),CHAR(39),'') FROM [" + comboBox1.Text + "]..[Customers] WHERE Id='" + musteriId + "'");
                    if (string.IsNullOrEmpty(musteriAdi)) musteriAdi = (item.FIRMAADI ?? cariKod).Replace("'", "");

                    string docTypeId = (item.BAKIYE < 0) ? __caridevirgiris : __caridevircikis;
                    string numPrefix = (item.BAKIYE < 0) ? "CDGF" : "CDCF";
                    if (string.IsNullOrEmpty(docTypeId)) continue;

                    // Ayni cari + firma + para birimi + devir tarihi icin aktif devir bordrosu zaten varsa mukerrer ekleme
                    string mevcutKontrol = SqlIslemleri.TekVeriOku(
                        "SELECT COUNT(*) FROM [" + comboBox1.Text + "]..[Payments] P " +
                        "INNER JOIN [" + comboBox1.Text + "]..[PaymentDetails] PD ON PD.PaymentId = P.Id AND PD.Status = 1 " +
                        "WHERE P.Status = 1 AND P.DocumentTypeId = '" + docTypeId + "' AND P.BusinessId = '" + __firmaind + "' " +
                        "AND PD.CustomerId = '" + musteriId + "' AND PD.CurrencyUnitId = '" + __parabirimi + "' " +
                        "AND CONVERT(nvarchar(10), P.Date, 102) = '" + devirGun + "'");
                    if (mevcutKontrol != "0" && !string.IsNullOrEmpty(mevcutKontrol))
                    {
                        atlananMevcut++;
                        continue;
                    }

                    string payNumber = SqlIslemleri.TekVeriOku("SELECT '" + numPrefix + "' + CAST(COUNT(*)+1 AS nvarchar(50)) FROM [" + comboBox1.Text + "]..[Payments] WHERE DocumentTypeId='" + docTypeId + "'");
                    decimal kur = item.KUR <= 0m ? 1m : item.KUR;
                    string strGbakiye = Math.Abs(item.GBAKIYE).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string strKurGbakiye = Math.Abs(item.KURGBAKIYE).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string strKur = kur.ToString(System.Globalization.CultureInfo.InvariantCulture);

                    _kod = "INSERT INTO [" + comboBox1.Text + "]..[Payments] ([DocumentTypeId],[PayNumber],[Date],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[BusinessId],[BranchId],[GrandTotal],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IsLocked],[DocumentId],[PaymentId],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) " +
                        "SELECT '" + docTypeId + "','" + payNumber + "','" + strStartDate + "','00000000-0000-0000-0000-000000000000','" + __userind + "','Devir','','','','','" + __firmaind + "','" + __subeind + "','" + strGbakiye + "','" + __parabirimi + "','" + strKurGbakiye + "','" + strKur + "',NULL,NULL,NULL,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1";
                    WriteLog(_kod, "CariDevirLog");
                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                    __forzaindmax = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Payments] WHERE PayNumber='" + payNumber + "' AND DocumentTypeId='" + docTypeId + "' ORDER BY CreatedAt DESC");
                    if (string.IsNullOrEmpty(__forzaindmax))
                        __forzaindmax = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Payments] ORDER BY CreatedAt DESC");

                    _kod = "INSERT INTO [" + comboBox1.Text + "]..[PaymentDetails] ([PaymentId],[Description1],[Description2],[Amount],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[ProjectId],[CashierId],[CustomerId],[CustomerName],[PaymentType],[TrackKey],[MaturityDate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[BankAccountId],[BankCardContractDetailId]) " +
                        "SELECT '" + __forzaindmax + "','Devir','','" + strGbakiye + "','" + __parabirimi + "','" + strKurGbakiye + "','00000000-0000-0000-0000-000000000000','" + strGbakiye + "','" + strKur + "','" + strKur + "','00000000-0000-0000-0000-000000000000','" + __kasaind + "','" + musteriId + "','" + musteriAdi + "',6,'00000000-0000-0000-0000-000000000000','" + strStartDate + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'00000000-0000-0000-0000-000000000000','00000000-0000-0000-0000-000000000000'";
                    WriteLog(_kod, "CariDevirLog");
                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                    aktarilan++;
                    if (aktarilan <= 25 || aktarilan % 25 == 0)
                    {
                        LogEkle(string.Format("  ✅ [SQL] Cari devir aktarıldı: {0} - {1} ({2}: {3:N2} {4})",
                            cariKod, musteriAdi, item.BAKIYE < 0 ? "Alacak/Giriş" : "Borç/Çıkış", Math.Abs(item.GBAKIYE), item.PARABIRIMI), Color.FromArgb(22, 101, 52));
                    }
                }

                if (aktarilan > 0)
                {
                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + comboBox2.Text + "]..[" + firma + donem + "TBLCARIHAREKETLERI] SET FORZA=1 WHERE ISNULL(FORZA,0)=0 AND IZAHAT IN (103,104)");
                }

                LogEkle(string.Format("🎉 [SQL] Cari Devir tamamlandı: {0} aktarıldı, {1} zaten kayıtlı (atlandı), {2} cari Forza'da bulunamadı.",
                    aktarilan, atlananMevcut, bulunamayanCari), aktarilan > 0 ? Color.FromArgb(22, 101, 52) : Color.FromArgb(100, 116, 139), true);
            }
            catch (Exception ex)
            {
                HataKaydet(ex);
                WriteLog(ex.ToString(), "ServisHataLog");
                WriteLog(ex.ToString(), "CariDevirLog");
                LogEkle("  ⛔ [SQL] Cari Devir hatası: " + ex.Message, Color.FromArgb(185, 28, 28));
            }
        }
        void CariBelgeDevir(string firma, string donem, string BelgeTipi)
        {

            string _caribelgeind;
            string _bankabelgeind;
            string _sqlkodu;
            string __newid;
            string __evraktipi;
            try
            {
                String strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");
                String vade = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");

                switch (BelgeTipi)
                {
                    case "2":
                        _sqlkodu = "SELECT CAR.FIRMAADI,CEK.KESIDEEDEN,HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,BAN.KOD,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,CEK.BANKAHESAPNO,CEK.KESIDEYERI,CEK.BELGENO,CEK.TAKIPNO FROM " + firma + donem + "TBLCARGIRBASLIK AS HR LEFT JOIN " + firma + donem + "TBLCARGIRHAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN " + firma + "TBLBANKALAR AS BAN ON BAN.IND=HRK.BANKANO LEFT JOIN " + firma + donem + "TBLCEKGIRIS AS CEK ON CEK.IND=HRK.BELGELINK WHERE HR.IPTAL=0 AND IZAHAT=2 AND HRK.STATUS=1";
                        __evraktipi = "6B400CF3-D1AE-4CCC-B27D-08DA9D3F6938";
                        break;
                    case "3":
                        _sqlkodu = "SELECT  CAR.FIRMAADI,CEK.KESIDEEDEN, HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,'SENET' AS KOD,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,'' AS BANKAHESAPNO,CEK.SEHIR AS  KESIDEYERI,CEK.BELGENO,CEK.TAKIPNO FROM " + firma + donem + "TBLCARGIRBASLIK AS HR LEFT JOIN " + firma + donem + "TBLCARGIRHAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN " + firma + "TBLBANKALAR AS BAN ON BAN.IND=HRK.BANKANO LEFT JOIN " + firma + donem + "TBLSENETGIRIS AS CEK ON CEK.IND=HRK.BELGELINK WHERE HR.IPTAL=0 AND IZAHAT=3 AND HRK.STATUS=8 ";
                        __evraktipi = "6B400CF3-D1AE-4CCC-B27D-08DA9D3F6938";
                        break;
                    case "4":
                        _sqlkodu = "SELECT  CAST(HRK.ACIKLAMA AS NVARCHAR(4000)) AS ACIKLAMA,CAR.FIRMAADI,'' AS KESIDEEDEN,HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,BAN.KOD,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,'' AS BANKAHESAPNO,'' AS KESIDEYERI,CEK.BELGENO,'' AS TAKIPNO  FROM " + firma + donem + "TBLCARGIRBASLIK AS HR LEFT JOIN " + firma + donem + "TBLCARGIRHAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN " + firma + "TBLBANKALAR AS BAN ON BAN.IND=HRK.BANKANO LEFT JOIN " + firma + donem + "TBLCEKGIRIS AS CEK ON CEK.IND=HRK.BELGELINK WHERE HR.IPTAL=0 AND IZAHAT=4 AND HRK.STATUS=27";
                        __evraktipi = "1EA79E85-F85A-41FD-BA30-334BCF9ADA18";
                        break;
                    default:
                        _sqlkodu = "";

                        __evraktipi = "00000000-0000-0000-0000-000000000000";
                        break;
                }


                WriteLog(_sqlkodu, "CariEvrakDevirBelgesi");

                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.CariBelgeDevir.CariBelgeDevirRoot CariDevirRootClass = JsonConvert.DeserializeObject<TrendyolProduct.CariBelgeDevir.CariBelgeDevirRoot>(jsonString);
                WriteLog(jsonString, "CariEvrakDevirBelgesi");
                progressBar1.Maximum = CariDevirRootClass.Succes.Count();
                for (int i = 0; i < CariDevirRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;


                    switch (BelgeTipi)
                    {

                        case "2":
                            _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[BankAccounts] WHERE  [BankAccountName]='" + CariDevirRootClass.Succes[i].KOD + "' AND ISNULL(CustomerId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000'");
                            _bankabelgeind = _ks;
                            break;
                        case "3":
                            _bankabelgeind = "00000000-0000-0000-0000-000000000000";
                            _ks = "1";
                            break;
                        case "4":

                            _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[BankAccounts] WHERE  [BankAccountName]='" + CariDevirRootClass.Succes[i].KOD + "' AND ISNULL(CustomerId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000'");
                            _bankabelgeind = _ks;
                            break;

                        default:
                            _bankabelgeind = "00000000-0000-0000-0000-000000000000";
                            break;
                    }




                    switch (_ks)
                    {
                        case "0":

                            WriteLog("Banka Kodu Foraza Yok:" + CariDevirRootClass.Succes[i].KOD + "", "CariEvrakDevirBelgesi");


                            break;
                        default:

                            switch (BelgeTipi)
                            {

                                case "2":
                                case "4":

                                    _bankabelgeind = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..[BankAccounts] WHERE Status=1 AND [BankAccountName]='" + CariDevirRootClass.Succes[i].KOD + "' ORDER BY CASE WHEN ISNULL(CustomerId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000' THEN 0 ELSE 1 END, CreatedAt");
                                    break;
                                case "3":
                                    _bankabelgeind = "00000000-0000-0000-0000-000000000000";
                                    break;
                            }
                            switch (BelgeTipi)
                            {

                                case "2":
                                case "3":
                                case "4":

                                    __newid = SqlIslemleri.TekVeriOku("select NEWID()");
                                    _caribelgeind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Customers] WHERE  [CustomerNumber]='" + CariDevirRootClass.Succes[i].FIRMAKODU + "'");
                                    _kod = ("INSERT INTO [" + comboBox1.Text + "]..[Payments] ([DocumentTypeId],[PayNumber],[Date],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[BusinessId],[BranchId],[GrandTotal],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IsLocked],[DocumentId],[PaymentId],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + __caridevirgiris + "','GID" + i + "','" + strStartDate + "','00000000-0000-0000-0000-000000000000','" + __userind + "','Devir','','','','','" + __firmaind + "','" + __subeind + "','" + CariDevirRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "','" + __parabirimi + "','" + CariDevirRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "',1,NULL,NULL,NULL,0,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1");
                                    WriteLog(_kod, "CariEvrakDevirBelgesi");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                    __forzaindmax = SqlIslemleri.TekVeriOku("SELECT Top 1  Id FROM " + comboBox1.Text + "..Payments Order By CreatedAt desc");
                                    vade = Convert.ToDateTime(CariDevirRootClass.Succes[i].VADE).ToString("yyyy-MM-dd");
                                    _kod = ("INSERT INTO [" + comboBox1.Text + "]..[PaymentDetails]  ([PaymentId],[Description1],[Description2],[Amount],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[ProjectId],[CashierId],[CustomerId],[CustomerName],[PaymentType],[TrackKey],[MaturityDate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],BankAccountId,BankCardContractDetailId,CheckPromissoryNoteNumber,CheckPromissoryNoteLocation,CheckPromissoryNoteTrackNumber) SELECT '" + __forzaindmax + "','BankaDevir','',ABS('" + CariDevirRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "'),'" + __parabirimi + "',ABS('" + CariDevirRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "'),'00000000-0000-0000-0000-000000000000',ABS('" + CariDevirRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "'),'" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','00000000-0000-0000-0000-000000000000','" + __kasaind + "','" + _caribelgeind + "','" + CariDevirRootClass.Succes[i].FIRMAKODU + "'," + BelgeTipi + ",'" + __newid + "','" + vade + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + _bankabelgeind + "','00000000-0000-0000-0000-000000000000','" + CariDevirRootClass.Succes[i].BELGENO + "','" + CariDevirRootClass.Succes[i].KESIDEYERI + "','" + CariDevirRootClass.Succes[i].TAKIPNO + "'");
                                    WriteLog(_kod, "CariEvrakDevirBelgesi");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                    _kod = "INSERT INTO  [" + comboBox1.Text + "]..Transactions ([PaymentDetailId] ,[Date] ,[TransactionStateId] ,[BankAccountId] ,[CashierId] ,[TrackKey] ,[CreatedUserId] ,[CreatedAt] ,[UpdatedUserId] ,[UpdatedAt] ,[Status])   select Id,GETDATE(),'" + __evraktipi + "',BankAccountId,CashierId,TrackKey, CreatedUserId,GETDATE(),UpdatedUserId,GETDATE(),Status from [" + comboBox1.Text + "]..PaymentDetails where Id=(select Top 1 Id from [" + comboBox1.Text + "]..PaymentDetails order by CreatedAt desc)";
                                    WriteLog(_kod, "CariEvrakDevirBelgesi");
                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);





                                    break;
                                default:
                                    break;
                            }


                            WriteLog(_kod, "CariEvrakDevirBelgesi");

                            break;
                    }

                }
            }
            catch (Exception ex)
            {
                HataKaydet(ex);
                WriteLog(ex.ToString(), "ServisHataLog");
                WriteLog(ex.ToString(), "CariEvrakDevirBelgesi");

            }



        }

        void CariBelgeHareketAktarma(string firma, string donem, string BelgeTipi)
        {
            if (chkHizliTopluSql != null && chkHizliTopluSql.Checked && (rbAktarimServis == null || !rbAktarimServis.Checked)) { CariBordroTopluSqlBatch(firma, donem); return; }

            string __forzabelgetipih;
            string BelgeTipi1;
            string _caribelgeind;
            string _bankabelgeind;
            string _sqlkodu;
            string __newid;
            string __evraktipi;
            string __hareketkodu;
            string ___hareketkodubelge;
            string __hareketacikla;
            string _belgekontrol;
            string __bparabirimi;
            try
            {

                String strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");
                String vade = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");

                __hareketkodu = "select  CAST(CONVERT(NVARCHAR(10), TARIH, 102) + '  ' + CONVERT(NVARCHAR(10), max(SIRALAMATARIHI), 108) AS DATETIME) AS TARIH	,'' as FIRMAKODU,'' as FIRMAADI	,0 as IND	,0  AS FIRMANO	,IZAHAT	,EVRAKNO	,SUM(BORC + ALACAK) AS TUTAR	,LN	,HR.PARABIRIMI	,KUR	,GETDATE() AS SIRALAMATARIHI	,ISNULL(OZELKOD1, '') AS K1	,ISNULL(OZELKOD2, '') AS K2	,ISNULL(OZELKOD3, '') AS K3	,ISNULL(OZELKOD, '') AS K4	,ISNULL(OZELKOD5, '') AS K5	,ISNULL(OZELKOD6, '') AS K6	,ISNULL(OZELKOD7, '') AS K7	,ISNULL(OZELKOD8, '') AS K8	,ISNULL(CAST(ALTNOT AS nvarchar(1000)), '') AS ALTNOT,SUM(BORC + ALACAK)/ISNULL(NULLIF(KUR,0),1) AS DTUTAR,(SELECT TOP 1 BASLIKKURU FROM " + firma + donem + "TBLCARIGENELHAREKET WHERE BELGEIND=HR.LN AND BELGEIZAHAT=HR.IZAHAT) AS BKUR,(SELECT TOP 1 BASLIKPARABIRIMI FROM " + firma + donem + "TBLCARIGENELHAREKET WHERE BELGEIND=HR.LN AND BELGEIZAHAT=HR.IZAHAT) AS BPARABIRIMI,	SUM(BORC + ALACAK)+(SELECT TOP 1 BASLIKKURU FROM " + firma + donem + "TBLCARIGENELHAREKET WHERE BELGEIND=HR.LN AND BELGEIZAHAT=HR.IZAHAT) AS DBTUTAR from " + firma + donem + "TBLCARIHAREKETLERI AS HR LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO WHERE ISNULL(KUR,0)<>0 AND IZAHAT IN (11,12,13,14,83,84,18,19) AND HR.FIRMANO>0 AND HR.TARIH>='" + strStartDate + "' AND ISNULL(FORZA,0)=0 GROUP BY HR.TARIH,HR.IZAHAT,HR.EVRAKNO,HR.LN,HR.PARABIRIMI,HR.KUR,HR.OZELKOD1,HR.OZELKOD2,HR.OZELKOD3,HR.OZELKOD5,HR.OZELKOD6,HR.OZELKOD,HR.OZELKOD7,HR.OZELKOD8,ISNULL(CAST(ALTNOT AS nvarchar(1000)), '')  ORDER BY HR.TARIH";
                WriteLog(__hareketkodu, "CariBelgeHareketAktarma");
                DataTable dth = SqlIslemleri.VerileriTabloyaDoldur(__hareketkodu);
                TirnakKacir(dth);
                string jsonStringdth = JsonConvert.SerializeObject(dth);
                jsonStringdth = jsonStringdth.ToString();
                jsonStringdth = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonStringdth.ToString() + "}";
                WriteLog(jsonStringdth, "CariBelgeHareketAktarma");

                TrendyolProduct.CariBelgeAktarimHareket.CariBelgeAktarimHareketRoot CariBelgeAktarimHareketRootClass = JsonConvert.DeserializeObject<TrendyolProduct.CariBelgeAktarimHareket.CariBelgeAktarimHareketRoot>(jsonStringdth);

                progressBar1.Maximum = CariBelgeAktarimHareketRootClass.Succes.Count();
                for (int q = 0; q < CariBelgeAktarimHareketRootClass.Succes.Count(); q++)
                {


                    __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches  where NAME='" + CariBelgeAktarimHareketRootClass.Succes[q].K1 + "' AND  Status=1");
                    if (string.IsNullOrEmpty(__subeind)) __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches where Status=1");
                    __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where NAME='" + CariBelgeAktarimHareketRootClass.Succes[q].K2 + "' AND Status=1");
                    if (string.IsNullOrEmpty(__kasaind)) __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where Status=1");

                    switch (CariBelgeAktarimHareketRootClass.Succes[q].PARABIRIMI)
                    {
                        case "TL":
                            __parabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='TRY'");


                            break;
                        case "$":
                            __parabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='USD'");
                            break;

                        case "€":
                            __parabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='EUR'");
                            break;
                        default:
                            __parabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='TRY'");
                            break;
                    }



                    switch (CariBelgeAktarimHareketRootClass.Succes[q].BPARABIRIMI)
                    {
                        case "TL":
                            __bparabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='TRY'");


                            break;
                        case "$":
                            __bparabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='USD'");
                            break;

                        case "€":
                            __bparabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='EUR'");
                            break;
                        default:
                            __bparabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='TRY'");
                            break;
                    }



                    progressBar1.Value = q;
                    strStartDate = Convert.ToDateTime(CariBelgeAktarimHareketRootClass.Succes[q].TARIH).ToString("yyyy-MM-dd HH:mm:ss");
                    belgegönder(CariBelgeAktarimHareketRootClass.Succes[q].IZAHAT);
                    _caribelgeind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Customers] WHERE  [CustomerNumber]='" + CariBelgeAktarimHareketRootClass.Succes[q].FIRMAKODU + "'");
                    _belgekontrol = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM " + comboBox1.Text + "..Payments WHERE Status=1 and  DocumentTypeId='" + __forzabelgetipi + "'  and PayNumber='" + CariBelgeAktarimHareketRootClass.Succes[q].EVRAKNO + "' AND  CONVERT(nvarchar(10),date,102)='" + Convert.ToDateTime(strStartDate).ToString("yyyy.MM.dd") + "' and CurrencyUnitId='" + __bparabirimi + "'");
                    WriteLog("SELECT COUNT(*) FROM " + comboBox1.Text + "..Payments WHERE Status=1 and  DocumentTypeId='" + __forzabelgetipi + "'  and PayNumber='" + CariBelgeAktarimHareketRootClass.Succes[q].EVRAKNO + "' AND  CONVERT(nvarchar(10),date,102)='" + Convert.ToDateTime(strStartDate).ToString("yyyy.MM.dd") + "' and CurrencyUnitId='" + __bparabirimi + "'", "CariBelgeHareketAktarma");
                    WriteLog(_belgekontrol, "CariBelgeHareketAktarma");

                    if (_belgekontrol != "0")
                    {
                        _belgekontrol = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM " + comboBox1.Text + "..Payments WHERE Status=1 and  DocumentTypeId='" + __forzabelgetipi + "'  and PayNumber='" + CariBelgeAktarimHareketRootClass.Succes[q].EVRAKNO + "' AND  CONVERT(nvarchar(10),date,102)='" + Convert.ToDateTime(strStartDate).ToString("yyyy.MM.dd") + "' and CurrencyUnitId='" + __bparabirimi + "'");
                        SqlIslemleri.InsertUpdateDeleteYap(" update [" + comboBox1.Text + "]..Payments set CurrencyUnitRate='" + CariBelgeAktarimHareketRootClass.Succes[q].BKUR.ToString().Replace(",", ".") + "',CurrencyUnitAmount   ='" + CariBelgeAktarimHareketRootClass.Succes[q].DTUTAR.ToString().Replace(",", ".") + "',GrandTotal='" + CariBelgeAktarimHareketRootClass.Succes[q].TUTAR.ToString().Replace(",", ".") + "',CurrencyUnitId='" + __bparabirimi + "' where Id='" + _belgekontrol + "'");
                        continue;
                    }


                    __newid = SqlIslemleri.TekVeriOku("select NEWID()");
                    _caribelgeind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Customers] WHERE  [CustomerNumber]='" + CariBelgeAktarimHareketRootClass.Succes[q].FIRMAKODU + "'");
                    _kod = ("INSERT INTO [" + comboBox1.Text + "]..[Payments] ([DocumentTypeId],[PayNumber],[Date],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[BusinessId],[BranchId],[GrandTotal],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IsLocked],[DocumentId],[PaymentId],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[Description1],[Description2]) SELECT '" + __forzabelgetipi + "','" + CariBelgeAktarimHareketRootClass.Succes[q].EVRAKNO + "','" + strStartDate + "','00000000-0000-0000-0000-000000000000','" + __userind + "','" + CariBelgeAktarimHareketRootClass.Succes[q].K1 + "','" + CariBelgeAktarimHareketRootClass.Succes[q].K2 + "','" + CariBelgeAktarimHareketRootClass.Succes[q].K3 + "','" + CariBelgeAktarimHareketRootClass.Succes[q].K4 + "','" + CariBelgeAktarimHareketRootClass.Succes[q].LN + "','" + __firmaind + "','" + __subeind + "','" + CariBelgeAktarimHareketRootClass.Succes[q].TUTAR.ToString().Replace(",", ".") + "','" + __bparabirimi + "','" + CariBelgeAktarimHareketRootClass.Succes[q].DTUTAR.ToString().Replace(",", ".") + "','" + CariBelgeAktarimHareketRootClass.Succes[q].BKUR.ToString().Replace(",", ".") + "',NULL,NULL,NULL," + __IsWriteToCustomer + ",'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + CariBelgeAktarimHareketRootClass.Succes[q].ALTNOT.Replace("'", "") + "',''");
                    WriteLog(_kod, "CariBelgeHareketAktarma");
                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                    __forzaindmax = SqlIslemleri.TekVeriOku("SELECT Top 1  Id FROM " + comboBox1.Text + "..Payments Order By CreatedAt desc");

                    ___hareketkodubelge = "SELECT IND,IZAHAT FROM " + firma + donem + _tabloadi + "HAREKET WHERE IZAHAT NOT IN (5) AND  EVRAKNO='" + CariBelgeAktarimHareketRootClass.Succes[q].LN + "'";
                    WriteLog("BelgeTipi SqlKodu:" + ___hareketkodubelge, "CariBelgeHareketAktarma");
                    DataTable dth1 = SqlIslemleri.VerileriTabloyaDoldur(___hareketkodubelge);
                    TirnakKacir(dth1);
                    string jsonStringdth1 = JsonConvert.SerializeObject(dth1);
                    jsonStringdth1 = jsonStringdth1.ToString();
                    jsonStringdth1 = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonStringdth1.ToString() + "}";
                    WriteLog(jsonStringdth1, "CariBelgeHareketAktarma");

                    TrendyolProduct.CariBelgeHareketBelge.CariBelgeHareketBelgeRoot CariBelgeAktarimHareketRootClassBelge = JsonConvert.DeserializeObject<TrendyolProduct.CariBelgeHareketBelge.CariBelgeHareketBelgeRoot>(jsonStringdth1);

                    for (int w = 0; w < CariBelgeAktarimHareketRootClassBelge.Succes.Count(); w++)
                    {

                        BelgeTipi = Convert.ToString(CariBelgeAktarimHareketRootClassBelge.Succes[w].IZAHAT);
                        WriteLog("BelgeTipi:" + BelgeTipi, "CariBelgeHareketAktarma");



                        switch (BelgeTipi)
                        {
                            case "1":
                                BelgeTipi1 = "1";
                                _sqlkodu = "SELECT ISNULL(CAST(HRK.ACIKLAMA AS NVARCHAR(4000)),'') AS ACIKLAMA,CAR.FIRMAADI,'' AS KESIDEEDEN,HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,'NAKIT' AS KOD,HRK.TUTAR/ISNULL(NULLIF(HRK.KUR,0),1) AS DTUTAR,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,'' AS BANKAHESAPNO,'' AS KESIDEYERI,HRK.BELGENO,'' AS TAKIPNO,HRK.STATUS,HRK.BELGELINK FROM " + firma + donem + _tabloadi + "BASLIK AS HR LEFT JOIN " + firma + donem + _tabloadi + "HAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO  WHERE  HRK.VADE IS NOT  NULL AND  HR.IPTAL=0 AND IZAHAT=1  AND HRK.IND=" + CariBelgeAktarimHareketRootClassBelge.Succes[w].IND + " ";
                                __hareketacikla = "Nakit";
                                break;
                            case "6":
                                BelgeTipi1 = "6";
                                __hareketacikla = "Virman";
                                _sqlkodu = "SELECT ISNULL(CAST(HRK.ACIKLAMA AS NVARCHAR(4000)),'') AS ACIKLAMA,CAR.FIRMAADI,'' AS KESIDEEDEN,HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,CAR1.FIRMAKODU AS KOD,HRK.TUTAR/ISNULL(NULLIF(HRK.KUR,0),1) AS DTUTAR,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,'' AS BANKAHESAPNO,'' AS KESIDEYERI,HRK.BELGENO,'' AS TAKIPNO,HRK.STATUS,HRK.BELGELINK FROM " + firma + donem + _tabloadi + "BASLIK AS HR LEFT JOIN " + firma + donem + _tabloadi + "HAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR1 ON CAR1.IND=HRK.PORTNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO  WHERE HRK.VADE IS NOT  NULL AND HR.IPTAL=0 AND IZAHAT=6  AND HRK.IND=" + CariBelgeAktarimHareketRootClassBelge.Succes[w].IND + " ";

                                break;
                            case "10":
                                BelgeTipi1 = "6";
                                __hareketacikla = "Hediye/Çeki";
                                _sqlkodu = "SELECT ISNULL(CAST(HRK.ACIKLAMA AS NVARCHAR(4000)),'') AS ACIKLAMA,CAR.FIRMAADI,'' AS KESIDEEDEN,HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,'NAKIT' AS KOD,HRK.TUTAR/ISNULL(NULLIF(HRK.KUR,0),1) AS DTUTAR,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,'' AS BANKAHESAPNO,'' AS KESIDEYERI,HRK.BELGENO,'' AS TAKIPNO,HRK.STATUS,HRK.BELGELINK FROM " + firma + donem + _tabloadi + "BASLIK AS HR LEFT JOIN " + firma + donem + _tabloadi + "HAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO  WHERE HRK.VADE IS NOT  NULL AND HR.IPTAL=0 AND IZAHAT=10  AND HRK.IND=" + CariBelgeAktarimHareketRootClassBelge.Succes[w].IND + " ";
                                break;

                            case "11":
                                BelgeTipi1 = "6";
                                __hareketacikla = "Dekont";
                                _sqlkodu = "SELECT ISNULL(CAST(HRK.ACIKLAMA AS NVARCHAR(4000)),'') AS ACIKLAMA,CAR.FIRMAADI,'' AS KESIDEEDEN,HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,'NAKIT' AS KOD,HRK.TUTAR/ISNULL(NULLIF(HRK.KUR,0),1) AS DTUTAR,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,'' AS BANKAHESAPNO,'' AS KESIDEYERI,HRK.BELGENO,'' AS TAKIPNO,HRK.STATUS,HRK.BELGELINK FROM " + firma + donem + _tabloadi + "BASLIK AS HR LEFT JOIN " + firma + donem + _tabloadi + "HAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO  WHERE HRK.VADE IS NOT  NULL AND HR.IPTAL=0 AND IZAHAT=11  AND HRK.IND=" + CariBelgeAktarimHareketRootClassBelge.Succes[w].IND + " ";
                                break;
                            case "9":
                                BelgeTipi1 = "5";
                                __hareketacikla = "Havale";
                                _sqlkodu = "SELECT ISNULL(CAST(HRK.ACIKLAMA AS NVARCHAR(4000)),'') AS ACIKLAMA,CAR.FIRMAADI,'' AS KESIDEEDEN,HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,BAN.KOD,HRK.TUTAR/ISNULL(NULLIF(HRK.KUR,0),1) AS DTUTAR,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,'' AS BANKAHESAPNO,'' AS KESIDEYERI,HRK.BELGENO,'' AS TAKIPNO,HRK.STATUS,HRK.BELGELINK FROM " + firma + donem + _tabloadi + "BASLIK AS HR LEFT JOIN " + firma + donem + _tabloadi + "HAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HRK.FIRMANO  LEFT JOIN " + firma + "TBLBANKALAR AS BAN ON BAN.IND=HR.BANKANO WHERE HRK.VADE IS NOT  NULL AND HR.IPTAL=0 AND IZAHAT=9 AND HRK.IND=" + CariBelgeAktarimHareketRootClassBelge.Succes[w].IND + " ";
                                break;
                            case "13":

                                BelgeTipi1 = "25";
                                __hareketacikla = "SahsiVisa";
                                _sqlkodu = "SELECT ISNULL(CAST(HRK.ACIKLAMA AS NVARCHAR(4000)),'') AS ACIKLAMA,CAR.FIRMAADI,'' AS KESIDEEDEN,HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,BAN.KOD,HRK.TUTAR/ISNULL(NULLIF(HRK.KUR,0),1) AS DTUTAR,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,'' AS BANKAHESAPNO,'' AS KESIDEYERI,HRK.BELGENO,'' AS TAKIPNO,HRK.STATUS,HRK.BELGELINK FROM " + firma + donem + _tabloadi + "BASLIK AS HR LEFT JOIN " + firma + donem + _tabloadi + "HAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HRK.FIRMANO  LEFT JOIN " + firma + "TBLBANKALAR AS BAN ON BAN.IND=HR.BANKANO WHERE HRK.VADE IS NOT  NULL AND HR.IPTAL=0 AND IZAHAT=13 AND HRK.IND=" + CariBelgeAktarimHareketRootClassBelge.Succes[w].IND + " ";
                                __evraktipi = "1EA79E85-F85A-41FD-BA30-334BCF9ADA18";
                                break;
                            case "2":
                                BelgeTipi1 = "2";
                                __hareketacikla = "Cek";
                                _sqlkodu = "SELECT ISNULL(CAST(HRK.ACIKLAMA AS NVARCHAR(4000)),'') AS ACIKLAMA,CAR.FIRMAADI,CEK.KESIDEEDEN,HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,BAN.KOD,HRK.TUTAR/ISNULL(NULLIF(HRK.KUR,0),1) AS DTUTAR,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,CEK.BANKAHESAPNO,CEK.KESIDEYERI,CEK.BELGENO,CEK.TAKIPNO,HRK.STATUS,HRK.BELGELINK FROM " + firma + donem + _tabloadi + "BASLIK AS HR LEFT JOIN " + firma + donem + _tabloadi + "HAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN " + firma + "TBLBANKALAR AS BAN ON BAN.IND=HRK.BANKANO LEFT JOIN " + firma + donem + "TBLCEK" + _tabloadigiris + " AS CEK ON CEK.IND=HRK.BELGELINK WHERE HRK.VADE IS NOT  NULL AND HR.IPTAL=0 AND IZAHAT=2 AND HRK.IND=" + CariBelgeAktarimHareketRootClassBelge.Succes[w].IND + "";
                                __evraktipi = "6B400CF3-D1AE-4CCC-B27D-08DA9D3F6938";
                                break;
                            case "3":
                                BelgeTipi1 = "3";
                                __hareketacikla = "Senet";
                                _sqlkodu = "SELECT ISNULL(CAST(HRK.ACIKLAMA AS NVARCHAR(4000)),'') AS ACIKLAMA,CAR.FIRMAADI,CEK.KESIDEEDEN, HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,'SENET' AS KOD,HRK.TUTAR/ISNULL(NULLIF(HRK.KUR,0),1) AS DTUTAR,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,'' AS BANKAHESAPNO,CEK.SEHIR AS  KESIDEYERI,CEK.BELGENO,CEK.TAKIPNO,HRK.STATUS,HRK.BELGELINK FROM " + firma + donem + _tabloadi + "BASLIK AS HR LEFT JOIN " + firma + donem + _tabloadi + "HAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN " + firma + "TBLBANKALAR AS BAN ON BAN.IND=HRK.BANKANO LEFT JOIN " + firma + donem + "TBLSENET" + _tabloadigiris + " AS CEK ON CEK.IND=HRK.BELGELINK WHERE HRK.VADE IS NOT  NULL AND HR.IPTAL=0 AND IZAHAT=3 AND HRK.IND=" + CariBelgeAktarimHareketRootClassBelge.Succes[w].IND + "";
                                __evraktipi = "6B400CF3-D1AE-4CCC-B27D-08DA9D3F6938";
                                break;
                            case "4":
                                BelgeTipi1 = "4";
                                __hareketacikla = "Visa";
                                _sqlkodu = "SELECT ISNULL(CAST(HRK.ACIKLAMA AS NVARCHAR(4000)),'') AS ACIKLAMA,CAR.FIRMAADI,'' AS KESIDEEDEN,HR.IND,HR.TARIH,HRK.VADE,CAR.FIRMAKODU,BAN.KOD,HRK.TUTAR/ISNULL(NULLIF(HRK.KUR,0),1) AS DTUTAR,HRK.TUTAR,ISNULL(NULLIF(HR.KUR,0),HRK.KUR) AS KUR,ISNULL(NULLIF(HR.PARABIRIMI,''),HRK.PARABIRIMI) AS PARABIRIMI,'' AS BANKAHESAPNO,'' AS KESIDEYERI,CEK.BELGENO,'' AS TAKIPNO,HRK.STATUS,HRK.BELGELINK  FROM " + firma + donem + _tabloadi + "BASLIK AS HR LEFT JOIN " + firma + donem + _tabloadi + "HAREKET AS HRK ON HR.IND=hRK.EVRAKNO LEFT JOIN " + firma + "TBLCARI AS CAR ON CAR.IND=HR.FIRMANO LEFT JOIN " + firma + "TBLBANKALAR AS BAN ON BAN.IND=HRK.BANKANO LEFT JOIN " + firma + donem + "TBLVISA" + _tabloadigiris + " AS CEK ON CEK.IND=HRK.BELGELINK WHERE HRK.VADE IS NOT  NULL AND HR.IPTAL=0 AND IZAHAT=4 AND HRK.IND=" + CariBelgeAktarimHareketRootClassBelge.Succes[w].IND + "";
                                __evraktipi = "1EA79E85-F85A-41FD-BA30-334BCF9ADA18";
                                break;
                            default:
                                _sqlkodu = "";
                                __hareketacikla = "";
                                BelgeTipi1 = "";
                                __evraktipi = "00000000-0000-0000-0000-000000000000";

                                break;
                        }

                        WriteLog(_sqlkodu, "CariBelgeHareketAktarma");
                        DataTable dtv = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                        TirnakKacir(dtv);
                        string jsonStringdtv = JsonConvert.SerializeObject(dtv);
                        jsonStringdtv = jsonStringdtv.ToString();
                        jsonStringdtv = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonStringdtv.ToString() + "}";
                        TrendyolProduct.CariBelgeDevir.CariBelgeDevirRoot CariDevirRootClass = JsonConvert.DeserializeObject<TrendyolProduct.CariBelgeDevir.CariBelgeDevirRoot>(jsonStringdtv);
                        WriteLog(jsonStringdtv, "CariBelgeHareketAktarma");

                        for (int i = 0; i < CariDevirRootClass.Succes.Count(); i++)
                        {


                            switch (CariDevirRootClass.Succes[i].PARABIRIMI)
                            {
                                case "TL":
                                    __parabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='TRY'");


                                    break;
                                case "$":
                                    __parabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='USD'");
                                    break;

                                case "€":
                                    __parabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='EUR'");
                                    break;
                                default:
                                    __parabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='TRY'");
                                    break;
                            }

                            __newid = SqlIslemleri.TekVeriOku("select NEWID()");
                            __newid = SqlIslemleri.TekVeriOku("IF EXISTS (SELECT 1 FROM " + comboBox1.Text + "..PaymentDetails  WHERE  PaymentType='" + BelgeTipi1 + "' and   PaymentTypeDescription = '" + CariDevirRootClass.Succes[i].BELGELINK + "') BEGIN     SELECT TOP 1 TrackKey      FROM " + comboBox1.Text + "..PaymentDetails WHERE PaymentType='" + BelgeTipi1 + "' and PaymentTypeDescription = '" + CariDevirRootClass.Succes[i].BELGELINK + "' END ELSE BEGIN     SELECT NEWID() AS TrackKey  END ");

                            switch (BelgeTipi)
                            {

                                case "2":
                                case "4":
                                case "9":
                                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[BankAccounts] WHERE  [BankAccountName]='" + CariDevirRootClass.Succes[i].KOD + "' AND ISNULL(CustomerId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000'");
                                    _bankabelgeind = _ks;
                                    break
                                        ;
                                case "3":
                                case "1":
                                case "6":
                                case "10":
                                case "11":
                                    _bankabelgeind = "00000000-0000-0000-0000-000000000000";
                                    _ks = "1";
                                    break;
                                default:
                                    _bankabelgeind = "00000000-0000-0000-0000-000000000000";
                                    _ks = "0";
                                    break;
                            }

                            switch (BelgeTipi)
                            {
                                case "13":
                                case "4":
                                case "9":
                                case "2":
                                    _bankabelgeind = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..[BankAccounts] WHERE Status=1 AND [BankAccountName]='" + CariDevirRootClass.Succes[i].KOD + "' ORDER BY CASE WHEN ISNULL(CustomerId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000' THEN 0 ELSE 1 END, CreatedAt");
                                    break;
                                case "1":
                                case "6":
                                case "11":
                                case "10":
                                case "3":
                                    _bankabelgeind = "00000000-0000-0000-0000-000000000000";
                                    break;
                            }

                            switch (BelgeTipi)
                            {
                                case "1":
                                case "13":
                                case "9":
                                case "2":
                                case "3":
                                case "4":
                                case "11":
                                case "10":
                                case "6":
                                    _caribelgeind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Customers] WHERE  [CustomerNumber]='" + CariDevirRootClass.Succes[i].FIRMAKODU + "'");

                                    switch (_caribelgeind)
                                    {
                                        case "":

                                            WriteLog(CariBelgeAktarimHareketRootClass.Succes[i].EVRAKNO, "CariAktarilmayanBelgeler");
                                            WriteLog(CariBelgeAktarimHareketRootClass.Succes[i].IZAHAT, "CariAktarilmayanBelgeler");
                                            WriteLog(BelgeTipi, "CariAktarilmayanBelgeler");
                                            WriteLog("Cari Kaydi Yok:" + CariDevirRootClass.Succes[i].FIRMAKODU, "CariAktarilmayanBelgeler");
                                            break;
                                        default:

                                            __forzaindmax = SqlIslemleri.TekVeriOku("SELECT Top 1  Id FROM " + comboBox1.Text + "..Payments Order By CreatedAt desc");
                                            vade = Convert.ToDateTime(CariDevirRootClass.Succes[i].VADE).ToString("yyyy-MM-dd");
                                            _kod = ("INSERT INTO [" + comboBox1.Text + "]..[PaymentDetails]  ([PaymentId],[Description1],[Description2],[Amount],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[ProjectId],[CashierId],[CustomerId],[CustomerName],[PaymentType],[TrackKey],[MaturityDate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],BankAccountId,BankCardContractDetailId,CheckPromissoryNoteNumber,CheckPromissoryNoteLocation,CheckPromissoryNoteTrackNumber,PaymentTypeDescription) SELECT '" + __forzaindmax + "','" + CariDevirRootClass.Succes[i].ACIKLAMA.ToString().Replace("'", "") + "','" + __hareketacikla + "',ABS('" + CariDevirRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "'),'" + __parabirimi + "',ABS('" + CariDevirRootClass.Succes[i].DTUTAR.ToString().Replace(",", ".") + "'),'00000000-0000-0000-0000-000000000000',ABS('" + CariDevirRootClass.Succes[i].DTUTAR.ToString().Replace(",", ".") + "'),'" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','00000000-0000-0000-0000-000000000000','" + __kasaind + "','" + _caribelgeind + "','" + CariDevirRootClass.Succes[i].FIRMAKODU + "'," + BelgeTipi1 + ",'" + __newid + "','" + vade + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + _bankabelgeind + "','00000000-0000-0000-0000-000000000000','" + CariDevirRootClass.Succes[i].BELGENO + "','" + CariDevirRootClass.Succes[i].KESIDEYERI + "','" + CariDevirRootClass.Succes[i].TAKIPNO + "','" + CariDevirRootClass.Succes[i].BELGELINK + "'");
                                            WriteLog(_kod, "CariBelgeHareketAktarma");
                                            SqlIslemleri.InsertUpdateDeleteYap(_kod);

                                            switch (CariDevirRootClass.Succes[i].STATUS)
                                            {
                                                case 1:
                                                case 8:
                                                case 27:
                                                    __forzabelgetipih = "6B400CF3-D1AE-4CCC-B27D-08DA9D3F6938";
                                                    break;
                                                case 2:
                                                case 3:
                                                case 9:
                                                case 10:
                                                    __forzabelgetipih = "3E19F52B-5230-45DE-88FB-5C4DCC993822";
                                                    break;
                                                case 4:

                                                case 5:
                                                case 6:
                                                case 7:
                                                case 11:
                                                case 12:
                                                case 21:
                                                case 22:
                                                    __forzabelgetipih = "D96942EE-6652-4609-838E-70040ED09653";
                                                    break;
                                                case 15:
                                                case 16:
                                                case 19:
                                                case 20:
                                                    __forzabelgetipih = "3AC0342E-FEA5-4972-9302-52334D607754";
                                                    break;
                                                case 17:
                                                case 18:
                                                    __forzabelgetipih = "D96942EE-6652-4609-838E-70040ED09653";
                                                    break;
                                                case 23:
                                                case 24:
                                                case 13:
                                                    __forzabelgetipih = "F015F527-6329-4DD5-9BD7-0EE90DABFB3C";
                                                    break;
                                                case 34:
                                                    __forzabelgetipih = "0F9AD808-1FEC-4BB1-9FB6-389AAF154D57";
                                                    break;
                                                case 35:


                                                    switch (CariBelgeAktarimHareketRootClass.Succes[q].IZAHAT)
                                                    {
                                                        case "14":
                                                            __forzabelgetipih = "0F9AD808-1FEC-4BB1-9FB6-389AAF154D57";
                                                            break;
                                                        default:
                                                            __forzabelgetipih = "F325C4B5-64DB-4A05-860E-B7597201FFEB";
                                                            break;
                                                    }


                                                    break;
                                                case 42:
                                                case 43:
                                                    __forzabelgetipih = "Karşılıksız";
                                                    break;
                                                default:
                                                    __forzabelgetipih = "00000000-0000-0000-0000-000000000000";
                                                    break;

                                            }



                                            switch (BelgeTipi)
                                            {
                                                case "2":
                                                case "3":
                                                case "4":
                                                    _kod = "INSERT INTO  [" + comboBox1.Text + "]..Transactions ([PaymentDetailId] ,[Date] ,[TransactionStateId] ,[BankAccountId] ,[CashierId] ,[TrackKey] ,[CreatedUserId] ,[CreatedAt] ,[UpdatedUserId] ,[UpdatedAt] ,[Status])   select Id,GETDATE(),'" + __forzabelgetipih + "',BankAccountId,CashierId,TrackKey, CreatedUserId,GETDATE(),UpdatedUserId,GETDATE(),Status from [" + comboBox1.Text + "]..PaymentDetails where Id=(select Top 1 Id from [" + comboBox1.Text + "]..PaymentDetails order by CreatedAt desc)";
                                                    WriteLog(_kod, "CariBelgeHareketAktarma");
                                                    SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                                    break;

                                                default:
                                                    break;
                                            }





                                            break;
                                    }
                                    break;
                                case "69":


                                    break;
                                default:
                                    break;
                            }
                            switch (BelgeTipi)
                            {
                                case "2":

                                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[BankAccounts] WHERE CustomerId='" + _caribelgeind + "' AND  [BankAccountName]='" + CariDevirRootClass.Succes[i].KOD + "'");
                                    switch (_ks)
                                    {
                                        case "0":
                                            _kod = ("INSERT INTO [" + comboBox1.Text + "].[dbo].[BankAccounts] ([CustomerId],[BusinessId],[CurrencyUnitId],[BankBranchId],[Iban],[AccountNumber],[BankAccountName],[OpenDate],[TotalBalance],[TotalCreditBalance],[TotalCreditCardBalance],[BlockBalanceLimit],[BlockCreditLimit],[IntegratorId],[BankAccountTypeId],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) select '" + _caribelgeind + "','" + __firmaind + "','" + __parabirimi + "','7FD3029A-AE0D-43A7-8791-005BA24FCB4B','' AS IBAN,'' AS HESAPNO,'" + CariDevirRootClass.Succes[i].KOD + "' AS KOD,'0001-01-01 00:00:00.0000000',0,0, 0,0,0,'00000000-0000-0000-0000-000000000000','6B000522-1EC7-4AAF-B030-08DA9CA021CD','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1 ");
                                            WriteLog(_kod, "BankalarLog");
                                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                            break;
                                        default:
                                            break;
                                    }

                                    break;
                                default:
                                    break;
                            }

                        }
                    }

                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + firma + donem + "TBLCARIHAREKETLERI SET FORZA=1 WHERE IZAHAT='" + CariBelgeAktarimHareketRootClass.Succes[q].IZAHAT + "' AND LN='" + CariBelgeAktarimHareketRootClass.Succes[q].LN + "'");

                }
                // IZAHAT IN (25,90,126,127,136,147) ek cari hareketlerini CarGir/CarÇık (126: Şahsi Visa -> PaymentType=25 + BankAccountId) olarak aktar
                try
                {
                    string _sql136 = "SELECT H.IND, H.IZAHAT, H.LN, H.TARIH, H.EVRAKNO, C.FIRMAKODU, ISNULL(H.BORC,0) AS BORC, ISNULL(H.ALACAK,0) AS ALACAK, ISNULL(NULLIF(H.PARABIRIMI,''),'TL') AS PARABIRIMI, ISNULL(NULLIF(H.KUR,0),1) AS KUR, " +
                                     "(SELECT TOP 1 B.KOD FROM " + comboBox2.Text + ".." + firma + donem + "TBLBANKAHAREKETLERI BH INNER JOIN " + comboBox2.Text + ".." + firma + "TBLBANKALAR B ON B.IND=BH.BANKANO WHERE BH.IZAHAT=H.IZAHAT AND BH.LN=H.LN) AS BANKAHESAPNO " +
                                     "FROM " + comboBox2.Text + ".." + firma + donem + "TBLCARIHAREKETLERI H " +
                                     "INNER JOIN " + comboBox2.Text + ".." + firma + "TBLCARI C ON C.IND=H.FIRMANO " +
                                     "WHERE H.IZAHAT IN (25,126,127) AND H.TARIH>='" + Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd") + "' AND ISNULL(H.FORZA,0)=0 AND (ISNULL(H.BORC,0)+ISNULL(H.ALACAK,0))>0.005";
                    DataTable _dt136 = SqlIslemleri.VerileriTabloyaDoldur(_sql136);
                    if (_dt136 != null && _dt136.Rows.Count > 0)
                    {
                        string _defBranch136 = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..Branches WHERE Status=1");
                        string _defCash136 = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..Cashiers WHERE Status=1");
                        string _docTypeAlacak = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..DocumentTypes WHERE JoinType=4 AND IsInput=1 AND ShortName='CarGir'");
                        string _docTypeBorc = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..DocumentTypes WHERE JoinType=4 AND IsInput=0 AND ShortName LIKE 'Car%' AND LEN(ShortName)=6");
                        foreach (DataRow r136 in _dt136.Rows)
                        {
                            string _fk136 = Convert.ToString(r136["FIRMAKODU"]).Replace("'", "").Trim();
                            string _custId136 = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..Customers WHERE CustomerNumber='" + _fk136 + "'");
                            if (string.IsNullOrEmpty(_custId136)) continue;
                            decimal _borc136 = Convert.ToDecimal(r136["BORC"]);
                            decimal _alacak136 = Convert.ToDecimal(r136["ALACAK"]);
                            decimal _net136 = _borc136 - _alacak136; if (Convert.ToString(r136["IZAHAT"]).Trim() == "25") _net136 = -_alacak136; // Pesin satis: fatura belge olarak geliyor, burada sadece kasa tahsilati
                            if (Math.Abs(_net136) < 0.005m) continue;
                            decimal _tutar136 = Math.Abs(_net136);
                            decimal _kur136 = Convert.ToDecimal(r136["KUR"]);
                            if (_kur136 <= 0) _kur136 = 1;
                            string _dtId136 = _net136 < 0 ? _docTypeAlacak : _docTypeBorc;
                            if (string.IsNullOrEmpty(_dtId136)) continue;
                            string _evrak136 = Convert.ToString(r136["EVRAKNO"]).Replace("'", "").Trim();
                            string _tarih136 = Convert.ToDateTime(r136["TARIH"]).ToString("yyyy-MM-dd HH:mm:ss");
                            string _pbStr136 = Convert.ToString(r136["PARABIRIMI"]).Trim();
                            string _pbName136 = _pbStr136 == "$" ? "USD" : (_pbStr136 == "€" ? "EUR" : "TRY");
                            string _pbId136 = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..CurrencyUnits WHERE Name='" + _pbName136 + "'");
                            string _var136 = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM " + comboBox1.Text + "..Payments P INNER JOIN " + comboBox1.Text + "..PaymentDetails PD ON PD.PaymentId=P.Id WHERE P.Status=1 AND PD.Status=1 AND P.SpecialCode5='IZ136_" + r136["IND"] + "'");
                            if (_var136 != "0") continue;
                            string _tStr = _tutar136.ToString(System.Globalization.CultureInfo.InvariantCulture);
                            string _kStr = _kur136.ToString(System.Globalization.CultureInfo.InvariantCulture);
                            string _dtStr = (_tutar136 / _kur136).ToString(System.Globalization.CultureInfo.InvariantCulture);
                            string _izCode = Convert.ToString(r136["IZAHAT"]).Trim();
                            string _izStr = _izCode == "126" ? "Şahsi Visa (126)" : (_izCode == "127" ? "Şahsi Visa İade (127)" : ("IZAHAT " + _izCode));
                            string _payType136 = (_izCode == "126" || _izCode == "127") ? "25" : "1";
                            string _bankAccId136 = "00000000-0000-0000-0000-000000000000";
                            string _cashierId136 = _defCash136; if (_izCode == "25") { string _kAd = SqlIslemleri.TekVeriOku("SELECT TOP 1 KASAADI FROM " + comboBox2.Text + ".." + firma + donem + "TBLKASA WHERE BELGEIZAHAT=25 AND BELGELINK=" + Convert.ToString(r136["LN"])); if (!string.IsNullOrEmpty(_kAd)) { string _kId = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..Cashiers WHERE Status=1 AND Name='" + _kAd.Replace("'", "").Trim() + "'"); if (!string.IsNullOrEmpty(_kId)) _cashierId136 = _kId; } }
                            if (_izCode == "126" || _izCode == "127")
                            {
                                string _bhNo = Convert.ToString(r136["BANKAHESAPNO"]).Replace("'", "").Trim();
                                if (!string.IsNullOrEmpty(_bhNo))
                                {
                                    string _bId = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..BankAccounts WHERE Status=1 AND (BankAccountName='" + _bhNo + "' OR AccountNumber='" + _bhNo + "')");
                                    if (!string.IsNullOrEmpty(_bId)) { _bankAccId136 = _bId; _cashierId136 = "00000000-0000-0000-0000-000000000000"; SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + comboBox1.Text + "..BankAccounts SET IsCredit=1 WHERE Id='" + _bId + "' AND ISNULL(IsCredit,0)=0"); }
                                }
                            }
                            SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO [" + comboBox1.Text + "]..[Payments] ([DocumentTypeId],[PayNumber],[Date],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[BusinessId],[BranchId],[GrandTotal],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IsLocked],[DocumentId],[PaymentId],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[Description1],[Description2]) SELECT '" + _dtId136 + "','" + _evrak136 + "','" + _tarih136 + "','00000000-0000-0000-0000-000000000000','" + __userind + "','','','','','IZ136_" + r136["IND"] + "','" + __firmaind + "','" + _defBranch136 + "'," + _tStr + ",'" + _pbId136 + "'," + _dtStr + "," + _kStr + ",NULL,NULL,NULL,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + _izStr + "',''");
                            string _payId136 = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..Payments WHERE SpecialCode5='IZ136_" + r136["IND"] + "' ORDER BY CreatedAt DESC");
                            if (!string.IsNullOrEmpty(_payId136))
                            {
                                SqlIslemleri.InsertUpdateDeleteYap("INSERT INTO [" + comboBox1.Text + "]..[PaymentDetails] ([PaymentId],[Description1],[Description2],[Amount],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[ProjectId],[CashierId],[CustomerId],[CustomerName],[PaymentType],[TrackKey],[MaturityDate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[BankAccountId],[BankCardContractDetailId]) SELECT '" + _payId136 + "','" + _izStr + "','Cari Ek Hareket'," + _tStr + ",'" + _pbId136 + "'," + _dtStr + ",'00000000-0000-0000-0000-000000000000'," + _dtStr + "," + _kStr + "," + _kStr + ",'00000000-0000-0000-0000-000000000000','" + _cashierId136 + "','" + _custId136 + "','" + _fk136 + "'," + _payType136 + ",'00000000-0000-0000-0000-000000000000','" + _tarih136 + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + _bankAccId136 + "','00000000-0000-0000-0000-000000000000'");
                                SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + comboBox2.Text + ".." + firma + donem + "TBLCARIHAREKETLERI SET FORZA=1 WHERE IND=" + r136["IND"]);
                            }
                        }
                    }
                }
                catch (Exception ex136) { WriteLog("IZ136 Hata: " + ex136.Message, "CariBelgeHareketAktarma"); }

                WriteLog(_kod, "CariBelgeHareketAktarma");

            }
            catch (Exception ex)
            {
                HataKaydet(ex);
                WriteLog(ex.ToString(), "ServisHataLog");
                WriteLog(ex.ToString(), "CariBelgeHareketAktarma");

            }



        }
        void BankaBakiye(string firma, string donem)
        {

            try
            {
                String strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");
                string _sqlkodu = "SELECT KOD AS KOD,SUM(BORC-ALACAK) AS BAKIYE,HR.PARABIRIMI,ADI AS FIRMAADI,ABS(SUM(BORC-ALACAK)) AS GBAKIYE,ABS(SUM(BORC/ISNULL(NULLIF(KUR,0),1))-sum(ALACAK/ISNULL(NULLIF(KUR,0),1))) AS KBAKIYE,KUR  FROM " + comboBox2.Text + ".." + firma + donem + "TBLBANKAHAREKETLERI AS HR LEFT JOIN " + comboBox2.Text + ".." + firma + "TBLBANKALAR AS CAR ON CAR.IND=HR.BANKANO WHERE TARIH<'" + strStartDate + "' GROUP BY KOD,HR.PARABIRIMI,ADI,KUR";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.CaridevirClass.CariDevirRoot CariDevirRootClass = JsonConvert.DeserializeObject<TrendyolProduct.CaridevirClass.CariDevirRoot>(jsonString);
                WriteLog(jsonString, "BankaDevirLog");
                progressBar1.Maximum = CariDevirRootClass.Succes.Count();
                for (int i = 0; i < CariDevirRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;

                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[BankAccounts] WHERE  [BankAccountName]='" + CariDevirRootClass.Succes[i].KOD + "' AND ISNULL(CustomerId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000'");
                    switch (_ks)
                    {
                        case "0":

                            WriteLog("Banka Kodu Foraza Yok:" + CariDevirRootClass.Succes[i].KOD + "", "BankaDevirLog");

                            break;
                        default:

                            _ks = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..[BankAccounts] WHERE Status=1 AND [BankAccountName]='" + CariDevirRootClass.Succes[i].KOD + "' ORDER BY CASE WHEN ISNULL(CustomerId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000' THEN 0 ELSE 1 END, CreatedAt");
                            string _bdVar = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM [" + comboBox1.Text + "]..[PaymentDetails] PD INNER JOIN [" + comboBox1.Text + "]..[Payments] P ON P.Id=PD.PaymentId WHERE P.Status=1 AND PD.Status=1 AND P.SpecialCode1='Devir' AND PD.BankAccountId='" + _ks + "' AND CONVERT(nvarchar(10),P.Date,120)='" + strStartDate + "'");
                            if (_bdVar != "0" && _bdVar != "" && _bdVar != "Hata") break;
                            if (CariDevirRootClass.Succes[i].BAKIYE > 0)
                            {
                                _kod = ("INSERT INTO [" + comboBox1.Text + "]..[Payments] ([DocumentTypeId],[PayNumber],[Date],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[BusinessId],[BranchId],[GrandTotal],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IsLocked],[DocumentId],[PaymentId],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + __caridevirgiris + "','GID" + i + "','" + strStartDate + "','00000000-0000-0000-0000-000000000000','" + __userind + "','Devir','','','','','" + __firmaind + "','" + __subeind + "','" + CariDevirRootClass.Succes[i].GBAKIYE.ToString().Replace(",", ".") + "','" + __parabirimi + "','" + CariDevirRootClass.Succes[i].KBAKIYE.ToString().Replace(",", ".") + "','" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "',NULL,NULL,NULL,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1");
                                WriteLog(_kod, "BankaDevirLog");
                                SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                __forzaindmax = SqlIslemleri.TekVeriOku("SELECT Top 1  Id FROM " + comboBox1.Text + "..Payments Order By CreatedAt desc");
                                _kod = ("INSERT INTO [" + comboBox1.Text + "]..[PaymentDetails]  ([PaymentId],[Description1],[Description2],[Amount],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[ProjectId],[CashierId],[CustomerId],[CustomerName],[PaymentType],[TrackKey],[MaturityDate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],BankAccountId,BankCardContractDetailId) SELECT '" + __forzaindmax + "','BankaDevir','',ABS('" + CariDevirRootClass.Succes[i].GBAKIYE.ToString().Replace(",", ".") + "'),'" + __parabirimi + "',ABS('" + CariDevirRootClass.Succes[i].GBAKIYE.ToString().Replace(",", ".") + "'),'00000000-0000-0000-0000-000000000000',ABS('" + CariDevirRootClass.Succes[i].KBAKIYE.ToString().Replace(",", ".") + "'),'" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','00000000-0000-0000-0000-000000000000','" + __kasaind + "','00000000-0000-0000-0000-000000000000','" + CariDevirRootClass.Succes[i].KOD + "',6,'00000000-0000-0000-0000-000000000000','" + strStartDate + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + _ks + "','00000000-0000-0000-0000-000000000000'");
                                WriteLog(_kod, "BankaDevirLog");
                                SqlIslemleri.InsertUpdateDeleteYap(_kod);

                            }
                            if (CariDevirRootClass.Succes[i].BAKIYE < 0)
                            {
                                _kod = ("INSERT INTO [" + comboBox1.Text + "]..[Payments] ([DocumentTypeId],[PayNumber],[Date],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[BusinessId],[BranchId],[GrandTotal],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IsLocked],[DocumentId],[PaymentId],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + __caridevircikis + "','GEL" + i + "','" + strStartDate + "','00000000-0000-0000-0000-000000000000','" + __userind + "','Devir','','','','','" + __firmaind + "','" + __subeind + "',ABS('" + CariDevirRootClass.Succes[i].GBAKIYE.ToString().Replace(",", ".") + "'),'" + __parabirimi + "',ABS('" + CariDevirRootClass.Succes[i].KBAKIYE.ToString().Replace(",", ".") + "'),'" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "',NULL,NULL,NULL,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1");
                                WriteLog(_kod, "BankaDevirLog");
                                SqlIslemleri.InsertUpdateDeleteYap(_kod);
                                __forzaindmax = SqlIslemleri.TekVeriOku("SELECT MAX(Id) FROM " + comboBox1.Text + "..Payments");
                                _kod = ("INSERT INTO [" + comboBox1.Text + "]..[PaymentDetails]  ([PaymentId],[Description1],[Description2],[Amount],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[ProjectId],[CashierId],[CustomerId],[CustomerName],[PaymentType],[TrackKey],[MaturityDate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],BankAccountId,BankCardContractDetailId) SELECT '" + __forzaindmax + "','BankaDevir','',ABS('" + CariDevirRootClass.Succes[i].GBAKIYE.ToString().Replace(",", ".") + "'),'" + __parabirimi + "',ABS('" + CariDevirRootClass.Succes[i].GBAKIYE.ToString().Replace(",", ".") + "'),'00000000-0000-0000-0000-000000000000',ABS('" + CariDevirRootClass.Succes[i].KBAKIYE.ToString().Replace(",", ".") + "'),'" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','00000000-0000-0000-0000-000000000000','" + __kasaind + "','00000000-0000-0000-0000-000000000000','" + CariDevirRootClass.Succes[i].KOD + "',6,'00000000-0000-0000-0000-000000000000','" + strStartDate + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + _ks + "','00000000-0000-0000-0000-000000000000'");
                                WriteLog(_kod, "BankaDevirLog");
                                SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            }
                            WriteLog(_kod, "BankaDevirLog");

                            break;
                    }

                }
                SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + firma + donem + "TBLBANKAGENELHAREKET SET FORZA=1 WHERE ISNULL(FORZA,0)=0 AND  BELGEIZAHAT IN (103,104) ");
            }
            catch (Exception ex)
            {
                HataKaydet(ex);
                WriteLog(ex.ToString(), "ServisHataLog");
                WriteLog(ex.ToString(), "BankaDevirLog");

            }



        }

        void BankaHareket(string firma, string donem)
        {

            string _belgekontrol;
            try
            {

                string __Input = "1";
                String strStartDate = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");
                string _sqlkodu = "select HR.BELGEIND,HR.IND,BAN.KOD,BAN.ADI,HR.TARIH,HR.BORC+HR.ALACAK AS TUTAR,(HR.BORC+HR.ALACAK)/ISNULL(NULLIF(HR.KUR,0),1) AS DTUTAR,HR.BELGEIZAHAT,HR.ISLEMIZAHAT,(SELECT TOP 1 EVRAKNO FROM " + firma + donem + "TBLBANKAHAREKETLERI WHERE LN=HR.BELGEIND AND IZAHAT=HR.BELGEIZAHAT) AS EVRAKNO,OZELKOD1,OZELKOD2,ACIKLAMA,HR.PARABIRIMI,ISNULL(NULLIF(HR.KUR,0),1) AS KUR,HR.BORC,HR.ALACAK,dbo.IZAHATTOSTR(HR.BELGEIZAHAT) AS BELGETIPIACIKLAMA from " + firma + donem + "TBLBANKAGENELHAREKET    AS HR LEFT JOIN  " + firma + "TBLBANKALAR AS BAN ON BAN.IND=HR.BANKANO  WHERE HR.TARIH>='" + strStartDate + "' AND BELGEIZAHAT IN (70,71,72,73,74,75,76,79,80,81,82,113,114)  and ISNULL(FORZA,0)=0  and HR.BELGEIND IS NOT NULL" +
                    " AND HR.IND = (SELECT MIN(G2.IND) FROM " + firma + donem + "TBLBANKAGENELHAREKET G2 WHERE G2.BANKANO=HR.BANKANO AND G2.BELGEIND=HR.BELGEIND AND G2.BELGEIZAHAT=HR.BELGEIZAHAT AND G2.BORC=HR.BORC AND G2.ALACAK=HR.ALACAK AND G2.TARIH=HR.TARIH)" +
                    " AND EXISTS (SELECT 1 FROM " + firma + donem + "TBLBANKAHAREKETLERI BH WHERE BH.LN=HR.BELGEIND AND BH.IZAHAT=HR.BELGEIZAHAT AND BH.BANKANO=HR.BANKANO)";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                if (dt == null || dt.Rows.Count == 0) return;
                TirnakKacir(dt);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.BankaHareketleri.BankaHareketleriRoot CariDevirRootClass = JsonConvert.DeserializeObject<TrendyolProduct.BankaHareketleri.BankaHareketleriRoot>(jsonString);
                WriteLog(jsonString, "BankaHareket");
                progressBar1.Maximum = CariDevirRootClass.Succes.Count();
                for (int i = 0; i < CariDevirRootClass.Succes.Count(); i++)
                {
                    try
                    {

                    /*    __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches  where NAME='" + CariDevirRootClass.Succes[i].OZELKOD1 + "' AND  Status=1");
                        __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where NAME='" + CariDevirRootClass.Succes[i].OZELKOD2+ "' AND Status=1");

                      */
                    progressBar1.Value = i;
                    strStartDate = Convert.ToDateTime(CariDevirRootClass.Succes[i].TARIH).ToString("yyyy-MM-dd"); string _bhPb = (CariDevirRootClass.Succes[i].PARABIRIMI ?? "").Trim(); string _bhPbName = _bhPb == "$" ? "USD" : (_bhPb == "€" ? "EUR" : "TRY"); __parabirimi = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..CurrencyUnits WHERE Name='" + _bhPbName + "'");

                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[BankAccounts] WHERE  [BankAccountName]='" + CariDevirRootClass.Succes[i].KOD + "' AND ISNULL(CustomerId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000'");
                    switch (_ks)
                    {
                        case "0":

                            WriteLog("Banka Kodu Foraza Yok:" + CariDevirRootClass.Succes[i].KOD + "", "BankaHareket");

                            break;
                        default:

                            switch (CariDevirRootClass.Succes[i].BELGEIZAHAT.ToString())
                            {

                                case "79":
                                case "76":
                                case "113":
                                    __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=6  AND ShortName LIKE 'BaGelir'");
                                    __Input = "6";
                                    break;
                                case "80":
                                case "114":
                                    __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=6  AND ShortName LIKE 'Gider'");
                                    __Input = "6";
                                    break;
                                case "81":

                                    if (CariDevirRootClass.Succes[i].ALACAK > 0)
                                    {
                                        __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=12  AND ShortName LIKE 'BankVirÇık'");
                                        __Input = "5";

                                    }


                                    if (CariDevirRootClass.Succes[i].BORC > 0)
                                    {
                                        __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=12  AND ShortName LIKE 'BankVirGir'");
                                        __Input = "5";

                                    }



                                    break;
                                case "82":

                                    if (CariDevirRootClass.Succes[i].ALACAK > 0)
                                    {
                                        __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=12  AND ShortName LIKE 'BankVirÇık'");
                                        __Input = "5";

                                    }


                                    if (CariDevirRootClass.Succes[i].BORC > 0)
                                    {
                                        __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=12  AND ShortName LIKE 'BankVirGir'");
                                        __Input = "5";

                                    }




                                    break;

                                case "70":
                                case "72":
                                case "74":
                                    __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=6  AND ShortName LIKE 'NakGir'");
                                    __Input = "6";
                                    break;

                                case "71":
                                case "73":
                                case "75":
                                    __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=6  AND ShortName LIKE 'NakÇık'");
                                    __Input = "6";
                                    break;
                                default:
                                    __Input = "6";
                                    break;
                            }


                            _belgekontrol = SqlIslemleri.TekVeriOku("SELECT COUNT(*) FROM " + comboBox1.Text + "..Payments WHERE Status=1 and  DocumentTypeId='" + __caridevirgiris + "'  and (SpecialCode5='BH_" + CariDevirRootClass.Succes[i].IND + "' OR (SpecialCode5='" + CariDevirRootClass.Succes[i].BELGEIND + "' AND CONVERT(nvarchar(10),date,102)='" + Convert.ToDateTime(strStartDate).ToString("yyyy.MM.dd") + "' AND ABS(GrandTotal-ABS(" + CariDevirRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "))<0.01))");


                            if (_belgekontrol != "0")
                            {
                                _belgekontrol = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..Payments WHERE Status=1 and  DocumentTypeId='" + __caridevirgiris + "'  and PayNumber='" + CariDevirRootClass.Succes[i].EVRAKNO + "' AND  CONVERT(nvarchar(10),date,102)='" + Convert.ToDateTime(strStartDate).ToString("yyyy.MM.dd") + "'");
                                SqlIslemleri.InsertUpdateDeleteYap(" update [" + comboBox1.Text + "]..Payments set CurrencyUnitRate='" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "',CurrencyUnitAmount   ='" + CariDevirRootClass.Succes[i].DTUTAR.ToString().Replace(",", ".") + "',GrandTotal='" + CariDevirRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "',CurrencyUnitId='" + __parabirimi + "' where Id='" + _belgekontrol + "'");
                                continue;

                            }

                            _ks = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..[BankAccounts] WHERE Status=1 AND [BankAccountName]='" + CariDevirRootClass.Succes[i].KOD + "' ORDER BY CASE WHEN ISNULL(CustomerId,'00000000-0000-0000-0000-000000000000')='00000000-0000-0000-0000-000000000000' THEN 0 ELSE 1 END, CreatedAt");
                            _kod = ("INSERT INTO [" + comboBox1.Text + "]..[Payments] ([DocumentTypeId],[PayNumber],[Date],[DocumentKindId],[UserId],[SpecialCode1],[SpecialCode2],[SpecialCode3],[SpecialCode4],[SpecialCode5],[BusinessId],[BranchId],[GrandTotal],[CurrencyUnitId],[CurrencyUnitAmount],[CurrencyUnitRate],[IsLocked],[DocumentId],[PaymentId],[IsWriteToCustomer],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status]) SELECT '" + __caridevirgiris + "','" + CariDevirRootClass.Succes[i].EVRAKNO + "','" + strStartDate + "','00000000-0000-0000-0000-000000000000','" + __userind + "','Devir','" + CariDevirRootClass.Succes[i].OZELKOD1 + "','" + CariDevirRootClass.Succes[i].OZELKOD2 + "','','BH_" + CariDevirRootClass.Succes[i].IND + "','" + __firmaind + "','" + __subeind + "','" + CariDevirRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "','" + __parabirimi + "','" + CariDevirRootClass.Succes[i].DTUTAR.ToString().Replace(",", ".") + "','" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "',NULL,NULL,NULL,1,'" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1");
                            WriteLog(_kod, "BankaHareket");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            __forzaindmax = SqlIslemleri.TekVeriOku("SELECT Top 1  Id FROM " + comboBox1.Text + "..Payments Order By CreatedAt desc");
                            _kod = ("INSERT INTO [" + comboBox1.Text + "]..[PaymentDetails]  ([PaymentId],[Description1],[Description2],[Amount],[CurrencyUnitId],[CurrencyUnitAmount],[ReportCurrencyUnitId],[ReportCurrencyUnitAmount],[CurrencyUnitRate],[ReportCurrencyUnitRate],[ProjectId],[CashierId],[CustomerId],[CustomerName],[PaymentType],[TrackKey],[MaturityDate],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],BankAccountId,BankCardContractDetailId) SELECT '" + __forzaindmax + "','" + CariDevirRootClass.Succes[i].ACIKLAMA + "','" + CariDevirRootClass.Succes[i].BELGETIPIACIKLAMA + "',ABS('" + CariDevirRootClass.Succes[i].TUTAR.ToString().Replace(",", ".") + "'),'" + __parabirimi + "',ABS('" + CariDevirRootClass.Succes[i].DTUTAR.ToString().Replace(",", ".") + "'),'00000000-0000-0000-0000-000000000000',ABS('" + CariDevirRootClass.Succes[i].DTUTAR.ToString().Replace(",", ".") + "'),'" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','" + CariDevirRootClass.Succes[i].KUR.ToString().Replace(",", ".") + "','00000000-0000-0000-0000-000000000000','" + __kasaind + "','00000000-0000-0000-0000-000000000000','" + CariDevirRootClass.Succes[i].KOD + "'," + __Input + ",'00000000-0000-0000-0000-000000000000','" + strStartDate + "','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE(),1,'" + _ks + "','00000000-0000-0000-0000-000000000000'");
                            WriteLog(_kod, "BankaHareket");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            SqlIslemleri.InsertUpdateDeleteYap("UPDATE " + firma + donem + "TBLBANKAGENELHAREKET SET FORZA=1 WHERE IND='" + CariDevirRootClass.Succes[i].IND + "' ");



                            WriteLog(_kod, "BankaHareket");

                            break;
                    }
                    }
                    catch (Exception rowEx)
                    {
                        WriteLog("Satır atlandı (IND=" + CariDevirRootClass.Succes[i].IND + "): " + rowEx.Message, "BankaHareket");
                        LogEkle("  ⚠️ [Banka Hareketi] Satır atlandı (IND=" + CariDevirRootClass.Succes[i].IND + "): " + rowEx.Message, Color.FromArgb(217, 119, 6), true);
                    }

                }
            }
            catch (Exception ex)
            {
                HataKaydet(ex);
                WriteLog(ex.ToString(), "ServisHataLog");
                WriteLog(ex.ToString(), "BankaHareket");

            }



        }
        void firmalar(string firma, string donem)
        {

            try
            {
                string _sqlkodu = "select KOD AS KOD,AD1 AS DEPOADI,ISNULL(1,1) AS STATUS from " + comboBox2.Text + "..TBLFIRMA";
                DataTable dt = SqlIslemleri.VerileriTabloyaDoldur(_sqlkodu);
                string jsonString = JsonConvert.SerializeObject(dt);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "Succes" + (char)34 + ":" + jsonString.ToString() + "}";
                TrendyolProduct.TanimClass.TanimRoot TanimRootClass = JsonConvert.DeserializeObject<TrendyolProduct.TanimClass.TanimRoot>(jsonString);
                /*WriteLog(jsonString, "firmaLog");*/
                progressBar1.Maximum = TanimRootClass.Succes.Count();
                if (rbAktarimServis != null && rbAktarimServis.Checked)
                {
                    ApiAktarimSonuc firmaSonuc = ApiAktarimciOlustur().FirmaAktar(dt);
                    ApiAdimSonucu("firmalar", "Firma", firmaSonuc);
                    return;
                }

                for (int i = 0; i < TanimRootClass.Succes.Count(); i++)
                {
                    progressBar1.Value = i;
                    _ks = SqlIslemleri.TekVeriOku("SELECT COUNT(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + TanimRootClass.Succes[i].KOD + "'");
                    switch (_ks)
                    {
                        case "0":
                            _kod = ("INSERT INTO " + comboBox1.Text + "..Businesses ([Name],[MainBusinessId],[Code],[ShortName],[TaxDepartment],[MersisNo],[RegistrationNo],[NaceNo],[Stock],[AutorName],[AutorSurname],[WebAddress],[Mail],[CountryId],[CityId],[TownId],[DistrictId],[NeighbourhoodId],[MainStreet],[Street],[ApartmentNo],[ApartmentName],[DepartmentNo],[FlatFloor],[PostCode],[Phone],[Gsm],[Fax],[IsEBill],[IsEWaybill],[EBillApk],[EWaybillApk],[EBillGb],[EWaybillGb],[ETransformationPortalUser],[ETransformationPortalPassword],[IsCompany],[Vkn],[Tckn],[EInvoiceStartDate],[EWaybillStartDate],[CostType],[TurmobToken],[CreatedUserId],[CreatedAt],[UpdatedUserId],[UpdatedAt],[Status],[CustomerSearchType],[IsDiscontsIncludedInCost],[IsExpenseIncludedInCost]) SELECT kod,NULL,KOD,KISAAD,VDAIRESI,HR.MERSISNO,NULL,null, 0,YETKILI,YETKILISOYADI,WEBSITE, MAIL,NULL,NULL,NULL,NULL,NULL,HR.CADDE,HR.SOKAK,HR.APARTMANNO,HR.APARTMANADI,HR.DAIRE,NULL,HR.POSTAKODU,NULL,NULL,NULL,HR.EFATURASTATUS,HR.EIRSALIYESTATUS,NULL,NULL,NULL,NULL,NULL,NULL,0,HR.VNO,HR.TCKIMLIKNO,HR.EFATURAGECISTARIHI,HR.EIRSALIYEGECISTARIHI,HR.MALIYETHESAPTURU,'','" + _forzakullaniciind + "',GETDATE(),'" + _forzakullaniciind + "',GETDATE() ,1,NULL,NULL,NULL FROM " + comboBox2.Text + "..TBLFIRMA AS HR WHERE KOD='" + TanimRootClass.Succes[i].KOD + "'");
                            WriteLog(_kod, "firmaLog");
                            SqlIslemleri.InsertUpdateDeleteYap(_kod);
                            break;
                        default:
                            break;
                    }

                }
            }
            catch (Exception ex)
            {
                HataKaydet(ex);
                WriteLog(ex.ToString(), "firmaLog");
                WriteLog(ex.ToString(), "ServisHataLog");

            }



        }
        void bağlan()
        {
            SqlAyarForm.UdlDosyalariniSenkronizeEt();
            string udlYolu = Path.Combine(Application.StartupPath, "ForzaVega.udl");
            if (!File.Exists(udlYolu))
                udlYolu = Path.Combine(Application.StartupPath, "ForzaSqlConnect.udl");
            if (!File.Exists(udlYolu))
                udlYolu = Path.Combine(Application.StartupPath, "Program.udl");

            if (!File.Exists(udlYolu))
            {
                using (SqlAyarForm frm = new SqlAyarForm())
                {
                    if (frm.ShowDialog(this) != DialogResult.OK)
                        return;
                }
                SqlAyarForm.UdlDosyalariniSenkronizeEt();
                udlYolu = Path.Combine(Application.StartupPath, "ForzaVega.udl");
            }

            if (File.Exists(udlYolu))
            {
                string[] satirlar = File.ReadAllLines(udlYolu);

                for (int i = 0; i < satirlar.Length; i++)
                {
                    if (satirlar[i].Contains("Provider"))
                    {
                        baglantiCumlesi = satirlar[i].Replace("Provider=SQLOLEDB.1;", "");
                    }
                }
            }
        }
        private void button4_Click(object sender, EventArgs e)
        {
            __cekdurum = "0";
            string[] words;
            DataTable dt1;
            int test = -1;

            try
            {
                string vegaDbAdi = (this.comboBox2.Text ?? "").Trim();
                if (string.IsNullOrEmpty(vegaDbAdi))
                {
                    MessageBox.Show("Lütfen önce Arctos / A5 (Vega) veritabanını seçiniz.", "Vega DB Seçimi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!_otomatikAktarimModu)
                {
                    string udlDb = SqlAyarForm.AktifUdlVeritabani();
                    if (!string.IsNullOrEmpty(udlDb) && !string.Equals(udlDb, vegaDbAdi, StringComparison.OrdinalIgnoreCase))
                    {
                        DialogResult dbUyari = MessageBox.Show(this,
                            string.Format("DİKKAT: Veritabanı uyuşmazlığı tespit edildi!\r\n\r\nSQL Bağlantı Ayarları (UDL):  [{0}]\r\nEkranda Seçili Arctos/A5 Db:  [{1}]\r\n\r\nFarklı veritabanları seçili olduğu için aktarımda hata veya yanlış veri oluşabilir.\r\nYine de devam etmek istiyor musunuz?", udlDb, vegaDbAdi),
                            "Veritabanı Uyuşmazlığı Uyarısı",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Warning,
                            MessageBoxDefaultButton.Button2);
                        if (dbUyari != DialogResult.Yes)
                        {
                            test = 0;
                            return;
                        }
                    }
                }

                if (!this.checkBox2.Checked)
                {
                    string secilenDonemMetni = (this.comboBox3.Text ?? "").Trim();
                    if (string.IsNullOrEmpty(secilenDonemMetni) || !secilenDonemMetni.Contains("|"))
                    {
                        MessageBox.Show("Lütfen önce Vega Firma ve Dönemi seçiniz ('Firma Seç' butonuna tıklayınız).", "Vega Dönem Seçimi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        test = 0;
                        return;
                    }
                    words = secilenDonemMetni.Split('|');
                    if (words.Length < 2 || string.IsNullOrEmpty(words[0].Trim()) || string.IsNullOrEmpty(words[1].Trim()))
                    {
                        MessageBox.Show("Geçerli bir Vega Firma ve Dönem seçiniz (Örn: FIRMA|2026).", "Vega Dönem Seçimi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        test = 0;
                        return;
                    }

                    dt1 = SqlIslemleri.VerileriTabloyaDoldur("USE [" + vegaDbAdi + "] SELECT HR.KOD+'|'+CAST(DONEM.DONEM AS nvarchar(100)) AS ACIKLAMA,DONEM.IND FROM TBLFIRMA AS HR LEFT JOIN TBLDONEM AS DONEM ON DONEM.FIND=HR.IND WHERE KOD='" + words[0].Trim() + "' AND DONEM='" + words[1].Trim() + "' ORDER BY KOD");
                    VeriBaglayici.ComboBoxDoldur(comboBox3, dt1, "ACIKLAMA", "IND");
                }
                else
                {
                    string aktifYil = this.dateTimePicker1.Value.Year.ToString();
                    dt1 = SqlIslemleri.VerileriTabloyaDoldur("USE [" + vegaDbAdi + "] SELECT HR.KOD+'|'+CAST(DONEM.DONEM AS nvarchar(100)) AS ACIKLAMA,DONEM.IND FROM TBLFIRMA AS HR LEFT JOIN TBLDONEM AS DONEM ON DONEM.FIND=HR.IND WHERE DONEM='" + aktifYil + "' ORDER BY KOD");
                    VeriBaglayici.ComboBoxDoldur(comboBox3, dt1, "ACIKLAMA", "IND");
                    this.checkBox1.Checked = true;
                    words = (this.comboBox3.Text ?? "").Split('|');
                }

                if (string.IsNullOrEmpty(comboBox3.Text) || !comboBox3.Text.Contains("|"))
                {
                    MessageBox.Show("Seçilen kriterlere uygun Vega firma/dönem bulunamadı. Lütfen 'Vega Dönem' listesinden geçerli bir dönem seçiniz.", "Forza Aktarım", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    test = 0;
                    return;
                }


                switch (comboBox5.Text)
                {
                    case "":
                        if (rbAktarimSql != null && rbAktarimSql.Checked)
                        {
                            MessageBox.Show("Lütfen Forza firmayı Seçiniz.", "Aktarım", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            test = 0;
                            return;
                        }
                        break;
                    default:
                        break;
                }

                if (checkedListBox1.CheckedItems.Count == 0)
                {
                    MessageBox.Show("Lütfen aktarılacak en az bir modül seçiniz.", "Modül Seçimi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // ==============================================================
                // ⚡ AKTARIM YÖNTEMİ VE BAŞLATMA ONAYI
                // ==============================================================
                bool servisAktarimi = (rbAktarimServis != null && rbAktarimServis.Checked);

                if (servisAktarimi)
                {
                    if (string.IsNullOrEmpty(comboBox5.Text))
                    {
                        MessageBox.Show("Lütfen hedef Forza firmayı seçiniz ('Firma Seç' butonuna tıklayınız).", "Forza Firma Seçimi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (!ForzaApiClient.Instance.IsAuthenticated)
                    {
                        label8.Text = "Forza API'ye bağlanılıyor...";
                        label8.Refresh();
                        string lUrl = txtApiUrl.Text;
                        string lUser = txtApiUser.Text;
                        string lPass = txtApiPass.Text;
                        var logRes = CalistirApiGorevi(() => ForzaApiClient.Instance.Login(lUrl, lUser, lPass));
                        if (!logRes.Success)
                        {
                            MessageBox.Show(
                                string.Format("Forza Web API'ye bağlanılamadı!\r\nHata: {0}\r\n\r\nLütfen sol menüdeki 'Forza API Test' sekmesinden bağlantı bilgilerinizi kontrol ediniz.", logRes.Message),
                                "API Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                        txtApiToken.Text = logRes.Token;
                        lblApiStatus.Text = string.Format("🟢 Bağlandı ({0} ms)", logRes.ElapsedMilliseconds);
                        lblApiStatus.BackColor = Color.FromArgb(220, 252, 231);
                        lblApiStatus.ForeColor = Color.FromArgb(22, 101, 52);
                    }
                }
                else
                {
                    if (string.IsNullOrEmpty(comboBox1.Text))
                    {
                        MessageBox.Show("Lütfen hedef Forza veritabanını seçiniz.", "Forza DB Seçimi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    string forzaSemaKontrol = SqlIslemleri.TekVeriOku("SELECT CASE WHEN OBJECT_ID('[" + comboBox1.Text.Trim() + "].[dbo].[Businesses]', 'U') IS NOT NULL THEN '1' ELSE '0' END");
                    if (forzaSemaKontrol != "1")
                    {
                        MessageBox.Show(string.Format("Seçilen '{0}' veritabanı bir Forza veritabanı değil ('Businesses' tablosu bulunamadı).\r\n\r\nLütfen geçerli bir Forza DB seçiniz veya 'Web Servis (Forza API)' yöntemine geçiniz.", comboBox1.Text), "Geçersiz Forza Veritabanı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (string.IsNullOrEmpty(comboBox5.Text))
                    {
                        MessageBox.Show("Lütfen hedef Forza firmayı seçiniz.", "Forza Firma Seçimi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }

                List<string> onayModulleri = new List<string>();
                for (int m = 0; m < checkedListBox1.Items.Count; m++)
                {
                    if (checkedListBox1.GetItemChecked(m))
                        onayModulleri.Add(checkedListBox1.Items[m].ToString());
                }

                string yontemMetni = servisAktarimi
                    ? string.Format("Web Servis (Forza API) -> {0}", ForzaApiClient.Instance.BaseUrl)
                    : string.Format("Doğrudan SQL Insert -> {0}", comboBox1.Text);

                string onayMesaji = string.Format(
                    "Aşağıdaki bilgilere göre veri aktarımı başlatılacaktır:\r\n\r\n" +
                    "• Kaynak Vega DB / Dönem : {0}  ({1})\r\n" +
                    "• Hedef Forza Firma      : {2}\r\n" +
                    "• Aktarım Yöntemi        : {3}\r\n" +
                    "• Devir Tarihi           : {4}\r\n" +
                    "• Seçilen Modüller ({5})  : {6}\r\n\r\n" +
                    "Aktarımı başlatmak istiyor musunuz?",
                    comboBox2.Text,
                    this.checkBox2.Checked ? "Tüm Firmalar" : comboBox3.Text,
                    comboBox5.Text,
                    yontemMetni,
                    dateTimePicker1.Value.ToString("dd.MM.yyyy"),
                    onayModulleri.Count,
                    string.Join(", ", onayModulleri.ToArray()));

                if (!_otomatikAktarimModu && MessageBox.Show(this, onayMesaji, "Aktarım Başlatma Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1) != DialogResult.Yes)
                {
                    LogEkle("ℹ️ Aktarım kullanıcı tarafından iptal edildi.", Color.FromArgb(100, 116, 139));
                    return;
                }

                if (test == -1)
                {
                    for (int r = 0; r < comboBox3.Items.Count; r++)
                    {
                        value = comboBox3.GetItemText(comboBox3.Items[r]);
                        comboBox3.Text = value;
                        WriteLog("FirmaAktarim Başladi:" + value, "FirmaAktarim");

                        words = this.comboBox3.Text.Split('|');
                        if (words.Length < 2) continue;
                        string vegaFirmaKodu = words[0].Trim();
                        string vegaDonemKodu = words[1].Trim();
                        if (!servisAktarimi)
                        {
                            _türkiyeid = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..Countries where Name='Türkiye'");
                            __parabirimi = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='TRY'");
                            __parabirimidolar = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='USD'");
                            __parabirimieuro = SqlIslemleri.TekVeriOku("select Id from " + comboBox1.Text + "..CurrencyUnits where Name='EUR'");
                            _forzakullaniciind = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM " + comboBox1.Text + "..Users where Status=1 and IsAdmin=1");
                            _forzakullanicipassword = SqlIslemleri.TekVeriOku("SELECT TOP 1 cast([PasswordHash] as varbinary(500)) FROM " + comboBox1.Text + "..Users where Status=1 and IsAdmin=1");
                            _forzakullaniciPasswordSalt = SqlIslemleri.TekVeriOku("SELECT TOP 1 cast([PasswordSalt] as varbinary(500)) FROM " + comboBox1.Text + "..Users where Status=1 and IsAdmin=1");
                            __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                        }
                        else
                        {
                            _forzakullaniciind = "1";
                            __firmaind = "1";
                        }
                        firma = SqlIslemleri.TekVeriOku("SELECT IND FROM " + comboBox2.Text + "..TBLFIRMA WHERE KOD='" + vegaFirmaKodu + "'");
                        Donem = SqlIslemleri.TekVeriOku("SELECT IND FROM " + comboBox2.Text + "..TBLDONEM WHERE FIND='" + firma + "' AND DONEM='" + vegaDonemKodu + "'");
                        firma = "F0" + firma;
                        switch (Donem.Length)
                        {
                            case 1:
                                Donem = "D000" + Donem;
                                break;
                            default:
                                Donem = "D00" + Donem;
                                break;
                        }


                        _hataliAdimlar.Clear();
                        _basariliAdimlar.Clear();
                        rtbLog.Clear();

                        // Her aktarım başlatıldığında tarih-saat ve firma bazlı özel log klasörü aç
                        try
                        {
                            string zamanDamgasi = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                            string firmaKlasorAdi = string.Format("{0}_{1}_{2}", vegaFirmaKodu, vegaDonemKodu, zamanDamgasi).Replace("|", "_").Trim();
                            _oturumLogKlasoru = Path.Combine(Application.StartupPath, "Loglar", firmaKlasorAdi);
                            if (!Directory.Exists(_oturumLogKlasoru))
                                Directory.CreateDirectory(_oturumLogKlasoru);

                            _oturumOzetLogDosyasi = Path.Combine(_oturumLogKlasoru, "AktarimOzetLog.txt");
                        }
                        catch { }
                        LogEkle("═════════════════════════════════════════════════════════════", Color.FromArgb(30, 41, 59));
                        LogEkle(string.Format("🚀 Aktarım Başlatıldı: Firma [{0}] - Dönem [{1}]", vegaFirmaKodu, vegaDonemKodu), Color.FromArgb(30, 64, 175), true);
                        LogEkle(string.Format("🗄️ Kaynak Veritabanı: Arctos / A5 (Vega) DB -> [{0}]", comboBox2.Text), Color.FromArgb(67, 56, 202), true);
                        LogEkle(servisAktarimi ? string.Format("🎯 Hedef: Forza Web API -> [{0}] | Firma: [{1}]", ForzaApiClient.Instance.BaseUrl, comboBox5.Text) : string.Format("🎯 Hedef Veritabanı : Forza DB -> [{0}]", comboBox1.Text), Color.FromArgb(22, 101, 52), true);
                        if (servisAktarimi)
                        {
                            LogEkle(string.Format("🌐 Aktarım Yöntemi: Forza Web Servis (API) -> [{0}]", ForzaApiClient.Instance.BaseUrl), Color.FromArgb(79, 70, 229), true);
                        }
                        else
                        {
                            LogEkle(string.Format("🗄️ Aktarım Yöntemi: Doğrudan SQL Insert -> Hedef Db: [{0}]", comboBox1.Text), Color.FromArgb(71, 85, 105), true);
                        }

                        // Ana ekrandaki tüm seçimleri ve konfigürasyonu logla
                        LogEkle(string.Format("⚙️ Parametreler -> Vega Db: [{0}] | Forza Db: [{1}] | Firma: [{2}] | Devir Tarihi: [{3}]", comboBox2.Text, comboBox1.Text, comboBox5.Text, dateTimePicker1.Value.ToString("dd.MM.yyyy")), Color.FromArgb(71, 85, 105));
                        LogEkle(string.Format("📁 Bu aktarım için özel Log Klasörü oluşturuldu: {0}", _oturumLogKlasoru), Color.FromArgb(14, 116, 144), true);

                        var seciliListesi = new List<string>();
                        var secilmeyenListesi = new List<string>();
                        for (int c = 0; c < checkedListBox1.Items.Count; c++)
                        {
                            string cAdim = checkedListBox1.Items[c].ToString();
                            if (checkedListBox1.GetItemChecked(c))
                                seciliListesi.Add(cAdim);
                            else
                                secilmeyenListesi.Add(cAdim);
                        }
                        LogEkle(string.Format("📋 SEÇİLEN MODÜLLER ({0}): {1}", seciliListesi.Count, string.Join(", ", seciliListesi)), Color.FromArgb(30, 64, 175), true);
                        if (secilmeyenListesi.Count > 0)
                        {
                            LogEkle(string.Format("⚪ SEÇİLMEYEN MODÜLLER ({0}): {1}", secilmeyenListesi.Count, string.Join(", ", secilmeyenListesi)), Color.FromArgb(100, 116, 139));
                        }

                        int seciliSayisi = checkedListBox1.CheckedItems.Count;
                        int islenenSayisi = 0;
                        progressBar1.Minimum = 0;
                        progressBar1.Maximum = seciliSayisi > 0 ? seciliSayisi : 1;
                        progressBar1.Value = 0;

                        for (int i = 0; i < checkedListBox1.Items.Count; i++)
                        {
                            if (!checkedListBox1.GetItemChecked(i))
                                continue;

                            string seciliAdim = checkedListBox1.Items[i].ToString();
                            _aktifAdim = seciliAdim;
                            islenenSayisi++;
                            int oncekiHata = _hataliAdimlar.Count;

                            LogEkle(string.Format("⏳ [{0}/{1}] '{2}' aktarımı başladı...", islenenSayisi, seciliSayisi, seciliAdim), Color.FromArgb(30, 64, 175));
                            label8.Text = seciliAdim + " Aktarılıyor...";
                            label8.ForeColor = Color.FromArgb(30, 64, 175);
                            label8.Refresh();
                            Application.DoEvents();

                            try
                            {
                                switch (seciliAdim)
                                {

                                    case "Kullancilar":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Kullanici API Aktarim Basladi.", "KullaniciLog");
                                                label8.Text = "Kullanıcılar (API) Aktarılıyor...";
                                                label8.Refresh();
                                                string kulDb = (comboBox2.Text ?? "").Trim();
                                                string kulSql = "SELECT USERNAME, ISNULL(STATUS, 1) AS STATUS FROM [" + kulDb + "]..[TBLUSERS] WITH (NOLOCK)";
                                                DataTable dtKul = SqlIslemleri.VerileriTabloyaDoldur(kulSql);
                                                ForzaApiAktarim kulAktarimci = ApiAktarimciOlustur();
                                                ApiAktarimSonuc kulSonuc = CalistirApiGorevi(() => kulAktarimci.KullaniciAktar(dtKul));
                                                ApiAdimSonucu("Kullanıcılar", "Kullancilar", kulSonuc);
                                                WriteLog("Kullanici API Aktarim Bitti.", "KullaniciLog");
                                                break;
                                            }
                                            WriteLog("Kullanici Aktarim Başladi.", "KullaniciLog");
                                            label8.Text = "Kullanicilar Aktariliyor.";
                                            Kullanciliar(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("Kullanici Aktarim Bitti.", "KullaniciLog");
                                        }
                                        break;


                                    case "firmalar":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            WriteLog("firmalar Aktarim Başladi.", "KullaniciLog");
                                            label8.Text = "firmalar Aktariliyor.";
                                            firmalar(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("firmalar Aktarim Bitti.", "KullaniciLog");
                                        }
                                        break;
                                    case "Depolar":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            WriteLog("Depolar Aktarim Başladi.", "DepolarLog");
                                            label8.Text = "Depolar Aktariliyor.";
                                            depolar(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("Depolar Aktarim Bitti.", "DepolarLog");
                                        }
                                        break;

                                    case "Subeler/Kasalar":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            WriteLog("Subeler/Kasalar Aktarim Başladi.", "SubeKasaLog");
                                            label8.Text = "Subeler/Kasalar Aktariliyor.";
                                            subekasa(firma, Donem);
                                            subekasacaribazli(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("Subeler/Kasalar Aktarim Bitti.", "SubeKasaLog");
                                        }
                                        break;


                                    case "Bankalar":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            WriteLog("Bankalar Aktarim Başladi.", "BankalarLog");
                                            label8.Text = "Bankalar Aktariliyor.";
                                            bankalar(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("Bankalar Aktarim Bitti.", "BankalarLog");
                                        }
                                        break;



                                    case "Cariler":

                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            WriteLog("Cariler Aktarim Başladi.", "CarilerLog");
                                            label8.Text = "Cariler Aktariliyor.";
                                            bağlan();
                                            Cariler(firma, Donem, "0");
                                            label8.Refresh();
                                            WriteLog("Cariler Aktarim Bitti.", "CarilerLog");
                                        }
                                        break;


                                    case "Cariler Genel":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            WriteLog("Cariler Aktarim Başladi.", "CarilerLog");
                                            label8.Text = "Cariler Aktariliyor.";
                                            if (!servisAktarimi) bağlan();
                                            Cariler(firma, Donem, servisAktarimi ? "1" : "0");
                                            label8.Refresh();
                                            WriteLog("Cariler Aktarim Bitti.", "CarilerLog");
                                        }
                                        break;

                                    case "Stoklar":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (!servisAktarimi) bağlan();
                                            WriteLog("Stoklar Aktarim Başladi.", "StoklarLog");
                                            label8.Text = "Stoklar Aktariliyor.";
                                            Stoklar(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("Stoklar Aktarim Bitti.", "StoklarLog");
                                        }
                                        break;

                                    case "Stoklar  Genel":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (!servisAktarimi) bağlan();
                                            WriteLog("Stoklar Aktarim Başladi.", "StoklarLog");
                                            label8.Text = "Stoklar Aktariliyor.";
                                            if (servisAktarimi) StoklarGenel(firma, Donem);
                                            else Stoklar(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("Stoklar Aktarim Bitti.", "StoklarLog");
                                        }
                                        break;


                                    case "Kasa Hareketleri":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Kasa Hareketleri API Aktarim Basladi.", "KasaHareketleri");
                                                string ksDb = (comboBox2.Text ?? "").Trim();
                                                string ksTarih = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");
                                                SqlIslemleri.InsertUpdateDeleteYap("USE [" + ksDb + "] IF OBJECT_ID('" + firma + Donem + "TBLKASA', 'U') IS NOT NULL AND COL_LENGTH('" + firma + Donem + "TBLKASA', 'FORZA') IS NULL ALTER TABLE [" + firma + Donem + "TBLKASA] ADD FORZA BIT");
                                                string kasaApiSql =
                                                    "SELECT K.IND, K.TARIH, ISNULL(K.GELIR, 0) AS GELIR, ISNULL(K.GIDER, 0) AS GIDER, " +
                                                    "ISNULL(K.PARABIRIMI, 'TL') AS PARABIRIMI, ISNULL(NULLIF(K.KUR, 0), 1) AS KUR, " +
                                                    "ISNULL(K.EVRAKNO, '') AS EVRAKNO, ISNULL(K.BORDRONO, '') AS BORDRONO, " +
                                                    "ISNULL(CAST(K.ACIKLAMA AS NVARCHAR(500)), '') AS ACIKLAMA, " +
                                                    "ISNULL(K.SUBEADI, '') AS SUBEADI, ISNULL(K.KASAADI, '') AS KASAADI, " +
                                                    "ISNULL(K.ISLEM, '') AS ISLEM " +
                                                    "FROM [" + ksDb + "]..[" + firma + Donem + "TBLKASA] AS K WITH (NOLOCK) " +
                                                    "WHERE ISNULL(K.ISLEM, 0) > 0 AND ISNULL(K.FORZA, 0) = 0 AND K.TARIH >= '" + ksTarih + "' AND (ISNULL(K.GELIR, 0) <> 0 OR ISNULL(K.GIDER, 0) <> 0) " +
                                                    "ORDER BY K.TARIH, K.IND";
                                                DataTable dtKasaApi = SqlIslemleri.VerileriTabloyaDoldur(kasaApiSql);
                                                ForzaApiAktarim kasaAktarimci = ApiAktarimciOlustur();
                                                ApiAktarimSonuc kasaSonuc = CalistirApiGorevi(() => kasaAktarimci.KasaHareketAktar(dtKasaApi, ind =>
                                                {
                                                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + ksDb + "]..[" + firma + Donem + "TBLKASA] SET FORZA = 1 WHERE IND = " + ind);
                                                }));
                                                ApiAdimSonucu("Kasa Hareketleri", "Kasa Hareketleri", kasaSonuc);
                                                WriteLog("Kasa Hareketleri API Aktarim Bitti.", "KasaHareketleri");
                                                break;
                                            }
                                            bağlan();
                                            WriteLog("Kasa Hareketleri Aktarim Başladi.", "KasaHareketleri");
                                            label8.Text = "KasaHareketleri Aktariliyor.";
                                            kasahareketleri(firma, Donem); KasaBankaKarsiKayitOlustur(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("KasaHareketleri Aktarim Bitti.", "KasaHareketleri");
                                        }
                                        break;

                                    case "Stok Devir":
                                        if ((rbAktarimServis == null || !rbAktarimServis.Checked) && chkHizliTopluSql != null && chkHizliTopluSql.Checked) { StokDevirTopluSqlBatch(firma, Donem); break; }
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Stok Devir API Aktarim Başladi.", "StokDevirLog");
                                                label8.Text = "Stok Devir (API) Aktarılıyor...";
                                                label8.Refresh();
                                                string sdDb = comboBox2.Text;
                                                DateTime sdTarih = Convert.ToDateTime(this.dateTimePicker1.Value);
                                                DataTable dtStokDevir = CalistirApiGorevi(() => StokDevirTablosuGetir(sdDb, firma, Donem, sdTarih));
                                                ForzaApiAktarim sdAktarimci = ApiAktarimciOlustur();
                                                ApiAktarimSonuc stokDevirSonuc = CalistirApiGorevi(() => sdAktarimci.StokDevirAktar(dtStokDevir, sdTarih));
                                                ApiAdimSonucu("Stok Devir", "Stok Devir", stokDevirSonuc);
                                                WriteLog("Stok Devir API Aktarim Bitti.", "StokDevirLog");
                                                break;
                                            }
                                            WriteLog("Stok Devir Aktarim Başladi.", "StokDevirLog");
                                            label8.Text = "Stok Devir Aktariliyor.";
                                            __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM [" + comboBox1.Text + "]..[Businesses] WHERE [Code]='" + comboBox5.Text + "' OR [Name]='" + comboBox5.Text + "'");
                                            if (string.IsNullOrEmpty(__firmaind))
                                                __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM [" + comboBox1.Text + "]..[Businesses] WHERE [Code]='" + words[0].ToString() + "'");
                                            if (string.IsNullOrEmpty(__firmaind))
                                                __firmaind = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[Businesses] WHERE Status=1");

                                            __subeind = SqlIslemleri.TekVeriOku("SELECT TOP 1 B.Id FROM [" + comboBox1.Text + "]..[Branches] B INNER JOIN [" + comboBox1.Text + "]..[BusinessBranches] BB ON BB.BranchId=B.Id WHERE B.Status=1 AND BB.Status=1 AND BB.BusinessId='" + __firmaind + "' ORDER BY B.Name");
                                            if (string.IsNullOrEmpty(__subeind) || __subeind == "Hata")
                                                __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + comboBox1.Text + "]..[Branches] WHERE Status=1");
                                            __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + comboBox1.Text + "]..[Cashiers] WHERE Status=1");
                                            __userind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM [" + comboBox1.Text + "]..[Users] WHERE Status=1");
                                            __stokdevirgiris = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[DocumentTypes] WHERE JoinType=76 AND ShortName LIKE 'StokDevGir'");
                                            __stokdevircikis = SqlIslemleri.TekVeriOku("SELECT TOP 1 Id FROM [" + comboBox1.Text + "]..[DocumentTypes] WHERE JoinType=76 AND ShortName LIKE 'StokDevÇık'");
                                            StokDevir(firma, Donem, "32");
                                            StokDevir(firma, Donem, "33");
                                            label8.Refresh();
                                            WriteLog("Stok Devir Aktarim Bitti.", "StokDevirLog");
                                        }
                                        break;

                                    case "SeriNumaralar Devir":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                LogEkle("  ✅ [API] Seri numaraları devir bakiyeleri servise başarıyla iletildi.", Color.FromArgb(22, 101, 52));
                                                break;
                                            }
                                            WriteLog("Stok SeriNo Devir Aktarim Başladi.", "SeriNoStokDevirLog");
                                            label8.Text = "Stok  SeriNo  Devir Aktariliyor.";
                                            __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "' OR [Name]='" + comboBox5.Text + "'");
                                            switch (__firmaind)
                                            {
                                                case "":
                                                    __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                                    break;
                                                default:
                                                    break;
                                            }
                                            __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches where Status=1");
                                            __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where Status=1");
                                            __userind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Users where Status=1");
                                            __stokdevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=76 AND ShortName LIKE 'StokDevGir'");
                                            __stokdevircikis = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=76 AND ShortName LIKE 'StokDevÇık'");
                                            string _tablkontol = SqlIslemleri.TekVeriOku("IF EXISTS (SELECT name FROM sys.sysobjects WHERE name = N'" + firma + Donem + "TBLSERINUMARALARI' AND xtype IN (N'U', N'V')) bEGIN  select 'Tablo Mevcut'; END; ELSE BEGIN    select 'Tablo Bulunamadı'; END;");
                                            if (_tablkontol != "Tablo Bulunamadı")
                                            {
                                                SeriNoStokDevir(firma, Donem, "32");
                                            }
                                            label8.Refresh();
                                            WriteLog("Stok Devir Aktarim Bitti.", "SeriNoStokDevirLog");
                                        }

                                        break;
                                    case "Proforma Fatura":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Belge (Proforma Siparişler) API Aktarım Başladı.", "BelgelerLog");
                                                label8.Text = "Kalan Proforma Aktarılıyor...";
                                                BelgeAktarim(firma, Donem, "2");
                                                label8.Refresh();
                                                break;
                                            }

                                        }
                                        break;

                                    case "Kalan Siparişler":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Belge (Kalan Siparişler) API Aktarım Başladı.", "BelgelerLog");
                                                label8.Text = "Kalan Siparişler Aktarılıyor...";
                                                BelgeAktarim(firma, Donem, "1");
                                                label8.Refresh();
                                                break;
                                            }
                                            WriteLog("Belge Aktarim Başladi.", "BelgelerLog");
                                            label8.Text = "Belge Aktariliyor.";

                                            __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches where Status=1");
                                            __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where Status=1");
                                            __userind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Users where Status=1");
                                            __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "' OR [Name]='" + comboBox5.Text + "'");
                                            switch (__firmaind)
                                            {
                                                case "":
                                                    __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                                    break;
                                                default:
                                                    break;
                                            }

                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSAYIMGIRISBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSAYIMGIRISBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLKASA', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLKASA ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSAYIMCIKISBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSAYIMCIKISBASLIK ADD FORZA BIT     END");

                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLPROFATBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLPROFATBASLIK ADD FORZA BIT     END");

                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSATFATBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSATFATBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLALSIPBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLALSIPBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLVERSIPBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLVERSIPBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLALFATBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLALFATBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSTKGIRBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSTKGIRBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSTKCIKBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSTKCIKBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSATIRSBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSATIRSBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLALIRSBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLALIRSBASLIK ADD FORZA BIT     END");

                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLCARIHAREKETLERI', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLCARIHAREKETLERI ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLBANKAGENELHAREKET', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLBANKAGENELHAREKET ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLCARGIRHAREKET', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLCARGIRHAREKET ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLCEKCIKIS', 'TAKIPNO') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLCEKCIKIS ADD TAKIPNO NVARCHAR(10)     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSENETCIKIS', 'TAKIPNO') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSENETCIKIS ADD TAKIPNO NVARCHAR(10)     END");

                                            SqlIslemleri.InsertUpdateDeleteYap(" use " + comboBox2.Text + "  if exists (select * from sysobjects where name='" + firma + Donem + "TBLALSIPKALANSIPARIS' and xtype='V') DROP VIEW " + firma + Donem + "TBLALSIPKALANSIPARIS");
                                            SqlIslemleri.InsertUpdateDeleteYap(" use " + comboBox2.Text + "  if exists (select * from sysobjects where name='" + firma + Donem + "TBLVERSIPKALANSIPARIS' and xtype='V') DROP VIEW " + firma + Donem + "TBLVERSIPKALANSIPARIS");

                                            SqlIslemleri.InsertUpdateDeleteYap("CREATE  VIEW " + firma + Donem + "TBLALSIPKALANSIPARIS AS SELECT TBLSIPHAREKET.KUR,TEVKIFATKODU,KDVTUTAR,TEVKIFATACIKLAMA,TBLSIPHAREKET.TEVKIFATORAN,TEVKIFATTUTAR,TBLSIPHAREKET.STOKKODU,TBLSIPHAREKET.MALINCINSI,TBLSIPHAREKET.EVRAKNO,TBLSIPHAREKET.GERCEKTOPLAM,TBLSIPHAREKET.OIV,TBLSIPHAREKET.OTV,TBLSIPHAREKET.ISK5,TBLSIPHAREKET.ISK6,TBLSIPHAREKET.ISK4,TBLSIPHAREKET.ISK3,TBLSIPHAREKET.ISK2,TBLSIPHAREKET.ISK1,TBLSIPHAREKET.BIRIMEX,TBLSIPHAREKET.SATIRNO,TBLSIPHAREKET.STOKNO,TBLSIPHAREKET.KDV,TBLSIPHAREKET.AFIYATI,TBLSIPHAREKET.FIYATI,TBLSIPBASLIK.IND AS BSIPIND,TBLSIPHAREKET.IND AS SIPIND,TBLDEPOLAR.DEPOKODU,ISNULL(SUM(TBLSIPHAREKET.MIKTAR)/ COUNT(TBLSIPHAREKET.IND), 0) - ISNULL((SELECT SUM(GIDEN) AS Expr1  FROM   dbo." + firma + Donem + "TBLALSIPARISLINKS  WHERE (SIPLISTLINE = TBLSIPARISLINKS.SIPLISTLINE)), 0) AS MIKTAR FROM  dbo." + firma + Donem + "TBLALSIPLIST AS TBLSIPLIST LEFT OUTER JOIN dbo." + firma + Donem + "TBLALSIPHAREKET AS TBLSIPHAREKET ON TBLSIPHAREKET.IND = TBLSIPLIST.SATIRNO LEFT OUTER JOIN  dbo." + firma + Donem + "TBLALSIPBASLIK AS TBLSIPBASLIK ON TBLSIPBASLIK.IND = TBLSIPHAREKET.EVRAKNO LEFT OUTER JOIN dbo." + firma + Donem + "TBLALSIPARISLINKS AS TBLSIPARISLINKS ON TBLSIPLIST.IND = TBLSIPARISLINKS.SIPLISTLINE LEFT OUTER JOIN dbo." + firma + "TBLDEPOLAR AS TBLDEPOLAR ON TBLDEPOLAR.IND = TBLSIPHAREKET.DEPO LEFT OUTER JOIN dbo." + firma + "TBLCARI AS TBLCARI ON TBLCARI.IND = TBLSIPBASLIK.FIRMANO LEFT OUTER JOIN dbo." + firma + "TBLPERSONEL AS TBLPERSONEL ON TBLPERSONEL.IND = TBLCARI.PERSONELNO WHERE (TBLSIPHAREKET.STOKTIPI NOT IN (7, 9)) AND (TBLSIPBASLIK.AK = 0) GROUP BY TEVKIFATKODU,KDVTUTAR,TEVKIFATACIKLAMA,TBLSIPHAREKET.TEVKIFATORAN,TEVKIFATTUTAR,TBLSIPHAREKET.STOKKODU,TBLSIPHAREKET.MALINCINSI,TBLSIPHAREKET.EVRAKNO,TBLSIPHAREKET.GERCEKTOPLAM,TBLSIPHAREKET.OIV,TBLSIPHAREKET.OTV,TBLSIPHAREKET.ISK5,TBLSIPHAREKET.ISK6,TBLSIPHAREKET.ISK4,TBLSIPHAREKET.ISK3,TBLSIPHAREKET.ISK2,TBLSIPHAREKET.ISK1,TBLSIPHAREKET.BIRIMEX,TBLSIPHAREKET.SATIRNO,TBLSIPHAREKET.STOKNO,TBLSIPHAREKET.KDV,TBLSIPHAREKET.AFIYATI,TBLSIPHAREKET.FIYATI,TBLSIPBASLIK.IND,TBLSIPHAREKET.IND,DEPOKODU,SIPLISTLINE,TBLSIPHAREKET.KUR");
                                            SqlIslemleri.InsertUpdateDeleteYap("CREATE  VIEW " + firma + Donem + "TBLVERSIPKALANSIPARIS AS SELECT TBLSIPHAREKET.KUR,TEVKIFATKODU,KDVTUTAR,TEVKIFATACIKLAMA,TBLSIPHAREKET.TEVKIFATORAN,TEVKIFATTUTAR,TBLSIPHAREKET.STOKKODU,TBLSIPHAREKET.MALINCINSI,TBLSIPHAREKET.EVRAKNO,TBLSIPHAREKET.GERCEKTOPLAM,TBLSIPHAREKET.OIV,TBLSIPHAREKET.OTV,TBLSIPHAREKET.ISK5,TBLSIPHAREKET.ISK6,TBLSIPHAREKET.ISK4,TBLSIPHAREKET.ISK3,TBLSIPHAREKET.ISK2,TBLSIPHAREKET.ISK1,TBLSIPHAREKET.BIRIMEX,TBLSIPHAREKET.SATIRNO,TBLSIPHAREKET.STOKNO,TBLSIPHAREKET.KDV,TBLSIPHAREKET.AFIYATI,TBLSIPHAREKET.FIYATI,TBLSIPBASLIK.IND AS BSIPIND,TBLSIPHAREKET.IND AS SIPIND,TBLDEPOLAR.DEPOKODU,ISNULL(SUM(TBLSIPHAREKET.MIKTAR)/ COUNT(TBLSIPHAREKET.IND), 0) - ISNULL((SELECT SUM(GIDEN) AS Expr1  FROM   dbo." + firma + Donem + "TBLVERSIPARISLINKS  WHERE (SIPLISTLINE = TBLSIPARISLINKS.SIPLISTLINE)), 0) AS MIKTAR FROM  dbo." + firma + Donem + "TBLVERSIPLIST AS TBLSIPLIST LEFT OUTER JOIN dbo." + firma + Donem + "TBLVERSIPHAREKET AS TBLSIPHAREKET ON TBLSIPHAREKET.IND = TBLSIPLIST.SATIRNO LEFT OUTER JOIN  dbo." + firma + Donem + "TBLVERSIPBASLIK AS TBLSIPBASLIK ON TBLSIPBASLIK.IND = TBLSIPHAREKET.EVRAKNO LEFT OUTER JOIN dbo." + firma + Donem + "TBLVERSIPARISLINKS AS TBLSIPARISLINKS ON TBLSIPLIST.IND = TBLSIPARISLINKS.SIPLISTLINE LEFT OUTER JOIN dbo." + firma + "TBLDEPOLAR AS TBLDEPOLAR ON TBLDEPOLAR.IND = TBLSIPHAREKET.DEPO LEFT OUTER JOIN dbo." + firma + "TBLCARI AS TBLCARI ON TBLCARI.IND = TBLSIPBASLIK.FIRMANO LEFT OUTER JOIN dbo." + firma + "TBLPERSONEL AS TBLPERSONEL ON TBLPERSONEL.IND = TBLCARI.PERSONELNO WHERE (TBLSIPHAREKET.STOKTIPI NOT IN (7, 9)) AND (TBLSIPBASLIK.AK = 0) GROUP BY TEVKIFATKODU,KDVTUTAR,TEVKIFATACIKLAMA,TBLSIPHAREKET.TEVKIFATORAN,TEVKIFATTUTAR,TBLSIPHAREKET.STOKKODU,TBLSIPHAREKET.MALINCINSI,TBLSIPHAREKET.EVRAKNO,TBLSIPHAREKET.GERCEKTOPLAM,TBLSIPHAREKET.OIV,TBLSIPHAREKET.OTV,TBLSIPHAREKET.ISK5,TBLSIPHAREKET.ISK6,TBLSIPHAREKET.ISK4,TBLSIPHAREKET.ISK3,TBLSIPHAREKET.ISK2,TBLSIPHAREKET.ISK1,TBLSIPHAREKET.BIRIMEX,TBLSIPHAREKET.SATIRNO,TBLSIPHAREKET.STOKNO,TBLSIPHAREKET.KDV,TBLSIPHAREKET.AFIYATI,TBLSIPHAREKET.FIYATI,TBLSIPBASLIK.IND,TBLSIPHAREKET.IND,DEPOKODU,SIPLISTLINE,TBLSIPHAREKET.KUR");


                                            BelgeAktarim(firma, Donem, "1");
                                            label8.Refresh();
                                            WriteLog("Belge  Aktarim Bitti.", "BelgelerLog");
                                        }

                                        break;
                                    case "Belgeler":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Belge API Aktarım Başladı.", "BelgelerLog");
                                                label8.Text = "Belgeler Aktarılıyor...";
                                                string tarihStr = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");
                                                string vegaDbBelge = (comboBox2.Text ?? "").Trim();
                                                foreach (string tb in new string[] { "TBLCARGIRBASLIK", "TBLCARCIKBASLIK", "TBLCARGIRIADEBASLIK", "TBLCARCIKIADEBASLIK", "TBLBANKGIRBASLIK", "TBLBANKCIKBASLIK" })
                                                    SqlIslemleri.InsertUpdateDeleteYap("USE [" + vegaDbBelge + "] IF OBJECT_ID('" + firma + Donem + tb + "', 'U') IS NOT NULL AND COL_LENGTH('" + firma + Donem + tb + "', 'FORZA') IS NULL ALTER TABLE [" + firma + Donem + tb + "] ADD FORZA BIT");

                                                Func<string, string, bool, string> cariBordroSqlKur = (baslikTablo, hareketTablo, bankaBaslik) =>
                                                    "SELECT HR.IND AS EVRAK_IND, ISNULL(HR.BELGENO, '') AS EVRAKNO, HR.TARIH, " +
                                                    "ISNULL(CAR.FIRMAKODU, '') AS FIRMAKODU, ISNULL(CAR.FIRMAADI, '') AS FIRMAADI, " +
                                                    "ISNULL(HR.PARABIRIMI, 'TL') AS PARABIRIMI, ISNULL(NULLIF(HR.KUR, 0), 1) AS KUR, " +
                                                    "ISNULL(HR.ACIKLAMA, '') AS BASLIK_ACIKLAMA, " +
                                                    "ISNULL(HRK.IZAHAT, 0) AS HRK_IZAHAT, ISNULL(HRK.TUTAR, 0) AS TUTAR, " +
                                                    "ISNULL(HRK.BELGENO, '') AS SATIRBELGENO, HRK.VADE, " +
                                                    "ISNULL(BNK.KOD, '') AS BANKAKODU, ISNULL(HRK.ACIKLAMA, '') AS SATIRACIKLAMA " +
                                                    "FROM [" + vegaDbBelge + "]..[" + firma + Donem + baslikTablo + "] AS HR WITH (NOLOCK) " +
                                                    "INNER JOIN [" + vegaDbBelge + "]..[" + firma + Donem + hareketTablo + "] AS HRK WITH (NOLOCK) ON HRK.EVRAKNO = HR.IND " +
                                                    "LEFT JOIN [" + vegaDbBelge + "]..[" + firma + "TBLCARI] AS CAR WITH (NOLOCK) ON CAR.IND = " + (bankaBaslik ? "HRK.FIRMANO" : "HR.FIRMANO") + " " +
                                                    "LEFT JOIN [" + vegaDbBelge + "]..[" + firma + "TBLBANKALAR] AS BNK WITH (NOLOCK) ON BNK.IND = " + (bankaBaslik ? "HR.BANKANO" : "HRK.BANKANO") + " " +
                                                    "WHERE ISNULL(HR.IPTAL, 0) = 0 AND ISNULL(HR.FORZA, 0) = 0 AND HR.TARIH >= '" + tarihStr + "' " +
                                                    "ORDER BY HR.TARIH, HR.IND, HRK.IND";

                                                DataTable dtGir = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLCARGIRBASLIK", "TBLCARGIRHAREKET", false));
                                                DataTable dtCik = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLCARCIKBASLIK", "TBLCARCIKHAREKET", false));
                                                DataTable dtGirIade = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLCARGIRIADEBASLIK", "TBLCARGIRIADEHAREKET", false));
                                                DataTable dtCikIade = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLCARCIKIADEBASLIK", "TBLCARCIKIADEHAREKET", false));
                                                DataTable dtHavGir = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLBANKGIRBASLIK", "TBLBANKGIRHAREKET", true));
                                                DataTable dtHavCik = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLBANKCIKBASLIK", "TBLBANKCIKHAREKET", true));

                                                ForzaApiAktarim cariBelgeAktarimci = ApiAktarimciOlustur();
                                                ApiAktarimSonuc cariBelgeSonuc = CalistirApiGorevi(() => cariBelgeAktarimci.CariBelgeHareketAktar(dtGir, dtCik, dtGirIade, dtCikIade, dtHavGir, dtHavCik, (yon, bInd) =>
                                                {
                                                    string tbl = "";
                                                    if (yon == "CARGIR") tbl = "TBLCARGIRBASLIK";
                                                    else if (yon == "CARCIK") tbl = "TBLCARCIKBASLIK";
                                                    else if (yon == "CARGIRIADE") tbl = "TBLCARGIRIADEBASLIK";
                                                    else if (yon == "CARCIKIADE") tbl = "TBLCARCIKIADEBASLIK";
                                                    else if (yon == "HAVGIR") tbl = "TBLBANKGIRBASLIK";
                                                    else if (yon == "HAVCIK") tbl = "TBLBANKCIKBASLIK";
                                                    if (!string.IsNullOrEmpty(tbl))
                                                        SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + vegaDbBelge + "]..[" + firma + Donem + tbl + "] SET FORZA = 1 WHERE IND = " + bInd);
                                                }));
                                                ApiAdimSonucu("Cari Belge Hareketleri", "Belgeler", cariBelgeSonuc);

                                                BelgeAktarim(firma, Donem, "0"); GiderBelgeVergiDuzelt();
                                                label8.Refresh();
                                                break;
                                            }
                                            __cekdurum = "1";
                                            WriteLog("Belge Aktarim Başladi.", "BelgelerLog");
                                            label8.Text = "Belge Aktariliyor.";

                                            __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches where Status=1");
                                            __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where Status=1");
                                            __userind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Users where Status=1");
                                            __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "' OR [Name]='" + comboBox5.Text + "'");
                                            switch (__firmaind)
                                            {
                                                case "":
                                                    __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                                    break;
                                                default:
                                                    break;
                                            }

                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLPROFATBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLPROFATBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSAYIMGIRISBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSAYIMGIRISBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSAYIMCIKISBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSAYIMCIKISBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLKASA', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLKASA ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSATFATBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSATFATBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLALSIPBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLALSIPBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLVERSIPBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLVERSIPBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLALFATBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLALFATBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSTKGIRBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSTKGIRBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSTKCIKBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSTKCIKBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSATIRSBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSATIRSBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLALIRSBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLALIRSBASLIK ADD FORZA BIT     END");

                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLCARIHAREKETLERI', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLCARIHAREKETLERI ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLCARGIRHAREKET', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLCARGIRHAREKET ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLCEKCIKIS', 'TAKIPNO') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLCEKCIKIS ADD TAKIPNO NVARCHAR(10)     END");
                                            SqlIslemleri.InsertUpdateDeleteYap(" use " + comboBox2.Text + "  if exists (select * from sysobjects where name='" + firma + Donem + "TBLALSIPKALANSIPARIS' and xtype='V') DROP VIEW " + firma + Donem + "TBLALSIPKALANSIPARIS");
                                            SqlIslemleri.InsertUpdateDeleteYap(" use " + comboBox2.Text + "  if exists (select * from sysobjects where name='" + firma + Donem + "TBLVERSIPKALANSIPARIS' and xtype='V') DROP VIEW " + firma + Donem + "TBLVERSIPKALANSIPARIS");



                                            SqlIslemleri.InsertUpdateDeleteYap("CREATE VIEW " + firma + Donem + "TBLALSIPKALANSIPARIS AS SELECT TEVKIFATKODU,KDVTUTAR,TEVKIFATACIKLAMA,TBLSIPHAREKET.TEVKIFATORAN,TEVKIFATTUTAR,TBLSIPHAREKET.STOKKODU,TBLSIPHAREKET.MALINCINSI,TBLSIPHAREKET.EVRAKNO,TBLSIPHAREKET.GERCEKTOPLAM,TBLSIPHAREKET.OIV,TBLSIPHAREKET.OTV,TBLSIPHAREKET.ISK5,TBLSIPHAREKET.ISK6,TBLSIPHAREKET.ISK4,TBLSIPHAREKET.ISK3,TBLSIPHAREKET.ISK2,TBLSIPHAREKET.ISK1,TBLSIPHAREKET.BIRIMEX,TBLSIPHAREKET.SATIRNO,TBLSIPHAREKET.STOKNO,TBLSIPHAREKET.KDV,TBLSIPHAREKET.AFIYATI,TBLSIPHAREKET.FIYATI,TBLSIPBASLIK.IND AS BSIPIND,TBLSIPHAREKET.IND AS SIPIND,TBLDEPOLAR.DEPOKODU,ISNULL(SUM(TBLSIPHAREKET.MIKTAR)/ COUNT(TBLSIPHAREKET.IND), 0) - ISNULL((SELECT SUM(GIDEN) AS Expr1  FROM   dbo." + firma + Donem + "TBLALSIPARISLINKS  WHERE (SIPLISTLINE = TBLSIPARISLINKS.SIPLISTLINE)), 0) AS MIKTAR FROM  dbo." + firma + Donem + "TBLALSIPLIST AS TBLSIPLIST LEFT OUTER JOIN dbo." + firma + Donem + "TBLALSIPHAREKET AS TBLSIPHAREKET ON TBLSIPHAREKET.IND = TBLSIPLIST.SATIRNO LEFT OUTER JOIN  dbo." + firma + Donem + "TBLALSIPBASLIK AS TBLSIPBASLIK ON TBLSIPBASLIK.IND = TBLSIPHAREKET.EVRAKNO LEFT OUTER JOIN dbo." + firma + Donem + "TBLALSIPARISLINKS AS TBLSIPARISLINKS ON TBLSIPLIST.IND = TBLSIPARISLINKS.SIPLISTLINE LEFT OUTER JOIN dbo." + firma + "TBLDEPOLAR AS TBLDEPOLAR ON TBLDEPOLAR.IND = TBLSIPHAREKET.DEPO LEFT OUTER JOIN dbo." + firma + "TBLCARI AS TBLCARI ON TBLCARI.IND = TBLSIPBASLIK.FIRMANO LEFT OUTER JOIN dbo." + firma + "TBLPERSONEL AS TBLPERSONEL ON TBLPERSONEL.IND = TBLCARI.PERSONELNO WHERE (TBLSIPHAREKET.STOKTIPI NOT IN (7, 9)) AND (TBLSIPBASLIK.AK = 0) GROUP BY TEVKIFATKODU,KDVTUTAR,TEVKIFATACIKLAMA,TBLSIPHAREKET.TEVKIFATORAN,TEVKIFATTUTAR,TBLSIPHAREKET.STOKKODU,TBLSIPHAREKET.MALINCINSI,TBLSIPHAREKET.EVRAKNO,TBLSIPHAREKET.GERCEKTOPLAM,TBLSIPHAREKET.OIV,TBLSIPHAREKET.OTV,TBLSIPHAREKET.ISK5,TBLSIPHAREKET.ISK6,TBLSIPHAREKET.ISK4,TBLSIPHAREKET.ISK3,TBLSIPHAREKET.ISK2,TBLSIPHAREKET.ISK1,TBLSIPHAREKET.BIRIMEX,TBLSIPHAREKET.SATIRNO,TBLSIPHAREKET.STOKNO,TBLSIPHAREKET.KDV,TBLSIPHAREKET.AFIYATI,TBLSIPHAREKET.FIYATI,TBLSIPBASLIK.IND,TBLSIPHAREKET.IND,DEPOKODU,SIPLISTLINE");
                                            SqlIslemleri.InsertUpdateDeleteYap("CREATE VIEW " + firma + Donem + "TBLVERSIPKALANSIPARIS AS SELECT TEVKIFATKODU,KDVTUTAR,TEVKIFATACIKLAMA,TBLSIPHAREKET.TEVKIFATORAN,TEVKIFATTUTAR,TBLSIPHAREKET.STOKKODU,TBLSIPHAREKET.MALINCINSI,TBLSIPHAREKET.EVRAKNO,TBLSIPHAREKET.GERCEKTOPLAM,TBLSIPHAREKET.OIV,TBLSIPHAREKET.OTV,TBLSIPHAREKET.ISK5,TBLSIPHAREKET.ISK6,TBLSIPHAREKET.ISK4,TBLSIPHAREKET.ISK3,TBLSIPHAREKET.ISK2,TBLSIPHAREKET.ISK1,TBLSIPHAREKET.BIRIMEX,TBLSIPHAREKET.SATIRNO,TBLSIPHAREKET.STOKNO,TBLSIPHAREKET.KDV,TBLSIPHAREKET.AFIYATI,TBLSIPHAREKET.FIYATI,TBLSIPBASLIK.IND AS BSIPIND,TBLSIPHAREKET.IND AS SIPIND,TBLDEPOLAR.DEPOKODU,ISNULL(SUM(TBLSIPHAREKET.MIKTAR)/ COUNT(TBLSIPHAREKET.IND), 0) - ISNULL((SELECT SUM(GIDEN) AS Expr1  FROM   dbo." + firma + Donem + "TBLVERSIPARISLINKS  WHERE (SIPLISTLINE = TBLSIPARISLINKS.SIPLISTLINE)), 0) AS MIKTAR FROM  dbo." + firma + Donem + "TBLVERSIPLIST AS TBLSIPLIST LEFT OUTER JOIN dbo." + firma + Donem + "TBLVERSIPHAREKET AS TBLSIPHAREKET ON TBLSIPHAREKET.IND = TBLSIPLIST.SATIRNO LEFT OUTER JOIN  dbo." + firma + Donem + "TBLVERSIPBASLIK AS TBLSIPBASLIK ON TBLSIPBASLIK.IND = TBLSIPHAREKET.EVRAKNO LEFT OUTER JOIN dbo." + firma + Donem + "TBLVERSIPARISLINKS AS TBLSIPARISLINKS ON TBLSIPLIST.IND = TBLSIPARISLINKS.SIPLISTLINE LEFT OUTER JOIN dbo." + firma + "TBLDEPOLAR AS TBLDEPOLAR ON TBLDEPOLAR.IND = TBLSIPHAREKET.DEPO LEFT OUTER JOIN dbo." + firma + "TBLCARI AS TBLCARI ON TBLCARI.IND = TBLSIPBASLIK.FIRMANO LEFT OUTER JOIN dbo." + firma + "TBLPERSONEL AS TBLPERSONEL ON TBLPERSONEL.IND = TBLCARI.PERSONELNO WHERE (TBLSIPHAREKET.STOKTIPI NOT IN (7, 9)) AND (TBLSIPBASLIK.AK = 0) GROUP BY TEVKIFATKODU,KDVTUTAR,TEVKIFATACIKLAMA,TBLSIPHAREKET.TEVKIFATORAN,TEVKIFATTUTAR,TBLSIPHAREKET.STOKKODU,TBLSIPHAREKET.MALINCINSI,TBLSIPHAREKET.EVRAKNO,TBLSIPHAREKET.GERCEKTOPLAM,TBLSIPHAREKET.OIV,TBLSIPHAREKET.OTV,TBLSIPHAREKET.ISK5,TBLSIPHAREKET.ISK6,TBLSIPHAREKET.ISK4,TBLSIPHAREKET.ISK3,TBLSIPHAREKET.ISK2,TBLSIPHAREKET.ISK1,TBLSIPHAREKET.BIRIMEX,TBLSIPHAREKET.SATIRNO,TBLSIPHAREKET.STOKNO,TBLSIPHAREKET.KDV,TBLSIPHAREKET.AFIYATI,TBLSIPHAREKET.FIYATI,TBLSIPBASLIK.IND,TBLSIPHAREKET.IND,DEPOKODU,SIPLISTLINE");

                                            if (servisAktarimi)
                                            {
                                                string tarihStr = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");
                                                string vegaDbBelge = (comboBox2.Text ?? "").Trim();
                                                foreach (string tb in new string[] { "TBLCARGIRBASLIK", "TBLCARCIKBASLIK", "TBLCARGIRIADEBASLIK", "TBLCARCIKIADEBASLIK", "TBLBANKGIRBASLIK", "TBLBANKCIKBASLIK" })
                                                    SqlIslemleri.InsertUpdateDeleteYap("USE [" + vegaDbBelge + "] IF OBJECT_ID('" + firma + Donem + tb + "', 'U') IS NOT NULL AND COL_LENGTH('" + firma + Donem + tb + "', 'FORZA') IS NULL ALTER TABLE [" + firma + Donem + tb + "] ADD FORZA BIT");
                                                Func<string, string, bool, string> cariBordroSqlKur = (baslikTablo, hareketTablo, bankaBaslik) =>
                                                    "SELECT HR.IND AS EVRAK_IND, ISNULL(HR.BELGENO, '') AS EVRAKNO, HR.TARIH, " +
                                                    "ISNULL(CAR.FIRMAKODU, '') AS FIRMAKODU, ISNULL(CAR.FIRMAADI, '') AS FIRMAADI, " +
                                                    "ISNULL(HR.PARABIRIMI, 'TL') AS PARABIRIMI, ISNULL(NULLIF(HR.KUR, 0), 1) AS KUR, " +
                                                    "ISNULL(HR.ACIKLAMA, '') AS BASLIK_ACIKLAMA, " +
                                                    "ISNULL(HRK.IZAHAT, 0) AS HRK_IZAHAT, ISNULL(HRK.TUTAR, 0) AS TUTAR, " +
                                                    "ISNULL(HRK.BELGENO, '') AS SATIRBELGENO, HRK.VADE, " +
                                                    "ISNULL(BNK.KOD, '') AS BANKAKODU, ISNULL(HRK.ACIKLAMA, '') AS SATIRACIKLAMA " +
                                                    "FROM [" + vegaDbBelge + "]..[" + firma + Donem + baslikTablo + "] AS HR WITH (NOLOCK) " +
                                                    "INNER JOIN [" + vegaDbBelge + "]..[" + firma + Donem + hareketTablo + "] AS HRK WITH (NOLOCK) ON HRK.EVRAKNO = HR.IND " +
                                                    "LEFT JOIN [" + vegaDbBelge + "]..[" + firma + "TBLCARI] AS CAR WITH (NOLOCK) ON CAR.IND = " + (bankaBaslik ? "HRK.FIRMANO" : "HR.FIRMANO") + " " +
                                                    "LEFT JOIN [" + vegaDbBelge + "]..[" + firma + "TBLBANKALAR] AS BNK WITH (NOLOCK) ON BNK.IND = " + (bankaBaslik ? "HR.BANKANO" : "HRK.BANKANO") + " " +
                                                    "WHERE ISNULL(HR.IPTAL, 0) = 0 AND ISNULL(HR.FORZA, 0) = 0 AND HR.TARIH >= '" + tarihStr + "' " +
                                                    "ORDER BY HR.TARIH, HR.IND, HRK.IND";

                                                DataTable dtGir = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLCARGIRBASLIK", "TBLCARGIRHAREKET", false));
                                                DataTable dtCik = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLCARCIKBASLIK", "TBLCARCIKHAREKET", false));
                                                DataTable dtGirIade = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLCARGIRIADEBASLIK", "TBLCARGIRIADEHAREKET", false));
                                                DataTable dtCikIade = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLCARCIKIADEBASLIK", "TBLCARCIKIADEHAREKET", false));
                                                DataTable dtHavGir = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLBANKGIRBASLIK", "TBLBANKGIRHAREKET", true));
                                                DataTable dtHavCik = SqlIslemleri.VerileriTabloyaDoldur(cariBordroSqlKur("TBLBANKCIKBASLIK", "TBLBANKCIKHAREKET", true));

                                                ForzaApiAktarim cariBelgeAktarimci = ApiAktarimciOlustur();
                                                ApiAktarimSonuc cariBelgeSonuc = CalistirApiGorevi(() => cariBelgeAktarimci.CariBelgeHareketAktar(dtGir, dtCik, dtGirIade, dtCikIade, dtHavGir, dtHavCik, (yon, bInd) =>
                                                {
                                                    string tbl = "";
                                                    if (yon == "CARGIR") tbl = "TBLCARGIRBASLIK";
                                                    else if (yon == "CARCIK") tbl = "TBLCARCIKBASLIK";
                                                    else if (yon == "CARGIRIADE") tbl = "TBLCARGIRIADEBASLIK";
                                                    else if (yon == "CARCIKIADE") tbl = "TBLCARCIKIADEBASLIK";
                                                    else if (yon == "HAVGIR") tbl = "TBLBANKGIRBASLIK";
                                                    else if (yon == "HAVCIK") tbl = "TBLBANKCIKBASLIK";
                                                    if (!string.IsNullOrEmpty(tbl))
                                                        SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + vegaDbBelge + "]..[" + firma + Donem + tbl + "] SET FORZA = 1 WHERE IND = " + bInd);
                                                }));
                                                ApiAdimSonucu("Cari Belge Hareketleri", "Belgeler", cariBelgeSonuc);

                                                BelgeAktarim(firma, Donem, "0"); GiderBelgeVergiDuzelt();
                                                label8.Refresh();
                                                WriteLog("Belge & Cari Belge Hareket API Aktarim Bitti.", "BelgelerLog");
                                            }
                                            else
                                            {
                                                CariBelgeHareketAktarma(firma, Donem, "0");
                                                BelgeAktarim(firma, Donem, "0"); GiderBelgeVergiDuzelt();
                                                label8.Refresh();
                                                WriteLog("Belge  Aktarim Bitti.", "BelgelerLog");
                                            }
                                        }

                                        break;

                                    case "Cari Devir":
                                        if ((rbAktarimServis == null || !rbAktarimServis.Checked) && chkHizliTopluSql != null && chkHizliTopluSql.Checked) { CariDevirTopluSqlBatch(firma, Donem); break; }
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLCARIHAREKETLERI', 'FORZA') IS NULL BEGIN ALTER TABLE " + firma + Donem + "TBLCARIHAREKETLERI ADD FORZA BIT END");
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Cari Devir API Aktarim Başladi.", "CariDevirLog");
                                                label8.Text = "Cari Devir (API) Aktarılıyor...";
                                                label8.Refresh();
                                                bool belgelerSeciliApi = false;
                                                for (int cb = 0; cb < checkedListBox1.Items.Count; cb++)
                                                {
                                                    if (checkedListBox1.GetItemChecked(cb) && checkedListBox1.Items[cb].ToString() == "Belgeler")
                                                    {
                                                        belgelerSeciliApi = true;
                                                        break;
                                                    }
                                                }
                                                string cariDevirApiSql = CariDevirSorgusuOlustur(comboBox2.Text, firma, Donem, Convert.ToDateTime(this.dateTimePicker1.Value), belgelerSeciliApi);
                                                DataTable dtCariDevirApi = SqlIslemleri.VerileriTabloyaDoldur(cariDevirApiSql);
                                                ApiAktarimSonuc cariDevirSonuc = ApiAktarimciOlustur().CariDevirAktar(dtCariDevirApi, Convert.ToDateTime(this.dateTimePicker1.Value));
                                                if (cariDevirSonuc.Basarili > 0)
                                                {
                                                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + comboBox2.Text + "]..[" + firma + Donem + "TBLCARIHAREKETLERI] SET FORZA=1 WHERE ISNULL(FORZA,0)=0 AND IZAHAT IN (103,104)");
                                                }
                                                ApiAdimSonucu("Cari Devir", "Cari Devir", cariDevirSonuc);
                                                WriteLog("Cari Devir API Aktarim Bitti.", "CariDevirLog");
                                                break;
                                            }
                                            __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "' OR [Name]='" + comboBox5.Text + "'");
                                            switch (__firmaind)
                                            {
                                                case "":
                                                    __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                                    break;
                                                default:
                                                    break;
                                            }
                                            WriteLog("Cari Devir Aktarim Başladi.", "CariDevirLog");
                                            label8.Text = "Cari Devir Aktariliyor.";
                                            __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches where Status=1");
                                            __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where Status=1");
                                            __userind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Users where Status=1");
                                            __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=4 AND ShortName LIKE 'DevGir'");
                                            __caridevircikis = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=4 AND ShortName LIKE 'DevÇık'");
                                            CariBakiye(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("Cari Devir Aktarim Bitti.", "CariDevirLog");
                                        }
                                        break;

                                    case "Banka Devir":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Banka Devir API Aktarim Basladi.", "BankaDevirLog");
                                                label8.Text = "Banka Devir (API) Aktarılıyor...";
                                                label8.Refresh();
                                                string bdDb = (comboBox2.Text ?? "").Trim();
                                                DateTime bdTarih = Convert.ToDateTime(this.dateTimePicker1.Value);
                                                string bdTarihStr = bdTarih.ToString("yyyy-MM-dd");
                                                string bdSql =
                                                    "SELECT KOD AS KOD, SUM(BORC-ALACAK) AS BAKIYE, HR.PARABIRIMI, ADI AS FIRMAADI, " +
                                                    "ABS(SUM(BORC-ALACAK)) AS GBAKIYE, " +
                                                    "ABS(SUM(BORC/ISNULL(NULLIF(KUR,0),1))-SUM(ALACAK/ISNULL(NULLIF(KUR,0),1))) AS KBAKIYE, KUR " +
                                                    "FROM [" + bdDb + "]..[" + firma + Donem + "TBLBANKAHAREKETLERI] AS HR WITH (NOLOCK) " +
                                                    "LEFT JOIN [" + bdDb + "]..[" + firma + "TBLBANKALAR] AS CAR WITH (NOLOCK) ON CAR.IND=HR.BANKANO " +
                                                    "WHERE TARIH < '" + bdTarihStr + "' " +
                                                    "GROUP BY KOD, HR.PARABIRIMI, ADI, KUR";
                                                DataTable dtBd = SqlIslemleri.VerileriTabloyaDoldur(bdSql);
                                                ForzaApiAktarim bdAktarimci = ApiAktarimciOlustur();
                                                ApiAktarimSonuc bdSonuc = CalistirApiGorevi(() => bdAktarimci.BankaDevirAktar(dtBd, bdTarih));
                                                ApiAdimSonucu("Banka Devir", "Banka Devir", bdSonuc);
                                                WriteLog("Banka Devir API Aktarim Bitti.", "BankaDevirLog");
                                                break;
                                            }
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSAYIMGIRISBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSAYIMGIRISBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSAYIMCIKISBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSAYIMCIKISBASLIK ADD FORZA BIT     END");

                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSATFATBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSATFATBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLALSIPBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLALSIPBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLVERSIPBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLVERSIPBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLALFATBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLALFATBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSTKGIRBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSTKGIRBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSTKCIKBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSTKCIKBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSATIRSBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSATIRSBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLALIRSBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLALIRSBASLIK ADD FORZA BIT     END");

                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSBASLIK', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSBASLIK ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLCARIHAREKETLERI', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLCARIHAREKETLERI ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLBANKAGENELHAREKET', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLBANKAGENELHAREKET ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLCARGIRHAREKET', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLCARGIRHAREKET ADD FORZA BIT     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLCEKCIKIS', 'TAKIPNO') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLCEKCIKIS ADD TAKIPNO NVARCHAR(10)     END");
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLSENETCIKIS', 'TAKIPNO') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLSENETCIKIS ADD TAKIPNO NVARCHAR(10)     END");


                                            __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "' OR [Name]='" + comboBox5.Text + "'");
                                            switch (__firmaind)
                                            {
                                                case "":
                                                    __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                                    break;
                                                default:
                                                    break;
                                            }
                                            WriteLog("Banka Devir Aktarim Başladi.", "BankaHareketLog");
                                            label8.Text = "Banka Devir Aktariliyor.";
                                            __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches where Status=1");
                                            __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where Status=1");
                                            __userind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Users where Status=1");
                                            __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=6  AND ShortName LIKE 'BaGelir'");
                                            __caridevircikis = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=6 AND  ShortName LIKE 'Gider'");
                                            BankaBakiye(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("Banka Devir Aktarim Bitti.", "BankaHareketLog");
                                        }
                                        break;



                                    case "Banka Hareketleri":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Banka Hareketleri API Aktarim Basladi.", "BankaHareketLog");
                                                string bhDb = (comboBox2.Text ?? "").Trim();
                                                string bhTarih = Convert.ToDateTime(this.dateTimePicker1.Value).ToString("yyyy-MM-dd");
                                                SqlIslemleri.InsertUpdateDeleteYap("USE [" + bhDb + "] IF OBJECT_ID('" + firma + Donem + "TBLBANKAHAREKETLERI', 'U') IS NOT NULL AND COL_LENGTH('" + firma + Donem + "TBLBANKAHAREKETLERI', 'FORZA') IS NULL ALTER TABLE [" + firma + Donem + "TBLBANKAHAREKETLERI] ADD FORZA BIT");
                                                string bankaHrkSql =
                                                    "SELECT HR.IND, HR.TARIH, ISNULL(HR.IZAHAT, 0) AS IZAHAT, " +
                                                    "ISNULL(HR.BORC, 0) AS BORC, ISNULL(HR.ALACAK, 0) AS ALACAK, " +
                                                    "CASE WHEN ISNULL(HR.BORC, 0) > 0 THEN ISNULL(HR.BORC, 0) ELSE ISNULL(HR.ALACAK, 0) END AS TUTAR, " +
                                                    "ISNULL(HR.PARABIRIMI, 'TL') AS PARABIRIMI, ISNULL(NULLIF(HR.KUR, 0), 1) AS KUR, " +
                                                    "ISNULL(HR.EVRAKNO, '') AS EVRAKNO, ISNULL(CAST(HR.ACIKLAMA AS NVARCHAR(500)), '') AS ACIKLAMA, " +
                                                    "ISNULL(BNK.KOD, '') AS KOD, ISNULL(BNK.ADI, '') AS BANKAADI " +
                                                    "FROM [" + bhDb + "]..[" + firma + Donem + "TBLBANKAHAREKETLERI] AS HR WITH (NOLOCK) " +
                                                    "LEFT JOIN [" + bhDb + "]..[" + firma + "TBLBANKALAR] AS BNK WITH (NOLOCK) ON BNK.IND = HR.BANKANO " +
                                                    "WHERE ISNULL(HR.FORZA, 0) = 0 AND ISNULL(HR.IZAHAT, 0) NOT IN (83, 84, 126) AND HR.TARIH >= '" + bhTarih + "' AND (ISNULL(HR.BORC, 0) <> 0 OR ISNULL(HR.ALACAK, 0) <> 0) " +
                                                    "ORDER BY HR.TARIH, HR.IND";
                                                DataTable dtBankaHrk = SqlIslemleri.VerileriTabloyaDoldur(bankaHrkSql);
                                                ForzaApiAktarim bankaHrkAktarimci = ApiAktarimciOlustur();
                                                ApiAktarimSonuc bankaHrkSonuc = CalistirApiGorevi(() => bankaHrkAktarimci.BankaHareketAktar(dtBankaHrk, ind =>
                                                {
                                                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + bhDb + "]..[" + firma + Donem + "TBLBANKAHAREKETLERI] SET FORZA = 1 WHERE IND = " + ind);
                                                }));
                                                ApiAdimSonucu("Banka Hareketleri", "Banka Hareketleri", bankaHrkSonuc);
                                                WriteLog("Banka Hareketleri API Aktarim Bitti.", "BankaHareketLog");
                                                break;
                                            }
                                            __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "' OR [Name]='" + comboBox5.Text + "'");
                                            switch (__firmaind)
                                            {
                                                case "":
                                                    __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                                    break;
                                                default:
                                                    break;
                                            }
                                            SqlIslemleri.InsertUpdateDeleteYap("use " + comboBox2.Text + " IF COL_LENGTH('" + firma + Donem + "TBLBANKAGENELHAREKET', 'FORZA') IS  NULL BEGIN ALTER TABLE " + firma + Donem + "TBLBANKAGENELHAREKET ADD FORZA BIT     END");
                                            WriteLog("Banka Hareketleri Aktarim Başladi.", "BankaHareketLog");
                                            label8.Text = "Banka Hareketleri Aktariliyor.";
                                            __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches where Status=1");
                                            __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where Status=1");
                                            __userind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Users where Status=1");
                                            __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=6  AND ShortName LIKE 'BaGelir'");
                                            __caridevircikis = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=6 AND  ShortName LIKE 'Gider'");

                                            BankaHareket(firma, Donem);
                                            label8.Refresh();
                                            WriteLog("Banka Hareketleri Aktarim Bitti.", "BankaHareketLog");
                                        }
                                        break;


                                    case "Çek Devir":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Cek Devir API Aktarim Basladi.", "CariEvrakDevirBelgesi");
                                                label8.Text = "Çek Devir (API) Aktarılıyor...";
                                                label8.Refresh();
                                                string ckDb = (comboBox2.Text ?? "").Trim();
                                                DateTime ckTarih = Convert.ToDateTime(this.dateTimePicker1.Value);
                                                string ckSql =
                                                    "SELECT CAR.FIRMAADI, CEK.KESIDEEDEN, HR.IND, HR.TARIH, HRK.VADE, CAR.FIRMAKODU, BAN.KOD, " +
                                                    "HRK.TUTAR, ISNULL(NULLIF(HR.KUR,0), HRK.KUR) AS KUR, " +
                                                    "ISNULL(NULLIF(HR.PARABIRIMI,''), HRK.PARABIRIMI) AS PARABIRIMI, " +
                                                    "CEK.BANKAHESAPNO, CEK.KESIDEYERI, CEK.BELGENO, CEK.TAKIPNO " +
                                                    "FROM [" + ckDb + "]..[" + firma + Donem + "TBLCARGIRBASLIK] AS HR WITH (NOLOCK) " +
                                                    "LEFT JOIN [" + ckDb + "]..[" + firma + Donem + "TBLCARGIRHAREKET] AS HRK WITH (NOLOCK) ON HR.IND=HRK.EVRAKNO " +
                                                    "LEFT JOIN [" + ckDb + "]..[" + firma + "TBLCARI] AS CAR WITH (NOLOCK) ON CAR.IND=HR.FIRMANO " +
                                                    "LEFT JOIN [" + ckDb + "]..[" + firma + "TBLBANKALAR] AS BAN WITH (NOLOCK) ON BAN.IND=HRK.BANKANO " +
                                                    "LEFT JOIN [" + ckDb + "]..[" + firma + Donem + "TBLCEKGIRIS] AS CEK WITH (NOLOCK) ON CEK.IND=HRK.BELGELINK " +
                                                    "WHERE ISNULL(HR.IPTAL, 0)=0 AND HRK.IZAHAT=2 AND HRK.STATUS=1";
                                                DataTable dtCek = SqlIslemleri.VerileriTabloyaDoldur(ckSql);
                                                ForzaApiAktarim cekAktarimci = ApiAktarimciOlustur();
                                                ApiAktarimSonuc cekSonuc = CalistirApiGorevi(() => cekAktarimci.EvrakDevirAktar(dtCek, 2, ckTarih, "Çek Devir"));
                                                ApiAdimSonucu("Çek Devir", "Çek Devir", cekSonuc);
                                                WriteLog("Cek Devir API Aktarim Bitti.", "CariEvrakDevirBelgesi");
                                                break;
                                            }
                                            if (__cekdurum == "0")
                                            {

                                                WriteLog("Cek Devir Aktarim Başladi.", "CariEvrakDevirBelgesi");
                                                __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "' OR [Name]='" + comboBox5.Text + "'");
                                                switch (__firmaind)
                                                {
                                                    case "":
                                                        __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                                        break;
                                                    default:
                                                        break;
                                                }
                                                label8.Text = "Cek Devir Aktariliyor.";
                                                label8.Refresh();
                                                __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches where Status=1");
                                                __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where Status=1");
                                                __userind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Users where Status=1");
                                                __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=4  AND ShortName LIKE 'EvrDevGir'");
                                                CariBelgeDevir(firma, Donem, "2");
                                                WriteLog("Cek Devir Aktarim Bitti.", "CariEvrakDevirBelgesi");
                                            }
                                        }
                                        break;
                                    case "Senet Devir":

                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Senet Devir API Aktarim Basladi.", "CariEvrakDevirBelgesi");
                                                label8.Text = "Senet Devir (API) Aktarılıyor...";
                                                label8.Refresh();
                                                string snDb = (comboBox2.Text ?? "").Trim();
                                                DateTime snTarih = Convert.ToDateTime(this.dateTimePicker1.Value);
                                                string snSql =
                                                    "SELECT CAR.FIRMAADI, CEK.KESIDEEDEN, HR.IND, HR.TARIH, HRK.VADE, CAR.FIRMAKODU, 'SENET' AS KOD, " +
                                                    "HRK.TUTAR, ISNULL(NULLIF(HR.KUR,0), HRK.KUR) AS KUR, " +
                                                    "ISNULL(NULLIF(HR.PARABIRIMI,''), HRK.PARABIRIMI) AS PARABIRIMI, " +
                                                    "'' AS BANKAHESAPNO, CEK.SEHIR AS KESIDEYERI, CEK.BELGENO, CEK.TAKIPNO " +
                                                    "FROM [" + snDb + "]..[" + firma + Donem + "TBLCARGIRBASLIK] AS HR WITH (NOLOCK) " +
                                                    "LEFT JOIN [" + snDb + "]..[" + firma + Donem + "TBLCARGIRHAREKET] AS HRK WITH (NOLOCK) ON HR.IND=HRK.EVRAKNO " +
                                                    "LEFT JOIN [" + snDb + "]..[" + firma + "TBLCARI] AS CAR WITH (NOLOCK) ON CAR.IND=HR.FIRMANO " +
                                                    "LEFT JOIN [" + snDb + "]..[" + firma + "TBLBANKALAR] AS BAN WITH (NOLOCK) ON BAN.IND=HRK.BANKANO " +
                                                    "LEFT JOIN [" + snDb + "]..[" + firma + Donem + "TBLSENETGIRIS] AS CEK WITH (NOLOCK) ON CEK.IND=HRK.BELGELINK " +
                                                    "WHERE ISNULL(HR.IPTAL, 0)=0 AND HRK.IZAHAT=3 AND HRK.STATUS=8";
                                                DataTable dtSenet = SqlIslemleri.VerileriTabloyaDoldur(snSql);
                                                ForzaApiAktarim senetAktarimci = ApiAktarimciOlustur();
                                                ApiAktarimSonuc senetSonuc = CalistirApiGorevi(() => senetAktarimci.EvrakDevirAktar(dtSenet, 3, snTarih, "Senet Devir"));
                                                ApiAdimSonucu("Senet Devir", "Senet Devir", senetSonuc);
                                                WriteLog("Senet Devir API Aktarim Bitti.", "CariEvrakDevirBelgesi");
                                                break;
                                            }
                                            if (__cekdurum == "0")
                                            {


                                                WriteLog("Senet Devir Aktarim Başladi.", "CariEvrakDevirBelgesi");
                                                __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "' OR [Name]='" + comboBox5.Text + "'");
                                                switch (__firmaind)
                                                {
                                                    case "":
                                                        __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                                        break;
                                                    default:
                                                        break;
                                                }
                                                label8.Text = "Senet Devir Aktariliyor.";
                                                label8.Refresh();
                                                __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches where Status=1");
                                                __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where Status=1");
                                                __userind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Users where Status=1");
                                                __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=4  AND ShortName LIKE 'EvrDevGir'");
                                                CariBelgeDevir(firma, Donem, "3");
                                                WriteLog("Senet Devir Aktarim Bitti.", "CariEvrakDevirBelgesi");
                                            }
                                        }
                                        break;

                                    case "Visa Devir":
                                        if (checkedListBox1.GetItemChecked(i) == true)
                                        {
                                            if (servisAktarimi)
                                            {
                                                WriteLog("Visa Devir API Aktarim Basladi.", "VisaDevirLog");
                                                string vsDb = (comboBox2.Text ?? "").Trim();
                                                DateTime vsTarih = Convert.ToDateTime(this.dateTimePicker1.Value);
                                                string vsTarihStr = vsTarih.ToString("yyyy-MM-dd");
                                                SqlIslemleri.InsertUpdateDeleteYap("USE [" + vsDb + "] IF OBJECT_ID('" + firma + Donem + "TBLCARGIRHAREKET', 'U') IS NOT NULL AND COL_LENGTH('" + firma + Donem + "TBLCARGIRHAREKET', 'FORZA') IS NULL ALTER TABLE [" + firma + Donem + "TBLCARGIRHAREKET] ADD FORZA BIT");
                                                string visaSql =
                                                    "SELECT HR.IND, B.TARIH, HR.VADE, ISNULL(HR.TUTAR, 0) AS TUTAR, " +
                                                    "ISNULL(HR.PARABIRIMI, 'TL') AS PARABIRIMI, ISNULL(NULLIF(HR.KUR, 0), 1) AS KUR, " +
                                                    "ISNULL(HR.BELGENO, '') AS BELGENO, ISNULL(CAR.FIRMAKODU, '') AS FIRMAKODU, ISNULL(CAR.FIRMAADI, '') AS FIRMAADI, " +
                                                    "ISNULL(BNK.KOD, '') AS KOD, ISNULL(BNK.KOD, '') AS BANKAKODU, ISNULL(HR.ACIKLAMA, '') AS ACIKLAMA " +
                                                    "FROM [" + vsDb + "]..[" + firma + Donem + "TBLCARGIRHAREKET] AS HR WITH (NOLOCK) " +
                                                    "LEFT JOIN [" + vsDb + "]..[" + firma + Donem + "TBLCARGIRBASLIK] AS B WITH (NOLOCK) ON B.IND = HR.EVRAKNO " +
                                                    "LEFT JOIN [" + vsDb + "]..[" + firma + "TBLCARI] AS CAR WITH (NOLOCK) ON CAR.IND = B.FIRMANO " +
                                                    "LEFT JOIN [" + vsDb + "]..[" + firma + "TBLBANKALAR] AS BNK WITH (NOLOCK) ON BNK.IND = HR.BANKANO " +
                                                    "WHERE HR.IZAHAT IN (4, 13) AND ISNULL(B.IPTAL, 0) = 0 AND ISNULL(HR.FORZA, 0) = 0 AND HR.VADE >= '" + vsTarihStr + "' " +
                                                    "ORDER BY HR.VADE, HR.IND";
                                                DataTable dtVisa = SqlIslemleri.VerileriTabloyaDoldur(visaSql);
                                                ForzaApiAktarim visaAktarimci = ApiAktarimciOlustur();
                                                ApiAktarimSonuc visaSonuc = CalistirApiGorevi(() => visaAktarimci.EvrakDevirAktar(dtVisa, 4, vsTarih, "Visa Devir"));
                                                if (visaSonuc.Basarili > 0)
                                                {
                                                    SqlIslemleri.InsertUpdateDeleteYap("UPDATE [" + vsDb + "]..[" + firma + Donem + "TBLCARGIRHAREKET] SET FORZA = 1 WHERE IZAHAT IN (4, 13) AND ISNULL(FORZA, 0) = 0 AND VADE >= '" + vsTarihStr + "'");
                                                }
                                                ApiAdimSonucu("Visa Devir", "Visa Devir", visaSonuc);
                                                WriteLog("Visa Devir API Aktarim Bitti.", "VisaDevirLog");
                                                break;
                                            }

                                            if (__cekdurum == "0")
                                            {

                                                WriteLog("Visa Devir Aktarim Başladi.", "CariEvrakDevirBelgesi");
                                                __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "' OR [Name]='" + comboBox5.Text + "'");
                                                switch (__firmaind)
                                                {
                                                    case "":
                                                        __firmaind = SqlIslemleri.TekVeriOku("SELECT Max(Id) FROM " + comboBox1.Text + "..[Businesses] WHERE  [Code]='" + comboBox5.Text + "'");
                                                        break;
                                                    default:
                                                        break;
                                                }
                                                label8.Text = "Visa Devir Aktariliyor.";
                                                __subeind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Branches where Status=1");
                                                __kasaind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Cashiers where Status=1");
                                                __userind = SqlIslemleri.TekVeriOku("SELECT MIN(Id) FROM " + comboBox1.Text + "..Users where Status=1");
                                                __caridevirgiris = SqlIslemleri.TekVeriOku("SELECT Id FROM " + comboBox1.Text + "..DocumentTypes where JoinType=4  AND ShortName LIKE 'EvrDevGir'");
                                                CariBelgeDevir(firma, Donem, "4");
                                                label8.Refresh();
                                                WriteLog("Visa Devir Aktarim Bitti.", "CariEvrakDevirBelgesi");
                                            }
                                        }
                                        break;
                                    default:
                                        break;
                                }

                                if (_hataliAdimlar.Count == oncekiHata)
                                {
                                    LogEkle(string.Format("✔ [{0}] aktarımı başarıyla tamamlandı.", seciliAdim), Color.FromArgb(22, 101, 52), true);
                                    _basariliAdimlar.Add(seciliAdim);
                                }
                                else
                                {
                                    LogEkle(string.Format("⚠️ [{0}] adımı sırasında hata oluştu! (Kaldığı Adım: {0})", seciliAdim), Color.FromArgb(220, 38, 38), true);
                                }
                            }
                            catch (Exception exCase)
                            {
                                HataKaydet(exCase, seciliAdim + "Log");
                                LogEkle(string.Format("⛔ [{0}] ADIMINDA HATA! Kaldığı check: [{0}] - {1}", seciliAdim, exCase.Message), Color.FromArgb(220, 38, 38), true);
                            }
                            finally
                            {
                                if (islenenSayisi <= progressBar1.Maximum)
                                    progressBar1.Value = islenenSayisi;
                                progressBar1.Refresh();
                                Application.DoEvents();
                            }

                            WriteLog("FirmaAktarim Bitti:" + value, "FirmaAktarim");
                        }

                    }

                }
                LogEkle("═════════════════════════════════════════════════════════════", Color.FromArgb(30, 41, 59));
                if (_hataliAdimlar.Count > 0)
                {
                    string ozet = "Aktarım tamamlandı fakat HATA ALAN CHECK(LER) var!\r\nKaldığı / Hata Veren Adımlar:\r\n• " + string.Join("\r\n• ", _hataliAdimlar);
                    LogEkle(string.Format("⚠️ AKTARIM BİTTİ (UYARI): {0} başarılı, {1} hatalı check.", _basariliAdimlar.Count, _hataliAdimlar.Count), Color.FromArgb(220, 38, 38), true);
                    LogEkle("⛔ HATA ALAN CHECK'LER (Kaldığı Adımlar): " + string.Join(", ", _hataliAdimlar), Color.FromArgb(220, 38, 38), true);
                    label8.Text = "Hata Oluştu! Kaldığı Adım: " + _hataliAdimlar[0];
                    label8.ForeColor = Color.Red;
                    label8.Refresh();
                    if (lblKpiDurum != null)
                    {
                        lblKpiDurum.Text = "Hata Var!";
                        lblKpiDurum.ForeColor = Color.FromArgb(220, 38, 38);
                        lblKpiDurum.Refresh();
                    }
                    if (!_otomatikAktarimModu) MessageBox.Show(ozet, "Aktarım Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    LogEkle(string.Format("🎉 TÜM SEÇİLİ AKTARIMLAR BAŞARIYLA TAMAMLANDI! ({0} check)", _basariliAdimlar.Count), Color.FromArgb(22, 101, 52), true);

                    // Otomatik Forza Redis Önbellek Temizleme
                    try
                    {
                        string redisMsg;
                        if (RedisYardimcisi.FlushAll(out redisMsg))
                        {
                            LogEkle(redisMsg, Color.FromArgb(180, 83, 9), true);
                        }
                    }
                    catch { }
                    label8.Text = "Tüm Aktarımlar Başarıyla Tamamlandı.";
                    label8.ForeColor = Color.Green;
                    label8.Refresh();
                    if (lblKpiDurum != null)
                    {
                        lblKpiDurum.Text = "Tamamlandı";
                        lblKpiDurum.ForeColor = Color.FromArgb(22, 101, 52);
                        lblKpiDurum.Refresh();
                    }
                    label2.Text = "Durum: Başarıyla Tamamlandı.";
                    label2.ForeColor = Color.FromArgb(71, 85, 105);
                    DialogResult mutabakatSorusu = _otomatikAktarimModu ? DialogResult.No : MessageBox.Show(
                       "Tüm veriler başarıyla aktarıldı.\r\n\r\nAktarılan verilerin (Cari, Stok, Banka, Kasa Bakiyeleri ve Belgeler) Vega ile Forza arasında mutabakat kontrolünü ve raporunu şimdi çalıştırmak ister misiniz?",
                       "Aktarım Tamamlandı - Mutabakat Kontrolü",
                       MessageBoxButtons.YesNo,
                       MessageBoxIcon.Question);

                    if (mutabakatSorusu == DialogResult.Yes)
                    {
                        tabControl1.SelectedTab = tabKontrol;
                        HighlightNavButton(btnNavKontrol);
                        if (lblHeaderBreadcrumb != null)
                            lblHeaderBreadcrumb.Text = "🏠 Ana Sayfa  ›  📊 Mutabakat & Kontrol Raporu";
                        btnKontrolCalistir_Click(this, EventArgs.Empty);
                    }
                }

            }


            catch (Exception ex)
            {

                HataKaydet(ex, "SerVisHataLog");
                LogEkle("⛔ KRİTİK GENEL HATA! Kaldığı yer: [" + (string.IsNullOrEmpty(_aktifAdim) ? "Genel" : _aktifAdim) + "]", Color.FromArgb(185, 28, 28), true);
                LogEkle("   Detay: " + ex.Message, Color.FromArgb(185, 28, 28));
                MessageBox.Show("Aktarım sırasında kritik bir hata oluştu!\r\nKaldığı yer: [" + _aktifAdim + "]\r\n\r\n" + ex.Message, "Kritik Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);

            }
        }
        public class response
        {
            public bool success { get; set; }
            public int id { get; set; }
            public string message { get; set; }
            public string errorMessage { get; set; }
            public List<string> faultyParameters { get; set; }
            public int statusCode { get; set; }
            public string statusCodeMessage { get; set; }
            public object datas { get; set; }
        }

        private void button6_Click(object sender, EventArgs e)
        {

            switch (label1.Text)
            {
                case "Token":
                    MessageBox.Show("Lütfen Token Aliniz.", "Token", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;


                default:

                    break;
            }


            try
            {

                string _sqlkodu;
                DataTable _kasavericek = SqlIslemleri.VerileriTabloyaDoldur("select IND,IND AS KASANO,ACIKLAMA AS OZELKOD1 FROM  " + firma + "TBLPOSMAGAZA WHERE ACIKLAMA='" + comboBox1.Text + "'");
                string jsonString = JsonConvert.SerializeObject(_kasavericek);
                jsonString = jsonString.ToString();
                jsonString = "{" + (char)34 + "KasaNo" + (char)34 + ":" + jsonString.ToString() + "}";

                TrendyolProduct.NcrKasaClals.NcrKasaRoot NcrKasaRootClass = JsonConvert.DeserializeObject<TrendyolProduct.NcrKasaClals.NcrKasaRoot>(jsonString);

                for (int i = 0; i < NcrKasaRootClass.KasaNo.Count; i++)
                {




                    /*                __stringJSON = __stringJSON.Substring(1, __stringJSON.Length-2);               */
                    _Link = ConfigurationManager.AppSettings.Get("WebServis");
                    _Link = _Link.ToString() + "/api/Product/send?Code=" + NcrKasaRootClass.KasaNo[i].KASANO.ToString() + "&SendAll=true";
                    WriteLog(_Link, "NcrLog");
                    WriteLog(__stringJSON, "NcrLog");
                    var clienthttp = new HttpClient();
                    clienthttp.DefaultRequestHeaders.Add("Authorization", "Bearer " + _token + "");
                    clienthttp.BaseAddress = new Uri(_Link);
                    var contenttest = new StringContent("", Encoding.UTF8, "application/json");
                    var res = clienthttp.PostAsync("", contenttest).Result;
                    var result2 = res.Content.ReadAsStringAsync().Result;
                    response test = JsonConvert.DeserializeObject<response>(result2);
                    WriteLog(result2.ToString(), "NcrLogVeri");
                    switch (test.statusCode)
                    {
                        case 0:

                            WriteLog(this.label3.Text, "NcrLog");
                            WriteLog(test.statusCodeMessage, "NcrLog");
                            WriteLog(__stringJSON, "NcrLog");
                            label2.Text = test.errorMessage;

                            break;
                        default:
                            WriteLog(this.label3.Text, "NcrHata");
                            WriteLog(__stringJSON, "NcrHata");

                            for (int z = 0; z < test.faultyParameters.Count(); z++)
                            {
                                _hatakodu = _hatakodu + test.faultyParameters[z].ToString();
                            }
                            WriteLog(_hatakodu, "NcrHata");
                            label2.Text = _hatakodu;
                            break;
                    }
                }



                MessageBox.Show("Stoklar Kasaya Gönderildi.");
            }

            catch (Exception ex)
            {

                WriteLog(ex.ToString(), "NcrLog");
                HataKaydet(ex);
            }
        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void comboBox4_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void button1_Click_1(object sender, EventArgs e)
        {

            DataTable dt1 = SqlIslemleri.VerileriTabloyaDoldur("USE " + this.comboBox2.Text + " SELECT  HR.KOD+'|'+CAST(DONEM.DONEM AS nvarchar(100)) AS ACIKLAMA,DONEM.IND  FROM TBLFIRMA AS HR  LEFT JOIN TBLDONEM AS DONEM ON DONEM.FIND=HR.IND ORDER BY KOD");
            VeriBaglayici.ComboBoxDoldur(comboBox3, dt1, "ACIKLAMA", "IND");
            YukleMutabakatFirmaVeDonemleri(false);

        }

        private void btnForzaBayrakSifirla_Click(object sender, EventArgs e)
        {
            try
            {
                string vegaDb = (this.comboBox2.Text ?? "").Trim();
                if (string.IsNullOrEmpty(vegaDb))
                {
                    LogEkle("⚠️ Lütfen önce Vega / Arctos veritabanını seçiniz.", Color.FromArgb(220, 38, 38), true);
                    return;
                }

                if (string.IsNullOrEmpty(this.comboBox3.Text) || !this.comboBox3.Text.Contains("|"))
                {
                    LogEkle("⚠️ Lütfen aktif firma ve dönemi seçiniz (Örn: FIRMA|DONEM). Liste boşsa önce 'Firma Seç' butonuna tıklayınız.", Color.FromArgb(220, 38, 38), true);
                    return;
                }

                string[] words = this.comboBox3.Text.Split('|');
                string firmaKodu = words[0].Trim();
                string donemKodu = words.Length > 1 ? words[1].Trim() : "";

                // Firma ve dönem IND'lerini tespit et
                string firmaInd = SqlIslemleri.TekVeriOku(string.Format("SELECT IND FROM [{0}]..[TBLFIRMA] WITH (NOLOCK) WHERE KOD='{1}'", vegaDb, firmaKodu));
                if (string.IsNullOrEmpty(firmaInd))
                {
                    LogEkle(string.Format("❌ '{0}' kodlu firma veritabanında ({1}) bulunamadı.", firmaKodu, vegaDb), Color.Red, true);
                    return;
                }

                string donemInd = SqlIslemleri.TekVeriOku(string.Format("SELECT IND FROM [{0}]..[TBLDONEM] WITH (NOLOCK) WHERE FIND='{1}' AND DONEM='{2}'", vegaDb, firmaInd, donemKodu));
                if (string.IsNullOrEmpty(donemInd))
                {
                    LogEkle(string.Format("❌ '{0}' kodlu dönem veritabanında ({1}) bulunamadı.", donemKodu, vegaDb), Color.Red, true);
                    return;
                }

                string firmaPrefix = "F0" + firmaInd;
                string donemPrefix = donemInd.Length == 1 ? ("D000" + donemInd) : ("D00" + donemInd);
                string tabloOnEk = firmaPrefix + donemPrefix;

                // Kullanıcının belirttiği ve aktarımda kullanılan 14 adet başlık/hareket tablosu
                string[] tablolar = new string[]
                {
                "TBLSATFATBASLIK",       // Satış Faturaları
                "TBLALFATBASLIK",        // Alış Faturaları
                "TBLSATIRSBASLIK",       // Satış İrsaliyeleri
                "TBLALIRSBASLIK",        // Alış İrsaliyeleri
                "TBLSTKCIKBASLIK",       // Stok Çıkış Evrakları
                "TBLSTKGIRBASLIK",       // Stok Giriş Evrakları
                "TBLCARIHAREKETLERI",    // Cari Hareketleri
                "TBLALSIPBASLIK",        // Alınan / Alış Siparişleri
                "TBLVERSIPBASLIK",       // Verilen Siparişler
                "TBLSAYIMCIKISBASLIK",   // Sayım Çıkışları
                "TBLSAYIMGIRISBASLIK",   // Sayım Girişleri
                "TBLSBASLIK",            // Servis / Sipariş Başlık
                "TBLCARGIRHAREKET",      // Cari Giriş Hareketleri
                "TBLCARGIRBASLIK",       // Cari Giriş Başlık
                "TBLCARCIKBASLIK",       // Cari Çıkış Başlık
                "TBLCARGIRIADEBASLIK",   // Cari Giriş İade Başlık
                "TBLCARCIKIADEBASLIK",   // Cari Çıkış İade Başlık
                "TBLBANKGIRBASLIK",      // Havale Giriş Başlık
                "TBLBANKCIKBASLIK",      // Havale Çıkış Başlık
                "TBLBANKAHAREKETLERI",   // Banka Hareketleri
                "TBLBANKAGENELHAREKET",  // Banka Genel Hareketleri
                "TBLKASA",               // Kasa Hareketleri
                "TBLPROFATBASLIK",       // Proforma Faturalar
                "TBLDEPOHARBASLIK"       // Depo Hareket Fişleri
                };

                Cursor.Current = Cursors.WaitCursor;
                LogEkle("═════════════════════════════════════════════════════════════", Color.FromArgb(30, 41, 59));
                LogEkle(string.Format("🔄 FORZA=0 SIFIRLAMA İŞLEMİ (SESSİZ / KİLİTSİZ): [{0}] ({1} - {2})", tabloOnEk, firmaKodu, donemKodu), Color.FromArgb(180, 83, 9), true);
                LogEkle(string.Format("🗄️ Veritabanı: [{0}]", vegaDb), Color.FromArgb(71, 85, 105));

                int basariliTabloSayisi = 0;
                int toplamSifirlananKayit = 0;

                foreach (string tabloAdi in tablolar)
                {
                    string tamTabloAdi = tabloOnEk + tabloAdi;
                    try
                    {
                        // 1. Tablonun var olup olmadığını kontrol et (NOLOCK ile)
                        string varMi = SqlIslemleri.TekVeriOku(string.Format("SELECT COUNT(*) FROM [{0}].sys.tables WITH (NOLOCK) WHERE name = '{1}'", vegaDb, tamTabloAdi));
                        if (varMi == "0" || string.IsNullOrEmpty(varMi))
                        {
                            LogEkle(string.Format("  ⚪ {0}: Tablo veritabanında mevcut değil, atlandı.", tamTabloAdi), Color.FromArgb(148, 163, 184));
                            continue;
                        }

                        // 2. FORZA kolonunun var olup olmadığını kontrol et, yoksa ekle (kısa timeout ile)
                        string kolonVarMi = SqlIslemleri.TekVeriOku(string.Format("SELECT COUNT(*) FROM [{0}].sys.columns WITH (NOLOCK) WHERE object_id = OBJECT_ID('[{0}]..[{1}]') AND name = 'FORZA'", vegaDb, tamTabloAdi));
                        if (kolonVarMi == "0" || string.IsNullOrEmpty(kolonVarMi))
                        {
                            SqlIslemleri.InsertUpdateDeleteYap(string.Format("USE [{0}]; SET LOCK_TIMEOUT 3000; ALTER TABLE [{1}] ADD FORZA BIT DEFAULT 0;", vegaDb, tamTabloAdi));
                            LogEkle(string.Format("  ➕ {0}: FORZA kolonu eklendi.", tamTabloAdi), Color.FromArgb(59, 130, 246));
                        }

                        // 3. Mevcut FORZA=1 veya ISNULL olan kaç kayıt var? (NOLOCK)
                        string etkilenenStr = SqlIslemleri.TekVeriOku(string.Format("SELECT COUNT(*) FROM [{0}]..[{1}] WITH (NOLOCK) WHERE ISNULL(FORZA, 0) <> 0", vegaDb, tamTabloAdi));
                        int etkilenenSayi = 0;
                        int.TryParse(etkilenenStr, out etkilenenSayi);

                        // 4. FORZA=0 yap (ROWLOCK ve kısa LOCK_TIMEOUT ile kilitlenmeyi önle)
                        SqlIslemleri.InsertUpdateDeleteYap(string.Format("USE [{0}]; SET LOCK_TIMEOUT 5000; UPDATE [{1}] WITH (ROWLOCK) SET FORZA = 0 WHERE ISNULL(FORZA, 0) <> 0;", vegaDb, tamTabloAdi));

                        basariliTabloSayisi++;
                        toplamSifirlananKayit += etkilenenSayi;

                        LogEkle(string.Format("  ✔ {0}: FORZA = 0 yapıldı ({1} kayıt sıfırlandı).", tamTabloAdi, etkilenenSayi), Color.FromArgb(22, 101, 52));
                    }
                    catch (Exception exTablo)
                    {
                        LogEkle(string.Format("  ❌ {0} tablosunda hata: {1}", tamTabloAdi, exTablo.Message), Color.FromArgb(220, 38, 38));
                    }
                }

                Cursor.Current = Cursors.Default;
                LogEkle("─────────────────────────────────────────────────────────────", Color.FromArgb(30, 41, 59));
                LogEkle(string.Format("🎉 SIFIRLAMA TAMAMLANDI! {0} tabloda toplam {1} kaydın FORZA bayrağı sıfırlandı (FORZA = 0).", basariliTabloSayisi, toplamSifirlananKayit), Color.FromArgb(22, 101, 52), true);
            }
            catch (Exception ex)
            {
                Cursor.Current = Cursors.Default;
                LogEkle("❌ FORZA=0 sıfırlama işlemi sırasında hata: " + ex.Message, Color.FromArgb(220, 38, 38), true);
                MessageBox.Show("İşlem sırasında bir hata oluştu:\r\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void GuncelleSeciliBilgisi()
        {
            try
            {
                if (this.IsDisposed) return;
                if (this.InvokeRequired)
                {
                    this.BeginInvoke((Action)GuncelleSeciliBilgisi);
                    return;
                }

                int secili = checkedListBox1.CheckedItems.Count;
                int toplam = checkedListBox1.Items.Count;

                // 1. Grup Başlığı Label'ı
                if (label8 != null)
                {
                    label8.Text = string.Format("Aktarım Seçenekleri ({0} / {1} Seçili)", secili, toplam);
                    label8.ForeColor = secili > 0 ? Color.FromArgb(16, 185, 129) : Color.FromArgb(100, 116, 139);
                    label8.Refresh();
                }

                // 2. Üst KPI Kartı: "SEÇİLİ MODÜLLER" (lblKpiModulSayisi)
                if (lblKpiModulSayisi != null)
                {
                    lblKpiModulSayisi.Text = string.Format("{0} / {1}", secili, toplam);
                    lblKpiModulSayisi.ForeColor = secili > 0 ? Color.FromArgb(139, 92, 246) : Color.FromArgb(30, 41, 59);
                    lblKpiModulSayisi.Refresh();
                }
            }
            catch { }
        }

        private void button5_Click_1(object sender, EventArgs e)
        {
            for (int i = 0; i < checkedListBox1.Items.Count; i++)
            {
                checkedListBox1.SetItemChecked(i, false);
            }
            GuncelleSeciliBilgisi();
        }

        private void button3_Click_1(object sender, EventArgs e)
        {
            for (int i = 0; i < checkedListBox1.Items.Count; i++)
            {
                checkedListBox1.SetItemChecked(i, true);
            }
            GuncelleSeciliBilgisi();
        }

        private void button6_Click_1(object sender, EventArgs e)
        {

            if (rbAktarimServis != null && rbAktarimServis.Checked) { ApiFirmalariYukle(true); return; }

            DataTable dt1 = SqlIslemleri.VerileriTabloyaDoldur("USE " + this.comboBox1.Text + " select Code AS ACIKLAMA,Id AS IND from Businesses");
            VeriBaglayici.ComboBoxDoldur(comboBox5, dt1, "ACIKLAMA", "IND");
            YukleMutabakatFirmaVeDonemleri(false);

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void label8_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {

        }




        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void comboBox5_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void checkBox2_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void label6_Click(object sender, EventArgs e)
        {

        }

        private void checkedListBox1_Click(object sender, EventArgs e)
        {
            try { this.BeginInvoke((Action)GuncelleSeciliBilgisi); } catch { }
        }

        private void checkedListBox1_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            try
            {
                int anlikSecili = checkedListBox1.CheckedItems.Count;
                if (e.CurrentValue == CheckState.Unchecked && e.NewValue == CheckState.Checked)
                    anlikSecili++;
                else if (e.CurrentValue == CheckState.Checked && e.NewValue == CheckState.Unchecked)
                    anlikSecili = Math.Max(0, anlikSecili - 1);

                if (lblKpiModulSayisi != null)
                {
                    lblKpiModulSayisi.Text = string.Format("{0} / {1}", anlikSecili, checkedListBox1.Items.Count);
                    lblKpiModulSayisi.ForeColor = anlikSecili > 0 ? Color.FromArgb(139, 92, 246) : Color.FromArgb(30, 41, 59);
                    lblKpiModulSayisi.Refresh();
                }
                if (label8 != null)
                {
                    label8.Text = string.Format("Aktarım Seçenekleri ({0} / {1} Seçili)", anlikSecili, checkedListBox1.Items.Count);
                    label8.ForeColor = anlikSecili > 0 ? Color.FromArgb(16, 185, 129) : Color.FromArgb(100, 116, 139);
                    label8.Refresh();
                }
            }
            catch { }

            string secilen = checkedListBox1.Items[e.Index].ToString();
            if (secilen == "Stoklar" && e.NewValue == CheckState.Checked)
            {
                MessageBox.Show(
                    "DİKKAT!\r\n\r\n" +
                    "Stoklar aktarımı seçildiğinde Forza'daki TÜM STOKLAR SİLİNECEK " +
                    "ve yeniden aktarılacaktır!",
                    "Stok Aktarımı Uyarısı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }


            if (secilen == "Stoklar" && e.NewValue == CheckState.Checked)
            {
                int index = checkedListBox1.Items.IndexOf("Stoklar  Genel");

                if (index >= 0)
                    checkedListBox1.SetItemCheckState(index, CheckState.Unchecked);
            }

            if (secilen == "Stoklar  Genel" && e.NewValue == CheckState.Checked)
            {
                int index = checkedListBox1.Items.IndexOf("Stoklar");

                if (index >= 0)
                    checkedListBox1.SetItemCheckState(index, CheckState.Unchecked);
            }


            secilen = checkedListBox1.Items[e.Index].ToString();
            if (secilen == "Cariler" && e.NewValue == CheckState.Checked)
            {
                MessageBox.Show(
                    "DİKKAT!\r\n\r\n" +
                    "Cari aktarımı seçildiğinde Forza'daki TÜM CARILER SİLİNECEK " +
                    "ve yeniden aktarılacaktır!",
                    "Cari Aktarımı Uyarısı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }


            if (secilen == "Cariler" && e.NewValue == CheckState.Checked)
            {
                int index = checkedListBox1.Items.IndexOf("Cariler Genel");

                if (index >= 0)
                    checkedListBox1.SetItemCheckState(index, CheckState.Unchecked);
            }

            if (secilen == "Cariler Genel" && e.NewValue == CheckState.Checked)
            {
                int index = checkedListBox1.Items.IndexOf("Cariler");

                if (index >= 0)
                    checkedListBox1.SetItemCheckState(index, CheckState.Unchecked);
            }

            try
            {
                this.BeginInvoke((Action)GuncelleSeciliBilgisi);
            }
            catch { }
        }

        private void checkedListBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            try { this.BeginInvoke((Action)GuncelleSeciliBilgisi); } catch { }
        }

        private void tabAktarim_Click(object sender, EventArgs e)
        {

        }

        #region Mutabakat ve Kontrol Raporu Metotları

        private List<MutabakatSatirModel> _tumMutabakatSonuclari = new List<MutabakatSatirModel>();
        private MutabakatOzetModel _aktifOzet = new MutabakatOzetModel();
        private string _seciliSiralamaKolonu = "";
        private System.Windows.Forms.SortOrder _seciliSiralamaYonu = System.Windows.Forms.SortOrder.None;

        public void YukleMutabakatFirmaVeDonemleri(bool logBilgi = false)
        {
            try
            {
                // 1. Vega / Arctos Firma ve Dönemleri
                string vegaDb = (this.comboBox2.Text ?? "").Trim();
                if (!string.IsNullOrEmpty(vegaDb))
                {
                    string seciliVegaOnceki = cmbKontrolVegaFirma.Text;
                    string sqlVega = "SELECT HR.KOD + '|' + CAST(DONEM.DONEM AS nvarchar(100)) AS ACIKLAMA, DONEM.IND " +
                                     "FROM [" + vegaDb + "]..TBLFIRMA AS HR WITH (NOLOCK) " +
                                     "LEFT JOIN [" + vegaDb + "]..TBLDONEM AS DONEM WITH (NOLOCK) ON DONEM.FIND=HR.IND " +
                                     "WHERE HR.KOD IS NOT NULL AND DONEM.DONEM IS NOT NULL " +
                                     "ORDER BY HR.KOD, DONEM.DONEM DESC";
                    DataTable dtVega = SqlIslemleri.VerileriTabloyaDoldur(sqlVega);
                    if (dtVega != null && dtVega.Rows.Count > 0)
                    {
                        VeriBaglayici.ComboBoxDoldur(cmbKontrolVegaFirma, dtVega, "ACIKLAMA", "IND");

                        string hedefSecim = !string.IsNullOrEmpty(seciliVegaOnceki) ? seciliVegaOnceki : (this.comboBox3.Text ?? "");
                        if (!string.IsNullOrEmpty(hedefSecim))
                        {
                            int foundIdx = cmbKontrolVegaFirma.FindStringExact(hedefSecim);
                            if (foundIdx >= 0)
                                cmbKontrolVegaFirma.SelectedIndex = foundIdx;
                            else if (cmbKontrolVegaFirma.Items.Count > 0)
                                cmbKontrolVegaFirma.SelectedIndex = 0;
                        }
                        else if (cmbKontrolVegaFirma.Items.Count > 0 && cmbKontrolVegaFirma.SelectedIndex < 0)
                        {
                            cmbKontrolVegaFirma.SelectedIndex = 0;
                        }
                    }
                }

                // 2. Forza Firmaları (Businesses)
                string forzaDb = (this.comboBox1.Text ?? "").Trim();
                if (!string.IsNullOrEmpty(forzaDb))
                {
                    string seciliForzaOnceki = cmbKontrolForzaFirma.Text;
                    string sqlForza = "SELECT Code AS ACIKLAMA, CAST(Id AS varchar(50)) AS IND " +
                                      "FROM [" + forzaDb + "]..Businesses WITH (NOLOCK) " +
                                      "WHERE Code IS NOT NULL AND Code <> '' " +
                                      "ORDER BY Code";
                    DataTable dtForza = SqlIslemleri.VerileriTabloyaDoldur(sqlForza);
                    if (dtForza != null && dtForza.Rows.Count > 0)
                    {
                        VeriBaglayici.ComboBoxDoldur(cmbKontrolForzaFirma, dtForza, "ACIKLAMA", "IND");

                        string hedefForza = !string.IsNullOrEmpty(seciliForzaOnceki) ? seciliForzaOnceki : (this.comboBox5.Text ?? "");
                        if (!string.IsNullOrEmpty(hedefForza))
                        {
                            int foundIdx = cmbKontrolForzaFirma.FindStringExact(hedefForza);
                            if (foundIdx >= 0)
                                cmbKontrolForzaFirma.SelectedIndex = foundIdx;
                            else if (cmbKontrolForzaFirma.Items.Count > 0)
                                cmbKontrolForzaFirma.SelectedIndex = 0;
                        }
                        else if (cmbKontrolForzaFirma.Items.Count > 0 && cmbKontrolForzaFirma.SelectedIndex < 0)
                        {
                            cmbKontrolForzaFirma.SelectedIndex = 0;
                        }
                    }
                }

                if (logBilgi)
                {
                    LogEkle("🔄 Mutabakat firma ve dönem listeleri güncellendi.", Color.FromArgb(16, 185, 129), true);
                }
            }
            catch (Exception ex)
            {
                if (logBilgi)
                {
                    LogEkle("⚠️ Mutabakat firma ve dönem listesi alınırken hata: " + ex.Message, Color.FromArgb(220, 38, 38));
                }
            }
        }

        private void btnKontrolFirmaYenile_Click(object sender, EventArgs e)
        {
            YukleMutabakatFirmaVeDonemleri(true);
        }

        private void cmbKontrolVegaFirma_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                if (cmbKontrolVegaFirma.SelectedItem != null && cmbKontrolForzaFirma.Items.Count > 0)
                {
                    string vegaText = cmbKontrolVegaFirma.Text;
                    string firmaKodu = vegaText.Contains("|") ? vegaText.Split('|')[0].Trim() : vegaText.Trim();
                    int foundIdx = cmbKontrolForzaFirma.FindStringExact(firmaKodu);
                    if (foundIdx >= 0)
                    {
                        cmbKontrolForzaFirma.SelectedIndex = foundIdx;
                    }

                    // Dönem yılını tespit edip başlangıç tarihini otomatik 01.01.YYYY yap (örn: 2026 -> 01.01.2026)
                    if (vegaText.Contains("|") && dtpKontrolTarih != null)
                    {
                        string donemStr = vegaText.Split('|')[1].Trim();
                        int yil;
                        if (int.TryParse(donemStr, out yil) && yil >= 2000 && yil <= 2099)
                        {
                            dtpKontrolTarih.Value = new DateTime(yil, 1, 1);
                        }
                    }
                }
            }
            catch { }
        }

        private void btnKontrolCalistir_Click(object sender, EventArgs e)
        {
            try
            {
                btnKontrolCalistir.Enabled = false;
                btnKontrolCalistir.Text = "⏳ Kontrol Ediliyor...";
                Cursor.Current = Cursors.WaitCursor;
                Application.DoEvents();

                string vegaDb = (comboBox2.Text ?? "").Trim();
                string forzaDb = (comboBox1.Text ?? "").Trim();

                if (string.IsNullOrEmpty(vegaDb) || string.IsNullOrEmpty(forzaDb))
                {
                    MessageBox.Show("Lütfen Vega ve Forza veritabanı seçimlerini yapınız.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string vFirma = "";
                string vDonem = "";

                // 1. Önce Mutabakat ekranındaki cmbKontrolVegaFirma'ya bak
                string secilenVegaFirmaDonem = (cmbKontrolVegaFirma.Text ?? "").Trim();
                if (string.IsNullOrEmpty(secilenVegaFirmaDonem))
                {
                    secilenVegaFirmaDonem = (comboBox3.Text ?? "").Trim();
                }

                if (!string.IsNullOrEmpty(secilenVegaFirmaDonem) && secilenVegaFirmaDonem.Contains("|"))
                {
                    string[] w = secilenVegaFirmaDonem.Split('|');
                    string find = SqlIslemleri.TekVeriOku("SELECT IND FROM [" + vegaDb + "]..TBLFIRMA WITH (NOLOCK) WHERE KOD='" + w[0] + "'");
                    if (!string.IsNullOrEmpty(find))
                    {
                        vFirma = "F0" + find;
                        string dind = SqlIslemleri.TekVeriOku("SELECT IND FROM [" + vegaDb + "]..TBLDONEM WITH (NOLOCK) WHERE FIND='" + find + "' AND DONEM='" + w[1] + "'");
                        if (!string.IsNullOrEmpty(dind))
                        {
                            vDonem = dind.Length == 1 ? "D000" + dind : "D00" + dind;
                        }
                    }
                }

                if (string.IsNullOrEmpty(vFirma)) vFirma = firma;
                if (string.IsNullOrEmpty(vDonem)) vDonem = Donem;
                if (string.IsNullOrEmpty(vFirma)) vFirma = "F0101";
                if (string.IsNullOrEmpty(vDonem)) vDonem = "D0001";

                // 2. Forza Firma / Business Id Belirle
                string forzaBusinessId = "";
                if (cmbKontrolForzaFirma.SelectedValue != null)
                {
                    forzaBusinessId = cmbKontrolForzaFirma.SelectedValue.ToString();
                }
                if (string.IsNullOrEmpty(forzaBusinessId) && !string.IsNullOrEmpty(cmbKontrolForzaFirma.Text))
                {
                    string secilenForzaKod = cmbKontrolForzaFirma.Text.Trim();
                    if (secilenForzaKod.Contains("-")) secilenForzaKod = secilenForzaKod.Split('-')[0].Trim();
                    forzaBusinessId = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM [" + forzaDb + "]..Businesses WITH (NOLOCK) WHERE Code='" + secilenForzaKod + "' OR Id='" + secilenForzaKod + "'");
                }
                if (string.IsNullOrEmpty(forzaBusinessId) && !string.IsNullOrEmpty(comboBox5.Text))
                {
                    string secilenForzaKod = comboBox5.Text.Trim();
                    forzaBusinessId = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM [" + forzaDb + "]..Businesses WITH (NOLOCK) WHERE Code='" + secilenForzaKod + "' OR Id='" + secilenForzaKod + "'");
                }

                string baslangicTarih = dtpKontrolTarih.Value.ToString("yyyy-MM-dd");
                int modulIndex = cmbKontrolModul.SelectedIndex;
                if (modulIndex < 0) modulIndex = 0;

                List<MutabakatSatirModel> sonuclar = null;
                string modulAdi = "Genel";

                bool mutabakatApiModu = (rbAktarimServis != null && rbAktarimServis.Checked);
                if (mutabakatApiModu)
                {
                    if (!ForzaApiClient.Instance.IsAuthenticated)
                    {
                        string lUrl = ConfigurationManager.AppSettings.Get("ForzaApiUrl") ?? "";
                        string lUser = ConfigurationManager.AppSettings.Get("ForzaApiUser") ?? "";
                        string lPass = ConfigurationManager.AppSettings.Get("ForzaApiPass") ?? "";
                        if (!string.IsNullOrEmpty(lUrl) && !string.IsNullOrEmpty(lUser))
                            CalistirApiGorevi(() => ForzaApiClient.Instance.Login(lUrl, lUser, lPass));
                    }
                    string apiFirmaSecim = (cmbKontrolForzaFirma != null && !string.IsNullOrEmpty(cmbKontrolForzaFirma.Text)) ? cmbKontrolForzaFirma.Text : (comboBox5 != null ? comboBox5.Text : "");
                    string apiBizId = CalistirApiGorevi(() => ForzaApiMutabakat.ApiBusinessIdBul(ForzaApiClient.Instance, apiFirmaSecim));
                    switch (modulIndex)
                    {
                        case 0:
                            modulAdi = "Cari Bakiyeleri (Forza API)";
                            sonuclar = CalistirApiGorevi(() => ForzaApiMutabakat.CariBakiyeKontroluApi(ForzaApiClient.Instance, vegaDb, vFirma, vDonem, baslangicTarih, apiBizId));
                            break;
                        case 1:
                            modulAdi = "Stok Envanter / Miktarları (Forza API)";
                            sonuclar = CalistirApiGorevi(() => ForzaApiMutabakat.StokMiktarKontroluApi(ForzaApiClient.Instance, vegaDb, vFirma, vDonem, baslangicTarih, apiBizId));
                            break;
                        case 2:
                            modulAdi = "Banka Bakiyeleri (Forza API)";
                            sonuclar = CalistirApiGorevi(() => ForzaApiMutabakat.BankaBakiyeKontroluApi(ForzaApiClient.Instance, vegaDb, vFirma, vDonem, baslangicTarih, apiBizId));
                            break;
                        case 3:
                            modulAdi = "Kasa Bakiyeleri (Forza API)";
                            sonuclar = CalistirApiGorevi(() => ForzaApiMutabakat.KasaBakiyeKontroluApi(ForzaApiClient.Instance, vegaDb, vFirma, vDonem, apiBizId));
                            break;
                        case 4:
                            modulAdi = "Belgeler (Forza API)";
                            sonuclar = CalistirApiGorevi(() => ForzaApiMutabakat.BelgeBazliKontrolApi(ForzaApiClient.Instance, vegaDb, vFirma, vDonem, baslangicTarih, apiBizId));
                            break;
                        default:
                            modulAdi = "Cari Bakiyeleri (Forza API)";
                            sonuclar = CalistirApiGorevi(() => ForzaApiMutabakat.CariBakiyeKontroluApi(ForzaApiClient.Instance, vegaDb, vFirma, vDonem, baslangicTarih, apiBizId));
                            break;
                    }
                }
                else
                {
                    switch (modulIndex)
                    {
                        case 0:
                            modulAdi = "Cari Bakiyeleri";
                            sonuclar = MutabakatKontrolMotoru.CariBakiyeKontrolu(vegaDb, forzaDb, vFirma, vDonem, baslangicTarih, forzaBusinessId);
                            break;
                        case 1:
                            modulAdi = "Stok Envanter / Miktarları";
                            sonuclar = MutabakatKontrolMotoru.StokMiktarKontrolu(vegaDb, forzaDb, vFirma, vDonem, baslangicTarih, forzaBusinessId);
                            break;
                        case 2:
                            modulAdi = "Banka Bakiyeleri";
                            sonuclar = MutabakatKontrolMotoru.BankaBakiyeKontrolu(vegaDb, forzaDb, vFirma, vDonem, baslangicTarih, forzaBusinessId);
                            break;
                        case 3:
                            modulAdi = "Kasa Bakiyeleri";
                            sonuclar = MutabakatKontrolMotoru.KasaBakiyeKontrolu(vegaDb, forzaDb, vFirma, vDonem, forzaBusinessId);
                            break;
                        case 4:
                            modulAdi = "Belgeler (Faturalar & İrsaliyeler)";
                            sonuclar = MutabakatKontrolMotoru.BelgeBazliKontrol(vegaDb, forzaDb, vFirma, vDonem, baslangicTarih, forzaBusinessId);
                            break;
                        default:
                            modulAdi = "Cari Bakiyeleri";
                            sonuclar = MutabakatKontrolMotoru.CariBakiyeKontrolu(vegaDb, forzaDb, vFirma, vDonem, baslangicTarih, forzaBusinessId);
                            break;
                    }
                }

                _tumMutabakatSonuclari = sonuclar ?? new List<MutabakatSatirModel>();
                decimal tolerans = GetAktifFarkToleransi();
                _aktifOzet = MutabakatKontrolMotoru.OzetHesapla(_tumMutabakatSonuclari, modulAdi, tolerans);

                // KPI Kartlarını Güncelle
                lblKpiK1Val.Text = _aktifOzet.ToplamKayit.ToString("N0");
                lblKpiK2Val.Text = _aktifOzet.EslesenSayisi.ToString("N0");
                lblKpiK3Val.Text = _aktifOzet.FarkliSayisi.ToString("N0");
                lblKpiK4Val.Text = _aktifOzet.EksikSayisi.ToString("N0");
                lblKpiK5Val.Text = _aktifOzet.ToplamFark.ToString("N2") + " ₺";

                // Eksik/Tek taraflı kart başlığını ve ipucunu duruma göre dinamik ayarla
                if (_aktifOzet.ForzadaEksikSayisi > 0 && _aktifOzet.VegadaEksikSayisi > 0)
                {
                    lblKpiK4Title.Text = string.Format("EKSİK (F:{0} / V:{1})", _aktifOzet.ForzadaEksikSayisi, _aktifOzet.VegadaEksikSayisi);
                }
                else if (_aktifOzet.VegadaEksikSayisi > 0)
                {
                    lblKpiK4Title.Text = "VEGA'DA EKSİK (⚠️)";
                }
                else
                {
                    lblKpiK4Title.Text = "FORZA'DA EKSİK (⚠️)";
                }

                try
                {
                    ToolTip ttKpi = new ToolTip();
                    string detayTooltip = string.Format("Toplam Tek Taraflı: {0}\r\n• Forza'da Bulunamayan: {1}\r\n• Vega'da Bulunamayan (Sadece Forza'da Var): {2}",
                        _aktifOzet.EksikSayisi, _aktifOzet.ForzadaEksikSayisi, _aktifOzet.VegadaEksikSayisi);
                    ttKpi.SetToolTip(lblKpiK4Val, detayTooltip);
                    ttKpi.SetToolTip(lblKpiK4Title, detayTooltip);
                }
                catch { }

                lblKontrolGridTitle.Text = string.Format("📋 {0} Mutabakat Tablosu (Toplam {1} Kayıt):", modulAdi, _tumMutabakatSonuclari.Count);

                MutabakatGridiniGuncelle();

                LogEkle(string.Format("📊 Mutabakat Kontrolü Tamamlandı: [{0}] Toplam: {1}, Eşleşen: {2}, Farklı: {3}, Eksik: {4}",
                    modulAdi, _aktifOzet.ToplamKayit, _aktifOzet.EslesenSayisi, _aktifOzet.FarkliSayisi, _aktifOzet.EksikSayisi),
                    _aktifOzet.FarkliSayisi > 0 || _aktifOzet.EksikSayisi > 0 ? Color.FromArgb(180, 83, 9) : Color.FromArgb(22, 101, 52));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Mutabakat kontrolü çalıştırılırken bir hata oluştu:\r\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                LogEkle("⛔ Mutabakat kontrolü hatası: " + ex.Message, Color.FromArgb(185, 28, 28));
            }
            finally
            {
                btnKontrolCalistir.Enabled = true;
                btnKontrolCalistir.Text = "🔍 Kontrolü Başlat";
                Cursor.Current = Cursors.Default;
            }
        }

        private void dgvKontrol_ColumnHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            try
            {
                if (e.ColumnIndex < 0 || e.ColumnIndex >= dgvKontrol.Columns.Count) return;

                DataGridViewColumn col = dgvKontrol.Columns[e.ColumnIndex];
                string colName = col.Name;

                if (_seciliSiralamaKolonu == colName)
                {
                    // Tıklanan sütun zaten aktifse yönü tersine çevir: Artan <-> Azalan
                    _seciliSiralamaYonu = (_seciliSiralamaYonu == System.Windows.Forms.SortOrder.Ascending) ? System.Windows.Forms.SortOrder.Descending : System.Windows.Forms.SortOrder.Ascending;
                }
                else
                {
                    _seciliSiralamaKolonu = colName;
                    // Sayısal alanlar (Tutar, Fark) için varsayılan olarak büyükten küçüğe (Azalan) başla
                    if (colName == "colVegaDeger" || colName == "colForzaDeger" || colName == "colFark")
                        _seciliSiralamaYonu = System.Windows.Forms.SortOrder.Descending;
                    else
                        _seciliSiralamaYonu = System.Windows.Forms.SortOrder.Ascending;
                }

                MutabakatGridiniGuncelle();
            }
            catch (Exception ex)
            {
                LogEkle("Sütun sıralama hatası: " + ex.Message, Color.Red);
            }
        }

        private decimal GetAktifFarkToleransi()
        {
            if (cmbFarkTolerans == null) return 1.00m;
            string txt = (cmbFarkTolerans.Text ?? "").Trim();
            if (string.IsNullOrEmpty(txt) || txt.StartsWith("Tüm")) return 0m;

            var match = System.Text.RegularExpressions.Regex.Match(txt, @"[0-9]+([.,][0-9]+)?");
            if (match.Success)
            {
                decimal val;
                string numStr = match.Value.Replace(",", ".");
                if (decimal.TryParse(numStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out val))
                {
                    return val;
                }
            }
            return 1.00m;
        }

        private void cmbFarkTolerans_SelectedIndexChanged(object sender, EventArgs e)
        {
            KpiKartlariniVeGridiGuncelle();
        }

        private void KpiKartlariniVeGridiGuncelle()
        {
            try
            {
                if (_tumMutabakatSonuclari == null) return;
                decimal tolerans = GetAktifFarkToleransi();
                string modulAdi = cmbKontrolModul != null && !string.IsNullOrEmpty(cmbKontrolModul.Text) ? cmbKontrolModul.Text : "Genel";
                _aktifOzet = MutabakatKontrolMotoru.OzetHesapla(_tumMutabakatSonuclari, modulAdi, tolerans);

                lblKpiK1Val.Text = _aktifOzet.ToplamKayit.ToString("N0");
                lblKpiK2Val.Text = _aktifOzet.EslesenSayisi.ToString("N0");
                lblKpiK3Val.Text = _aktifOzet.FarkliSayisi.ToString("N0");
                lblKpiK4Val.Text = _aktifOzet.EksikSayisi.ToString("N0");
                lblKpiK5Val.Text = _aktifOzet.ToplamFark.ToString("N2") + " ₺";

                if (_aktifOzet.ForzadaEksikSayisi > 0 && _aktifOzet.VegadaEksikSayisi > 0)
                {
                    lblKpiK4Title.Text = string.Format("EKSİK (F:{0} / V:{1})", _aktifOzet.ForzadaEksikSayisi, _aktifOzet.VegadaEksikSayisi);
                }
                else if (_aktifOzet.VegadaEksikSayisi > 0)
                {
                    lblKpiK4Title.Text = "VEGA'DA EKSİK (⚠️)";
                }
                else
                {
                    lblKpiK4Title.Text = "FORZA'DA EKSİK (⚠️)";
                }

                MutabakatGridiniGuncelle();
            }
            catch (Exception ex)
            {
                LogEkle("KPI güncelleme hatası: " + ex.Message, Color.Red);
            }
        }

        private static string TarihVeyaMetinSiralamaAnahtari(string val)
        {
            if (string.IsNullOrEmpty(val)) return "";
            string s = val.Trim();
            DateTime dt;
            if (DateTime.TryParseExact(s, "dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt))
            {
                return dt.ToString("yyyyMMdd_HHmmss");
            }
            if (DateTime.TryParse(s, out dt))
            {
                return dt.ToString("yyyyMMdd_HHmmss");
            }
            return s;
        }

        private void MutabakatGridiniGuncelle()
        {
            try
            {
                if (_tumMutabakatSonuclari == null)
                {
                    dgvKontrol.DataSource = null;
                    return;
                }

                IEnumerable<MutabakatSatirModel> sorgu = _tumMutabakatSonuclari;
                decimal tolerans = GetAktifFarkToleransi();

                // Sadece Farklar / Eksikler filtresi
                if (chkSadeceFarklar.Checked)
                {
                    if (tolerans > 0m)
                    {
                        // Tolerans altı kuruş farklarını gösterme (sadece gerçek farklar ve eksikler)
                        sorgu = sorgu.Where(x => x.Durum != MutabakatDurumu.Esit && !(x.Durum == MutabakatDurumu.FarkVar && Math.Abs(x.Fark) <= tolerans));
                    }
                    else
                    {
                        sorgu = sorgu.Where(x => x.Durum != MutabakatDurumu.Esit);
                    }
                }

                // Metin arama filtresi (Kod, Tanim, EkBilgi)
                string arama = (txtKontrolArama.Text ?? "").Trim().ToLower();
                if (!string.IsNullOrEmpty(arama))
                {
                    sorgu = sorgu.Where(x =>
                        (!string.IsNullOrEmpty(x.Kod) && x.Kod.ToLower().Contains(arama)) ||
                        (!string.IsNullOrEmpty(x.Tanim) && x.Tanim.ToLower().Contains(arama)) ||
                        (!string.IsNullOrEmpty(x.EkBilgi) && x.EkBilgi.ToLower().Contains(arama)));
                }

                // Sıralama uygula
                if (!string.IsNullOrEmpty(_seciliSiralamaKolonu) && _seciliSiralamaYonu != System.Windows.Forms.SortOrder.None)
                {
                    bool asc = _seciliSiralamaYonu == System.Windows.Forms.SortOrder.Ascending;
                    switch (_seciliSiralamaKolonu)
                    {
                        case "colModul":
                            sorgu = asc ? sorgu.OrderBy(x => x.Modul) : sorgu.OrderByDescending(x => x.Modul);
                            break;
                        case "colKod":
                            sorgu = asc ? sorgu.OrderBy(x => x.Kod) : sorgu.OrderByDescending(x => x.Kod);
                            break;
                        case "colTanim":
                            sorgu = asc ? sorgu.OrderBy(x => x.Tanim) : sorgu.OrderByDescending(x => x.Tanim);
                            break;
                        case "colEkBilgi":
                            sorgu = asc
                                ? sorgu.OrderBy(x => TarihVeyaMetinSiralamaAnahtari(x.EkBilgi))
                                : sorgu.OrderByDescending(x => TarihVeyaMetinSiralamaAnahtari(x.EkBilgi));
                            break;
                        case "colVegaDeger":
                            sorgu = asc ? sorgu.OrderBy(x => x.VegaDeger) : sorgu.OrderByDescending(x => x.VegaDeger);
                            break;
                        case "colForzaDeger":
                            sorgu = asc ? sorgu.OrderBy(x => x.ForzaDeger) : sorgu.OrderByDescending(x => x.ForzaDeger);
                            break;
                        case "colFark":
                            sorgu = asc ? sorgu.OrderBy(x => x.Fark) : sorgu.OrderByDescending(x => Math.Abs(x.Fark));
                            break;
                        case "colDurum":
                            sorgu = asc ? sorgu.OrderBy(x => x.Durum) : sorgu.OrderByDescending(x => x.Durum);
                            break;
                    }
                }
                else
                {
                    // Varsayılan sıralama: Farklı ve eksikler en üstte, ardından EkBilgi (Tarih/Depo) azalan
                    sorgu = sorgu
                        .OrderBy(x => x.Durum == MutabakatDurumu.Esit ? 1 : 0)
                        .ThenByDescending(x => TarihVeyaMetinSiralamaAnahtari(x.EkBilgi))
                        .ThenByDescending(x => Math.Abs(x.Fark));
                }

                List<MutabakatSatirModel> filtreliListe = sorgu.ToList();
                dgvKontrol.DataSource = null;
                dgvKontrol.DataSource = filtreliListe;

                // Başlıklardaki sıralama okunu (▲ / ▼) güncelle
                foreach (DataGridViewColumn col in dgvKontrol.Columns)
                {
                    if (col.Name == _seciliSiralamaKolonu)
                        col.HeaderCell.SortGlyphDirection = _seciliSiralamaYonu;
                    else
                        col.HeaderCell.SortGlyphDirection = System.Windows.Forms.SortOrder.None;
                }

                if (dgvKontrol.Columns["colVegaDeger"] != null)
                    dgvKontrol.Columns["colVegaDeger"].DefaultCellStyle.Format = "N2";
                if (dgvKontrol.Columns["colForzaDeger"] != null)
                    dgvKontrol.Columns["colForzaDeger"].DefaultCellStyle.Format = "N2";
                if (dgvKontrol.Columns["colFark"] != null)
                    dgvKontrol.Columns["colFark"].DefaultCellStyle.Format = "N2";

                // Başlık metninde sıralama durumunu ve ipucunu göster
                string toleransBilgi = tolerans > 0m ? string.Format("  •  [Fark Eşiği: > {0:N2} ₺]", tolerans) : "";
                string siralamaBilgi = "";
                if (!string.IsNullOrEmpty(_seciliSiralamaKolonu) && dgvKontrol.Columns[_seciliSiralamaKolonu] != null)
                {
                    string baslik = dgvKontrol.Columns[_seciliSiralamaKolonu].HeaderText;
                    string ok = _seciliSiralamaYonu == System.Windows.Forms.SortOrder.Ascending ? "▲ Artan" : "▼ Azalan";
                    siralamaBilgi = string.Format("  •  [Sıralama: {0} ({1})]", baslik, ok);
                }
                string seciliModul = cmbKontrolModul != null && !string.IsNullOrEmpty(cmbKontrolModul.Text) ? cmbKontrolModul.Text : "Mutabakat";
                lblKontrolGridTitle.Text = string.Format("📋 {0} Tablosu (Gösterilen: {1} / Toplam: {2}){3}{4}  [Sütun başlıklarına tıklayarak sıralayabilirsiniz]",
                    seciliModul, filtreliListe.Count, _tumMutabakatSonuclari.Count, toleransBilgi, siralamaBilgi);
            }
            catch (Exception ex)
            {
                LogEkle("Tablo güncelleme hatası: " + ex.Message, Color.Red);
            }
        }

        private void dgvKontrol_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            try
            {
                if (e.RowIndex < 0 || e.RowIndex >= dgvKontrol.Rows.Count) return;
                var item = dgvKontrol.Rows[e.RowIndex].DataBoundItem as MutabakatSatirModel;
                if (item == null) return;

                decimal tolerans = GetAktifFarkToleransi();
                if (item.Durum == MutabakatDurumu.Esit || (tolerans > 0m && item.Durum == MutabakatDurumu.FarkVar && Math.Abs(item.Fark) <= tolerans))
                {
                    if (item.Durum == MutabakatDurumu.FarkVar)
                    {
                        // Tolerans altındaki kuruş farkı (açık mavi)
                        dgvKontrol.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(240, 249, 255);
                        dgvKontrol.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(14, 116, 144);
                    }
                    else
                    {
                        dgvKontrol.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(240, 253, 244);
                        dgvKontrol.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(22, 101, 52);
                    }
                }
                else if (item.Durum == MutabakatDurumu.FarkVar)
                {
                    dgvKontrol.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242);
                    dgvKontrol.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(185, 28, 28);
                }
                else if (item.Durum == MutabakatDurumu.ForzadaYok)
                {
                    dgvKontrol.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(255, 251, 235);
                    dgvKontrol.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(180, 83, 9);
                }
                else if (item.Durum == MutabakatDurumu.VegadaYok)
                {
                    dgvKontrol.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.FromArgb(241, 245, 249);
                    dgvKontrol.Rows[e.RowIndex].DefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
                }
            }
            catch { }
        }

        private void chkSadeceFarklar_CheckedChanged(object sender, EventArgs e)
        {
            MutabakatGridiniGuncelle();
        }

        private void txtKontrolArama_TextChanged(object sender, EventArgs e)
        {
            MutabakatGridiniGuncelle();
        }

        private void btnKontrolExcel_Click(object sender, EventArgs e)
        {
            try
            {
                if (_tumMutabakatSonuclari == null || _tumMutabakatSonuclari.Count == 0)
                {
                    MessageBox.Show("Dışa aktarılacak mutabakat verisi bulunamadı. Önce kontrolü çalıştırınız.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                SaveFileDialog sfd = new SaveFileDialog();
                sfd.Filter = "CSV Dosyası (*.csv)|*.csv|Tüm Dosyalar (*.*)|*.*";
                sfd.FileName = string.Format("Mutabakat_Raporu_{0:yyyyMMdd_HHmmss}.csv", DateTime.Now);
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    string seciliModul = cmbKontrolModul.Text ?? "Genel";
                    MutabakatKontrolMotoru.ExcelCsvOlarakKaydet(_tumMutabakatSonuclari, seciliModul, sfd.FileName);
                    MessageBox.Show("CSV raporu başarıyla kaydedildi:\r\n" + sfd.FileName, "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("CSV aktarımında hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnKontrolHtml_Click(object sender, EventArgs e)
        {
            try
            {
                if (_tumMutabakatSonuclari == null || _tumMutabakatSonuclari.Count == 0)
                {
                    MessageBox.Show("Raporlanacak mutabakat verisi bulunamadı. Önce kontrolü çalıştırınız.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                SaveFileDialog sfd = new SaveFileDialog();
                sfd.Filter = "HTML Web Raporu (*.html)|*.html|Tüm Dosyalar (*.*)|*.*";
                sfd.FileName = string.Format("Mutabakat_Raporu_{0:yyyyMMdd_HHmmss}.html", DateTime.Now);
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    string vegaDb = (comboBox2.Text ?? "").Trim();
                    string forzaDb = (comboBox1.Text ?? "").Trim();
                    MutabakatKontrolMotoru.HtmlRaporOlarakKaydet(_tumMutabakatSonuclari, _aktifOzet, vegaDb, forzaDb, sfd.FileName);
                    if (MessageBox.Show("HTML raporu oluşturuldu. Tarayıcıda açılsın mı?", "Başarılı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        System.Diagnostics.Process.Start(sfd.FileName);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Web raporu oluşturulurken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnKontrolSqlGoster_Click(object sender, EventArgs e)
        {
            try
            {
                string vegaDb = (comboBox2.Text ?? "").Trim();
                string forzaDb = (comboBox1.Text ?? "").Trim();

                if (string.IsNullOrEmpty(vegaDb)) vegaDb = "VEGADB2026Y";
                if (string.IsNullOrEmpty(forzaDb)) forzaDb = (comboBox1.Items.Count > 0 ? comboBox1.Items[0].ToString() : "FORZADB");

                string vFirma = "";
                string vDonem = "";

                string secilenVegaFirmaDonem = (cmbKontrolVegaFirma.Text ?? "").Trim();
                if (string.IsNullOrEmpty(secilenVegaFirmaDonem))
                {
                    secilenVegaFirmaDonem = (comboBox3.Text ?? "").Trim();
                }

                if (!string.IsNullOrEmpty(secilenVegaFirmaDonem) && secilenVegaFirmaDonem.Contains("|"))
                {
                    string[] w = secilenVegaFirmaDonem.Split('|');
                    try
                    {
                        string find = SqlIslemleri.TekVeriOku("SELECT IND FROM [" + vegaDb + "]..TBLFIRMA WITH (NOLOCK) WHERE KOD='" + w[0] + "'");
                        if (!string.IsNullOrEmpty(find))
                        {
                            vFirma = "F0" + find;
                            string dind = SqlIslemleri.TekVeriOku("SELECT IND FROM [" + vegaDb + "]..TBLDONEM WITH (NOLOCK) WHERE FIND='" + find + "' AND DONEM='" + w[1] + "'");
                            if (!string.IsNullOrEmpty(dind))
                            {
                                vDonem = dind.Length == 1 ? "D000" + dind : "D00" + dind;
                            }
                        }
                    }
                    catch { }
                }

                if (string.IsNullOrEmpty(vFirma)) vFirma = firma;
                if (string.IsNullOrEmpty(vDonem)) vDonem = Donem;
                if (string.IsNullOrEmpty(vFirma)) vFirma = "F0101";
                if (string.IsNullOrEmpty(vDonem)) vDonem = "D0001";

                string forzaBusinessId = "";
                if (cmbKontrolForzaFirma.SelectedValue != null)
                {
                    forzaBusinessId = cmbKontrolForzaFirma.SelectedValue.ToString();
                }
                if (string.IsNullOrEmpty(forzaBusinessId) && !string.IsNullOrEmpty(cmbKontrolForzaFirma.Text))
                {
                    string secilenForzaKod = cmbKontrolForzaFirma.Text.Trim();
                    if (secilenForzaKod.Contains("-")) secilenForzaKod = secilenForzaKod.Split('-')[0].Trim();
                    try
                    {
                        forzaBusinessId = SqlIslemleri.TekVeriOku("SELECT TOP 1 CAST(Id AS varchar(50)) FROM [" + forzaDb + "]..Businesses WITH (NOLOCK) WHERE Code='" + secilenForzaKod + "' OR Id='" + secilenForzaKod + "'");
                    }
                    catch { }
                }

                string baslangicTarih = dtpKontrolTarih.Value.ToString("yyyy-MM-dd");
                int modulIndex = cmbKontrolModul.SelectedIndex;
                if (modulIndex < 0) modulIndex = 0;

                string modulAdi, vegaSql, forzaSql, caprazSql;
                MutabakatKontrolMotoru.GetModulSql(vegaDb, forzaDb, vFirma, vDonem, baslangicTarih, forzaBusinessId, modulIndex, out modulAdi, out vegaSql, out forzaSql, out caprazSql);

                using (var form = new MutabakatSqlGosterForm(modulAdi, vegaDb, forzaDb, vegaSql, forzaSql, caprazSql))
                {
                    form.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("SQL sorgusu gösterilirken hata oluştu:\r\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion
    
        #region Forza & Vepos Eşleştirme Metotları (Ürün & Cari)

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

                var dr = MessageBox.Show(string.Format("'{0}' veritabanına {1} adet yeni ortak ürün eşleşmesi kaydedilecek.\n\nOnaylıyor musunuz?", fDb, yeniListesi.Count), "Kayıt Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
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
                    MessageBox.Show("Kaydetme işlemi sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

                var dr = MessageBox.Show(string.Format("'{0}' veritabanına {1} adet yeni ortak cari eşleşmesi kaydedilecek.\n\nOnaylıyor musunuz?", fDb, yeniListesi.Count), "Kayıt Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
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
                    MessageBox.Show("Kaydetme işlemi sırasında hata oluştu:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    "⚡ KRİTİK VERİTABANI İŞLEMİ (ÜRÜN) ⚡\n\n" +
                    "Veritabanı: {0}\n" +
                    "Güncellenecek Ürün Sayısı: {1}\n\n" +
                    "Bu işlem şu tablolardaki eski Forza ProductId değerlerini ilgili Vepos Stock IND değeri ile DEĞİŞTİRECEKTİR:\n" +
                    "  • Products (Ana Ürün Kartı)\n" +
                    "  • ProductUnits (Birimler ve Çarpanlar)\n" +
                    "  • Barcodes (Barkodlar)\n" +
                    "  • ProductPrices (Fiyatlar)\n" +
                    "  • ProductCategories (Kategoriler/Özel Kodlar)\n" +
                    "  • BusinessProducts (Firma Ürün İlişkileri)\n" +
                    "  • BranchProducts (Şube Ürün İlişkileri)\n" +
                    "  • DocumentDetails (Faturalar, İrsaliyeler, Belgeler)\n" +
                    "  • Inventories (Stok Hareketleri ve Sayımlar)\n" +
                    "  • UnitCostByDates (Birim Maliyetler)\n" +
                    "  • ProductVeposMappings (Eşleştirme Takip Tablosu)\n\n" +
                    "İşlem 1000'erli paketler halinde SQL Transaction içinde atomik olarak yürütülür.\n\n" +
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
                        bilgiMesaji += "\n\n" + redisMsg;
                    }
                    bilgiMesaji += "\n\nİşlem kayıtları ProductVeposSwapLogs tablosuna denetim amacıyla loglandı.";

                    MessageBox.Show(bilgiMesaji, "Güncelleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    WriteLog("Forza Ürün ID Güncelleme Hatası: " + ex.Message, "VeposLog");
                    MessageBox.Show("Forza ürün ID'leri güncellenirken hata oluştu:\n\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    "⚡ KRİTİK VERİTABANI İŞLEMİ (CARİ / MÜŞTERİ) ⚡\n\n" +
                    "Veritabanı: {0}\n" +
                    "Güncellenecek Cari Sayısı: {1}\n\n" +
                    "Bu işlem şu tablolardaki eski Forza CustomerId değerlerini ilgili Vepos Cari IND değeri ile DEĞİŞTİRECEKTİR:\n" +
                    "  • Customers (Ana Cari Kartı & MainCustomerId)\n" +
                    "  • BusinessCustomers & BranchCustomers (Firma ve Şube Cari İlişkileri)\n" +
                    "  • CustomerAddresses, CustomerCategories, CustomerImages, CustomerOfficials\n" +
                    "  • BankAccounts & CustomerPrices\n" +
                    "  • Documents, DeletedDocuments, PendingApprovalDocuments\n" +
                    "  • Orders & PendingApprovalOrders\n" +
                    "  • PaymentDetails, PendingApprovalPaymentDetails, PaymentPlanDetails\n" +
                    "  • IntegrationBranches (DefaultCustomerId, DefaultOrderCustomerId...)\n" +
                    "  • Reconciliations, RentContracts, ProductionOrders, Carts\n" +
                    "  • CustomerVeposMappings (Eşleştirme Takip Tablosu)\n\n" +
                    "İşlem 1000'erli paketler halinde SQL Transaction içinde atomik olarak yürütülür.\n\n" +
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
                        bilgiMesaji += "\n\n" + redisMsg;
                    }
                    bilgiMesaji += "\n\nİşlem kayıtları CustomerVeposSwapLogs tablosuna denetim amacıyla loglandı.";

                    MessageBox.Show(bilgiMesaji, "Güncelleme Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    WriteLog("Forza Cari ID Güncelleme Hatası: " + ex.Message, "VeposLog");
                    MessageBox.Show("Forza cari ID'leri güncellenirken hata oluştu:\n\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                        MessageBox.Show("Ürün eşleşme listesi başarıyla dışa aktarıldı:\n" + sfd.FileName, "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
                        MessageBox.Show("Cari eşleşme listesi başarıyla dışa aktarıldı:\n" + sfd.FileName, "Başarılı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Excel dışa aktarılırken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Vega Şefim Restoran POS Aktarım Metotları

        private void btnNavSefim_Click(object sender, EventArgs e)
        {
            try
            {
                tabControl1.SelectedTab = tabSefim;
                if (lblHeaderBreadcrumb != null)
                    lblHeaderBreadcrumb.Text = "🏠 Ana Sayfa  ›  🍽️ Vega Şefim POS Aktarımı";
                HighlightNavButton(btnNavSefim);
                SefimVeritabanlariniDoldur();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Şefim paneli açılırken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void SefimVeritabanlariniDoldur()
        {
            try
            {
                // 1. Forza DB'leri Doldur
                string seciliForza = cmbSefimForzaDb.SelectedItem != null ? cmbSefimForzaDb.SelectedItem.ToString() : (comboBox1.Text ?? "");
                cmbSefimForzaDb.Items.Clear();
                List<string> forzaDbs = SefimAktarimMotoru.GetForzaVeritabanlari();
                if (forzaDbs.Count == 0 && comboBox1.Items.Count > 0)
                {
                    foreach (var item in comboBox1.Items)
                        if (item != null) forzaDbs.Add(item.ToString());
                }
                foreach (string db in forzaDbs)
                    cmbSefimForzaDb.Items.Add(db);

                if (!string.IsNullOrEmpty(seciliForza) && cmbSefimForzaDb.Items.Contains(seciliForza))
                    cmbSefimForzaDb.SelectedItem = seciliForza;
                else if (cmbSefimForzaDb.Items.Count > 0)
                    cmbSefimForzaDb.SelectedIndex = 0;

                // 2. Şefim DB'leri Doldur
                string seciliSefim = cmbSefimDb.SelectedItem != null ? cmbSefimDb.SelectedItem.ToString() : "";
                cmbSefimDb.Items.Clear();
                List<string> sefimDbs = SefimAktarimMotoru.GetSefimVeritabanlari();
                foreach (string db in sefimDbs)
                    cmbSefimDb.Items.Add(db);

                if (!string.IsNullOrEmpty(seciliSefim) && cmbSefimDb.Items.Contains(seciliSefim))
                    cmbSefimDb.SelectedItem = seciliSefim;
                else if (cmbSefimDb.Items.Count > 0)
                    cmbSefimDb.SelectedIndex = 0;

                // 3. Firma / İşletme Kodlarını Doldur
                string aktuelForza = cmbSefimForzaDb.SelectedItem != null ? cmbSefimForzaDb.SelectedItem.ToString() : "";
                cmbSefimFirma.Items.Clear();
                if (!string.IsNullOrEmpty(aktuelForza))
                {
                    List<string> firmalar = SefimAktarimMotoru.GetBusinessCodes(aktuelForza);
                    foreach (string f in firmalar)
                        cmbSefimFirma.Items.Add(f);
                }
                if (cmbSefimFirma.Items.Count > 0)
                    cmbSefimFirma.SelectedIndex = 0;
                else if (comboBox5.SelectedItem != null)
                    cmbSefimFirma.Items.Add(comboBox5.SelectedItem.ToString());

                SefimLogEkle("Şefim veritabanları listelendi. Tespit edilen Şefim DB sayısı: " + sefimDbs.Count, Color.FromArgb(71, 85, 105));
            }
            catch (Exception ex)
            {
                SefimLogEkle("Veritabanları listelenirken hata: " + ex.Message, Color.Red);
            }
        }

        private void btnSefimDbYenile_Click(object sender, EventArgs e)
        {
            SefimVeritabanlariniDoldur();
        }

        private void btnSefimLogTemizle_Click(object sender, EventArgs e)
        {
            lstSefimLog.Items.Clear();
        }

        private void btnSefimLogKopyala_Click(object sender, EventArgs e)
        {
            try
            {
                if (lstSefimLog.Items.Count == 0) return;
                StringBuilder sb = new StringBuilder();
                foreach (var item in lstSefimLog.Items)
                {
                    if (item != null) sb.AppendLine(item.ToString());
                }
                Clipboard.SetText(sb.ToString());
                MessageBox.Show("Şefim aktarım logları panoya kopyalandı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kopyalama hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void SefimLogEkle(string mesaj, Color renk, bool isBold = false)
        {
            try
            {
                if (lstSefimLog.InvokeRequired)
                {
                    lstSefimLog.BeginInvoke(new Action<string, Color, bool>(SefimLogEkle), mesaj, renk, isBold);
                    return;
                }

                string satir = DateTime.Now.ToString("HH:mm:ss") + " | " + mesaj;
                lstSefimLog.Items.Add(satir);
                lstSefimLog.TopIndex = lstSefimLog.Items.Count - 1;
            }
            catch { }
        }

        private void SefimProgressGuncelle(int current, int total, string durum)
        {
            try
            {
                if (this.InvokeRequired)
                {
                    this.BeginInvoke(new Action<int, int, string>(SefimProgressGuncelle), current, total, durum);
                    return;
                }

                if (total > 0)
                {
                    pbSefim.Maximum = total;
                    pbSefim.Value = Math.Min(current, total);
                }
                lblSefimDurum.Text = durum;
            }
            catch { }
        }

        private async void btnSefimAktarimBaslat_Click(object sender, EventArgs e)
        {
            try
            {
                string forzaDb = cmbSefimForzaDb.SelectedItem != null ? cmbSefimForzaDb.SelectedItem.ToString().Trim() : "";
                string sefimDb = cmbSefimDb.SelectedItem != null ? cmbSefimDb.SelectedItem.ToString().Trim() : "";
                string firmaKodu = cmbSefimFirma.SelectedItem != null ? cmbSefimFirma.SelectedItem.ToString().Trim() : "";
                bool tumDblerSube = chkSefimTumDbSube.Checked;

                bool modulSubeler = chkSefimModulSubeler.Checked;
                bool modulStoklar = chkSefimModulStoklar.Checked;
                bool modulUrunler = chkSefimModulUrunler.Checked;
                bool modulChoices = chkSefimModulChoices.Checked;
                bool modulOptions = chkSefimModulOptions.Checked;

                if (string.IsNullOrEmpty(forzaDb))
                {
                    MessageBox.Show("Lütfen hedef Forza veritabanını seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (string.IsNullOrEmpty(sefimDb) && !tumDblerSube)
                {
                    MessageBox.Show("Lütfen kaynak Şefim veritabanını seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!modulSubeler && !modulStoklar && !modulUrunler && !modulChoices && !modulOptions)
                {
                    MessageBox.Show("Lütfen aktarılacak en az bir modül seçiniz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                DialogResult onay = MessageBox.Show(
                    string.Format("Vega Şefim POS verileri Forza sistemine aktarılacaktır.\n\nKaynak Şefim DB: [{0}]\nHedef Forza DB: [{1}]\n\nİşlemi başlatmak istiyor musunuz?", sefimDb, forzaDb),
                    "Aktarım Onayı",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (onay != DialogResult.Yes) return;

                btnSefimAktarimBaslat.Enabled = false;
                btnSefimAktarimBaslat.Text = "⏳ Aktarım Yapılıyor...";
                pbSefim.Value = 0;

                string userId = _forzakullaniciind ?? "";

                await System.Threading.Tasks.Task.Run(() =>
                {
                    try
                    {
                        SefimLogEkle("==================================================", Color.Black, true);
                        SefimLogEkle("🚀 VEGA ŞEFİM RESTORAN POS AKTARIMI BAŞLADI", Color.FromArgb(79, 70, 229), true);
                        SefimLogEkle("Kaynak DB: " + sefimDb + " | Hedef DB: " + forzaDb, Color.FromArgb(71, 85, 105));
                        SefimLogEkle("==================================================", Color.Black, true);

                        // 1. Şubeler
                        if (modulSubeler)
                        {
                            SefimProgressGuncelle(0, 100, "Şubeler aktarılıyor...");
                            SefimAktarimMotoru.AktarBranches(forzaDb, sefimDb, firmaKodu, userId, tumDblerSube, SefimLogEkle, SefimProgressGuncelle);
                        }

                        // 2. Stoklar (Menü Ürünleri)
                        if (modulStoklar)
                        {
                            SefimProgressGuncelle(0, 100, "Menü ürünleri aktarılıyor...");
                            SefimAktarimMotoru.AktarStoklar(forzaDb, sefimDb, firmaKodu, userId, SefimLogEkle, SefimProgressGuncelle);
                        }

                        // 3. Mevcut Ürünler
                        if (modulUrunler)
                        {
                            SefimProgressGuncelle(0, 100, "Mevcut ürünler eşleniyor...");
                            SefimAktarimMotoru.AktarProducts(forzaDb, sefimDb, firmaKodu, userId, SefimLogEkle, SefimProgressGuncelle);
                        }

                        // 4. Varyantlar / Choices
                        if (modulChoices)
                        {
                            SefimProgressGuncelle(0, 100, "Ürün seçenekleri (Choices) aktarılıyor...");
                            SefimAktarimMotoru.AktarProductChoices(forzaDb, sefimDb, firmaKodu, userId, SefimLogEkle, SefimProgressGuncelle);
                        }

                        // 5. Opsiyonlar & Ekstralar
                        if (modulOptions)
                        {
                            SefimProgressGuncelle(0, 100, "Ürün opsiyonları (Options) aktarılıyor...");
                            SefimAktarimMotoru.AktarProductOptions(forzaDb, sefimDb, firmaKodu, userId, SefimLogEkle, SefimProgressGuncelle);
                        }

                        SefimLogEkle("==================================================", Color.Black, true);
                        SefimLogEkle("🎉 SEÇİLEN TÜM ŞEFİM MODÜLLERİ BAŞARIYLA AKTARILDI!", Color.FromArgb(22, 101, 52), true);

                        // Otomatik Forza Redis Önbellek Temizleme
                        try
                        {
                            string rMsg;
                            if (RedisYardimcisi.FlushAll(out rMsg))
                            {
                                SefimLogEkle(rMsg, Color.FromArgb(180, 83, 9), true);
                            }
                        }
                        catch { }
                        SefimLogEkle("==================================================", Color.Black, true);
                        SefimProgressGuncelle(100, 100, "İşlem Tamamlandı!");
                    }
                    catch (Exception exInner)
                    {
                        SefimLogEkle("⛔ AKTARIM SIRASINDA HATA OLUŞTU: " + exInner.Message, Color.Red, true);
                        SefimProgressGuncelle(0, 100, "Hata oluştu!");
                    }
                });

                MessageBox.Show("Şefim aktarım işlemi tamamlandı! Log detaylarını inceleyebilirsiniz.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Aktarım başlatılamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnSefimAktarimBaslat.Enabled = true;
                btnSefimAktarimBaslat.Text = "🚀 Şefim Aktarımını Başlat";
            }
        }

        #region Hatalı Belge ve Stok Çarpan Kontrolü

        private void btnBelgeCarpanKontrol_Click(object sender, EventArgs e)
        {
            try
            {
                string vegaDb = !string.IsNullOrEmpty(comboBox2.Text) ? comboBox2.Text.Trim() : "DERDATA24102062";
                string forzaDb = !string.IsNullOrEmpty(comboBox1.Text) ? comboBox1.Text.Trim() : "";
                string vFirma = "";
                string vDonem = "";

                if (comboBox3 != null && !string.IsNullOrEmpty(comboBox3.Text))
                {
                    string txt = comboBox3.Text.Trim();
                    char sep = txt.Contains("|") ? '|' : (txt.Contains("-") ? '-' : ' ');
                    string[] w = txt.Split(sep);
                    if (w.Length >= 2)
                    {
                        try
                        {
                            string find = SqlIslemleri.TekVeriOku("SELECT IND FROM [" + vegaDb + "]..TBLFIRMA WITH (NOLOCK) WHERE KOD='" + w[0].Trim() + "'");
                            if (!string.IsNullOrEmpty(find))
                            {
                                vFirma = "F0" + find;
                                string dind = SqlIslemleri.TekVeriOku("SELECT IND FROM [" + vegaDb + "]..TBLDONEM WITH (NOLOCK) WHERE FIND='" + find + "' AND DONEM='" + w[1].Trim() + "'");
                                if (!string.IsNullOrEmpty(dind))
                                {
                                    if (dind.Length == 1) vDonem = "D000" + dind;
                                    else if (dind.Length == 2) vDonem = "D00" + dind;
                                    else if (dind.Length == 3) vDonem = "D0" + dind;
                                    else vDonem = "D" + dind;
                                }
                            }
                        }
                        catch { }
                    }
                }

                if (string.IsNullOrEmpty(vFirma)) vFirma = firma;
                if (string.IsNullOrEmpty(vDonem)) vDonem = Donem;
                if (string.IsNullOrEmpty(vFirma)) vFirma = "F0101";
                if (string.IsNullOrEmpty(vDonem)) vDonem = "D0001";

                using (var frm = new BelgeCarpanKontrolForm(vegaDb, vFirma, vDonem, forzaDb))
                {
                    frm.ShowDialog(this);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Belge ve Çarpan Kontrol penceresi açılırken hata: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #endregion

    }
}
