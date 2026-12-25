using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace IzostatikTabakKenarSilme.Services
{
    // Operatör komutları (PLC'ye yazma). Hepsi PlcWriteQueue üzerinden,
    // geliş sırasıyla gider; böylece "bas → TRUE" ve "bırak → FALSE"
    // yazmalarının sırası hiçbir zaman karışmaz.
    //
    // Bu sınıf yalnızca operatörün açık bir eylemiyle (ekran butonu,
    // ışıklı buton) çağrılır; kendiliğinden hiçbir şey yazmaz. Tek istisna:
    // operatör bıraktığı hâlde FALSE yazılamamış bitler, bağlantı dönünce
    // yeniden FALSE yazılır (FlushPendingReleases, güvenli yön).
    // Dönen Task'ler hata durumunda istisna fırlatır; çağıran yakalar.
    public sealed class PlcCommands
    {
        private const int ReleaseRetryCount = 3;

        private readonly PlcService _plc;
        private readonly PlcWriteQueue _queue;

        // Bırakılırken FALSE yazılamamış basılı tutma bitleri: bağlantı
        // dönünce (HmiHeartbeat yazabildiğinde) yeniden FALSE gönderilir.
        // Aynı bite yeniden basılırsa listeden çıkar.
        private readonly HashSet<string> _pendingReleases = new HashSet<string>();

        public PlcCommands(PlcService plc, PlcWriteQueue queue)
        {
            _plc = plc ?? throw new ArgumentNullException(nameof(plc));
            _queue = queue ?? throw new ArgumentNullException(nameof(queue));
        }

        // Mode (INT) yazar: 0 Kapalı, 1 Güvenli, 2 Manuel, 3 Otomatik.
        public Task SetModeAsync(short mode)
        {
            return _queue.Enqueue(() => _plc.WriteIntTag(PlcTags.Mode, mode));
        }

        // ---------------- Reset (basılı tutma) ----------------
        // Bas: Mode = 1 (Güvenli) + HMI_Reset = TRUE
        // Bırak: HMI_Reset = FALSE
        // PLC: (Mode = 1 VEYA 3) VE HMI_Reset → TP 250 ms → Reset.

        public Task PressResetAsync()
        {
            return _queue.Enqueue(() =>
            {
                ClearPending(PlcTags.Reset);
                _plc.WriteIntTag(PlcTags.Mode, MachineModes.Guvenli);
                _plc.WriteBoolTag(PlcTags.Reset, true);
            });
        }

        // FALSE önemli (23 ve 58–71 numaralı alarmlar HMI_Reset TRUE iken
        // mühürlenemez): başarısız olursa birkaç kez denenir.
        public Task ReleaseResetAsync()
        {
            return ReleaseAsync(PlcTags.Reset);
        }

        // ---------------- Start / Stop (basılı tutma) ----------------

        public Task PressStartAsync()
        {
            return PressAsync(PlcTags.Start);
        }

        public Task ReleaseStartAsync()
        {
            return ReleaseAsync(PlcTags.Start);
        }

        public Task PressStopAsync()
        {
            return PressAsync(PlcTags.Stop);
        }

        public Task ReleaseStopAsync()
        {
            return ReleaseAsync(PlcTags.Stop);
        }

        // ---------------- Vardiya adedi sıfırla (basılı tutma) ----------------

        public Task PressShiftResetAsync()
        {
            return PressAsync(PlcTags.VardiyaReset);
        }

        public Task ReleaseShiftResetAsync()
        {
            return ReleaseAsync(PlcTags.VardiyaReset);
        }

        // ---------------- Boşaltma (kalıcı aç/kapa) ----------------

        public Task SetBosaltmaModuAsync(bool on)
        {
            return _queue.Enqueue(() => _plc.WriteBoolTag(PlcTags.BosaltmaModu, on));
        }

        public Task SetBosaltmaBaslaAsync(bool on)
        {
            return _queue.Enqueue(() => _plc.WriteBoolTag(PlcTags.BosaltmaBasla, on));
        }

        // ---------------- İstasyon ayarları ----------------
        // Parametre ve kalıcı (aç/kapa) buton yazmaları. Tag adları
        // PlcTags'ten gelir; yalnızca operatör değer girince / butona
        // basınca çağrılır.

        public Task WriteRealAsync(string tag, float value)
        {
            return _queue.Enqueue(() => _plc.WriteRealTag(tag, value));
        }

        public Task WriteRealArrayAsync(string tag, float[] values)
        {
            return _queue.Enqueue(() => _plc.WriteRealArray(tag, values));
        }

        public Task WriteLRealAsync(string tag, double value)
        {
            return _queue.Enqueue(() => _plc.WriteLRealTag(tag, value));
        }

        public Task WriteIntAsync(string tag, short value)
        {
            return _queue.Enqueue(() => _plc.WriteIntTag(tag, value));
        }

        public Task SetBoolAsync(string tag, bool value)
        {
            return _queue.Enqueue(() => _plc.WriteBoolTag(tag, value));
        }

        // Basılı tutma (push) butonu: bas → TRUE, bırak → FALSE (FALSE
        // başarısız olursa tekrar denenir).
        public Task PressMomentaryAsync(string tag)
        {
            return PressAsync(tag);
        }

        private Task PressAsync(string tag)
        {
            return _queue.Enqueue(() =>
            {
                ClearPending(tag);
                _plc.WriteBoolTag(tag, true);
            });
        }

        public Task ReleaseMomentaryAsync(string tag)
        {
            return ReleaseAsync(tag);
        }

        // Basılı tutma bitini FALSE'a çeker; hata olursa tekrar dener.
        private Task ReleaseAsync(string tag)
        {
            return _queue.Enqueue(() =>
            {
                Exception last = null;

                for (int attempt = 1; attempt <= ReleaseRetryCount; attempt++)
                {
                    try
                    {
                        _plc.WriteBoolTag(tag, false);
                        ClearPending(tag);
                        return;
                    }
                    catch (ObjectDisposedException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        last = ex;
                        AppLogger.Warn($"{tag} = FALSE yazılamadı (deneme {attempt}/{ReleaseRetryCount}): {ex.Message}");
                        Thread.Sleep(300);
                    }
                }

                // PLC'de TRUE kalmış olabilir: bağlantı dönünce yeniden
                // gönderilir (PLC tarafında da yaşam sinyali kesilince bu
                // bitler FALSE yapılır).
                lock (_pendingReleases)
                    _pendingReleases.Add(tag);

                AppLogger.Warn($"{tag} = FALSE yazılamadı; bağlantı dönünce yeniden gönderilecek.");
                throw last;
            });
        }

        private void ClearPending(string tag)
        {
            lock (_pendingReleases)
                _pendingReleases.Remove(tag);
        }

        /// <summary>
        /// Bırakılırken FALSE yazılamamış bitleri kuyruk üzerinden yeniden
        /// FALSE yazar (HmiHeartbeat, PLC'ye yazabildiğinde çağırır). Kuyruk
        /// sırası korunur: arada aynı bite yeniden basıldıysa yazılmaz.
        /// </summary>
        public void FlushPendingReleases()
        {
            string[] tags;

            lock (_pendingReleases)
            {
                if (_pendingReleases.Count == 0)
                    return;

                tags = new string[_pendingReleases.Count];
                _pendingReleases.CopyTo(tags);
            }

            foreach (string tag in tags)
            {
                Task t = _queue.Enqueue(() =>
                {
                    lock (_pendingReleases)
                    {
                        if (!_pendingReleases.Contains(tag))
                            return;
                    }

                    _plc.WriteBoolTag(tag, false);
                    ClearPending(tag);
                    AppLogger.Info($"{tag} = FALSE bağlantı dönünce yazıldı.");
                });

                // Hata olursa liste korunur, sonraki yaşam sinyalinde yeniden denenir.
                t.ContinueWith(x => { _ = x.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            }
        }
    }
}
