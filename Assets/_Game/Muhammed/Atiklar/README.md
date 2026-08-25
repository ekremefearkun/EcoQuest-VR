# Muhammed - Sınıflandırılmış Atık Assetleri

Bu klasör, `PolygonAssets` arşivlerinden oyun için seçilen düşük poligonlu atık modellerini içerir. Modeller Türkiye'deki Sıfır Atık uygulamasının malzeme ayrımına göre sınıflandırılmıştır.

## Resmî renk eşlemesi

| Klasör | Atık türü | Biriktirme rengi |
|---|---|---|
| `01_Plastik` | Plastik | Sarı |
| `02_Kagit` | Kâğıt ve karton | Mavi |
| `03_Cam` | Cam ambalaj | Yeşil |
| `04_Metal` | Metal | Açık gri |
| `05_Organik` | Organik | Kahverengi |
| `06_Evsel` | Evsel nitelikli diğer atık | Koyu gri |

Metal için kırmızı değil **açık gri**, evsel nitelikli diğer atık için **koyu gri** kullanılmalıdır.

## Seçilen modeller

### 01_Plastik

- `Items_WaterBottle_01.fbx` — plastik su şişesi
- `Items_WaterBottle_02.fbx` — plastik su şişesi çeşidi
- `Items_PlasticCoffeeCup_01.fbx` — plastik bardak
- `Items_PlasticCoffeeCup_02.fbx` — plastik bardak çeşidi

Bu modeller oyunda boş ambalaj olarak kullanılmalıdır.

### 02_Kagit

- `Items_NewsPaper_01.fbx` — gazete
- `Items_RolledPaper_01.fbx` — rulo kâğıt
- `SM_CardboardBox_01.fbx` — karton koli
- `SM_CardboardBox_02.fbx` — karton koli çeşidi

Kâğıt modelleri temiz ve kuru atığı temsil eder. Süt/meyve suyu kutuları kâğıt değil kompozit ambalaj olduğu için seçilmemiştir.

### 03_Cam

- `SM_Prop_Alcohol_Bottle_Empty_01.fbx` — boş cam içecek şişesi
- `SM_Prop_Bottle_03.fbx` — cam şişe
- `AI_Item_Jar.fbx` — cam kavanoz

Yalnızca cam ambalajlar seçilmiştir. Porselen, seramik, ayna ve pencere camı bu gruba dahil değildir.

### 04_Metal

- `Items_SodaCan_01.fbx` — metal içecek kutusu
- `Items_SodaCan_02.fbx` — metal içecek kutusu çeşidi
- `Items_SodaCan_03.fbx` — metal içecek kutusu çeşidi

Bu modeller oyunda boş ambalaj olarak kullanılmalıdır.

### 05_Organik

- `Items_AppleHalf_01.fbx` — elma artığı
- `Items_Banana_01.fbx` — muz/gıda artığı
- `Items_KiwiFruit_01.fbx` — kivi/gıda artığı

Modeller yenilebilir ürün değil, bozulmuş veya tüketim sonrası gıda atığı olarak kullanılmalıdır.

### 06_Evsel

- `SM_RubbishBag_01.fbx` — geri kazanılamayan karışık evsel atık torbası
- `SM_RubbishPile_02.fbx` — geri kazanılamayan karışık evsel atık yığını
- `SM_Prop_Cigarette_01.fbx` — sigara izmaritini temsil eden evsel nitelikli diğer atık

Bu grup geri dönüştürülebilir ambalaj, organik, pil, elektronik, ilaç, tıbbi veya tehlikeli atık içermemelidir.

## Unity kullanımı

- Ham modeller her sınıfın `Models` klasöründedir.
- Hazırlanmış malzemeli sürümler Unity içindeki `Muhammed > Atık Assetlerini Hazırla ve Doğrula` menüsü çalıştırılınca `Prefabs` klasörlerine üretilir.
- Ortak atlas dokuları `_Shared/Textures`, üretilen URP malzemeleri `_Shared/Materials` altındadır.
- Kaynak arşiv ve sınıflandırma bilgileri `SINIFLANDIRMA.csv` dosyasındadır.

## Bilerek dışarıda bırakılanlar

Kompozit süt/meyve suyu kutuları, elektronik eşya, pil, ilaç, tekstil, ahşap, yağ, kimyasal ambalaj, tıbbi atık, porselen/seramik ve çok malzemeli belirsiz nesneler altı sınıftan birine zorlanmamıştır.

