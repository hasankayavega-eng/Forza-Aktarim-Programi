using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json.Linq;

namespace ForzaServis
{
    public static class GitHubGuncelleme
    {
        public const string MevcutSurum = "2.8.14";
        public const string RepoOwner = "hasankayavega-eng";
        public const string RepoName = "Forza-Aktarim-Programi";

        private static string LatestReleaseUrl
        {
            get { return "https://api.github.com/repos/" + RepoOwner + "/" + RepoName + "/releases/latest"; }
        }

        public static void GuncellemeKontrolEtAsync(Form owner, bool sessiz)
        {
            Task.Run(() =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;

                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(LatestReleaseUrl);
                    req.UserAgent = "ForzaAktarimProgrami/" + MevcutSurum;
                    req.Accept = "application/vnd.github.v3+json";
                    req.Timeout = 10000;

                    string json;
                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (StreamReader sr = new StreamReader(resp.GetResponseStream()))
                    {
                        json = sr.ReadToEnd();
                    }

                    JObject obj = JObject.Parse(json);
                    string tagName = (string)obj["tag_name"] ?? "";
                    string yeniSurumStr = tagName.TrimStart('v', 'V').Trim();
                    string surumNotlari = (string)obj["body"] ?? "";
                    string htmlUrl = (string)obj["html_url"] ?? "";

                    string indirmeUrl = "";
                    JArray assets = obj["assets"] as JArray;
                    if (assets != null)
                    {
                        foreach (JToken asset in assets)
                        {
                            string name = (string)asset["name"] ?? "";
                            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                            {
                                indirmeUrl = (string)asset["browser_download_url"] ?? "";
                                break;
                            }
                        }
                    }

                    Version vMevcut, vYeni;
                    bool yeniVar = Version.TryParse(MevcutSurum, out vMevcut)
                                   && Version.TryParse(yeniSurumStr, out vYeni)
                                   && vYeni > vMevcut;

                    if (owner == null || owner.IsDisposed) return;

                    owner.BeginInvoke((Action)(() =>
                    {
                        if (yeniVar)
                        {
                            AnaUyariBandiGoster(owner, yeniSurumStr, indirmeUrl, htmlUrl);

                            string ozet = surumNotlari.Length > 700 ? surumNotlari.Substring(0, 700) + "..." : surumNotlari;
                            string msg = "Yeni bir Forza Aktarım Programı sürümü mevcut!\r\n\r\n" +
                                         "Mevcut Sürüm : v" + MevcutSurum + "\r\n" +
                                         "Yeni Sürüm   : v" + yeniSurumStr + "\r\n\r\n" +
                                         (string.IsNullOrWhiteSpace(ozet) ? "" : "Yenilikler:\r\n" + ozet + "\r\n\r\n") +
                                         "Şimdi otomatik olarak indirip güncellemek ister misiniz?";

                            if (MessageBox.Show(owner, msg, "Güncelleme Mevcut (v" + yeniSurumStr + ")", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                            {
                                if (!string.IsNullOrEmpty(indirmeUrl))
                                    IndirVeKur(owner, indirmeUrl, yeniSurumStr);
                                else if (!string.IsNullOrEmpty(htmlUrl))
                                    Process.Start(htmlUrl);
                            }
                        }
                        else if (!sessiz)
                        {
                            MessageBox.Show(owner, "Programınız güncel!\r\n\r\nMevcut Sürüm: v" + MevcutSurum, "Güncelleme Kontrolü", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                    }));
                }
                catch (Exception ex)
                {
                    if (!sessiz && owner != null && !owner.IsDisposed)
                    {
                        owner.BeginInvoke((Action)(() =>
                        {
                            MessageBox.Show(owner, "Güncelleme kontrolü yapılamadı:\r\n" + ex.Message, "Güncelleme Kontrolü", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }));
                    }
                }
            });
        }

        private static void AnaUyariBandiGoster(Form owner, string yeniSurum, string indirmeUrl, string htmlUrl)
        {
            try
            {
                if (owner == null || owner.IsDisposed) return;
                if (owner.Controls["pnlGuncellemeUyariBandi"] != null) return;

                Panel pnl = new Panel();
                pnl.Name = "pnlGuncellemeUyariBandi";
                pnl.Dock = DockStyle.Top;
                pnl.Height = 36;
                pnl.BackColor = System.Drawing.Color.FromArgb(217, 119, 6);

                Label lbl = new Label();
                lbl.Text = "  🚀 Yeni sürüm mevcut: v" + yeniSurum + " (Mevcut: v" + MevcutSurum + ") — Lütfen programı güncelleyiniz!";
                lbl.ForeColor = System.Drawing.Color.White;
                lbl.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold);
                lbl.Dock = DockStyle.Fill;
                lbl.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;

                Button btn = new Button();
                btn.Text = "Şimdi Güncelle";
                btn.Dock = DockStyle.Right;
                btn.Width = 130;
                btn.BackColor = System.Drawing.Color.FromArgb(16, 185, 129);
                btn.ForeColor = System.Drawing.Color.White;
                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 0;
                btn.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Bold);
                btn.Cursor = Cursors.Hand;
                btn.Click += (s, e) =>
                {
                    if (!string.IsNullOrEmpty(indirmeUrl)) IndirVeKur(owner, indirmeUrl, yeniSurum);
                    else if (!string.IsNullOrEmpty(htmlUrl)) Process.Start(htmlUrl);
                };

                pnl.Controls.Add(lbl);
                pnl.Controls.Add(btn);
                owner.Controls.Add(pnl);
                pnl.BringToFront();
            }
            catch { }
        }

        private static void IndirVeKur(Form owner, string url, string surum)
        {
            Form frmWait = new Form();
            frmWait.Text = "Güncelleme İndiriliyor...";
            frmWait.Size = new System.Drawing.Size(420, 130);
            frmWait.StartPosition = FormStartPosition.CenterParent;
            frmWait.FormBorderStyle = FormBorderStyle.FixedDialog;
            frmWait.ControlBox = false;

            Label lbl = new Label { Text = "Forza Aktarım Programı v" + surum + " indiriliyor...", Dock = DockStyle.Top, Height = 36, TextAlign = System.Drawing.ContentAlignment.MiddleCenter };
            ProgressBar pb = new ProgressBar { Dock = DockStyle.Bottom, Height = 24, Style = ProgressBarStyle.Continuous };
            frmWait.Controls.Add(lbl);
            frmWait.Controls.Add(pb);

            string hedefYol = Path.Combine(Path.GetTempPath(), "ForzaAktarim_Kurulum_v" + surum + ".exe");

            WebClient wc = new WebClient();
            wc.Headers.Add("User-Agent", "ForzaAktarimProgrami/" + MevcutSurum);
            wc.DownloadProgressChanged += (s, ev) =>
            {
                if (!frmWait.IsDisposed)
                {
                    pb.Value = Math.Max(0, Math.Min(100, ev.ProgressPercentage));
                    lbl.Text = "v" + surum + " indiriliyor... (%" + ev.ProgressPercentage + ")";
                }
            };
            wc.DownloadFileCompleted += (s, ev) =>
            {
                if (!frmWait.IsDisposed) frmWait.Close();
                wc.Dispose();
                if (ev.Error != null)
                {
                    MessageBox.Show(owner, "İndirme hatası:\r\n" + ev.Error.Message, "Güncelleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = hedefYol,
                        Arguments = "/SILENT /CLOSEAPPLICATIONS /RESTARTAPPLICATIONS",
                        UseShellExecute = true
                    });
                    Application.Exit();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(owner, "Kurulum başlatılamadı:\r\n" + ex.Message, "Güncelleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            frmWait.Shown += (s, ev) =>
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                wc.DownloadFileAsync(new Uri(url), hedefYol);
            };
            frmWait.ShowDialog(owner);
        }
    }
}
