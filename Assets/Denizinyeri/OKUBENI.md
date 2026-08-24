# Denizinyeri — Sınıf Leveli

VR geri dönüşüm oyunu için orta okul / lise sınıfı ortamı. Bu klasörün dışına
hiçbir dosya yazılmaz; sahne, mesh, malzeme, doku ve prefabların tamamı burada.

**Sahne:** `Scenes/DenizSinif.unity`

## Nasıl üretiliyor

Sınıf elle dizilmiş değil, kodla üretiliyor. Tüm geometri `Scripts/Editor` altındaki
üç araçtan çıkıyor:

| Dosya | İşi |
|---|---|
| `MeshKit.cs` | Prosedürel mesh üretimi (pahlı kutu, silindir, küre, panel). Hepsi flat-shaded. |
| `TextureKit.cs` | Zemin karosu, ahşap, duvar boyası, kara tahta, kutu etiketleri, posterler için tileable doku üretimi. Dokularda rastgele gürültü **yok** — eklendiğinde yüzeyler yakından kumlu görünüyordu. |
| `ClassroomBuilder.cs` | Malzeme + prefab + sahne kurulumu ve ışık bake'i. |
| `MeshyImporter.cs` | Meshy ile üretilen FBX modelleri VR için optimize edip prefaba çevirir. |
| `ClassroomPreview.cs` | Sahneden sabit açılardan PNG önizleme ve hiyerarşi dökümü alır (hata ayıklama). |

### Araçlar nasıl çalıştırılır

**Tools menüsü girişleri bilerek kaldırıldı.** `BuildAll()` sahneyi sıfırdan
kurduğu için sahnede elle yapılan düzenlemeleri (silinen objeler, eklenen
görseller) geri alır. Yanlışlıkla tıklanmasın diye araçlar yalnızca komut
satırından çalışır:

```bash
"C:/Program Files/Unity/Hub/Editor/6000.3.11f1/Editor/Unity.exe" -batchmode -projectPath . -executeMethod Denizinyeri.Tools.ClassroomBuilder.RefreshTexturesBatch
```

| Metot | İşi | Sahneye dokunur mu? |
|---|---|---|
| `ClassroomBuilder.RefreshTexturesBatch` | Sadece doku PNG'lerini yeniden üretir | Hayır |
| `ClassroomBuilder.BakeBatch` | Işığı bake eder | Sadece ışık verisi |
| `ClassroomPreview.CaptureBatch -outDir <klasör>` | 5 açıdan PNG render + hiyerarşi dökümü | Hayır |
| `MeshyImporter.PrepareBatch` | Models/ içindeki FBX'leri prefaba çevirir | Hayır |
| `ClassroomBuilder.BuildBatch` | **Sahneyi sıfırdan kurar** | **Evet — her şeyi ezer** |

Unity açıkken batch mod çalışmaz (aynı projeyi iki instance açamaz), önce
Unity'yi kapat.

Sahne düzenini kalıcı değiştirmek istersen `ClassroomBuilder.BuildScene()`
içindeki koordinatları değiştir ve `BuildBatch` çalıştır — ama o noktadan
sonra sahnede elle yaptığın her şey gider.

## Oda ölçüleri

