using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using IzostatikTabakKenarSilme.Controls;
using IzostatikTabakKenarSilme.Services;
using IzostatikTabakKenarSilme.Services.Tabak;

namespace IzostatikTabakKenarSilme.Pages
{
    /// <summary>
    /// AYARLAR > Çapak Kırma (istasyon 2, Bomse 2).
    ///
    /// Okuma (yalnız sayfa açıkken): parametreler, bomse ve modül aktüel
    /// pozisyonları, "geri" yön biti.
    /// Yazma (yalnız operatör eylemiyle):
    ///   - Parametre kutusunda onaylanan değer → ilgili tag.
    ///   - TEACH, Bomse İleri/Geri Dön, Modül İleri/Geri: basılı tuttukça TRUE.
    ///   - GERİ (HMI_Bomse2Yon): kalıcı.
    /// Ek koşullar PLC tarafında.
    /// </summary>
    public partial class CapakKirmaPage : Page
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        // Ayar satırı ↔ tag (INT ya da REAL).
        private sealed class Param
        {
            public ParameterField Field;
            public string Tag;
            public bool IsInt;
        }

        private readonly PlcService _plc;
        private readonly PlcCommands _commands;
        private readonly MachineState _state;

        private readonly List<Param> _params;
        private readonly List<PlcPushButton> _pushes;
        private readonly HashSet<ParameterField> _writingFields = new HashSet<ParameterField>();

        private bool? _readOk;

        public CapakKirmaPage(PlcService plc, PlcCommands commands, MachineState state)
        {
            _plc = plc ?? throw new ArgumentNullException(nameof(plc));
            _commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _state = state ?? throw new ArgumentNullException(nameof(state));

            InitializeComponent();

            _params = new List<Param>
            {
                new Param { Field = BomseBasPozField, Tag = PlcTags.CpkBomseBasPoz },
                new Param { Field = BitisAciField, Tag = PlcTags.CpkBitisAci },
                new Param { Field = GeriCekilmeAciField, Tag = PlcTags.CpkModGeriCekilmeAci },
                new Param { Field = TurSureField, Tag = PlcTags.CpkTurSure },
                new Param { Field = TurSayiField, Tag = PlcTags.CpkTurSayi, IsInt = true },
                new Param { Field = ModHizField, Tag = PlcTags.CpkModHiz, IsInt = true },
                new Param { Field = ModIvmeField, Tag = PlcTags.CpkModIvme, IsInt = true },
                new Param { Field = ModBasPozField, Tag = PlcTags.CpkModBasPoz }
            };

            foreach (Param p in _params)
            {
                Param param = p;
                param.Field.ValueEntered += (s, v) => WriteParameter(param, v);
            }

            TeachButton.PlcTag = PlcTags.CpkTeach;
            BomseIleriButton.PlcTag = PlcTags.CpkBomseIleri;
            BomseGeriButton.PlcTag = PlcTags.CpkBomseGeri;
            ModulIleriButton.PlcTag = PlcTags.CpkModulIleri;
            ModulGeriButton.PlcTag = PlcTags.CpkModulGeri;

            _pushes = new List<PlcPushButton>
            {
                TeachButton, BomseIleriButton, BomseGeriButton, ModulIleriButton, ModulGeriButton
            };

            foreach (PlcPushButton b in _pushes)
            {
                b.Commands = _commands;
                b.CommandFailed += (s, m) => ShowStatus(m, isError: true);
            }

            GeriYonButton.PlcTag = PlcTags.CpkBomseGeriYon;
            GeriYonButton.Commands = _commands;
            GeriYonButton.CommandFailed += (s, m) => ShowStatus(m, isError: true);

            ShowUnknown();

            new PagePoller(this, PollInterval, PollAsync, OnReadError);
        }

        // ---------------- Okuma ----------------

