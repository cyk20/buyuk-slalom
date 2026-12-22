# Büyük Slalom — Oyun Tasarım Dokümanı (GDD)

> Durum: Taslak v0.2 · 2026-12-21 · Uygulama durumu ve açık sorular için bkz. [İLERLEME.md](İLERLEME.md)
> Çalışma adı: *Büyük Slalom* (geçici)

## 1. Özet

Unity ile yapılan, basit 3D (low-poly) görünümlü, tek oyunculu bir **büyük slalom (Giant Slalom)** kayak oyunu. Oyuncu, gerçek sporculara dayanan AI rakiplere karşı zamana karşı yarışır. Genç bir kayakçı olarak alt liglerde başlar ve çok sezonlu bir kariyerle Dünya Kupası'na yükselir.

| Konu | Karar |
|---|---|
| Motor / platform | Unity, PC (Windows) |
| Görsel | Basit 3D, low-poly, yayın tarzı takip kamerası |
| Oyuncu | Tek oyunculu, AI rakiplere karşı |
| Yarış formatı | Klasik GS: zamana karşı, tek tek iniş, 2 manşın toplam süresi |
| Fizik / kontrol | Yarı gerçekçi |
| İlerleme | Basamaklı kariyer → Dünya Kupası sezonları |
| Gelişim | Sporcu yetenekleri, sponsorlar, kozmetik (**ekipman yok**) |
| Parkurlar | Elle tasarım, hedef 8+ |
| Kategori | Sadece erkek GS (kadın kategorisi ileride) |
| AI sporcular | 2015+ dönemi gerçek sporcular, her sezon ilk 50, başarılarına göre güç değerleri |
| Zorluk | AI sürelerine global çarpan (Kolay / Normal / Zor / Gerçekçi) |
| Hava / kar | M4'te eklenecek |

## 2. Lisans ve kapsam notu

- 1.0.0 sürümünde gerçek sporcu adı ya da sonucu **yok**: alt lig sporcuları üretilmiş adlarla, Dünya Kupası rakipleri numarayla yarışır. Gerçek kadro yalnız tasarım ve içe aktarma aracı olarak duruyor. Biri kendi verisini eklerse bu kişisel kullanım içindir, depoya ve paylaşılan paketlere girmez.
- FIFA 13, NBA 2K13 veya başka bir ticari oyunun dosyaları (model, doku, ses, müzik, logo) **kullanılmaz**. Tüm görseller ve sesler özgün ya da ücretsiz lisanslı (CC0 vb.) kaynaklardan gelir.
- FIS, gerçek kayak merkezi ve sponsor marka logoları kullanılmaz. Pist ve sponsor adları kurgusaldır.

## 3. Temel oynanış

### 3.1 Yarış akışı
1. Start kulübesi: geri sayım, start kapısı.
2. İniş: sırayla kapılardan geçilir (kırmızı/mavi kapılar dönüşümlü).
3. Ara zamanlar (split): parkur üzerinde 3–4 noktada lidere göre fark gösterilir (yeşil/kırmızı).
4. Bitiş: süre, anlık sıralama.
5. **2. manş:** 1. manşın ilk 30'u ters sırayla start alır (gerçek GS kuralı).
6. Sonuç: iki manşın toplam süresi.

### 3.2 Kurallar
- Bir kapıyı kaçırmak = **+2 s zaman cezası**, manş devam eder (gerçek kuralda diskalifiye; oyunda sadeleştirme, 2026-12-22 kararı). Geri tırmanma yok. Ağır düşüş DNF.
- Kapı paneline temas serbesttir (gerçekteki gibi): panel yatar, ses/kamera/ekran geri bildirimi verilir, küçük bir hız kaybı olur (%0,2–1). Direğe çok yakın hat hafif yavaşlatır.
- Düşme: sporcu kalkar ama ciddi zaman kaybeder. Çok sert düşüş DNF olur.
- AI sporcular da DNF olabilir (istikrar değerine göre).

### 3.3 Kontroller (yarı gerçekçi)
| Girdi | Eylem |
|---|---|
| Sol / Sağ | Kenara basma / dönüş. Basılı tutma süresi dönüş sertliğini belirler |
| Yukarı (basılı) | Tuck: hız pozisyonu. Hız artar, dönüş kabiliyeti çok düşer |
| Aşağı | Kayma / fren (savrulma). Hız keser, çizgiyi düzeltir |
| Zamanlama | Kapıya erken veya geç girmek çizgiyi bozar |

