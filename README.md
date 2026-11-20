# RecycleGame — VR Geri Dönüşüm ve Çevre Farkındalığı Oyunu

> Unity 6, OpenXR ve XR Interaction Toolkit ile geliştirilen; oyuncunun okul ortamlarındaki atıkları fiziksel olarak tutup doğru geri dönüşüm kutularına ayırdığı, doğru ve yanlış seçimlerin çevreyi gerçek zamanlı değiştirdiği eğitim amaçlı VR projesi.

Bu belge, projenin `main` dalındaki **27 Ağustos 2026 tarihli `033427b` commit’i** temel alınarak hazırlanmıştır. Kod, sahneler, proje ayarları, mevcut alt dokümanlar ve Git geçmişi birlikte incelenmiştir. Dolayısıyla README yalnızca “nasıl çalıştırılır?” sorusuna değil; sistemin neden böyle kurulduğuna, ekip üyelerinin ne yaptığına, hangi sorunların yaşandığına ve bugün hangi teknik borçların bulunduğuna da cevap verir.

## İçindekiler

- [Projenin amacı](#projenin-amacı)
- [Mevcut durumun kısa özeti](#mevcut-durumun-kısa-özeti)
- [Teknoloji yığını](#teknoloji-yığını)
- [Kurulum ve ilk çalıştırma](#kurulum-ve-ilk-çalıştırma)
- [Editörde ve VR başlıkta test](#editörde-ve-vr-başlıkta-test)
- [Android / Meta Quest build](#android--meta-quest-build)
- [Oyun döngüsü ve bölüm akışı](#oyun-döngüsü-ve-bölüm-akışı)
- [Sahneler](#sahneler)
- [Mimari](#mimari)
- [XR tutma sistemi ve “kinematik” kavramı](#xr-tutma-sistemi-ve-kinematik-kavramı)
- [Geri dönüşüm sistemi](#geri-dönüşüm-sistemi)
- [Puan, combo, doğruluk ve yıldızlar](#puan-combo-doğruluk-ve-yıldızlar)
- [Çevre simülasyonu](#çevre-simülasyonu)
- [Menü, ayarlar ve ilerleme kaydı](#menü-ayarlar-ve-ilerleme-kaydı)
- [Sanat, shader, ışık ve performans](#sanat-shader-ışık-ve-performans)
- [Proje klasör yapısı](#proje-klasör-yapısı)
- [Yeni içerik ekleme rehberi](#yeni-içerik-ekleme-rehberi)
- [Editör ve batch üretim araçları](#editör-ve-batch-üretim-araçları)
- [Testler ve kalite kontrol](#testler-ve-kalite-kontrol)
- [Karşılaşılan hatalar ve çözümler](#karşılaşılan-hatalar-ve-çözümler)
- [Bilinen tutarsızlıklar ve teknik borç](#bilinen-tutarsızlıklar-ve-teknik-borç)
- [Git, LFS ve ekip çalışma düzeni](#git-lfs-ve-ekip-çalışma-düzeni)
- [Katkıda bulunanlar](#katkıda-bulunanlar)
- [Tam commit geçmişi](#tam-commit-geçmişi)
- [Araştırma ve teknik dayanaklar](#araştırma-ve-teknik-dayanaklar)
- [Lisans ve üçüncü taraf varlıklar](#lisans-ve-üçüncü-taraf-varlıklar)

## Projenin amacı

RecycleGame, geri dönüşümü ezberletmek yerine oyuncuya fiziksel bir davranış olarak öğretmeyi amaçlar. Oyuncu bir VR kontrolcüsüyle atığı yakalar, inceler, uygun kutuyu seçer ve bırakır. Sistem sonucu değerlendirir; doğru seçim puan, combo ve çevre sağlığı kazandırırken yanlış seçim çevreyi kötüleştirir ve atığı yeniden denemek üzere geri gönderir.

Temel öğrenme hedefleri şunlardır:

- Kâğıt, plastik, cam, metal, organik ve evsel atık kategorilerini ayırt etmek.
- Atıkları renk ve etiket bilgisine göre doğru kutuyla eşleştirmek.
- Yanlış ayrıştırmanın göl, arazi, bitki örtüsü ve genel çevre sağlığı üzerindeki etkisini görmek.
- VR içinde yakın tutma, uzaktan tutma, taşıma, fırlatma ve güvenli hareket yöntemlerini deneyimlemek.
- Bölümleri sırayla tamamlayıp puan, doğruluk, süre ve yıldız üzerinden ilerlemek.

## Mevcut durumun kısa özeti

| Başlık | Güncel durum |
|---|---|
| Unity sürümü | `6000.3.11f1` — revision `3000ef702840` |
| Render pipeline | Universal Render Pipeline `17.3.0` |
| XR çalışma zamanı | OpenXR `1.17.1` |
| Etkileşim | XR Interaction Toolkit `3.5.1` |
| Girdi | Input System `1.19.0` |
| Hedef platform | Android tabanlı bağımsız VR; Meta Quest profilleri etkin |
| Android mimarisi | ARM64 |
| Android min / target SDK | 25 / 34 |
| Ana oynanış sahneleri | Login → Class → Canteen → Garden |
| Atık kategorisi | 6 |
| Projeye özel C# dosyası | 71 |
| Runtime ağırlıklı C# dosyası | 46 |
| Toplam Unity sahnesi | 38; buna paket/demo ve `_Recovery/0.unity` de dahildir |
| Toplam prefab | 323; buna örnek ve üçüncü taraf içerikler de dahildir |
| `main` commit sayısı | 61 |
| Otomatik test grubu | Recycling EditMode + Menu EditMode |
| Kök lisans | Yok; yayın öncesi eklenmeli |

### Şu anda oynanabilir ana akış

```text
LoginScene
    ↓
ClassScene ── 8 atığı ayır ──→ CanteenScene
    ↓                              ↓
öğretici bölüm                kantin geri dönüşümü
                                   ↓
                              GardenScene
                                   ↓
                         final → LoginScene
```

`LevelFlowController`, tur tamamlandıktan sonra beş saniye sonuç panelini gösterir ve bir sonraki sahneyi yükler. Sınıf `CanteenScene`e, kantin `GardenScene`e, final bahçe ise `LoginScene`e döner.

> **Önemli güncel durum:** `DenizMenu.unity` ve `RecyclingDemo.unity` proje içinde mevcut olmasına rağmen güncel `EditorBuildSettings.asset` listesinde değildir. Menü dokümanında menünün build listesinin ilk sırasında olması gerektiği yazsa da mevcut `main` bunu sağlamıyor. Ayrıntı için [Bilinen tutarsızlıklar](#bilinen-tutarsızlıklar-ve-teknik-borç) bölümüne bakın.

## Teknoloji yığını

### Temel paketler

| Paket | Sürüm | Projedeki rolü |
|---|---:|---|
| Unity Editor | `6000.3.11f1` | Proje ve sahne üretimi |
| Universal Render Pipeline | `17.3.0` | Mobil/XR uyumlu render pipeline |
| XR Interaction Toolkit | `3.5.1` | Grab, Near-Far Interactor, teleport, continuous move/turn, XR UI |
| OpenXR Plugin | `1.17.1` | Cihazdan bağımsız XR çalışma zamanı |
| Meta OpenXR | `2.5.1` | Meta Quest özellikleri ve profilleri |
| Android XR OpenXR | `1.3.1` | Android XR sağlayıcı desteği |
| XR Plug-in Management | `4.6.0` | Platform başına XR loader yönetimi |
| XR Core Utils | `2.6.0` | `XROrigin` ve XR yardımcıları |
| XR Hands | `1.8.1` | El izleme altyapısı ve örnekleri |
| Composition Layers | `2.5.0` | OpenXR composition layer desteği |
| Input System | `1.19.0` | Kontrolcü, klavye ve XR input action’ları |
| AI Navigation | `2.0.14` | Muhammed sahnesindeki dolaşan kedi / NavMesh davranışı |
| AR Foundation | `6.5.0` | Projede kurulu; ana VR döngüsünün zorunlu parçası değil |
| Post Processing | `3.5.4` | Görsel efekt altyapısı |

Paketlerin tek doğruluk kaynağı [`Packages/manifest.json`](Packages/manifest.json), editör sürümünün tek doğruluk kaynağı ise [`ProjectSettings/ProjectVersion.txt`](ProjectSettings/ProjectVersion.txt) dosyasıdır.

### Etkin OpenXR tarafı

Mevcut OpenXR ayarında Android için Meta Quest ve kontrolcü profilleri görülür:

- Meta Quest Support etkin.
- Meta Quest Touch Plus Controller Profile etkin.
- Oculus Touch Controller Profile hem Android hem Standalone için etkin.
- OpenXR Composition Layers Android için etkin.
- El etkileşim profilleri ve deneysel Android XR özelliklerinin büyük bölümü kapalıdır.

Bu dosya Unity tarafından yeniden sıralanabildiği için doğrudan metin düzenlemek yerine `Edit > Project Settings > XR Plug-in Management > OpenXR` arayüzünü kullanın.

## Kurulum ve ilk çalıştırma

### Gereksinimler

- Unity Hub
- Unity `6000.3.11f1`
- Unity kurulumu içinde Android Build Support
  - Android SDK & NDK Tools
  - OpenJDK
- Git
- Git LFS
- VR cihazda denenecekse Meta Quest Developer Mode ve USB debugging
- Windows üzerinde en azından ilk import için yeterli boş disk alanı; `Library/` yeniden üretildiği için proje boyutundan daha fazla alan gerekir

### 1. Depoyu klonlama

```bash
git lfs install
git clone https://github.com/gamzeasilturk/RecycleGame.git
cd RecycleGame
git lfs pull
```

Bu proje `.fbx`, `.png`, `.wav`, font, video, arşiv ve diğer büyük ikili dosyaları Git LFS ile izler. LFS kurulmadan yapılan clone sonunda dosyaların kendisi yerine küçük pointer metinleri kalabilir. Modelin bozuk görünmesi, görselin açılamaması veya Unity import hatası alınması halinde ilk kontrol:

```bash
git lfs status
git lfs pull
git lfs fsck
```

### 2. Unity Hub ile açma

1. Unity Hub’da **Add project from disk** seçin.
2. Bu `README.md`, `Assets`, `Packages` ve `ProjectSettings` klasörlerinin bulunduğu kökü seçin.
3. Projeyi tam olarak `6000.3.11f1` ile açın.
4. İlk Package Manager çözümlemesi ve asset import işlemi bitene kadar bekleyin.
5. Console’da compile error kalmadığını doğrulayın.
6. Ana akış için [`Assets/_Game/Gamze/Scenes/LoginScene.unity`](Assets/_Game/Gamze/Scenes/LoginScene.unity) sahnesini açın.

> Projeyi daha yeni/eski bir Unity sürümüyle açmak; sahne YAML’larını, paket ayarlarını, font atlaslarını ve OpenXR ayarlarını toplu biçimde değiştirebilir. Sürüm yükseltmesi ayrı branch ve ayrı commit üzerinden yapılmalıdır.

### 3. İlk açılış kontrol listesi

- `File > Build Profiles` içinde Android modülü görünüyor mu?
- `Edit > Project Settings > Player > Active Input Handling` değeri Input System ile uyumlu mu?
- `Project Settings > XR Plug-in Management > Android` altında OpenXR etkin mi?
- `Project Validation` ekranında kırmızı hata var mı?
- `Window > Package Manager` paketleri eksiksiz çözdü mü?
- Git LFS dosyaları gerçek binary içerik olarak geldi mi?
- Console’da script derleme hatası var mı?
- `LoginScene` Play Mode’da açılıyor mu?

## Editörde ve VR başlıkta test

### Masaüstü / XR Device Simulator

Projede XR Interaction Toolkit `3.5.1` Device Simulator örneği import edilmiştir. Bu, başlık takmadan baş ve kontrolcü pozlarını taklit etmeye yarar. Simulator prefabı ve input action’ları şu dizindedir:

```text
Assets/Samples/XR Interaction Toolkit/3.5.1/XR Device Simulator/
```

Menü ayrıca fare ile çalışan standart `Button.onClick` yolunu kullanır. Oyun sahnelerinde XR input action bağlantıları esas olduğundan simulator kontrolleri Unity’nin örnek prefabındaki atamalara bağlıdır.

### RecyclingDemo hızlı testi

1. [`Assets/Denizinyeri/Demo/RecyclingDemo.unity`](Assets/Denizinyeri/Demo/RecyclingDemo.unity) sahnesini açın.
2. Play’e basın.
3. Atıkları yakın veya uzaktan tutun ve kategorilerine göre kutulara bırakın.
4. Tur sırasında `R` tuşu round reset için kullanılabilir.
5. HUD üzerinde skor, combo, doğru, yanlış, kalan atık, süre ve yıldız sonucunu kontrol edin.

Bu demo şu anda build listesine dahil değildir; editör doğrulama ve sistem gösterimi içindir.

### Gerçek VR cihaz testi

- Başlığı OpenXR runtime olarak bağlayın veya Android build’i cihaza yükleyin.
- Sol ve sağ kontrolcüde Near-Far Interactor raylarının ve doğrudan tutmanın çalıştığını doğrulayın.
- Bir atığı elde hızlı hareket ettirip bırakarak fırlatma hızının korunduğunu kontrol edin.
- Atığı doğru, yanlış ve kutu dışındaki yüzeylere bırakarak üç davranışı ayrı test edin.
- Teleport, continuous move, snap/smooth turn ve vignette ayarlarını menü üzerinden ayrı ayrı deneyin.
- Fizik testi yalnızca simulator ile tamamlanmış sayılmamalıdır; cihazın gerçek tracking frekansı ve frame time’ı sonucu değiştirir.

## Android / Meta Quest build

### Build ayarları

Mevcut Player Settings değerleri:

| Ayar | Değer |
|---|---|
| Product Name | `RecycleGame` |
| Company Name | `DefaultCompany` |
| Android package id | `com.DefaultCompany.VRTemplate` |
| Version | `1.0` |
| Version Code | `1` |
| Minimum SDK | 25 |
| Target SDK | 34 |
| Architecture | ARM64 |
| Input backend | Input System Package |

`DefaultCompany` ve `com.DefaultCompany.VRTemplate` yayın için geçici değerlerdir. Store yüklemesinden önce ekip adına ve kalıcı package id’ye çevrilmelidir. Package id yayınlandıktan sonra değiştirilirse uygulama yeni bir uygulama gibi değerlendirilir.

### Güncel build sahne sırası

[`ProjectSettings/EditorBuildSettings.asset`](ProjectSettings/EditorBuildSettings.asset) içinde şu dört etkin sahne vardır:

| Index | Sahne | Rol |
|---:|---|---|
| 0 | `LoginScene` | Başlangıç / ana giriş |
| 1 | `ClassScene` | Birinci bölüm |
| 2 | `CanteenScene` | İkinci bölüm |
| 3 | `GardenScene` | Final bölüm |

Menü kullanılacaksa `DenizMenu` sahnesi ilk sıraya eklenmeli ve `ReturnToMenu` bileşeninin yükleyeceği sahne build listesinde bulunmalıdır. Menü editör aracı bu işi otomatik yapabilir; yine de sonuç elle doğrulanmalıdır.

### Build alma

1. `File > Build Profiles` açın.
2. Android profilini seçin ve gerekirse **Switch Platform** yapın.
3. Yukarıdaki sahne sırasını kontrol edin.
4. `Edit > Project Settings > XR Plug-in Management > Project Validation` içindeki Android hatalarını çözün.
5. Development Build yalnızca profil/debug aşamasında açık olsun.
6. Cihaza doğrudan yüklemek için **Build And Run**, APK almak için **Build** seçin.

### Yayın öncesi zorunlu işler

- Company Name ve package id değiştirilmeli.
- Keystore oluşturulup güvenli biçimde saklanmalı; repoya eklenmemeli.
- Uygulama ikonu, splash, sürümleme ve gizlilik metinleri tamamlanmalı.
- Quest cihaz üzerinde uzun süreli performans, ısınma ve tracking testi yapılmalı.
- Android target SDK mağaza gereksinimleri yayın gününde tekrar kontrol edilmeli.
- Kök lisans ve tüm üçüncü taraf varlık lisansları doğrulanmalı.

## Oyun döngüsü ve bölüm akışı

Temel round akışı şöyledir:

```text
WasteCatalog + WasteSpawnPoint
            │
            ▼
      WasteSpawner
            │ prefab üretir ve WasteSetup.Apply çağırır
            ▼
Rigidbody + Collider + XRGrabInteractable + WasteItem
            │ oyuncu Near/Far Interactor ile tutar
            ▼
        RecycleBin trigger
       ┌────────────┴────────────┐
       ▼                         ▼
 doğru kategori              yanlış kategori
 Accept + puan              Reject + hata
 combo artar                combo sıfırlanır
 çevre iyileşir             çevre kötüleşir
       └────────────┬────────────┘
                    ▼
       tüm atıklar doğru ayrıldı mı?
                    ▼
          RoundResult + yıldızlar
                    ▼
      LevelResultReporter / LevelFlowController
```

### Turun tamamlanma ölçütü

`RecyclingGameManager`, sahnedeki toplam atık sayısını bilir. Kabul edilen doğru atık sayısı toplam sayıya ulaştığında round tamamlanır, süre durur, doğruluk ve yıldız hesaplanır, `RoundCompleted` olayı yayınlanır.

### Doğru atık

- Aynı atık için tekrar trigger işlemine karşı kilit alınır.
- Atık eldeyse zorla bırakılır.
- Hızlar sıfırlanır.
- Kısa kabul animasyonu / küçülme uygulanır.
- Nesne devre dışı bırakılır.
- Doğru sayaç, combo ve puan artar.
- Çevre sağlığı yükselir.

### Yanlış atık

- Aynı atığın üst üste birden fazla collider ile puan kırması engellenir.
- Atık eldeyse bırakılır.
- Kutu dışına ve yukarı doğru reject impulse uygulanır.
- Hata sayısı artar, combo sıfırlanır.
- Çevre sağlığı düşer.
- Atık yeniden denenebilir.

### Güvenlik / reset

`ResetZone`, sınır dışına düşen nesneleri spawn pozuna döndürür. Ana Gamze sahnelerindeki `CanteenTrashSpawner` da kayıtlı sınırların dışına çıkan veya zeminin altına düşen atıkları gecikmeli olarak yeniden yerleştirir. Güncel spawner ayrıca bir `BoxCollider` ile tanımlanan rastgele alan içinde, atıklar arasında minimum mesafe bırakarak dağıtım yapabilir.

## Sahneler

### Ana oyun sahneleri

| Sahne | Durum | İçerik / görev |
|---|---|---|
| `LoginScene` | Build index 0 | Projenin güncel başlangıç sahnesi |
| `ClassScene` | Build index 1 | Öğretici sınıf bölümü; sekiz atık; bir sonraki `CanteenScene` |
| `CanteenScene` | Build index 2 | Kantin geri dönüşüm bölümü; yüzeye raycast ile atık dağıtımı; bir sonraki `GardenScene` |
| `GardenScene` | Build index 3 | Bahçe/final bölüm; tamamlanınca `LoginScene` |
| `LakeScene` | Build dışında | Göl çevresi ve kirlilik çalışmaları |
| `MountainScene` | Build dışında | İklim/terrain görsel geçiş çalışmaları |

Konum: [`Assets/_Game/Gamze/Scenes`](Assets/_Game/Gamze/Scenes)

### Denizinyeri sahneleri

| Sahne | Build durumu | Amaç |
|---|---|---|
| `DenizMenu` | Dahil değil | World-space VR ana menü |
| `RecyclingDemo` | Dahil değil | Altı kategori, random spawn ve tam recycling sistem demosu |
| `DenizSinif` | Dahil değil | Prosedürel üretilmiş 9 × 7,2 m VR sınıfı |

İlgili belgeler:

- [`Assets/Denizinyeri/OKUBENI.md`](Assets/Denizinyeri/OKUBENI.md)
- [`Assets/Denizinyeri/Demo/README_Demo.md`](Assets/Denizinyeri/Demo/README_Demo.md)
- [`Assets/Denizinyeri/Menu/OKUBENI_Menu.md`](Assets/Denizinyeri/Menu/OKUBENI_Menu.md)
- [`Assets/Denizinyeri/Shaders/README_Toon.md`](Assets/Denizinyeri/Shaders/README_Toon.md)

### Efe sahneleri

- `Assets/_Game/Efe/Scenes/EkremScene.unity`
- `Assets/_Game/Efe/Scenes/KantinScene.unity`

Bu sahneler kantin içeriği ve Efe/Ekrem tarafından eklenen modellerin çalışma alanlarıdır; güncel build listesinde değildir.

### Muhammed sahnesi

- `Assets/_Game/Muhammed/Scenes/MuhammedScene.unity`

Kedi dolaşımı, navigation, spor toplarının tutulup fırlatılması ve sınıflandırılmış atık varlıkları bu çalışma alanında geliştirilmiştir; güncel build listesinde değildir.

### Paket ve varlık mağazası demoları

Kalan sahnelerin bir bölümü XR Hands, XR Interaction Toolkit ve üçüncü taraf görsel paket örnekleridir. Bunlar ürün akışına otomatik olarak dahil edilmemelidir. Build listesine yalnızca gerçekten kullanılan oyun sahneleri eklenmelidir.

## Mimari

Proje tek bir monolitik manager yerine birkaç bağımsız katmana ayrılmıştır:

| Katman | Sorumluluk | Temel sınıflar |
|---|---|---|
| Veri | Kategori ve prefab eşleştirmesi | `WasteCategory`, `WasteCatalog`, `LevelCatalog` |
| Fizik / XR | Tutma, bırakma, fırlatma | `XRGrabInteractable`, `Rigidbody`, `WasteSetup` |
| Geri dönüşüm | Atık-kutu değerlendirmesi | `WasteItem`, `RecycleBin`, `ResetZone` |
| Round | Sayaç, puan, combo, süre, sonuç | `RecyclingGameManager`, `RecyclingScorePolicy` |
| Spawn | Katalogdan güvenli atık üretimi | `WasteSpawner`, `WasteSpawnPoint`, `CanteenTrashSpawner` |
| Çevre | Sağlık değerini görsel dünyaya uygulama | `EnvironmentHealthController`, `ClimateTerrainController`, `LakePollutionController` |
| Bağlantı | Round sonucunu çevreye ve menüye iletme | `RecyclingScoreEnvironmentAdapter`, `LevelResultReporter`, `LevelFlowController` |
| Menü | Sayfalar, ayarlar, level seçimi | `MainMenuController`, `MenuSceneLoader`, `XrComfortApplier` |
| Kayıt | Ayar ve en iyi sonuçların kalıcılığı | `MenuSettings`, `MenuProgress`, `PlayerPrefsMenuStore` |
| Editor tooling | Sahne/prefab üretimi ve doğrulama | `ClassroomBuilder`, `RecyclingDemoBuilder`, `MenuSceneBuilder`, `WasteTagger` |

### Assembly ayrımı

Denizinyeri kodu assembly definition dosyalarıyla bölünmüştür:

- `Denizinyeri.Recycling.Runtime`
- `Denizinyeri.Recycling.Editor`
- `Denizinyeri.Recycling.Tests.Editor`
- `Denizinyeri.Recycling.Demo.Editor`
- `Denizinyeri.Menu.Runtime`
- `Denizinyeri.Menu.Editor`
- `Denizinyeri.Menu.Tests.Editor`

Bu ayrım, editor-only API’lerin Android build’e sızmasını engeller ve test bağımlılıklarını runtime’dan uzak tutar.

### İki geri dönüşüm entegrasyonu

Projede tarihsel olarak iki yaklaşım bulunur:

1. **Denizinyeri typed sistemi:** `WasteCategory` altı kategori, `WasteCatalog`, `WasteSpawner`, `WasteItem` ve `RecycleBin` kullanır. Yeni içerik için tercih edilen ve test edilen yapıdır.
2. **Gamze environment bridge sistemi:** `RecyclingEnvironmentBridge` sahneyi isimlere göre tarar; `Cop_Kagit`, `Cop_Sise`, `Cop_Teneke`, `Kutu_Kagit` gibi adlardan dört kategori çıkarır ve runtime bileşenleri ekler. Eski sahneleri veri dönüşümü yapmadan çevre sistemine bağlamak için uyumluluk katmanıdır.

Yeni geliştirmede isim tabanlı algılama yerine typed Denizinyeri sistemi kullanılmalıdır. İsim tabanlı sistem yeniden adlandırmalara hassastır ve organik/evsel kategorilerini kapsamaz.

## XR tutma sistemi ve “kinematik” kavramı

Bu bölüm, projede bir nesne tutulurken hangi grab ayarının neden kullanıldığını açıklar.

### Etkileşim zinciri

```text
Sol / Sağ kontrolcü
        │
        ▼
XR Near-Far Interactor
  ├─ yakın temas: elin yanındaki nesne
  └─ uzak seçim: ray ile görülen nesne
        │ Select
        ▼
XR Grab Interactable
        │ hedef pozunu üretir
        ▼
XR General Grab Transformer
        │ poz / rotasyon dönüşümünü uygular
        ▼
Rigidbody + Collider
        │
        ▼
WasteItem / kutu trigger / fırlatma
```

`Near-Far Interactor`, iki ayrı “eşya fiziği” değildir; aynı seçme mekanizmasının yakın ve uzak hedef bulma biçimlerini birleştirir. Uzakta ray ile seçilen nesne yapılandırmaya göre ele çekilebilir. Buradaki “iple çekmek” gerçek bir ip, joint veya halat simülasyonu anlamına gelmez: hedef pozisyon kontrolcüye doğru taşınır ve kullanıcıya sanki görünmez bir iple çekiliyormuş hissi verir.

### Movement Type seçenekleri

| Tür | Unity’nin yaptığı | Güçlü yanı | Risk / bedel | Bu projede uygun kullanım |
|---|---|---|---|---|
| `Velocity Tracking` | Rigidbody’nin doğrusal ve açısal hızını hedefe ulaşacak şekilde ayarlar | Fiziksel engellerle en tutarlı seçenek; fırlatma doğal hisseder | El çok hızlıysa nesne biraz geriden gelebilir veya titreşebilir | Dinamik atıklar ve toplar için tercih edilen runtime ayarı |
| `Kinematic` | Tutarken Rigidbody’yi kinematic yapar ve fizik adımlarında hedefe taşır | Stabil ve öngörülebilir takip | Statik collider’ların içinden geçebilir; tutma sırasında kuvvetlerden etkilenmez | Hassas ve sakin taşınacak objeler / fizik engeli öncelikli değilse |
| `Instantaneous` | Her frame Transform pozisyonu ve rotasyonunu doğrudan hedefe yazar | En düşük görsel gecikme ve ele en sıkı takip | Collider içinden geçme/tünelleme riski en yüksek | UI benzeri veya çarpışma doğruluğu kritik olmayan objeler |

### Kinematik tam olarak nedir?

Normal bir **dynamic Rigidbody**, yerçekimi, çarpışma ve kuvvetlerle hareket eder. **Kinematic Rigidbody** ise “fizik dünyasında bulunur ama hareketini kuvvetler değil kod belirler.” Başka nesneler onu algılayabilir; fakat tutulduğu anda elin hedefini takip etmesi için motor gibi Unity tarafından taşınır. Bırakıldığında önceki dynamic durumu ve fırlatma hızı geri uygulanabilir.

Kısaca:

- Dynamic: “Dünya beni kuvvetlerle hareket ettirsin.”
- Kinematic: “Nereye gideceğimi kod söylesin, fizik beni sadece görsün.”
- Instantaneous: “Transform’um doğrudan elin pozuna yazılsın.”

### Projede gerçekten hangi tür kullanılıyor?

Burada iki farklı gerçek vardır:

- [`WasteSetup.cs`](Assets/Denizinyeri/Scripts/Runtime/Recycling/WasteSetup.cs), runtime üretilen atıkları **Velocity Tracking**, `Interpolate`, `ContinuousDynamic`, dynamic attach ve throw-on-detach ile ayarlar. `WasteSpawner` kullanan demo bunun üzerinden geçer.
- Güncel `ClassScene`, `CanteenScene` ve `GardenScene` YAML’larında sırasıyla **10, 14 ve 22** adet `m_MovementType: 2` kaydı vardır. XRI enum sırasına göre `2`, **Instantaneous** değeridir. Bu sahnelere önceden yerleştirilmiş objeler `WasteSetup.Apply` üzerinden geçmiyorsa Instantaneous kalır.

Bu nedenle “projenin grab türü nedir?” sorusunun tek kelimelik cevabı yoktur: **demo/runtime-spawn yolu Velocity Tracking; ana sahnelerde serialize edilmiş birçok obje Instantaneous’dır.** Tutarlı fizik hedefleniyorsa ana sahne objeleri de ortak `WasteSetup` yolundan geçirilmelidir.

### Fırlatma nasıl çalışır?

`throwOnDetach` açıkken XR Interaction Toolkit, seçim sona erdiğinde kontrolcünün izlenen hızını Rigidbody’ye aktarır. Bu gerçek bir ip veya yay değildir. Oyuncu kolunu hareket ettirip grip’i bıraktığında nesne o anki doğrusal ve açısal hızla devam eder. Prefabların bir bölümünde throw velocity scale `1.5` olarak serialize edilmiştir; runtime `WasteSetup` ise XRI’nin hız ölçeklerini `1.0` yapar.

### Önerilen fizik ayarı

Atık gibi küçük, duvar ve kutuyla çarpışması gereken objeler için projenin ortak hedefi:

```text
Rigidbody
  Mass: kategoriye göre 0.08–0.28 kg
  Interpolate: Interpolate
  Collision Detection: Continuous Dynamic
  Is Kinematic: false (boştayken)

XR Grab Interactable
  Movement Type: Velocity Tracking
  Throw On Detach: true
  Use Dynamic Attach: true
  Velocity / Angular Velocity Scale: 1
```

## Geri dönüşüm sistemi

### Kategoriler

Enum değerleri sahne ve prefab serialization’ını korumak için açıkça sabitlenmiştir. Sırayı değiştirmeyin; yeni kategori eklenecekse sona yeni sayı ekleyin.

| Sayısal değer | Enum | Türkçe ad | Kod rengi | Varsayılan kütle | Kutu prefabı |
|---:|---|---|---|---:|---|
| 0 | `Paper` | Kâğıt | Mavi | 0,08 kg | `P_Kutu_Kagit.prefab` |
| 1 | `Plastic` | Plastik | Sarı | 0,12 kg | `P_Kutu_Plastik.prefab` |
| 2 | `Glass` | Cam | Yeşil | 0,28 kg | `P_Kutu_Cam.prefab` |
| 3 | `Metal` | Metal | Kırmızı | 0,18 kg | `P_Kutu_Metal.prefab` |
| 4 | `Organic` | Organik | Kahverengi | 0,15 kg | `P_Kutu_Organik.prefab` |
| 5 | `Household` | Evsel | Koyu gri | 0,14 kg | `P_Kutu_Evsel.prefab` |

Ekran sırası enum sırasından bağımsızdır: **Organik → Plastik → Cam → Metal → Kâğıt → Evsel**.

> Muhammed’in sınıflandırma belgesi metal için açık gri, evsel için koyu gri tanımlar; runtime tablo ise metali kırmızı gösterir. Bu pedagojik olarak önemli bir veri tutarsızlığıdır. Yayın öncesi resmî standarda göre tek karar verilip model, etiket, UI ve kod birlikte güncellenmelidir.

### `WasteCatalog`

Her katalog girdisi şu bilgileri taşır:

- Atık prefabı
- Kategori
- Kullanıcıya gösterilecek ad
- Kütle override’ı
- Spawn ağırlığı

Spawner yalnızca sahnede kutusu bulunan kategorilerden seçim yapabilir. Böylece oyuncunun doğru kutusu olmayan bir atıkla kilitlenmesi engellenir.

### `WasteSpawnPoint`

Her nokta için:

- izin verilen kategoriler,
- olasılık / ağırlık,
- pozisyon ve rotasyon,
- spawn edilmeye uygunluk

tanımlanabilir. Boş filtre tüm uygun kategorilere izin verir.

### `WasteSetup.Apply`

Herhangi bir GameObject’i güvenli bir tutulabilir atığa dönüştüren ortak kurulum noktasıdır:

1. Collider yoksa renderer bounds’tan `BoxCollider` üretir.
2. Konkav `MeshCollider` varsa dynamic Rigidbody ile çalışabilmesi için convex yapar.
3. Rigidbody ekler veya düzeltir.
4. Kategoriye göre kütle verir.
5. Interpolation ve continuous collision detection açar.
6. `XRGrabInteractable` ekler ve Velocity Tracking ayarlar.
7. `WasteItem` ekler, kategori ve görünür adı kaydeder.

Yeni atıkların editor aracıyla veya spawner ile mutlaka bu ortak yoldan geçmesi, prefablar arasındaki ayar sapmasını azaltır.

### `RecycleBin`

- Kategori bilgisi taşır.
- Trigger’a giren `WasteItem`ı değerlendirir.
- Aynı atığın çoklu collider’larından gelen tekrarları kilitler.
- `FitToVisual`, trigger hacmini modelin renderer bounds’una göre ayarlayabilir.
- Doğru atığı kabul eder; yanlış atığı dışarı iter.
- Görsel kutunun kendi kapak collider’ları atığı geri sektiriyorsa yalnızca mantıksal trigger açık bırakılmalıdır.

## Puan, combo, doğruluk ve yıldızlar

### Doğru cevap puanı

```text
comboBonus = min((combo - 1) × 25, 100)
doğruPuanı = 100 + comboBonus
```

| Combo | Kazanılan puan |
|---:|---:|
| 1 | 100 |
| 2 | 125 |
| 3 | 150 |
| 4 | 175 |
| 5 ve üzeri | 200 |

Yanlış atış combo’yu sıfırlar. Mevcut `RecyclingScorePolicy` yanlış cevap için doğrudan negatif skor uygulamaz; hata doğruluğu ve combo devamlılığını etkiler.

### Doğruluk

```text
doğruluk = doğru / (doğru + yanlış)
```

Henüz deneme yoksa doğruluk `1.0` kabul edilir; round sonucu oluştuğunda zaten tamamlanmış doğru atıklar vardır.

### Yıldız hesabı

| Koşul | Yıldız |
|---|---:|
| Doğruluk `%70` altı | 1 |
| Doğruluk en az `%90` ve hedef süre içinde | 3 |
| Diğer tamamlanmış sonuçlar | 2 |

Menü zorluğuna göre üç yıldız hedef süresi:

| Zorluk | Hedef |
|---|---:|
| Kolay | 180 saniye |
| Normal | 120 saniye |
| Zor | 75 saniye |

Bu süre sert fail koşulu değildir; yalnızca üç yıldız eşiğini etkiler.

## Çevre simülasyonu

### Sağlık modeli

`EnvironmentHealthController`, `0..1` aralığında sağlık tutar:

```text
pollution = 1 - health
```

Varsayılan serialize değerler sahneye göre değişebilse de kodun temel alanları:

- doğru ayırma ödülü,
- yanlış ayırma cezası,
- çözülmemiş çöp başına zamanla kirlilik,
- tüm çöpler çözülünce temiz toparlanma hızı

olarak ayrılmıştır. Birden fazla çözülmemiş atık olduğunda kirlilik çarpanı her ek atık için `%10` büyür.

### Göl sistemi

`LakePollutionController`, normalize kirlilik değerini kullanarak:

- su rengini / bulanıklığını,
- yüzey ve terrain dokularını,
- yaşayan veya ölü balık görünümünü,
- bitki örtüsünü,
- yüzen çöp varlıklarını

kademeli biçimde değiştirir. Değişim yalnızca UI sayısı değildir; oyuncunun sonucunun dünyada görünür karşılığıdır.

### Dağ ve terrain sistemi

`ClimateTerrainController` başlangıçta `TerrainData`yı klonlar. Bu önemli bir korumadır: Play Mode sırasında yapılan yükseklik veya layer blend’i kaynak `.asset` dosyasını kalıcı olarak bozmaz. Kirlilik seviyesi yükseldikçe hedef yükseklik/doku durumları karıştırılır; runtime clone sahne kapanırken temizlenir.

### Round–çevre bağlantısı

`RecyclingScoreEnvironmentAdapter`, `RecyclingGameManager` olaylarını dinler ve doğru/yanlış işlemleri çevre sağlığı delta’larına çevirir. `CanteenRecyclingHUD` ise doğru, yanlış, kalan atık, çevre yüzdesi ve dört aşamalı çevre durumunu ekrana yazar.

## Menü, ayarlar ve ilerleme kaydı

### Menü sayfaları

`DenizMenu` world-space Canvas üzerinde şu sayfaları içerir:

- Ana sayfa
- Bölümler
- Nasıl oynanır
- Ayarlar
- Emeği geçenler
- Çıkış onayı

Canvas tasarım çözünürlüğü `1400 × 900`, world-space ölçeği yaklaşık `0.0012` olarak belgelenmiştir. XR UI input ile controller ray’leri; standart Unity `Button` yolu üzerinden de simulator/fare desteği kullanılır.

### Bölüm kataloğu

Güncel [`LevelCatalog.asset`](Assets/Denizinyeri/Menu/LevelCatalog.asset) üç oynanabilir bölüm tanımlar:

| ID | Başlık | Sahne | Gereken yıldız |
|---|---|---|---:|
| `class` | Sınıf | `ClassScene` | 0 |
| `canteen` | Kantin | `CanteenScene` | 0 |
| `garden` | Bahçe | `GardenScene` | 0 |

Şu anda bütün seviyelerin yıldız gereksinimi `0` olduğundan kilit sistemi kodda mevcut olsa da ilerleme kapısı fiilen açık durumdadır.

### Ayarlar

`MenuSettings`, değerleri `PlayerPrefs` üzerinden `Denizinyeri.Menu.*` anahtarlarıyla saklar:

- Master, music ve effect volume
- Hareket: Teleport Only / Walk Only / Both
- Dönüş: Snap / Smooth
- Snap açısı: 30° / 45° / 60°
- Comfort vignette: Off / Light / Strong
- Sağ / sol el tercihi
- Zorluk: Easy / Normal / Hard
- Boy düzeltmesi: `-0.4..+0.4 m`
- İpuçları
- Haptics

Varsayılan hareket `Both`, dönüş `Snap 45°`, vignette `Light`, el tercihi `Right`, zorluk `Normal`dır.

### İlerleme

`MenuProgress`, level başına:

- en iyi skor,
- en iyi yıldız,
- oynama sayısı,
- son oynanan level

değerlerini `Denizinyeri.Progress.*` anahtarlarıyla saklar. Daha kötü bir skor veya yıldız önceki en iyi değeri düşürmez; play count her round artar.

### Menüye geri dönüş

`ReturnToMenu`, `Escape` veya sağ/sol XR menu düğmesine **0,8 saniye basılı tutulduğunda** `DenizMenu`yu yükler. Hold kullanılması, VR’da yanlışlıkla tek dokunuşla bölümden çıkma sorununu azaltır. Menü build listesinde yoksa yalnızca warning üretir ve sahne yüklemeyi denemez.

## Sanat, shader, ışık ve performans

### Prosedürel sınıf

`DenizSinif` kodla üretilen yaklaşık `9 × 7,2 m`, `3,2 m` yüksekliğinde bir VR sınıftır. Belgelenen içerik:

- 12 öğrenci masa/sandalye seti
- öğretmen alanı
- pano ve portreler
- geri dönüşüm köşesi
- baked tavan aydınlatması
- Mixed ana güneş / Shadowmask
- yaklaşık 75 light probe
- reflection probe

Sahne üreticisi aynı sahneyi baştan kurabildiği için el ile yapılan değişiklikleri silebilir. Bu nedenle üretim komutları kontrollü çalıştırılmalıdır.

### Toon shader

Özel shader adı: `RecycleGame/Toon`.

Amaç, Quest/Android URP’de daha ucuz ve tutarlı stilize görünüm sağlamaktır. Belgelenen çalışma:

- 52 materyal toon shader’a dönüştürülmüştür.
- Ortak renk paleti kullanılır.
- Baked GI posterize desteği vardır.
- Geniş, düz mimari yüzeylerde bantlaşma oluşturmaması için bazı efektler kapatılır.
- Screen-space outline yerine daha ucuz inverted-hull yaklaşımı tercih edilmiştir.
- Cam ve PET gibi transparan materyaller URP/Lit kalır.

Sınırlamalar:

- Transparent surface desteği ana hedef değildir.
- Normal map ve terrain için genel çözüm değildir.
- Inverted hull keskin köşe ve iç içe meshlerde artefact üretebilir.
- Özel shader kullanan tüm materyaller gerçek Quest cihazda test edilmelidir.

### Meshy ve üçüncü taraf modeller

Projede AI/harici kaynaklı modeller ve Asset Store paketleri bulunur. Model eklerken:

- polygon sayısını,
- material slot sayısını,
- texture çözünürlüğünü,
- collider karmaşıklığını,
- import scale’i,
- lisans / atıf gereksinimini

kontrol edin. Görsel olarak küçük bir atık için yüksek poligonlu model ve çok sayıda ayrı material mobil VR’da pahalıdır.

### İsteğe bağlı alıştırma (ilk bölüm)

`ClassScene` ilk girişte bir karşılama paneli gösterir: **Alıştırma Yap** / **Alıştırmayı Geç**. Alıştırma uygulamalıdır ve her adım oyuncunun yaptığı işle ilerler: kontrolcü ışınıyla DEVAM'a basma → ışını çöpe doğrultma → kavrama tuşuyla alma → doğru renkteki kutuyu bulma → kutuya bırakma → puan/bölüm sonu açıklaması. Hedef çöp ve kutu yeşil bir okla işaretlenir; adımlar kısa bir sesle, doğru/yanlış atış mevcut `RecyclingFeedbackAudio` sesleriyle bildirilir.

- Alıştırma özel bir **alıştırma çöpü** kullanır (`WasteItem.IsPractice`). Kutular onu değerlendirir ama `RecyclingGameManager` saymaz; alıştırma puanı bölüm puanına karışmaz.
- "Alıştırmayı Bırak" her adımda vardır. Yanlış kutu adımı kilitlemez, çöpü düşürmek "tekrar al" adımına döndürür, kaybolan çöp oyuncunun önüne geri gelir.
- Bitince/çıkınca tüm geçici nesneler (panel, ok, alıştırma çöpü) silinir; oyuncu henüz atık ayırmadıysa tur saati sıfırdan başlar.
- Durum mevcut `MenuSettings.Store` (PlayerPrefs) ile `Denizinyeri.Tutorial.*` anahtarlarında saklanır (`TutorialProgress`). Panel bir kez cevaplandıktan sonra tekrar gösterilmez; ana menüdeki **ALIŞTIRMAYI BAŞLAT** düğmesi alıştırmayı yeniden açar; "İlerlemeyi sıfırla" alıştırmayı tekrar önerir.
- Kurulum: `Tools > RecycleGame > Install Tutorial` (`TutorialSetup`). Kod: `Assets/Denizinyeri/Menu/Runtime/Tutorial`. Testler: `TutorialFlowTests` / `TutorialProgressTests` (EditMode) ve gerçek sahnelerde uçtan uca `TutorialPlayModeTests` (PlayMode; `TUTORIAL_CAPTURE_DIR` ayarlıysa oyuncu görüntüsü de kaydeder).

### Kampüs gerçekçilik geçişi (Faz 2)

Sınıf, Kantin ve Bahçe sahneleri aynı kampüsü paylaşır; görsel iyileştirmeler ortak materyal/prefab/terrain varlıkları üzerinden yapıldığı için üç sahneye birlikte yansır. Geçiş tekrarlanabilir bir editör aracıdır: `Tools > RecycleGame > Environment Upgrade (assets + scenes)` (batch: `-executeMethod EnvironmentUpgrade.RunBatch -upgradeStep assets|scenes|all`, occlusion bake'i atlamak için `-skipOcclusion x`).

- **`RecycleGame/World Aligned Lit`** (`Assets/_Game/Environment/Shaders`): ölçeklenmiş küplerden ve UV'siz mesh'lerden oluşan mimari için dünya hizalı PBR. Baskın normal eksenine göre tek projeksiyon seçer; triplanar'ın üçte biri maliyetle her duvarda gerçek ölçekli doku verir. Okul sıvası, okul vurgu panelleri, kantin sıvası, bahçe duvarı, ağaç gövde/taç ve detay materyalleri bunu kullanır.
- **Toon → URP Lit:** oyun sahnelerinde kullanılan tüm `RecycleGame/Toon` materyalleri (menü hariç) Lit'e çevrildi. Toon'un ters-kabuk outline pass'i her nesneyi iki kez çiziyordu.
- **Zemin:** ortak `New Terrain 3` dört katmanla (çim, altıgen beton kilitli parke, asfalt, çakıl) avlu/kaldırım/yol/peyzaj olarak yeniden boyandı; düz zeminin gölge düşürmesi kapatıldı.
- **Dağlar:** iklim aşaması katmanları (kar/kaya) 288 m gerilmiş resimler yerine tekrar eden PBR kaya ve kar dokularıyla değiştirildi; aşama mantığı (`ClimateTerrainController`) aynı.
- **Mimari detay:** `BuildingDetailGenerator`, okul ve kantin duvarlarına ışın atarak yüzeye oturan süpürgelikleri, okul köşelerine iniş borularını, kantin kapısına aplikleri ve avlu kaldırımına bordürleri üretir. Her tür sahne başına tek birleşik mesh'tir (`Assets/_Game/Environment/Generated`).
- **Işık/atmosfer:** sahne başına ayrı güneş, trilight ortam ve lineer sis — Sınıf: sabah (GD güneş), Kantin: öğle, Bahçe: ikindi (GB, sıcak, uzun gölge). Güneş artık avluya bakan cepheleri aydınlatır.
- **Performans:** `Performance URP Config` gölgesi 2,5 m/4096'dan 30 m/2 cascade/2048'e; çevre statik batching; küçük ve zemin örtüsü nesnelerde gölge kapalı; 1,2 m altı statik nesnelere mesafe cull'lu `LODGroup`; sahne başına occlusion culling bake; oyun sahnelerinde 1024 px üstü dokulara Android 1024/ASTC sınırı.
- **Görsel denetim:** `Tools > RecycleGame > Audit Build Scenes` (`SceneAuditor`), her build sahnesinin nesne/üçgen/materyal/ışık/gölge sayılarını ve XR rig göz hizasından ekran görüntülerini üretir (batch'te `-nographics` olmadan çalıştırın).

### Quest performans ilkeleri

- Baked ışığı ve light probe’ları mümkün olduğunca koruyun.
- Realtime shadow atan ışık sayısını sınırlayın.
- Transparent materyalleri ve overdraw’ı azaltın.
- Convex MeshCollider’ı yalnızca gerçekten gereken objelerde kullanın; basit Box/Capsule collider tercih edin.
- Tek atık prefabında gereksiz çok renderer/material kullanmayın.
- Profiler ölçümü olmadan “optimize” edildi varsaymayın.
- Unity’nin bağımsız XR için URP rehberine göre Vulkan ve single-pass/multiview seçeneklerini cihaz hedefinde değerlendirin; shader uyumluluğunu test etmeden toplu geçiş yapmayın.

## Proje klasör yapısı

```text
RecycleGame/
├─ Assets/
│  ├─ _Game/
│  │  ├─ Deniz/                 # Deniz çalışma alanı ve sahneleri
│  │  ├─ Efe/                   # Kantin modelleri ve Efe sahneleri
│  │  ├─ Gamze/                 # Ana build sahneleri, çevre ve level flow
│  │  └─ Muhammed/              # Kedi, navigation, toplar, sınıflı atıklar
│  ├─ Denizinyeri/
│  │  ├─ Demo/                  # RecyclingDemo ve demo varlıkları
│  │  ├─ Editor/                # Sınıf/mesh/texture üretim araçları
│  │  ├─ Menu/                  # VR menü runtime, editor ve testleri
│  │  ├─ Prefabs/               # Atık kutuları ve ortak prefablar
│  │  ├─ Scripts/
│  │  │  └─ Runtime/Recycling/  # Typed recycling sistemi
│  │  ├─ Shaders/               # RecycleGame/Toon
│  │  └─ Tests/Editor/          # Recycling EditMode testleri
│  ├─ Samples/                  # Unity XR paket örnekleri
│  ├─ XR/                       # XR/OpenXR ayarları
│  └─ [third-party assets]      # Hayvan, gökyüzü, çevre vb. paketler
├─ Packages/
│  ├─ manifest.json             # Doğrudan paket bağımlılıkları
│  └─ packages-lock.json        # Çözülmüş transitif sürümler
├─ ProjectSettings/
│  ├─ ProjectVersion.txt
│  ├─ EditorBuildSettings.asset
│  └─ ProjectSettings.asset
├─ .gitattributes               # Unity YAML merge + Git LFS kuralları
└─ .gitignore                   # Library, Temp, Logs, Builds vb.
```

### Hangi klasörler commit edilmez?

`Library`, `Temp`, `Obj`, `Logs`, `Build`, `Builds`, `UserSettings`, IDE cache’leri ve üretilen solution/project dosyaları `.gitignore` kapsamındadır. Bunların silinmesi kaynak içeriği silmez; Unity yeniden üretir. Fakat yeniden import uzun sürebilir.

## Yeni içerik ekleme rehberi

### Yeni atık ekleme

1. Modeli ekip üyesine ait uygun asset klasörüne ekleyin.
2. Import scale ve pivot’u kontrol edin.
3. Mümkünse basit collider kullanın.
4. `WasteTagger` ile kategori, görünen ad ve kütleyi tanımlayın veya prefabı `WasteSetup.Apply` yolundan geçirin.
5. Oluşan prefabı `WasteCatalog` içine ekleyin.
6. Sahnedeki ilgili kategori kutusunun bulunduğundan emin olun.
7. Spawn point filtresi varsa yeni kategoriyi izin listesine ekleyin.
8. Yakın tutma, uzak tutma, çarpışma, fırlatma, doğru kutu ve yanlış kutu senaryolarını test edin.
9. `.meta` dosyasıyla birlikte commit edin.

### Yeni kategori ekleme

Bu işlem yalnızca enum’a satır eklemek değildir:

1. `WasteCategory` sonuna yeni, sabit bir sayısal değer ekleyin.
2. `WasteCategoryExtensions.Table` içine ad, renk ve prefab yolu ekleyin.
3. `DisplayOrder` içine kategoriyi ekleyin.
4. Kutu prefabını üretin ve `RecycleBin` kategorisini ayarlayın.
5. Katalog ve spawn filtrelerini güncelleyin.
6. UI metni/renklerini kontrol edin.
7. `WasteCategoryTests` ve spawner testlerini güncelleyin.
8. Save migration gerekip gerekmediğini değerlendirin.

Mevcut enum sayılarının yerini değiştirmek eski sahne/prefab verisini sessizce başka kategoriye dönüştürür; yapılmamalıdır.

### Yeni kutu ekleme

1. Model ve görsel materyali hazırlayın.
2. Kök veya trigger child üzerine `RecycleBin` ekleyin.
3. Kategoriyi seçin.
4. `FitToVisual` ile trigger hacmini üretin.
5. Trigger’ın kutu ağzını kapsadığını, zemini veya yanındaki kutuyu kapsamadığını kontrol edin.
6. Görsel model collider’ı atığı dışarı sektiriyorsa ilgili collider’ı kapatın.
7. Atığın hem yavaş bırakma hem fiziksel fırlatma ile bir kez işlendiğini test edin.

### Yeni spawn noktası ekleme

1. Boş bir GameObject oluşturup `WasteSpawnPoint` ekleyin.
2. Objeyi zemin içine girmeyecek yüksekliğe taşıyın.
3. Gerekirse kategori filtresi belirleyin.
4. Aynı noktada üst üste spawn olmayacağını test edin.
5. O noktadan üretilebilen her kategorinin sahnede kutusu olduğundan emin olun.

### Yeni level ekleme

1. Sahneyi `Assets/_Game/<Kişi>/Scenes` altında oluşturun.
2. XR Origin, Interaction Manager, Input Action Manager ve locomotion bileşenlerini doğrulayın.
3. Recycling manager, HUD ve gerekiyorsa environment adapter ekleyin.
4. `LevelResultReporter` ekleyin.
5. `LevelCatalog.asset` içine benzersiz ve sonradan değişmeyecek bir `id` ile entry ekleyin.
6. Sahneyi Build Settings’e ekleyin.
7. Önceki sahnenin `LevelFlowController.nextSceneName` alanını güncelleyin veya final akışını ayarlayın.
8. Menu card’ın açılma koşulunu ve build listesi kontrolünü test edin.
9. Menüye dönüş hold davranışını test edin.

Level `id` değiştirilirse PlayerPrefs’teki eski skorlar yeni kimliğe taşınmaz.

## Editör ve batch üretim araçları

### Prosedürel sınıf araçları

Temel sınıflar:

- `MeshKit`: basit mesh üretimi
- `TextureKit`: procedural texture üretimi
- `ClassroomBuilder`: sahne hiyerarşisi ve içerik
- `MeshyImporter`: harici model import / yerleştirme
- `ClassroomPreview`: önizleme yakalama

Belgelenen batch girişleri:

- `RefreshTexturesBatch`
- `BakeBatch`
- `CaptureBatch`
- `PrepareBatch`
- `BuildBatch`

Sahneyi baştan kuran `BuildAll` elle yapılan değişiklikleri üzerine yazabildiği için Tools menüsündeki riskli builder komutları bilinçli olarak kaldırılmıştır.

### Recycling demo araçları

- `RecyclingDemoBuilder`: demo sahnesini üretir.
- `WasteTagger`: seçilen modelleri kategoriye göre etiketleyip prefablaştırır.
- Özel inspector’lar: catalog, bin, item ve spawn point doğrulama/kolay düzenleme sağlar.

### Oyun sahnesi doğrulayıcısı

`Assets/_Game/Gamze/Editor/GameSceneValidator.cs`, Build Settings'teki sahneleri açıp şunları denetler: eksik script, EventSystem/XRUIInputModule eksikliği, grab etkileşimcisiyle aynı etkileşim katmanını paylaşan teleport alanları, her atık kategorisi için kutu bulunması, atık collider'ının görseli kaplaması ve `LevelFlowController` hedef sahnesi.

- Editörde: `Tools > RecycleGame > Validate Game Scenes`
- Batch: `-batchmode -executeMethod GameSceneValidator.ValidateBatch` (hata varsa çıkış kodu 1)

### Menü araçları

Belgelenen batch girişleri:

- `BuildBatch`
- `ValidateBatch`
- `CapturePreviewBatch`
- `AddScenesToBuildSettingsBatch`
- `AttachToLevelsBatch`

> Batch mode çalıştırmadan önce projeyi açık Unity Editor örneğinde kapatın. Unity aynı projeyi iki ayrı process içinde yazılabilir olarak açmayı reddedebilir; açsa bile asset database çakışması riski vardır.

## Testler ve kalite kontrol

### Recycling EditMode testleri

[`Assets/Denizinyeri/Tests/Editor`](Assets/Denizinyeri/Tests/Editor) altında şu davranışlar test edilir:

- Combo bonusunun 100 puanda sınırlandırılması
- Doğruluk hesabına yanlış denemelerin dahil edilmesi
- Yıldızların doğruluk ve süre hedefini izlemesi
- Aynı atığın duplicate trigger ile iki kez işlenmemesi
- Her kategorinin ad, renk ve kutu prefabına sahip olması
- Display order’ın her kategoriyi tam bir kez içermesi
- Kutu prefab yollarının benzersiz olması
- Enum sayılarının sabit kalması
- Spawner’ın yalnızca kutusu bulunan kategorileri üretmesi
- Spawn point kategori filtresi
- Respawn öncesi eski round nesnelerinin temizlenmesi

### Menu EditMode testleri

[`Assets/Denizinyeri/Menu/Tests/Editor`](Assets/Denizinyeri/Menu/Tests/Editor) altında:

- kilitsiz / yıldız gerektiren / playable olmayan level politikası,
- eksik yıldız mesajı,
- ilk oynanabilir level seçimi,
- en iyi skor ve yıldızın korunması,
- play count,
- toplam yıldız,
- reset ve last played,
- varsayılan ayarlar,
- volume ve boy offset clamp,
- bozuk enum/snap değerinin fallback’i,
- ayar değişim event’i,
- zorluk-süre ilişkisi

test edilir.

### Test çalıştırma

Unity Editor içinde:

```text
Window > General > Test Runner > EditMode > Run All
```

CI/batch örneği — Unity yolunu kendi makinenize göre değiştirin ve önce açık Editor’ü kapatın:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.11f1\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\path\to\RecycleGame" `
  -runTests -testPlatform EditMode `
  -testResults "C:\path\to\TestResults.xml" `
  -logFile "C:\path\to\EditModeTests.log"
```

### Manuel kabul testleri

- [ ] Login’den ana bölüme geçiş
- [ ] Class → Canteen → Garden → Login akışı
- [ ] Her kategori için en az bir doğru ve bir yanlış kutu denemesi
- [ ] Aynı atığın birden fazla collider ile yalnızca bir sonuç üretmesi
- [ ] Yakın grab ve ray ile uzak grab
- [ ] Kontrollü bırakma ve hızlı fırlatma
- [ ] Sınır dışına düşen atığın resetlenmesi
- [ ] Round reset
- [ ] Puan/combo/doğruluk/yıldız hesabı
- [ ] Çevrenin doğru işlemde iyileşmesi, yanlışta kötüleşmesi
- [ ] Snap ve smooth turn
- [ ] Teleport, walk ve both ayarları
- [ ] Comfort vignette
- [ ] Menüye 0,8 saniye hold ile dönüş
- [ ] Quest cihazda ses, haptics, frame time ve termal davranış

> Bu README hazırlanırken Unity açık olduğundan, proje dokümanında belirtilen aynı-proje batch çakışmasını yaratmamak için batch test suite yeniden çalıştırılmadı. Testlerin varlığı ve kapsamı kaynak koddan doğrulandı; “tümü geçiyor” iddiası yapılmamaktadır.

## Karşılaşılan hatalar ve çözümler

Bu tablo, commit mesajları, proje içi teknik belgeler ve mevcut kodda bulunan koruma mekanizmalarından çıkarılmıştır. Varsayımsal sorunlar “karşılaşıldı” diye sunulmamıştır.

| Sorun / belirti | Kanıt / kök neden | Uygulanan çözüm | Tekrar olmaması için |
|---|---|---|---|
| Atık kutuya bir kez girdiği halde birden fazla doğru/yanlış sayılması | Atığın birden fazla child collider’ı aynı trigger olayını üretebilir | `WasteItem` sort-attempt lock ve `RecyclingBinRuntime` collider kümeleri | Duplicate-trigger testini koruyun; işlem bitmeden kilidi açmayın |
| Yanlış kutuya atılan nesnenin elde kalması veya kutunun içinde sıkışması | Select state bitmeden fiziksel reject uygulanması | Force release, dışa+yukarı impulse, kısa kilit ve spawn’a dönüş | Yanlış atışı hem elde tutarken hem bırakarak test edin |
| Dinamik Rigidbody üzerinde konkav MeshCollider hatası | Unity dynamic Rigidbody + non-convex MeshCollider kombinasyonunu desteklemez | `WasteSetup` bütün non-convex MeshCollider’ları convex yapar | Küçük atıklarda mümkünse primitive collider kullanın |
| Objenin zeminden geçmesi / dünya dışına düşmesi | Discrete collision, yüksek hız, yanlış spawn yüzeyi veya sınır dışı fizik | Continuous Dynamic, interpolation, ResetZone ve spawner bounds kontrolü | Düşük FPS ve hızlı fırlatma senaryosu test edin |
| Kantinde çöpün yüzey içine, uygun alan dışına veya üst üste doğması | Sabit konumlar farklı sahne geometrisiyle çakıştı | `b2bd08d`: raycast yüzey yerleştirme ve boundary reset; `9b0897e`: BoxCollider rastgele spawn alanı ve minimum ayrım | Spawn gizmo, alan collider’ı, minimum mesafe ve raycast layer mask’ini sahne değişince tekrar kontrol edin |
| Kutu kapağı / görsel collider atığı dışarı sektiriyor | Mantıksal trigger ile fiziksel model collider’ı aynı hacimde çatışıyor | Demo kurulumunda görsel model collider’larını kapatıp ayrı trigger kullanma | `FitToVisual` sonrası fizik collider’larını tek tek kontrol edin |
| Hızlı atılan nesne trigger’da anında yanlış değerlendiriliyor | Nesne hâlâ yüksek hızdayken veya eldeyken trigger içinde | `RecyclingBinRuntime`: seçiliyken bekleme, settle duration ve maksimum kabul hızı | `settleDuration` ve velocity eşiğini gerçek cihazda ayarlayın |
| Procedural mesh bake sonrasında siyah / ters yüzey | Üçgen winding, normal veya UV2 hatası | Mesh üretiminde winding/normals düzeltildi; UV2 üretim adımı eklendi | Backface görünümü ve baked lighting’i birlikte test edin |
| Tahtadaki çizim/işaretin aynalı görünmesi | Mesh yönü / UV yönü tersliği | Classroom builder tarafında yön düzeltmesi | Tekst ve asimetrik işaret içeren test texture’ı kullanın |
| Texture yenilenince materyal referanslarının kopması | Materyal asset’ini yeniden yaratmak GUID değiştirir | Texture refresh yalnızca PNG içeriğini yeniden yazar; asset/GUID korunur | Var olan `.mat`/`.meta`yı silip yeniden üretmeyin |
| Terrain merge conflict ve terrain verisinin bozulma riski | Unity terrain assetleri binary; satır bazlı merge edilemez | `f532f52` conflict resolution, `cd8a88c` güvenli terrain restore; `.gitattributes` terrain’i binary işaretler | Aynı terrain assetinde eşzamanlı çalışmayın; sahiplik belirleyin |
| Türkçe font atlası merge conflict | Aynı TMP dynamic font asseti farklı branchlerde değişti | `e8d0919` main’in demo font atlasını seçerek conflict temizledi | Font atlası sahipliği belirleyin; generated atlas değişikliklerini ayrı commit edin |
| Menü builder sonrası bazı referansların `Destroyed` olması | Scene load/rebuild sırasında eski UnityEngine.Object referanslarının tutulması | Builder’ın sahne yükleme sınırlarında referansları yeniden çözmesi belgelenmiş | Rebuild sonrası validate çalıştırın; statik scene object cache tutmayın |
| Menü sayfası görünmediği halde raycast alması | Gizli world-space Canvas/page objeleri aktif kalabiliyor | `MenuPage.SetOpen` ile aktiflik/raycast düzeni tek noktada | Her sayfada görünürlük ve raycast’i birlikte doğrulayın |
| Menü butonu Editör üretiminde bağlanmış görünse de runtime’da çalışmaması | `AddListener` ile kurulan bazı dinleyiciler sahneye serialize edilmedi | `MainMenuController.BindRuntimeButtons` Start’ta metinlere göre bağlar | Buton label’larını keyfi değiştirmeyin veya explicit binding’e geçin |
| Build’de “sahne yüklenemedi” | Sahne `EditorBuildSettings` listesinde değil | `MenuSceneLoader` yüklemeden önce build listesini tarar ve kullanıcıya mesaj verir | Yeni level checklist’inde build listesi adımını zorunlu tutun |
| Yanlışlıkla menu tuşuna dokununca oyundan çıkma | Tek press çok hassas | `ReturnToMenu` için 0,8 saniye hold interaction | Cihaz bazında menu button davranışını test edin |
| Sınıf tutorial’ında atık sayısının değişmesi | Sahne optimizasyonu sırasında hedef içerik kaydı | `0ebd508` ile sekiz atık korunacak biçimde düzeltildi | Tutorial expected count için otomatik scene validation ekleyin |
| Recycling sahnelerinin değişiklik sonrası bozulması / ağırlaşması | Birleşen sahne ve asset değişiklikleri | `e017057` ile sahneler restore ve optimize edildi | Sahne değişikliklerini küçük commitlere bölün, cihaz profili alın |
| Hareket konfigürasyonunun ekip kararından sapması | `61605a9` teleport-only yaptı; daha sonra menü varsayılanı `Both` oldu | Konfor ayarları `XrComfortApplier` altında merkezileştirildi | Ürün kararı verip sahne serialize ayarları ve menu default’unu eşitleyin |
| Bahçede XR ışınıyla çöp seçilemiyor; ışın zemini seçiyor | (1) Görünmez `Teleportation Area` / `Zemin` teleport alanları **Default** etkileşim katmanındaydı; Near-Far grab ışını zemini geçerli hedef sayıp çöplerin önüne koyuyordu. (2) Bahçedeki 18 atığın BoxCollider'ı ebeveyn ölçeği (2 × 2,054 = 4,109) hesaba katılmadan üretilmişti; collider görselin ~%24'ü kadardı. (3) Evsel atık vardı ama Evsel kutusu yoktu; tur bitemiyordu | Teleport alanları `Teleport` etkileşim katmanına alındı; collider'lar ×4,1087 düzeltildi; `GardenBin_Evsel` eklendi; `WasteItem` aşırı küçük collider'ı runtime'da onarıp uyarı veriyor | `Tools > RecycleGame > Validate Game Scenes` doğrulayıcısını sahne değişikliklerinden sonra çalıştırın |
| Shader import sırasında `Simulation/*` unsupported warning’leri | XR/AR Simulation shader’ları bazı import/derleme hedeflerinde subshader bulamıyor | Bunlar ana `RecycleGame/Toon` shader hatasıyla karıştırılmamalı; hedef platform shader logu ayrı incelenmeli | Android build’de gerçekten kullanılan shader variantlarını doğrulayın |
| Batch process Package Manager / license uyarıları | `-noUpm`, lisans servisi veya asset import worker bağlamında çalıştırılan otomasyon | Normal Editor oturumunda paketleri çözdürmek ve doğru lisanslı Unity process kullanmak gerekir | Batch logunu runtime Console hatası gibi yorumlamayın; komut satırını kaydedin |

## Bilinen tutarsızlıklar ve teknik borç

### 1. Menü build listesinde değil

`Assets/Denizinyeri/Menu/OKUBENI_Menu.md`, `DenizMenu`nun build listesinde ilk sırada olmasını ister. Güncel build listesi ise `LoginScene` ile başlar ve menüyü içermez. Sonuçları:

- `ReturnToMenu` çalışmaz ve warning verir.
- Menüden level seçme akışı build’de kullanılamaz.
- Menü progress sistemi ana lineer akıştan kopuk kalır.

Karar verilmelidir: ürün `LoginScene` ile mi, `DenizMenu` ile mi başlayacak? Karara göre doküman, build listesi ve scene flow tekleştirilmelidir.

### 2. Grab movement type sapması

Ana sahnelerde 46 serialize `Instantaneous` grab kaydı vardır; ortak `WasteSetup` hedefi `VelocityTracking`dir. Özellikle duvar/kutu tünellemesi yaşanıyorsa bütün atık prefabları ortak setup/validator ile normalize edilmelidir.

### 3. Metal kutusu renk standardı

Runtime kod metali kırmızı, Muhammed’in sınıflandırma dokümanı açık gri tanımlar. Renk tek başına öğrenme hedefi olduğundan bu yalnızca görsel tercih değildir. Resmî renk/etiket sistemi seçilip tüm yüzeylerde eşit uygulanmalıdır.

### 4. İki recycling mimarisi

Typed altı kategorili sistem ile isim tarayan dört kategorili bridge birlikte bulunur. Eski sahne uyumluluğu sağlasa da yeni içerikte iki ayrı doğruluk kaynağı oluşturur. Uzun vadede ana sahneler typed sisteme migrate edilmelidir.

### 5. Level kilitleri fiilen açık

`LevelUnlockPolicy` ve testleri mevcut, fakat katalogdaki üç level’ın da `requiredStars: 0` değeri vardır. Tasarım yıldızla açılan bölümler istiyorsa gereksinimler verilmelidir.

### 6. Yayın kimliği ve lisans

`DefaultCompany`, template package id ve kök lisans eksikliği yayın engelidir. Üçüncü taraf paketlerin lisansları tek bir Credits/ThirdPartyNotices belgesinde toplanmalıdır.

### 7. Test sonucu kaydı yok

Test kaynakları vardır fakat repoda güncel `TestResults.xml` veya CI workflow görünmez. Otomatik testlerin her push/PR’da çalıştığı garanti edilemez.

### 8. Generic commit mesajları

`commit`, `efeyarim`, `asdssads` gibi mesajlar değişikliğin amacını gizler. Aşağıdaki tam geçmişte içerikleri dosya diff’lerinden açıklanmıştır; yeni commitlerde Conventional Commits kullanılmalıdır.

### 9. Unity recovery sahnesi repoda

`033427b` ile `Assets/_Recovery/0.unity` adlı yaklaşık 26 bin satırlık bir Unity kurtarma sahnesi main’e eklenmiştir. `_Recovery` çoğunlukla editörün çökme/geri kazanım çıktısıdır; ürün sahnesi olduğu doğrulanmıyorsa kaynak ağacında tutulmamalı, önce gerçek sahneyle karşılaştırılıp daha sonra ayrı ve açık bir bakım commit’iyle kaldırılmalıdır.

## Git, LFS ve ekip çalışma düzeni

### Branch önerisi

```text
main
└─ <isim>/<kısa-özellik>
   örnek: deniz/grab-validator
   örnek: gamze/garden-polish
   örnek: muhammed/waste-colliders
```

### Commit biçimi

```text
feat(scope): yeni özellik
fix(scope): hata düzeltmesi
chore(scope): ayar, import veya bakım
docs(scope): dokümantasyon
test(scope): test değişikliği
refactor(scope): davranışı değiştirmeyen kod düzeni
```

İyi örnek:

```text
fix(recycling): prevent duplicate bin scoring from child colliders
```

Commit gövdesinde “neden” ve test sonucu yazılmalıdır.

### Unity’de conflict azaltma

- `Edit > Project Settings > Editor > Asset Serialization` için Force Text kullanın.
- Version Control Mode için Visible Meta Files kullanın.
- `.meta` dosyasını asset ile birlikte taşıyın/silin.
- Aynı `.unity`, `.prefab`, TMP font atlası veya TerrainData üzerinde eşzamanlı çalışmayın.
- Sahne sahipliği ve gün içi çalışma alanını ekip içinde duyurun.
- Pull öncesi Play Mode’dan çıkın ve sahneyi kaydedin.
- Generated ProjectSettings değişikliklerini oynanış commitinden ayırın.
- Merge sonrası Console, Build Settings ve XR Project Validation kontrol edin.

### `.gitattributes` stratejisi

- Unity YAML dosyaları `unityyamlmerge` ile işaretlenmiştir.
- Model, texture, audio, video, font, archive, APK ve PDF dosyaları LFS kullanır.
- `Terrain*.asset` binary kabul edilir ve satır sonu normalizasyonuna girmez.
- `LightingData.asset` binary kabul edilir.

### Pull öncesi güvenli kontrol

```bash
git status --short
git fetch origin
git log --oneline --decorate --graph --all -20
git lfs status
```

Kullanıcıya ait beklenmeyen değişiklikler varsa `reset --hard` veya körlemesine checkout yapılmamalıdır. Önce değişikliğin hangi Unity işlemiyle üretildiği anlaşılmalıdır.

## Katkıda bulunanlar

Rakamlar `git shortlog -sne main` üzerinden, yalnızca güncel `main` dalındaki 61 commit için çıkarılmıştır. Git author adı farklı yazılmış hesaplar ayrı satırdır; kişi bazındaki toplamlar aşağıda ayrıca gruplanmıştır. E-posta paylaşımı nedeniyle isimler otomatik birleştirilmemiştir.

### Git’te kaydedildiği şekliyle

| Author kaydı | Commit |
|---|---:|
| Barış Çukurbaşı `<gamzeasilturk123@gmail.com>` | 24 |
| deniz `<denizstudiox@gmail.com>` | 12 |
| Muhammed Eryılmaz `<muherylmaz@gmail.com>` | 8 |
| Muhammed Eryılmaz GitHub noreply | 7 |
| deniz GitHub noreply | 4 |
| ekremefearkun `<ekremefearkun@gmail.com>` | 3 |
| Ekrem Efe Arkun `<ekremefearkun@gmail.com>` | 2 |
| Gamze Asiltürk `<gamzeasilturk123@gmail.com>` | 1 |

### Kişi / alias bazında gruplanmış görünüm

| Kişi | Commit | Başlıca katkı alanları |
|---|---:|---|
| Barış Çukurbaşı | 24 | Proje kurulumu, Gamze çevre/göl sistemleri, ana sahneler, recycling entegrasyonu, level progression, rastgele alan spawn ve sahne iyileştirmeleri |
| Deniz (`deniz` aliasları) | 16 | Prosedürel VR sınıfı, toon shader, recycling demo, altı kategori, random spawn, grab sağlamlaştırma, VR menü |
| Muhammed Eryılmaz | 15 | Muhammed asset/sahnesi, terrain restore, kedi navigation, throwable toplar, sınıflandırılmış atık varlıkları |
| Ekrem Efe Arkun (`ekremefearkun`) | 5 | Kantin/Efe varlıkları ve sahneleri, branch/PR entegrasyonları |
| Gamze Asiltürk | 1 | İlk proje check-in’i |

> Git verisi yalnızca commit author bilgisini gösterir; fikir, araştırma, modelleme, test, sunum ve commit dışı ekip çalışmasını eksiksiz ölçmez. Ayrıca Barış ve Gamze kayıtlarında aynı e-posta görünmesi kimliklerin aynı olduğu anlamına gelmez; README isimleri Git’teki haliyle korur.

### Katkı alanlarının dosya tabanlı özeti

#### Gamze / Barış çalışma alanı

- Çevre sağlığı ve kirlilik simülasyonu
- Göl suyu, balık, bitki ve terrain geçişleri
- Login, Class, Canteen ve Garden ana sahneleri
- Canteen recycling HUD ve spawn sistemi
- Level flow ve runtime menüler
- Ana sahnelerin restore/optimizasyonu

#### Deniz çalışma alanı

- Prosedürel sınıf üretimi
- Mesh/texture/lighting/bake araçları
- `RecycleGame/Toon` shader ve materyal dönüşümü
- Altı kategorili typed recycling sistemi
- Demo scene, spawner, catalog ve testler
- VR world-space menu, ayarlar, progress ve menu testleri

#### Muhammed çalışma alanı

- Sahne ve çevre assetleri
- Terrain restore/layer güncellemeleri
- NavMesh üzerinde dolaşan kedi davranışı
- Tutulup fırlatılabilen spor topları
- Sıfır Atık kategorilerine göre düzenlenmiş atık prefabları

#### Efe / Ekrem çalışma alanı

- Kantin modeli ve ilgili asset importları
- Efe/Kantin sahneleri
- XR/OpenXR ayarlarına değen entegrasyon commitleri
- Feature branch ve pull request birleşimleri

## Tam commit geçmişi

Aşağıdaki liste `git log main --reverse` sırasıdır. Merge commitleri dahil **61 commit’in tamamı** yer alır. Anlamsız/genel mesajların “açıklama” sütunu ilgili diff’in ana etkisini özetler.

| # | Tarih | Commit | Author | Orijinal mesaj | Açıklama |
|---:|---|---|---|---|---|
| 1 | 2026-08-17 | [`3fa7e30`](https://github.com/gamzeasilturk/RecycleGame/commit/3fa7e30) | Gamze Asiltürk | `Initial check-in` | Unity XR başlangıç projesi ve ilk kaynak ağacı |
| 2 | 2026-08-17 | [`4d78cda`](https://github.com/gamzeasilturk/RecycleGame/commit/4d78cda) | Barış Çukurbaşı | `feat(project): initialize project structure and add AI assistant dependency` | Ekip klasörleri ve proje bağımlılık başlangıcı |
| 3 | 2026-08-17 | [`fa60dec`](https://github.com/gamzeasilturk/RecycleGame/commit/fa60dec) | Barış Çukurbaşı | `refactor(assets): clean up boilerplate and organize character directories` | Boilerplate temizliği ve asset organizasyonu |
| 4 | 2026-08-17 | [`4b3a0af`](https://github.com/gamzeasilturk/RecycleGame/commit/4b3a0af) | Barış Çukurbaşı | `feat(gamze): add environmental simulation assets and controllers` | Çevre simülasyonu asset ve controller’ları |
| 5 | 2026-08-17 | [`215b64d`](https://github.com/gamzeasilturk/RecycleGame/commit/215b64d) | Barış Çukurbaşı | `feat(lake): implement lake environment assets and shader refinements` | Göl ortamı ve shader iyileştirmeleri |
| 6 | 2026-08-17 | [`2d4e30f`](https://github.com/gamzeasilturk/RecycleGame/commit/2d4e30f) | deniz | `feat(deniz): add procedural VR classroom level` | Prosedürel VR sınıfının ilk sürümü |
| 7 | 2026-08-18 | [`7994ff7`](https://github.com/gamzeasilturk/RecycleGame/commit/7994ff7) | deniz | `Merge pull request #1 from gamzeasilturk/deniz/level-design` | Deniz level-design branch’inin main’e alınması |
| 8 | 2026-08-18 | [`6ca24a1`](https://github.com/gamzeasilturk/RecycleGame/commit/6ca24a1) | deniz | `chore(deniz): strip recycling props and two posters from classroom scene` | Sınıf sahnesinden seçili prop/poster temizliği |
| 9 | 2026-08-18 | [`fb5fff5`](https://github.com/gamzeasilturk/RecycleGame/commit/fb5fff5) | Barış Çukurbaşı | `feat(gamze): add fish assets and enhance lake water shader` | Balık varlıkları ve göl suyu shader’ı |
| 10 | 2026-08-18 | [`844f5d6`](https://github.com/gamzeasilturk/RecycleGame/commit/844f5d6) | Barış Çukurbaşı | `Merge branch 'main' of https://github.com/gamzeasilturk/RecycleGame` | Uzak main ile senkronizasyon |
| 11 | 2026-08-18 | [`5ad77cb`](https://github.com/gamzeasilturk/RecycleGame/commit/5ad77cb) | Barış Çukurbaşı | `commit` | `DenizSinif.unity` sahnesine ek serialize düzenlemeler |
| 12 | 2026-08-18 | [`cee5ea2`](https://github.com/gamzeasilturk/RecycleGame/commit/cee5ea2) | deniz | `feat(deniz): flatten classroom textures and add classroom wall portraits` | Sınıf texture sadeleştirmesi ve portreler |
| 13 | 2026-08-18 | [`5f6a59a`](https://github.com/gamzeasilturk/RecycleGame/commit/5f6a59a) | deniz | `Merge branch 'main' into local main` | Yerel çalışma ile main birleşimi |
| 14 | 2026-08-19 | [`12ef99f`](https://github.com/gamzeasilturk/RecycleGame/commit/12ef99f) | deniz | `feat(deniz): add RecycleGame/Toon shader and convert classroom materials` | Toon shader ve sınıf materyal dönüşümü |
| 15 | 2026-08-19 | [`420c557`](https://github.com/gamzeasilturk/RecycleGame/commit/420c557) | Muhammed Eryılmaz | `feat(assets): add Muhammed game assets` | Muhammed oyun varlıklarının ilk importu |
| 16 | 2026-08-19 | [`1e20e3f`](https://github.com/gamzeasilturk/RecycleGame/commit/1e20e3f) | ekremefearkun | `efeyarim` | Efe/Ekrem kantin varlıkları, sahne ve bazı OpenXR ayarları |
| 17 | 2026-08-19 | [`a0787c6`](https://github.com/gamzeasilturk/RecycleGame/commit/a0787c6) | Ekrem Efe Arkun | `Merge branch 'main' into efe/kantin` | Main’in kantin branch’ine alınması |
| 18 | 2026-08-19 | [`fed9f4b`](https://github.com/gamzeasilturk/RecycleGame/commit/fed9f4b) | Ekrem Efe Arkun | `Merge pull request #2 from gamzeasilturk/efe/kantin` | Efe kantin branch’inin main’e alınması |
| 19 | 2026-08-20 | [`436792d`](https://github.com/gamzeasilturk/RecycleGame/commit/436792d) | deniz | `feat(deniz): add VR recycling mechanics demo` | İlk tam VR recycling demo, grab, kutu ve puan mekanikleri |
| 20 | 2026-08-20 | [`ef7f4ca`](https://github.com/gamzeasilturk/RecycleGame/commit/ef7f4ca) | Muhammed Eryılmaz | `Add Muhammed scene assets` | Muhammed sahne varlıkları |
| 21 | 2026-08-20 | [`88ca94a`](https://github.com/gamzeasilturk/RecycleGame/commit/88ca94a) | Muhammed Eryılmaz | `Merge pull request #3 from gamzeasilturk/codex/muhammed-teslim` | Muhammed teslim branch’inin birleşimi |
| 22 | 2026-08-20 | [`4b419ff`](https://github.com/gamzeasilturk/RecycleGame/commit/4b419ff) | deniz | `fix(deniz): harden VR recycling interactions` | Duplicate trigger, release/reject ve fizik güvenilirliği |
| 23 | 2026-08-20 | [`5dd7d42`](https://github.com/gamzeasilturk/RecycleGame/commit/5dd7d42) | ekremefearkun | `asdssads` | Ekrem klasörünün Efe olarak düzenlenmesi; Efe asset/sahne güncellemeleri |
| 24 | 2026-08-20 | [`43db2fb`](https://github.com/gamzeasilturk/RecycleGame/commit/43db2fb) | ekremefearkun | `Merge branch 'main' of https://github.com/gamzeasilturk/RecycleGame` | Uzak main senkronizasyonu |
| 25 | 2026-08-20 | [`09c3590`](https://github.com/gamzeasilturk/RecycleGame/commit/09c3590) | Barış Çukurbaşı | `feat(lake): implement environmental pollution growth and add lake assets` | Kirlilik ilerlemesi ve göl varlıkları |
| 26 | 2026-08-20 | [`f532f52`](https://github.com/gamzeasilturk/RecycleGame/commit/f532f52) | Barış Çukurbaşı | `Merge origin/main and resolve terrain conflicts` | Main birleşimi ve terrain conflict çözümü |
| 27 | 2026-08-20 | [`cd8a88c`](https://github.com/gamzeasilturk/RecycleGame/commit/cd8a88c) | Muhammed Eryılmaz | `Restore Muhammed terrain safely` | Muhammed terrain verisinin güvenli geri yüklenmesi |
| 28 | 2026-08-20 | [`5b8c4ff`](https://github.com/gamzeasilturk/RecycleGame/commit/5b8c4ff) | Muhammed Eryılmaz | `Update Muhammed terrain layer` | Terrain layer güncellemesi |
| 29 | 2026-08-20 | [`f12934b`](https://github.com/gamzeasilturk/RecycleGame/commit/f12934b) | Muhammed Eryılmaz | `Merge pull request #4 from gamzeasilturk/codex/game-mechanics-plan` | Game mechanics plan branch birleşimi |
| 30 | 2026-08-20 | [`36ed27b`](https://github.com/gamzeasilturk/RecycleGame/commit/36ed27b) | Muhammed Eryılmaz | `Merge branch 'main' into codex/muhammed-teslim` | Main’in Muhammed teslim branch’ine alınması |
| 31 | 2026-08-20 | [`977e864`](https://github.com/gamzeasilturk/RecycleGame/commit/977e864) | Muhammed Eryılmaz | `Merge pull request #5 from gamzeasilturk/codex/muhammed-teslim` | Güncel Muhammed tesliminin main’e alınması |
| 32 | 2026-08-21 | [`61605a9`](https://github.com/gamzeasilturk/RecycleGame/commit/61605a9) | deniz | `fix(deniz): restrict locomotion to teleport` | VR konforu için hareketi teleport ile sınırlandırma |
| 33 | 2026-08-21 | [`0a068d6`](https://github.com/gamzeasilturk/RecycleGame/commit/0a068d6) | deniz | `Merge pull request #6 from gamzeasilturk/codex/game-mechanics-plan` | Teleport/game mechanics değişikliklerinin birleşimi |
| 34 | 2026-08-21 | [`98cbfad`](https://github.com/gamzeasilturk/RecycleGame/commit/98cbfad) | Barış Çukurbaşı | `commit` | XR Device Simulator örneği, environment prefab/controller’ları ve ana sahne düzenlemesi |
| 35 | 2026-08-21 | [`6c44f12`](https://github.com/gamzeasilturk/RecycleGame/commit/6c44f12) | Muhammed Eryılmaz | `feat(muhammed): add roaming cat and navigation` | NavMesh tabanlı dolaşan kedi |
| 36 | 2026-08-21 | [`14eaec0`](https://github.com/gamzeasilturk/RecycleGame/commit/14eaec0) | Muhammed Eryılmaz | `Merge pull request #7 from gamzeasilturk/codex/muhammed-teslim` | Kedi/navigation tesliminin birleşimi |
| 37 | 2026-08-21 | [`626b9b6`](https://github.com/gamzeasilturk/RecycleGame/commit/626b9b6) | Muhammed Eryılmaz | `chore(muhammed): refine scene layout and cat material` | Sahne yerleşimi ve kedi materyali iyileştirmesi |
| 38 | 2026-08-21 | [`61319e3`](https://github.com/gamzeasilturk/RecycleGame/commit/61319e3) | Barış Çukurbaşı | `commit` | AllSkyFree gökyüzü asset paketinin importu |
| 39 | 2026-08-24 | [`6f4958e`](https://github.com/gamzeasilturk/RecycleGame/commit/6f4958e) | Muhammed Eryılmaz | `feat(muhammed): enable throwable sports balls` | Spor toplarına grab/fırlatma fiziği |
| 40 | 2026-08-24 | [`f6bf5df`](https://github.com/gamzeasilturk/RecycleGame/commit/f6bf5df) | Barış Çukurbaşı | `feat: add canteen class and garden scenes` | Ana Class/Canteen/Garden sahneleri |
| 41 | 2026-08-24 | [`d0acb78`](https://github.com/gamzeasilturk/RecycleGame/commit/d0acb78) | Muhammed Eryılmaz | `Merge pull request #8 from gamzeasilturk/codex/muhammed-teslim` | Throwable sports balls tesliminin birleşimi |
| 42 | 2026-08-24 | [`5b0f232`](https://github.com/gamzeasilturk/RecycleGame/commit/5b0f232) | deniz | `feat(deniz): six waste categories, waste catalog and random spawning` | Altı kategori, katalog, filtreli random spawn ve testler |
| 43 | 2026-08-24 | [`0ae9c5e`](https://github.com/gamzeasilturk/RecycleGame/commit/0ae9c5e) | Barış Çukurbaşı | `feat: complete canteen recycling gameplay` | Kantin recycling akışının tamamlanması |
| 44 | 2026-08-24 | [`a62f95f`](https://github.com/gamzeasilturk/RecycleGame/commit/a62f95f) | Barış Çukurbaşı | `Merge branch 'main' of https://github.com/gamzeasilturk/RecycleGame` | Uzak main senkronizasyonu |
| 45 | 2026-08-24 | [`e8d0919`](https://github.com/gamzeasilturk/RecycleGame/commit/e8d0919) | deniz | `chore(deniz): take main's demo font atlas to clear merge conflict` | TMP Türkçe font atlası conflict çözümü |
| 46 | 2026-08-24 | [`aa88f4c`](https://github.com/gamzeasilturk/RecycleGame/commit/aa88f4c) | deniz | `Merge pull request #9 from gamzeasilturk/deniz/atik-kategorileri-ve-spawn` | Altı kategori/spawn branch’inin main’e alınması |
| 47 | 2026-08-25 | [`07aae8b`](https://github.com/gamzeasilturk/RecycleGame/commit/07aae8b) | deniz | `feat(deniz): VR ana menü sahnesi` | VR world-space menü, ayarlar, progress ve testler |
| 48 | 2026-08-25 | [`283dc45`](https://github.com/gamzeasilturk/RecycleGame/commit/283dc45) | deniz | `chore(deniz): menüyü build listesinin başına al` | Menü sahnesini başlangıç build scene yapma |
| 49 | 2026-08-25 | [`e017057`](https://github.com/gamzeasilturk/RecycleGame/commit/e017057) | Barış Çukurbaşı | `feat: restore and optimize recycling scenes` | Recycling sahnelerini geri yükleme ve optimize etme |
| 50 | 2026-08-25 | [`368fa33`](https://github.com/gamzeasilturk/RecycleGame/commit/368fa33) | Barış Çukurbaşı | `Merge branch 'main' of https://github.com/gamzeasilturk/RecycleGame` | Uzak main senkronizasyonu |
| 51 | 2026-08-25 | [`051c850`](https://github.com/gamzeasilturk/RecycleGame/commit/051c850) | Barış Çukurbaşı | `chore: sync generated project settings` | Unity tarafından üretilen proje ayarlarının senkronu |
| 52 | 2026-08-25 | [`c19fc4d`](https://github.com/gamzeasilturk/RecycleGame/commit/c19fc4d) | deniz | `Merge pull request #10 from gamzeasilturk/deniz/menu-sahnesi` | Menü branch’inin main’e alınması |
| 53 | 2026-08-25 | [`c3b73bf`](https://github.com/gamzeasilturk/RecycleGame/commit/c3b73bf) | Muhammed Eryılmaz | `feat(muhammed): add classified waste assets` | Atık modellerinin kategori bazlı düzenlenmesi |
| 54 | 2026-08-25 | [`3bcb9c2`](https://github.com/gamzeasilturk/RecycleGame/commit/3bcb9c2) | Muhammed Eryılmaz | `Merge pull request #11 from gamzeasilturk/codex/muhammed-teslim` | Sınıflandırılmış atık tesliminin birleşimi |
| 55 | 2026-08-25 | [`27e1931`](https://github.com/gamzeasilturk/RecycleGame/commit/27e1931) | Barış Çukurbaşı | `feat: configure recycling level progression` | Level progression bağlantıları |
| 56 | 2026-08-25 | [`836bca7`](https://github.com/gamzeasilturk/RecycleGame/commit/836bca7) | Barış Çukurbaşı | `Merge branch 'main' of https://github.com/gamzeasilturk/RecycleGame` | Uzak main senkronizasyonu |
| 57 | 2026-08-25 | [`0ebd508`](https://github.com/gamzeasilturk/RecycleGame/commit/0ebd508) | Barış Çukurbaşı | `fix: keep Class tutorial at eight wastes` | Sınıf öğretici hedefini sekiz atıkta sabitleme |
| 58 | 2026-08-25 | [`d44b81c`](https://github.com/gamzeasilturk/RecycleGame/commit/d44b81c) | Barış Çukurbaşı | `feat: complete level progression and runtime menus` | Bölüm zinciri ve oyun içi menülerin tamamlanması |
| 59 | 2026-08-26 | [`b2bd08d`](https://github.com/gamzeasilturk/RecycleGame/commit/b2bd08d) | Barış Çukurbaşı | `commit` | Trash spawner raycast yerleşimi, sınır kontrolü, sahne/font/OpenXR güncellemeleri |
| 60 | 2026-08-27 | [`9b0897e`](https://github.com/gamzeasilturk/RecycleGame/commit/9b0897e) | Barış Çukurbaşı | `commit` | BoxCollider içinde minimum ayrımlı rastgele atık spawn’ı, organik kutu prefabı ve sahne bakımı |
| 61 | 2026-08-27 | [`033427b`](https://github.com/gamzeasilturk/RecycleGame/commit/033427b) | Barış Çukurbaşı | `commit` | Sahne, materyal, XR lab logo ve OpenXR ayar güncellemeleri; Unity recovery sahnesi eklenmesi |

### Main dışında görülen ilgili branchler

İnceleme sırasında uzak referanslarda `codex/muhammed`, `codex/muhammed-teslim`, `codex/game-mechanics-plan`, `deniz/atik-kategorileri-ve-spawn`, `deniz/level-design`, `deniz/menu-sahnesi` ve `efe/kantin` branchleri görüldü. Tam teslim tarihi için doğruluk kaynağı yukarıdaki `main` geçmişidir; stash pseudo-commitleri katkı sayısına dahil edilmemiştir.

## Araştırma ve teknik dayanaklar

Bu bölüm projenin tasarım kararlarını dış kaynakla ilişkilendirir. Kaynaklar mümkün olduğunca resmi ve birincil dokümanlardır.

### XR Grab movement type seçimi

Unity’nin `XR Grab Interactable` dokümanı üç hareket türünün aynı hedefe farklı fizik yollarıyla ulaştığını açıklar:

- Velocity Tracking, Rigidbody hızlarını kullanır ve fiziksel collider engelleriyle en tutarlı seçenektir; takipte gecikme olabilir.
- Kinematic, kinematic Rigidbody’yi fizik adımlarında hedefe götürür.
- Instantaneous, Transform’u her frame doğrudan günceller; en sıkı görsel takip karşılığında collider içinden geçebilir.

Kaynaklar:

- [Unity XR Grab Interactable manual](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.0/manual/xr-grab-interactable.html)
- [Unity MovementType API](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.0/api/UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable.MovementType.html)
- [Unity XR Interaction Toolkit manual](https://docs.unity3d.com/Manual/com.unity.xr.interaction.toolkit.html)

**Projeye çıkarım:** Atıkların kutu ve duvarlarla fiziksel etkileşimi öğrenme döngüsünün parçası olduğu için `WasteSetup`ın Velocity Tracking seçimi mantıklıdır. Ancak bu, mutlak olarak her obje için en iyi seçim değildir; UI prop veya çarpışma önemsiz objede Instantaneous tercih edilebilir.

### OpenXR ve proje doğrulama

OpenXR, uygulamayı tek bir üreticinin özel API’sine kilitlemeden desteklenen XR runtime’larına bağlar. Unity’nin XR Plug-in Management Project Validation sistemi, etkin paketlerin platforma özgü sahne ve ayar kurallarını build sırasında veya validation ekranı açıkken değerlendirir.

Kaynaklar:

- [Unity OpenXR Plugin documentation](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.17/manual/index.html)
- [Unity XR Plug-in Management / Project Validation](https://docs.unity3d.com/Manual/xr-plugin-management.html)

**Projeye çıkarım:** `Assets/XR/Settings/OpenXRPackageSettings.asset` elle merge edildiğinde yalnızca diff’e güvenilmemeli; Android hedefinde Project Validation yeniden çalıştırılmalıdır.

### Bağımsız XR performansı

Unity’nin untethered XR rehberi mobil GPU’da render pass, shader, ışık ve overdraw maliyetlerine dikkat çeker; URP tarafında single-pass/multiview ve uygun grafik API seçimi performansı doğrudan etkileyebilir.

Kaynaklar:

- [Unity: Optimize for untethered XR devices in URP](https://docs.unity3d.com/Manual/xr-untethered-device-optimization.html)
- [Unity: Single-pass instanced rendering](https://docs.unity3d.com/Manual/SinglePassInstancing.html)

**Projeye çıkarım:** Toon shader, baked lighting ve light probe kullanımı Quest hedefiyle uyumludur; fakat gerçek kazanım yalnızca cihaz profiler ölçümüyle doğrulanabilir.

### Atık sınıflandırması ve renkler

Sıfır Atık kaynakları kâğıt, cam, plastik, metal, organik/biyobozunur ve diğer atıkların ayrı veya uygun birleşik ekipmanlarla toplanmasını; ekipmanlarda renk ve etiket standardının uygulanmasını vurgular.

Kaynaklar:

- [T.C. Sıfır Atık — Hane ve Siteler uygulama rehberi](https://sifiratik.gov.tr/content/files/uploads/24/HANEVESITELER.pdf)
- [T.C. Sıfır Atık — OSB uygulama rehberi](https://sifiratik.gov.tr/content/files/uploads/24/OSB.pdf)
- [T.C. Sıfır Atık kurumsal kimlik yönlendirmesi](https://sifiratik.gov.tr/kutuphane/kurumsal-kimlik)

**Projeye çıkarım:** Eğitim oyunu için yalnızca kutu rengine güvenmek yerine renk + açık Türkçe etiket + atık örneği birlikte kullanılmalıdır. Projedeki metal rengi tutarsızlığı resmî seçilen şemaya göre kapatılmalıdır.

### Unity proje sürüm kontrolü

Projenin `.gitattributes` dosyası yaygın Unity Git stratejisini izler: text-serialized Unity varlıklarında UnityYAMLMerge, büyük binary dosyalarda Git LFS. TerrainData gibi gerçek binary varlıklarda satır merge yapılmaması, yaşanmış terrain conflictleriyle de doğrulanmıştır.

Kaynaklar:

- [Unity Smart Merge documentation](https://docs.unity3d.com/Manual/SmartMerge.html)
- [Git LFS resmi sitesi](https://git-lfs.com/)
- [GitHub Unity `.gitignore` şablonu](https://github.com/github/gitignore/blob/main/Unity.gitignore)
- [gitattributes Unity şablonu](https://github.com/gitattributes/gitattributes/blob/master/Unity.gitattributes)

## Lisans ve üçüncü taraf varlıklar

**Poly Haven dokuları:** `Assets/_Game/Environment/Textures/PolyHaven` altındaki 12 doku seti (asphalt_02, bark_brown_02, gravel_floor, hexagonal_concrete_paving, leafy_grass, plaster_grey_04, plastered_wall, rock_face_03, seaworn_stone_tiles, snow_02, white_stucco_02, wood_planks) [polyhaven.com](https://polyhaven.com) üzerinden **CC0** lisansıyla alınmıştır; ticari kullanım serbesttir, atıf zorunlu değildir. 1K JPG olarak indirilmiş, roughness haritaları 512 px mask'e paketlenmiştir.

Repo kökünde bu inceleme tarihinde bir `LICENSE`, `COPYING` veya toplu `ThirdPartyNotices` dosyası bulunmamaktadır. Bu nedenle projenin açık kaynak olduğu veya her içeriğin yeniden dağıtılabildiği varsayılmamalıdır.

Yayın veya public repository öncesi:

1. Proje kodu için lisans seçin.
2. Asset Store paketlerinin yeniden dağıtım koşullarını kontrol edin.
3. Meshy/AI ile üretilmiş modellerin kullanım koşullarını kaydedin.
4. Font, müzik, ses, texture, portre ve gökyüzü paketlerini kaynak/lisans tablosuna ekleyin.
5. Gerekli atıfları menüdeki “Emeği Geçenler” sayfasına ve `ThirdPartyNotices.md` dosyasına ekleyin.
6. Lisansı belirsiz dosyayı build’e veya public repoya koymayın.

---

## Hızlı bakım özeti

Projeyi devralan bir geliştiricinin ilk yapması gerekenler:

1. Unity `6000.3.11f1` ve Git LFS ile temiz clone açmak.
2. Android OpenXR Project Validation çalıştırmak.
3. Ürün başlangıcının `LoginScene` mi `DenizMenu` mu olduğuna karar verip build listesini düzeltmek.
4. Ana sahnelerdeki 46 Instantaneous grab kaydını ortak fizik kararıyla normalize etmek.
5. Metal kutusu renk standardını doğrulamak.
6. EditMode testlerini çalıştırıp sonucu CI’a bağlamak.
7. Quest üzerinde frame time, collision ve fırlatma testi yapmak.
8. Yayın kimliği, keystore ve lisans envanterini tamamlamak.

Bu sekiz madde kapatılmadan proje “geliştirme demosu”ndan “tekrar üretilebilir teslim/build” seviyesine geçmiş sayılmamalıdır.
