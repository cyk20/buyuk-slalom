# İlerleme ve Ertelenen Sorular

> Bu dosya, kesintiye uğrayan bir çalışma oturumunun kaldığı yerden devam edebilmesi için tutuluyor.
> Son güncelleme: 2026-12-22 (rakip süreleri 11 parkurda yeniden ölçüldü)

## Durum özeti

| Kilometre taşı | Durum |
|---|---|
| M1 — Oynanabilir çekirdek | Tamam. İki fizik modeli (Klasik varsayılan, Gerçekçi seçenek), ses, kamera modları, kapı esnemesi. İlk oyun testi yapıldı (65,3 s). **Gece eklenenler Unity'de henüz oynanmadı.** |
| M2 — Kariyer / sezon iskeleti | Kod tamam, mantık testleri geçiyor (204/204). **Unity'de henüz çalıştırılmadı.** Gerçek kadro verisi yok (ertelenen soru 2). |
| M3 — Parkurlar | Kod tamam: 11 parkur (8 Dünya Kupası + 3 bölgesel), her biri kendi sahnesinde. Bot hepsini iki fizik modeliyle bitirdi, referans süreler ölçüldü. Gece parkuru projektörlü. **Sahneler Unity'de henüz kurulmadı (aşağıdaki 2. adım).** |
| M4 — Gelişim ve cila | Kod tamam: yetenekler, sponsorlar, dolap, hava, ses, tekrar, menü ve müzik. Önizleme oynatıcısında bir kariyer yarışı baştan sona koşuldu. **Oyuncu testi yapılmadı**; ödül miktarları ve gelişim hızı oynayınca ayarlanacak. |

**Kapsam kararı (2026-12-22):** Oyun yalnız büyük slalom olarak tamamlanacak. Diğer alp disiplinleri (slalom, Süper G, iniş, kombine) sonraki ayrı bir proje.

## Yapılanlar

