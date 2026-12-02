# ZERO TRACE — PixelLab Üretim Listesi

Antigravity'de PixelLab MCP ile üretilecek görseller. Her adımda **kutudaki metni olduğu gibi Antigravity ajanına yapıştır.** Ajan PixelLab araçlarını kendisi seçip çağıracak ve dosyaları doğru yere, doğru adla kaydedecek.

Bitirdiğin her grup için bana "X grubu hazır" demen yeterli; içe aktarma, animasyon ve oyuna yerleştirmeyi ben yaparım.

---

## 0. Önce bunu yapıştır (genel kurallar)

Bu mesajı oturumun başında **bir kez** gönder. Sonraki adımlar buna dayanıyor.

```text
Bu oturumda PixelLab MCP araçlarıyla bir Unity oyunu (ZERO TRACE, üstten bakışlı neon siberpunk gizlilik oyunu) için piksel sanat üreteceğiz. Her üretimde şu kurallara uy:

GENEL STİL (her prompta ekle):
"dark neon cyberpunk pixel art, top-down game asset, crisp pixels, single color black outline, basic shading, medium detail, limited palette, transparent background, no text, no drop shadow"

TEKNİK KURALLAR:
- Boyut: 32x32 piksel (aksi yazmadıkça).
- Karakterler: "high top-down" görünüm, 4 yön (south, north, east, west).
- Arka plan her zaman şeffaf PNG.
- Dosyaları proje kökündeki Assets/Art/Incoming/ altına, aşağıda verdiğim alt klasör ve dosya adlarıyla kaydet. Klasör yoksa oluştur.
- Animasyonları her yön için ayrı dosya olarak kaydet: kareler soldan sağa tek satırda yan yana (yatay şerit), her kare 32x32. Örnek: player_walk_south.png = 6 kare -> 192x32 piksel.
- Tek kareli görseller 32x32 tek PNG.
- Yön adları dosyalarda: south, north, east, west (south = kameraya/aşağı bakan).
- Bir üretim kötü çıkarsa (bulanık, yanlış açı, arka plan dolu) aynı promptla yeniden üret, sonra kaydet.
- Her adımın sonunda kaydettiğin dosyaların listesini ve piksel boyutlarını yaz.
```

---

## 1. Karakterler — öncelik 1

### 1a. Hacker (oyuncu)

```text
PixelLab ile bir karakter oluştur:
- Açıklama: "a stealthy hacker in a dark hooded techwear jacket, glowing green visor over the eyes, small backpack with cables, black gloves, slim build"
- Görünüm: high top-down, 4 yön, 32x32, genel stil kurallarını ekle.
Sonra bu karakteri iki animasyonla canlandır (her yön için):
1) bekleme / nefes alma (breathing idle), 4 kare
2) yürüme (walking), 6 kare
Kaydet:
- Assets/Art/Incoming/Characters/player_idle_{south,north,east,west}.png
- Assets/Art/Incoming/Characters/player_walk_{south,north,east,west}.png
- Ayrıca her yönün duran tek karesi: Assets/Art/Incoming/Characters/player_{south,north,east,west}.png
```

### 1b. Muhafız

```text
PixelLab ile bir karakter oluştur:
- Açıklama: "a corporate security guard in dark navy armored uniform, helmet with a glowing red visor, flashlight on the shoulder, sturdy build"
- Görünüm: high top-down, 4 yön, 32x32, genel stil kurallarını ekle. Hacker'la aynı ölçekte olsun.
Sonra bu karakteri üç animasyonla canlandır (her yön için):
1) bekleme (breathing idle), 4 kare
2) yürüme (walking), 6 kare
3) koşma (running), 6 kare  <- kovalarken kullanılacak
Kaydet:
- Assets/Art/Incoming/Characters/guard_idle_{south,north,east,west}.png
- Assets/Art/Incoming/Characters/guard_walk_{south,north,east,west}.png
- Assets/Art/Incoming/Characters/guard_run_{south,north,east,west}.png
- Duran tek kareler: Assets/Art/Incoming/Characters/guard_{south,north,east,west}.png
```

---

## 2. Objeler — öncelik 1

Hepsi 32x32, tek kare, şeffaf arka plan, tam üstten (top-down) bakış.

```text
PixelLab ile aşağıdaki objeleri tek tek üret. Her biri 32x32, tam üstten (top-down) bakış, şeffaf arka plan, genel stil kurallarını ekle. Assets/Art/Incoming/Objects/ altına verilen adla kaydet.

1) terminal.png — "main computer terminal console seen from above, large glowing green screen, keyboard, cables"
2) terminal_done.png — aynı terminal ama ekran camgöbeği, "DATA COPIED" hissi veren parlak ekran (yazı olmasın)
3) door_key.png — "heavy sliding metal security door segment seen from above, orange lock light, seamless left-right edges"
4) door_card.png — aynı kapı, ama kart okuyuculu ve mavi kilit ışığı, "seamless left-right edges"
5) door_exit.png — aynı kapı, camgöbeği ışıklı çıkış kapısı
6) locker.png — "tall metal storage locker seen from above, dark blue-grey, small vent slits"
7) key.png — "small yellow metal key, glowing slightly", obje 32x32 tuvalin ortasında küçük dursun (yaklaşık 14 piksel)
8) access_card.png — "blue electronic access keycard with chip", küçük, ortada
9) exit_key.png — "cyan glowing high-security key", küçük, ortada
10) code_computer.png — "small desktop computer seen from above, blue glowing screen"
11) security_camera.png — "wall-mounted security camera seen from above, dark grey body, red status LED"
12) checkpoint.png — "floor pad with a soft glowing green ring seen from above", yarı saydam kenarlar
13) server_rack.png — "server rack seen from above, dark metal with small blinking green and blue lights, seamless top-bottom edges"
```

