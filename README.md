<div align="center">

<img src="IzostatikTabakKenarSilme/Assets/logo.svg" alt="Data Otomasyon" width="220"/>

# Şekilli Tabak Rötuş Makinesi — Operatör Paneli

**İzostatik preslenmiş şekilli tabakların kenarını çapak kırma, zımpara ve ıslak süngerle rötuşlayan makinenin dokunmatik operatör paneli (HMI)**

*Elektrik sistemi, otomasyon yazılımı ve operatör paneli: Data Otomasyon*

![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?style=flat-square&logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/UI-WPF-0C54C2?style=flat-square&logo=windows&logoColor=white)
![C#](https://img.shields.io/badge/C%23-7.3-239120?style=flat-square&logo=csharp&logoColor=white)
![Haberleşme](https://img.shields.io/badge/haberleşme-EtherNet%2FIP-0068B7?style=flat-square)
![Ekran](https://img.shields.io/badge/ekran-1280×800%20dokunmatik-F28C28?style=flat-square)
![Dil](https://img.shields.io/badge/arayüz-Türkçe-E30A17?style=flat-square)
![Lisans](https://img.shields.io/badge/lisans-GPL--3.0-blue?style=flat-square)

[Makine tanıtımı](docs/TANITIM.md) · [Özellikler](#özellikler) · [Ekranlar](#ekranlar) · [Mimari](#mimari) · [Derleme](#derleme-ve-çalıştırma) · [Güncelleme](#ağdan-güncelleme)

</div>

---

## Makine

Presten gelen şekilli tabak konveyörden alınır, vibrasyonla ortalanır ve 8 bomseli döner tablaya yerleştirilir. Tabla her adımda tabakları sırayla şu istasyonlardan geçirir:

```text
Giriş konveyörü ─► Giriş transferi ─► Vibrasyon merkezleme ─► Döner tabla
                                                                │
   ┌────────────────────────────────────────────────────────────┘
   ▼
 Giriş bomse ─► Çapak kırma ─► Zımpara 1 ─► Zımpara 2 ─► Sünger 1 ─► Sünger 2 ─► Sünger 3 ─► Çıkış bomse
                                                                                                  │
                                                           Çıkış konveyörü ◄─ İstif ◄─ Çıkış transferi
```

Her istasyonda servo kontrollü modül, dönen tabağın kenarını o tabak formuna ait 360° profile göre takip eder. Zımpara ve sünger modülleri tabağa dönerken yavaşça yaklaşır ve yavaşça ayrılır; böylece temas noktasında iz kalmaz.

Makinenin nasıl çalıştığını ve operatör panelini teknik olmayan bir dille anlatan metin: **[docs/TANITIM.md](docs/TANITIM.md)**

## Özellikler

| | Özellik | Açıklama |
|---|---|---|
| ⚙️ | **Çalışma modları** | Kapalı · Güvenli · Manuel · Otomatik; üst panelde renkli mod butonları |
| 🟢 | **Makine durumu** | Hazır / Çalışıyor / Arıza Var; kart çerçevesi moda göre renk alır |
| ▶️ | **Otomatik çevrim** | Basılı tutmalı Start/Stop, vardiya ve toplam üretim adedi, boşaltma |
| 🎛️ | **İstasyon ayarları** | 12 istasyon sayfası: açılar, tur sayısı ve süresi, hız ve ivme, öğretme (teach), manuel kumanda |
| 🍽️ | **Tabak formu kütüphanesi** | USB'den .xlsx / .csv form ekleme, 360° profil hesabı, şekil ve kurs önizlemesi, mekanik sınır kontrolü, tek dokunuşla yükleme |
| 📋 | **Reçeteler** | Form ve tabağa bağlı bütün ayarlar tek reçetede; mevcut değerlerle karşılaştırma, tek seferde yükleme ve geri okuyarak doğrulama |
| 🪶 | **İz bırakmayan temas** | Zımpara ve süngerde yaklaşma açısı ile geri çekilme açısı ayarı |
| 🚨 | **Alarmlar** | 500+ alarm biti; aktif alarm penceresi, alt çubukta kayan arıza metni, basılı tutmalı Reset |
| 📜 | **Arıza geçmişi** | Başlangıç ve bitiş saati, süre; gün / 7 gün / 30 gün / 12 ay özetleri |
| 🛡️ | **Güvenli kumanda** | Hareket butonları basılı tutuldukça çalışır; yaşam sinyali kesilince PLC basılı bitleri bırakır |
| 🔒 | **Kritik işlemler** | Reçete ve form silme gibi işlemler gizli 10 s basılı tutma ile; ayarlarda izin verilen aralık dışı değer girilemez |
| 🔄 | **Ağdan güncelleme** | Geliştirme bilgisayarı yeni sürümü ağa duyurur, panel operatöre sorup kendini günceller; ayar, reçete ve kayıtlar korunur, açılmazsa eski sürüme döner |
| 💡 | **Işıklı buton modülü** | USB ışıklı butonlarla mod seçimi ve Start / Stop / Reset; durumlara göre renk ve yanıp sönme |
| 🛠️ | **Servis** | Giriş/çıkış ve eksen izleme, tag okuma testi, servo tork sınırları, logları USB'ye kopyalama |
| 🌗 | **Tema** | Koyu ve açık tema, anında geçiş |
| 📝 | **Loglama** | Günlük dosyalar, 30 gün saklama; global hata yakalama, uygulama hiç kapanmaz |

## Ekranlar

| Menü | Sayfalar |
|---|---|
| **OTOMATİK** | Çevrim (Start/Stop), üretim adetleri, boşaltma, ayar kısayolları |
| **AYARLAR** | Vibrasyon Merkezleme · Transfer Yükleme · Döner Tabla · Giriş Çıkış Bomse · Çapak Kırma · Zımpara 1–2 · Sünger 1–3 · Transfer Boşaltma · Çıkış Konveyör |
| **ÜRETİM** | Tabak Yükle (form kütüphanesi) · Reçete |
| **ARIZALAR** | Aktif alarmlar, arıza geçmişi ve özetleri |
| **⚙ GENEL** | Gelişmiş Ayarlar (servo tork sınırları, servo ayarları) · Servis (G/Ç, eksenler, sistem bilgisi, tag okuma testi) |

## Mimari

```mermaid
flowchart LR
    subgraph HMI["Operatör paneli (WPF)"]
        MW["MainWindow<br/><sub>makine geneli okuma ≤ 500 ms</sub>"]
        MS["MachineState"]
        PG["Sayfalar<br/><sub>PagePoller: yalnız açıkken okur</sub>"]
        CMD["PlcCommands"]
        Q["PlcWriteQueue<br/><sub>sıralı yazma</sub>"]
        HB["HmiHeartbeat<br/><sub>500 ms yaşam sinyali</sub>"]
        AL["AlarmService<br/>AlarmHistoryStore"]
        EZ["EzSwitchDevice"]
        UP["Update<br/><sub>ağdan güncelleme</sub>"]
    end

    PLC[("PLC")]
    USB["USB ışıklı<br/>buton modülü"]
    DEV["Geliştirme PC"]

    MW -- Mode · AutoCycle · Alm --> PLC
    MW --> MS --> PG
    MW --> AL
    PG -- sayfa tag'leri --> PLC
    PG --> CMD
    EZ --> CMD
    CMD --> Q -- yazma --> PLC
    HB -- HMI_Heartbeat --> PLC
    EZ <-- HID --> USB
    DEV -. UDP duyuru / TCP dosya .-> UP
```

**Temel ilkeler**

- **Okuma katmanlı:** Ana pencere yalnızca makinenin tamamı için gereken tag'leri (Mode, AutoCycle, alarm dizisi) okur. Her sayfa kendi verisini yalnızca ekranda açıkken okur.
- **Yazma operatör eylemiyle:** Komutlar `PlcCommands` → `PlcWriteQueue` yoluyla sırayla gider; basılı tutmalı butonlarda TRUE/FALSE sırası karışmaz. Kendiliğinden yapılan yazmalar yalnızca güvenli yöndedir: yaşam sinyali ve bırakılırken yazılamamış FALSE'ların bağlantı dönünce yeniden gönderilmesi.
- **Yaşam sinyali:** `HMI_Heartbeat` her 500 ms artırılır. PLC değerin 3 s değişmediğini görürse basılı tutma bitlerini (jog, poz git, öğret) FALSE yapar; bağlantı koparsa ya da panel kilitlenirse hareket durur.
- **Arayüz donmaz:** PLC erişimi arka planda yapılır, sonuçlar arayüz iş parçacığına aktarılır.
- **Alarm dizisi parçalı okunur:** `Alm` dizisi tek seferde okunamadığından 100'lük parçalar hâlinde okunur.
- **Tag adları tek yerde:** Bütün tag adları `Services/PlcTags.cs` içindedir.

## Proje yapısı

```text
IzostatikTabakKenarSilme/
├── MainWindow.xaml(.cs)        Üst panel, menü, alt durum çubuğu, ana okuma döngüsü
├── App.xaml(.cs)               Ortak stiller, global hata yakalama
├── Pages/
│   ├── OtomatikPage            Çevrim, adetler, boşaltma
│   ├── SectionPage             Sağda alt menülü bölüm sayfası
│   ├── BomseIstasyonPage       Zımpara 1–2, Sünger 1–3 (ortak sayfa)
│   ├── CapakKirmaPage, VibrasyonPage, DonerTablaPage, GirisCikisBomsePage
│   ├── TransferYuklemePage, TransferBosaltmaPage, CikisKonveyorPage
│   ├── TabakYuklePage          Tabak formu kütüphanesi ve yükleme
│   ├── RecetePage              Reçeteler
│   ├── AlarmGecmisiPage        Arıza geçmişi
│   ├── ServoAyarPage, GelismisAyarlarPage
│   └── ServisPage, CanliIzlemePage
├── Windows/                    Aktif alarmlar, onay, sayı klavyesi, metin girişi, USB form seçimi
├── Controls/                   ParameterField, HoldButton, PlcPushButton, PlcToggleButton, HoldConfirmButton
├── Services/
│   ├── PlcService              EtherNet/IP okuma/yazma
│   ├── PlcTags                 Bütün tag adları ve mod değerleri
│   ├── PlcCommands             Operatör komutları
│   ├── PlcWriteQueue           Sıralı yazma kuyruğu
│   ├── HmiHeartbeat            Yaşam sinyali
│   ├── MachineState, PagePoller, SystemStatus
│   ├── AlarmService, AlarmHistoryStore, AlarmTextProvider
│   ├── EzSwitchDevice          USB ışıklı buton modülü
│   ├── Recete/                 Reçete parametreleri, kayıt, yükleme ve doğrulama
│   ├── Tabak/                  Form okuma, 360° profil, kam tablosu yükleme
│   ├── Update/                 Ağdan güncelleme (duyuru, indirme, kurulum)
│   └── AppLogger, AutoStart
├── Themes/                     Koyu ve açık tema
├── AlarmMetinleri.csv          Alarm numarası → açıklama
└── PlcTaglari.csv              Tag okuma testi listesi
docs/
└── TANITIM.md                  Makine ve operatör paneli tanıtımı
Araclar/
└── Guncelleme_GuvenlikDuvari.cmd   Ağdan güncelleme için güvenlik duvarı kuralları
```

## Derleme ve çalıştırma

**Gereksinimler**

- Windows 7 / 10 / 11
- Visual Studio 2022 (".NET masaüstü geliştirme" iş yükü)
- .NET Framework 4.8

**Adımlar**

1. Depoyu klonlayın ve `IzostatikTabakKenarSilme.slnx` dosyasını açın.
2. NuGet paketleri ilk derlemede geri yüklenir (`packages.config`).
3. **Rebuild** ile derleyip çalıştırın.

> **İpucu:** `git pull` öncesinde Visual Studio'yu kapatın; açıkken proje dosyası (`.csproj`) üzerine yazılabiliyor.

**Çalışma ortamı**

| | `bin` klasöründen (geliştirme) | Sahada |
|---|---|---|
| Pencere | Normal pencere | Tam ekran, 1280×800 |
| Açılışta başlama | Hayır | Evet (Windows başlangıcına kendini ekler) |
| Ağdan güncelleme | Sürümünü ağa duyurur | Yeni sürüm bekler, operatöre sorar |

**Bağımlılıklar**

| Paket | Sürüm | Kullanım |
|---|---|---|
| libplctag | 1.5.2 | EtherNet/IP haberleşmesi |
| HidSharp | 2.1.0 | USB ışıklı buton modülü (HID) |

## Ağdan güncelleme

Saha paneli internete bağlı değildir; güncelleme makine ağı üzerinden yapılır.

1. Geliştirme bilgisayarını makine ağına (PLC ile aynı alt ağ) bağlayın.
2. Projeyi derleyip `bin` klasöründen çalıştırın. Uygulama yeni sürümü her 3 s'de ağa duyurur.
3. Makineyi **Manuel**'e alın. Panelde **GÜNCELLE / SONRA** sorusu çıkar.
4. **GÜNCELLE** ile dosyalar indirilir, doğrulanır, eski sürüm yedeklenir ve uygulama yeni sürümle açılır. Yeni sürüm açılmazsa eski sürüme otomatik dönülür.

- Makine Otomatik'te ya da çevrim sürerken güncelleme sorulmaz.
- Reçeteler, tabak formları, arıza geçmişi ve loglar güncellemeden etkilenmez.
- İlk kurulumda her iki bilgisayarda `Araclar/Guncelleme_GuvenlikDuvari.cmd` yönetici olarak çalıştırılır.

## Kurulum notları (makine PC'si)

- Windows ekran ölçeklendirmesi **%100** olmalıdır.
- Windows saati doğru olmalıdır; arıza geçmişi ve loglar bu saate göre tutulur.
- Uygulamayı kapatmak için alt çubuğun sağındaki **PLC durumu** yazısına dokunun.
- PLC adresi ve bağlantı ayarları `Services/PlcService.cs` içindedir.

## Veri ve log konumları

| Ne | Nerede | Saklama |
|---|---|---|
| Reçeteler | `<uygulama klasörü>\Receteler\` | Kalıcı |
| Tabak formları | `<uygulama klasörü>\TabakFormlari\` | Kalıcı |
| Arıza geçmişi | `<uygulama klasörü>\AlarmGecmisi\yyyy-MM.jsonl` | 12 ay |
| Uygulama logları | `%LOCALAPPDATA%\IzostatikTabakKenarSilme\Logs` | 30 gün |
| Güncelleme yedekleri | `<uygulama klasörü>\_yedek\` | Son 3 sürüm |

## Güvenlik

Bu yazılım gerçek bir makineyi kontrol eder.

- PLC'ye yazan her değişiklik, devreye alınmadan önce **makinenin başında** denenmelidir.
- Tag adları ve veri türleri PLC projesiyle birebir eşleşmelidir; `PlcTags.cs` dışında tag adı yazılmaz.
- PLC tarafındaki yaşam sinyali kontrolü (`HMI_Heartbeat`, 3 s) kaldırılmamalıdır.
- Depoya parola, erişim anahtarı veya makineye erişim sağlayan gizli bilgi eklenmez.

## Lisans

Bu proje [GNU GPL v3](LICENSE.txt) lisansı altındadır.