- [x] GDD v0.2
- [x] Unity 6.7 LTS projesi (`BuyukSlalom/`), URP, Input System
- [x] M1: kayak fiziği, kapılar/DNF, ara zamanlar, 2 manş, AI, sonuç tabloları, kamera, pist kurucu
- [x] Fizik kalibrasyonu: carving yarıçapı 12 → 9 m, referans 44,5 s, zorluk çarpanları 1.15 / 1.08 / 1.03 / 1.00 (2026-12-22'de oyuncu sürelerine göre yeniden ayarlandı, aşağıya bak)
- [x] **Bot ölçüm aracı:** `BuyukSlalom → Referans Süreyi Ölç (bot)`. Oyundaki fizikle en hızlı hattı kapı kapı arar, en iyi süreyi referans olarak kaydetmeyi önerir.
- [x] **Kadro verisi altyapısı:** CSV formatı (`Veri/BENIOKU.md`, örnek dosya `Veri/ornek_sonuclar.csv`), `BuyukSlalom → Kadro: CSV İçe Aktar`, `StreamingAssets/Roster.json`, `Kadro: Güç Değerlerini Göster`
- [x] **Güç hesaplayıcı:** sonuçlardan fark (medyan), sapma, manş başına DNF oranı, 2. manş etkisi, Dünya Kupası puanları, sezon kadrosu (ilk 50), az veride ortalamaya çekme
- [x] **Kariyer çekirdeği:** Bölgesel (6 yarış) → Kıta Kupası (8) → Dünya Kupası (9), ilk 3 yükselir; 40'ar kişilik kodla üretilmiş alt lig sporcuları (yaşa göre gelişim, emeklilik, yükselme/düşme, lig büyüklüğü dengesi); diğer ligler arka planda simüle edilir; veri bitince gerçek sporcular yaşa göre ilerletilir
- [x] **Kariyer akışı:** kayıt (`kariyer.json`), kariyer menüsü (yeni kariyer, karakter oluşturma, sezon ekranı, puan durumu, sezon sonu özeti), yarış sonucunun kariyere işlenmesi, kalabalık kadrolarda tablo kısaltma
- [x] Mantık testleri: `BuyukSlalom/Tests~/CoreTests` (`dotnet run -c Release`), 111 test
- [x] **Grafik güçlendirme (dış dosya yok, hepsi kodla üretiliyor):**
  - Dokular: ratrak izli pist karı (renk + normal), rüzgâr dalgalı toz kar detayı, arazi renk haritası (kar, dik yamaçta kaya, ağaç sınırı altında orman tonu), ağ, kar tozu, kayak izi, buz şeridi. `Assets/Generated/Textures` altına PNG olarak yazılır.
  - Arazi: pistin iki yanında yükselen vadi duvarları, start arkasında ve vadi sonunda sıradağlar (±1,7 km). Çarpışma zemini ayrı ve değişmedi; görsel arazi pist bölgesinde onunla birebir aynı.
  - Orman: 6 tür karlı çam, katman üstlerinde kar, ~1600 ağaç parçalar hâlinde birleştirilmiş mesh'lerde.
  - Bitiş alanı: iki tribün, ~1500 oturan ve ayakta seyirci, logosuz A panolar, sonuç ekranı, yeni bitiş kemeri; beşik çatılı start kulübesi, start kapısı ve pankart.
  - Yarış çizgisi: kapıların iç direk tarafından geçen, hafif koyu ve parlak buzlanmış şerit.
  - Işık ve atmosfer: 38° kış güneşi, prosedürel gökyüzü, mavi tonlu ortam ışığı, hava perspektifi (sis), 130 m gölge mesafesi, 4096 gölge haritası, MSAA 4x.
  - Post-processing: nötr tonlama, renk ayarı, hafif soğuk beyaz dengesi, bloom, vinyet, kamera hareket bulanıklığı.
  - Kayakçı: bükük dizli yarış duruşu, kask-gözlük, önlük, batonlar, kayak uçları; dönüşte dışa savrulan kar püskürmesi, düşüşte kar patlaması, solan kayak izleri.
  - Kamera: hız arttıkça görüş açısı 58° → 70°, yüksek hızda hafif titreşim.
  - Kariyer menüsüne kodla üretilen dağ manzaralı arka plan.
  - Görsel doğrulama: projenin geçici bir kopyası Unity'de arka planda açılıp sahne kuruldu ve 6 açıdan görüntü alınarak düzeltmeler yapıldı.
- [x] **Pist düzenleme aracı (M3 hazırlık):** `Assets/Tracks` içindeki bir pist dosyası seçilince inspector'da istatistikler (kapı sayısı, dikey düşüş, ortalama eğim), "Pisti açık sahneye kur", "Referans süreyi ölç", "Varsayılan kapıları üret" düğmeleri; Scene görünümünde kapılar renkli çizilir, iç direk küreleri sürüklenerek taşınır. Pist kurucu artık her pist dosyası için çalışıyor.

## Gece çalışması (2026-12-22) — yapılanlar

Kullanıcı isteği: benzer oyunları araştıran bir ajan kur, raporunu ana işe ver; sabaha kadar çalış, grafikleri gerçeğe yaklaştır.
Kullanıcının ilk denemesi: 1. manş 65,33 s (referans 44,5 s, Normal). Bu veriye göre "Çaylak" zorluğu eklendi (aşağıda).

- [x] **Araştırma raporu:** `Arastirma/ARASTIRMA_RAPORU.md`. Benzer oyunlar (oynanış, grafik, fizik), gerçek GS fiziği ve oyuna özel öneriler. İlk 10 öneriden 1, 2, 3, 4, 7, 8, 9 uygulandı (ayrıntılar aşağıda). Kalanlar "Sıradaki işler"de.
- [x] **Kayakçı:** kapsüller yerine pürüzsüz loft mesh'li gövde, kol, bacak; kask-gözlük, önlük, kayak üstü şerit. Çalışma anında IK'li prosedürel iskelet (`SkierRig`): dönüşte içe yatma ve kalçadan açılanma, diz bükme, tuck, fren duruşu, düşüş yönüne göre devrilme. Pozlar fizikten (yanal ivme, kenar açısı) türetiliyor.
- [x] **Ağaçlar:** dal dokulu ladin (kodla üretilen 256×512 dal kartı: gövde, iğne yapraklı dallar, karlı dal üstleri). Her ağaç: koyu iç gövde konisi, 4–6 dallık katmanlar hâlinde V kıvrımlı dal kartları, sarkma açısı tepeye doğru azalıyor, tepe filizi. 5 yakın ve 4 uzak tür, kümeler hâlinde ~2200 ağaç.
- [x] **Gökyüzü:** 4096×2048 kodla üretilmiş panorama: zenitten ufka renk geçişi, güneş halesi ve diski, gölgeli kümülüs bulutları, sirrus çizgileri. Sis rengi ufuk rengiyle aynı, böylece uzak dağlar gökyüzüne doğal karışıyor.
- [x] **Arazi:**
  - 2048 renk haritası ve ondan türetilen **normal haritası**: dik yamaçlarda katmanlı kaya, çıkıntılı kaya sırtları, kar birikmiş kaya basamakları, rüzgâr dalgaları.
  - **Uzak gölgeler:** gerçek zamanlı gölge mesafesinin (220 m) dışında güneşe ışın gönderilerek hesaplanmış, yumuşak kenarlı dağ gölgeleri dokuya işlendi.
  - İnce üçgen kaynaklı dikey çizgiler giderildi (z adımı en fazla 16 m).
  - Vadi sonundaki açık renkli şerit giderildi (araştırma raporundaki orman maskesi bulgusu dahil).
- [x] **Ufuk:** pistin 11 km ötesine uzanan **uzak dağ halkası** (`UzakDaglar`): 2400 m'ye varan sıradağlar, ayrı renk ve normal haritası, kamera görüş mesafesi 20 km. Vadi sonu artık katman katman zirvelere açılıyor.
- [x] **Işık ve renk:** güneş 26° yükseklik, sıcak beyaz; ACES tonlama, hafif soğuk beyaz dengesi, gölgelerde mavi ve ışıklarda sıcak ton ayrımı, hafif film greni, bloom eşiği 1,1. Gölge mesafesi 220 m, 4 kademe.
- [x] **Fizik seçeneği (rapor bölüm 4, F1–F5):** `Gerçekçi` fizik modeli eklendi. Varsayılan **Klasik** model değişmedi.
  - Start ekranında **F** ile değiştirilir, seçim saklanır.
  - Gerçekçi modelin farkları:
    - dönüş yarıçapı hıza bağlı: en dar 10,3 m, üst sınır 27 m/s² (≈2,75 g) yanal ivme;
    - dönüşün üst yarısında yerçekimi kenara yardım ediyor;
    - kar sürtünmesi dönüş yüküyle artıyor;
    - hava direnci üç duruşa göre (dik, GS, tuck);
    - kaymanın bedeli daha yüksek.
  - HUD'da **kenar yükü göstergesi**: yeşil, sarı (sınıra yakın), kırmızı (kayma).
  - Bot ölçümleri, test pisti, yeni "hat izleme" bot stratejisiyle: Klasik **46,8 s** (en yüksek hız 94 km/sa, kayma yok); Gerçekçi **54,4 s** (95 km/sa, 11 s kayma). Gerçekçi model için ayrı referans süre kaydedildi; AI süreleri seçili modele göre hesaplanıyor.
  - Bot aracı artık oyuncunun seçtiği modeli ölçüyor ve sonucu o modelin alanına yazıyor.
- [x] **Ses (dış dosya yok, gerçek zamanlı sentez):**
  - hızla yükselen rüzgâr ve ıslık;
  - carving'de kenar yüküyle artan kar hışırtısı;
  - kayma ve frende tanecikli kazıma;
  - iç direğe yakın geçişte kapı "pat" sesi;
  - düşüş darbesi;
  - bitişe yaklaşınca seyirci uğultusu (inek çanları sonradan kaldırıldı, yerine hoparlörden müzik geldi).
  
  **M** ile açılıp kapanır. Seviyeler toplu modda ölçüldü (yumuşak sınırlayıcıyla patlama yok).
- [x] **Kamera:** ileri bakış hızla 8 m'den 15 m'ye uzuyor; bakış noktası sıradaki iki kapının ortasına kayıyor, böylece dönüş kapıdan önce görülüyor. **C** ile Takip, Yakın ve Yüksek modları arasında geçiş, seçim saklanıyor.
- [x] **Kapı esnemesi:** iç panel tabanından menteşeli. Kayakçı direğe 0,9 m'den yakın geçerse panel hıza göre yatıyor ve yay-sönüm hareketiyle sallanarak geri geliyor (`GateFlex`).
- [x] **Çaylak zorluğu:** kazanan süre referansın 1,40 katı (Kolay 1,15). Hızlı yarışta start ekranında **Z** ile zorluk değiştirilir; kariyerde yeni kariyer ekranında seçilir. Eski kayıtların zorluk değerleri değişmedi.
- [x] **Pist karı:**
  - Özel kar shader'ı `BuyukSlalom/Kar` (`Assets/Shaders`): URP Lit'in aynısı, üstüne **kar kristali parıltısı**. Güneşi kameraya yansıtan kristaller iğne ucu kadar parlak noktalar olarak görünüyor; kamera hareket ettikçe yanıp sönüyor. Uzakta titremesin diye hücre boyu piksel izine göre kademeli büyüyor ve ~20 m'den sonra sönüyor. Gölgede ve kaya/orman tonlarında parıltı yok. Pist ve arazi malzemeleri bu shader'ı kullanıyor.
  - **Yarış izi:** kapı hattında 5 m genişliğinde iz şeridi. Önceki koşucuların birbirine binen kayak olukları (kenarlarında kar setleri), ortada sıyrılmış parlak, mavimsi buz, kenarlarda itilmiş gevşek kar. Renk, normal ve pürüzsüzlük haritaları kodla üretiliyor.
  - **Ratrak geçişleri:** her 4 m'lik geçişin parlaklığı biraz farklı, geçişlerin bindiği yerde kabarık bant; pist uzaktan şerit şerit seçiliyor.
- [x] **Kalıcı kayak izleri:** 6 saniyede solan izlerin yerine manş boyunca kalan izler (`SkiTrackMarks`). Carving'de her kayak ince, keskin bir kenar çizgisi, kaymada geniş bir sıyrık bandı bırakıyor. İz karı çarparak koyulaştırdığı için güneşte de gölgede de doğal tonda. Yeni manş başlarken siliniyor.
- [x] **2. manşta daha bozuk pist:** yarış izi 1. manşta %75, 2. manşta tam yoğunlukta görünüyor (rapor G7).
- [x] **Uzak orman:** vadi sonu ve pistten uzak yamaçlar, arazi dokusundaki orman maskesiyle aynı yerlere dizilmiş ~16 000 ucuz ağaçla (çapraz iki karttan oluşan karlı ladin silueti, ağaç başına 4 üçgen) kaplandı. Dağ gölgesinde kalan ağaçlar dokudaki gölgeyle aynı tonda. Vadi tabanındaki bulanık gri leke böylece giderildi; ayrıntılı ağaçların bölgesinde zemin artık karlı.
- [x] **Seyirciler:** kutu insanlar yerine yuvarlak gövdeli figürler: kabarık mont, pantolon, kafa, bere (bazılarında ponpon), kollar. Pozlar: kollar aşağıda, biri ya da ikisi havada, bayrak sallayan (bayraklar rastgele üç şeritli, gerçek bir ülkeyi hedeflemiyor). Mont renkleri gerçek kalabalıklar gibi çoğunlukla siyah, lacivert ve gri.
- [x] **Seyirci coşkusu:** kalabalık 6 gruba bölündü. Kayakçı bitişe 220 m kala gruplar farklı ritimlerde zıplamaya başlıyor, bitişten sonra 4 s en coşkulu hâlde kalıyor, sonra sakinleşiyor (`CrowdCheer`).
- [x] **Mavi boya çizgileri (rapor G7):** her kapıda iç direkten pist ortasına doğru kesik mavi çizgi, direk diplerinde boya lekesi, eğimin sertleştiği yerlerde pisti enine kesen çizgiler. Boya karı çarparak boyuyor, yarış izi üstünü örtüyor.
- [x] **Hız hissi (rapor G13):** 17 m/s'nin üstünde kameranın önünde havada asılı ince kar tanecikleri; kamera içlerinden geçerken hızla orantılı kısa çizgilere uzuyor, ekranın ortası (kayakçı) boş kalıyor (`SpeedFlakes`). Görüş açısı 70°'ye çıkınca kenarları düzelten Panini izdüşümü eklendi.
- [x] **Önlük numarası:** kayakçının göğsündeki ve sırtındaki önlükte o yarışın start numarası (üstte lacivert bant, siyah rakamlar; logo yok). Numara her yarışta start sırasına göre yeniden çiziliyor (`BibNumber`).
- [x] **Kar püskürmesi (rapor G12):** iki katman: iri kar parçaları ve öbekler (yerçekimiyle hızla düşer) + havada asılı kalıp büyüyerek dağılan ince toz bulutu. Kamera güneşe karşı bakarken toz arkadan aydınlanıp parlıyor (ileri saçılma).
- [x] **Güvenlik ağları:** ince ipli baklava gözlü doku; her taraf tek parça ağ, direkler arasında üst kenar hafifçe sarkıyor.
- [x] **Start saati sesi ve bitiş coşkusu:** geri sayımda her saniye kısa bip, çıkışta uzun ve tiz bip (kodla üretiliyor). Bitişteki seyirci coşkusu sonuca bağlı: liderlikte uğultu, inek çanları ve zıplama en güçlü ve en uzun; sıradan bir derecede kısa bir alkış.
- [x] **Kayalık dağlar:** dik ve yüksek yamaçlarda kaya, keskin kenarlı yamalar hâlinde açılıyor. Kayada kar eğik tabaka çıkıntılarında ve oluklarda tutunuyor. Rüzgâr süpürmesi nedeniyle ağaç sınırının üstünde daha çok kaya var; pistin yakın çevresi karlı kalıyor. Uzak dağ halkası: kaba dokuda kaya deseni piksel boyuna göre büyütülüyor, ızgara sıklaştı (300 → 170 m), ana arazinin dışındaki çizgili ve köşeli geçiş giderildi (önizleme: `Onizleme/10_kayalik_daglar.png`).
- [x] **Gamepad titreşimi ve analog tepki eğrisi (rapor 3.1–3.2):** kayarken kaba titreşim, carving sınırına yaklaşınca tiz "kenar titremesi", kapı paneline çarpınca kısa vuruş, düşüşte darbe; **V** titreşimi açar/kapatır. Analog çubukta ölü bölgeden sonra yeniden ölçekleme (kenarda sıçrama yok) ve |x|^1,6 eğrisi: merkeze yakın ince ayar kolaylaştı (`analogExponent`, 1 = eski doğrusal his).
- [x] **Hava: güneşli / kapalı (düz ışık), rapor 3.6:** kapalı havada güneş bulutların ardında zayıf, gölgeler neredeyse yok, gökyüzü düz açık gri, vadi pusa gömülü, renkler soluk (`WeatherLook`, sahne kurulumuna dokunmuyor). Üçüncü seçenek **kar yağışı**: kapalı havanın üstüne kameranın önünde rüzgârla salınarak düşen taneler (gökyüzüne karşı griye çalar) ve daha kısa görüş. Hızlı yarışta start ekranında **L** ile sırayla değişiyor; kariyerde her yarışın havası belli (~%62 güneşli, %26 kapalı, %12 kar; aynı yarış hep aynı hava). Önizleme: `Onizleme/12_kapali_hava.png`, `Onizleme/15_kar_yagisi.png`.
- [x] **Hayalet sürüş (GDD, rapor 3.3):** her parkur ve fizik modeli için kişisel en iyi manş kaydediliyor; sonraki inişlerde yarı saydam mavi bir kayakçı olarak aynı anda start alıyor (konum, yön ve duruş 30 Hz kaydediliyor, aynı iskeletle canlandırılıyor). Bitişte "kişisel rekor (−0,35)" yazıyor. Start ekranında **G** ile açılıp kapanıyor. Kayıtlar: `%USERPROFILE%\AppData\LocalLow\DefaultCompany\BuyukSlalom\hayalet_*.bin` (`GhostRun`).
- [x] **İniş analizi (rapor 3.2):** manş sonuçları tablosunun sağında: en yüksek ve ortalama hız, kayarak geçen süre oranı, kişisel en iyiye göre en çok zaman kazanılan ve kaybedilen üçer kapı ("7. kapı: −0,12 s"). Karşılaştırma hayalet kayıtlarından yapılıyor.
- [x] **Yayın tarzı tekrar (rapor 3.3):** manş bitince sonuç ekranında **T** ile son iniş pist kenarındaki sabit "TV kameralarından" izleniyor: ~105 m arayla iki yana dizili kameralar ve bitiş kamerası, mesafeyle daralan tele açı, kameraman gecikmesi ve hafif el titremesi. **Shift** (gamepad: sağ tetik) basılıyken ağır çekim (0,3×). T / SPACE tekrarı bitirir (`RunReplay`). Önizleme: `Onizleme/14_tekrar.png`.
- [x] **Parkur keşfi (rapor 3.3):** start ekranında **K** ile gerçek yarışçılar gibi parkurdan yan kayarak inip kapıları incelemek. Kayakçının kopyası iç direklerin pist ortası tarafından (kapılardan geçmeden) kayaklar yamaca çapraz iner, her kapıda yüzünü kapının dış tarafına çevirir. ↑/W hızlan, ↓/S yavaşla, ←→ veya sağ fare tuşuyla bak (gamepad: sol çubuk hız, sağ çubuk bakış, Y başlat, B bitir), K / ESC / SPACE bitirir. Her manştan önce kullanılabilir, fiziğe ve süreye dokunmaz (`CourseInspection`). Önizleme: `Onizleme/16_parkur_kesfi.png`.
- [x] **Önceki yarışçıların izleri (rapor G6'nın hafif sürümü):** pist kurulurken oyuncudan önce inen 18 yarışçının carving çizgileri kalıcı olarak çiziliyor. Her yarışçının hattı biraz farklı: kapı tepesinde iç direğe 0,4–1,6 m, dönüşe erken/geç giriş, bazı kapı çıkışlarında kısa kayma bandı. Çizgiler iç direkte demetlenip kapı aralarında yelpaze gibi açılıyor, dönüş tepesinde koyulaşıyor (`EnvironmentBuilder.BuildPriorTracks`, pisti yeniden kurunca görünür). Önizleme: `Onizleme/17_onceki_yarisci_izleri.png`.
- [x] **LED zaman tablosu ve sonuç ekranı:** bitiş kemerinin kirişinin üstünde gelen kayakçıya dönük LED tablo (nokta matris, 5×7 yazı tipi). Startta lider süresi ve sıradaki start numarası; inişte numara ve akan süre (onda bir), ara zamanda lidere fark (yeşil/kırmızı); bitişte süre, sıra ve fark ya da DNF. Bitiş alanındaki boş ekran artık canlı sıralama gösteriyor: başlık (1./2. manş, final ekranında toplam) ve ilk 5 (sıra, soyadı, süre). Oyuncu ilk 5'te değilse son satırda kendi sırasıyla, yeşil yanıyor (`TimingBoard`). Önizleme: `Onizleme/18_zaman_tablosu.png`, `Onizleme/19_sonuc_ekrani.png`.
- [x] **Kayakçı:** tulum daha mat (parlaklık 0,6 → 0,42; plastik yansıması gitti), botlar 0,72. Uyluklar yarışçı oranında kalınlaştı (üstte 9 cm yarıçap, önde kas çıkıntısı).
- [x] **Kar püskürtmesi gri duman gibi değil:** parçacık malzemesi ışıksız ve rengi sabit olduğu için püskürtme güneşteki kardan yarı yarıya karanlık kalıyor, gri duman gibi görünüyordu. Parlaklık artık sahnenin güneş ve ortam ışığından her karede hesaplanıyor (karın ~%90'ı; kamera güneşe bakarken ileri saçılmayla daha parlak). Kapalı ve karlı havada kendiliğinden sönükleşiyor. Tanelerin bir kısmı kendi gölgesinde (daha koyu ve mavimsi): tek düze beyaz püskürtme beyaz karın üstünde kayboluyordu, karışım hacim veriyor. Toz bulutu daha küçük, saydam ve kısa ömürlü (duman izi bırakmıyor). Önizleme: `Onizleme/25_kar_puskurtmesi.png`.
- [x] **Kayalık zirveler daha gerçekçi:** ana arazinin üst yamaçlarında kaya açık gri, yumuşak kenarlı lekeler ve geniş dalgalı kar bantları hâlindeydi (kamuflaj ya da zebra deseni gibi). Şimdi: kaya maskesi keskin kenarlı (eşik ~8 m'lik gürültüyle kırılıyor, yarı karışık gri bölgeler yok), kaya biraz daha koyu ve sıcak tonlu, kaya içindeki tabaka bantları zayıf (renk çeşitliliğini iri kaya kabartması veriyor), tabaka çıkıntılarındaki kar ince çizgiler hâlinde ve daha az yerde. Kaya mat: pürüzsüzlük renk dokusunun alfasından okunuyor (kar 0,3, kaya 0,075), yatık bakışta gümüşi parlamıyor. Önce/sonra: `Onizleme/24_kayalik_zirveler.png`.
- [x] **Uzak dağlarda yükseklik pusu (`Shaders/UzakDag.shader`):** Unity'nin üstel sisi yükseklik tanımadığı için 8 km'deki zirveler %70'in üstünde sise gömülüp soluk ve tek düze görünüyordu. Uzak halka artık kendi shader'ıyla çiziliyor: pus ~1,2 km ölçek yüksekliğiyle inceliyor (zirveler keskin, etekler puslu). Ana arazinin sınırında Unity sisiyle aynı değerden başladığı için dikiş yok; sis yoğunluğu ve rengi Unity'den okunduğu için kapalı ve karlı havada da doğru çalışıyor. SSAO için derinlik ve normal geçişleri var. Ayrıca uzak sıradağ gürültüsünde ızgaraya sığmayan ince oktavlar söndürüldü, halka dokusu 1024'ten 2048 piksele (~11 m/piksel) çıktı. Halka dokusunda tabaka deseni söndürüldü (uzaktan dalgalı ahşap damarı gibiydi; yerine iri kaya kabartması renk veriyor) ve kaya eğim eşiği 24–36°'den 32–46°'ye çıktı: zirvelerin çoğu karlı, yalnız en dik duvarlar kaya. Güneş vadinin ucunda olduğu için aşağı bakınca zirveler ters ışıkta, mavi-beyaz gölgeli kar olarak görünüyor. Önce/sonra: `Onizleme/23_uzak_daglar_pus.png`.
- [x] **Kodla çizilen gökyüzü (`Shaders/Gokyuzu.shader`):** 4096 piksellik panorama dokusunun yerine her pikselde hesaplanan gökyüzü. Bulutlar ekran çözünürlüğünde keskin; 6 oktav gürültüyle kenarlarda ince ayrıntı, iki ölçekte güneş tarafı gölgelemesiyle kabarık (karnabahar) iç yapı, kalın çekirdekler koyu, güneşe yakın ince kenarlarda gümüş ışık. Güneş diski HDR (bloom'a girer, bulut arkasında söner). Bulutlar rüzgârla çok yavaş kayıyor. Uzakta ince oktavlar sönüyor: ufukta titreme yok. Shader bulunamazsa eski panorama yedek olarak kullanılıyor. Önizleme: `Onizleme/22_gokyuzu.png`.
- [x] **Kayakçı görünümü:** kariyerde karakter yaratmada seçilen ten rengi gözlüğün altındaki yüze, saç stili ve rengi kaskın altından enseye uygulanıyor (kısa, orta, uzun, kıvırcık; kazınmışta saç yok). Hızlı yarışta varsayılan buğday ten, kısa kahverengi saç. Saç başın alt nesnesi olduğu için hayalet ve tekrar kopyalarında da görünür (`SkierAppearance.cs`). `face` alanı şimdilik kullanılmıyor: yüzün çoğu gözlükle kapalı. Önizleme: `Onizleme/21_kayakci_gorunumu.png`.
- [x] **Pist görevlileri:** ağların dışında kapı hakemleri (her 4 kapıda bir, turuncu mont, kayakları yamaca çapraz), 4 antrenör grubu (2–3 kişi, biri kamerayla çekiyor) ve 2 TV kamera kulesi (iskele, korkuluk, kameraman, sehpalı kamera). Tek mesh, bitiş alanının malzemeleriyle (`EnvironmentBuilder.BuildCourseCrew`). Önizleme: `Onizleme/20_pist_gorevlileri.png`.
- [x] **Önizleme aracı düzeltmesi:** önizleme görüntüleri 8 bitlik bir hedefe alındığı için URP her şeyi tonlamadan önce 1'e kırpıyordu. Önceki önizlemelerde kar bu yüzden düz gri-beyaz görünüyordu ve bloom hiç oluşmuyordu. Önizleme artık HDR. Oyunun kendisi ekrana zaten HDR çiziyordu; oyunda bir değişiklik gerekmedi.
- [x] Her adımdan sonra önizleme kopyasında görüntü alındı. Derleme kontrolü temiz (43 dosya), mantık testleri 111/111.
- Gece sonunda alınan önizleme görüntüleri: `Onizleme/` klasörü.

## 2026-12-22 — kullanıcı istekleri

- [x] **Kaçırılan kapı = zaman cezası:** kapı kaçırınca manş artık bitmiyor (DNF değil). Her kaçırılan kapı süreye **+2,0 s** ekliyor: ekranda "N. kapı kaçırıldı: +2,0 s" mesajı çıkıyor, sayacın yanında toplam ceza görünüyor. Ara zamanlar, LED tabela, bitiş süresi, sıralama ve kariyer puanı cezalı süreyle hesaplanıyor. Manş sonu ve yarış sonu ekranları kaç kapı kaçırıldığını ve cezayı yazıyor. Ağır düşüş hâlâ DNF. Ceza miktarı RaceManager'daki `gateMissPenalty` alanından değiştirilebilir. 2 s seçildi: bir kapıyı atlayıp düz gitmek kabaca 0,3–0,8 s kazandırır, kestirme işe yaramaz ama tek hata yarışı bitirmez.
- [x] **AI süreleri oyuncu sürelerine göre ayarlandı (2. tur):** ilk ayar (Kolay 1,46) en iyi manşın 65,3 s'ye göreydi. Yeni yarışında manşların 70,08 s (68,08 + 1 kapı cezası 2,0 s) ve 70,09 s; diğer manşın 72,1 s. Tipik manşın ~70 s = referansın (44,5 s) ~1,57 katı. Yeni çarpanlar: Çaylak 1,76 · **Kolay 1,57** · Normal 1,35 · Zor 1,16 · Gerçekçi 1,00 (ilk hâli 1,40 / 1,15 / 1,08 / 1,03 / 1,00). 30 kişilik alanla 3000 yarış simülasyonu, iki manş toplamı, Kolay: kazanan ortalama 69,8 s/manş; 2×70 s ortalama **2. sıra** (1–4), 2×69 s birinci, 2×71 s ~11., 2×72 s ~20. Normal'de kazanan ~60 s, Zor'da ~52 s. Kariyerdeki arka plan simülasyonu bu çarpandan etkilenmiyor (yalnız oynadığın yarış).
- [x] **Hızlı yarış zorluğu hatırlanıyor:** son yarışın Normal'de koşuldu, çünkü zorluk her Play'de sahnedeki varsayılana (Normal) dönüyordu. Artık Z ile seçilen zorluk kaydediliyor; ilk açılışta varsayılan **Kolay**. Yeni kariyer ekranında da varsayılan Kolay.

- [x] **Zorluk adımları 5 s:** 10 s'lik adımlar arada karşılıksız beceri aralıkları bırakıyordu. Seviyeler artık eşit adımlı, her adım referansın %11,46'sı (44,5 s'lik test pistinde ~5,1 s). İki yeni seviye eklendi: **Çok Zor** ve **Uzman**. Manş başına kazanan süresi (simülasyon): Çaylak ~75 s · **Kolay ~70 s** · Normal ~65 s · Zor ~60 s · Çok Zor ~55 s · Uzman ~50 s · Gerçekçi ~44,5 s. İki manş ~70 s Kolay'da ortalama 2.; ~65 s Normal'de ortalama 2. Eski kariyer kayıtlarının zorluk değerleri aynı adla geçerli. Hızlı yarışta Z ile 7 seviye arasında dönülür; yeni kariyer ekranında da 7 seviye var.
- [x] **Kapı teması belirgin:** önceden yalnız panel ~10–20° yatıyordu. Ses direğe 0,55 m'den yakın geçişte, panel 0,9 m'ye kadar tetikleniyordu; temasların bir kısmı sessiz kalıyordu. Artık tek bir temas olayı var, hepsi aynı anda tepki veriyor:
  - **Panel:** hıza ve yakınlığa göre ~30–70° yatıyor, bez dikey eksende savrulup çırpınarak duruluyor.
  - **Ses:** boğuk gövde darbesi, plastik bez şaplaması ve panel sallanırken kısa çırpınma.
  - **Kar:** panelin üstündeki kar çarpmayla savruluyor.
  - **Kamera:** ~0,15 s'lik kısa sarsıntı ve hafif yuvarlanma.
  - **Kayakçı:** kapıya yakın geçecekse direğin yanındaki el ~0,4 s önceden öne/omuz hizasına kalkıyor (paneli ön kolla itme), temasta panele vuruyor.
  - **Ekran:** kapı sayacı kısa bir an turuncuya dönüyor, değilen panelin üstünde "TEMAS" yükseliyor (direğin kendisine çarpınca "DİREK").
  - **Analiz:** manş sonu analizinde "Kapı teması: N / 28".
  - **Hız:** temas küçük bir hız kaybı veriyor: hafif sürtünmede %0,2, direğe tam çarpmada ~%1. Manş başına toplam etki tahminen ~0,1–0,3 s; `GateFlex.speedLoss` ile ayarlanabilir.
  - Önizleme: `Onizleme/26_kapi_temasi.png` (üstte oyun kamerası: yaklaşma / temas, altta yandan ve önden temas). Ses, sarsıntı ve ekran işareti oyunda denenmeli. **Pist yeniden kurulmalı (Ctrl+Alt+T):** panel ayarları sahnedeki kapılarda saklanıyor.

## 2026-12-22 — M3: parkurlar

Parkurlar `Assets/Scripts/Track/TrackCatalog.cs` içinde tanımlı: eğim profili, bölüm bölüm kapı aralığı ve dönüş genişliği, geciktirme kapıları, pist genişliği, kar koşulu, hava eğilimi, orman yoğunluğu, gece. **BuyukSlalom → Parkurlar: Tümünü Kur** her biri için pist dosyasını (`Assets/Tracks`) ve sahneyi (`Assets/Scenes/Parkurlar`) üretir, Build Settings'e ekler. Mekan adları kurgusal.

| Parkur | Uzunluk / düşüş | Karakter | Referans (klasik / gerçekçi) |
|---|---|---|---|
| Akyamaç · Açılış Pisti | 820 m / 234 m, 26 kapı | Orta eğim (13–19°), düzenli ritim | 41,1 / 43,6 s |
| Buzkaya · Buz Duvarı | 900 m / 356 m, 29 kapı | 27–28°'lik buzlu duvar; kar tutuşu %90, sürtünme %85; parlak, mavimsi pist | 46,4 / 59,0 s |
| Çamlıgeçit · Orman Koridoru | 860 m / 264 m, 28 kapı | 34 m dar pist, sık orman, dalgalı eğim, düzensiz aralıklar; sık kapalı hava | 40,9 / 44,9 s |
| Ovalıtepe · Uzun Düzlük | 1100 m / 252 m, 32 kapı | 400 m'lik 8–9° orta bölüm, açık kapılar | 55,2 / 58,1 s |
| Kırıksırt · Kırık Eğim | 900 m / 285 m, 28 kapı | 12 m'de 10°'yi aşan eğim kırılmaları, kırılma ardında kör kapılar; seyrek orman | 44,4 / 52,0 s |
| Ayışığı · Gece Yarışı | 820 m / 266 m, 29 kapı | Gece, projektörler; sert hızlı kar; sık ritim | 41,8 / 52,0 s |
| Rüzgârtepe · Rüzgârlı Zirve | 950 m / 282 m, 29 kapı | Ağaç sınırının üstü, açık yamaç; yumuşak kar (sürtünme +%8); sık kar yağışı; değişken ritim | 47,4 / 54,8 s |
| Büyükzirve · Final Pisti | 1250 m / 416 m, 39 kapı | Hepsinin karışımı: dik giriş, düzlük, ikinci duvar, dalgalı bitiş | 57,5 / 71,8 s |
| Gökyayla · Yayla Pisti | 620 m / 140 m, 20 kapı | Bölgesel: kısa, yumuşak | 36,1 / 34,6 s |
| Kayınbelen · Kayın Tepe | 660 m / 151 m, 21 kapı | Bölgesel: ormanlık, hafif dalgalı | 37,5 / 36,8 s |
| Karlıbayır · Kuzey Yamacı | 700 m / 182 m, 22 kapı | Bölgesel: sert kar, ortada 19°'lik bölüm | 37,3 / 37,9 s |

- **Referans süreler:** 2026-12-22 akşamı yeniden ölçüldü, aşağıdaki "Rakip süreleri" bölümüne bak. Tablodaki değerler yeni süreler.
- **Kar koşulu fiziğe bağlı:** `snowGrip` carving yarıçapını, kenar tutuşunu ve kayma sınırını, `snowFriction` kar sürtünmesini ölçekler. Bot da aynı koşulla ölçer.
- **Kariyer takvimi:** bölgesel lig 3 bölgesel parkuru döndürür; Kıta Kupası 8 farklı parkur; Dünya Kupası 9 yarış (Buz Duvarı iki kez), son yarış her zaman Final Pisti. Sezon ekranında her yarışın altında parkur adı. Sahnesi kurulmamış parkur test pistinde koşulur. Eski kayıtlar yeni takvimi bir sonraki sezonda alır.
- **Hızlı yarış:** ana menüde `<` `>` ile parkur seçimi (yalnız sahnesi kurulmuş parkurlar), seçim hatırlanır. Altında parkurun kısa tanımı.
- **Hava:** kariyer yarışlarında parkurun hava eğilimi yarışların ~%55'inde geçerli (Orman Koridoru kapalı, Rüzgârlı Zirve kar).
- **Gece:** ay ışığı (0,13), lacivert yıldızlı gökyüzü ve ay diski, koyu pus. Pistin iki yanında şaşırtmalı 21 m'lik projektör direkleri (44 m aralık, toplam ~44 spot ışık, gölgesiz), lambalar bloom'da parlıyor. Gece için ayrı efekt profili (daha güçlü bloom, mavi gölgeler). Gecede kapalı hava ve kar yalnız ay ışığını kısar ve pusu artırır; hava adları "Açık gece / Bulutlu gece". Kar püskürtmesi projektör ışığında parlıyor.
- **Manzara:** her parkurun orman yerleşimi ve uzak sırt gürültüsü kendi tohumuyla; orman yoğunluğu parkura göre (koridorda ağaçlar ağın hemen arkasında).
- **Ctrl+Alt+T** artık açık sahnenin parkurunu yeniden kurar (parkur sahnesinde test pistini kurmaz). Menü adı: **BuyukSlalom → Pisti Kur (açık sahne)**.
- **Düzeltme:** efekt profili her kurulumda silinip yeniden yaratılıyordu; birden çok sahne kurulunca önceki sahnelerin profil bağlantısı kopardı. Artık dosya korunup içi yeniden yazılıyor.
- Önizleme: `Onizleme/27_parkurlar.png` (Orman Koridoru, Rüzgârlı Zirve, Kayın Tepe, Gece Yarışı; pist üstünden), `Onizleme/28_gece_yarisi.png` (gece: bitişten, start, havadan, pistten).

### Gece çalışması (M3 devamı)

- **Parkura özel vadi biçimi:** pist dosyasında iki yeni ayar. `valleyWalls`: vadi duvarlarının yüksekliği. `ridgeRoughness`: yamaçlardaki sırt ve kaya pürüzü. Yalnız pist bölgesinin (±110 m) dışını değiştiriyor: çarpışma zemini, fizik ve referans süreler aynı kaldı.
  - Buz Duvarı: derin, kayalık boğaz (1,4 / 1,45).
  - Final Pisti: yüksek duvarlar (1,25 / 1,15).
  - Kırık Eğim: sivri sırtlar (1,15 / 1,3).
  - Orman Koridoru: yumuşak tepeler (0,8 / 0,75).
  - Uzun Düzlük: geniş vadi (0,55 / 0,8).
  - Rüzgârlı Zirve: alçak duvarlı açık zirve (0,4 / 0,6).
  - Bölgesel parkurlar: alçak, yumuşak tepeler.
  - Diğerleri varsayılan.
- **Gece parkuru:** uzak dağ gölgeleri güneşe değil aya göre pişiriliyor.
- **Düzeltme (tüm pistler):** arazi artık çift yüzlü gölge düşürüyor. Derin vadide, güneşe bakan yamaç gölge kademesinin dışında kalınca pistin üstüne keskin kenarlı bir ışık lekesi düşüyordu (Buz Duvarı'nda bitişten yukarı bakınca). Test pistinin görünümü değişmez; gölge maliyeti biraz artabilir.
- Önizleme: `Onizleme/29_vadi_bicimleri.png` (bitişten yukarı: Buz Duvarı, Final Pisti, Rüzgârlı Zirve, Gece Yarışı).

## 2026-12-22 — Menü yenilendi (M4 başlangıcı)

- **Arka plan:** her parkurdan oyun içinde çekilmiş bir görsel (`Assets/Resources/MenuArka/{parkur}.jpg`, 2560x1440). Görseller kapıdan dönen bir kayakçıyı yokuş yukarı bakan alçak bir kameradan gösteriyor: arkada parkur, kapılar, dağlar ve gökyüzü var. Ana menüde seçili hızlı yarış parkurunun, sezon ekranında sıradaki yarışın görseli görünüyor. Görsel değişince yumuşak geçiş yapıyor, arka plan da çok yavaş yakınlaşıp uzaklaşıyor. Görseller yeniden çekilebilir: önizleme kopyasındaki `menu_arka` modu.
- **Okunurluk:** paneller "buzlu cam": arka planın bulanık kopyası ve üstünde koyu yarı saydam bir katman. Bu sayede panel içindeki yazı görselin üstünde de okunuyor. Ana menüde sol taraf soldan sağa koyulaşan bir gölgeyle kararıyor. Yazılar gölgeli. Yazı tipi Windows'un Bahnschrift (başlıklar) ve Segoe UI (metin) yazı tipleri. Düğmeler koyu ve yarı saydam; üstüne gelince kırmızı oluyor, ana eylemler kırmızı.
- **Ekranlar:** ana menü (sol sütun ve hızlı yarış kartı: parkur adı, yeri, uzunluğu, karakteri, `<` `>`, "Yarışa başla"), yeni kariyer, sezon ekranı (takvim ve puan tablosu, sıradaki yarış vurgulu, oyuncu satırı altın renkte), sezon sonu.
- **Menü müziği:** `Assets/Resources/MenuMuzik` klasörüne bırakılan şarkılar (mp3/ogg/wav) karışık sırayla, aralarında 3 sn geçişle çalıyor. Yarışa geçerken müzik sahne yüklenirken sürüyor, yarış açılınca kısılıp duruyor. Menüye dönünce listede kalınan yerden devam ediyor. Sağ altta şarkı adı, ses düzeyi, "Sonraki" ve "Kapat" var; **M** müziği açıp kapatıyor. Ses düzeyi ve açık/kapalı tercihi saklanıyor. Şarkılar belleğe tamamen yüklenmeden akışla çalınıyor (içe aktarma ayarı otomatik).
- Yeni dosyalar: `Scripts/Career/MenuBackdrop.cs`, `MenuTheme.cs`, `MenuMusic.cs`, `Editor/MenuAssetImport.cs`.
- Doğrulama: önizleme kopyasından yalnız menüyü içeren küçük bir oynatıcı kurulup ekranlar otomatik çekildi (ana menü gündüz ve gece, yeni kariyer, sezon ekranı, sezon sonu; deneme sesiyle müzik paneli). Görüntü: `Onizleme/30_menu.jpg`.

## 2026-12-22 — M4: gelişim, dolap ve yeni ekran düzeni

- **Yetenekler:** yarışlardan XP gelir (birincilik 120, temiz iniş +15; üst liglerde daha çok). İlk puan 100 XP, her puan bir öncekinden 10 XP pahalı. Beş yetenek, her biri en çok 10. Seviye 0 bugünkü fizik: hızlı yarış ve zorluk ayarı değişmedi.
  - Bot ölçümü (Klasik, tavandaki yeteneklerin etkisi): Yayla %3,7, Uzun Düzlük %5,4 daha hızlı. Ölçümden sonra Aerodinamik %20'den %16'ya indirildi, tavan etkisi bir miktar daha düşük. Denge ve Zihinsel botla ölçülemiyor (bot denge hatası yapmıyor).
  - Zihinsel: 2. manşta ilk 10'da start alan oyuncunun denge göstergesi %12–35 daha hızlı dolar; yetenek bunu azaltır.
- **Antrenman kampı:** parayla 120 XP, sezonda en çok 2.
- **Sponsorlar:** sezon başında 4 teklif, en çok 2 anlaşma. İmza parası hemen, ödül hedef tutunca gelir. En pahalı teklif ligin özel eşyasını da verir. Markalar kurgusal.
- **Dolap:** 11 tulum, 8 kask, 6 gözlük (başlangıç, satın alınan, sponsordan ve şampiyonluktan gelen). Desenler çalışırken çiziliyor, sahneleri yeniden kurmak gerekmiyor. Menüdeki döner kayakçı `Resources/MenuKayakci.prefab`; proje açılınca kendiliğinden üretiliyor.
- **Ekran düzeni:** menü ve yarış ekranları baştan yazıldı. Basılı start listesi gibi: beyaz zemin, sütunlar, düz cümleler. Tek vurgu, seçili satırın kırmızı ya da mavi kapı paneline dönüşmesi. Parkur sayfasında gerçek veriden çizilen eğim kesiti ve kapı planı var. Klavye (oklar, Enter, ESC) ve gamepad ile de gezilir. Yukarıdaki "buzlu cam" paneller kalktı.
- **Düzeltilen hata, 2. manş listesi:** ikinci manşa en hızlı 30 yerine en yavaş 30 sporcu kalıyordu. 41 kişilik kariyer yarışlarında ilk manşın liderleri düşüyordu; 30 kişilik hızlı yarış etkilenmiyordu. Kural artık `Core/RaceRules.cs` içinde ve testli. İlk 30'a giremeyen oyuncu 2. manşa kalmıyor (GDD 3.1).
- Eski kariyer kayıtları açılırken tamamlanıyor (sıfır yetenek, 500 €, yeni teklifler).
- Doğrulama: 204 mantık testi; menüde 15 tıklama ve ok/Enter denemesi; önizleme oynatıcısında yetenekli ve özel tulumlu bir kariyer yarışı (iki manş, sonuç, menüye dönüş). Gamepad denenmedi. Görüntüler: `Onizleme/31_menu.jpg`, `Onizleme/32_yaris_ekranlari.jpg`.
- Yeni dosyalar: `Core/RaceRules.cs`, `Core/Career/PlayerProgress.cs`, `Sponsors.cs`, `Cosmetics.cs`, `Skier/SkierCosmetics.cs`, `Career/TrackSketch.cs`, `Career/SkierPreview.cs`, `Race/RaceHud.cs`, `Editor/MenuSkierBuilder.cs`.

## 2026-12-22 — Rakip süreleri yeniden ölçüldü

Kullanıcının isteği: "Yeniden ölçer misin".

Eski bot bütün kapılarda aynı ayarı kullanıyordu. Klasik fizikte en hızlı sürüş "kapıya yönelme", ama bu ayarla dört pisti (test, Buz Duvarı, Rüzgârlı Zirve, Final) bitiremiyor, oralara %7–12 daha yavaş olan "hat izleme" süresi yazılıyordu. Ölçeğin dayandığı test pisti de bunlardan biriydi.

- Yeni arama (`Editor/LineSearch.cs`) her kapı için ayrı hat bulur: kapı kapı ilerleyen ışın araması, sabit ayarlı adaylar ve en iyilerin cilalanması. İki bağımsız arama arasındaki fark 24 ölçümün hepsinde en çok %1,5. Panel teması oyundaki gibi hız kaybettirir, direğe çarpan geçiş sayılmaz.
- Bot test pistinde klasik modelde 42,4 s, gerçekçi modelde 52,3 s iniyor. Diğer parkurlar 44,5/42,4 ve 54,4/52,3 ile ölçeklenir.
- **Kolay artık botun katı değil.** Oyuncunun kayıtlı inişleri (Yayla, Kayın Tepe, Kuzey Yamacı, Kırık Eğim, Gece Yarışı) eğimden neredeyse bağımsız bir ritim gösterdi: kapı başına ~2,2 s. Botun süresini sabit 1,573 ile çarpmak, yumuşak pistlerde rakipleri fazla yavaş, sık kapılı pistlerde fazla hızlı yapıyordu. Kolay kazananı artık kapı dizilişinden hesaplanan ritim süresinin 1,1 katı (`TrackLayout.EasyTime`); test pisti ayarlandığı 70 s'de kaldı. Aradaki seviyeler Kolay ile en zor arasında eşit dağılır.

| Parkur | Kolay eski → yeni | Bir seviye farkı | Oyuncunun ortalaması |
|---|---|---|---|
| Test Pisti | 70,0 → 70,0 s | 5,1 s | 67,4 s |
| Açılış Pisti | 60,1 → 62,9 s | 4,4 s | |
| Buz Duvarı | 75,7 → 69,8 s | 4,7 s | |
| Orman Koridoru | 61,7 → 66,0 s | 5,0 s | |
| Uzun Düzlük | 80,5 → 79,3 s | 4,8 s | |
| Kırık Eğim | 67,2 → 68,3 s | 4,8 s | 66,3 s |
| Gece Yarışı | 63,9 → 66,9 s | 5,0 s | 65,9 s |
| Rüzgârlı Zirve | 74,1 → 70,9 s | 4,7 s | |
| Final Pisti | 92,5 → 93,7 s | 7,2 s | |
| Yayla Pisti | 51,8 → 48,6 s | 2,5 s | 43,7 s |
| Kayın Tepe | 54,1 → 51,3 s | 2,8 s | 47,9 s |
| Kuzey Yamacı | 54,1 → 54,3 s | 3,4 s | 55,6 s |

- 30 kişilik alanda oyuncunun gerçek süreleriyle Kolay'daki ortalama sırası (3000 yarış): Gece Yarışı 20 → 1, Kırık Eğim 11 → 2, Kuzey Yamacı 18 → 15 (ilk manşta iki kapı kaçmıştı). Yayla ve Kayın Tepe'de Normal'de bile 1.; Zor'da Yayla'da ortalama 3., Kayın Tepe'de 25.
- Ritim, oyuncunun inmediği parkurlarda tahmin. En belirsizi Buz Duvarı: 28 derecelik buzda ritim yavaşlayabilir. Oynanınca `easyTime` alanıyla düzeltilir.
- Sahneleri yeniden kurmak gerekmez; süreler pist dosyalarında (`Assets/Tracks`).
- Hızlı ölçüm programı: `Tests~/BotOlcum` (`dotnet run -c Release -- klasik` ya da `gercekci`). Unity açmadan, oyunun kendi fizik koduyla 11 parkuru 1–1,5 dakikada ölçer. Bulduğu hatlar (11 parkur, iki fizik modeli, 22 hat) Unity'nin çarpışma zemininde de inildi. 16'sı ilk inişte en çok 0,05 s farkla bitti. 6'sı ilk inişte bir kapıyı kaçırdı (5'i 4 cm'den az, Final'in gerçekçi modeli 69 cm), kısa bir düzeltmeyle hepsi bitirdi: fark en çok 0,04 s, Final'de 0,27 s. Test pisti bu karşılaştırmada yoktu. Unity içindeki tam arama ise bitirilmedi: en kısa parkur 3 dakikada sonuç vermeyince durduruldu.

## 2026-12-22 — Her parkura kendi merkezi

Start ve bitiş alanları bütün parkurlarda aynıydı. Artık her parkurun kendi kayak merkezi var: start binası, bitiş kemeri, tribün, lift, köy ve iki renk. Hepsi `Editor/Graphics/Venue.cs` içindeki tabloda, tek satırla değişir. Adlar kurgusal, logo yok.

| Parkur | Start | Bitiş kemeri | Tribün | Lift | Vadide |
|---|---|---|---|---|---|
| Açılış Pisti | Dağ evi | Kiriş | İki yanda | Telesiyej | Kasaba, saat kulesi |
| Buz Duvarı | Cam ve çelik | İki kule | Tek yanda, yüksek | Gondol | Oteller |
| Orman Koridoru | Ahşap kulübe | Tomruk kapı | Alçak | Yok | Köy |
| Uzun Düzlük | Çadırlar | Çelik kafes | İki yanda | Telesiyej | Kasaba, saat kulesi |
| Kırık Eğim | Taş kulübe | İki kule | Tek yanda, yüksek | Telesiyej | Yayla evleri |
| Gece Yarışı | Cam ve çelik, ışıklı | Çelik kafes | At nalı, çatılı | Gondol, ışıklı | Oteller, ışıklı pencereler |
| Rüzgârlı Zirve | Taş kulübe, rüzgâr tulumu | Kiriş | Alçak | Telesiyej | Boş vadi |
| Final Pisti | Dağ evi | Çelik kafes | At nalı, çatılı | Gondol | Kasaba, saat kulesi |
| Yayla Pisti | Çadırlar | Şişme kemer | Yok, seyirci ağ kenarında | Teleski | Yayla evleri |
| Kayın Tepe | Ahşap kulübe | Tomruk kapı | Yok | Teleski | Köy |
| Kuzey Yamacı | Taş kulübe | Şişme kemer | Alçak | Telesiyej | Yayla evleri |

- Liftler hareket ediyor (`Effects/LiftLine.cs`): koltuklar, kabinler ve teleskiyle çekilen kayakçılar. Direkler halat her yerde kardan yeterince yüksek kalacak şekilde uzatılıyor; ağaçlar lift hattını ve evlerin yerini boş bırakıyor.
- Start ve bitiş pankartlarında merkezin adı yazıyor. Startta hakem, zaman görevlisi, antrenörler ve sırasını bekleyen yarışçılar var. Şişme ve tomruk kemerli parkurlarda zaman tablosu bitişin hemen ardında, sağda.
- Uzak dağlardaki sivri koni kalktı. Tek bir ızgara köşesi komşularından 350–500 m yukarı fırlıyordu; şimdi en çok ~150 m. Sıradağlar yeniden çizildi (`TerrainShape.FarMountains`).
- Görevlilerin yüzünün önünde duran siyah kutu düzeltildi (yalnız kamerayla çekende olmalıydı).
- Üretilen örgüler parkur başına tek ikili dosyada (`Generated/{parkur}_Orguler.asset`), köşe verisi sıkıştırılmış. `Generated` klasörü 11 parkur ve test pistiyle 3,0 GB'den 1,3 GB'ye indi (önizleme kopyasında ölçüldü). Bir sahne kaydedilince o parkurun eski dosyaları kendiliğinden silinir; başka bir sahne hâlâ kullanıyorsa kalır.
- Kare süresi (1080p, RTX 4050 Laptop, batch mod): yeni yapılar 0–1,5 ms ekliyor, toplam 7–13 ms (en ağırı Orman Koridoru'nun ortası).
- Doğrulama: 11 parkur önizleme kopyasında hatasız kuruldu ve her birinin start, bitiş ve vadi görüntülerine bakıldı; oynatıcı derlemesinde Yayla'da iki manşlık kariyer yarışı baştan sona koşuldu (hata yok); 204 çekirdek testi geçiyor. Test pisti de aynı kopyada kuruldu ve kaydedildi, eksik örgü yok.
- Menü arka planları yeni parkurlarla yeniden çekildi (`Resources/MenuArka`); liftler görünüyor.
- Görüntüler: `Onizleme/33_merkezler.jpg`.

## 2026-12-22 — Bitişte hoparlör müziği ve paket (1.0.0)

Bitişe yaklaşırken çalan, kodla üretilmiş inek çanları kalktı. Yerine `Resources/MenuMuzik` klasöründeki şarkılar bitiş alanının hoparlörlerinden çalıyor (`Effects/FinishMusic.cs`).

- Açık hava etkisi `Core/OutdoorSpeaker.cs` içinde: bas kesilir, orta tizler öne çıkar, uzaktayken tizler kaybolur ve ses rüzgârla dalgalanır, tribünden ve vadinin yamaçlarından yankılar gelir. Şarkıların ses düzeyleri çok farklı (−23 ile −7,6 LUFS); hepsi aynı düzeye çekilir.
- Müzik bitişe ~450 m kala belli belirsiz başlar. Yayla'da gerçek hızda ölçülen düzey: 250 m'de −33 dB, 100 m'de −24 dB, bitişte −17 dB (rüzgâr ve kapı sesleri ~−24 dB).
- Şarkı yarışla birlikte akar, ikinci manşta ve sonuç tablosunda baştan başlamaz. Menüdeki müzik düzeyi ve "Sustur" burada da geçerli; **M** hepsini kapatır. Klasöre yeni şarkı bırakmak yeterli. Sahne kurulumu gerekmez.
- **Paket:** `Paket/BuyukSlalom/BuyukSlalom.exe` (Unity gerekmez, ~970 MB, menü + 11 parkur + test pisti). Yeniden paketlemek için **BuyukSlalom → Oyunu Paketle (Windows)** (`Editor/GamePackager.cs`). Test pisti eski biçimdeyse paketten önce kendiliğinden yenilenir.
- Paket, editörle aynı kayıt klasörünü kullanır: kariyer ve hayaletler kaldığı yerden sürer. Bu yüzden şirket ve ürün adı değiştirilmemeli.
- Pakette kare hızı ekranın yenileme hızına bağlı, iniş sırasında fare imleci gizli, oyunun kendi simgesi var, Unity açılış ekranı kapalı.
- Doğrulama: aynı koddan kurulan deneme paketinde 13 sahnenin hepsi hatasız açıldı, bitişte 143–144 kare/s (ekranın sınırı), her parkurda müzik duyuldu; kariyer kaydının kopyası sorunsuz yüklendi. 210 çekirdek testi geçiyor.
- Pakette gerçek sporcu adı yok (kadro verisi hiç eklenmedi), başkalarına ait şarkılar var. Kullanıcı paketi arkadaşlarıyla oynamaları için olduğu gibi paylaşacak.

## Kullanıcının yapması gerekenler (sırayla)

Oynamak için `Paket/BuyukSlalom/BuyukSlalom.exe` yeterli. Aşağıdakiler yalnız Unity içinde çalışırken gerekir.

1. Unity'ye geç, derlemenin bitmesini bekle. Console'da kırmızı hata varsa Claude'a ilet.
2. **Parkurlar:** menüden **BuyukSlalom → Parkurlar: Tümünü Kur** (11 sahne, toplam ~7–8 dk; sahneler kendiliğinden kaydedilir ve Build Settings'e eklenir; diskte ~1,3 GB üretilmiş dosya). Yeni start ve bitiş alanlarıyla 2026-12-22'de yeniden çalıştırıldı. Test pisti için TestTrack sahnesini aç, **Ctrl+Alt+T**, **Ctrl+S** (projede hâlâ eski biçimde; pakette yenisi var).
   Eski not: TestTrack sahnesindeyken sahneye tıkla, **Ctrl+Alt+T** ile pisti yeniden kur, **Ctrl+S** ile kaydet. Yeni grafikler, kapı esnemesi ve ses ancak bu adımdan sonra görünür. Kurulum artık ~35–40 s sürüyor: büyük arazi dokuları, uzak dağ halkası (2048 px) ve izler üretiliyor. Dokuları sıfırdan üretmek için: **BuyukSlalom → Grafik: Dokuları Yeniden Üret ve Pisti Kur**.
   **Not (2026-12-22):** Parkurlar zaten kuruldu (11 sahne Assets/Scenes/Parkurlar'da, Build Settings'te). Test pistinin gelmesinin sebebi: Play her zaman açık sahneyi oynatır ve kurulum eskiden önceki sahneyi (test pisti) geri açıyordu. Artık kurulumdan sonra kariyer menüsü açılıyor. Yeni pencere **BuyukSlalom → Parkur Seç (aç veya oyna)**: her parkuru tek tıkla açar ya da doğrudan oynatır. Hızlı yarışın varsayılanı artık Açılış Pisti (test pisti listenin sonunda).
3. Hızlı yarış: Play → birkaç manş in. Start ekranında: **Z** zorluk, **F** fizik modeli, **L** hava, **G** hayalet, **K** parkur keşfi. Yarışta: **C** kamera, **M** ses, **V** gamepad titreşimi. Manş sonunda: **T** tekrar.
4. Kariyer: **BuyukSlalom → Parkur Seç** penceresinde "Kariyer menüsü" → **Oyna** (ya da `Assets/Scenes/KariyerMenu` sahnesini açıp Play). Menü müziği için şarkıları `Assets/Resources/MenuMuzik` klasörüne bırak (2026-12-22: yedi şarkı var; bitişteki hoparlörler de bunları çalar).
5. İsteğe bağlı: iki fizik modelini de dene; hangisinin daha iyi hissettirdiğini söyle (soru 7).

## Bilinen sınırlamalar

- Kariyer, gerçek kadro verisi olmadan çalışıyor: Dünya Kupası'nda yer tutucu "Rakip 01…" sporcular var.
- Parkur sahneleri kurulmadan (Parkurlar: Tümünü Kur) takvim yarışları test pistinde koşulur.
- Köy evleri, liftler ve tribünler yalnız görüntü; çarpışmaları yok (ağların dışındalar).
- Atlama yok: kayakçı hep yere basıyor (hava fiziği yok). Kırık Eğim'deki kırılmalar yere basarak geçiliyor.
- Parkur başına ~110 MB üretilmiş dosya (örgüler ~75 MB, arazi ve dağ dokuları ~35 MB).
- Görünüm seçimlerinden ten ve saç modele yansıyor; `face` (yüz) seçimi henüz kullanılmıyor (yüzün çoğu gözlükle kapalı).
- Antrenman mini görevleri (GDD 5.6, isteğe bağlı) yok; yerini parayla gidilen kamp tutuyor.
- Grafik: bitişten yukarı bakınca start arkasındaki dağın sırtları hâlâ biraz köşeli (arazi ızgarası uzakta 60 m'den 40 m'ye sıklaştırıldı). Oyun kamerası aşağı baktığı için nadiren görülür. Uzak halkadaki zirveler pus azaltılınca daha seçilir oldu, ancak hâlâ düz yüzlü (120 m ızgara). Sonraki adım: üç düzlemli (triplanar) kaya shader'ı (dik kaya duvarlarında makro doku yamaç boyunca gerilir).
- Kolay seviyenin süreleri tek oyuncunun ~20 manşına dayanıyor ve klasik fizikte ölçüldü. Gerçekçi fizikte aynı oran kullanılıyor, orada oyuncu verisi yok.

## Sıradaki işler (soru gerektirmeyenler)

- [x] **Referans süreler:** 11 parkur yeni botla yeniden ölçüldü, Kolay oyuncunun ritmine bağlandı.
- [x] Grafik: uzak dağ halkasındaki sivri koni.
- [ ] Performans (ölçüldü, şu an gerek yok): batch modda 1080p, MSAA 4x, RTX 4050 Laptop'ta kare çizimi ~9 ms (~110 FPS). Bitişten tüm vadiye bakarken de ~8,8 ms. Sahnede 529 renderer, 1,78 M üçgen. En pahalı kalemler: orman 2,6 ms (1,09 M üçgen), güneş gölgeleri 2,4 ms, arazi 2,1 ms. Daha zayıf makineler için sırayla: ağaçlarda LOD veya gölge mesafesini kısaltma, GPU Resident Drawer, arazinin parçalara bölünmesi.
- [x] M3: 8 Dünya Kupası + 3 bölgesel parkur, ayrı sahneler, bot ölçümü, kariyer takvimi, hızlı yarış seçimi, gece ışıklandırması.
- [x] M3 devamı: parkura özel vadi biçimi (geniş/dar vadi, açık zirve).
- [x] M3 devamı: start ve bitiş alanı çeşitliliği (her parkura kendi merkezi).
- [ ] M3 devamı: oyun testinden sonra kapı dizilimlerinin ince ayarı.
- [x] Üretilmiş örgüleri ikili biçimde saklayarak disk kullanımını azaltma.

## Ertelenen sorular (kullanıcıya sorulacak)

1. **Kontrol hissi:** 9 m carving yarıçapıyla dönüşler, kapılar ve AI hızı nasıl hissettiriyor? (Oyun testinden sonra)
2. **Gerçek sporcu verisinin kaynağı:** Resmi sonuç sayfaları bir script ile otomatik mi çekilsin, yoksa sonuçları sen mi bir tabloya (CSV) gireceksin? Otomatik çekmede sitenin kullanım şartlarını senin kontrol etmen gerekir. CSV formatı ve içe aktarma aracı hazır.
3. **Alt lig yapısı (geçici varsayılanlar kullanılıyor):** Bölgesel lig 6 yarış, Kıta Kupası 8, Dünya Kupası 9 yarış. Yükselmek için sezon sonunda ilk 3'e girmek gerekiyor. Dünya Kupası'ndan düşme yok. Uygun mu?
4. **Oyuncu varsayılanları:** Varsayılan ülke TUR, başlangıç yaşı 17–22 arası seçilebiliyor. Uygun mu?
5. **Veri olmayan sezonlar:** Verinin bittiği sezondan sonra gerçek sporcular yaşlarına göre ortalama gelişim veya düşüşle ilerletiliyor, 37 yaşında emekli oluyorlar. Uygun mu?
6. **Parkurlar (M3):** GDD'deki liste esas alınarak 11 parkur yapıldı (yukarıdaki tablo). Oynayınca: zorlukları ve karakterleri uygun mu, değiştirmek istediğin parkur var mı? Kırık Eğim'e gerçek atlamalar istenirse hava fiziği gerekir.
7. **Fizik modeli:** Klasik ve Gerçekçi modeli dene (start ekranında F). Varsayılan hangisi olsun? Gerçekçi modelde dönüşler hızlıyken açılıyor, sıkı dönüş hız kaybettiriyor; ortalama hız Klasik'te ~68, Gerçekçi'de ~58 km/sa. Gerçekçi model hoşuna giderse ortalama hızı artırmak için kenar yükü sınırı (27 m/s²) yükseltilebilir.
8. **Zorluk:** Kolay artık senin sürelerinle rekabetçi (iki manş ~70 s ≈ podyum). Açık kalan: kariyerde zorluk oyuncu geliştikçe kendiliğinden artsın mı?
9. **Ayrık geçiş (straddle) kuralı:** Gerçek GS'de iç direk iki kayağın arasından geçerse diskalifiye. Oyunda bu, iç direğe ~15 cm'den yakın geçmek demek: çok sıkı hat riskli olur. Eklensin mi (kaçırılan kapı gibi +2 s ceza olarak)? Her zaman mı, yoksa yalnız Gerçekçi fizik modelinde mi? Gerçekçi modelde kapı kaçırmak yine DNF olsun mu?
11. **İlk 30 kuralı:** kariyerde 41 kişi yarışıyor. İlk manşta 31. ya da daha geride kalırsan ikinci manşa çıkamıyorsun (gerçek kural). Böyle kalsın mı, yoksa oyuncu her zaman ikinci manşı koşsun mu?
10. **Kar yağışı ve pist:** Kar yağışı şimdilik yalnız görsel. Yağışta pist biraz yavaşlasın mı (taze kar, ~%2–3 daha yavaş süreler), yoksa hava yalnız görüntüyü mü değiştirsin?
