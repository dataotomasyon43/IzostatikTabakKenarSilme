using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace IzostatikTabakKenarSilme.Services.Update
{
    // Geliştirme kopyası (bin klasöründen çalışan): sürümünü 3 saniyede bir
    // ağa duyurur ve programın dosyalarını TCP üzerinden sunar.
    //
    // Protokol (her bağlantıda tek istek, satırlar UTF-8, '\n' ile biter):
    //   "MANIFEST"   -> "ad|boyut|sha256" satırları, sonda "END"
    //   "GET <ad>"   -> 8 bayt uzunluk (Int64, little-endian) + dosya baytları
    //                   (ad listede yoksa uzunluk -1)
    internal sealed class UpdatePublisher : IDisposable
    {
        private static readonly TimeSpan AnnounceInterval = TimeSpan.FromSeconds(3);

        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private readonly Version _version = UpdateProtocol.CurrentVersion;
        private List<UpdateProtocol.Entry> _manifest = new List<UpdateProtocol.Entry>();
        private TcpListener _listener;

        public void Start()
        {
            Task.Run(() => Run(_cts.Token));
        }

        private void Run(CancellationToken ct)
        {
            try
            {
                _manifest = UpdateProtocol.AppFiles()
                    .Select(n =>
                    {
                        string p = Path.Combine(UpdateProtocol.AppDir, n);
                        return new UpdateProtocol.Entry { Name = n, Size = new FileInfo(p).Length, Hash = UpdateProtocol.Sha256(p) };
                    })
                    .ToList();

                _listener = new TcpListener(IPAddress.Any, UpdateProtocol.TcpPort);
                _listener.Start();
            }
            catch (Exception ex)
            {
                UpdateProtocol.Status = "Yayın başlatılamadı: " + ex.Message;
                AppLogger.Warn("Güncelleme yayını başlatılamadı: " + ex.Message);
                return;
            }

            UpdateProtocol.Status = $"Sürüm {_version} ağa yayınlanıyor ({_manifest.Count} dosya)";
            AppLogger.Info($"Güncelleme yayını: sürüm {_version}, {_manifest.Count} dosya, TCP {UpdateProtocol.TcpPort}.");

            var acceptThread = new Thread(AcceptLoop) { IsBackground = true, Name = "GuncellemeSunucu" };
            acceptThread.Start();

            AnnounceLoop(ct);
        }

        private void AnnounceLoop(CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                // Kartlar değişebilir (kablo takıldı, Wi-Fi koptu): her turda yeniden.
                foreach (var net in UpdateProtocol.LocalNetworks())
                {
                    byte[] msg = Encoding.UTF8.GetBytes(UpdateProtocol.FormatAnnounce(_version, net.Address));

                    try
                    {
                        // O kartın adresine bağlı soket: paket o karttan, o
                        // kartın kaynak adresiyle çıkar.
                        using (var udp = new UdpClient(new IPEndPoint(net.Address, 0)))
                        {
                            udp.EnableBroadcast = true;
                            udp.Send(msg, msg.Length, new IPEndPoint(net.Broadcast, UpdateProtocol.UdpPort));
                            udp.Send(msg, msg.Length, new IPEndPoint(IPAddress.Broadcast, UpdateProtocol.UdpPort));
                        }
                    }
                    catch
                    {
                        // Kart yoksa / ağ kapalıysa sessizce geç.
                    }
                }

                if (ct.WaitHandle.WaitOne(AnnounceInterval))
                    break;
            }
        }

        private void AcceptLoop()
        {
            while (!_cts.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = _listener.AcceptTcpClient();
                }
                catch
                {
                    return; // dinleyici kapatıldı
                }

                ThreadPool.QueueUserWorkItem(_ => Serve(client));
            }
        }

        private void Serve(TcpClient client)
        {
            using (client)
            {
                try
                {
                    client.ReceiveTimeout = 10000;
                    client.SendTimeout = 30000;
                    var s = client.GetStream();

                    string req = UpdateProtocol.ReadLine(s) ?? string.Empty;

                    if (req == "MANIFEST")
                    {
                        foreach (var e in _manifest)
                            UpdateProtocol.WriteLine(s, $"{e.Name}|{e.Size}|{e.Hash}");
                        UpdateProtocol.WriteLine(s, "END");
                    }
                    else if (req.StartsWith("GET ", StringComparison.Ordinal))
                    {
                        string name = req.Substring(4);
                        var entry = _manifest.FirstOrDefault(x => x.Name == name);

                        if (entry == null)
                        {
                            s.Write(BitConverter.GetBytes(-1L), 0, 8);
                            return;
                        }

                        string path = Path.Combine(UpdateProtocol.AppDir, entry.Name);
                        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        {
                            s.Write(BitConverter.GetBytes(fs.Length), 0, 8);
                            fs.CopyTo(s);
                        }
                    }

                    AppLogger.Info($"Güncelleme isteği ({client.Client.RemoteEndPoint}): {req}");
                }
                catch (Exception ex)
                {
                    AppLogger.Warn("Güncelleme isteği karşılanamadı: " + ex.Message);
                }
            }
        }

        public void Dispose()
        {
            _cts.Cancel();
            try { _listener?.Stop(); } catch { }
        }
    }
}
