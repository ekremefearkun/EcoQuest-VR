# Denizinyeri — Menü Sahnesi

VR geri dönüşüm oyununun ana menüsü. Bu klasörün dışına hiçbir dosya yazılmaz;
sahne, arayüz görselleri, modeller, malzemeler ve kod tamamen burada.

**Sahne:** `Scenes/DenizMenu.unity`

## Menüde ne var

| Sayfa | İçerik |
|---|---|
| **Ana sayfa** | Başlık, tanıtım, toplam yıldız / en iyi puan / oynanan bölüm kutucukları, altı düğmelik gezinme |
| **Bölümler** | Katalogdaki her bölüm için kart: açıklama, en iyi puan, yıldız, kilit ve "build listesinde değil" uyarısı |
| **Nasıl oynanır** | Kontrol listesi + altı atık kategorisi ve kutu renkleri (renkler `WasteCategoryExtensions`'tan okunur) |
| **Ayarlar** | Ses (ana/müzik/efekt), konfor (hareket, dönüş, snap açısı, tünel etkisi), oyun (el tercihi, zorluk, ipuçları, titreşim, boy ayarı), varsayılana dön, ilerlemeyi sıfırla |
| **Emeği geçenler** | Ekip ve kullanılan teknolojiler |
| **Çıkış** | Onay penceresi |

Sayfa geçişleri `MainMenuController` üzerinden; **Geri** düğmesi bir geçmiş
yığını tutar, yığın boşalınca ana sayfaya döner.

## Sahne nasıl üretiliyor

Menü elle dizilmiş değil, kodla üretiliyor — projedeki `ClassroomBuilder` ve
`RecyclingDemoBuilder` ile aynı yaklaşım.

| Dosya | İşi |
|---|---|
| `Editor/MenuTextureKit.cs` | Panel, kart, çubuk ve ikon görsellerini işaretli mesafe fonksiyonlarıyla üretir (PNG + 9-dilim ayarı) |
| `Editor/MenuUiKit.cs` | Arayüz yapı taşları: panel, yazı, düğme, kaydırıcı, seçenek serisi, satır |
| `Editor/MenuSceneBuilder.cs` | Sahnenin tamamı: ortam, modeller, tuval, sayfalar, XR kurulumu, doğrulama |
| `Editor/MenuMeshyImporter.cs` | `Models/` içindeki Meshy FBX'lerini optimize edip prefaba çevirir |
| `Editor/MenuToonMaterial.cs` | Ortak toon paletini menü malzemelerine uygular |

### Komutlar

Unity **kapalıyken**, proje kökünden:

```bash
"C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe" -batchmode -projectPath . -executeMethod Denizinyeri.Menu.Editor.MenuSceneBuilder.BuildBatch -logFile MenuBuild.log
```

| Metot | İşi | Sahneye dokunur mu? |
|---|---|---|
| `MenuSceneBuilder.BuildBatch` | **Sahneyi sıfırdan kurar** | **Evet — her şeyi ezer** |
| `MenuSceneBuilder.ValidateBatch` | Sahneyi açar, bağlantıları denetler | Hayır |
| `MenuSceneBuilder.CapturePreviewBatch` | Her sayfadan PNG önizleme alır (`Preview/`) | Hayır (kaydetmez) |
| `MenuSceneBuilder.AddScenesToBuildSettingsBatch` | Menüyü ve katalogdaki sahneleri Build Settings'e ekler | Hayır (proje ayarını değiştirir) |
| `MenuSceneBuilder.AttachToLevelsBatch` | Bölüm sahnelerine "Menü Köprüsü" nesnesini kurar | **Evet — bölüm sahnelerini kaydeder** |
| `MenuMeshyImporter.PrepareBatch` | Yalnızca modelleri yeniden prefablar | Hayır |

`BuildBatch` sahneyi baştan kurduğu için sahnede elle yapılan düzenlemeleri geri
alır. Kalıcı değişiklik için `MenuSceneBuilder` içindeki ölçüleri değiştir.

## Bölüm listesini düzenleme

Bölümler `LevelCatalog.asset` içinde. Yeni bölüm eklemek için sahneyi yeniden
kurmak gerekmez — kartlar çalışma anında katalogdan üretilir.

| Alan | İşi |
|---|---|
| Id | Kayıt anahtarı. Değişirse o bölümün skorları sıfırdan başlar |
| Title / Description | Kartta görünen ad ve açıklama |
| Scene Name | Yüklenecek sahnenin dosya adı (uzantısız) |
| Accent | Kartın renk şeridi |
| Required Stars | Kilit: toplam yıldız bu sayıya ulaşınca açılır |
| Playable | Kapalıysa kart "Yakında" olarak görünür |

## Build listesi ve bölüm sahneleri

Menü bölümleri `SceneManager.LoadSceneAsync` ile yükler; bir sahne **Build
Settings** listesinde değilse yüklenemez. Kart bunu "Build listesinde değil"
diye gösterir ve tıklanmaz — sessizce başarısız olmaz.

Bu iki komut **çalıştırılmış durumda**; sahneler ya da katalog değişirse tekrar
çalıştır:

```bash
"C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe" -batchmode -projectPath . -executeMethod Denizinyeri.Menu.Editor.MenuSceneBuilder.AddScenesToBuildSettingsBatch -logFile MenuBuildSettings.log
```

Menü listenin **ilk sırasına** konur, yani oyun menüyle açılır. Aynı işi
`File > Build Profiles` penceresinden elle de yapabilirsin; geri almak için
listeden satırları silmek yeterli.

```bash
"C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe" -batchmode -projectPath . -executeMethod Denizinyeri.Menu.Editor.MenuSceneBuilder.AttachToLevelsBatch -logFile MenuAttach.log
```

İkinci komut her bölüm sahnesine tek bir **"Menü Köprüsü"** nesnesi kurar:

| Bileşen | İşi |
|---|---|
| `XrComfortApplier` | Menüdeki hareket/dönüş/tünel/boy ayarlarını o sahnede uygular |
| `ReturnToMenu` | Kumandanın menü tuşu ya da Esc **basılı tutulunca** menüye döner |
| `LevelResultReporter` | Yalnızca `RecyclingGameManager` olan sahnelerde: puanı ve yıldızı kaydeder |

Komut tekrar çalıştırılabilir: var olan köprü silinip yeniden kurulur, sahnede
kopya nesne birikmez. Bir bölüm sahnesi yeniden üretilirse (örneğin
`RecyclingDemoBuilder.BuildBatch`) köprü gider, komutu tekrar çalıştır.

## Ayarlar gerçekten uygulanıyor

`MenuSettings` değerleri PlayerPrefs'te tutar ve her değişiklikte olay yayar.
Sahnedeki `XrComfortApplier` bu olayı dinler ve XR rig'e uygular:

- **Hareket:** `ContinuousMoveProvider` / `TeleportationProvider` açılır kapanır
- **Dönüş:** `SnapTurnProvider` ↔ `ContinuousTurnProvider`, snap açısı da yazılır
- **Tünel etkisi:** `TunnelingVignetteController.apertureSize`
- **Boy ayarı:** `XROrigin.CameraYOffset` (rig'in kendi değerinin üzerine eklenir)
- **El tercihi:** yürüme bir ele, dönüş diğerine bağlanır (kullanılmayan taraf `Unused`)

Ses: ana ses `AudioListener.volume`, müzik ve efekt seviyeleri `VolumeChannel`
bileşeni üzerinden. Projede AudioMixer varlığı olmadığı için bu yol seçildi.

`XrComfortApplier`'ı **oyun sahnelerine de** koyarsan ayarlar orada da geçerli
olur. Sahnedeki boş bir nesneye eklemen yeterli.

## Skor kaydı

Menüdeki yıldız ve en iyi puan gerçek sonuçlardan gelir. Zinciri
`LevelResultReporter` kurar (Menü Köprüsü nesnesinde):

1. Açılışta menüdeki zorluk ayarını `RecyclingGameManager.SetThreeStarTarget`
   ile uygular — yani "Zor" seçilirse üç yıldız için süre daralır.
2. Tur bitince `RecyclingGameManager.RoundCompleted` olayından puanı ve yıldızı
   alıp `MenuProgress`'e yazar.
3. `MenuProgress` yalnızca öncekinden iyi olan sonucu saklar, oynama sayacını
   her turda artırır.

Bölüm kimliği bileşenin `Level Id` alanında yazılıdır; boş bırakılırsa menü o
bölümü yüklerken bıraktığı `LevelResultReporter.PendingLevelId` kullanılır.

> `RecyclingGameManager` içine yalnızca iki ekleme yapıldı: `RoundCompleted`
> olayı ve `SetThreeStarTarget`. Var olan davranış değişmedi.

## VR arayüzü nasıl çalışıyor

- Tuval **dünya uzayında**, 1400×900 piksel, 0.0012 ölçek → 1.68 × 1.08 m,
  oyuncunun 1.62 m önünde ve 1.42 m yüksekliğinde.
- Tuvalde `TrackedDeviceGraphicRaycaster`, sahnede `EventSystem` + `XRUIInputModule`.
  Kumanda ışını ve poke etkileşimi bu ikisiyle çalışır.
- Düğme yüksekliği en az 60 piksel (≈7 cm) — ışınla ve parmakla rahat vurulur.
- Menü nesnelerinde **collider yok**: ışın modellere takılmadan panele ulaşır.
  `ValidateBatch` panelin 40 cm önünde collider bulursa hata verir.
- Sahne geçişi `ScreenFader` ile: kameranın önünde küçük bir yüzey kararır.
  VR'da ekran uzayı (Overlay) canvas çalışmadığı için bu yol seçildi.

### Masaüstünde test

Başlık olmadan denemek için XR Device Simulator gerekir:
`Edit > Project Settings > XR Plug-in Management > XR Interaction Toolkit >
Use XR Device Simulator in scenes`. Bu bir proje ayarı olduğu için menü kurulumu
kendiliğinden değiştirmez.

## Toon shader

Menünün bütün opak yüzeyleri projenin ortak shader'ını kullanır:
**`RecycleGame/Toon`** (`Shaders/Toon.shader`). Palet değerleri
`Shaders/README_Toon.md` içindeki ortak paletle birebir aynı — menü ile sınıf
sahnesi aynı görsel dili konuşsun diye `MenuToonMaterial` tek yerden yazar:

```
Shade Color     (0.35, 0.39, 0.55)
Outline Color   (0.07, 0.07, 0.09)
Ramp Steps      1
Ramp Threshold  0.25
Ramp Smoothness 0.03
Outline Width   0.5 cm
```

İki ayar menüye özgü:

| Malzeme | GI Posterize | Outline |
|---|---|---|
| Modeller (küre, maskot, ada, tabela) | 0.55 | açık |
| Zemin ve vurgu halkası | **0** | **kapalı** |

Zemin geniş düz bir yüzey: README_Toon'daki kural gereği GI kademelendirmesi 0.
Outline da kapalı — açık kalsaydı diskin çevresinde kalın siyah bir halka oluyordu.

Kararma yüzeyi (`M_Menu_Kararma`) URP/Unlit'te kaldı: toon shader saydamlık
desteklemiyor, sahne geçişi de tam olarak saydamlık gerektiriyor.

`ValidateBatch`, `01_Ortam` ve `02_Nesneler` gruplarındaki her renderer'ın toon
shader kullandığını denetler; biri URP/Lit'e düşerse kurulum hata verir.

## Meshy modelleri

`Models/` içindeki dört FBX Meshy ile üretildi, `MenuMeshyImporter` ile içe alındı.
Modeller önce **preview → refine (doku) → remesh** akışından geçirildi; remesh
adımı poligon sayısını düşürmek içindi:

| Model | Prefab | Vertex | Doku | Yükseklik |
|---|---|---|---|---|
| Dünya küresi + geri dönüşüm şeridi | `P_Menu_Kure` | 3.0k | 1024 px | 0.62 m |
| Maskot robot | `P_Menu_Maskot` | 6.0k | 1024 px | 1.05 m |
| Uçan ada | `P_Menu_Ada` | 4.0k | 1024 px | 0.95 m (sahnede ölçeklenir) |
| Tabela | `P_Menu_Tabela` | 11.4k | 512 px | 1.45 m |

Remesh üç modelde poligonu yaklaşık üçte ikisi kadar düşürdü. **Tabela remesh
edilmedi:** 2500 üçgende ince ok levhaları kayboluyor, 5000 ve 7000 denemeleri
Meshy tarafında zaman aşımına uğradı. Daha ucuz bir tabela istenirse yeni bir
remesh denemesi ya da elle sadeleştirme gerekir; sahnedeki toplam yük bugün
~29k vertex, menü için sorun değil.

Import ayarları: materyal importu kapalı (kendi URP Lit malzememiz atanır),
mesh sıkıştırma orta, vertex/poligon optimizasyonu açık, `isReadable` kapalı,
lightmap UV üretilmiyor (menü bake edilmiyor). Ölçek FBX'in kendi birimini
koruyacak şekilde çarpılarak ayarlanır — üzerine yazılırsa model 100× yanlış
boyuta gider.

**Modeli değiştirmek:** `Models/` içine aynı adla yeni FBX + `_BaseColor.png`
koy, `MenuMeshyImporter.PrepareBatch` çalıştır. Hedef yükseklik
`MenuMeshyImporter.Items` içinde.

## Testler

`Tests/Editor` altında, Test Runner'ın **EditMode** sekmesinde:

- `MenuSettingsTests` — varsayılanlar, sınırlar, bozuk kayıttan kurtarma, olaylar
- `MenuProgressTests` — en iyi skorun korunması, oynama sayacı, toplam yıldız, sıfırlama
- `LevelUnlockPolicyTests` — kilit kuralı ve kilit açıklaması

Testler `MenuSettings.Store`'u belleğe alır, oyuncunun gerçek PlayerPrefs
kaydına dokunmaz.

## Bilinen notlar

- Yeni sahne açılırken Unity kullanılmayan varlıkları bellekten atar. Bu yüzden
  `MenuSceneBuilder` bölüm listesi, kart prefabı, yazı tipi ve sprite'ları
  sahne oluşturulduktan **sonra** yeniden yükler; önce alınan referanslar
  "yok edilmiş nesne" hâline geliyordu.
- Sayfalar sahne dosyasında da kapalı kaydedilir; sahneyi editörde açan biri
  üst üste binmiş altı sayfa görmesin.
- `ValidateBatch` sahnedeki rastgele bir Canvas'ı değil, `MainMenuController`
  ile aynı nesnedeki tuvali denetler — XR rig'in kendi tuvalleri de sahnede.
- Yazı tipi Inter'den üretilen dinamik bir TMP varlığı (`Fonts/`), Türkçe
  karakterler önceden eklenmiş durumda.
