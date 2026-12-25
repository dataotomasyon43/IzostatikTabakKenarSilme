# Şekilli Tabak Rötuş Makinesi

*Elektrik sistemi, otomasyon yazılımı ve operatör paneli: Data Otomasyon*

---

## Bu dosyayı okuyacak ekibe not (tanıtım / reklam filmi)

Bu dosya, makinenin tanıtım filminde ve tanıtım metinlerinde kullanılmak üzere hazırlandı. Lütfen şu kurallara uyun:

1. **Makinenin adı:** "Şekilli Tabak Rötuş Makinesi". Model kodu, marka ya da takma ad eklenmez.
2. **Data Otomasyon'un rolü:** Makinenin **elektrik sistemini, otomasyon yazılımını ve operatör panelini yeniden tasarlayan** firma. Makinenin mekanik üreticisi değildir. "Data Otomasyon'un ürettiği makine", "Data Otomasyon imalatı" gibi ifadeler **kullanılmaz**. Doğru ifade: *"Elektrik ve otomasyon: Data Otomasyon"* ya da *"Makinenin elektrik sistemi, yazılımı ve operatör paneli Data Otomasyon tarafından yeniden tasarlandı."*
3. **Başka marka yok:** Makinede kullanılan kontrol cihazlarının, motorların, sürücülerin, valflerin ve diğer parçaların markası ya da model adı geçmez. Genel isimler kullanılır: "endüstriyel PLC", "servo motorlar", "dokunmatik operatör paneli", "ışıklı buton modülü" gibi.
4. **Rakam yok:** Kapasite, hız, çevrim süresi, verim gibi ölçülmüş bir değer bu dosyada yoktur; filmde de rakam verilmez.
5. Görsellerde operatör panelinin üst köşesindeki Data Otomasyon logosu görünebilir.

---

## Tek cümleyle

Şekilli Tabak Rötuş Makinesi, presten çıkan şekilli tabakların kenarını tek akışta çapaktan arındırır, zımparalar ve ıslak süngerle pürüzsüz bir yüzeye getirir. Her tabak formunu servo kontrollü modüllerle takip eder.

## Makine ne yapar?

Preste şekillendirilen tabağın kenarında çapak ve pürüz kalır. Makine bu kenarı insan eli değmeden rötuşlar:

- **Çapak kırma:** Kenardaki fazlalığı alır.
- **Zımpara (iki istasyon):** Kenarı düzeltir.
- **Sünger (üç istasyon, sulu):** Kenara son, pürüzsüz yüzeyi verir.

Yuvarlak, kare ve köşeli şekiller dahil farklı tabak formlarıyla çalışır. Her form için hazırlanan profil sayesinde modüller tabağın kenarını şekli boyunca takip eder.

## Çalışma akışı

1. **Giriş konveyörü:** Presten gelen tabak konveyörle makineye ulaşır. Sensör tabağı görür; ayarlanan kısa bir süre (merkezleme süresi) sonra konveyör durur. Böylece tabak çatal merkezlemeye kadar gider ve her seferinde aynı noktada durur.
2. **Giriş transferi:** Vakumlu pistonlar tabağı konveyörden alır ve **vibrasyon merkezleme** ünitesine bırakır. Tabak alındıktan sonra konveyördeki çatal merkezleme bir süre kalkık kalır; bant dönerken üzerinde kalan kırıntılar dökülür, ardından çatal iner.
3. **Vibrasyon merkezleme:** Titreşimle tabak ortalanır, merkezleme sensörü konumu doğrular.
4. **Tablaya yükleme:** Giriş transferi ortalanmış tabağı **döner tablaya** yerleştirir.
5. **Döner tabla:** Tablanın üzerinde 8 adet **bomse** (tabağı tutan ve kendi ekseninde döndüren tabla) bulunur. Tabla her adımda tabakları bir sonraki istasyona taşır.
6. **İstasyonlar** (tabla etrafında sırayla):
   - Giriş bomsesi
   - Çapak kırma
   - Zımpara 1, Zımpara 2
   - Sünger 1, Sünger 2, Sünger 3 (sulu)
   - Çıkış bomsesi
7. **Çıkış transferi:** Bitmiş tabağı tabladan alır ve çıkışta istifler.
8. **Çıkış konveyörü:** Ayarlanan adet kadar tabak istiflenince istifi makineden çıkarır.

Bütün istasyonlar aynı anda çalışır: tabla her adım attığında her istasyonda bir tabak işlenir.

### Bir istasyonda ne oluyor? (çapak kırma, zımpara, sünger)

