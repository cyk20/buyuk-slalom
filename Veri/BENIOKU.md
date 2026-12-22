# Kadro verisi

Oyun, AI sporcuların gücünü gerçek yarış sonuçlarından hesaplar. Sonuçlar bir CSV dosyasına girilir,
Unity'de **BuyukSlalom → Kadro: CSV İçe Aktar** ile `BuyukSlalom/Assets/StreamingAssets/Roster.json` dosyasına çevrilir.

`ornek_sonuclar.csv` sadece formatı gösterir: isimler ve süreler **uydurmadır**, oyunda kullanılmamalı.

## Format

Her satır = bir sporcunun bir yarıştaki sonucu. Ayraç `;` (Excel Türkçe varsayılanı), ondalık virgül kabul edilir.

| Sütun | Açıklama | Örnek |
|---|---|---|
| sezon | Sezon | `2015/16` |
| tarih | Yarış tarihi (aynı sezonda yarışları ayırır) | `2015-10-25` |
| yer | Yarışın yapıldığı yer | |
| sporcu_id | İsteğe bağlı. Boşsa isim + doğum yılından üretilir | |
| isim | Sporcunun adı | |
| ulke | 3 harfli ülke kodu | `AUT` |
| dogum_yili | Yaşlanma modeli için. Bilinmiyorsa boş | `1989` |
| durum | `OK`, `DNF1`, `DNF2`, `DSQ1`, `DSQ2`, `DNQ` (2. manşa kalamadı), `DNS` | `OK` |
| mans1, mans2 | Manş süreleri | `1:08,45` veya `68,45` |

## Hesaplanan değerler (sporcu başına, sezon başına)

- **Fark:** Manş kazananına tipik süre farkı (medyan).
- **Sapma:** Manştan manşa tutarlılık.
- **DNF oranı:** Manş başına bitirememe olasılığı.
- **2. manş:** 2. manştaki farkın 1. manşa göre değişimi.
- **Puan:** Dünya Kupası puan tablosuna göre (100-80-60-…). Sezon kadrosu puana göre ilk 50'dir.

Az manşa çıkan sporcuların değerleri, tek bir sonuçla aşırı iyi ya da kötü görünmesinler diye genel ortalamaya doğru çekilir.
