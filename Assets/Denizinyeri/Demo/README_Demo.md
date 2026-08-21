# Denizinyeri VR Geri Dönüşüm Demo

Bu demo mevcut ekip assetlerini değiştirmeden, `Denizinyeri` altında bağımsız ve
tekrar üretilebilir bir VR oyun dilimi sağlar.

## İçerik

- Dört kategori: kâğıt, plastik, cam ve metal
- Mevcut atık ve kutu meshlerinden oluşan 8 temsilî atık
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
- Konumsal hareket yalnızca teleport; sürekli yürüme, zıplama ve tırmanma kapalı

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