- Bomse, tabağı istasyonun başlama açısına getirir.
- Tabak dönerken **servo kontrollü modül** (zımpara ya da sünger kafası) tabağın kenarına yaklaşır ve tabağın şeklini, o forma ait profile göre takip eder. Köşelerde ve düz kenarlarda kenara hep aynı şekilde dokunur.
- Ayarlanan tur sayısı tamamlanınca modül kenardan yavaşça ayrılır ve geri çekilir; tabak bir sonraki istasyona geçmeye hazır olur.
- **İz bırakmayan temas:** Zımpara ve sünger istasyonlarında modül, tabağa dönerken ve birkaç derece boyunca yavaş yavaş yaklaşır; kenardan ayrılırken de aynı şekilde yavaşça uzaklaşır. Bu sayede ilk temas ve ayrılma noktasında tabakta iz kalmaz.

## Öne çıkan özellikler

| Özellik | Ne sağlar? |
|---|---|
| **Form takibi** | Her tabak formu için 360° profil hesaplanır; modüller kenarı şekil boyunca takip eder. |
| **Tabak formu kütüphanesi** | Yeni form, USB bellekten tablo dosyasıyla (.xlsx / .csv) eklenir; ekranda önizlenir ve tek dokunuşla makineye yüklenir. |
| **Reçeteler** | Bir tabak için yapılan bütün ayarlar (form, istasyon açıları, hızlar, süreler) reçete olarak saklanır, tek seferde geri yüklenir. |
| **İz bırakmayan yaklaşma** | Modül dönen tabağa yavaşça yaklaşır ve yavaşça uzaklaşır. |
| **Ayarlanabilir istasyonlar** | Her istasyonun başlama açısı, tur sayısı, tur süresi, modül hızı ve ivmesi ayrı ayarlanır. |
| **Güvenli manuel kumanda** | Hareket butonları basılı tutulduğu sürece çalışır. Operatör panelle bağlantı kesilirse hareket kendiliğinden durur. |
| **Yanlışlıkla silmeye karşı koruma** | Reçete ve form silme gibi kritik işlemler, butona uzun süre basılı tutulmadan çalışmaz. |
| **Hatalı değer girilemez** | Her ayarın izin verilen aralığı vardır; aralık dışındaki değer kabul edilmez. |
| **Arıza takibi** | Aktif arızalar anında görünür; her arızanın başlangıç ve bitiş saati ve süresi kaydedilir, geçmişe dönük raporlanır. |
| **Üretim sayaçları** | Vardiya ve toplam üretim adedi. |
| **Tork izleme** | Her servo ekseni için tork sınırı tanımlanır; zorlanma alarm verir. |
| **Ağdan güncelleme** | Operatör paneli yazılımı, aynı ağdaki servis bilgisayarından tek onayla güncellenir; ayarlar, reçeteler ve kayıtlar korunur. |
| **Işıklı buton modülü** | Panelin yanındaki fiziksel butonlarla mod seçimi ve Start / Stop / Reset yapılabilir; buton ışıkları makinenin durumunu gösterir. |
| **Koyu / açık tema** | Ortam ışığına göre tek dokunuşla değişir. |

## Operatör paneli turu

Dokunmatik ekranlı operatör paneli Türkçe'dir. Bütün işlemler parmakla yapılır; değer girmek için ekranda sayı klavyesi açılır.

### Her ekranda görünenler

- **Üst bölüm:** Makine durumu kartı (*Hazır / Çalışıyor / Arıza Var*) ve çalışma modu. Dört mod butonu: **KAPALI · GÜVENLİ · MANUEL · OTOMATİK**. Ayrıca makinenin durumuna göre **START / STOP / RESET** olarak değişen bir çevrim butonu ve tema butonu.
- **Ana menü:** **OTOMATİK · AYARLAR · ÜRETİM · ARIZALAR** ve servis simgesi.
- **Alt bölüm:** Sistem mesajları, aktif arıza metni (kayan yazı olarak) ve makineyle bağlantı durumu.

### OTOMATİK

Günlük çalışmanın yapıldığı ekran:
- **START / STOP** (basılı tutarak; Start için makine Otomatik modda olmalı)
- **Vardiya adedi** ve **toplam adet**; vardiya sayacı basılı tutularak sıfırlanır
- **Boşaltma:** Makinede kalan tabakları boşaltmak için boşaltma modu ve başlatma butonu

### AYARLAR

Her istasyonun kendi sayfası vardır. Değer kutusuna dokunulur, yeni değer girilir, onaylanınca makineye anında yazılır.