        private async Task PollAsync(CancellationToken ct)
        {
            if (!_state.IsConnected)
            {
                ShowUnknown();
                return;
            }

            var paramTags = _params.Select(p => new { p.Tag, p.IsInt }).ToList();

            var d = await Task.Run(() => new
            {
                Params = paramTags
                    .Select(p => p.IsInt ? (double)_plc.ReadIntTag(p.Tag) : _plc.ReadRealTag(p.Tag))
                    .ToList(),
                BomseAkt = _plc.ReadRealTag(PlcTags.CpkBomseAktPoz),
                ModAkt = _plc.ReadRealTag(PlcTags.CpkModAktPoz),
                GeriYon = _plc.ReadBoolTag(PlcTags.CpkBomseGeriYon),
                GeriPoz = _plc.ReadRealTag(PlcTags.CpkGeriPoz),
                GeriMesafe = _plc.ReadRealTag(PlcTags.CpkGeriMesafe)
            }, ct);

            if (ct.IsCancellationRequested)
                return;

            for (int i = 0; i < _params.Count; i++)
                ShowField(_params[i].Field, d.Params[i]);

            BomseAktPozField.SetValue(d.BomseAkt);
            ModAktPozField.SetValue(d.ModAkt);
            GeriYonButton.SetState(d.GeriYon);

            _geriPoz = d.GeriPoz;
            _geriMesafe = d.GeriMesafe;
            UpdateModulSinir();

            SetPushEnabled(true);

            UpdateTurSureHint();

            if (_readOk == false)
                ShowStatus(string.Empty, isError: false);

            _readOk = true;
        }

        // ---------------- Tur süresi önerisi ----------------

        // PLC'deki forma göre önerilen en kısa tur süresi; yalnız tavsiye,
        // girilen değer sınırlanmaz. Öneri arka planda bir kez hesaplanır
        // (form değişince yeniden).
        private readonly Services.Tabak.TabakLibrary _formLibrary = new Services.Tabak.TabakLibrary();
        private Services.Tabak.TurSuresiOnerisi.Sonuc _turOneri;
        private DateTime _turOneriTime;

        private async void UpdateTurSureHint()
        {
            try
            {
                if ((DateTime.Now - _turOneriTime).TotalSeconds > 10)
                {
                    _turOneriTime = DateTime.Now;
                    var lib = _formLibrary;
                    _turOneri = await System.Threading.Tasks.Task.Run(() => Services.Tabak.TurSuresiOnerisi.Hesapla(lib));
                }

                if (_turOneri == null)
                {
                    TurSureHintText.Visibility = Visibility.Collapsed;
                    return;
                }

                double oneri = _turOneri.OnerilenSn;
                string txt = oneri.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));
                bool kisa = TurSureField.Value.HasValue && TurSureField.Value.Value < oneri - 0.05;

