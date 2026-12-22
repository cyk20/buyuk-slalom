# Büyük Slalom

Unity ile yapılmış, tek oyunculu bir büyük slalom kayak oyunu. İki manş, zamana karşı; bölgesel ligden Dünya Kupası'na uzanan kariyer, 11 parkur, yetenekler, sponsorlar ve dolap.

![Parkurlar](Onizleme/33_merkezler.jpg)

## Açmak için

Unity 6.7 LTS (6000.7.1f1) gerekir. Depoda üretilebilen büyük dosyalar yok, bu yüzden ilk açılışta parkurlar bir kez kurulmalı:

1. Unity Hub'da **Add project from disk** ile `BuyukSlalom` klasörünü seç ve aç.
2. Menüden **BuyukSlalom → Parkurlar: Tümünü Kur** (11 parkur, 6–13 dakika).
3. `Assets/Scenes/TestTrack` sahnesini aç, **Ctrl+Alt+T**, sonra **Ctrl+S**.
4. Müzik istersen şarkılarını `BuyukSlalom/Assets/Resources/MenuMuzik` klasörüne bırak. Menüde ve bitişteki hoparlörlerde çalarlar.
5. `Assets/Scenes/KariyerMenu` sahnesini açıp Play'e bas.

Unity olmadan çalışan sürüm için **BuyukSlalom → Oyunu Paketle (Windows)**. Sonuç `Paket/BuyukSlalom` klasöründe.

## Tuşlar

| Tuş | İş |
|---|---|
| Sol ve sağ ok, A ve D | Dönüş, basılı tuttukça sertleşir |
| Yukarı ok, aşağı ok | Tuck, fren |
| Boşluk | Başla, devam et |
| K, C, T | Parkuru gez, kamera, tekrar |
| G, M, V | Hayalet, ses, gamepad titreşimi |
| Z, F, L, R | Zorluk, fizik, hava, baştan başla (hızlı yarışta) |
| ESC | Menüye dön |

## Klasörler

`BuyukSlalom` Unity projesi, `BuyukSlalom/Tests~/CoreTests` çekirdek testleri (`dotnet run -c Release`), [GDD.md](GDD.md) tasarım, [İLERLEME.md](İLERLEME.md) çalışma günlüğü, `Onizleme` ekran görüntüleri, `Arastirma` ön araştırma.

## Not

Kişisel kullanım için yapıldı. Sporcu, parkur, merkez ve sponsor adları kurgusal. Gerçek sonuçlardan kadro yükleme altyapısı var ama veri eklenmedi (`Veri/BENIOKU.md`). Şarkılar depoda yok.
