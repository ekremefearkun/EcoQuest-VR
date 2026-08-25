# Denizinyeri VR Geri Dönüşüm Demo

Bu demo mevcut ekip assetlerini değiştirmeden, `Denizinyeri` altında bağımsız ve
tekrar üretilebilir bir VR oyun dilimi sağlar.

## İçerik

- Altı kategori: organik, plastik, cam, metal, kâğıt ve evsel
- Atıklar sabit yerleştirilmez: haritadaki spawn noktalarında, atık listesinden
  rastgele doğar (12 nokta)
- XR yakın/uzak tutma ve fiziksel fırlatma
- Uzaktan tutuşta joystick ile mesafe ayarı; kol hızından gelen ekstra itme/çekme kapalı
- Trigger tabanlı doğru/yanlış sınıflandırma
- Doğru ve yanlış cevaplarda ayrı sesli geri bildirim
- Puan, seri, hata, süre ve tur sonu yıldız değerlendirmesi
- Yanlış kutuda atığı hafifçe dışarı iten fiziksel geri bildirim
- Aynı atığın eşzamanlı tetiklenmesini engelleyen işlem kilidi
- Sahne dışına düşen atıklar için kurtarma alanı
- Türkçe karakter destekli dinamik dünya fontu
- Teleport etkileşim katmanına bağlı zemin ve hazır VR rig
- Konumsal hareket: **sürekli yürüme (sol analog) + teleport birlikte açık**.
  Zıplama, tırmanma ve elle çekerek kayma kapalı — düz sınıf zemininde işe
  yaramıyor ve yanlışlıkla tetikleniyordu.

## Bölüm kurma — kutular ve çöp spawn'ı

**Kural:** sahneye hangi kutuları koyarsan yalnızca o kategorilerden çöp doğar.
Yani ilk bölüme üç kutu koyarsan üç çeşit, sonrakine altı kutu koyarsan altı
çeşit gelir. `WasteSpawner` üzerindeki *Only Categories With Bins* bunu sağlar;
kapatırsan listedeki bütün kategoriler doğar. `WasteSpawnerTests` bu kuralı
korur.

### Kutu koyma

`GameObject > Denizinyeri > Kutu Ekle > <kategori>` — sahne penceresinin baktığı
noktaya çalışır durumda bir kutu bırakır:

```
Kutu_Plastic          BoxCollider (trigger) + RecycleBin
  ├── Gorsel          model — istediğin zaman değiştir
  ├── Fizik           iç duvarlar (atık dışarı sekmesin)
  └── KabulNoktasi    kabul edilen atığın kaybolduğu yer
```

**Modeli değiştirmek:** `Gorsel` çocuğunu sil, kendi modelini oraya sürükle,
adını `Gorsel` yap, sonra Inspector'daki **"Modeli yeniden ölçülendir"**
düğmesine bas. Ağız trigger'ı, iç duvarlar ve kabul noktası yeni modelin
ölçülerine göre yeniden kurulur; modelin kendi collider'ları kapatılır (kapak
mesh'i atığı dışarı sektiriyor). Toplu iş için
`Tools > Denizinyeri > Kutu > Sahnedeki Tüm Kutuları Ölçülendir`.

### Çöp spawn noktası koyma

`GameObject > Denizinyeri > Çöp Spawn Noktası` — sahnede küçük bir küre olarak
görünür. Inspector'ında:

| Alan | İşi |
|---|---|
| Allow Any Category | Kapatırsan yalnızca aşağıda işaretlediğin türler burada doğar |
| Allowed Categories | Örneğin sadece kâğıt: masanın üstüne kâğıt, lavabo yanına organik |
| Scatter Radius | Nokta etrafında rastgele kayma, hep aynı yerde durmasın |
| Random Yaw | Rastgele yöne bakarak doğsun |
| Active | Kapalıysa bu turda burada çöp doğmaz |

`Tools > Denizinyeri > Spawn > Seçili Noktayı 5 Kopyala` bir noktayı ayarlayıp
haritaya hızlıca dağıtmak için.

### Çöp listesi