                TurSureHintText.Text = kisa
                    ? $"⚠ Önerilen en az {txt} s ({_turOneri.FormAdi}). Daha kısa sürede modül köşelerde zorlanır."
                    : $"Önerilen en az {txt} s ({_turOneri.FormAdi})";
                TurSureHintText.SetResourceReference(TextBlock.ForegroundProperty, kisa ? "WarningColor" : "SecondaryText");
                TurSureHintText.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                AppLogger.Warn("Tur süresi önerisi gösterilemedi: " + ex.Message);
            }
        }

        private void OnReadError(Exception ex)
        {
            ShowUnknown();

            if (_readOk != false)
            {
                _readOk = false;
                AppLogger.Warn($"Çapak Kırma sayfası: okunamadı: {ex.Message}");
                ShowStatus("Değerler okunamadı: " + ex.Message, isError: true);
            }
        }

        private void ShowUnknown()
        {
            foreach (Param p in _params)
                ShowField(p.Field, null);

            BomseAktPozField.SetValue(null);
            ModAktPozField.SetValue(null);
            GeriYonButton.SetState(null);

            _geriPoz = null;
            _geriMesafe = null;
            UpdateModulSinir();

            // Basılıysa HoldButton "bırakıldı" verir (FALSE yazılır).
            SetPushEnabled(false);
        }

        private void SetPushEnabled(bool enabled)
        {
            foreach (PlcPushButton b in _pushes)
                b.IsEnabled = enabled;
        }

        private void ShowField(ParameterField field, double? value)
        {
            if (!_writingFields.Contains(field))
                field.SetValue(value);
        }

        // ---------------- Modül hareket sınırı ----------------

        private const string ModulAdi = "Çapak Kırma";
        private double? _geriPoz;      // PLC: başlama + kurs + geri mesafe
        private double? _geriMesafe;

        private double? Kurs()
        {
            if (!_geriPoz.HasValue || !_geriMesafe.HasValue || !ModBasPozField.Value.HasValue)
                return null;

            return ModulSinir.Kurs(_geriPoz.Value, ModBasPozField.Value.Value, _geriMesafe.Value);
        }

        private void UpdateModulSinir()
        {
            double? kurs = Kurs();

            if (!kurs.HasValue)
            {
                ModulSinirText.Visibility = Visibility.Collapsed;
                ModBasPozField.Min = 0;
                ModBasPozField.Max = 9999;
                ModBasPozField.Note = null;
                return;
            }

            double k = kurs.Value, gm = _geriMesafe.Value, bas = ModBasPozField.Value.Value;
            double maxBas = ModulSinir.MaxBasPoz(k, gm, false);

            ModBasPozField.Min = ModulSinir.MinPosMm;
            ModBasPozField.Max = Math.Max(ModulSinir.MinPosMm, Math.Floor(maxBas * 100) / 100);
            ModBasPozField.Note = $"{ModulSinir.Aciklama} Şu an kurs {ModulSinir.F(k)} mm, geri mesafe {ModulSinir.F(gm)} mm" +
                                  $" → başlama en fazla {ModulSinir.F(maxBas)} mm.";

            string err = ModulSinir.Kontrol(ModulAdi, bas, k, gm, false);

            ModulSinirText.Text = err == null
                ? $"Sınır {ModulSinir.F(ModulSinir.MinPosMm, 0)}–{ModulSinir.F(ModulSinir.MaxPosMm, 0)} mm · kurs {ModulSinir.F(k)} · geri mesafe {ModulSinir.F(gm)} · geri poz {ModulSinir.F(bas + k + gm)} mm"
                : "⚠ " + err;
            ModulSinirText.SetResourceReference(TextBlock.ForegroundProperty, err == null ? "SecondaryText" : "ErrorColor");
            ModulSinirText.Visibility = Visibility.Visible;
        }

        // ---------------- Parametre yazma ----------------

        private async void WriteParameter(Param param, double value)
        {
            ParameterField field = param.Field;

            if (field == ModBasPozField)
            {
                double? kurs = Kurs();
                string invalid = kurs.HasValue
                    ? ModulSinir.Kontrol(ModulAdi, value, kurs.Value, _geriMesafe.Value, false)
                    : null;

                if (invalid != null)
                {
                    AppLogger.Warn($"{ModulAdi}: {field.Label} = {value.ToString("F" + field.Decimals, Tr)} yazılmadı: {invalid}");
                    ShowStatus($"Yazılmadı ({field.Label}): {invalid}. Başlama pozisyonunu ya da geri mesafeyi azaltın.", isError: true);
                    return;
                }
            }
            string unit = string.IsNullOrEmpty(field.Unit) ? string.Empty : " " + field.Unit;
            string oldText = field.Value.HasValue ? field.Value.Value.ToString("F" + field.Decimals, Tr) : "—";
            string newText = value.ToString("F" + field.Decimals, Tr);
            string description = $"Çapak Kırma: {field.Label} {oldText} → {newText}{unit}";

            _writingFields.Add(field);
            field.SetBusy(true);

            try
            {
                if (param.IsInt)
                    await _commands.WriteIntAsync(param.Tag, (short)value);
                else
                    await _commands.WriteRealAsync(param.Tag, (float)value);

                AppLogger.Info($"Parametre yazıldı: {description}");
                ShowStatus($"Kaydedildi: {field.Label} = {newText}{unit}", isError: false);
                field.SetValue(value);
            }
            catch (Exception ex)
            {
                AppLogger.Error($"Parametre yazılamadı: {description}", ex);
                ShowStatus($"Yazılamadı ({field.Label}): {ex.Message}", isError: true);
            }
            finally
            {
                _writingFields.Remove(field);
                field.SetBusy(false);
            }
        }

        // ---------------- Durum satırı ----------------

        private void ShowStatus(string message, bool isError)
        {
            PageStatusText.Text = string.IsNullOrEmpty(message)
                ? string.Empty
                : $"{DateTime.Now:HH:mm:ss}  {message}";

            PageStatusText.SetResourceReference(
                TextBlock.ForegroundProperty,
                isError ? "ErrorColor" : "SecondaryText");
        }
    }
}
