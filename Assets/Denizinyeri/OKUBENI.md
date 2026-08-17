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
| `TextureKit.cs` | Zemin karosu, ahşap, duvar boyası, kara tahta, kutu etiketleri, posterler için tileable doku üretimi. |
| `ClassroomBuilder.cs` | Malzeme + prefab + sahne kurulumu ve ışık bake'i. |
| `MeshyImporter.cs` | Meshy ile üretilen FBX modelleri VR için optimize edip prefaba çevirir. |
| `ClassroomPreview.cs` | Sahneden sabit açılardan PNG önizleme ve hiyerarşi dökümü alır (hata ayıklama). |

### Menü komutları (Unity içinde)

```
Tools > Denizinyeri > Sinifi Olustur              -> sahneyi sıfırdan üretir
Tools > Denizinyeri > Isigi Bake Et               -> lightmap + ışık probu + yansıma probu bake
Tools > Denizinyeri > Meshy Modellerini Hazirla   -> Models/ içindeki FBX'leri prefaba çevirir
Tools > Denizinyeri > Onizleme Al                 -> 5 açıdan PNG render
```

Sıra önemli: **Sinifi Olustur → Meshy (gerekiyorsa) → Isigi Bake Et.**
`Sinifi Olustur` sahneyi baştan kurduğu için lightmap'i siler; ondan sonra tekrar bake gerekir.

Sahne düzenini değiştirmek istersen `ClassroomBuilder.BuildScene()` içindeki
koordinatları değiştirip yeniden üret; elle yaptığın düzenlemeler yeniden
üretimde kaybolur.

## Oda ölçüleri

- İç ölçü **9.0 × 7.2 m**, tavan **3.2 m**, duvar kalınlığı 15 cm
- Kara tahta ve kapı ön duvarda (+Z), pencereler sağ duvarda (+X), geri dönüşüm köşesi arka duvarda (−Z)
- Öğrenci düzeni: 4 kolon × 3 sıra = 12 sıra + 12 sandalye, koridorlar ~1.1 m (VR'da rahat yürünür)

## Geri dönüşüm köşesi

Arka duvarda renk kodlu 4 kutu — prefabları `Prefabs/P_Kutu_*`:

| Kutu | Renk | Prefab |
|---|---|---|
| Kâğıt | Mavi | `P_Kutu_Kagit` |
| Plastik | Sarı | `P_Kutu_Plastik` |
| Cam | Yeşil | `P_Kutu_Cam` |
| Metal | Kırmızı | `P_Kutu_Metal` |

Sahneye dağılmış atıklar (`04_GeriDonusum/Atiklar`) Rigidbody + `XRGrabInteractable`
taşır, yani VR'da tutulabilir: kâğıt topu, pet şişe, teneke kutu, karton.
Kutuya atma mantığı **bu levelin kapsamında değil** — kutulara trigger/skor
scripti eklemek isteyen ekip arkadaşı prefabları doğrudan kullanabilir.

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
