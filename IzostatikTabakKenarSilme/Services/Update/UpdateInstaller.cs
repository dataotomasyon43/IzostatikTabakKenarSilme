using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace IzostatikTabakKenarSilme.Services.Update
{
    // Saha kurulumu: yeni sürümü indirir ve uygular.
    //
    //  1. DownloadAsync: dosya listesini alır, her dosyayı _guncelleme\<sürüm>
    //     klasörüne indirir, boyut ve SHA-256 ile doğrular. Eksik / bozuk
    //     dosyada hiçbir şey değiştirilmez.
    //  2. StartApply: bir .cmd güncelleyici yazar ve başlatır; uygulama
    //     kapandıktan sonra o:
    //       - değişecek dosyaları _yedek\<eski sürüm> klasörüne alır,
    //       - yenilerini kopyalar,
    //       - uygulamayı "--guncelleme-kontrol <işaret>" ile başlatır,
    //       - 90 s içinde işaret dosyası oluşmazsa (yeni sürüm açılamadı)
    //         uygulamayı kapatır, yedeği geri yükler, eski sürümü açar.
    //     Robocopy ve ping (bekleme) Windows 7'de de vardır.
    // Veri klasörlerine (Receteler, TabakFormlari, AlarmGecmisi, ...) dokunulmaz:
    // yalnız indirilen dosyalar kopyalanır.
    internal static class UpdateInstaller
    {
        private const int ConnectTimeoutMs = 5000;

        public static async Task<string> DownloadAsync(UpdateOffer offer, CancellationToken ct)
        {
            return await Task.Run(() => Download(offer, ct), ct).ConfigureAwait(false);
        }

        private static string Download(UpdateOffer offer, CancellationToken ct)
        {
            List<UpdateProtocol.Entry> manifest = ReadManifest(offer);

            if (manifest.Count == 0)
                throw new InvalidOperationException("Karşı taraf dosya listesi göndermedi.");
            if (!manifest.Any(e => string.Equals(e.Name, UpdateProtocol.ExeName, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"Dosya listesinde {UpdateProtocol.ExeName} yok.");

            string staging = Path.Combine(UpdateProtocol.AppDir, UpdateProtocol.StagingFolder, offer.Version.ToString());
            if (Directory.Exists(staging))
                Directory.Delete(staging, recursive: true);
            Directory.CreateDirectory(staging);

            foreach (var e in manifest)
            {
                ct.ThrowIfCancellationRequested();

                string target = Path.Combine(staging, e.Name);
                DownloadFile(offer, e.Name, target);

                long size = new FileInfo(target).Length;
                if (size != e.Size)
                    throw new IOException($"{e.Name}: boyut tutmuyor ({size} / {e.Size}).");
                if (!string.Equals(UpdateProtocol.Sha256(target), e.Hash, StringComparison.OrdinalIgnoreCase))
                    throw new IOException($"{e.Name}: dosya bozuk indi (SHA-256 tutmuyor).");
            }

            AppLogger.Info($"Güncelleme indirildi: {offer.Version}, {manifest.Count} dosya, kaynak {offer.Source} ({offer.Machine}).");
            return staging;
        }

        private static TcpClient Connect(UpdateOffer offer)
        {
            var c = new TcpClient();
            var ar = c.BeginConnect(offer.Source, offer.Port, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(ConnectTimeoutMs) || !c.Connected)
            {
                c.Close();
                throw new IOException($"{offer.Source}:{offer.Port} adresine bağlanılamadı (güvenlik duvarı?).");
            }
            c.EndConnect(ar);
            c.ReceiveTimeout = 30000;
            c.SendTimeout = 10000;
            return c;
        }

        private static List<UpdateProtocol.Entry> ReadManifest(UpdateOffer offer)
        {
            var list = new List<UpdateProtocol.Entry>();

            using (var c = Connect(offer))
            {
                var s = c.GetStream();
                UpdateProtocol.WriteLine(s, "MANIFEST");

                while (true)
                {
                    string line = UpdateProtocol.ReadLine(s);
                    if (line == null)
                        throw new IOException("Dosya listesi yarım geldi.");
                    if (line == "END")
                        break;

                    string[] p = line.Split('|');
                    if (p.Length != 3
                        || !UpdateProtocol.IsSafeName(p[0])
                        || !long.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out long size)
                        || size < 0 || p[2].Length != 64)
                        throw new IOException("Dosya listesinde geçersiz satır: " + line);

                    list.Add(new UpdateProtocol.Entry { Name = p[0], Size = size, Hash = p[2] });
                }
            }

            return list;
        }

        private static void DownloadFile(UpdateOffer offer, string name, string target)
        {
            using (var c = Connect(offer))
            {
                var s = c.GetStream();
                UpdateProtocol.WriteLine(s, "GET " + name);

                byte[] lenBytes = ReadExactly(s, 8);
                long len = BitConverter.ToInt64(lenBytes, 0);
                if (len < 0)
                    throw new IOException($"{name}: karşı tarafta yok.");

                using (var fs = new FileStream(target, FileMode.Create, FileAccess.Write))
                {
                    var buf = new byte[81920];
                    long left = len;
                    while (left > 0)
                    {
                        int n = s.Read(buf, 0, (int)Math.Min(buf.Length, left));
                        if (n <= 0)
                            throw new IOException($"{name}: indirme yarıda kesildi.");
                        fs.Write(buf, 0, n);
                        left -= n;
                    }
                }
            }
        }

        private static byte[] ReadExactly(Stream s, int count)
        {
            var b = new byte[count];
            int off = 0;
            while (off < count)
            {
                int n = s.Read(b, off, count - off);
                if (n <= 0)
                    throw new IOException("Bağlantı kesildi.");
                off += n;
            }
            return b;
        }

        // Güncelleyiciyi başlatır. Çağıran hemen ardından uygulamayı kapatmalı.
        public static void StartApply(string staging, Version oldVersion, Version newVersion)
        {
            string app = UpdateProtocol.AppDir;
            string updDir = Path.Combine(app, UpdateProtocol.StagingFolder);
            string backup = Path.Combine(app, UpdateProtocol.BackupFolder, oldVersion.ToString());
            string marker = Path.Combine(updDir, "basladi.ok");
            string log = Path.Combine(updDir, "guncelleme.log");
            string script = Path.Combine(updDir, "uygula.cmd");
            string exe = UpdateProtocol.ExeName;
            int pid = Process.GetCurrentProcess().Id;

            // Yedeklenecekler: indirilen dosyaların şu anki karşılıkları.
            string files = string.Join(" ", Directory.GetFiles(staging).Select(f => "\"" + Path.GetFileName(f) + "\""));

            if (File.Exists(marker))
                File.Delete(marker);

            var sb = new StringBuilder();
            sb.AppendLine("@echo off");
            sb.AppendLine("setlocal");
            sb.AppendLine($"set \"APP={app}\"");
            sb.AppendLine($"set \"NEW={staging}\"");
            sb.AppendLine($"set \"BAK={backup}\"");
            sb.AppendLine($"set \"EXE={exe}\"");
            sb.AppendLine($"set \"OK={marker}\"");
            sb.AppendLine($"set \"LOG={log}\"");
            sb.AppendLine($"echo %date% %time% guncelleme basladi {oldVersion} -^> {newVersion} >> \"%LOG%\"");
            // Uygulamanın kapanmasını bekle (en fazla ~60 s).
            sb.AppendLine("set /a N=0");
            sb.AppendLine(":bekle");
            sb.AppendLine($"tasklist /FI \"PID eq {pid}\" 2>nul | find \"{pid}\" >nul");
            sb.AppendLine("if errorlevel 1 goto kapandi");
            sb.AppendLine("set /a N+=1");
            sb.AppendLine($"if %N% GEQ 60 taskkill /F /PID {pid} >nul 2>&1");
            sb.AppendLine("ping -n 2 127.0.0.1 >nul");
            sb.AppendLine("goto bekle");
            sb.AppendLine(":kapandi");
            sb.AppendLine("ping -n 2 127.0.0.1 >nul");
            // Yedek
            sb.AppendLine($"robocopy \"%APP%\" \"%BAK%\" {files} /R:5 /W:1 /NP >> \"%LOG%\"");
            sb.AppendLine("if errorlevel 8 goto hata_yedek");
            // Kopyala
            sb.AppendLine("robocopy \"%NEW%\" \"%APP%\" /R:10 /W:1 /NP >> \"%LOG%\"");
            sb.AppendLine("if errorlevel 8 goto geri");
            // Yeni sürümü başlat ve açıldığını bekle (en fazla ~90 s).
            sb.AppendLine($"start \"\" \"%APP%\\%EXE%\" {UpdateProtocol.HealthArg} \"%OK%\"");
            sb.AppendLine("set /a N=0");
            sb.AppendLine(":kontrol");
            sb.AppendLine("if exist \"%OK%\" goto tamam");
            sb.AppendLine("set /a N+=1");
            sb.AppendLine("if %N% GEQ 90 goto geri");
            sb.AppendLine("ping -n 2 127.0.0.1 >nul");
            sb.AppendLine("goto kontrol");
            sb.AppendLine(":geri");
            sb.AppendLine("echo %date% %time% yeni surum acilamadi, yedek geri yukleniyor >> \"%LOG%\"");
            sb.AppendLine("taskkill /F /IM \"%EXE%\" >nul 2>&1");
            sb.AppendLine("ping -n 3 127.0.0.1 >nul");
            sb.AppendLine("robocopy \"%BAK%\" \"%APP%\" /R:10 /W:1 /NP >> \"%LOG%\"");
            sb.AppendLine("start \"\" \"%APP%\\%EXE%\"");
            sb.AppendLine("goto son");
            sb.AppendLine(":hata_yedek");
            sb.AppendLine("echo %date% %time% yedek alinamadi, guncelleme yapilmadi >> \"%LOG%\"");
            sb.AppendLine("start \"\" \"%APP%\\%EXE%\"");
            sb.AppendLine("goto son");
            sb.AppendLine(":tamam");
            sb.AppendLine($"echo %date% %time% guncelleme tamam: {newVersion} >> \"%LOG%\"");
            sb.AppendLine(":son");
            sb.AppendLine("endlocal");

            // cmd dosyayı OEM kod sayfasıyla okur (Türkçe yol karakterleri için).
            var oem = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
            File.WriteAllText(script, sb.ToString(), oem);

            var psi = new ProcessStartInfo("cmd.exe", "/c \"\"" + script + "\"\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = updDir
            };
            Process.Start(psi);

            AppLogger.Info($"Güncelleyici başlatıldı: {oldVersion} -> {newVersion}. Uygulama kapanıyor.");
        }

        // Yeni sürüm açıldığında (MainWindow yüklendikten sonra) çağrılır.
        public static void WriteHealthMarker(string markerPath)
        {
            try
            {
                File.WriteAllText(markerPath, UpdateProtocol.CurrentVersion.ToString());
                AppLogger.Info($"Güncelleme sonrası açılış doğrulandı: {UpdateProtocol.CurrentVersion}");
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Güncelleme işaret dosyası yazılamadı: " + ex.Message);
            }

            Cleanup();
        }

        // İndirme klasörlerini siler (uygula.cmd ve log kalır), en yeni 3 yedek
        // dışındakileri siler.
        private static void Cleanup()
        {
            try
            {
                string upd = Path.Combine(UpdateProtocol.AppDir, UpdateProtocol.StagingFolder);
                if (Directory.Exists(upd))
                {
                    foreach (string d in Directory.GetDirectories(upd))
                        Directory.Delete(d, recursive: true);
                }

                string bak = Path.Combine(UpdateProtocol.AppDir, UpdateProtocol.BackupFolder);
                if (Directory.Exists(bak))
                {
                    foreach (string d in Directory.GetDirectories(bak)
                                 .OrderByDescending(Directory.GetCreationTimeUtc)
                                 .Skip(3))
                        Directory.Delete(d, recursive: true);
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Güncelleme klasörleri temizlenemedi: " + ex.Message);
            }
        }
    }
}
