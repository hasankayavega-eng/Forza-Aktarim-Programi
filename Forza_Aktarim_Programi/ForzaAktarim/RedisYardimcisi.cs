using System;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text;

namespace ForzaServis
{
    /// <summary>
    /// Forza Bulut ERP Redis önbellek (Cache) yönetim ve temizleme yardımcısı.
    /// Forza web servisleri ve API'leri ürünleri, fiyatları ve varyantları Redis'te önbelleğe alır.
    /// Doğrudan SQL aktarımları sonrasında önbelleğin FLUSHALL ile temizlenmesi gerekir.
    /// Bu sınıf hem hızlı TCP soket bağlantısı ile (< 1 ms kesintisiz) FLUSHALL yapar,
    /// hem de gerektiğinde Windows Redis servisini yeniden başlatabilir.
    /// </summary>
    public static class RedisYardimcisi
    {
        public static string DefaultHost = "127.0.0.1";
        public static int DefaultPort = 6379;

        /// <summary>
        /// Redis sunucusuna TCP soket üzerinden tek bir RESP komutu gönderip yanıtını alır.
        /// </summary>
        private static string SendCommand(string command, string host = null, int port = 0, int timeoutMs = 2000)
        {
            if (string.IsNullOrEmpty(host)) host = DefaultHost;
            if (port <= 0) port = DefaultPort;

            using (var client = new TcpClient())
            {
                var connectTask = client.ConnectAsync(host, port);
                if (!connectTask.Wait(timeoutMs))
                {
                    throw new TimeoutException("Redis sunucusuna bağlanılamadı (" + host + ":" + port + ")");
                }

                client.SendTimeout = timeoutMs;
                client.ReceiveTimeout = timeoutMs;

                using (var stream = client.GetStream())
                {
                    byte[] data = Encoding.UTF8.GetBytes(command + "\r\n");
                    stream.Write(data, 0, data.Length);
                    stream.Flush();

                    byte[] buffer = new byte[4096];
                    int bytesRead = stream.Read(buffer, 0, buffer.Length);
                    return Encoding.UTF8.GetString(buffer, 0, bytesRead);
                }
            }
        }

        /// <summary>
        /// Redis sunucusunun aktif ve yanıt verip vermediğini kontrol eder.
        /// </summary>
        public static bool Ping(string host = null, int port = 0)
        {
            try
            {
                string resp = SendCommand("PING", host, port, 1500);
                return !string.IsNullOrEmpty(resp) && resp.Contains("+PONG");
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Redis'te şu an kayıtlı toplam anahtar (key) sayısını döndürür.
        /// </summary>
        public static int GetDbSize(string host = null, int port = 0)
        {
            try
            {
                string resp = SendCommand("DBSIZE", host, port, 1500);
                // RESP format: ":436\r\n"
                if (!string.IsNullOrEmpty(resp) && resp.StartsWith(":"))
                {
                    string numStr = resp.Substring(1).Trim();
                    int count;
                    if (int.TryParse(numStr, out count))
                    {
                        return count;
                    }
                }
                return -1;
            }
            catch
            {
                return -1;
            }
        }

        /// <summary>
        /// Redis önbelleğindeki TÜM verileri (FLUSHALL) anında temizler.
        /// İşlem genellikle 1 milisaniyeden kısa sürer, servisi kapatmaz ve kesinti yaşatmaz.
        /// </summary>
        public static bool FlushAll(out string message, string host = null, int port = 0)
        {
            try
            {
                int beforeCount = GetDbSize(host, port);
                var sw = Stopwatch.StartNew();

                string resp = SendCommand("FLUSHALL", host, port, 3000);
                sw.Stop();

                if (!string.IsNullOrEmpty(resp) && resp.Contains("+OK"))
                {
                    int afterCount = GetDbSize(host, port);
                    string keyInfo = beforeCount >= 0 ? (beforeCount + " önbellek anahtarı sıfırlandı") : "Tüm önbellek sıfırlandı";
                    message = string.Format("⚡ Forza Redis önbelleği temizlendi! ({0}, {1} ms)", keyInfo, sw.ElapsedMilliseconds);
                    return true;
                }
                else
                {
                    // Fallback to redis-cli if socket response is unexpected
                    return FallbackCliFlush(out message);
                }
            }
            catch (Exception ex)
            {
                // Fallback to redis-cli if available
                string cliMsg;
                if (FallbackCliFlush(out cliMsg))
                {
                    message = cliMsg;
                    return true;
                }
                message = "Redis temizleme hatası: " + ex.Message;
                return false;
            }
        }

        private static bool FallbackCliFlush(out string message)
        {
            try
            {
                string cliPath = @"C:\redis\redis-cli.exe";
                if (!File.Exists(cliPath))
                {
                    cliPath = "redis-cli.exe";
                }

                var psi = new ProcessStartInfo(cliPath, "flushall")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using (var proc = Process.Start(psi))
                {
                    if (proc != null && proc.WaitForExit(3000))
                    {
                        string output = proc.StandardOutput.ReadToEnd();
                        if (output.Contains("OK"))
                        {
                            message = "⚡ Redis önbelleği redis-cli ile başarıyla temizlendi!";
                            return true;
                        }
                    }
                }
            }
            catch { }

            message = "redis-cli ile de önbellek temizlenemedi.";
            return false;
        }

        /// <summary>
        /// Windows Redis servisini durdurup yeniden başlatır (net stop Redis && net start Redis).
        /// </summary>
        public static bool RestartService(out string message)
        {
            try
            {
                var sw = Stopwatch.StartNew();
                var psi = new ProcessStartInfo("cmd.exe", "/c net stop Redis && net start Redis")
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using (var proc = Process.Start(psi))
                {
                    if (proc != null && proc.WaitForExit(10000))
                    {
                        sw.Stop();
                        string outStr = proc.StandardOutput.ReadToEnd();
                        string errStr = proc.StandardError.ReadToEnd();

                        if (proc.ExitCode == 0 || Ping())
                        {
                            message = string.Format("🔄 Redis servisi yeniden başlatıldı ({0} ms).", sw.ElapsedMilliseconds);
                            return true;
                        }
                        else
                        {
                            message = "Servis başlatma uyarısı: " + (string.IsNullOrEmpty(errStr) ? outStr : errStr);
                            return false;
                        }
                    }
                    else
                    {
                        message = "Redis servis yeniden başlatma zaman aşımına uğradı.";
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                message = "Redis servisi başlatılırken hata: " + ex.Message;
                return false;
            }
        }
    }
}
