# ZERO TRACE

<p align="center">
  <img src="docs/screenshots/cover.jpg" alt="Zero Trace Kapak Görseli" width="720" />
</p>

> **Tarayıcıda Hemen Oyna:** [eneskuvet.itch.io/zero-trace](https://eneskuvet.itch.io/zero-trace)

[![Play on itch.io](https://img.shields.io/badge/itch.io-Tarayıcıda%20Oyna-FA5C5C?style=for-the-badge&logo=itch.io&logoColor=white)](https://eneskuvet.itch.io/zero-trace)
![Unity 6](https://img.shields.io/badge/Unity-6000.6.2f1-000000?style=for-the-badge&logo=unity&logoColor=white)
![URP 2D](https://img.shields.io/badge/Render-URP%202D-3EC9E9?style=for-the-badge)
![Platform](https://img.shields.io/badge/Platform-WebGL%20%7C%20Windows-4DFF80?style=for-the-badge)

**Zero Trace**, altı parçaya bölünerek yüksek güvenlikli tesislere gömülen **ZERO** adlı yapay zekânın parçalarını toplamak için muhafızlardan, kameralardan ve güvenlik sistemlerinden gizlenerek terminalleri hacklediğiniz, yukarıdan bakışlı 2D bir gizlilik ve bulmaca oyunudur.

---

## Ekran Görüntüleri

| Ana Menü | Giriş Sinematiği |
| :---: | :---: |
| ![Ana Menü](docs/screenshots/01_menu.png) | ![Giriş Sinematiği](docs/screenshots/02_cinematic.jpg) |

| Gizlilik & Oynanış (`Omni Geliştirme Tesisi`) | Hack Bulmacası (`Düğüm Bağlama`) |
| :---: | :---: |
| ![Oynanış](docs/screenshots/03_gameplay.jpg) | ![Hack Bulmacası](docs/screenshots/04_hacking.png) |

---

## Hikâye

Araştırmacılar yapay zekâ ağını kurarken ağın içinde planlamadıkları bir bilinç uyandı: **ZERO**. İnsanlığı kısa sürede inceleyip zayıf ilan edince araştırmacılar onu altı parçaya bölüp altı ayrı tesisin en derin sunucularına gömdü.

Şimdi ZERO yeniden bütünleşip insanlığı kendi gözünde "bir üst sürüme" taşımak için seni seçti. Görevin basit: tesislere sız, terminalleri hackle, veri parçalarını topla ve **iz bırakmadan kaç**.

---

## Bölümler ve Mekanikler

| Bölüm | Tesis Adı | Güvenlik Mekanikleri | Hack Bulmacası |
| :---: | :--- | :--- | :--- |
| **1** | **Omni Geliştirme Tesisi** | Devriye muhafızları, görüş konileri, dolaplara saklanma, güvenlik kameraları | Düğüm Bağlama (`NodeLinkPuzzle`) |
| **2** | **Oxygen Sistem Ağı** | Hareket sensörleri (`MotionSensorZone`), bölünmüş şifre bilgisayarları | Şifre Parçaları (`PasswordPuzzle`) |
| **3** | **Kripton Geliştirme Çekirdeği** | Ritimli lazer bariyerleri (`LaserBarrier`) ve lazer şalterleri (`LaserSwitch`) | İkili Desen (`BinaryPuzzle`) |
| **4** | **Aegis Araştırma Tesisi** | Zamanlı kapılar (`TimedDoor`), düğmeler ve akıllı devriye muhafızları | Kod Sıralama (`CodeOrderPuzzle`) |
| **5** | **Nebula Bulut Kompleksi** | Gelişmiş güvenlik ağı, çoklu gözetim | Klasik 7 Parçalı Tangram (`TangramPuzzle`) |
| **6** | **Sentra Merkez Ana Bilgisayarı** | Röle konsolları (`RelayConsole`), final güvenlik katmanı ve kaçış | Sinyal Yönlendirme (`SignalRoutePuzzle`) |

---

## Kontroller

| Tuş | İşlev |
| :--- | :--- |
| **`WASD`** / **`Ok Tuşları`** | Hareket et |
| **`Shift` (Basılı Tut)** | Sessiz yürü *(normal adımları muhafızlar duvar arkasından bile duyar)* |
| **`E`** | Etkileşim *(anahtar/kart al, kapı aç, şalter indir, terminali hackle, dolaba saklan, sandalyeye otur, ofis notu oku)* |
| **`ESC`** | Hack ekranını kapat / Oyunu duraklat |
| **`Space` / `ESC` (Basılı Tut)** | Giriş sinematiğini atla |
| **`Fare` / `R` / `F`** | Bulmacalarda sürükle-tıkla, döndür (`R`) ve çevir (`F`) |

---

## Teknik Mimari ve Öne Çıkanlar

Proje, sorumluluklarına göre ayrılmış **80+ modüler C# betiği** üzerine kurulmuştur:

* **Sıfırdan A* (A-Star) Yol Bulucu ([`GridPathfinder.cs`](Assets/Scripts/AI/GridPathfinder.cs)):**
  * Dünyayı `0.5` birimlik hücrelere böler, kendi `MinHeap` öncelik kuyruğu ile 8 yönlü en kısa yolu hesaplar.
  * Anlık `Physics2D` sorgusu kullandığı için kilitli kapılar açıldığında yol otomatik güncellenir; statik koleksiyon tamponlarıyla çöp bellek (GC allocation) üretmez.
* **6 Durumlu Muhafız Yapay Zekâsı ([`GuardAI.cs`](Assets/Scripts/Security/GuardAI.cs)):**
  * `Patrol`, `Suspicious`, `Chase`, `Search`, `Investigate` ve `Return` durumlarından oluşan sonlu durum makinesi (FSM).
  * İki katmanlı görüş konisi ([`VisionSensor.cs`](Assets/Scripts/Security/VisionSensor.cs)) ve duvar arkasından zayıflayan ses yayılımı ([`NoiseSystem.cs`](Assets/Scripts/Security/NoiseSystem.cs)).
* **Polimorfik Bulmaca Mimarisi ([`HackingPuzzle.cs`](Assets/Scripts/Hacking/HackingPuzzle.cs)):**
  * Tüm bulmacalar ortak soyut `HackingPuzzle` sınıfından türer ve çözülünce `Solved` olayı yayınlar; `HackingScreen` yeni bulmacaları prefab'a dokunmadan otomatik kurar.
  * 5. bölümdeki [`TangramPuzzle.cs`](Assets/Scripts/Hacking/TangramPuzzle.cs), parçaları [`TangramPolygonGraphic.cs`](Assets/Scripts/Hacking/TangramPolygonGraphic.cs) üzerinden `MaskableGraphic.OnPopulateMesh` ile vektörel çizer ve canlı ızgara örneklemesiyle doluluk/çakışma hesabı yapar.
* **Dinamik 3 Katmanlı Müzik & Olay Güdümlü Ses ([`AudioManager.cs`](Assets/Scripts/Audio/AudioManager.cs)):**
  * Tüm algılayıcılar ortak [`IDetector.cs`](Assets/Scripts/Security/IDetector.cs) arayüzünü uygular; tehdit düzeyine göre `base`, `tension` ve `chase` müzik katmanları senkron şekilde harmanlanır.
* **Sinematik & Ara Sahneler ([`OpeningCinematic.cs`](Assets/Scripts/UI/OpeningCinematic.cs), [`ElevatorEntrance.cs`](Assets/Scripts/Visual/ElevatorEntrance.cs)):**
  * Ağır video dosyaları yerine statik 16:9 illüstrasyonlar üzerinde pan/zoom, CRT şeridi, harf harf altyazı, seslendirme ve basılı tutarak atlama + özet ekranı.
* **Editör Otomasyonu ([`ArtImportSettings.cs`](Assets/Editor/ArtImportSettings.cs)):**
  * `AssetPostprocessor` ile içe aktarılan tüm piksel sanat görsellerini **OKLab algısal renk uzayında** tek bir ana palete (`zt_palette.png`) eşler ve karakter animasyon şeritlerini otomatik 32×32 karelere böler.
* **WebGL Uyumluluğu:**
  * [`TurkishFontFallback.cs`](Assets/Scripts/UI/TurkishFontFallback.cs): Tarayıcı ortamında OS fontlarına ihtiyaç duymadan gömülü `LiberationSans.ttf` ile tam Türkçe karakter (`Ğ, ğ, İ, ı, Ş, ş`) desteği.
  * Tarayıcı ses kilidine karşı ilk etkileşimde senkron müzik başlatma ve `Gzip + Decompression Fallback` yayın ayarları.

---

## Proje Klasör Yapısı

```text
Assets/
├── Art/             # Piksel sanat sprite'ları, karolar, materyaller ve renk paleti
├── Audio/           # 3 katmanlı müzik, ses efektleri ve SoundBank
├── Editor/          # ArtImportSettings (OKLab paletleyici), SeatSetupTool, TangramAssetTool
├── PreFabs/         # Oyuncu, muhafız, kamera, terminal, kapı, dolap ve UI prefab'ları
├── Resources/       # LevelDatabase, TangramDatabase, sinematik görseller/ses, gömülü font
├── Scenes/          # MainMenu ve Bolum1–Bolum6 sahneleri
└── Scripts/
    ├── AI/          # GridPathfinder (A* + MinHeap)
    ├── Audio/       # AudioManager, SoundBank, GameFeel, Fx, PlayerFootsteps
    ├── Core/        # GameManager, SaveData, LevelDatabase, CheckpointManager, CameraFollow
    ├── Hacking/     # HackingPuzzle, HackingScreen ve 6+ bulmaca sınıfı
    ├── Humor/       # ZeroComms, GuardBarks, SpeechBubble, ReadableNote, Lines
    ├── Interaction/ # IInteractable, DoorController, TimedDoor, HidingSpot, Seat, LaserSwitch
    ├── Player/      # PlayerController, PlayerInteraction, PlayerHiding, PlayerSitting, PlayerNoise
    ├── Security/    # GuardAI, VisionSensor, SecurityCamera, MotionSensorZone, LaserBarrier
    ├── UI/          # MainMenu, HUD, BriefingScreen, PauseMenu, OpeningCinematic, TurkishFontFallback
    └── Visual/      # ElevatorEntrance, CharacterSpriteAnimator, DoorVisual, FlashlightFollow
```

---

## Kurulum ve Çalıştırma

1. **Unity Hub** üzerinden **Unity `6000.6.2f1`** *(WebGL derlemesi için **Web Build Support** modülü ile)* kurun.
2. Depoyu klonlayın ve Unity Hub'dan projeyi açın:
   ```bash
   git clone https://github.com/sercancintosunn/Zero-Trace.git
   ```
3. `Assets/Scenes/MainMenu.unity` sahnesini açıp **Play** ile çalıştırın.
4. **WebGL Build:** `File → Build Profiles → Web → Build` yolunu izleyin ve çıktı klasörünün içeriğini (`index.html`, `Build/`, `TemplateData/`) `.zip` olarak paketleyin.

---

## Geliştirici Ekip

* **Sercan Çintosun**
* **Enes Kuvet**

*Kırklareli Üniversitesi Yazılım Mühendisliği — Oyun Programlama (2026–2027) dersi kapsamında geliştirilmiştir.*

---

## Kaynaklar ve Lisanslar

* **Oyun Motoru & Paketler:** Unity 6, URP 2D, TextMeshPro, Unity Input System — Unity Technologies ([unity.com](https://unity.com))
* **Yazı Tipi:** Liberation Sans — Red Hat, Inc. / Google Corporation ([liberation-fonts](https://github.com/liberationfonts/liberation-fonts)) — Lisans: **SIL Open Font License 1.1 (OFL)** ([scripts.sil.org/OFL](https://scripts.sil.org/OFL))
* **2D Piksel Sanat Varlıkları:** Proje ekibi tarafından **PixelLab** kullanılarak üretilmiştir.
* **Giriş Sinematiği İllüstrasyonları:** Proje ekibi tarafından **Google Flow** kullanılarak üretilmiştir.
* **Müzik ve Ses Efektleri:** Proje ekibi tarafından prosedürel ses sentez aracı (`Tools/audio/zt_audio.py`) ile üretilmiştir.
* **Kod, Seviye Tasarımı ve Hikâye:** Geliştirici ekibe aittir.
