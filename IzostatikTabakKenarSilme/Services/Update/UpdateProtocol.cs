using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace IzostatikTabakKenarSilme.Services.Update
{
    // Ağdan güncelleme: ortak sabitler ve yardımcılar.
    //
    // bin klasöründen çalışan (geliştirme) kopya sürümünü ağa duyurur ve
    // dosyalarını sunar (UpdatePublisher). Saha kurulumu duyuruları dinler,
    // kendinden yeni bir sürüm görünce operatöre sorar, dosyaları çekip
    // kendini günceller (UpdateReceiver + UpdateInstaller).
    //
    // Yalnız programın kendi dosyaları güncellenir (AppFiles): kök klasördeki
    // .exe / .dll / .config ve programla gelen CSV'ler. Receteler,
    // TabakFormlari, AlarmGecmisi, TagKayitlari vb. klasörlere dokunulmaz.
    internal static class UpdateProtocol
    {
        public const int UdpPort = 47811;   // duyuru (saha kurulumu dinler)
        public const int TcpPort = 47812;   // dosya sunucusu (geliştirme kopyası dinler)
        public const string Magic = "IZTKS-GUNCELLEME";
        public const int ProtocolVersion = 1;

        public const string StagingFolder = "_guncelleme";
        public const string BackupFolder = "_yedek";
        public const string HealthArg = "--guncelleme-kontrol";

        public static Version CurrentVersion => Assembly.GetExecutingAssembly().GetName().Version;

        public static string AppDir =>
            AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);

        public static string ExeName => Path.GetFileName(Assembly.GetExecutingAssembly().Location);

        // Programla gelen veri dosyaları (kök klasörde).
        private static readonly string[] ExtraFiles = { "PlcTaglari.csv", "AlarmMetinleri.csv" };

        // plctag.dll'i libplctag çalışırken mimariye göre (x86 / x64) kendisi
        // çıkarır; laptoptaki kopya HMI'ye uymayabilir, gönderilmez.
        private static readonly string[] ExcludedFiles = { "plctag.dll" };

        // Güncellenecek dosyaların adları (yalnız kök klasör).
        public static List<string> AppFiles()
        {
            var list = new List<string>();

            foreach (string path in Directory.GetFiles(AppDir))
            {
                string name = Path.GetFileName(path);
                string lower = name.ToLowerInvariant();

                if (ExcludedFiles.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)))
                    continue;
                if (lower.Contains(".vshost."))
                    continue;

                if (lower.EndsWith(".exe") || lower.EndsWith(".dll") || lower.EndsWith(".exe.config")
                    || ExtraFiles.Any(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)))
                {
                    list.Add(name);
                }
            }

            return list;
        }

        // Dosya adı güvenli mi (klasör / üst klasör içermez).
        public static bool IsSafeName(string name)
        {
            return !string.IsNullOrWhiteSpace(name)
                && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0
                && name != "." && name != "..";
        }

        public static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", string.Empty);
            }
        }

        public sealed class Entry
        {
            public string Name;
            public long Size;
            public string Hash;
        }

        // ---------------- Duyuru ----------------

        public static string FormatAnnounce(Version version)
        {
            return string.Join("|", Magic, ProtocolVersion.ToString(CultureInfo.InvariantCulture),
                version.ToString(), TcpPort.ToString(CultureInfo.InvariantCulture),
                Environment.MachineName.Replace("|", "_"));
        }

        public static bool TryParseAnnounce(string text, out Version version, out int port, out string machine)
        {
            version = null;
            port = 0;
            machine = null;

            string[] p = (text ?? string.Empty).Split('|');
            if (p.Length < 5 || p[0] != Magic || p[1] != ProtocolVersion.ToString(CultureInfo.InvariantCulture))
                return false;

            if (!Version.TryParse(p[2], out version))
                return false;
            if (!int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out port) || port <= 0 || port > 65535)
                return false;

            machine = p[4];
            return true;
        }

        // Bu bilgisayarın her ağ kartının yayın (broadcast) adresi + 255.255.255.255.
        // Laptopta Wi-Fi ve Ethernet birlikteyken genel yayın yalnız birinden
        // çıkabildiği için her karta ayrı gönderilir.
        public static List<IPAddress> BroadcastAddresses()
        {
            var list = new List<IPAddress> { IPAddress.Broadcast };

            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up
                        || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;

                    foreach (var ua in nic.GetIPProperties().UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily != AddressFamily.InterNetwork || ua.IPv4Mask == null)
                            continue;

                        byte[] ip = ua.Address.GetAddressBytes();
                        byte[] mask = ua.IPv4Mask.GetAddressBytes();
                        if (mask.Length != 4 || mask.All(b => b == 0))
                            continue;

                        var b2 = new byte[4];
                        for (int i = 0; i < 4; i++)
                            b2[i] = (byte)(ip[i] | ~mask[i]);

                        var bc = new IPAddress(b2);
                        if (!list.Contains(bc))
                            list.Add(bc);
                    }
                }
            }
            catch
            {
                // Ağ kartları okunamazsa yalnız genel yayın kullanılır.
            }

            return list;
        }

        // ---------------- Akış yardımcıları ----------------

        // '\n' ile biten bir satır okur (en fazla 4096 bayt).
        public static string ReadLine(Stream s)
        {
            var bytes = new List<byte>();
            while (bytes.Count < 4096)
            {
                int b = s.ReadByte();
                if (b < 0)
                    return bytes.Count == 0 ? null : Encoding.UTF8.GetString(bytes.ToArray());
                if (b == '\n')
                    return Encoding.UTF8.GetString(bytes.ToArray()).TrimEnd('\r');
                bytes.Add((byte)b);
            }
            throw new IOException("Satır çok uzun.");
        }

        public static void WriteLine(Stream s, string line)
        {
            byte[] b = Encoding.UTF8.GetBytes(line + "\n");
            s.Write(b, 0, b.Length);
        }

        // Çalışma durumu (Servis sayfasında gösterilir).
        public static string Status { get; set; } = "—";
    }
}
