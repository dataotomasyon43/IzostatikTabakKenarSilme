using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using IzostatikTabakKenarSilme.Controls;
using IzostatikTabakKenarSilme.Services;
using IzostatikTabakKenarSilme.Services.Tabak;

namespace IzostatikTabakKenarSilme.Pages
{
    /// <summary>
    /// Bomse + modül (+ takım) istasyonunun tag'leri ve metinleri.
    /// Takım alanları (ToolHiz, ToolYon, ToolStart) boşsa takım satırı ve
    /// butonu gizlenir.
    /// </summary>
    public sealed class BomseIstasyonConfig
    {
        public string Title;            // "Zımpara-1"
        public string Subtitle;
        public string ImageAsset;       // "/Assets/Zimpara1.png"

        // Bomse
        public string BomseBasPoz;      // REAL, °
        public string DokunmaAci;       // REAL, ° yaklaşma açısı, 0 kapalı (yoksa satır gizlenir)
        public string BomseAktPoz;      // REAL, °, gösterge
        public string BitisAci;         // REAL, °
        public string GeriCekilmeAci;   // REAL, °
        public string TurSure;          // REAL, s
        public string TurSayi;          // INT, adet
        public string BomseYon;         // BOOL, kalıcı ("geri")
        public string BomseJogP;        // BOOL, basılı tutma
        public string BomseJogN;        // BOOL, basılı tutma

        // Takım (zımpara / sünger motoru)
        public string ToolHizLabel;     // "Taşlama Hızı"
        public string ToolHiz;          // INT, % (0-99)
        public string ToolYon;          // BOOL, kalıcı ("geri")
        public string ToolStartText;    // "ZIMPARA DÖN"
        public string ToolStart;        // BOOL, kalıcı

        // Modül
        public string ModHiz;           // INT, %
        public string ModIvme;          // INT ya da REAL (ModIvmeIsReal), %
        public bool ModIvmeIsReal;
        public string ModAktPoz;        // REAL, mm, gösterge
        public string ModBasPoz;        // REAL, mm
        public string GeriPoz;          // REAL, mm, PLC hesaplar (başlama + kurs + geri mesafe)
        public string GeriMesafe;       // REAL, mm (zımparalar / süngerler ortak)
        public string Teach;            // BOOL, basılı tutma
        public string ModJogP;          // BOOL, basılı tutma
        public string ModJogN;          // BOOL, basılı tutma
    }

    /// <summary>
    /// AYARLAR > bomse + modül istasyonları (Zımpara, Sünger...) için ortak sayfa.
    ///
    /// Okuma (yalnız sayfa açıkken): parametreler, aktüel pozisyonlar,
    /// kalıcı butonların durumu.
    /// Yazma (yalnız operatör eylemiyle):
    ///   - Parametre kutusunda onaylanan değer → ilgili tag.
    ///   - TEACH, bomse / modül ileri-geri: basılı tuttukça TRUE.
    ///   - GERİ (bomse ve takım yönü), takım çalıştırma: kalıcı.
    /// Ek koşullar PLC tarafında.
    /// </summary>
    public partial class BomseIstasyonPage : Page
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        private sealed class Param
        {
            public ParameterField Field;
            public string Tag;
            public bool IsInt;

            // Yazmadan önce kontrol: hata metni ya da null (yazılabilir).
            public Func<double, string> Validate;
        }

        private readonly PlcService _plc;
        private readonly PlcCommands _commands;
        private readonly MachineState _state;
        private readonly BomseIstasyonConfig _cfg;

        private readonly List<Param> _params = new List<Param>();
        private readonly List<PlcPushButton> _pushes = new List<PlcPushButton>();
        private readonly List<PlcToggleButton> _toggles = new List<PlcToggleButton>();
        private readonly HashSet<ParameterField> _writingFields = new HashSet<ParameterField>();

        private bool? _readOk;