**Fizik prensipleri:**
- **Carving ve kayma (skidding):** Yumuşak, doğru açılı dönüş hızı korur (carving). Sert ve geç dönüş kaymaya yol açar ve hız kaybettirir.
- **Çizgi seçimi:** Kapıya yüksekten girmek daha yavaş ama güvenlidir. Direkt çizgi hızlıdır ama riskli.
- **Denge göstergesi:** Aşırı sert dönüşte veya yüksek hızda ters manevrada dolar, taşarsa düşülür.
- Gamepad desteği (analog çubukla dönüş sertliği) hedeflenir.

### 3.4 Kamera
- Varsayılan: sporcunun arkasından, hafif yüksekten takip kamerası.
- Tekrar (replay): yayın tarzı sabit kameralar (ilerideki bir kilometre taşında).

## 4. AI rakipler

### 4.1 Veri
- Kapsam: 2015/16 sezonu ve sonrası, **erkek** büyük slalom. Kadın kategorisi ileride eklenir, veri formatı buna hazır tutulur.
- Kadro büyüklüğü: **her sezon için GS sıralamasının ilk 50 sporcusu.** Bir sezonda ilk 50'ye girmeyen ama başka sezonlarda giren sporcular, o sezon için düşük formla kadroda tutulur.
- Derleme: resmi yarış sonuç arşivlerinden **yarı otomatik.** Bir script sonuçları tabloya döker, kullanıcı kontrol edip düzeltir. **Veri derleme ayrı bir iş kalemidir (M2).** Hiçbir sonuç uydurulmaz. Eksik veri boş bırakılıp işaretlenir.
- Format: `Data/Roster.json`. Oyun bu dosyayı okur, kullanıcı elle düzenleyebilir.

### 4.2 Güç değerleri (başarıdan türetilir)
Her sporcu için, sonuçlarından hesaplanan değerler:

| Değer | Türetildiği veri | Oyundaki etkisi |
|---|---|---|
| **Hız** | Kazananla ortalama süre farkı (%) | Temel iniş temposu |
| **İstikrar** | Sonuçların standart sapması | Manştan manşa tutarlılık |
| **DNF oranı** | Yarışı bitirememe sıklığı | Kapı kaçırma ve düşme olasılığı |
| **2. manş gücü** | 1. ve 2. manş sıralaması arasındaki fark | Baskı altında performans |
| **Form eğrisi** | Sezona göre sonuçlar | Kariyer modunda yıllara göre yükselip düşme |

