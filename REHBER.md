# Katana Projesi: Rehber

Bu belge oyunun temelini nasıl çalıştıracağını, tileset'i nasıl keseceğini ve oyuna nasıl aktaracağını,
ayrıca **elle çizmen gereken her şeyin listesini** anlatıyor.

---

## 1. Hızlı başlangıç

1. Unity'de projeyi aç.
2. `Assets/Scenes/Splash.unity` sahnesini aç ve **Play**'e bas. Ana menüde **Play** seni Level01'e götürür.
3. Game penceresinde çözünürlüğü **1920x1080** (ya da 16:9) yap.

3 level var: **Level01 → Level02 → Level03 → Ana menü**. Her levelin sonundaki parlayan kapıya girince
sonraki level açılır. Zemin `Tile_First_*` karolarıyla döşeli; sahnede oyuncu, antrenman mankenleri, kan sistemi,
HUD ve nişangah var. Bütün leveller duvar ve tavanla kapalı, her çukurun tabanı var (dipsiz düşüş yok).

> Menü **Katana > Levelleri Olustur (Level01-03)** üç leveli sıfırdan yeniden kurar ve `Level01-03.unity`
> dosyalarının **üzerine yazar**. Bir leveli elle düzenlemeye başlamadan önce `Save As` ile başka bir isimle kaydet
> ya da çizimi `Assets/Scripts/Editor/LevelBuilder.cs` içinde değiştir.

### Kontroller

| Tuş | Hareket |
|---|---|
| A / D | Koş |
| Space | Zıpla (basılı tutarsan daha yükseğe, havada tekrar basarsan double jump) |
| Duvara doğru basılı tut | Duvarda kay |
| Duvardayken Space | Duvardan zıpla (art arda yaparak duvar tırmanılır) |
| S + Space | Tek yönlü platformdan aşağı in |
| Left Shift | Atılma: yerde yuvarlanma, havada dash. Bu sırada hasar almazsın |
| Sol tık | Saldırı (imlece doğru, küçük bir itki verir) |
| Sağ tık | Ağır saldırı (0.45 sn şarj olur, sonra geniş alana daha fazla hasar verir) |
| Shift, sonra atılırken sol tık | Atılan kesik: daha uzağa fırlarsın, yol boyunca her şeyi kesersin |
| E | Silah: imlece ateş eder. 5 mermi var, bitince 10 sn dolum süresi başlar |
| R | Zamanı geri sar: ekran grileşir, TV efekti çıkar, 4 sn önceki konumuna dönersin. Ölüyken de çalışır |

Tuşları ana menüde **Settings > Controls** sekmesinden değiştirebilirsin (kaydedilir).

### Dosya yapısı

```
Assets/
  Scenes/               Splash, MainMenu, Level01, Level02, Level03
  Scripts/Core/         Damage, CameraFollow, HitStop, SpriteFX, BloodSystem, RewindScreenEffect, ParallaxLayer, Placeholder
  Scripts/Player/       PlayerController, PlayerInputReader, PlayerGun, TimeRewind
  Scripts/Combat/       Projectile, EnemyDummy
  Scripts/UI/           HUD, Crosshair, MainMenu, UIJuice, TitleBreathe, SplashScreen
  Scripts/Editor/       KatanaSetup, LevelBuilder, MainMenuBuilder, SplashBuilder (Katana menüsü)
  Art/UI/               UI_ ile başlayan arayüz sprite'ları
  Art/Placeholder/      geçici karolar ve sprite'lar (çizimlerin gelince silinebilir)
  Fonts/                PixelFont, PixelFontSmall
  Prefabs/, Audio/
```

### Hareket hissini ayarlamak

Tüm değerler **Player > Player Controller** üzerinde, Türkçe başlıklarla duruyor (Koşma, Zıplama, Duvar,
Atılma, Atılan Kesik, Saldırı, Ağır Saldırı, Can). Play moddayken değiştirip anında deneyebilirsin. Çıkınca
değerler geri döner, beğendiklerini not al. Birim olarak **1 birim = 16 piksel = 1 karo**.