        public BomseIstasyonPage(PlcService plc, PlcCommands commands, MachineState state,
            BomseIstasyonConfig config)
        {
            _plc = plc ?? throw new ArgumentNullException(nameof(plc));
            _commands = commands ?? throw new ArgumentNullException(nameof(commands));
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _cfg = config ?? throw new ArgumentNullException(nameof(config));

            InitializeComponent();

            TitleText.Text = _cfg.Title;
            SubtitleText.Text = _cfg.Subtitle ?? string.Empty;
            LoadImage(_cfg.ImageAsset);

            // Parametreler
            AddParam(BomseBasPozField, _cfg.BomseBasPoz, false);
            Param yaklasma = AddParam(DokunmaAciField, _cfg.DokunmaAci, false);
            AddParam(BitisAciField, _cfg.BitisAci, false);
            AddParam(GeriCekilmeAciField, _cfg.GeriCekilmeAci, false);
            AddParam(TurSureField, _cfg.TurSure, false);
            AddParam(TurSayiField, _cfg.TurSayi, true);
            AddParam(ModHizField, _cfg.ModHiz, true);
            AddParam(ModIvmeField, _cfg.ModIvme, !_cfg.ModIvmeIsReal);
            Param basPoz = AddParam(ModBasPozField, _cfg.ModBasPoz, false);

            // Modül hareket sınırı (başlama + kurs + geri mesafe; yaklaşma açıksa + kurs)
            if (basPoz != null)
                basPoz.Validate = v => SinirHatasi(v, YaklasmaAcik());
            if (yaklasma != null)
                yaklasma.Validate = v => v > 0 && ModBasPozField.Value.HasValue
                    ? SinirHatasi(ModBasPozField.Value.Value, true)
                    : null;

            // Basılı tutma butonları
            AddPush(TeachButton, _cfg.Teach, "Başlama Poz Teach");
            AddPush(BomseIleriButton, _cfg.BomseJogP, "Bomse İleri Dön");
            AddPush(BomseGeriButton, _cfg.BomseJogN, "Bomse Geri Dön");
            AddPush(ModulIleriButton, _cfg.ModJogP, "Modül İleri");
            AddPush(ModulGeriButton, _cfg.ModJogN, "Modül Geri");

            // Kalıcı butonlar
            AddToggle(BomseYonButton, _cfg.BomseYon, "Bomse Geri Yön");

            // Takım (yoksa gizli)
            bool hasTool = !string.IsNullOrEmpty(_cfg.ToolHiz);

            if (hasTool)
            {
                ToolHizField.Label = _cfg.ToolHizLabel ?? "Takım Hızı";
                AddParam(ToolHizField, _cfg.ToolHiz, true);
                AddToggle(ToolYonButton, _cfg.ToolYon, (_cfg.ToolHizLabel ?? "Takım") + " Geri Yön");
            }
            else
            {
                ToolHizField.Visibility = Visibility.Collapsed;
                ToolYonButton.Visibility = Visibility.Collapsed;
            }

            if (!string.IsNullOrEmpty(_cfg.ToolStart))
            {
                ToolStartButton.Content = _cfg.ToolStartText ?? "TAKIM DÖN";
                AddToggle(ToolStartButton, _cfg.ToolStart, _cfg.ToolStartText ?? "Takım Dön");
            }
            else
            {
                ButtonsPanel.Children.Remove(ToolStartButton);
                ButtonsPanel.Columns = 4;
            }

            PageStatusText.Text = string.IsNullOrEmpty(_cfg.ToolStart)
                ? "Turuncu butonlar basılı tuttukça çalışır. GERİ: bir basışta açılır, bir basışta kapanır."
                : $"Turuncu butonlar basılı tuttukça çalışır. GERİ ve {ToolStartButton.Content}: bir basışta açılır, bir basışta kapanır.";

            ShowUnknown();

            new PagePoller(this, PollInterval, PollAsync, OnReadError);
        }

