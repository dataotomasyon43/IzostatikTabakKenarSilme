using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace IzostatikTabakKenarSilme.Services.Update
{
    // Ağda görülen yeni sürüm.
    internal sealed class UpdateOffer
    {
        public IPAddress Source;
        public int Port;
        public Version Version;
        public string Machine;
    }

    // Saha kurulumu: geliştirme kopyalarının duyurularını dinler. Kendi
    // sürümünden YENİ bir sürüm duyurulunca OfferReceived verir (arka plan
    // thread'inde; çağıran UI thread'ine geçmeli). Eski ya da aynı sürüm
    // yok sayılır, sürüm hiçbir zaman geri alınmaz.
    internal sealed class UpdateReceiver : IDisposable
    {
        public event Action<UpdateOffer> OfferReceived;

        private readonly Version _current = UpdateProtocol.CurrentVersion;
        private UdpClient _udp;
        private volatile bool _stopped;

        public void Start()
        {
            try
            {
                _udp = new UdpClient();
                _udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _udp.Client.Bind(new IPEndPoint(IPAddress.Any, UpdateProtocol.UdpPort));
            }
            catch (Exception ex)
            {
                UpdateProtocol.Status = "Güncelleme dinlenemiyor: " + ex.Message;
                AppLogger.Warn("Güncelleme duyuruları dinlenemiyor: " + ex.Message);
                return;
            }

            UpdateProtocol.Status = $"Sürüm {_current}; ağda yeni sürüm bekleniyor";

            var t = new Thread(Loop) { IsBackground = true, Name = "GuncellemeDinle" };
            t.Start();
        }

        private void Loop()
        {
            var any = new IPEndPoint(IPAddress.Any, 0);

            while (!_stopped)
            {
                byte[] data;
                try
                {
                    data = _udp.Receive(ref any);
                }
                catch
                {
                    if (_stopped)
                        return;
                    Thread.Sleep(1000);
                    continue;
                }

                string text;
                try { text = Encoding.UTF8.GetString(data); }
                catch { continue; }

                if (!UpdateProtocol.TryParseAnnounce(text, out Version v, out int port, out string machine, out IPAddress sourceIp))
                    continue;

                if (v <= _current)
                    continue;

                // Laptopun birden çok adresi olabilir (ör. 192.168.1.x ve
                // 192.168.26.x): yalnız bu bilgisayarın alt ağındaki adres
                // kullanılır, diğerine bağlanılamaz.
                IPAddress source = sourceIp ?? any.Address;
                if (!UpdateProtocol.IsOnLocalSubnet(source))
                    continue;

                try
                {
                    OfferReceived?.Invoke(new UpdateOffer { Source = source, Port = port, Version = v, Machine = machine });
                }
                catch (Exception ex)
                {
                    AppLogger.Warn("Güncelleme duyurusu işlenemedi: " + ex.Message);
                }
            }
        }

        public void Dispose()
        {
            _stopped = true;
            try { _udp?.Close(); } catch { }
        }
    }
}