Doğabilecek atıklar bir varlık dosyasında: `Demo/WasteCatalog.asset`
(yenisi: sağ tık > Create > Denizinyeri > Atık Listesi). Her satır bir model +
kategori:

| Alan | İşi |
|---|---|
| Prefab | Sahneye kopyalanacak model. Üzerinde `WasteItem` olması **gerekmez** |
| Category | Hangi kutuya gitmeli — pet şişeyi `Plastic` seçmen yeterli |
| Display Name | Yanlış kutuya atınca ekranda çıkan ad. Boşsa model adından türetilir |
| Mass | Kilogram. Cam ağır, kâğıt hafif hissettirir |
| Weight | Çıkma şansı. 0 = hiç çıkmaz, 2 = diğerlerinin iki katı |

Inspector'ında modelleri sürükleyip bırakabileceğin bir alan ve
`Assets/Denizinyeri/Prefabs` klasörünü tarayan bir düğme var. Altta kategori
başına kaç model olduğu listelenir — boş kalan kategori uyarı verir.

Spawn anında model tutulabilir hâle getirilir (collider + Rigidbody +
`XRGrabInteractable` + `WasteItem`), yani listeye çıplak bir FBX koyman yeterli.

## Kategori ekleme / değiştirme

Kategori bilgisi tek yerde: `Scripts/Runtime/Recycling/WasteCategory.cs`.
Yeni kategori için üç satır yeterli:

1. `WasteCategory` enum'una **sona**, bir sonraki boş sayıyla ekle. Araya sokma
   veya sırayı değiştirme — sahnedeki serileştirilmiş atıklar başka kategoriye
   kayar ve oyun sessizce yanlış çalışır (`WasteCategoryTests` bunu yakalar).
2. `WasteCategoryExtensions.Table`'a Türkçe ad, renk ve kutu prefab yolunu ekle.
3. `DisplayOrder`'a istediğin sıraya koy — kutular ve etiketler bu sırayı izler.

Kutu prefabı yoksa `Tools > Denizinyeri > Atık > Eksik Kutu ve Atıkları Üret`
prosedürel olarak üretir (`Scripts/Editor/RecyclingAssetBuilder.cs`).

## Bir modele çöp özelliği verme

`Tools > Denizinyeri > Atık > Etiketleme Penceresi` aç, sahnede veya Project'te
modeli seç, kategoriye tıkla. Tek tıkta şunlar kurulur:

- Collider yoksa görsel sınırlara oturan `BoxCollider`; konkav `MeshCollider`
  varsa `convex` yapılır (aksi halde Rigidbody ile hata verir)
- Kategoriye göre kütlesi ayarlanmış `Rigidbody` (sürekli çarpışma algılama)
- `XRGrabInteractable` (velocity tracking, dinamik tutuş)
- Kategorisi yazılmış `WasteItem`

Sağ tık > `Denizinyeri > Atık Yap > <kategori>` de aynı işi yapar. Prefab
varlıkları seçilirse prefab açılıp kaydedilir, sahne nesnelerinde Undo çalışır.

`Tools > Denizinyeri > Atık > Sahne Raporu` kategori başına atık ve kutu sayısını
Console'a yazar; kutusu olmayan bir kategoriye atık koyduysan orada görürsün.

## Çalıştırma

1. Unity 6000.3.11f1 ile `Assets/Denizinyeri/Demo/RecyclingDemo.unity` sahnesini aç.
2. VR başlığı bağla veya XR Simulation kullan.
3. Play'e bas, atıkları tutup kutuların içine bırak.
4. Masaüstü testinde `R` tuşu turu sıfırlar.

Sahne build listesine bilerek eklenmez; ekip arkadaşlarının proje ayarları
değiştirilmez.

## Sahneyi yeniden üretme

Unity kapalıyken proje kökünden:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.3.11f1\Editor\Unity.exe" `
  -batchmode -quit -projectPath . `
  -executeMethod Denizinyeri.Recycling.Editor.RecyclingDemoBuilder.BuildBatch `
  -logFile RecyclingDemoBuild.log
```

Builder yalnızca `Assets/Denizinyeri/Demo` altındaki demo sahnesi ve demo
materyallerini üretir. Kaynak modeller ile prefablar salt okunur kullanılır.