        private void LoadImage(string asset)
        {
            if (string.IsNullOrEmpty(asset))
                return;

            try
            {
                StationImage.Source = new BitmapImage(new Uri("pack://application:,,," + asset));
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"{_cfg.Title}: görsel yüklenemedi ({asset}): {ex.Message}");
            }
        }

        private Param AddParam(ParameterField field, string tag, bool isInt)
        {
            if (string.IsNullOrEmpty(tag))
            {
                field.Visibility = Visibility.Collapsed;
                return null;
            }

            var param = new Param { Field = field, Tag = tag, IsInt = isInt };
            _params.Add(param);
            field.ValueEntered += (s, v) => WriteParameter(param, v);
            return param;
        }

        private void AddPush(PlcPushButton button, string tag, string description)
        {
            button.PlcTag = tag;
            button.Description = $"{_cfg.Title} {description}";
            button.Commands = _commands;
            button.CommandFailed += (s, m) => ShowStatus(m, isError: true);
            _pushes.Add(button);
        }

        private void AddToggle(PlcToggleButton button, string tag, string description)
        {
            button.PlcTag = tag;
            button.Description = $"{_cfg.Title} {description}";
            button.Commands = _commands;
            button.CommandFailed += (s, m) => ShowStatus(m, isError: true);
            _toggles.Add(button);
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
            var toggleTags = _toggles.Select(t => t.PlcTag).ToList();
            string bomseAktTag = _cfg.BomseAktPoz;
            string modAktTag = _cfg.ModAktPoz;
            string geriPozTag = _cfg.GeriPoz;
            string geriMesafeTag = _cfg.GeriMesafe;

            var d = await Task.Run(() => new
            {
                Params = paramTags
                    .Select(p => p.IsInt ? (double)_plc.ReadIntTag(p.Tag) : _plc.ReadRealTag(p.Tag))
                    .ToList(),
                BomseAkt = string.IsNullOrEmpty(bomseAktTag) ? (double?)null : _plc.ReadRealTag(bomseAktTag),
                ModAkt = string.IsNullOrEmpty(modAktTag) ? (double?)null : _plc.ReadRealTag(modAktTag),
                GeriPoz = string.IsNullOrEmpty(geriPozTag) ? (double?)null : _plc.ReadRealTag(geriPozTag),
                GeriMesafe = string.IsNullOrEmpty(geriMesafeTag) ? (double?)null : _plc.ReadRealTag(geriMesafeTag),
                Toggles = toggleTags.Select(t => _plc.ReadBoolTag(t)).ToList()
            }, ct);

            if (ct.IsCancellationRequested)
                return;

            for (int i = 0; i < _params.Count; i++)
                ShowField(_params[i].Field, d.Params[i]);

            BomseAktPozField.SetValue(d.BomseAkt);
            ModAktPozField.SetValue(d.ModAkt);

            for (int i = 0; i < _toggles.Count; i++)
                _toggles[i].SetState(d.Toggles[i]);

            _geriPoz = d.GeriPoz;
            _geriMesafe = d.GeriMesafe;
            UpdateModulSinir();

            SetPushEnabled(true);

            UpdateTurSureHint();

            if (_readOk == false)
                ShowStatus(string.Empty, isError: false);

            _readOk = true;
        }

        // ---------------- Modül hareket sınırı ----------------

        private double? _geriPoz;      // PLC: başlama + kurs + geri mesafe
        private double? _geriMesafe;

        // Yüklü formun kursu (PLC'deki geri pozisyondan); bilinmiyorsa null.
        private double? Kurs()
        {
            if (!_geriPoz.HasValue || !_geriMesafe.HasValue || !ModBasPozField.Value.HasValue)
                return null;

            return ModulSinir.Kurs(_geriPoz.Value, ModBasPozField.Value.Value, _geriMesafe.Value);
        }

        private bool YaklasmaAcik()
        {
            return DokunmaAciField.Visibility == Visibility.Visible
                && DokunmaAciField.Value.HasValue && DokunmaAciField.Value.Value > 0;
        }

        // Başlama pozisyonu ve yaklaşma durumuna göre sınır hatası (null: uygun).
        private string SinirHatasi(double basPoz, bool yaklasma)
        {
            double? kurs = Kurs();

            if (!kurs.HasValue)
                return null;   // bilinmiyor: PLC kendi limitini uygular

            string err = ModulSinir.Kontrol(_cfg.Title, basPoz, kurs.Value, _geriMesafe.Value, yaklasma);
            return err == null ? null : err + ". Başlama pozisyonunu ya da geri mesafeyi azaltın.";
        }

        // Başlama Poz kutusunun izin verilen aralığını ve açıklamasını, kartın
        // altındaki bilgi satırını günceller.
        private void UpdateModulSinir()
        {
            double? kurs = Kurs();

            if (!kurs.HasValue)
            {
                ModulSinirText.Visibility = Visibility.Collapsed;
                ModBasPozField.Min = 0;
                ModBasPozField.Max = 9999;
                ModBasPozField.Note = null;
                DokunmaAciField.Note = null;
                return;
            }

            double k = kurs.Value, gm = _geriMesafe.Value, bas = ModBasPozField.Value.Value;
            bool yak = YaklasmaAcik();
            double maxBas = ModulSinir.MaxBasPoz(k, gm, yak);

            ModBasPozField.Min = ModulSinir.MinPosMm;
            ModBasPozField.Max = Math.Max(ModulSinir.MinPosMm, Math.Floor(maxBas * 100) / 100);
            ModBasPozField.Note = $"{ModulSinir.Aciklama} Şu an kurs {ModulSinir.F(k)} mm, geri mesafe {ModulSinir.F(gm)} mm" +
                                  (yak ? ", yaklaşma açık (kurs bir kez daha eklenir)" : string.Empty) +
                                  $" → başlama en fazla {ModulSinir.F(maxBas)} mm.";

            string yakErr = ModulSinir.Kontrol(_cfg.Title, bas, k, gm, true);
            DokunmaAciField.Note = yakErr == null ? null : "Yaklaşma açılırsa modül hareket sınırı aşılır: " + yakErr;

            string err = ModulSinir.Kontrol(_cfg.Title, bas, k, gm, yak);

            ModulSinirText.Text = err == null
                ? $"Sınır {ModulSinir.F(ModulSinir.MinPosMm, 0)}–{ModulSinir.F(ModulSinir.MaxPosMm, 0)} mm · kurs {ModulSinir.F(k)} · geri mesafe {ModulSinir.F(gm)} · geri poz {ModulSinir.F(bas + k + gm)} mm"
                : "⚠ " + err;
            ModulSinirText.SetResourceReference(TextBlock.ForegroundProperty, err == null ? "SecondaryText" : "ErrorColor");
            ModulSinirText.Visibility = Visibility.Visible;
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
                AppLogger.Warn($"{_cfg.Title} sayfası: okunamadı: {ex.Message}");
                ShowStatus("Değerler okunamadı: " + ex.Message, isError: true);
            }
        }

        private void ShowUnknown()
        {
            foreach (Param p in _params)
                ShowField(p.Field, null);

            BomseAktPozField.SetValue(null);
            ModAktPozField.SetValue(null);

            _geriPoz = null;
            _geriMesafe = null;
            UpdateModulSinir();

            foreach (PlcToggleButton t in _toggles)
                t.SetState(null);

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

        // ---------------- Parametre yazma ----------------

        private async void WriteParameter(Param param, double value)
        {
            ParameterField field = param.Field;

            string invalid = param.Validate?.Invoke(value);
            if (invalid != null)
            {
                AppLogger.Warn($"{_cfg.Title}: {field.Label} = {value.ToString("F" + field.Decimals, Tr)} yazılmadı: {invalid}");
                ShowStatus($"Yazılmadı ({field.Label}): {invalid}", isError: true);
                return;
            }

            string unit = string.IsNullOrEmpty(field.Unit) ? string.Empty : " " + field.Unit;
            string oldText = field.Value.HasValue ? field.Value.Value.ToString("F" + field.Decimals, Tr) : "—";
            string newText = value.ToString("F" + field.Decimals, Tr);
            string description = $"{_cfg.Title}: {field.Label} {oldText} → {newText}{unit}";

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
