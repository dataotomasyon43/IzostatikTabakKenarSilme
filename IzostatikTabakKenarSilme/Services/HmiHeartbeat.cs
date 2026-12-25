using System;
using System.Threading;

namespace IzostatikTabakKenarSilme.Services
{
    /// <summary>
    /// HMI yaşam sinyali: PLC bağlıyken HMI_Heartbeat (INT) her 500 ms'de bir
    /// artırılır. PLC bu değerin değişmediği süreyi sayar; 3 s değişmezse
    /// HMI'yi kopuk sayar ve basılı tutma bitlerini (jog, poz git, öğren...)
    /// FALSE yapar. Böylece buton basılıyken bağlantı koparsa, PC kilitlenirse
    /// ya da uygulama kapanırsa hareket kendiliğinden durur.
    ///
    /// Yazma başarılı olunca, daha önce bırakılırken FALSE yazılamamış bitler
    /// (PlcCommands.FlushPendingReleases) de gönderilir.
    ///
    /// Okuma döngüsünü ve operatör komut kuyruğunu beklemez: ayrı bir
    /// zamanlayıcıda çalışır; önceki yazma bitmeden yenisi başlamaz.
    /// </summary>
    public sealed class HmiHeartbeat : IDisposable
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(500);

        private readonly PlcService _plc;
        private readonly PlcCommands _commands;
        private readonly Func<bool> _isConnected;
        private readonly Timer _timer;

        private short _counter;
        private int _busy;
        private bool _failedLogged;
        private volatile bool _disposed;

        public HmiHeartbeat(PlcService plc, PlcCommands commands, Func<bool> isConnected)
        {
            _plc = plc ?? throw new ArgumentNullException(nameof(plc));
            _commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _isConnected = isConnected ?? throw new ArgumentNullException(nameof(isConnected));
            _timer = new Timer(Tick, null, Timeout.Infinite, Timeout.Infinite);
        }

        public void Start()
        {
            _timer.Change(Interval, Interval);
        }

        private void Tick(object state)
        {
            if (_disposed || !_isConnected())
                return;

            // Önceki yazma sürüyorsa (ör. tag zaman aşımı) bu turu atla.
            if (Interlocked.Exchange(ref _busy, 1) == 1)
                return;

            try
            {
                _counter = _counter == short.MaxValue ? (short)0 : (short)(_counter + 1);
                _plc.WriteIntTag(PlcTags.HmiHeartbeat, _counter);

                if (_failedLogged)
                {
                    _failedLogged = false;
                    AppLogger.Info("HMI yaşam sinyali yeniden yazılıyor.");
                }

                _commands.FlushPendingReleases();
            }
            catch (ObjectDisposedException)
            {
                // Kapanış sırası: yok say.
            }
            catch (Exception ex)
            {
                if (!_failedLogged)
                {
                    _failedLogged = true;
                    AppLogger.Warn($"HMI yaşam sinyali yazılamadı ({PlcTags.HmiHeartbeat}): {ex.Message}");
                }
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _timer.Dispose();
        }
    }
}