`Show Debug Hitboxes` açıkken, efekt çizimin olmayan saldırılar yarı saydam kutu olarak görünür.

---

## 2. Pixel Perfect Kamera

`Main Camera` üzerinde URP'nin **Pixel Perfect Camera** bileşeni var:

| Ayar | Değer | Neden |
|---|---|---|
| Assets Pixels Per Unit | **16** | Bütün çizimler bu PPU ile import edilecek |
| Reference Resolution | **384 x 216** | 16:9 düşük çözünürlük. 1080p'de tam 5 kat büyür |
| Grid Snapping | **Upscale Render Texture** | Oyun gerçekten 384x216'da çizilip büyütülür, alt piksel titremesi olmaz |
| Crop Frame | None | Ekran oranı farklıysa siyah kenar istersen `Windowbox` yap |

`CameraFollow` kameranın konumunu da piksel ızgarasına yuvarlıyor, sarsıntı (shake) da burada.

**Piksel mükemmelliği için kurallar:**
- Her sprite'ı **PPU 16**, **Filter Mode: Point (no filter)**, **Compression: None** ile import et.
- Objeleri ölçeklerken (scale) sadece tam sayı kullan (1, 2, -1). 1.3 gibi değerler pikselleri bozar.
- Karakter karelerinin hepsi aynı tuval boyutunda olsun ve pivot hep aynı piksele (ayak ortası) gelsin.
- Daha büyük bir görüş alanı istersen referans çözünürlüğü değiştir (ör. 480x270, 1080p'de 4 kat). Bunu yaparsan
  `HUD > Reference Height` ve `RewindScreenEffect > Reference Height` değerlerini de aynı yükseklikle eşitle.

---

## 3. Tileset hazırlama (çizim tarafı)

### Boyutlar
- **Bir karo = 16x16 piksel.**
- Sayfa boyutu 16'nın katı olsun: 128x128, 256x256 gibi.
- Karolar arasında boşluk bırakmana gerek yok. Bırakacaksan her yerde aynı olsun (ör. 1 px) ve kesimde `Padding` olarak gir.

### Önerilen sayfa düzeni (zemin/duvar tileset'i)

Rule Tile ile otomatik döşeme yapabilmek için şu düzen iyi bir başlangıç:

```
 Sütun:  0     1     2     3     4      5      6
 Satır0 [SolÜ][Üst ][SağÜ][İçKöşe ┘][İçKöşe └][Tek üst ucu][Tek blok]
 Satır1 [Sol ][Orta][Sağ ][İçKöşe ┐][İçKöşe ┌][Tek dikey  ][Ince platform sol]
 Satır2 [SolA][Alt ][SağA][Orta var.1][Orta var.2][Tek alt ucu][Ince platform orta]
 Satır3 [yatay tek sol][yatay tek orta][yatay tek sağ][çatlak][kir][...][Ince platform sağ]
```

- **3x3 blok (sol üst köşe):** büyük duvar/zemin kütleleri.
- **İç köşeler (4 adet):** L şeklindeki birleşimler için.
- **Orta varyasyonları:** aynı karonun 2-3 farklı hali, tekrar eden görüntüyü kırar.
- **Tek yönlü platform:** ayrı karolar. Sadece üstteki 3-5 piksel dolu olsun, alt kısmı boş/saydam kalsın.

Ayrı sayfalar halinde çizmeni öneririm:
1. `tileset_ground.png`: zemin, duvar, tavan (çarpışmalı)
2. `tileset_platforms.png`: tek yönlü platformlar
3. `tileset_deco_back.png`: arka plan duvarları, pencereler, borular (çarpışmasız, karakterin arkasında)
4. `tileset_deco_front.png`: ön plan detayları (karakterin önünde: kablolar, korkuluk, buhar)
5. `props.png`: tek parça objeler (kapı, masa, tabela, neon). Bunlar karo değil, normal sprite olarak yerleştirilir.

---

## 4. Tileset'i Unity'de kesme ve oyuna aktarma (adım adım)

### 4.1 Import ayarları
1. PNG'yi `Assets/Art/Tilesets/` klasörüne sürükle (klasörü sen oluştur).
2. Dosyayı seç, Inspector'da şunları ayarla:
   - **Texture Type:** Sprite (2D and UI)
   - **Sprite Mode:** Multiple
   - **Pixels Per Unit:** 16
   - **Mesh Type:** Full Rect
   - **Filter Mode:** Point (no filter)
   - **Compression:** None
   - **Generate Mip Maps:** kapalı (Advanced altında)
3. **Apply**.

### 4.2 Sprite Editor ile kesme
1. Inspector'da **Open Sprite Editor**.
2. Üst menüde **Slice**'a tıkla:
   - **Type:** Grid By Cell Size
   - **Pixel Size:** X 16, Y 16
   - **Offset:** 0, 0
   - **Padding:** 0 (karolar arasında boşluk bıraktıysan o kadar, ör. 1, 1)
   - **Pivot:** Center
   - **Method:** Delete Existing
3. **Slice**, sonra sağ üstten **Apply**.
4. Boş (tamamen saydam) kareler de kesilir. İstersen tıklayıp `Delete` ile silebilirsin.

### 4.3 Tile Palette oluşturma
1. **Window > 2D > Tile Palette**.
2. **Create New Palette**: isim `Ground`, Grid: Rectangle, Cell Size: Automatic.
   `Assets/Art/Palettes/` içine kaydet.
3. Project penceresinden kestiğin **PNG'nin kendisini** palet penceresine sürükle.
4. Unity tile asset'lerinin nereye kaydedileceğini sorar: `Assets/Art/Tilesets/Ground/` seç.
5. Her tileset sayfası için ayrı palet yapabilirsin (Ground, Platforms, Deco).

### 4.4 Boyama: hangi Tilemap'e ne çizilir

Sahnedeki `Grid` altında 4 katman var. Palet penceresinin üstündeki **Active Tilemap** listesinden seçersin:

| Tilemap | Ne çizilir | Çarpışma |
|---|---|---|
| `Deco_Back` | Arka duvarlar, pencereler, borular | Yok, karakterin arkasında |
| `Ground` | Zemin, duvar, tavan. Duvar zıplaması bu katmandaki duvarlarda çalışır | Var (katı) |
| `OneWay` | Altından zıplanıp üstüne basılan platformlar | Sadece üstten |
| `Deco_Front` | Karakterin önünde görünen detaylar | Yok |

Araçlar: **B** fırça, **U** kutu doldurma, **G** kova, **I** damlalık, **D** silgi.
Fırçayla boyarken **Shift**'e basılı tutarsan siler. Geçici gri karoları bu şekilde silip yerine kendi karolarını çiz.

> Çarpışma şekilleri otomatik oluşur (Tilemap Collider 2D + Composite Collider 2D). Kendi karoların
> yamuk/eğimli ise sprite'ın **Custom Physics Shape**'ini Sprite Editor'de düzenleyebilirsin. Düz karolar için gerek yok.

### 4.5 Otomatik döşeme (Rule Tile, isteğe bağlı ama çok zaman kazandırır)
1. Project > sağ tık > **Create > 2D > Tiles > Rule Tile**. Adı `Ground_Rule`.
2. **Default Sprite**: orta karo.
3. **Tiling Rules**'a `+` ile kural ekle. Her kuralda 3x3 komşu ızgarası var:
   yeşil ok = "burada karo var", kırmızı X = "burada karo yok". Örnek: üstü X, altı ok, sağı ok, solu ok → `Üst` karosu.
4. Rule Tile'ı palete sürükle. Artık sadece bu tek karoyla boyarsın, kenarlar/köşeler kendiliğinden seçilir.

### 4.6 Karolar arasında ince çizgi (seam) görürsen
- Pixel Perfect Camera'nın **Upscale Render Texture** modunda olduğundan emin ol (genelde bunu çözer).
- Çözmezse: Project > Create > 2D > **Sprite Atlas** oluştur, tileset PNG'ni içine ekle, **Padding: 4** yap.

### 4.7 Karakter ve efekt sprite'ları
- Tuval önerisi: oyuncu **48x48** veya **64x48** (kılıç savurma kareleri geniş olduğu için). Bütün kareler aynı boyutta olsun.
- Ayaklar her karede aynı yerde dursun. Pivot: **Bottom Center** ya da Custom pivot ile ayak ortası.
- Kesme: Grid By Cell Size, hücre = kare boyutu (ör. 48x48).
- **Aseprite kullanıyorsan** `.aseprite` dosyasını doğrudan Unity'ye at (projede Aseprite Importer yüklü):
  - Import ayarında PPU 16, Pivot Alignment: Bottom Center.
  - Aseprite'taki **Tag isimlerini aşağıdaki state isimleriyle birebir aynı** yaparsan importer animasyonları
    ve Animator Controller'ı otomatik oluşturur. Bu controller'ı `Player > Visual > Animator`'a ata, hepsi bu.
- Aseprite kullanmıyorsan: Animation penceresinde her animasyon için bir clip yap, Animator Controller'da
  **state isimlerini aşağıdaki listeyle aynı** koy. **Geçiş (transition) çizmene gerek yok**, kod `Play()` ile değiştiriyor.

### 4.8 Efekt prefabı yapma (SpriteFX)
1. Hierarchy'de boş obje oluştur, `SpriteRenderer` + `SpriteFX` ekle.
2. `Frames` listesine efekt karelerini sırayla sürükle, `Fps` ayarla (12-24 arası iyi).
3. Objeyi Project'e sürükleyerek **prefab** yap, sahnedekini sil.
4. Prefabı ilgili alana sürükle (ör. `Player Controller > Slash Fx`).

Slash gibi yönlü efektleri **sağa bakacak şekilde** çiz. Kod imlecin yönüne göre döndürür, sola bakarken baş aşağı durmaması için çevirir.
Boş bıraktığın efekt alanları oyunu bozmaz, sadece o efekt görünmez.

---

## 5. Elle çizilecekler listesi

Boyut önerileri **oyun pikseli** cinsinden. Kare sayıları başlangıç önerisi, istediğin gibi artır.

### 5.1 Oyuncu animasyonları (Animator state isimleri birebir böyle olmalı)

| State | Kare | Not |
|---|---|---|
| `Idle` | 6-8 | nefes alma, döngü |
| `Run` | 8-10 | döngü |
| `Jump` | 2-3 | yükselme |
| `DoubleJump` | 4-6 | takla/dönüş. Yoksa `Jump` kullanılır |
| `Fall` | 2-3 | döngü |
| `WallSlide` | 2-4 | duvara tutunmuş, sırtı duvarda |
| `Roll` | 6-8 | yerde yuvarlanma. Yoksa `Dash` kullanılır |
| `Dash` | 3-4 | havada atılma |
| `DashSlash` | 4-6 | atılırken kesik, uzun yatay poz |
| `Attack` | 4-6 | hızlı tek savuruş (0.2 sn) |
| `HeavyCharge` | 4-6 | kılıcı geriye çekip güç toplama, döngü |
| `HeavyAttack` | 5-7 | büyük savuruş |
| `Hurt` | 2-3 | darbe alma |
| `Death` | 6-10 | ölme, son karede kalır (Loop Time kapalı) |

İsteğe bağlı: koşarken dönme (turn), koşudan durma (skid), iniş (land) için 2'şer kare.

### 5.2 Düşman (EnemyDummy için)
`Idle`, `Hurt`, `Death` (gerçek düşman yaparken: `Walk`, `Aim`, `Shoot`, `Attack` de eklenir).

### 5.3 Efektler: savaş
| Efekt | Alan | Öneri |
|---|---|---|
| Hafif kesik (slash) | `Slash Fx` | 3-5 kare, ~48x32, yarım ay şeklinde |
| Ağır kesik | `Heavy Slash Fx` | 5-7 kare, ~80x56, daha kalın ve parlak |
| Ağır saldırı şarjı | `Heavy Charge Fx` | 4-6 kare döngü (Loop açık), karakter etrafında enerji toplanması |
| Atılan kesik izi | `Dash Slash Fx` | 3-5 kare, uzun yatay ışık çizgisi ~96x16 |
| Vuruş kıvılcımı | `Hit Spark Fx` | 3-4 kare, ~16x16 |
| Namlu alevi | `Muzzle Flash Fx` (PlayerGun) | 2-3 kare, ~12x8 |
| Mermi | `Bullet Prefab` | 1 kare, ~6x2. Prefaba `Projectile` bileşeni ekle |
| Boş kovan | `Shell Fx` | 4-6 kare, küçük düşen kovan |
| Mermi duvara çarpma | `Bullet Impact Fx` | 3-4 kare, toz + kıvılcım |
| Düşman ölüm patlaması | `Death Fx` (EnemyDummy) | 4-6 kare, isteğe bağlı |

### 5.4 Efektler: kan (BloodSystem bileşeninin alanları)
| Sprite | Adet | Boyut |
|---|---|---|
| `Droplet Sprites` (uçan damla) | 4-6 varyasyon | 1x1 – 3x3 |
| `Floor Splat Sprites` (yerde leke) | 6-10 | 2x1 – 6x2, yatay |
| `Wall Splat Sprites` (duvarda leke) | 6-10 | 1x2 – 2x6, dikey, sağa doğru çiz |
| `Ceiling Splat Sprites` (tavanda) | 3-5 | 2x1 – 4x2 |

Ek olarak elle büyük kan birikintisi/sıçrama sprite'ları çizip ölüm anında yere koyabilirsin (ör. 16x4 gölcük).
Beyaz/gri tonlarda çizip `Tint Drawn Sprites`'ı açarsan renk koddan verilir.

### 5.5 Efektler: hareket
| Efekt | Alan | Öneri |
|---|---|---|
| Zıplama tozu | `Jump Dust Fx` | 4-5 kare, ~24x8 |
| Double jump halkası | `Double Jump Fx` | 4-5 kare, ~24x8 |
| İniş tozu | `Land Dust Fx` | 4-5 kare, ~32x8, iki yana yayılır |
| Atılma tozu/izi | `Dash Dust Fx` | 4-5 kare, sağa doğru çiz |
| Duvardan zıplama tozu | `Wall Jump Dust Fx` | 3-4 kare, duvara yapışık dikey toz |
| Koşma tozu (isteğe bağlı) | - | 3 kare, küçük |
| Afterimage / hayalet iz (isteğe bağlı) | - | dash sırasında karakterin yarı saydam kopyası (kod eklenebilir) |

### 5.6 Efektler: zamanı geri sarma
| Öğe | Alan | Öneri |
|---|---|---|
| "Geri sar" ikonu (◀◀ REW) | `RewindScreenEffect > Rewind Icon` | ~24x8, yanıp söner |
| VHS bozuk şerit | `RewindScreenEffect > Tracking Band Sprite` | 64x8 civarı, yatay parazit (stretch edilir) |
| Geri sarma başlangıç / bitiş flaşı | `TimeRewind > Rewind Start Fx / End Fx` | 3-5 kare, karakter etrafında |

(Gri ekran, film grain, kromatik sapma ve tarama çizgileri koddan geliyor, çizmen gerekmez.)

### 5.7 Ortam / atmosfer
- Arka plan paralaks katmanları: gökyüzü, uzak şehir silueti, yakın binalar (her biri ayrı PNG, objeye `ParallaxLayer` ekle).
- Neon tabelalar (yanıp sönen 2-3 kare), lambalar, ışık huzmeleri.
- Yağmur damlası, buhar, toz zerresi (ambiyans parçacıkları).
- Kapı (açılma animasyonu), kırılabilir cam, masa/sandık gibi objeler.

### 5.8 Ana menü
- Oyun logosu / başlık (büyük, ~200x60)
- Menü arka planı (384x216, isteğe bağlı 2-4 kare animasyon ya da paralaks katmanları)
- Butonlar, her biri 4 hal: **normal / üzerine gelince (hover) / basılı / pasif**
  - Oyna (Yeni Oyun), Devam Et, Bölüm Seç, Ayarlar, Çıkış
- Seçim imleci / ok (seçili butonun yanında)
- Menü paneli çerçevesi (**9-slice**: köşeler sabit, kenarlar uzar)
- Menü fare imleci

### 5.9 Ayarlar ve diğer ekranlar
- Slider: ray (track), dolgu (fill), tutamaç (handle). Ses / müzik / efekt seviyesi için.
- Toggle / checkbox: açık-kapalı (tam ekran, ekran sarsıntısı vb.)
- Sekme butonları (Görüntü / Ses / Kontroller)
- Tuş ikonları: klavye tuşları (A, D, W, S, E, R, Space, Shift), fare sol/sağ tık. Kontrol ekranı ve tutorial için.
- Duraklatma (pause) paneli: Devam, Ayarlar, Ana Menü
- Ölüm ekranı (ör. "geri sar ya da yeniden başla" yazısı)
- Bölüm sonu ekranı, bölüm seçme kartları (küçük resim + kilit ikonu)
- Yükleme ekranı (dönen ikon / kum saati, 4-8 kare)
- Diyalog kutusu (9-slice) + konuşan karakter portre çerçevesi + "devam" ok ikonu
- Etkileşim ipucu baloncuğu ("E" tuşu ikonu)

### 5.10 Oyun içi HUD (HUD bileşeninin alanları)
| Sprite | Alan | Öneri |
|---|---|---|
| Can dolu / boş | `Health Full / Empty` | 8x8 |
| Mermi dolu / boş | `Bullet Full / Empty` | 3x7 |
| Silah ikonu | `Gun Icon` | ~12x8 |
| Geri sarma ikonu | `Rewind Icon` | ~8x8 |
| Çubuk arka planı / dolgu | `Bar Background / Bar Fill` | 40x3 (dolgu düz renk olabilir) |
| Nişangah (normal + dolumda) | `Crosshair` objesinin SpriteRenderer'ı | 7x7 – 11x11 |
| Hasar alınca ekran kenarı kırmızı vinyet (isteğe bağlı) | - | 384x216 kenar gradyanı |

### 5.11 Yazı tipi (font)
Piksel art bir oyunda yazılar için **bitmap/piksel font** gerekir: ya hazır bir piksel TTF fontu kullan, ya da
harfleri (A-Z, 0-9, Türkçe karakterler ç ğ ı ö ş ü, noktalama) bir sprite sayfasına çiz. Örneğin her harf 5x7 piksel
olabilir. TextMeshPro ile sprite font oluşturulabilir.

### UI sprite'ları için not
- UI sprite'larını da **PPU 16, Point, Compression None** ile import et.
- 9-slice için Sprite Editor'de yeşil kenar çizgilerini (Border) ayarla, UI Image'da **Image Type: Sliced** seç.
- HUD tam sayı ölçekle büyüyor (1080p'de 5x). 1 çizim pikseli ekranda hep kare kalır.

---

## 6. Henüz yapılmayanlar / sonraki adımlar
- Gerçek düşman yapay zekası (devriye, görüş, ateş etme). `EnemyDummy` + `IDamageable` bunun temeli.
- Ses sistemi (kılıç, silah, adım, geri sarma sesi).
- Ana menü sahnesi ve sahne geçişleri (çizimlerin gelince kurulur).
- Atılma sırasında afterimage izi, mermiyi kılıçla geri sektirme, ağır çekim gibi ek mekanikler.
