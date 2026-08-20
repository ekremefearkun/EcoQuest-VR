# Denizinyeri VR Geri Dönüşüm Demo

Bu demo mevcut ekip assetlerini değiştirmeden, `Denizinyeri` altında bağımsız ve
tekrar üretilebilir bir VR oyun dilimi sağlar.

## İçerik

- Dört kategori: kâğıt, plastik, cam ve metal
- Mevcut atık ve kutu meshlerinden oluşan 8 temsilî atık
- XR yakın/uzak tutma ve fiziksel fırlatma
- Trigger tabanlı doğru/yanlış sınıflandırma
- Puan, seri, hata, süre ve tur sonu yıldız değerlendirmesi
- Yanlış kutuda güvenli başlangıç noktasına dönüş
- Sahne dışına düşen atıklar için kurtarma alanı
- Teleport zemini ve hazır VR rig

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