### 4.3 Simülasyon modeli
- AI sporcular parkurda tam fizikle sürülmez. Süreleri, parkurun referans süresi üzerine güç değerlerinden gelen ortalama ve sapma uygulanarak **istatistiksel olarak üretilir.**
- İsteğe bağlı **hayalet (ghost):** Seçili bir rakibin inişi, kaydedilmiş referans çizgisi üzerinde hızı ölçeklenerek görsel olarak oynatılır.
- Ayar hedefi: Gerçek dereceler arasındaki zaman farkları (ör. ilk 10'un saniyenin onda birleriyle ayrışması) oyunda da hissedilmeli.

### 4.4 Zorluk
- Tek bir **global çarpan**, tüm AI sürelerine uygulanır. Sporcular arasındaki göreli farklar korunur.
- Seviyeler: **Çaylak / Kolay / Normal / Zor / Çok Zor / Uzman / Gerçekçi.** Gerçekçi seviyede çarpan 1.0'dır, AI gerçek verideki gibi davranır.
- M1 ilk ayarı: Kolay 1.15 · Normal 1.08 · Zor 1.03 · Gerçekçi 1.00.
- 2026-12-22 oyun testine göre: 7 seviye, eşit adımlı: Çaylak · Kolay · Normal · Zor · Çok Zor · Uzman · Gerçekçi. Gerçekçi'nin kazananı botun süresinde, Kolay'ınki oyuncunun kapı ritminde iner; aradaki seviyeler eşit dağılır. Test pistinde adım manş başına ~5 s (44,5 → 70 s), kısa ve yumuşak pistlerde ~2,5 s, Final'de ~7 s. Hızlı yarışta seçilen zorluk hatırlanır, varsayılan Kolay.
- Her parkurun **referans süresi**, aynı fizikle en hızlı hattı kapı kapı arayan bir botun süresidir ve test pistinin 44,5 s'lik ölçeğine çevrilir. Pist veya fizik değişirse yeniden ölçülür.
- Kariyer başında seçilir, ayarlardan değiştirilebilir.

## 5. Kariyer

### 5.0 Karakter oluşturma
Kariyer başında oyuncu şunları seçer:
- **İsim ve ülke:** sonuç tablolarında bayrakla görünür.
- **Başlangıç sezonu ve yaş:** kariyerin hangi sezonda (2015/16 ve sonrası) başlayacağı ve sporcunun yaşı. Başlangıç sezonu, karşılaşılacak gerçek kadroyu belirler.
- **Görünüm:** ten rengi, saç, yüz gibi basit model varyasyonları. Kask ve tulum kozmetiklerine ek olarak.

### 5.1 Basamaklar
1. **Bölgesel / Ulusal yarışlar:** başlangıç. Zayıf rakipler, kısa parkurlar.
2. **Kıta kupası (Avrupa Kupası benzeri):** orta seviye.
3. **Dünya Kupası:** gerçek sporcu kadrosu. Sezon takvimi 8+ yarış.
4. İleride: Dünya Şampiyonası / Olimpiyat benzeri özel yarışlar.

Yükselme: Sezon sonu sıralamasında belirli bir dereceye girmek veya puan barajını geçmek.

**Alt lig rakipleri (üretilmiş sporcular):**
- Bölgesel ve kıta kupası liglerindeki rakipler **kurgusal, kodla üretilmiş** sporculardır (isim havuzu + ülke + güç değerleri).
- Güç değerleri, Dünya Kupası verisinden türetilen dağılımın daha düşük bir bandından rastgele seçilir. Böylece ligler arasında tutarlı bir güç merdiveni oluşur.
- Üretilmiş sporcular kariyer boyunca kalıcıdır: yaşlanır, gelişir ve en iyileri oyuncuyla birlikte üst lige yükselebilir. Dünya Kupası'nda gerçek kadronun yanında yer alırlar.
- Üretim bir **seed** ile yapılır. Aynı kariyer kaydı her zaman aynı sporcuları verir.

### 5.2 Sezon
- Takvimde sıralı yarışlar, her biri 2 manş.
- Puan sistemi: 1.–30. sıra arası puan (100-80-60-50-45-40-36-32-29-26-24-22-20-18-16-15-14-13-12-11-10-9-8-7-6-5-4-3-2-1).
- Genel klasman tablosu, sezon sonu şampiyonu ve kristal küre benzeri kupa.
- Çok sezonlu: AI sporcular gerçek form eğrilerine göre yaşlanır, yükselir ve düşer. Oyuncunun bulunduğu yıl ilerledikçe kadro değişir.

### 5.3 Sporcu yetenekleri
Antrenman ve yarışlardan XP kazanılır, puanlar şu yeteneklere dağıtılır:

| Yetenek | Etki |
|---|---|
| Teknik | Carving penceresi genişler, kaymaya geçiş eşiği yükselir |
| Güç | Dönüş çıkışında hız korunur |
| Denge | Denge göstergesi daha yavaş dolar |
| Aerodinamik | Tuck pozisyonunda daha yüksek hız |
| Zihinsel | 2. manş ve önde gidilen yarışlarda baskı etkisi azalır |

Her yetenek 0–10 arası. İlk puan 100 XP, sonraki her puan 10 XP daha pahalı. Hepsi tavandayken manş yaklaşık %4–5 kısalır (bir zorluk adımının yarısından az). Yetenekler yalnız kariyerde geçerlidir.

### 5.4 Sponsorlar
- Kurgusal markalar. Kontratlar hedef içerir (ör. "bu sezon 3 kez ilk 10", "DNF olmadan 5 yarış").
- Ödüller: para (sadece kozmetik ve antrenman kampı için) ve özel kozmetik.
- Sezon başında 4 teklif gelir, en çok 2'si imzalanır. İmza parası peşindir, ödül hedef tutunca ödenir.

### 5.5 Kozmetik
- Yarış tulumu, kask, gözlük renkleri ve desenleri. İstatistiğe etkisi yoktur.

### 5.6 Antrenman (opsiyonel kapsam)
- Uygulanan: antrenman kampı. Para karşılığında 120 XP, sezonda en çok 2 kez.
- Kısa mini görevler: kapı zamanlaması, tuck bölümü, sert dönüş serisi. XP kazandırır.

## 6. Parkurlar

- **Elle tasarım**, hedef 8+ parkur (Dünya Kupası takvimi).
- Her parkurun kendi karakteri: dik giriş, düzlük bölümü, dönüşümlü dik ve yatık kısımlar, buzlu ya da yumuşak kar.
- Kurgusal dağ ve merkez isimleri (gerçek klasik pistlerden *ilham* alınabilir, birebir kopyalanmaz).
- Alt lig parkurları: daha kısa, daha yumuşak eğimli, daha az kapı.
- Teknik (uygulandı): parkurlar koddaki katalogda tanımlı (eğim profili, bölüm bölüm kapı aralığı ve dönüş genişliği, kar koşulu, hava eğilimi, orman yoğunluğu, gece). Editör komutu her parkur için arazi, orman, ağ, kapı ve sahneyi üretir; her parkur ayrı sahne. Kapılar ayrıca pist dosyasının inspector'ında sürüklenerek düzenlenebilir.
- Her merkezin kendi görünüşü var (uygulandı): start binası, bitiş kemeri, tribün, çalışan lift, vadideki köy ve iki renk. Bölgesel yarışlar küçük ve sade, Dünya Kupası finali dolu tribünlü.
- Kar koşulu fiziği etkiler: buzlu kar daha az tutuş ve daha az sürtünme (hızlı ama kayma riski), yumuşak kar daha fazla sürtünme.

| # | Ad · mekan | Karakter |
|---|---|---|
| 1 | Açılış Pisti · Akyamaç | Orta eğim, ritmik, öğretici |
| 2 | Buz Duvarı · Buzkaya | Dik (27–28°) ve buzlu, teknik |
| 3 | Orman Koridoru · Çamlıgeçit | Dar pist, sık orman, dalgalı eğim, düzensiz kapı aralıkları |
| 4 | Uzun Düzlük · Ovalıtepe | Tuck ağırlıklı, aerodinamik önemli |
| 5 | Kırık Eğim · Kırıksırt | Ani eğim kırılmaları, kırılma ardında kör kapılar (atlama yok: hava fiziği gerekir) |
| 6 | Gece Yarışı · Ayışığı | Projektör ışığı, sert hızlı kar |
| 7 | Rüzgârlı Zirve · Rüzgârtepe | Ağaç sınırının üstü, yumuşak kar, sık kar yağışı |
| 8 | Final Pisti · Büyükzirve | Sezon finali, en uzun parkur (1250 m) |

Alt lig parkurları: Yayla Pisti (Gökyayla), Kayın Tepe (Kayınbelen), Kuzey Yamacı (Karlıbayır). Dünya Kupası takvimi 9 yarış (Buz Duvarı iki kez, son yarış Final Pisti); Kıta Kupası 8 parkuru karışık kullanır; bölgesel lig 3 alt lig parkurunu döndürür.

## 7. Görsel ve ses

- Low-poly sporcu modeli (tek temel model, renk ve kozmetik varyasyonları).
- Basit kar shader'ı, kar parçacıkları, kayak izi (trail).
- Sesler: kar sürtünmesi (hıza ve carving/kaymaya göre değişir), rüzgâr, start bip sesi, kalabalık (kodla üretilir). Müzik: kullanıcının kendi şarkıları, menüde ve bitiş alanının hoparlörlerinde (uzaklık, rüzgâr ve vadi yankısı etkisiyle).

## 8. Teknik mimari (ilk taslak)

```
Assets/
  Scripts/
    Skier/        SkierController, SkierPhysics, BalanceSystem
    Race/         RaceManager, Gate, SplitTimer, RunResult
    AI/           AthleteSimulator, GhostPlayback
    Career/       CareerManager, Season, Standings, Sponsors, Skills
    Data/         RosterLoader, SaveSystem
    UI/
  Scenes/         MainMenu, Track_01 … Track_08
  Data/           Roster.json
```

- Kayıt: JSON (kariyer durumu, yetenekler, kozmetik).
- Girdi: Unity Input System (klavye + gamepad).

## 9. Kilometre taşları

| # | Kilometre taşı | Bitti sayılması için |
|---|---|---|
| **M1** | Oynanabilir çekirdek | Tek parkurda yarı gerçekçi kayak, kapılar, DNF, ara zaman, 2 manş, birkaç AI süresi ve sonuç tablosu |
| **M2** | Kariyer / sezon iskeleti | Veri derleme script'i ve kontrol edilmiş Roster.json (her sezon ilk 50), güç değeri hesaplama, alt lig sporcu üreticisi, karakter oluşturma, sezon takvimi, puan tablosu, zorluk çarpanı, kayıt sistemi |
| **M3** | Parkurlar | 8+ elle tasarım parkur, alt lig parkurları, kapı yerleştirme aracı |
| **M4** | Gelişim ve cila | Yetenekler, sponsorlar, kozmetik, hava ve kar koşulları, sesler, replay kamerası, menüler |

## 10. Açık sorular

- [x] Unity sürümü: Unity 6.7 LTS (6000.7.1f1), URP, proje `BuyukSlalom/`.
- [x] Zorluk çarpanları ilk oyun testine göre ayarlandı (2026-12-22); daha fazla testle ince ayar yapılabilir.
**Kapanan kararlar (v0.2):** sadece erkek kategori · her sezon ilk 50, yarı otomatik veri · karakter: isim, ülke, başlangıç sezonu/yaş, görünüm · hava M4'te · zorluk global çarpan · alt lig rakipleri üretilmiş sporcular.