| Sayfa | Neler ayarlanır / kontrol edilir? |
|---|---|
| **Vibrasyon Merkezleme** | Vibrasyon süresi, sonrasında bekleme, vibrasyon hızı; manuel çalıştırma; merkezleme sensörü ve sürücü durumu |
| **Transfer Yükleme** | Giriş transferinin alma ve bırakma pozisyonları (öğret butonuyla), boş ve dolu hız/ivme, vakum ve üfleme süreleri; pistonların ve sensörlerin canlı durumu; konveyörde tabak var / konveyör durduruldu lambaları; manuel hareketler |
| **Döner Tabla** | Tabla dönüş hızı, manuel adım, tabla baskıları, "tabla yerinde" sensörü |
| **Giriş Çıkış Bomse** | Giriş ve çıkış bomselerinin konum ayarları; merkezleme süresi (tabağın çatal merkezlemeye kadar gitmesi için); çatal merkezleme kaldırma süresi (kırıntıların dökülmesi için); manuel döndürme |
| **Çapak Kırma** | Bomse başlama açısı, bitiş ek açısı, tur sayısı ve süresi, dönüş yönü; modül hızı, ivmesi, başlama pozisyonu (öğret butonuyla); manuel bomse ve modül hareketi |
| **Zımpara 1 – 2** | Çapak kırmadaki ayarlara ek olarak **yaklaşma açısı** (iz bırakmayan temas), modül geri çekilme açısı, zımpara hızı ve yönü; manuel zımpara çalıştırma |
| **Sünger 1 – 2 – 3** | Zımparadaki ayarların aynısı; sünger hızı ve yönü |
| **Transfer Boşaltma** | Çıkış transferinin pozisyonları, hızları, vakum ve üfleme süreleri, manuel hareketler |
| **Çıkış Konveyör** | Konveyör hızı ve yönü, istif adedi (hedef ve anlık), konveyör dönme süresi |

### ÜRETİM

- **Tabak Yükle:** Tabak formu kütüphanesi. USB bellekten yeni form eklenir. Seçilen formun şekli ve kenar profili ekranda grafikle önizlenir, boyutları gösterilir, makinenin hareket sınırlarına sığıp sığmadığı kontrol edilir. Tek dokunuşla makineye yüklenir.
- **Reçete:** Kayıtlı reçeteler listelenir. Seçilen reçetedeki her ayar, makinedeki mevcut değerle yan yana karşılaştırılır; farklı olanlar görünür. **REÇETEYİ YÜKLE** ile form ve bütün ayarlar tek seferde makineye gönderilir.

### ARIZALAR

- Aktif alarmların listesi
- Arıza geçmişi: Bugün, son 7 gün, son 30 gün ya da 12 ay için her arızanın başlangıç ve bitiş saati, süresi; toplam arıza sayısı ve arızalı geçen süre

### SERVİS (yetkili personel için)

- Bütün giriş ve çıkışların, eksen pozisyonlarının canlı durumu
- Sistem bilgisi: bağlantı, yazılım sürümü, güncelleme durumu
- Logları ve arıza geçmişini USB belleğe kopyalama
- Servo tork sınırları ve servo ayarları (Gelişmiş Ayarlar)

## Örnek bir vardiya (film için senaryo önerisi)

1. Operatör makineye gelir. Panelde makine durumu "Hazır" görünür.
2. **ÜRETİM → Reçete** ekranında o günün tabağının reçetesini seçer; ayarların mevcut değerlerle karşılaştırmasına bakar ve **REÇETEYİ YÜKLE**'ye basar. Form ve bütün ayarlar makineye gider.
3. Modu **OTOMATİK**'e alır, **START**'a basılı tutar. Makine durumu "Çalışıyor" olur.
4. Tabaklar konveyörden gelir: vibrasyonda ortalanır, tablaya yerleşir, istasyon istasyon dolaşır ve bitmiş olarak istiflenir. **OTOMATİK** ekranında vardiya adedi artar.
5. Bir istasyonda ayar gerekirse operatör **AYARLAR**'dan ilgili istasyonu açar, değeri dokunarak değiştirir.
6. Bir arıza olursa alt bölümde arıza metni kayar, durum kartı "Arıza Var" olur. Operatör nedeni giderir ve **RESET**'e basar; arıza, başlangıç ve bitiş saatiyle **ARIZALAR** ekranındaki geçmişe kaydedilir.
7. Vardiya sonunda adet kontrol edilir, vardiya sayacı sıfırlanır.

## Önerilen çekim anları

- Presten gelen tabağın konveyörde ilerleyip çatal merkezlemede durması, giriş transferinin vakumla alması
- Vibrasyonda ortalanan tabak
- Döner tablanın adım atması; aynı anda bütün istasyonların çalışması (geniş açı)
- **Yakın çekim:** Zımpara ya da sünger kafasının dönen tabağın kenarına yavaşça yaklaşıp şekli takip etmesi; köşeli bir tabakta köşeleri dönmesi
- Sulu süngerle son yüzey; işlem öncesi ve sonrası tabak kenarının karşılaştırması
- İstiflenen bitmiş tabaklar
- Operatör panelinde: reçete seçimi ve yükleme, tabak formu önizlemesi (şekil grafiği), istasyon ayar ekranında değer girme, Otomatik ekranında artan vardiya adedi, arıza geçmişi ekranı
- Işıklı buton modülünde Start ve butonun renk değiştirmesi

Kapanış metni önerisi: **"Şekilli Tabak Rötuş Makinesi — Elektrik ve otomasyon: Data Otomasyon"**
