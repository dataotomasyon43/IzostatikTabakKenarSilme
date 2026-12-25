using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace IzostatikTabakKenarSilme.Services
{
    /// <summary>
    /// Saha PC'sinin Windows saatini PLC saatine göre düzeltir. PC'nin
    /// anakart pili bitince saat her açılışta kayıyor; PLC'nin pilli saati
    /// doğru. Arıza geçmişi ve loglar Windows saatiyle tutulduğu için önemli.
    ///
    /// PLC bağlıyken ilk fırsatta ve sonra saatte bir HMI_PlcSaat
    /// (yıl, ay, gün, saat, dakika, saniye; tek istekte) okunur. Değer
    /// makulse ve iki ardışık okuma tutarlıysa, Windows saati 60 s'den fazla
    /// farklıysa SetLocalTime ile düzeltilir.
    ///
    /// Yalnız sahada çalışır: geliştirme bilgisayarının (bin klasörü) saatine
    /// dokunulmaz.
    /// </summary>
    public sealed class PlcClockSync : IDisposable
    {
        private static readonly TimeSpan RetryInterval = TimeSpan.FromMinutes(1);
        private static readonly TimeSpan SyncInterval = TimeSpan.FromHours(1);
        private static readonly TimeSpan MaxDrift = TimeSpan.FromSeconds(60);

        private readonly PlcService _plc;
        private readonly Func<bool> _isConnected;
        private readonly Action<string, bool> _showMessage;
        private readonly Timer _timer;

        private DateTime _nextSyncUtc = DateTime.MinValue;
        private string _lastProblem;
        private int _busy;
        private volatile bool _disposed;

        public PlcClockSync(PlcService plc, Func<bool> isConnected, Action<string, bool> showMessage)
        {
            _plc = plc ?? throw new ArgumentNullException(nameof(plc));
            _isConnected = isConnected ?? throw new ArgumentNullException(nameof(isConnected));
            _showMessage = showMessage;
            _timer = new Timer(Tick, null, Timeout.Infinite, Timeout.Infinite);
        }

        public void Start()
        {
            // Bağlantı kurulunca en geç 10 s içinde ilk kontrol yapılır.
            _timer.Change(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10));
        }

        private void Tick(object state)
        {
            if (_disposed || !_isConnected() || DateTime.UtcNow < _nextSyncUtc)
                return;

            if (Interlocked.Exchange(ref _busy, 1) == 1)
                return;

            try
            {
                _nextSyncUtc = DateTime.UtcNow + (TrySync() ? SyncInterval : RetryInterval);
            }
            finally
            {
                Interlocked.Exchange(ref _busy, 0);
            }
        }

        // true: kontrol tamamlandı (gerekiyorsa düzeltildi); false: tekrar denenecek.
        private bool TrySync()
        {
            DateTime plcTime;

            try
            {
                DateTime? first = ReadPlcTime();
                DateTime? second = ReadPlcTime();

                if (first == null || second == null)
                {
                    Problem($"{PlcTags.PlcSaat} geçersiz bir tarih içeriyor; Windows saati değiştirilmedi.");
                    return false;
                }

                // İki okuma birkaç saniye içinde olmalı (bozuk / yarım veri ayıklanır).
                if (Math.Abs((second.Value - first.Value).TotalSeconds) > 5)
                {
                    Problem($"{PlcTags.PlcSaat} iki okumada tutarsız; Windows saati değiştirilmedi.");
                    return false;
                }

                plcTime = second.Value;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
            catch (Exception ex)
            {
                Problem($"{PlcTags.PlcSaat} okunamadı: {ex.Message}");
                return false;
            }

            DateTime pcTime = DateTime.Now;
            TimeSpan drift = pcTime - plcTime;

            if (drift.Duration() <= MaxDrift)
            {
                _lastProblem = null;
                return true;
            }

            try
            {
                SetWindowsLocalTime(plcTime);
                _lastProblem = null;

                string text = $"Bilgisayar saati PLC saatine göre düzeltildi: " +
                              $"{pcTime:dd.MM.yyyy HH:mm:ss} → {plcTime:dd.MM.yyyy HH:mm:ss}";
                AppLogger.Info(text);
                _showMessage?.Invoke("Bilgisayar saati PLC saatine göre düzeltildi.", false);
                return true;
            }
            catch (Exception ex)
            {
                Problem($"Windows saati değiştirilemedi (PLC {plcTime:dd.MM.yyyy HH:mm:ss}, " +
                        $"PC {pcTime:dd.MM.yyyy HH:mm:ss}): {ex.Message}");
                return false;
            }
        }

        private DateTime? ReadPlcTime()
        {
            short[] v = _plc.ReadIntArray(PlcTags.PlcSaat, 6);

            int year = v[0], month = v[1], day = v[2], hour = v[3], minute = v[4], second = v[5];

            if (year < 2024 || year > 2099 || month < 1 || month > 12 || day < 1
                || day > DateTime.DaysInMonth(year, month)
                || hour < 0 || hour > 23 || minute < 0 || minute > 59 || second < 0 || second > 59)
                return null;

            return new DateTime(year, month, day, hour, minute, second, DateTimeKind.Local);
        }

        // Aynı sorun tekrar tekrar loglanmasın.
        private void Problem(string text)
        {
            if (text == _lastProblem)
                return;

            _lastProblem = text;
            AppLogger.Warn(text);
        }

        // ---------------- Windows ----------------

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEMTIME
        {
            public ushort Year;
            public ushort Month;
            public ushort DayOfWeek;
            public ushort Day;
            public ushort Hour;
            public ushort Minute;
            public ushort Second;
            public ushort Milliseconds;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetLocalTime(ref SYSTEMTIME time);

        private static void SetWindowsLocalTime(DateTime t)
        {
            var st = new SYSTEMTIME
            {
                Year = (ushort)t.Year,
                Month = (ushort)t.Month,
                DayOfWeek = (ushort)t.DayOfWeek,
                Day = (ushort)t.Day,
                Hour = (ushort)t.Hour,
                Minute = (ushort)t.Minute,
                Second = (ushort)t.Second,
                Milliseconds = 0
            };

            if (!SetLocalTime(ref st))
                throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        public void Dispose()
        {
            _disposed = true;
            _timer.Dispose();
        }
    }
}