---

## 3. Zemin ve duvarlar — öncelik 1 (Bölüm 1 ve 2)

Duvar ve zeminleri **tekrar eden (seamless) 32x32 dokular** olarak istiyorum; oyunda bunları duvar ve zemin alanlarına döşeyeceğim. PixelLab'ın top-down tileset aracı da kullanılabilir; asıl ihtiyacım sadece düz zemin karesi ve düz duvar karesi.

```text
PixelLab ile iki bölüm için zemin ve duvar dokuları üret. Her doku 32x32, tam üstten bakış, kenarları kusursuz birleşen (seamless / tileable), genel stil kurallarını ekle (bu dokularda arka plan şeffaf olmasın, tamamen dolu olsun). Top-down tileset aracını kullanırsan zemin = alt arazi, duvar = üst arazi olsun; tileset görselini de kaydet.

BÖLÜM 1 — Cline Geliştirme Tesisi (koyu yeşil ve siyah):
- Assets/Art/Incoming/Tiles/l1_floor.png — "dark black-green metal floor panels with faint green circuit lines"
- Assets/Art/Incoming/Tiles/l1_wall.png — "top of a thick dark green tech wall, metal plating with thin glowing green edge line"
- (varsa) Assets/Art/Incoming/Tiles/l1_tileset.png

BÖLÜM 2 — Cursor Sistem Ağı (mavi ve camgöbeği):
- Assets/Art/Incoming/Tiles/l2_floor.png — "dark navy floor panels with faint cyan grid lines"
- Assets/Art/Incoming/Tiles/l2_wall.png — "top of a thick dark blue tech wall, metal plating with thin glowing cyan edge line"
- (varsa) Assets/Art/Incoming/Tiles/l2_tileset.png

Ek: Assets/Art/Incoming/Tiles/motion_sensor.png — "floor tile with a faint cyan laser sensor grid, mostly transparent", 32x32, seamless, ARKA PLAN ŞEFFAF
```

---

## 4. Sonraki bölümler — öncelik 2 (Bölüm 3–6 başlarken)

Şimdi üretmen şart değil; o bölümlere geçince birlikte güncelleriz.

```text
PixelLab ile zemin ve duvar dokuları üret (32x32, seamless, tam üstten, genel stil, arka plan dolu). Assets/Art/Incoming/Tiles/ altına kaydet:

BÖLÜM 3 — Codex (koyu mavi ve yeşil): l3_floor.png "dark blue floor with green code-like light traces", l3_wall.png "dark blue wall top with green edge light"
BÖLÜM 4 — Claude Araştırma Tesisi (turuncu, kırmızı, sıcak beyaz ışık): l4_floor.png "clean light grey lab floor tiles with warm orange accent lines", l4_wall.png "white-orange lab wall top with warm red edge light"
BÖLÜM 5 — Gemini Bulut Kompleksi (mavi ve mor): l5_floor.png "dark purple-blue floor with soft violet light grid", l5_wall.png "purple-blue wall top with white edge light"
BÖLÜM 6 — ChatGPT Merkez (yeşil, camgöbeği, beyaz): l6_floor.png "dark teal floor with bright cyan and white light lines", l6_wall.png "teal wall top with bright white-cyan edge light"

Bölüm 3 objeleri (Assets/Art/Incoming/Objects/):
- laser_emitter.png — "wall laser emitter device seen from above, red glowing lens"
- switch_off.png / switch_on.png — "wall lever switch seen from above", kapalıyken kırmızı, açıkken yeşil ışık
```

---

## 5. Duvarları yeniden üret (ilk denemede zeminle aynı çıktı)

İlk üretimde `l1_wall` / `l2_wall` zeminle neredeyse aynı göründü. Duvarın zeminden açıkça ayrılması gerekiyor: daha açık renkli, yükseltilmiş, kenarı parlak bir blok.

```text
PixelLab ile iki duvar dokusunu yeniden üret. Her biri 32x32, tam üstten bakış, kenarları kusursuz birleşen (seamless / tileable), arka plan dolu, genel stil kurallarını ekle. Bu doku duvarın ÜSTÜ: zeminden belirgin şekilde AÇIK renkli, kalın metal kaplama gibi görünmeli; zemin paneline benzememeli.

- Assets/Art/Incoming/Tiles/l1_wall.png — "raised solid tech wall top, bright green metal plating with bold riveted panel seams, much lighter than a dark floor, strong neon green highlight, no floor pattern"
- Assets/Art/Incoming/Tiles/l2_wall.png — "raised solid tech wall top, bright steel blue metal plating with bold riveted panel seams, much lighter than a dark floor, strong neon cyan highlight, no floor pattern"

Eski l1_wall.png ve l2_wall.png dosyalarının üzerine yaz.
```

> **Kayıt yeri:** Antigravity ilk seferde dosyaları Unity projesinin bir üst klasörüne (`Desktop/Zero Trace/Assets/...`) kaydetti. Antigravity'de çalışma klasörü olarak `Desktop/Zero Trace/ZeroTrace` klasörünü aç ya da ajana tam yolu ver: `C:\Users\sercan\Desktop\Zero Trace\ZeroTrace\Assets\Art\Incoming\`.

---

## Kontrol listesi (üretimden sonra)

- [ ] Bütün PNG'ler `Assets/Art/Incoming/` altında, yukarıdaki adlarla.
- [ ] Karakterlerde 4 yön var; yürüme şeritleri 6 kare (192x32), bekleme 4 kare (128x32).
- [ ] Objelerde arka plan şeffaf; zemin/duvar dokularında dolu.
- [ ] Hacker ile muhafız aynı ölçekte görünüyor.

Bitince bana "1. grup hazır" (veya hangisi bittiyse) yaz.