- İç ölçü **9.0 × 7.2 m**, tavan **3.2 m**, duvar kalınlığı 15 cm
- Kara tahta ve kapı ön duvarda (+Z), pencereler sağ duvarda (+X), geri dönüşüm köşesi arka duvarda (−Z)
- Öğrenci düzeni: 4 kolon × 3 sıra = 12 sıra + 12 sandalye, koridorlar ~1.1 m (VR'da rahat yürünür)

## Geri dönüşüm köşesi

Altı kategori var, prefabları `Prefabs/P_Kutu_*`:

| Kutu | Renk | Prefab | Örnek atık prefabları |
|---|---|---|---|
| Organik | Kahverengi | `P_Kutu_Organik` | `P_Cop_ElmaCopu`, `P_Cop_MuzKabugu` |
| Plastik | Sarı | `P_Kutu_Plastik` | `P_Meshy_PetSise` |
| Cam | Yeşil | `P_Kutu_Cam` | `P_Cop_Sise` |
| Metal | Kırmızı | `P_Kutu_Metal` | `P_Cop_TenekeKutu` |
| Kâğıt | Mavi | `P_Kutu_Kagit` | `P_Cop_Kagit`, `P_Cop_Karton` |
| Evsel | Gri | `P_Kutu_Evsel` | `P_Cop_Pecete`, `P_Cop_KirikSeramik` |

Sınıf sahnesinde (`DenizSinif`) arka duvarda yalnızca ilk dört kutu duruyor;
organik ve evsel kutuları sonradan eklendiği için sahneye girmedi. Altısını da
kullanan hazır ortam `Demo/RecyclingDemo.unity`.

Organik/evsel kutuları ve atıkları prosedürel üretilir —
`Scripts/Editor/RecyclingAssetBuilder.cs`, menüden
`Tools > Denizinyeri > Atık > Eksik Kutu ve Atıkları Üret`. Bu araç
`ClassroomBuilder.BuildBatch`'ten farklı olarak sahneye dokunmaz ve var olan
malzemeyi silip yeniden yaratmaz, yani GUID'ler korunur.

Sahneye dağılmış atıklar (`04_GeriDonusum/Atiklar`) Rigidbody + `XRGrabInteractable`
taşır, yani VR'da tutulabilir. Kutuya atma, puanlama ve tur yönetimi
`Scripts/Runtime/Recycling/` altında: `WasteItem` (kategori taşır),
`RecycleBin` (ağızdaki trigger), `RecyclingGameManager` (hakem),
`RecyclingScorePolicy` (saf puan hesabı, testli).

Herhangi bir modele çöp özelliği vermek için
`Tools > Denizinyeri > Atık > Etiketleme Penceresi` — collider, Rigidbody,
`XRGrabInteractable` ve `WasteItem` tek tıkta kurulur. Ayrıntı:
`Demo/README_Demo.md`.

## Işık

- **Bake edilmiş:** tavan lambaları (Baked), güneş Mixed/Shadowmask
- 75 ışık probu → tutulan/atılan nesneler de doğru ışık alır
- Oda merkezinde box-projeksiyonlu **yansıma probu** (bu olmadan parlak yüzeyler
  gökyüzünü yansıtıp maviye çalıyor)
- Statik geometri `BatchingStatic + ContributeGI` işaretli

## Meshy modelleri

`Models/` içindeki 4 FBX Meshy ile üretildi, `MeshyImporter` ile içe alındı:
saksı, dünya küresi, sırt çantası, ezik pet şişe. Her biri ~3–4.5k vertex,
dokular 512–1024 px'e indirildi, materyal importu kapatıldı ve URP Lit malzeme
atandı. Ölçek FBX'in kendi birimini koruyacak şekilde çarpılarak ayarlanır
(üzerine yazılırsa model 100× yanlış boyuta gider).

## Bilinen notlar

- Prosedürel mesh'lerde üçgen sarımı ile vertex normali **aynı yöne** bakmalı.
  Ters olursa render doğru görünür ama lightmapper duvarın dış yüzünü bakeler ve
  yüzeyler simsiyah çıkar. `MeshKit.Builder.AddQuad` bu yüzden index sırasını
  normalle aynı yönde tutuyor.
- Lightmap için her mesh'e `Unwrapping.GenerateSecondaryUVSet` ile UV2 üretiliyor.
- Kara tahtadaki tebeşir çizimi 180° dönen duvar elemanı olduğu için yatayda
  aynalı görünür; içerik simetrik olduğundan sorun değil.
- Malzemeler (.mat) yeniden üretilirken silinip yaratılır, yani GUID değişir ve
  sahnedeki referanslar kopar. Bu yüzden doku güncellemesi ayrı tutuldu:
  `RefreshTextures` yalnızca PNG içeriğini aynı yola yeniden yazar, GUID korunur.
