using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.ServiceProcess;
using System.Text;
using System.Timers;
using System.Web.Script.Serialization;

namespace ForzaAktarimService
{
    public class AktarimWindowsService : ServiceBase
    {
        private Timer _timer;
        private readonly object _lockObj = new object();
        private bool _calisiyor = false;

        public AktarimWindowsService()
        {
            this.ServiceName = "ForzaAktarimService";
            this.CanStop = true;
            this.CanPauseAndContinue = false;
            this.AutoLog = true;
        }

        private string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        private string GorevDosyasi
        {
            get { return Path.Combine(BaseDir, "OtomatikServisGorevleri.json"); }
        }

        private string WorkerExe
        {
            get { return Path.Combine(BaseDir, "ForzaAktarimProgrami.exe"); }
        }

        protected override void OnStart(string[] args)
        {
            LogYaz("▶ Forza Otomatik Aktarım Windows Servisi BAŞLATILDI.");
            _timer = new Timer(30000); // 30 saniyede bir gorev kontrolu
            _timer.Elapsed += Timer_Elapsed;
            _timer.AutoReset = true;
            _timer.Start();
        }

        protected override void OnStop()
        {
            if (_timer != null)
            {
                _timer.Stop();
                _timer.Dispose();
                _timer = null;
            }
            LogYaz("⏹ Forza Otomatik Aktarım Windows Servisi DURDURULDU.");
        }

        private void Timer_Elapsed(object sender, ElapsedEventArgs e)
        {
            lock (_lockObj)
            {
                if (_calisiyor) return;
                _calisiyor = true;
            }

            try
            {
                if (!File.Exists(GorevDosyasi) || !File.Exists(WorkerExe))
                    return;

                string json = File.ReadAllText(GorevDosyasi, Encoding.UTF8);
                JavaScriptSerializer js = new JavaScriptSerializer();
                List<Dictionary<string, object>> gorevler = js.Deserialize<List<Dictionary<string, object>>>(json);
                if (gorevler == null || gorevler.Count == 0) return;

                DateTime simdi = DateTime.Now;
                foreach (Dictionary<string, object> g in gorevler)
                {
                    bool aktif = g.ContainsKey("Aktif") && Convert.ToBoolean(g["Aktif"]);
                    if (!aktif) continue;

                    string id = g.ContainsKey("Id") ? Convert.ToString(g["Id"]) : "";
                    string ad = g.ContainsKey("GorevAdi") ? Convert.ToString(g["GorevAdi"]) : id;
                    int periyot = g.ContainsKey("DakikaPeriyot") ? Math.Max(1, Convert.ToInt32(g["DakikaPeriyot"])) : 15;

                    DateTime sonCalisma = DateTime.MinValue;
                    if (g.ContainsKey("SonCalisma") && g["SonCalisma"] != null)
                    {
                        DateTime parsed;
                        if (DateTime.TryParse(Convert.ToString(g["SonCalisma"]), out parsed))
                            sonCalisma = parsed;
                    }

                    if (sonCalisma == DateTime.MinValue || (simdi - sonCalisma).TotalMinutes >= periyot)
                    {
                        WorkerCalistir(id, ad);
                        break; // Her turda tek gorev calistir, siradaki sonraki tick'te
                    }
                }
            }
            catch (Exception ex)
            {
                LogYaz("❌ Servis zamanlayıcı hatası: " + ex.Message);
            }
            finally
            {
                lock (_lockObj) { _calisiyor = false; }
            }
        }

        private void WorkerCalistir(string gorevId, string gorevAdi)
        {
            try
            {
                LogYaz("🚀 [Windows Servis] Görev tetiklendi: " + gorevAdi + " (" + gorevId + ")");
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = WorkerExe;
                psi.Arguments = "--otogorev \"" + gorevId + "\"";
                psi.WorkingDirectory = BaseDir;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;

                using (Process p = Process.Start(psi))
                {
                    if (p != null)
                    {
                        // En fazla 2 saat bekle
                        bool bitti = p.WaitForExit(2 * 60 * 60 * 1000);
                        if (!bitti)
                        {
                            try { p.Kill(); } catch { }
                            LogYaz("⚠ [Windows Servis] Görev zaman aşımına uğradı (2 saat): " + gorevAdi);
                        }
                        else
                        {
                            LogYaz("✔ [Windows Servis] Görev süreci tamamlandı: " + gorevAdi + " (ExitCode=" + p.ExitCode + ")");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LogYaz("❌ [Windows Servis] Worker başlatma hatası [" + gorevAdi + "]: " + ex.Message);
            }
        }

        private void LogYaz(string mesaj)
        {
            try
            {
                string klasor = Path.Combine(BaseDir, "Loglar", "ServisLoglari");
                if (!Directory.Exists(klasor)) Directory.CreateDirectory(klasor);
                string dosya = Path.Combine(klasor, "ServisLog_" + DateTime.Now.ToString("yyyyMMdd") + ".txt");
                File.AppendAllText(dosya, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " | " + mesaj + Environment.NewLine, Encoding.UTF8);
            }
            catch { }
        }
    }
}
