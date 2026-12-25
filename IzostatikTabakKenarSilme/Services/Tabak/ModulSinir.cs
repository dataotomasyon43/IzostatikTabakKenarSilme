using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace IzostatikTabakKenarSilme.Services.Tabak
{
    /// <summary>
    /// Modül (çapak, zımpara, sünger) eksenlerinin hareket sınırı.
    ///
    /// Eksenlerin yazılım limiti 300–700 mm. Hızlanma / yavaşlama rampası
    /// sırasında hedefin biraz ötesine geçilebildiği için yazılımda her iki
    /// uçtan 50 mm pay bırakılır: 350–650 mm.
    ///
    /// Otomatikte modülün gittiği konumlar:
    ///   - Formu takip ederken: başlama + (R − Rmin)  → başlama .. başlama + kurs
    ///   - Geri pozisyon (PLC hesaplar): başlama + kurs + geri mesafe
    ///   - Yaklaşma açısı açıksa kam geri pozisyondan başlar; yaklaşma
    ///     sırasında geri pozisyon + kurs'a kadar çıkabilir.
    /// Kurs = formun Rmax − Rmin'i (bütün modüller için aynı).
    /// </summary>
    public static class ModulSinir
    {
        public const double MinPosMm = 350.0;
        public const double MaxPosMm = 650.0;

        // Otomatik düzeltmede geri mesafe bunun altına indirilmez (tabla
        // dönerken modül tabağa / bomseye çarpmasın).
        public const double MinGeriMesafeMm = 5.0;

        private static readonly CultureInfo Tr = new CultureInfo("tr-TR");

        /// <summary>Ekranlarda gösterilen kısa açıklama.</summary>
        public static string Aciklama =>
            $"Modül hareket sınırı {F(MinPosMm, 0)}–{F(MaxPosMm, 0)} mm: başlama + form kursu + geri mesafe bu aralığı aşamaz.";

        public sealed class Modul
        {
            public Modul(string name, string basPoz, string geriPoz, string geriMesafe, string yaklasma)
            {
                Name = name;
                BasPozTag = basPoz;
                GeriPozTag = geriPoz;
                GeriMesafeTag = geriMesafe;
                YaklasmaTag = yaklasma;
            }

            public string Name { get; }
            public string BasPozTag { get; }       // REAL mm (TEACH)
            public string GeriPozTag { get; }      // REAL mm, PLC hesaplar
            public string GeriMesafeTag { get; }   // REAL mm
            public string YaklasmaTag { get; }     // REAL °, 0 = kapalı; null: bu modülde yok
        }

        public static readonly IReadOnlyList<Modul> Moduller = new[]
        {
            new Modul("Çapak Kırma", PlcTags.CpkModBasPoz, PlcTags.CpkGeriPoz, PlcTags.CpkGeriMesafe, null),
            new Modul("Zımpara-1", PlcTags.Zim1ModBasPoz, PlcTags.Zim1GeriPoz, PlcTags.ZimGeriMesafe, PlcTags.Zim1DokunmaAci),
            new Modul("Zımpara-2", PlcTags.Zim2ModBasPoz, PlcTags.Zim2GeriPoz, PlcTags.ZimGeriMesafe, PlcTags.Zim2DokunmaAci),
            new Modul("Sünger-1", PlcTags.Sun1ModBasPoz, PlcTags.Sun1GeriPoz, PlcTags.SunGeriMesafe, PlcTags.Sun1DokunmaAci),
            new Modul("Sünger-2", PlcTags.Sun2ModBasPoz, PlcTags.Sun2GeriPoz, PlcTags.SunGeriMesafe, PlcTags.Sun2DokunmaAci),
            new Modul("Sünger-3", PlcTags.Sun3ModBasPoz, PlcTags.Sun3GeriPoz, PlcTags.SunGeriMesafe, PlcTags.Sun3DokunmaAci)
        };

        /// <summary>PLC'deki geri pozisyondan yüklü formun kursu (negatifse 0).</summary>
        public static double Kurs(double geriPoz, double basPoz, double geriMesafe)
        {
            return Math.Max(0, geriPoz - basPoz - geriMesafe);
        }

        /// <summary>Modülün otomatikte çıkabileceği en uç (en büyük) konum.</summary>
        public static double EnUzak(double basPoz, double kurs, double geriMesafe, bool yaklasma)
        {
            return basPoz + kurs + Math.Max(0, geriMesafe) + (yaklasma ? kurs : 0);
        }

        /// <summary>Sınır aşılıyorsa nedenini, aşılmıyorsa null döndürür.</summary>
        public static string Kontrol(string name, double basPoz, double kurs, double geriMesafe, bool yaklasma)
        {
            if (basPoz < MinPosMm)
                return $"{name}: başlama {F(basPoz)} mm < {F(MinPosMm, 0)} mm";

            double geriPoz = basPoz + kurs + Math.Max(0, geriMesafe);

            if (geriPoz > MaxPosMm)
                return $"{name}: geri poz = başlama {F(basPoz)} + kurs {F(kurs)} + geri mesafe {F(geriMesafe)} = {F(geriPoz)} mm > {F(MaxPosMm, 0)} mm";

            if (yaklasma && geriPoz + kurs > MaxPosMm)
                return $"{name}: yaklaşma açıkken geri poz {F(geriPoz)} + kurs {F(kurs)} = {F(geriPoz + kurs)} mm > {F(MaxPosMm, 0)} mm";

            return null;
        }

        /// <summary>Verilen kurs ve geri mesafeyle girilebilecek en büyük başlama pozisyonu.</summary>
        public static double MaxBasPoz(double kurs, double geriMesafe, bool yaklasma)
        {
            return MaxPosMm - kurs - Math.Max(0, geriMesafe) - (yaklasma ? kurs : 0);
        }

        /// <summary>Verilen başlama ve kursla girilebilecek en büyük geri mesafe.</summary>
        public static double MaxGeriMesafe(double basPoz, double kurs, bool yaklasma)
        {
            return MaxPosMm - basPoz - kurs - (yaklasma ? kurs : 0);
        }

        // ---------------- Yüklemede otomatik düzeltme ----------------

        /// <summary>Bir modülün yüklemedeki değerleri.</summary>
        public sealed class Girdi
        {
            public Modul Modul;
            public double BasPoz;
            public double GeriMesafe;   // grubun ortak değeri (PLC'de ortak)
            public double Yaklasma;     // °, 0 = kapalı
        }

        public sealed class Plan
        {
            // Düzeltmeyle de sığmıyorsa nedeni (yükleme yapılmaz); null: yüklenebilir.
            public string Engel;

            // Operatöre gösterilecek düzeltmeler.
            public List<string> Degisiklikler = new List<string>();

            // PLC'ye yazılacak düzeltmeler: tag → yeni değer.
            public Dictionary<string, double> Yazilacak = new Dictionary<string, double>();

            public bool Ok => Engel == null;

            /// <summary>Düzeltme sonrası geçerli değer (düzeltilmediyse verilen).</summary>
            public double Deger(string tag, double mevcut)
            {
                return tag != null && Yazilacak.TryGetValue(tag, out double v) ? v : mevcut;
            }
        }

        /// <summary>
        /// Sınır aşılıyorsa yüklemede yapılacak düzeltmeyi hesaplar. Başlama
        /// pozisyonu (tabağa değme noktası) hiçbir zaman değiştirilmez:
        ///   1. Grubun geri mesafesi, en kısıtlı modüle göre sığacak en büyük
        ///      değere düşürülür (en az MinGeriMesafeMm; hiçbir zaman artırılmaz).
        ///   2. En az geri mesafeyle de sığmayan modülde yaklaşma kapatılır.
        ///   3. Yine sığmıyorsa (başlama + kurs + en az geri mesafe > sınır)
        ///      ya da başlama alt sınırın altındaysa Engel döner.
        /// Geri mesafe PLC'de grup için ortak (zımparalar, süngerler).
        /// </summary>
        public static Plan Planla(double kurs, IEnumerable<Girdi> girdiler)
        {
            const double eps = 1e-6;
            var plan = new Plan();
            var engeller = new List<string>();

            foreach (IGrouping<string, Girdi> grup in girdiler.GroupBy(g => g.Modul.GeriMesafeTag))
            {
                List<Girdi> list = grup.ToList();
                double gm = list[0].GeriMesafe;
                double altSinir = Math.Min(gm, MinGeriMesafeMm);   // değer zaten küçükse artırılmaz

                var yak = list.ToDictionary(g => g, g => g.Modul.YaklasmaTag != null && g.Yaklasma > 0);

                foreach (Girdi g in list)
                {
                    if (g.BasPoz < MinPosMm)
                        engeller.Add($"{g.Modul.Name}: başlama {F(g.BasPoz)} mm < {F(MinPosMm, 0)} mm; TEACH ile başlama pozisyonunu düzeltin");
                }

                // En az geri mesafeyle de yaklaşma sığmıyorsa yaklaşmayı kapat.
                foreach (Girdi g in list)
                {
                    if (yak[g] && MaxGeriMesafe(g.BasPoz, kurs, true) < altSinir - eps)
                    {
                        yak[g] = false;
                        plan.Yazilacak[g.Modul.YaklasmaTag] = 0;
                        plan.Degisiklikler.Add($"{g.Modul.Name}: yaklaşma açısı {F(g.Yaklasma)}° → 0 (kapalı)");
                    }
                }

                // Yaklaşma kapalıyken de sığmıyorsa başlama pozisyonu içeri alınmalı.
                foreach (Girdi g in list)
                {
                    if (MaxGeriMesafe(g.BasPoz, kurs, false) < altSinir - eps)
                    {
                        double enFazla = MaxPosMm - kurs - altSinir;
                        engeller.Add($"{g.Modul.Name}: başlama {F(g.BasPoz)} + kurs {F(kurs)} + en az geri mesafe {F(altSinir)} = " +
                                     $"{F(g.BasPoz + kurs + altSinir)} mm > {F(MaxPosMm, 0)} mm; TEACH ile başlama pozisyonunu " +
                                     $"en az {F(g.BasPoz - enFazla)} mm içeri alın (en fazla {F(enFazla)} mm)");
                    }
                }

                // Geri mesafe: en kısıtlı modüle göre
                Girdi kisitlayan = list.OrderBy(g => MaxGeriMesafe(g.BasPoz, kurs, yak[g])).First();
                double sigar = MaxGeriMesafe(kisitlayan.BasPoz, kurs, yak[kisitlayan]);

                if (gm > sigar + eps)
                {
                    double yeni = Math.Max(altSinir, Math.Floor(sigar * 10) / 10);
                    plan.Yazilacak[grup.Key] = yeni;
                    plan.Degisiklikler.Add($"{GrupAdi(list)} geri mesafe {F(gm)} → {F(yeni)} mm ({kisitlayan.Modul.Name} sınırı)");
                }
            }

            plan.Engel = engeller.Count > 0 ? string.Join("; ", engeller) : null;
            return plan;
        }

        private static string GrupAdi(List<Girdi> list)
        {
            if (list.Count == 1)
                return list[0].Modul.Name;

            string tag = list[0].Modul.GeriMesafeTag;
            if (tag == PlcTags.ZimGeriMesafe) return "Zımparalar";
            if (tag == PlcTags.SunGeriMesafe) return "Süngerler";
            return string.Join("/", list.Select(g => g.Modul.Name));
        }

        public static string F(double v, int decimals = 1)
        {
            return v.ToString("F" + decimals, Tr);
        }
    }
}
