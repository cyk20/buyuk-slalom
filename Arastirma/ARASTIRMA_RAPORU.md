# Büyük Slalom: Araştırma ve Geliştirme Raporu

> Tarih: 2026-12-22 · Kapsam: oynanış, fizik, grafik/gerçekçilik, performans
> Yöntem: Proje kodu okundu (`SkierController`, `FollowCamera`, `SkierEffects`, `Editor/Graphics/*`, `TestTrackBuilder`, `TrackLayout`, `ReferenceTimeBot`), 6 güncel ekran görüntüsü incelendi, web araştırması yapıldı (oyun incelemeleri, geliştirici röportajları, GDC/SIGGRAPH sunumları, spor bilimi makaleleri, Unity 6 belgeleri).
> Proje dosyalarına dokunulmadı. Bu belge yalnızca öneri içerir.
> Kural: Başka oyunlardan yalnızca genel teknik ve tasarım dersleri çıkarıldı. Hiçbir oyunun adı, karakteri, sanatı, müziği, pist tasarımı veya görünümü kopyalanmamalı. Marka ve logo kullanılmaz.

---

## 1. Kısa özet: en önemli 10 öneri (öncelik sırasıyla)

| # | Öneri | Neden | Etki | Zorluk | Dokunduğu dosyalar |
|---|---|---|---|---|---|
| 1 | **Kayakçıyı fiziğe bağlı pozla canlandır:** yatma açısı `atan(a_yanal / g)`, açılanma, kenara yatan kayaklar, iç ve dış bacak farkı, eklem hiyerarşisi ve iki kemikli IK | Görüntüdeki en "yapay" öğe: kayakçı dönüşte dik duruyor (en fazla 40° sabit yatma), kayaklar hiç kenara yatmıyor | Yüksek | M | `SkierController.UpdateVisual` (veya yeni `SkierPose.cs`), `TestTrackBuilder.BuildSkier` |
| 2 | **Dönüş fiziğine yanal ivme sınırı, yük bağımlı sürtünme ve yerçekimi yardımı ekle**, sonra bot ile yeniden kalibre et | Şu anki model 25 m/s'de 5 g yanal ivmeye izin veriyor. Gerçek GS'de tepe ~3 g. Hava direnci kayıpların %84'ünü oluşturuyor, gerçekte GS'de kar sürtünmesi baskın | Yüksek | S | `SkierController`, `ReferenceTimeBot`, `TrackLayout.referenceTime`, `GDD.md` |
| 3 | **Ufku aç ve dağları gerçekçileştir:** vadi duvarlarını alçalt, uzak dağ halkası ekle, gökyüzü görünsün. Vadi sonundaki açık şeridi düzelt. Arazi normal haritası, triplanar kaya ve uzak gölgeler | Hiçbir görüntüde gökyüzü yok. Uzak yamaçlar düzlemsel izdüşümden dolayı lekeli ve "bulanık" | Yüksek | M | `TerrainShape`, `EnvironmentBuilder.BuildTerrain`, `ProceduralTextures.TerrainMacro`, yeni `Arazi.shader` |
| 4 | **Işık, atmosfer ve renk ayarı:** güneş 20–25°, kaskatlı gölgeler, SSAO/GTAO, bölünmüş tonlama, bulutlu gökyüzü, bulut gölgesi (light cookie), yansıma probu | Kar sahnesi düz ve aşırı parlak, pist üzerinde değer farkı yok, alçak kış güneşinin uzun gölgeleri eksik | Yüksek | S | `SceneLook`, yeni `Gokyuzu.shader`, `ProceduralTextures` |
| 5 | **Kalıcı pist iz haritası:** kazınmış buz çizgisi, gevşek kar yığınları, önceki yarışçıların izleri, 1. manştan kalan izler, mavi boya çizgileri | Gerçek GS pistinin en tanıdık görüntüsü kazınmış, parlak yarış çizgisidir. Ayrıca hat okumaya yardım eder | Yüksek | M | yeni `TrackSurfaceMap.cs`, kar shader'ı, `EnvironmentBuilder.BuildRacingLine`, `ReferenceTimeBot` |
| 6 | **Özel kar shader'ı:** parıltı (sparkle), gölgede mavi ton ve yarı saydamlık hissi, pist ve toz kar farkı, iz haritasını okuma | Şu an kar standart URP Lit. Parıltı ve doğru gölge rengi, karın gerçek görünmesinin iki ana ipucu | Yüksek | M–L | yeni `Assets/Shaders/Kar.shader`, `GfxMaterials` |
| 7 | **Orman:** kart (card) tabanlı çam, kümelenmiş ve yoğun dağılım, LOD ve impostor, shader ile kar maskesi ve renk çeşitliliği | Koni yığını ağaçlar ve düzgün serpiştirme, çizgi film görünümünün ana kaynağı | Yüksek | L | `EnvironmentBuilder.BuildForest/TreeVariant`, `ProceduralTextures`, yeni `Agac.shader`, yeni `ImpostorBaker.cs` |
| 8 | **Ses ve titreşim:** prosedürel kar sürtünmesi ve rüzgâr sesi, kenar titreşimi, kapı teması, gamepad titreşimi, carving göstergesi | İncelemelerde "his" en çok kontrol ve geri bildirimden geliyor. Ses yok, M1 cilasında bekliyor | Yüksek (his) | S–M | yeni `SkierAudio.cs`, `SkierHaptics.cs`, `RaceManager` (HUD) |
| 9 | **Kamera ve hat okuma:** kapı farkındalıklı bakış noktası, hıza bağlı mesafe, Panini izdüşümü, parkur keşfi (inspection) modu, hayalet sürüş | Yorumlarda en sık eleştiri: kamera engeli geç gösteriyor. Hat seçimi, sonraki iki kapıyı görebilmeye bağlı | Orta–Yüksek | S–M | `FollowCamera`, `RaceManager` |
| 10 | **60 FPS altyapısı:** GPU Resident Drawer + Forward+, kapı ve ağları birleştir, araziyi parçala, LOD, gölge kaskatları, kalite seviyeleri | Yukarıdaki grafik işlerinin (yoğun orman, özel shader, SSAO) bütçesini açar | Orta (ön koşul) | S | `SceneLook.SetupPipeline`, `TestTrackBuilder`, `EnvironmentBuilder` |

Zorluk ölçeği: **S** birkaç saat ile 1 gün, **M** 2–4 gün, **L** 1 hafta ve üstü (tek kişi, kodla).

Önerilen sıra: 10 → 2 → 1 → 4 → 3 → 5 → 6 → 8 → 9 → 7. Önce performans altyapısı ve fizik, çünkü fizik değişince kapı dizilimleri ve referans süreler de değişir (M3'ten önce bitmeli). Sonra görsel etkisi en yüksek ve en ucuz işler.

---

## 2. Benzer oyunlar ve projelerden çıkarımlar

### 2.1 İncelenen örnekler

| Tür / örnek | Övülen | Eleştirilen | Bizim için çıkarım |
|---|---|---|---|
| Eski çok sporlu kış oyunları (2000'ler), mobil "kapılardan geç" yarışları | Kolay öğrenilen kontrol | Tüm etkinlikler aynı oynanıyor, parkurlar birbirinden ayırt edilemiyor ([GamesRadar](https://www.gamesradar.com/winter-sports-the-ultimate-challenge-review/2), [Pocket Gamer](https://www.pocketgamer.com/ultimate-ski-racing/review)) | Parkur karakteri (eğim profili, kar türü, ritim) oynanışı gerçekten değiştirmeli. GDD'deki 8 parkur listesi bunun için iyi bir temel |
| Simülasyona yakın GS/DH oyunları (2005–2007, örn. *Ski Racing 2006*) | Yeni başlayana uygun basit kontrol ile beceriye göre derinleşen gerçekçilik bir arada; yumuşak dönüş ile kenar carving'i ayrı hissediliyor | Antrenman, yönetim ve hazırlık (vaks) seçeneklerinin azlığı; kayağa ilgisi olmayana sinir bozucu gelebilir; tek tek inişler rakibinden zor ([PC Games](https://www.pcgames.de/Ski-Racing-2006-featuring-Hermann-Maier-Spiel-33364/Tests/Ski-Racing-2006-429700/), [Gameswelt](https://www.gameswelt.de/ski-racing-2006-feat-hermann-maier/test/ski-racing-2006-feat-hermann-maier-1036), [Multiplayer.it](https://multiplayer.it/recensioni/ski-racing-2006-recensione.html)) | Zorluk katmanları (yardımlar) ve antrenman modu şart. Kariyer menüsünde hazırlık kararları (ör. kar koşuluna göre ayar) derinlik katar |
| Ücretsiz, Dünya Kupası temalı yıllık yarış oyunu (*Ski Challenge*, mobil/PC) | Gerçekçi pist hissi, grafik ve hız | Tepkisiz kontrol ve takılmalar; büyük bir güncellemeden sonra "fizik bozuldu" şikâyetleri ([App Store yorumları](https://apps.apple.com/app/id1644653416), [Game Brain özeti](https://gamebrain.co/game/ski-challenge)) | Fizik hissi bir kez oturunca büyük sürümlerde **değiştirilmemeli**. Kontrol gecikmesi ve kare düşüşleri gerçekçi grafikten daha çok zarar verir |
| Büyük bütçeli açık dünya dağ oyunu (*Steep*) | Dağın ölçeği, görsellik, yükleme ekranı olmadan dolaşma | "Hantal ve isabetsiz" kontroller deneyimi gölgeliyor ([PC Gamer](https://pcgamer.com/steep-review)) | Gerçekçi grafik, isabetsiz kontrolü telafi etmiyor. Önce kontrol, sonra görsel |
| Bağımsız, fizik tabanlı iniş oyunu (*Lonely Mountains: Snow Riders*, 2025) | Hassas kontrol, şaşırtan fizik, sinematik kamera, sakin "zen" modu; eleştirmen ortalaması yüksek ([PC Gamer](https://pcgamer.com/games/sports/lonely-mountains-snow-riders-review), [OpenCritic](https://opencritic.com/game/17995/lonely-mountains-snow-riders)) | Sabit kamera bazen engeli geç gösteriyor; bazı fizik tuhaflıkları oyuncuyu sebepsiz fırlatıyor ([Gaming Debugged](https://gamingdebugged.com/2025/03/25/review-lonely-mountains-snow-riders-xbox)) | Kamera sonraki kapıları göstermeli. Fizikte ani sıçramalara karşı sınır (clamp) olmalı. Baskısız serbest kayış modu tekrar oynanabilirliği artırır |
| Mobil açık dünya kayak oyunu (*Grand Mountain Adventure*) | "Zahmetsiz süzülme" hissi ([148Apps](https://148apps.com/reviews/grand-mountain-adventure-review)) | Geliştiriciler, yüksek hızda kontrol hassasiyetini düşürmenin ve gerçekçi düşme kuvvetlerinin testlerde "rastgele ve sinir bozucu" hissettirdiğini, gerçekçilik ile eğlence arasında orta yol seçtiklerini anlatıyor ([80.lv röportajı](https://80.lv/articles/developing-a-ski-open-world-game-for-mobile)) | (1) Gerçekçiliği oyuncuyu cezalandıran rastgelelik olarak değil, öngörülebilir sınırlar olarak kur. (2) Kamera parkuru hafifçe izleyip yönü ima etsin, oyuncu ekrana ~15° açıyla gitsin ki ilerisi görünsün. (3) Kayak izleri **tek büyük bir dokuya** yazılıp kar için tümsek haritası ve malzeme arama tablosu olarak kullanılıyor. Bizim iz haritası önerimizin (G6) doğrudan karşılığı |
| 1990'ların ayak pedallı kayak salonu oyunu (*Alpine Racer*) | Bedeni kayak gibi döndüren ayak pedalları, büyük ticari başarı ([Wikipedia](https://en.wikipedia.org/wiki/Alpine_Racer)) | Ev ortamına taşınamaz | Analog girdi "dönüş hızı" değil, **kenar açısı / ayak dönüşü** gibi hissettirmeli. Çubuğun ekseni doğrudan kenar açısına eşlenebilir (bkz. F6) |
| Unity forumlarında hobi kayak/snowboard denemeleri | Rigidbody'ye tork ve kuvvet uygulama, araç (tekerlek) modelinden uyarlama | Rigidbody tabanlı denemeler çoğunlukla kaygan ve kontrolsüz kalıyor ([Unity forum](https://forum.unity.com/threads/ski-physics.394876/)) | Bizim kinematik "kendi fiziğimiz" yaklaşımı doğru. Rigidbody'ye geçmeye gerek yok |

### 2.2 Ortak dersler

1. **Kontrol, grafikten önce gelir.** Övülen oyunlarda kontrol tepkili ve öngörülebilir. Eleştirilenlerde görsel kalite yüksek olsa bile kontrol hantal.
2. **Gerçekçilik öngörülebilir olmalı.** Hızla artan dönüş yarıçapı, kayma ve düşme mantıklı ve tutarlı kurallara bağlıysa zevk verir. Rastgele hissettiren gerçekçilik (rastgele düşmeler, ani fırlamalar) sinir bozar.
3. **Kamera hat okumanın parçasıdır.** Sonraki 1–2 kapı her zaman ekranda olmalı.
4. **Geri bildirim katmanlı olmalı:** ses (carving'de temiz tıslama, kaymada kazıma), titreşim, ara zaman, iniş sonrası analiz.
5. **Tekrar oynanabilirlik:** hayalet sürüş, kişisel rekor, baskısız serbest mod, kariyer hedefleri.
6. **Fizik hissi oturunca dondurulmalı.** Sonraki değişiklikler yalnız ayar seçeneği olarak gelmeli.

### 2.3 Gerçek yarıştan alınabilecek ayrıntılar (özgün, kopya değil)

- **Mavi boya çizgileri:** Yarış pistlerinde kapılar arasına ve eğim boyunca mavi gıda boyasıyla çizgiler çekilir. Amaç, özellikle düz ışıkta (bulutlu hava, gölge) derinliği ve eğimi okutmak. Kırmızı, kana benzediği için tercih edilmiyor ([NBC Olympics](https://nbcolympics.com/post/233471), [Hahnenkamm](https://hahnenkamm.com/en/news/it-all-boils-down-to-the-mix/)). Bir araştırma, ratrak fitillerinin gölgede ve kapalı havada görünmez hâle gelebildiğini gösteriyor ([PMC6463239](https://pmc.ncbi.nlm.nih.gov/articles/PMC6463239)). Bu hem görsel gerçekçilik hem oynanabilirlik için birebir (G7).
- **Su enjeksiyonu ve buz pist:** Yarış pistleri suyla sertleştirilir. Yapılmazsa pist ilk 10–20 yarışçıdan sonra delik deşik olur. Teknik disiplinlerde herkes aynı hattan geçtiği için oluklar ve "chatter" oluşur, geç start numaraları dezavantajlı olabilir ([Unofficial Networks](https://unofficialnetworks.com/2025/01/03/alpine-course-water-injection), [FIS](https://www.fis-ski.com/inside-fis/news/2024-25/preparing-the-perfect-slope-for-the-saalbach-2025-fis-alpine-world-ski-championships), [Swissinfo](https://www.swissinfo.ch/eng/preparing-a-legend/2474586)). Oyunda: parkur bozulması ve start numarasının etkisi (F8, 3.6).
- **Parkur keşfi (inspection):** Yarışçılar startan önce parkurdan yan kayarak inip kapıları inceler. Oyunda keşif modu hem gerçekçi hem öğretici (3.3).
- **Kurallar ve ölçüler:** Erkek GS'de dikey düşüş 250–450 m, yön değişimi sayısı dikey düşüşün %11–15'i ([Wikipedia, GS](https://en.wikipedia.org/wiki/Giant_slalom), [FIS ICR](https://assets.fis-ski.com/f/252177/bfc1f5fe48/icr_02072020.pdf)). FIS GS kayağı (erkek): en az 193 cm, kavis (sidecut) yarıçapı en az 30 m.

### 2.4 Teknik kaynaklardan çıkarımlar

| Kaynak | Ders | Kullanıldığı öneri |
|---|---|---|
| GDC 2013, *Sand Rendering in Journey* ([GDC Vault](https://gdcvault.com/play/1017742/Sand-Rendering-in), [A. Zucconi'nin çözümlemesi](https://www.alanzucconi.com/2019/10/08/journey-sand-shader-1/)) | Kum/kar gibi taneli yüzeyde: kontrastlı dağınık ışık + geniş parlama + **seyrek ve çok parlak parıltı**. Parıltı gürültülü normal haritasıyla üretilir | G5 |
| EGSR 2016, Wang & Bowles, *A Robust and Flexible Real-Time Sparkle Effect* ([HAL](https://hal.archives-ouvertes.fr/hal-01327604)) | Kar parıltısı için dünya uzayında titreşimli (jittered) 3B ızgara, uzaklığa göre uyarlanan yoğunluk, titreşmeyi (aliasing) önleme. Bir oyunda kullanılmış | G5 |
| GDC 2014, *Deformable Snow Rendering in Batman: Arkham Origins* ([GDC Vault](https://www.gdcvault.com/play/1020177/Deformable-Snow-Rendering-in-Batman), [slaytlar](https://www.slideshare.net/colinbb/gdc2014-deformable-snow-rendering-in-batman-arkham-origins)) | Yukarıdan dik (orthographic) bir "yakalama" ile yükseklik izi bir dokuya yazılır, kar shader'ı bu dokudan deformasyon okur | G6 |
| SIGGRAPH 2015, *Rendering Techniques in Rise of the Tomb Raider* ([SIGGRAPH History](https://history.siggraph.org/learning/labs-rd-rendering-techniques-in-rise-of-the-tomb-raider)) | Kalıcı iz dokusu, kar izleri ve deformasyon | G6 |
| Mobil kayak oyunu geliştirici röportajı ([80.lv](https://80.lv/articles/developing-a-ski-open-world-game-for-mobile)) | Kayak izlerini tek büyük dokuda tutmak, parallax yerine ucuz tümsek haritası, kar için özel aydınlatma modeli, basit sahte ortam örtmesi (AO) | G5, G6 |
| SNOWFLOW demo ([README](https://raw.githubusercontent.com/Noniv/snowflow_demo/main/README.md)), UE5 kar shader yazısı ([80.lv](https://80.lv/articles/setting-up-a-detailed-snow-shader-in-unreal-engine-5)) | Sarmalayan (wrap) dağınık ışık, derinliğe bağlı mavi geri saçılma, GGX parlama, görüşe bağlı parıltı; kenarda Fresnel ile incelme hissi | G5 |
| Octahedral impostor tekniği ([shaderbits](https://shaderbits.com/blog/octahedral-impostors), [GPU Gems 3](https://developer.nvidia.com/gpugems/gpugems3/part-iv-image-effects/chapter-21-true-impostors)) | Uzak ağaçlar: modeli birçok açıdan bir dokuya işle, tek dörtgende göster | G8 |
| Triplanar normal haritalama ([B. Golus](https://bgolus.medium.com/normal-mapping-for-a-triplanar-shader-10bf39dca05a), [Catlike Coding](https://catlikecoding.com/unity/tutorials/advanced-rendering/triplanar-mapping/)) | Dik kayalıkta UV gerilmesini önler | G4 |
| Hidrolik erozyon simülasyonu ([SebLague/Hydraulic-Erosion, MIT](https://github.com/SebLague/Hydraulic-Erosion)) | Damla tabanlı erozyon, gürültüden üretilmiş dağlara doğal oluk ve sırtlar kazandırır (editörde bir kez çalışır) | G4 |

---

## 3. Oynanış önerileri

### 3.1 Kontrol şeması

**Mevcut durum** (`SkierController.ReadInput`): Sol/sağ girdisi bir "dönüş hızı" komutu (`steer × turnMax`). Klavyede basılı tutma süresi rampa ile sertleşiyor (`steerRampUp` 2,2/s, `steerMinOnPress` 0,15). Gamepad'de sol çubuk X doğrudan değer. Carving penceresi `|yaw| ≤ carveMax × 1,05`.

Öneriler:

1. **Analog için tepki eğrisi:** `analog = sign(x) · |x|^1,6` (ölü bölge 0,15 korunur, ardından 0..1'e yeniden ölçeklenir). Merkeze yakın ince ayar kolaylaşır ve carving penceresinin içinde kalmak beceriye dönüşür.
2. **Çubuğu kenar açısına eşle** (bkz. F6). Oyuncu "ne kadar kenara bastığını" kontrol eder. Yarıçap fizikten gelir. Ayak pedallı salon oyunlarının başarısındaki his budur.
3. **Klavye için iki kademe:** kısa dokunuş = yumuşak carving, basılı tutma = sert. Rampa zaten var. Carving sınırına yaklaşınca sesli ve görsel uyarı ekle (aşağıda).
4. **İsteğe bağlı ileri/geri ağırlık** (yalnız "Gerçekçi" modda, sol çubuk Y): öne ağırlık dönüşe erken ve sıkı girer, geriye ağırlık dönüş çıkışında hafif hız kazandırır ama kayma riskini artırır. Derinlik katar. İlk sürümde kapalı olmalı.
5. **Yardım seçenekleri:** "Direksiyon yardımı" girdiyi otomatik olarak carving sınırının hemen altında tutar (yeni başlayanlar). "Otomatik tuck kapalı" zaten öyle.

### 3.2 Carving ve kayma hissi, geri bildirim

| Katman | Öneri | Uygulama |
|---|---|---|
| Ses | Carving: ince, temiz bir "tıslama", hızla tonu yükselir. Kayma: geniş bantlı kazıma ("şşşrrr"), şiddeti yanal hızla artar. Sınıra yaklaşınca kenar titreşimi (chatter): 20–40 Hz genlik modülasyonu. Rüzgâr: hızın karesiyle artan, alçak geçiren filtreli gürültü | Dış ses dosyası olmadan **prosedürel**: `MonoBehaviour.OnAudioFilterRead` içinde beyaz/pembe gürültü üretip basit IIR filtrelerle şekillendir ([Unity belgesi](https://docs.unity3d.com/ScriptReference/MonoBehaviour.OnAudioFilterRead.html)). Yeni `Assets/Scripts/Effects/SkierAudio.cs` |
| Titreşim | Kayma ve kenar sınırında düşük frekans motor, kapı temasında kısa vuruş, düşüşte güçlü darbe | `Gamepad.current.SetMotorSpeeds(low, high)` ([Input System, Gamepad](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/manual/Gamepad.html)). Yeni `SkierHaptics.cs` |
| HUD | Küçük "kenar yükü" göstergesi: `a_kenar / a_max` oranı (yeşil carving, sarı sınırda, kırmızı kayma). Hız (km/sa), ara zaman (var), sonraki kapı oku (kapı ekran dışındaysa) | `RaceManager` IMGUI, M4'te asıl menü tasarımıyla |
| İniş sonrası analiz | Her kapı için bot ideal çizgisine göre kazanılan/kaybedilen süre, kayma yüzdesi, en yüksek hız, "Kapı 12: geç girdin, −0,15 s" | `ReferenceTimeBot` en iyi yolu kaydetsin (konum ve zaman dizisi `TrackLayout` içinde), oyuncu yolu ile karşılaştırılsın |
| Kapı teması | İç direğe çok yakın geçişte (omuz/el ile panele dokunma) panelin esneyip geri gelmesi (G10), "pat" sesi, küçük titreşim. Gövde merkeziyle çarpışmada denge cezası | Yeni `GateFlex.cs`, `SkierController` |

### 3.3 Hat seçimi, kapı okuma, kamera

- **Kapı farkındalıklı bakış noktası** (`FollowCamera.Place`): Şu an bakış noktası `tp + dir × lookAhead` (8 m) ve `fallLineBias` 0,55. Öneri: bakış noktasını sıradaki kapının iç direği ile ondan sonraki kapının ağırlıklı ortalamasına doğru kaydır (`look = Lerp(tp + dir·lookAhead, (G[i] + 0.5·G[i+1]) / 1.5, 0.35)`). Böylece sonraki iki kapı ekranda kalır. Mobil kayak oyunu geliştiricilerinin "kamera parkuru hafifçe izleyip yönü ima etsin" dersiyle aynı.
- **Hıza bağlı mesafe ve yükseklik:** hız arttıkça `distance` 7,5 → 9 m, `height` 3,2 → 3,8 m (daha çok ileri görülür). Dik bölümlerde (eğim > 20°) yüksekliği biraz artır, yoksa kamera karın içine bakar.
- **Panini izdüşümü:** FOV 70°'ye çıkınca kenarlar geriliyor. URP'nin Panini Projection override'ı (Distance 0,15–0,25) dikey çizgileri (direkler, ağaçlar) düz tutar ([Unity belgesi](https://docs.unity.cn/Manual/urp/Post-Processing-Panini-Projection.html)).
- **Parkur keşfi modu:** 1. manştan önce kayakçı yan kayarak (düşük hızda, kapılara takılmadan) iner, oyuncu kamerayı serbestçe çevirir. Hem gerçek yarış ritüeli hem eğitim. Uygulama: `SkierController.StepExternal` ile otomatik sürüş, `FollowCamera`'ya "serbest bakış" kipi.
- **Hayalet:** GDD'de var. Kişisel en iyi + seçili AI rakibi (bot yolunun süreye ölçeklenmiş hâli). Yarı saydam, ışıksız kayakçı kopyası.
- **Tekrar (replay):** Yayın tarzı sabit kameralar: start, iki ara kapı, bitiş öncesi tele (FOV 15–25°), bitiş. Ağır çekim. Kayıt: her 1/30 s konum, yön, poz parametreleri (yatma, çömelme, kenar açısı). Ayrıca grafik doğrulaması için mükemmel bir araç (G9).

### 3.4 Kurallar ve ceza ayrıntıları

- **Ayrık geçiş (straddle):** İç direk iki kayak arasından geçerse diskalifiye. Kapı çizgisini geçerken iki kayağın x konumu iç direğin iki yanındaysa DSQ (kayak aralığı ~0,28 m).
- **Kapıya geri tırmanma:** GDD "yok" diyor. "Gerçekçi kurallar" seçeneğinde, sonraki kapıdan geçilmemişse geri tırmanmaya izin (büyük zaman kaybıyla). Oyuncuya ikinci şans verir, DNF sayısını azaltır.
- **Hafif temas:** Panele omuzla dokunmak serbest (gerçekte de öyle). Yalnız ses, efekt ve küçük hız kaybı (0,02–0,05 s).

### 3.5 Zorluk ve yardımlar

- AI çarpanı (var) ile **fizik gerçekçilik ayarı** ayrı tutulmalı: `maxLateralAccel` Kolay 32, Normal 28, Gerçekçi 25 m/s² (F1).
- Yardımlar: direksiyon yardımı, ideal çizgi gösterimi (antrenmanda), sonraki kapı oku, mavi çizgiler (her zaman açık olabilir, gerçekte de var).
- GDD'deki yetenekler fiziğe şu parametrelerle bağlanabilir: **Teknik** → `maxEdgeAngle` (66° → 72°) ve kenar değişim hızı; **Güç** → `maxLateralAccel` (+%10'a kadar); **Denge** → denge dolma katsayısı; **Aerodinamik** → tuck CdA; **Zihinsel** → 2. manşta girdi gürültüsü/denge cezasının azalması.

### 3.6 Kariyer ve tekrar oynanabilirlik

- **Start numarası ve parkur bozulması:** Geç start alanlar için hat üzerinde tutuş azalsın, küçük tümsek gürültüsü artsın (F8). Gerçek yarışta önemli bir etken. 2. manşta ilk 30'un ters sırası (var) bu etkiyle anlam kazanır.
- **Yarış günü akışı:** keşif → 1. manş → ara (sonuç tablosu, hava değişimi) → 2. manş.
- **Kar ve hava koşulu:** yarış başına (buz / sert / yumuşak / yeni kar) ve görüş (güneşli / düz ışık). Düz ışık M4 için ucuz ama etkili: güneş kapatılır, ortam ışığı artar, gölgeler ve fitil görünmez olur, mavi çizgiler önem kazanır.
- **Antrenman görevleri** (GDD 5.6): kapı ritmi, tuck bölümü, carving kalitesi ("bu bölümü %90 carving ile geç").
- **Serbest kayış/zen modu:** baskısız deneme, kendi kontrol noktası. İncelemelerde övülen bir özellik.

### 3.7 M3 parkur tasarımı için ölçüler

| Ölçü | Gerçek değer | Kaynak | Oyundaki karşılık |
|---|---|---|---|
| Dikey düşüş (erkek GS) | 250–450 m | Wikipedia, FIS ICR | Test pisti ~250 m, Dünya Kupası parkurları 300–400 m olabilir |
| Yön değişimi | Dikey düşüşün %11–15'i | aynı | 300 m → 33–45 kapı |
| Kapı genişliği | 4–8 m | FIS ICR | Var (7 m) |
| Kayak kavis yarıçapı | ≥ 30 m | FIS ekipman kuralı | F1/F6'da `sidecutRadius = 30` |
| Kapı yatay kaydırması | Büyüdükçe en küçük dönüş yarıçapı küçülür ve kuvvet artar. Hızı yatay değil dikey mesafeyle kontrol etmek daha güvenli | [BJSM 2020](https://bjsm.bmj.com/content/early/2020/04/26/bjsports-2019-101692.full) | Kapı dizilimi aracında "dönüş yarıçapı tahmini" göstergesi |

---

## 4. Fizik önerileri (formüller ve parametrelerle)

Gösterim: `v` hız (m/s), `ω` sapma (yaw) hızı (rad/s), `R` dönüş yarıçapı, `α` eğim açısı, `g = 9,81`, `θ` kenar açısı, `φ` yatma (inclination) açısı, `R_sc` kayak kavis yarıçapı.

### 4.1 Mevcut model ve gerçek değerlerle karşılaştırma

`SkierController.GetTurnLimits`: `R_carve = 9 × (1 + 0,04 × max(0, v − 15))`, `carveMax = v / R_carve`. Kar sürtünmesi sabit `μ·g·cosα`, hava direnci `k·v²`.

| v (m/s) | Şimdiki R | Şimdiki a = v²/R | Önerilen R (F1, a_max = 27) | Önerilen a |
|---|---|---|---|---|
| 15 (54 km/sa) | 9,0 m | 25,0 m/s² (2,5 g) | 10,3 m | 21,8 m/s² (2,2 g) |
| 20 (72 km/sa) | 10,8 m | 37,0 m/s² (3,8 g) | 14,8 m | 27 m/s² (2,75 g) |
| 25 (90 km/sa) | 12,6 m | 49,6 m/s² (5,1 g) | 23,1 m | 27 m/s² (2,75 g) |

Gerçek değerler:
- **Pratik sınır:** g kuvveti ~3'ün altında, bu da ~70° yatma açısına karşılık gelir. Saf carving ile dönüşün alt yarısında denge ancak `V_sc = √(g · R_sc · cosα)` hızına kadar mümkün. 30 m kayak ve 17° eğimde bu ≈ 16,8 m/s (~60 km/sa). Bunun üstünde yarışçılar kısmen kaydırılmış "karma" dönüşler yapar ([Komissarov, arXiv 1812.02539](https://arxiv.org/abs/1812.02539); ideal carving denklemi için ayrıca [Jentschura & Fahrbach](https://arxiv.org/abs/physics/0310086)).
- **GS kuvvetleri:** Tek sporculu bir vaka çalışmasında GS'de dönüş başına ortalama toplam zemin tepkisi ~1,95 vücut ağırlığı, tepe ~3,15 ([ISBS bildirisi](https://ojs.ub.uni-konstanz.de/cpa/article/view/6526/5890)). GS, hız disiplinleri içinde dönüş kuvvetlerinin en yüksek olduğu disiplin ([Gilgien vd.](https://pmc.ncbi.nlm.nih.gov/articles/PMC4717412), [Supej & Holmberg 2019](https://www.frontiersin.org/articles/10.3389/fphys.2019.00111/full)).
- **Hızlar:** GS'de en yüksek hızlar ortalama ~70 km/sa (parantez içinde ~80 verilmiş), slalomda 40–60 km/sa ([Supej & Holmberg 2019](https://www.frontiersin.org/articles/10.3389/fphys.2019.00111/full)). Test pistinde referans 44,5 s / 880 m ≈ 71 km/sa ortalama. **Ortalama hız gerçekçi, sorun dönüş başına ivmede.**
- **Enerji kaybı dağılımı:** GS'de havanın kayıptaki payı küçük, kar sürtünmesi (dönüş yükü ve kayma dahil) baskın ([Supej vd. 2012](https://www.pubmed.gov/23121340/)). Bizim modelde 20 m/s'de: hava `0,0042 × 400 = 1,68 m/s²`, sürtünme `0,035 × 9,81 × 0,956 = 0,33 m/s²`, yani **hava %84**. Ters orantı.
- **Kar sürtünme katsayısı:** sert, dönüşmüş karda ~0,005, soğuk yeni karda ~0,035 ([sürtünme derlemesi](https://pmc.ncbi.nlm.nih.gov/articles/PMC8980609)). Bizim 0,035 üst sınırda.
- **Hava direnci alanı (CdA)**, rüzgâr tüneli, elit SL/GS sporcuları: yüksek duruş ~0,66 m², orta ~0,53 m², tuck ~0,24 m² ([Majerič vd. 2022](https://www.mdpi.com/2076-3417/12/2/902)).

### 4.2 F1: Hıza bağlı en küçük yarıçap için yanal ivme sınırı (en önemli değişiklik)

```
R_geo   = R_sc · cos θ_max                (Howe bağıntısı; 30 · cos70° ≈ 10,3 m)
a_max   = g · cos α · tan φ_max           (φ_max 68–72° → 17° eğimde ≈ 23–29 m/s²)
R_carve = max(R_geo, v² / a_max)
```

```csharp
[Header("Dönüş (fizik)")]
[Tooltip("Kayak kavis yarıçapı (m). FIS GS: 30")] public float sidecutRadius = 30f;
[Tooltip("En yüksek kenar açısı (°). Teknik yeteneği ile 66–72")] public float maxEdgeAngle = 70f;
[Tooltip("Kenarın taşıyabileceği en yüksek yanal ivme (m/s²). 27 ≈ 2,75 g")] public float maxLateralAccel = 27f;

public void GetTurnLimits(float speed, bool tucking, out float carveMax, out float turnMax)
{
    float rGeo = sidecutRadius * Mathf.Cos(maxEdgeAngle * Mathf.Deg2Rad);
    float rDyn = speed * speed / Mathf.Max(1f, maxLateralAccel);
    float carveRadius = Mathf.Max(rGeo, rDyn);
    carveMax = speed / carveRadius;
    turnMax = Mathf.Max(carveMax * 1.8f, maxPivotRate);
    if (tucking) { carveMax *= tuckTurnFactor; turnMax *= tuckTurnFactor; }
}
```

Etkisi: yavaş bölümlerde sıkı dönüş korunur. Hızlı bölümlerde dönüş doğal olarak açılır, oyuncu ya yüksekten (erken) girmek ya da kaydırıp hız kaybetmek zorunda kalır. Bu, GDD'deki "çizgi seçimi" ilkesini fizikten üretir. GDD'deki 9 m'yi korumak isterseniz `maxEdgeAngle = 72,5°`. Bot `GetTurnLimits` kullandığı için kendiliğinden uyum sağlar.

### 4.3 F2: Yerçekimi yardımı (dönüşün üst ve alt yarısı)

Kenarın taşıması gereken ivme, eğim düzlemindeki yerçekiminin dönüş merkezine bakan bileşeni kadar azalır ya da artar:

```
a_kenar = v·|ω| − (g_p · n̂_merkez)      g_p = eğim düzlemindeki yerçekimi
carving ⇔ a_kenar ≤ a_max
```

```csharp
// Simulate() içinde, yaw hesaplandıktan sonra:
Vector3 gp = Vector3.ProjectOnPlane(g, n);
Vector3 right = Vector3.Cross(n, heading);                  // Unity: sağ taraf
float assist = Vector3.Dot(gp, right * Mathf.Sign(yaw));    // + ise yerçekimi dönüşün içine çekiyor
float aEdge = speed * Mathf.Abs(yaw) - assist;
bool carveCmd = !brake && !fallen && aEdge <= maxLateralAccel * 1.05f;
```

Üst yarıda (düşüş hattına doğru dönerken) carving kolaylaşır, alt yarıda (düşüş hattını geçtikten sonra) zorlaşır. Gerçek GS'deki "dönüşü erken bitir, yüksekten gir" kuralı kendiliğinden ortaya çıkar. HUD'daki kenar yükü göstergesi doğrudan `aEdge / maxLateralAccel`.

### 4.4 F3: Yük bağımlı kar sürtünmesi

Sürtünme kuvveti normal kuvvetle orantılıdır. Dönüşte kayak tabanına binen yük artar:

```
dec_sürtünme = μ · √((g·cosα)² + a_yanal²)
```

```csharp
float gN = Mathf.Abs(Vector3.Dot(g, n));
float aLat = speed * Mathf.Abs(appliedYaw);          // bu alt adımda uygulanan sapma hızı
float dec = snowFriction * Mathf.Sqrt(gN * gN + aLat * aLat);
```

Taban `μ` 0,035 → **0,022–0,028** (buz 0,02, yumuşak 0,035). 2,7 g'lik bir dönüşte sürtünme kaybı düz kayışın ~3 katına çıkar. Sıkı dönüşün bir bedeli olur, yuvarlak ama gereksiz uzun hatlar da cezalanmaz. Kayıp dağılımı gerçeğe yaklaşır: 20 m/s, R = 15 m örneğinde hava `0,0027 × 400 = 1,08`, sürtünme `0,025 × 28,3 = 0,71 m/s²` (hava payı %84 → %60, kayma kayıplarıyla daha da düşer).

### 4.5 F4: Kayma açısına bağlı sürtünme (kayma dinamiği)

Şu an kaymada yanal hız üstel olarak sönüyor (`skidGrip` 3,2) ve %30'u ileri hıza dönüşüyor (`skidEfficiency`). Fiziksel olarak kaymada yanal enerji ileri hıza dönmez, ısıya gider. Ayrıca kayak çapraz kaydıkça boyuna sürtünme de artar.

```
β       = atan(|v_yanal| / |v_boyuna|)                 (kayma açısı, kodda 'slip')
μ(β)    = μ_g + (μ_y − μ_g) · sin²β                     μ_y ≈ 0,35–0,5 (yan kayma)
a_yanal_sürtünme = μ_y(θ) · N/m,  yönü −v_yanal (Coulomb)
μ_y(θ)  = μ_y0 · (0,6 + 0,4 · sin θ)                    (kenara basıldıkça kar daha çok tutar)
```

Pratik ayar: `skidEfficiency` 0,3 → **0,05–0,15**, `carveSlipLimitDeg` 12 → **6–10** (buzda 6), yeni `sideFriction = 0,4`. Mevcut üstel sönümü korumak da mümkün: `L2 = max(0, L − μ_y · gN · h)` (sabit Coulomb sönümü daha gerçekçi bir "yan kayıp durma" hissi verir).

### 4.6 F5: Hava direnci parametreleri

`k = ρ · CdA / (2m)`, `ρ ≈ 1,225 · e^(−h/8500)`. 2000 m'de ≈ 0,97 kg/m³. `m` ≈ 90–95 kg (ekipmanla).

| Duruş | CdA (m²) | k (ρ=1,0, m=95) | Şimdiki |
|---|---|---|---|
| Yüksek (fren, kalkış) | 0,65 | 0,0034 | `dragStanding` 0,0042 |
| **Orta (dönüşteki normal GS duruşu)** | 0,52 | 0,0027 | yok |
| Tuck | 0,24 | 0,0013 | `dragTuck` 0,0019 |

Öneri: `dragMid` ekle ve görsel çömelme (`visCrouch`) ile ara değerleme yap: `k = Lerp(kTuck, kHigh, crouch01)`. Böylece "Aerodinamik" yeteneği ve tuck anlam kazanır. 20° eğimde, μ = 0,025 ile orta duruş limit hızı `√(9,81·(sin20° − 0,025·cos20°) / 0,0027) ≈ 34 m/s`. Kapılar zaten bunun çok altında tutar.

### 4.7 F6 (isteğe bağlı, sürüm 2): Kenar açısı tabanlı kontrol

Girdi "dönüş hızı" yerine **kenar açısını** belirler. Yarıçap kayak geometrisinden gelir:

```
θ_hedef = steer · θ_max                      (θ_max = maxEdgeAngle)
θ̇      ≤ 250–400 °/s                         (kenar değişimi; +60° → −60° geçiş 0,3–0,5 s)
R(θ)    = R_sc · cos θ        (|θ| > 3° için)  (Howe bağıntısı, Komissarov Denk. 34)
ω_carve = v / R(θ)
a_kenar = v·ω_carve − g_p·n̂_merkez
a_kenar ≤ a_max(θ)  → carving   (a_max(θ) = g·cosα·tan(min(θ, φ_max)))
aksi    → kayma: başlık (heading) ω_carve ile döner ama hız vektörü en fazla a_max ile döner,
          fark kayma açısı β olarak birikir, F4 sürtünmesi uygulanır
"Aşağı" tuşu = bilinçli pivot/kayma (heading hızlı döner, β büyür, fren)
```

Artıları: Dönüşler arası geçişte kenarlar düzleşirken kısa bir "süzülme" anı oluşur ve ritim hissi gelir. Görsel kenar açısı ve ses doğrudan bu değerden okunur. Zorluk M. Bot ve referans süreler yeniden ölçülmeli. Mevcut modelle (F1–F4) başlayıp oyun testinden sonra karar verilmesini öneririm.

### 4.8 F7: Zemin normalini yumuşatma

`SampleGround` `hit.normal` döndürüyor. Bu, MeshCollider'ın 2 m × 4 m'lik **üçgen yüz normali**. Eğim profili değiştikçe normal basamaklı değişiyor, bu da hız izdüşümünde ve görselde (`visualNormal`) küçük sarsıntılara yol açıyor. İki çözüm:
- Analitik: `TrackLayout.GetHeight(z)` ve `TerrainShape.Bank(x)` türevlerinden normal (`n = normalize(−∂h/∂x, 1, −∂h/∂z)`). En temizi. Görsel arazi de aynı fonksiyondan geliyor.
- Ağırlıklı: `hit.barycentricCoordinate` ile köşe normallerini ara değerle (MeshCollider'ın mesh'i okunabilir olmalı).

### 4.9 F8: Kar koşulları ve parkur bozulması

`SnowCondition` ScriptableObject (veya struct) ile yarış başına parametre seti:

| Koşul | μ | a_max | carveSlipLimit | Tümsek gürültüsü | Görsel |
|---|---|---|---|---|---|
| Buz (su enjekteli) | 0,018–0,022 | 24 | 6° | düşük | parlak, mavi hat |
| Sert (normal yarış) | 0,025 | 27 | 8° | düşük | standart |
| Yumuşak / ılık | 0,033 | 29 | 10° | yüksek (oluk) | mat, gevşek kar yığınları |
| Yeni kar | 0,04 | 26 | 9° | orta | toz kar, pist kenarı kabarık |

Parkur bozulması: start numarası `b` için hat üzerinde (iz haritasında R kanalı yüksek yerlerde) tümsek gürültüsü genliği `A = A0 · (1 + b/30)`. Gürültü zemin yüksekliğine değil yalnız `groundNormal`'a küçük sapma olarak eklenir (kayakçı sarsılır, kamera titrer, denge hafif dolar).

### 4.10 F9: Denge modeli

Denge dolumu kaymanın şiddetine ek olarak **sınırın ne kadar aşıldığına** bağlansın:

```
kazanç = k_aşım · max(0, a_kenar − a_max) / a_max · (v / 15)
       + k_tuck · |steer| · clamp01(v / 20)     (var)
       + k_tümsek · tümsek_şiddeti              (F8)
```

Böylece "sert ve geç dönüş → kayma → denge" zinciri tek bir fiziksel büyüklükten (`a_kenar`) türer ve HUD göstergesiyle tutarlı olur. Ani sıçramalara karşı tek karede eklenebilecek denge miktarını sınırla (incelemelerdeki "sebepsiz fırlama" eleştirisi).

### 4.11 Kalibrasyon adımları

1. F1–F4'ü yeni parametrelerle ekle (eski davranış için `legacyTurnModel` anahtarı bırakılabilir).
2. `BuyukSlalom → Referans Süreyi Ölç (bot)` çalıştır. Botun en iyi süresi büyük olasılıkla artacak (hızlı bölümlerde dönüş açılıyor).
3. Hedef: Gerçekçi modda botun ortalama hızı ~68–74 km/sa, tepe 85–95 km/sa, kayma yüzdesi %5–15. Tutmazsa önce `maxLateralAccel`, sonra `snowFriction` ayarla.
4. `TrackLayout.referenceTime`, `GDD.md` 4.4 ve `İLERLEME.md` güncelle. Kapı dizilimleri (M3) bu ayardan sonra yapılmalı.

### 4.12 Parametre özeti

| Parametre | Şimdi | Öneri |
|---|---|---|
| `snowFriction` | 0,035 | 0,025 (koşula göre 0,018–0,04), yük çarpanıyla |
| `dragStanding` / yeni `dragMid` / `dragTuck` | 0,0042 / — / 0,0019 | 0,0034 / 0,0027 / 0,0013 |
| `carveRadiusMin`, `carveRadiusSpeedFactor` | 9 m, 0,04 | `sidecutRadius` 30, `maxEdgeAngle` 70°, `maxLateralAccel` 27 |
| `carveSlipLimitDeg` | 12° | 8° (buzda 6°) |
| `skidEfficiency` | 0,3 | 0,1 + `sideFriction` 0,4 |
| `carveEfficiency` | 0,97 | 0,98 |
| yeni `edgeRateDegPerSec` (F6) | — | 300 |
| `severeFallSpeed` | 27 m/s | 24–25 m/s (GS hızlarında ağır düşüş daha olası) |

---

## 5. Grafik ve gerçekçilik önerileri

### 5.0 Mevcut görüntülerin değerlendirmesi

| Görüntü | Gözlem |
|---|---|
| `1_start.png` | Kayakçı dimdik, kollar yanda. Vadi sonundaki dağ kadrajın üst üçte birini kaplıyor, **gökyüzü görünmüyor**. Merkezde dikey, açık renkli bir şerit var (bilinen hata). Pist karı ile çevre karı aynı parlaklıkta. Ağlar uzaktan düz turuncu bir bant gibi |
| `2_parkur.png` | Ratrak fitili iyi okunuyor. Kar sahnesi genel olarak aşırı parlak ve düz, orta tonlarda detay az. Ağaçlar eşit aralıklarla serpiştirilmiş, tek renk, tek tip "Noel ağacı" silueti. Kayakçı ve kapı gölgeleri keskin ve iyi |
| `3_kayakci.png` | Kapsül uzuvlar, eklem yerlerinde kopukluk. Kayaklar düz kutu, dönüşte bile kenara yatmıyor (kayaklar `visualRoot` dışında). Botlar kutu. Gölge iyi |
| `4_vadi.png` | Uzak yamaçlar gri lekeli, "su boyası" gibi. Bu, makro dokunun dik yüzeylerde düzlemsel (xz) izdüşümle gerilmesinden ve 60 m'ye kadar seyrelen arazi ızgarasından kaynaklanıyor. Orman alt yamaçlarda koyu bir kütle oluşturmuyor |
| `5_bitis.png` | Bitiş kemeri, tribünler ve seyirci kalabalığı renkli kutular hâlinde, uzaktan kabul edilebilir. Panolar düz renk (logo yok, doğru) |
| `6_panorama.png` | Ağaç sınırı ve kaya şeritleri yok. Dağ gövdesi tek tip gri-beyaz. Start kulübesi kutu çatılı, sevimli ama basit |

**Vadi sonundaki açık şeridin olası nedeni:** `ProceduralTextures.TerrainMacro` içinde `forestF *= Mathf.InverseLerp(150f, 320f, Mathf.Abs(wx));` satırı orman tonunu **tüm z boyunca** |x| < 150 m bandında sıfırlıyor. Bu, vadiyi kapatan dağın ortasında ~300 m genişliğinde ormansız, bembeyaz dikey bir şerit bırakır. Ek olarak `TerrainShape.Height` içindeki sırt gürültüsü genliği (`170 · Smooth(120, 450, ax)`) merkez bantta sıfır. Kapanma bölgesinde (`close` lerp'i) merkez yüzey bu yüzden pürüzsüz ve tek düze kalıyor. Öneri: (1) |wx| maskesini yalnızca pist bölgesiyle sınırla (`wz < ZEnd + 100`) veya maskeyi pist eksenine uzaklıkla hesapla, (2) kapanma bölgesinde genliği x'ten bağımsız yap: `amp = max(170·Smooth(120,450,ax), 200·Smooth(ZEnd+200, ZEnd+700, z)) + 160·Smooth(0,500,ZStart−z)`.

Aşağıdaki her öneri şu biçimde: **Neden / Nasıl / Etki / Zorluk / Dosyalar**.

---

### G1. Işık ve gölge

**Neden:** 38° güneş Mart öğlesine uyar. Alplerde (~46–47° enlem) Aralık–Ocak öğlesinde güneş yüksekliği ~19–22°. Alçak güneş fitilleri, tümsekleri ve kar dokusunu yan ışıkla okutur, uzun ağaç gölgeleri pist üzerine "çizgili" desen düşürür. Gerçek yayınlarda en tanıdık görüntülerden biri budur. Şu an pist düz ve aşırı parlak.

**Nasıl** (`SceneLook.SetupSun`, `SetupPipeline`):
- Güneş: yükseklik 20–25°. Önceki denemede alçak güneş tam yandan geldiği için sağ vadi duvarı pisti gölgede bırakmıştı. Çözüm, güneşi **önden ve yandan** (vadinin aşağı tarafından) vermek: `Quaternion.Euler(22f, -130f, 0f)`. Işık sola ve yukarı doğru ilerler, güneş kameranın sağ önünde durur. Gerekçe (17° eğim, 22° güneş için `N·L`): pist yüzeyi aşağıya, +z yönüne baktığı için **arkadan** gelen alçak güneş pisti sıyırarak aydınlatır (`N·L ≈ 0,09`, pist kararır). Tam yandan `≈ 0,36`, önden-yandan `≈ 0,53` (şimdiki 38° ayarında ≈ 0,61). Güneş tarafında arazi pistle birlikte alçaldığı için vadi duvarları gölge düşürmez (kaba hesap: 300 m'deki duvar tepesi güneş ışınının ~80 m altında kalıyor). Ek kazanç: kamera hafifçe güneşe karşı baktığı için parıltı ve buz yansıması belirginleşir, kapı ve ağaç gölgeleri kameraya doğru uzanır ve derinlik verir. Yan bileşen, boyuna uzanan ratrak fitillerini de okutur.
- Renk: alçak güneş biraz daha sıcak `(1.0, 0.93, 0.84)`, yoğunluk 1,8–2,2 (pozlama G2'de dengelenir).
- Gölge kaskatları: `urp.shadowCascadeCount = 4`, bölmeler ~%6 / %18 / %45, `shadowDistance` 130 → **220 m**, çözünürlük 4096. Böylece pist kenarındaki ağaç gölgeleri ileride kesilmez. `urp.shadowDepthBias` ve `shadowNormalBias` ince direklerde "peter-panning" olmayacak şekilde ayarlanmalı.
- **SSAO / GTAO:** URP SSAO Renderer Feature: ağaç dipleri, seyirciler, kayakçının bacak arası, start kulübesi köşeleri ([belgeler](https://docs.unity3d.com/Manual/urp/ssao-renderer-feature-reference.html)). Unity 6.7 için URP'de **GTAO** modu duyuruldu (SSAO override'ında Mode = GTAO, compute yolu ve zamansal birikim önerilir) ([duyuru](https://discussions.unity.com/t/preview-of-urp-ground-truth-ambient-occlusion-gtao/1724061/1)). Sürümünüzde varsa GTAO kullanın. Yoksa SSAO: Intensity 0,6, Radius 0,4, Downsample açık. Kar çok açık renkli olduğu için AO kar üzerinde zayıf tutulmalı (kar ışığı geri yansıtır).
- **Yansıma probu:** Pist ortasına bir Reflection Probe (Baked, kutu boyutu tüm pist bölgesi), kayakçı kaskı, gözlük, kapı direkleri ve buz hattının parlaması için ortamı yansıtsın. Kod: `var p = go.AddComponent<ReflectionProbe>(); p.mode = ReflectionProbeMode.Baked; p.size = …; Lightmapping.BakeReflectionProbe(p, path)`.
- **Kar sekmesi (bounce):** Karın albedo'su ~0,8–0,9. Gölgedeki yüzeyler yerden çok ışık alır. Trilight `ambientGroundColor` (0,52) → 0,62–0,68. Kayakçının alt yüzü ve ağaç altları daha doğal aydınlanır.

**Etki:** Yüksek · **Zorluk:** S · **Dosyalar:** `SceneLook.cs`

---

### G2. Pozlama, tonlama ve renk

**Neden:** Kar sahnelerinde en sık hata, karın neredeyse saf beyaza (1,0) çıkması ve detayın kaybolması. Gerçek fotoğrafta güneşli kar ~0,85–0,92 görüntü değerinde durur. Parıltı ve buz yansıması 1'in üstüne çıkıp bloom üretmeli.

**Nasıl** (`SceneLook.SetupVolume`):
- `postExposure` 0,1 → −0,1…−0,3 (güneş yoğunluğu artırıldıysa). Hedef: güneşli pist karı ~0,88.
- Tonlama: Neutral iyi bir başlangıç. ACES daha "sinematik" kontrast ve doygunluk verir. İkisini de G9'daki tekrar kameralarıyla karşılaştırın. Kar için ACES'in vurgu sıkıştırması genelde daha doğal.
- **Bölünmüş tonlama** (Split Toning veya Shadows Midtones Highlights): gölgeler hafif mavi `(0.93, 0.97, 1.08)`, vurgular hafif sıcak. Kış fotoğraflarının karakteristik "sıcak güneş, mavi gölge" ayrımı.
- `WhiteBalance.temperature` −8 → −4 (bölünmüş tonlama ile mavi zaten geliyor, genel sahne fazla soğuk olmasın).
- Bloom: eşik 1,05 → 1,1, yoğunluk 0,3 → 0,15. Yalnız parıltı ve güneş yansımaları taşsın.
- **Screen Space Lens Flare** (URP 17): güneşe karşı bakan kamera açılarında hafif ([belge](https://docs.unity3d.com/Manual/urp/shared/lens-flare/post-processing-screen-space-lens-flare.html)). Yoğunluk düşük.
- **Film grain** çok hafif (0,1–0,15): büyük beyaz alanlarda bantlanmayı (banding) kırar.
- **Alan derinliği (DoF):** yalnız tekrar kameralarında (tele çekimde arka plan bulanıklığı yayın görüntüsü hissi verir).

**Etki:** Yüksek · **Zorluk:** S · **Dosyalar:** `SceneLook.cs`

---

### G3. Gökyüzü, bulutlar ve bulut gölgeleri

**Neden:** Gökyüzü şu an görünmüyor (G4 ile birlikte açılacak). Açıldığında tek düze prosedürel gökyüzü yapay durur. Hareket eden bulut gölgeleri dağ yamaçlarında ölçek ve canlılık hissinin en ucuz kaynağı.

**Nasıl:**
- **Özel gökyüzü shader'ı** (`Assets/Shaders/Gokyuzu.shader`, HLSL, URP'de Skybox olarak çalışır):
  - Gradyan: görüş yüksekliğine göre zenit `(0.16, 0.32, 0.66)` → ufuk `(0.74, 0.82, 0.92)`. Ufuk rengi **sis rengiyle aynı olmalı** (G4'teki hava perspektifiyle dikişsiz birleşir).
  - Güneş çevresinde Mie parlaması: Henyey–Greenstein `g ≈ 0,76`, güneş diski.
  - Bulutlar: yön vektörünü kubbeye izdüşür `uv = dir.xz / (dir.y + 0,12)`. İki katman fbm: kümülüs (eşik + smoothstep, yumuşak kenar) ve sirrüs (bir eksende gerilmiş, düşük opaklık). Basit aydınlatma: bulut içine güneş yönünde 2–3 örnek ile yoğunluk farkı, aydınlık kenar sıcak, gövde gri-mavi. Zamanla kayma (rüzgâr).
  - Kaynak tekniği: iki fbm katmanı, eşik ve smoothstep ([GameDev.net örneği](https://gamedev.net/shaderlab/25-procedural-clouds/)), prosedürel gökyüzü yazısı ([J. Boysen](https://medium.com/@jannik_boysen/procedural-skybox-shader-137f6b0cb77c)).
- **Bulut gölgeleri:** Yönlü ışığa **light cookie**. URP'de yönlü ışık cookie'si 2B doku kullanır, boyut ve ofset ayarlanabilir, ofset canlandırılarak desen ışığı döndürmeden kaydırılabilir ([URP Light belgesi](https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.0/manual/light-component.html)).
  - `ProceduralTextures.CloudCookie()`: 512×512, dikişsiz fbm, değer aralığı 0,6–1,0 (gölge tam karanlık olmasın), `Kind.Linear`, wrap Repeat.
  - `sun.cookie = tex; var ad = sun.GetUniversalAdditionalLightData(); ad.lightCookieSize = new Vector2(900, 900);`
  - Çalışma zamanında küçük bir `CloudShadowDrift.cs`: `ad.lightCookieOffset += windDir * speed * Time.deltaTime`.
  - URP Asset'te Light Cookies açık olmalı. Pist üzerinde gölge çok sık geçerse oynanışı rahatsız eder, bu yüzden yoğunluk düşük ve bulutlar seyrek olmalı. Hava durumu (M4) ile bağlanabilir.

**Etki:** Orta–Yüksek · **Zorluk:** M (gökyüzü), S (cookie) · **Dosyalar:** yeni `Gokyuzu.shader`, `SceneLook.SetupSky/SetupSun`, `ProceduralTextures`, yeni `CloudShadowDrift.cs`

---

### G4. Ufuk, dağlar ve arazi

**Neden:** Görüntülerde vadi sonundaki dağ çok yakın ve yüksek. Kadrajı kapatıyor, gökyüzü görünmüyor, "kase içinde" hissi var. Gerçek bir start alanından vadiye bakınca karşı zirveler 5–15 km uzakta, ufkun birkaç derece üstünde ve belirgin biçimde mavi-pus ile soluklaşmış görünür. Uzak yamaçlardaki lekeli görünümün nedenleri: (a) makro doku dik yüzeylerde xz izdüşümüyle geriliyor, (b) dış arazi ızgarası 60 m'ye kadar seyreliyor ve sırt ayrıntısı kayboluyor, (c) uzak arazide gölge yok (gerçek zamanlı gölge 130 m'de bitiyor), (d) orman ve kaya kuşakları yok.

**Nasıl:**
1. **Biçim** (`TerrainShape`):
   - `WallHeight` 420 → 220–260 m (pist yakınında). Duvarlar pistten uzaklaştıkça yükselsin: `Lateral` içinde ikinci bir terim, 600–1500 m'de +300–500 m.
   - Vadiyi kapatan dağı `ZEnd + 250…1000` yerine `ZEnd + 2500…6000`'e it. Arada vadi tabanı devam etsin (orman, açık alanlar).
   - **Uzak dağ halkası:** ayrı, düşük poligonlu bir mesh (yarıçap 6–15 km, 2–4 katman sırt silüeti, tepe noktaları 600–1500 m yüksekte). Gölge düşürmez, `Arazi` shader'ını "uzak" kipte kullanır (yalnız makro renk + güçlü sis). `cam.farClipPlane` 4500 → 16000 (`nearClipPlane` 0,25 kalabilir, derinlik hassasiyeti için uzak halka ayrı bir katmanda ve sisle örtülü olduğundan sorun çıkmaz).
   - Vadi sonu şerit düzeltmesi: 5.0'daki iki değişiklik.
2. **Ayrıntı:**
   - **Arazi normal haritası:** `TerrainShape.Height`'tan 2048×2048 (tüm alan için ~1,7 m/piksel) normal haritası üret (`ProceduralTextures.NormalsFromHeight` zaten var). Kaba ızgarada bile sırt ve oluklar keskin görünür. Dünya uzayı normal olarak üretip özel arazi shader'ında xz ile örneklemek en kolayı.
   - **Erozyon:** Editörde bir kez, uzak arazi yükseklik ızgarasında (1024²) damla tabanlı hidrolik erozyon ([SebLague, MIT](https://github.com/SebLague/Hydraulic-Erosion)). Gürültüden üretilmiş dağlar gerçek dağ oluk sistemine kavuşur. Sonucu bir yükseklik tablosu olarak sakla ve `Height(x, z)` dış bölgede bu tablodan okunsun (pist bölgesi değişmez, çarpışma zemini etkilenmez).
3. **Malzeme** (yeni `Assets/Shaders/Arazi.shader`, URP Lit tabanlı HLSL):
   - **Triplanar kaya:** eğim > ~35°'de kaya. Kaya dokusu kodla: fbm + sırtlı gürültü + yatay tabaka bantları, renk ve normal ([triplanar normal haritalama](https://bgolus.medium.com/normal-mapping-for-a-triplanar-shader-10bf39dca05a)).
   - **Kar örtüsü:** `kar = smoothstep(0.55, 0.75, N_ws.y + gürültü·0.15)`. Dik kayalarda kar şeritleri, düzlüklerde tam kar.
   - **Orman kuşağı:** ağaç sınırının altında, makro dokunun bir kanalında orman yoğunluğu. Uzaktan koyu yeşil-siyah bir kütle (gerçekte vadilerin en belirgin kontrastı). Yakında ağaç geometrisi bu kütlenin üstüne oturur (G8).
   - **Uzak gölgeler, seçenek A (önerilen ilk adım, S–M):** `TerrainMacro` içinde CPU ile güneş yönünde yükseklik alanı üzerinde ışın yürüterek (ray march) güneş görünürlüğü ve basit ufuk AO'su hesapla, yalnızca shader'ın **doğrudan güneş** terimini çarpacak ayrı bir kanala yaz. Gerçek zamanlı gölge mesafesinin (220 m) ötesinde bu kanala geç (yumuşak geçiş). Dağların büyük gölgeli yüzleri sıfır çalışma zamanı maliyetiyle gelir. Güneş sabit olduğu için sorun yok.
   - **Seçenek B (S–M, daha "doğru"):** Unity lightmapper ile **Shadowmask**. Gerçek zamanlı gölge Shadow Distance'a kadar, ötesinde pişirilmiş gölge ([Shadow Distance](https://docs.unity3d.com/Manual/shadow-distance.html), [Lighting Mode](https://docs.unity3d.com/Manual/lighting-mode.html)). Arazi bir yükseklik alanı olduğu için UV2 basit: `uv2 = ((x − X0)/W, (z − Z0)/D)` (çakışmasız). Ağaçlar statik gölge düşürücü, ışığı light probe'dan alır. Bilinen sınırlama: Shadow Strength yalnız gerçek zamanlı gölgeyi etkiliyor, geçişte fark oluşabilir ([sorun kaydı](https://issuetracker.unity3d.com/issues/the-shadowmask-mode-doesnt-take-the-shadow-strength-parameter-into-account)). Pişirme süresi kurulum süresine eklenir, ayrı bir "Işığı Pişir" menüsü olmalı.
4. **Yüksekliğe bağlı sis ve hava perspektifi:** Unity'nin üstel sisi her yükseklikte aynı. Vadilerde pus alçakta toplanır. URP **Full Screen Pass Renderer Feature** ile derinlikten dünya konumunu yeniden kurup analitik yükseklik sisi uygula ([belge](https://docs.unity3d.com/Manual/urp/renderer-features/renderer-feature-full-screen-pass.html), örnek proje [unitycoder/urpfog](https://github.com/unitycoder/urpfog)):
   ```
   Δy = y_nokta − y_kamera,  ρ(y) = ρ0 · e^(−(y − y0)/H)
   optik_derinlik = ρ0 · d · e^(−(y_kamera − y0)/H) · (1 − e^(−Δy/H)) / (Δy/H)
   sis = 1 − e^(−optik_derinlik)
   renk = lerp(sisRengi, güneşPusRengi, pow(saturate(dot(görüş, güneşYönü)), 8))
   ```
   Değerler: `H` ≈ 400–600 m, `ρ0` ≈ 0,0004–0,0007, `y0` = vadi tabanı. Uzak dağ halkası 10 km'de %60–75 sis, mavi-gri.

**Etki:** Yüksek · **Zorluk:** M (biçim ve normal haritası S, shader M, erozyon M) · **Dosyalar:** `TerrainShape.cs`, `EnvironmentBuilder.BuildTerrain`, `ProceduralTextures.TerrainMacro`, yeni `Arazi.shader`, `SceneLook.SetupCamera`, yeni `HeightFogFeature` (Renderer Feature ayarı + shader)

---

### G5. Kar shader'ı

**Neden:** Karın gerçek görünmesini sağlayan üç ipucu var: (1) gözle seçilen **parıltı** (güneşe göre açısı tutan tek tek kristaller), (2) gölgede ve ışık-gölge sınırında **mavi ton** ve yumuşak geçiş (ışığın karın içinde saçılması), (3) **farklı kar türleri**: ratrakla sıkıştırılmış pist (biraz gri, ince fitil, buzlu yerlerde parlak) ile toz kar (çok parlak, iri dalgalı, daha çok parıltı). Şu an pist ve çevre aynı URP Lit, parıltı yok.

**Nasıl** (yeni `Assets/Shaders/Kar.shader`):
- Başlangıç: URP paketindeki Lit shader'ının (`Lit.shader` + `LitForwardPass.hlsl`) bir kopyası. Bu Unity'nin kendi kodu, dış asset değil. Fragment'ta `InputData` ve `SurfaceData` hazırlanır, `UniversalFragmentPBR` çağrılır, sonra aşağıdaki terimler eklenir. ShadowCaster, DepthOnly, DepthNormals geçişleri korunmalı (SSAO ve gölge için). SRP Batcher uyumu için tüm malzeme özellikleri `CBUFFER_START(UnityPerMaterial)` içinde.
- **Parıltı** (Journey ve Wang & Bowles fikri, basitleştirilmiş):
  ```hlsl
  float Hash31(float3 p){ p = frac(p*0.1031); p += dot(p, p.yzx+33.33); return frac((p.x+p.y)*p.z); }
  float Sparkle(float3 posWS, float3 N, float3 V, float3 L, float dist)
  {
      float cell = 0.025 * (1 + dist * 0.03);          // uzakta hücre büyür, titreşim azalır
      float3 c = floor(posWS / cell);
      float pick = step(0.965, Hash31(c));               // kristallerin ~%3,5'i
      float3 j = float3(Hash31(c+17.1), Hash31(c+31.7), Hash31(c+47.3)) * 2 - 1;
      float3 n = normalize(N + j * 0.7);                 // rastgele yönlü kristal yüzü
      float3 H = normalize(L + V);
      float s = pow(saturate(dot(n, H)), 600) * pick;
      return s * 12 * saturate(1 - dist / 90);           // HDR, bloom'a taşar, uzakta söner
  }
  // renk += Sparkle(...) * mainLight.color * mainLight.shadowAttenuation * _SparkleStrength;
  ```
  Kamera hareket ettikçe parıltının yer değiştirmesi (görüşe bağlılık) gerçekçidir. Titreşim fazla olursa hücreyi mip benzeri iki ölçekte karıştır (Wang & Bowles'ın anti-aliasing yaklaşımı). Pistte `_SparkleStrength` düşük (sıkışmış kar), toz karda yüksek, buz hattında sıfır.
- **Yumuşak geçiş ve mavi saçılma:**
  ```hlsl
  float wrap = 0.3;
  float diff = saturate((dot(N, L) + wrap) / (1 + wrap));          // sarmalayan dağınık ışık
  float term = saturate(1 - abs(dot(N, L) * 2.5));                  // ışık-gölge sınırı
  float3 scatter = _ScatterColor.rgb * term * 0.25;                 // (0.55, 0.75, 1.0)
  ```
  Gölgedeki karın mavisi esas olarak gökyüzü ortam ışığından gelir. Shader'da ayrıca ortam terimini hafif maviye çek (`_ShadowTint`). Sonuç: gölgeler gri değil mavi, sınırlar yumuşak.
- **Fresnel parlaması:** Sıkışmış kar ve buz alçak açılarda parlar (güneşe karşı bakışta pistin "parlak çizgisi"). GGX zaten var. Pist bölgesinde `smoothness` 0,42 yerine iz haritasına bağlı 0,35 (gevşek kar) … 0,8 (kazınmış buz).
- **Fitil yönünde anizotropi** (isteğe bağlı): Ratrak fitilleri boyuna uzanan bir parlama bandı üretir. Basit yol: parlama hesabında normalin fitile dik bileşenini zayıflat.
- **Kar türü karışımı:** Pist ve arazi şu an ayrı alt mesh ve keskin sınır. Bunun yerine köşe rengi (vertex color) ile yumuşak bir "pist maskesi" (ağların 1–3 m dışında ratrak kenarı: hafif kabarık sırt, fitil biter, toz kar başlar). `EnvironmentBuilder.BuildTerrain` köşe rengini yazar.
- **İz haritası girdisi:** G6'daki dokuyu dünya xz ile örnekle: R (kazınmış buz) → albedo hafif koyu ve mavi, smoothness yüksek, fitil normali silinir. G (gevşek kar) → albedo daha parlak, smoothness düşük, iri normal gürültüsü. B (boya) → mavi albedo (G7).

**Etki:** Yüksek · **Zorluk:** M–L · **Dosyalar:** yeni `Assets/Shaders/Kar.shader` ve ortak `KarOrtak.hlsl` (Arazi ve Ağaç shader'larıyla paylaşılır), `GfxMaterials` (shader'a göre malzeme kurulumu), `TestTrackBuilder.CreateMaterials`, `EnvironmentBuilder.BuildTerrain` (köşe rengi)

---

### G6. Kalıcı pist iz haritası

**Neden:** Gerçek bir GS pistinin en tanıdık görüntüsü: kapıların iç direğine yakın geçen, kayak kenarlarının kazıdığı parlak, buzlu, hafif mavi bir hat, dönüş çıkışlarında savrulmuş gevşek kar yığınları ve 1. manştan kalan izler. Şu an bunun yerini statik bir buz şeridi mesh'i (`BuildRacingLine`) ve 6 saniyede solan `TrailRenderer`'lar tutuyor. Aynı teknik, mobil kayak oyunu geliştiricilerinin "tek büyük iz dokusu" yöntemi ve kar deformasyonu sunumlarındaki dokuya yazma yaklaşımıyla aynı.

**Nasıl** (yeni `Assets/Scripts/Effects/TrackSurfaceMap.cs`):
- **Doku:** Pist bölgesini kaplayan bir `RenderTexture`. Genişlik `trackWidth + 10` = 60 m, boy `length + 150` ≈ 1050 m. Çözünürlük 512 × 8192, `RenderTextureFormat.ARGB32` (~16 MB) veya iki kanal yeterliyse `RG16` (~8 MB). Piksel ≈ 12 cm. Dünya → UV: `u = (x + W/2)/W`, `v = (z − z0)/L`. Kanallar: **R** kazınma (buz), **G** gevşek kar, **B** mavi boya, **A** yaş (solma için isteğe bağlı).
- **Yazma (stamping):** Her karede her kayak için önceki ve şimdiki konum arasında yönlü bir dikdörtgen çiz. `CommandBuffer.SetRenderTarget(rt)` + `DrawMesh(quad, matrix, stampMat)` + `Graphics.ExecuteCommandBuffer`. Damga malzemesi `BlendOp Max` (izler birikir, taşmaz).
  - Carving: ince (6–8 cm), R yüksek.
  - Kayma: geniş (30–60 cm, kayma açısıyla orantılı), R orta + dönüşün dışına doğru 0,5–1,5 m G yığını.
  - Düşüş: geniş G lekesi.
- **Shader:** Kar shader'ı (G5) dokuyu `_TrackMap` olarak okur. Normal için R kanalından sonlu farkla oluk eğimi (`ddx`/`ddy` yerine doku komşuları).
- **Kalıcılık:** 1. ve 2. manş arasında temizleme. Yarış sonunda kaydet (isteğe bağlı).
- **Önceki yarışçılar:** `ReferenceTimeBot` en iyi yolunu `TrackLayout`'ta bir nokta dizisi olarak saklasın (`List<Vector3> racingLine`). Yarıştan önce N = 15–30 "sanal yarışçı" için bu yolu yanal gürültüyle (σ = 0,3–0,6 m, kapı yakınında daha dar) damgala. Sonuç: gerçekçi biçimde aşınmış, kapı içlerinde yoğunlaşan bir yarış hattı. Start numarası arttıkça (F8) damga sayısı ve G yığınları artar.
- **Mevcutların akıbeti:** `BuildRacingLine` (buz şeridi mesh'i) kaldırılabilir. `TrailRenderer`'lar kısa süreli "taze iz" için kalabilir ya da tamamen kaldırılabilir (çift iz olmasın).

**Etki:** Yüksek (görsel + hat okuma) · **Zorluk:** M · **Dosyalar:** yeni `TrackSurfaceMap.cs`, yeni `Assets/Shaders/IzDamga.shader`, `Kar.shader`, `ReferenceTimeBot.cs` (yol kaydı), `TrackLayout.cs` (yol alanı), `TestTrackBuilder.BuildSkier` (iz kurulumu), `EnvironmentBuilder.BuildRacingLine` (kaldırma)

---

### G7. Mavi boya çizgileri ve kapı işaretleri

**Neden:** Gerçek yarışlarda kapılar arasında ve eğim boyunca mavi boya çizgileri var. Düz ışıkta eğimi ve derinliği okutuyorlar. Oyunda hem gerçekçilik ayrıntısı hem de hat okumaya doğal bir yardım (HUD okları gerekmez).

**Nasıl:** İz haritasının B kanalına, pist kurulduğunda bir kez boya:
- Her kapı çifti arasında, iç direklerden 1–2 m dışarıda, düşüş hattına dik kesik çizgiler (genişlik 15–25 cm, uzunluk 3–6 m).
- Dik bölümlerin başında ve kırık eğimlerde eğim boyunca çizgiler (derinlik algısı).
- Her direğin dibinde küçük boya lekesi (kapı yerini uzaktan okutur).
- Kar shader'ı B kanalını albedo'yu maviye `(0.15, 0.35, 0.85)` çekerek uygular. Kayak izleri (R) boyayı zamanla siler: `B *= (1 − R·0,5)`.
- Alternatif: URP **Decal Renderer Feature** + Decal Projector ([belge](https://docs.unity3d.com/Manual/urp/renderer-feature-decal-reference.html)). Ancak iz haritası zaten varsa ek decal geçişine gerek yok, daha ucuz.

**Etki:** Orta–Yüksek · **Zorluk:** S (G6 varsa) · **Dosyalar:** `TrackSurfaceMap.cs`, `Kar.shader`

---

### G8. Ağaçlar ve orman

**Neden:** Görüntülerdeki çizgi film hissinin ana kaynağı: (a) koni yığını siluet ve yatay beyaz kar bantları, (b) tek renk, (c) düzgün serpiştirme (gerçek orman kümelenir, yoğun ve koyu bir kütle oluşturur), (d) uzakta ormanın yoğunluk kazanmaması. 1600 ağaç ~80 hektara yayılmış durumda. Gerçek bir ladin ormanı hektarda yüzlerce ağaç içerir.

**Nasıl:**
1. **Yakın ağaç (LOD0), kart tabanlı ladin** (`EnvironmentBuilder.TreeVariant` yerine):
   - Gövde: 6 kenarlı silindir (var), alt kısımda kısa görünür.
   - **Dal katmanları (whorl):** her katmanda 5–8 dal. Her dal, aşağı doğru sarkan, eğri bir şerit kart (2–3 bölümlü quad şeridi, uca doğru daralır ve 15–35° sarkar). Üst katmanlarda dallar kısa ve dik. Ladinin sivri silueti yalnızca dal boylarıyla elde edilir.
   - **İç gövde kütlesi:** dalların içinde koyu, opak, düşük poligonlu bir koni. Kartların arasından gökyüzü görünmesin.
   - **İğne dokusu, kodla:** `ProceduralTextures.SpruceBranch()`, 256×512 RGBA. Merkezde ince dal çizgisi, iki yana 30–50° açıyla binlerce kısa iğne çizgisi (koyu mavi-yeşil `(0.10, 0.20, 0.15)`, rastgele ton), alfa ile. Normal haritası iğne yönünden. 2–3 varyant bir atlasta.
   - **Kar:** ayrı geometri yerine shader'da. Kartın dünya normali yukarıya baktıkça ve dal ucu yakınında kar: `kar = smoothstep(0.35, 0.7, N_ws.y) · gürültü · _SnowAmount`. Kar dokusu iğnelerin üstünde topaklar hâlinde.
   - Ağaç başına renk ve kar miktarı çeşitliliği: köşe renginin alfa ve RGB kanallarında (birleştirilmiş chunk mesh'te ücretsiz).
   - Hafif rüzgâr sallanması: köşe yüksekliğiyle orantılı, düşük frekanslı sinüs (uzakta kapalı).
   - Arkadan ışıkta iğnelerin hafif ışık geçirmesi (translucency): `saturate(dot(−L, V))^4 · 0,3 · yeşil`.
   - MSAA ile alfa kesmeli kartlarda **alpha-to-coverage** (`AlphaToMask On`) kenar titreşimini büyük ölçüde giderir ([belge](https://docs.unity3d.com/Manual/writing-shader-alpha-to-mask.html)).
2. **Orta mesafe (LOD1):** mevcut koni ağaçların sadeleştirilmiş, iğne renkli hâli (kar shader'dan).
3. **Uzak (LOD2), impostor:** Yeni `Editor/Graphics/ImpostorBaker.cs`. Her ağaç varyantını geçici bir sahnede, dik (orthographic) kamerayla 8 (veya 12) yatay açıdan bir `RenderTexture` atlasına işle: albedo + normal + alfa. `ProceduralTextures.Save` ile PNG yaz. Billboard shader'ı görüş açısına göre en yakın iki kareyi harmanlar. Daha gelişmiş seçenek octahedral impostor ([teknik](https://shaderbits.com/blog/octahedral-impostors)). Bu oyunda kamera hep yamaçtan aşağı ve hafif yukarıdan baktığı için yatay 8 açı + hafif eğim yeterli.
4. **Dağılım:**
   - Poisson disk (en az 2,5–4 m arayla) + düşük frekanslı küme gürültüsü (açıklıklar, sık gruplar).
   - Pist kenarında "orman saçağı": küçük (2–5 m) genç ağaçlar ve tek tük büyükler.
   - Çığ koridorları: yamaçtan inen ağaçsız şeritler. Kaya çıkıntıları, birkaç kuru ağaç.
   - Yoğunluk bütçesi: kamera yolunun ±150 m'si 6–8 bin LOD0/LOD1 ağaç. 150–1500 m arası 20–40 bin impostor (her biri 2 üçgen). Daha uzağı makro dokudaki orman kütlesi (G4).
5. **LOD yönetimi:** Ağaç başına `LODGroup` binlerce nesne demek. Bunun yerine **chunk düzeyinde** LOD: her 60×60 m'lik parça için LOD0, LOD1, LOD2 mesh'leri ve bir `LODGroup`. URP Asset'te LOD Cross Fade açık, geçişler kırpışmasın ([belge](https://docs.unity3d.com/Manual/lod/lod-transitions-lod-group.html)). Not: GPU Resident Drawer ile animasyonlu çapraz geçişte sorun bildirilmiş ([forum](https://discussions.unity.com/t/lod-crossfade-in-graphics-resident-drawer/1561993)). Sabit genişlikli geçişi deneyin.
6. Alternatif (çok sayıda uzak ağaç için): chunk mesh yerine `Graphics.RenderMeshInstanced` ile örnekleme ([belge](https://docs.unity3d.com/ScriptReference/Graphics.RenderMeshInstanced.html)).

**Etki:** Yüksek · **Zorluk:** L · **Dosyalar:** `EnvironmentBuilder.BuildForest/TreeVariant`, `MeshBuilder` (şerit kart, köşe rengi ve UV2 desteği), `ProceduralTextures` (iğne ve kar dokuları), yeni `Agac.shader`, yeni `ImpostorBaker.cs`, `TestTrackBuilder.CreateMaterials`

---

### G9. Kayakçı modeli ve prosedürel animasyon

**Neden:** `3_kayakci.png`'de görüldüğü gibi model kapsül ve silindirlerden, eklemlerde kopuk. Asıl sorun poz: `UpdateVisual` tüm bedeni ayak tabanından katı bir çubuk gibi `-steer × 40° × lean` kadar yatırıyor. Kayaklar `visualRoot` dışında olduğu için hiç kenara yatmıyor. Gerçek bir GS dönüşünde:
- **Yatma (inclination):** `tan φ = a_yanal / (g · cosα)`. 19 m/s'de R = 20 m: a = 18 m/s², φ ≈ 63°. Tepe yükte ~70°.
- **Açılanma (angulation):** kalça ve diz içeri. Kenar açısı yatmadan 5–15° fazla. Üst gövde bacaklardan daha dik (karşı eğilme), omuzlar eğime paralel, baş yatay görüşe yakın.
- **İç ve dış bacak:** Dış bacak uzun ve yüklü, iç bacak belirgin biçimde bükülü. Kenar açısı arttıkça iki ayak arasındaki yükseklik farkı `Δh ≈ ayak_aralığı · sin θ` (0,28 m aralık ve 60°'de ~0,24 m).
- **İç kayak önde:** 10–15 cm.
- **Geçiş:** Dönüşler arasında bacaklar kısalıp beden kayakların üstünden diğer tarafa geçer, çömelme döngüsel değişir.
- Eller önde, omuz genişliğinde. Batonlar kısa ve geriye doğru. Tuck'ta batonlar koltuk altında.

**Nasıl:**
1. **Hiyerarşi** (`TestTrackBuilder.BuildSkier`): `Kök → Kalça (Pelvis) → Bel → Göğüs → Boyun → Baş`, `Kalça → Uyluk_L/R → Kaval_L/R`, `Kök → KayakPlakası_L/R → Bot_L/R`. Kayaklar ayrı birer pivotta, uzun eksenleri etrafında dönebilsin. Kollar göğse bağlı.
2. **Fizikten poz parametreleri** (`SkierController.UpdateVisual` veya yeni `SkierPose.cs`):
   ```csharp
   Vector3 vDir = Vector3.ProjectOnPlane(velocity, visualNormal).normalized;
   float yawRate = Vector3.SignedAngle(prevVelDir, vDir, visualNormal) * Mathf.Deg2Rad / dt;
   prevVelDir = vDir;
   smoothYawRate = Mathf.Lerp(smoothYawRate, yawRate, 1f - Mathf.Exp(-8f * dt)); // gürültüyü süz
   float aLat = Speed * smoothYawRate;                                   // işaretli, + = sağa dönüş
   float gN = 9.81f * Vector3.Dot(Vector3.up, visualNormal);
   float incl = Mathf.Clamp(Mathf.Atan2(aLat, gN) * Mathf.Rad2Deg, -70f, 70f);
   float edge = Mathf.Clamp(incl * 1.15f, -75f, 75f);   // F6 varsa doğrudan fizikteki θ
   float pelvisRoll = -incl;                             // tüm beden yatması
   float chestRoll  = incl * 0.35f;                      // gövde geri dikleşir (açılanma)
   float headRoll   = incl * 0.3f;                       // baş yataya yakın
   ```
   Kayaklar `edge` kadar kendi uzun eksenleri etrafında döner. Kalça merkezi dönüşün içine kayar (yatma), ayaklar karla temasta kalır.
3. **Bacaklar, iki kemikli IK** (kendi kodumuz, paket gerekmez):
   ```csharp
   static Vector3 Knee(Vector3 hip, Vector3 ankle, float thigh, float shin, Vector3 forward)
   {
       Vector3 d = ankle - hip;
       float L = Mathf.Clamp(d.magnitude, 0.05f, thigh + shin - 0.001f);
       Vector3 dir = d / d.magnitude;
       float a = (thigh * thigh - shin * shin + L * L) / (2f * L);   // kalçadan diz izdüşümüne
       float h = Mathf.Sqrt(Mathf.Max(0f, thigh * thigh - a * a));
       Vector3 bend = Vector3.ProjectOnPlane(forward, dir).normalized; // diz öne bükülür
       return hip + dir * a + bend * h;
   }
   ```
   Uyluk ve kaval kemiği segmentleri `hip → knee → ankle` doğrultusuna hizalanır. İç bacakta ayak bileği hedefi Δh kadar yukarıda, bu yüzden diz kendiliğinden daha çok bükülür.
4. **Çömelme ve döngü:** `steer` (veya F6'da θ) işaret değiştirdiğinde geçiş fazı başlar: 0,25 s boyunca kalça 8–12 cm alçalır ve beden yandan yana geçer. Dönüşün orta-alt bölümünde en yüksek yük, kalça en alçakta. Tuck: gövde öne 40–50°, kalça çok alçak, eller çene önünde.
5. **Öne-arkaya:** İvmelenmede gövde hafif öne, kaymada ve frende geriye. Yüksek yük ve buzda bacaklarda küçük titreşim (chatter, F8 ile).
6. **Model:** Kapsüller yerine `MeshBuilder` ile kesiti eliptik, uca doğru incelen "lofted" uzuvlar (8–12 halka). Eklemde küre örtüşmesi. Daha iyisi: kodla üretilmiş tek parça **SkinnedMeshRenderer** (köşe ağırlıkları + `bindposes`, [belge](https://docs.unity3d.com/ScriptReference/Mesh-bindposes.html)), eklemlerde kopukluk olmaz. Ayrıntılar: GS botu (baldır ortasına kadar, 30 cm), kayak plakası ~4–5 cm yüksek, kayak boyu 1,93 m ve ucu kalkık, sırt koruyucu çıkıntısı, kask arkası uzun, gözlük kayışı, ön kol koruması, tulumda renk panelleri (köşe rengi veya kodla üretilen desen dokusu, logosuz).
7. **Düşüş:** Şu an sabit −80° yuvarlanma. Yerine kısa bir "takla + kayma" dizisi: hızla birkaç kez yuvarlanma, sonra yan yatarak kayma, kar patlaması (var) ve iz haritasına G lekesi.

**Etki:** Yüksek · **Zorluk:** M (poz ve IK), L (skinned mesh) · **Dosyalar:** `SkierController.UpdateVisual` (veya yeni `SkierPose.cs`), `TestTrackBuilder.BuildSkier`, `MeshBuilder` (loft), `SkierEffects` (kenar açısına bağlı püskürme)

---

### G10. Kapılar ve ağlar

**Neden:** GS'de yarışçılar iç paneli omuz veya ön kolla iterek geçer. Panelin esneyip sallanarak geri gelmesi gerçek yarışın en tipik görüntülerinden biri ve aynı zamanda değerli bir geri bildirim. Ağlar uzaktan düz bir duvar gibi görünüyor, direkler arasında sarkma yok.

**Nasıl:**
- **Kapı esnemesi** (yeni `GateFlex.cs`, her kapıya): taban pivotlu açısal yay. `θ'' = −k·θ − c·θ'`, `k` ≈ 60, `c` ≈ 6 (≈ 1 s'de durulur). Kayakçının gövdesi iç direğe 0,45 m'den yakın geçerse `θ' += v · 0,04` (dönüşün dışına doğru, panel yatar ve döner). Panel kumaşında ufak dalgalanma (köşe shader'ında sinüs). "Pat" sesi (G-ses) ve kısa titreşim. Şu an her kapı 8 ayrı GameObject (direk + bez). Esneme için iç panel bir pivot altında toplanmalı.
- **Ağlar:** Direkler arasına katener sarkması `y(s) = y0 − sarkma · 4s(1 − s)` (sarkma 5–10 cm), mesh her taraf için tek parça. Alpha-to-coverage ile ağ gözleri uzakta da ağ gibi görünür (şimdi `mipMapsPreserveCoverage` doluluğu koruyor ama kenar sert). Ağ dibinde ratrak sırtı ve hafif kar birikintisi. Tehlikeli bölümlerde (dik geçişler) daha yüksek "A tipi" güvenlik ağları, bunlar biraz daha koyu kırmızı-turuncu.
- **Direkler:** Hafif rastgele eğim (±1°), çakıldıkları yerde küçük kar halkası (iz haritası G).

**Etki:** Orta · **Zorluk:** S–M · **Dosyalar:** yeni `GateFlex.cs`, `TestTrackBuilder.BuildGates/BuildNets/Panel`, `ProceduralTextures.Net`

---

### G11. Seyirciler ve bitiş alanı

**Neden:** 1500 seyirci renkli kutulardan oluşuyor ve hareketsiz. Bitiş alanı yarışın duygusal doruğu: kamera en uzun süre burada kalır (geri sayım, bitiş, sonuç).

**Nasıl:**
- `MeshBuilder` ile 4–6 düşük poligonlu insan varyantı (incelen gövde, kol, baş, bere, atkı; 150–300 üçgen): ayakta, kollar havada, alkışlayan, bayrak tutan, oturan. Mevcut kutu kişi yöntemiyle aynı biçimde chunk mesh'te birleştirilir.
- **Köşe animasyonu:** Yeni `Seyirci.shader`. Köşe renginin alfa kanalında animasyon ağırlığı (kollar 1, gövde 0,2, ayaklar 0). Kişi başına faz (UV2'de rastgele değer): `offset.y += sin(t·ω + faz) · 0,05 · ağırlık`. Kayakçı bitişe yaklaşınca genlik artsın (global shader değişkeni `_CrowdExcitement`).
- Bayraklar ve flamalar (logosuz, kurgusal renkler veya ülke renkleri), shader ile dalgalanma. İnek çanı ve kalabalık sesi (prosedürel: bant geçiren gürültü + rastgele çan tonları, [OnAudioFilterRead](https://docs.unity3d.com/ScriptReference/MonoBehaviour.OnAudioFilterRead.html)).
- Bitiş alanı ayrıntıları: TV kamera platformları, zamanlama kulübesi, sporcu çıkış koridoru, soğuk nefes buharı (çok hafif parçacık).
- Uzak seyirciler (ör. pist kenarındaki dağınık gruplar) için LOD: kutu sürümü yeterli.

**Etki:** Orta · **Zorluk:** M · **Dosyalar:** `EnvironmentBuilder.BuildFinishArea/SeatedPerson/StandingPerson`, yeni `Seyirci.shader`, `TestTrackBuilder.CreateMaterials`

---

### G12. Parçacıklar ve hava

**Neden:** Kar püskürmesi şu an ışıksız (`Particles/Unlit`). Gölgede bile parlak beyaz kalıyor ve tek tür parçacıktan oluşuyor.

**Nasıl** (`TestTrackBuilder.BuildSpray`, `SkierEffects`):
- İki katman: (1) **ince toz bulutu**: büyük, düşük alfa, uzun ömür (0,8–1,5 s), havada asılı kalır, rüzgârla sürüklenir. (2) **iri kar parçaları**: küçük, hızlı, yerçekimi 1,0, kısa ömür, yere düşünce kaybolur.
- Malzeme `Universal Render Pipeline/Particles/Simple Lit`: gölgede koyu, güneşte parlak. Işığa karşı bakışta (güneş arkadayken) parlak kenar.
- Püskürme yönü ve şiddeti kenar açısı ve kayma açısına bağlı (G9/F4'ten). Carving'de dar ve alçak bir "yelpaze", kaymada geniş bir perde.
- **Havada buz kristalleri** ("elmas tozu"): güneşe yakın bakışta çok az sayıda minik, parlayan parçacık. Soğuk, güneşli günlerin karakteristik ayrıntısı.
- Rüzgârla sürüklenen kar: sırtlarda ve pist kenarında yerden kalkan ince kar perdeleri (uzakta, seyrek).
- Kar yağışı ve düz ışık (M4): kamerayı izleyen yerel parçacık kutusu, sis yoğunluğu artışı, güneş kapalı.

**Etki:** Orta · **Zorluk:** S–M · **Dosyalar:** `TestTrackBuilder.BuildSpray`, `SkierEffects.cs`, `GfxMaterials.ParticleAlpha` (Simple Lit sürümü)

---

### G13. Hız hissi

**Neden:** Araştırmalar, geometrik görüş açısını büyütmenin algılanan hızı belirgin biçimde artırdığını, güçlü hareket bulanıklığının ise algılanan hızı **düşürebildiğini** gösteriyor ([Springer, 2017](https://rd.springer.com/chapter/10.1007/978-3-319-55834-9_14)). Bir yarış oyunu geliştiricisi, hızla hafif değişen kamera bozulmasının aracı aynı boyda tutup çevreyi "akıttığını" anlatıyor ([Unreal röportajı](https://www.unrealengine.com/developer-interviews/how-formula-fusion-nailed-the-feeling-of-fast)).

**Nasıl** (`FollowCamera`, `SceneLook`):
- FOV 58° → 70° (var), Panini (G2/3.3) ile kenar gerilmesi giderilir.
- Hareket bulanıklığı yoğunluğunu artırma. 0,18 iyi, hatta 0,12'ye inilebilir.
- Kameraya yakın, hızla akan çok seyrek kar taneleri (kamera önünde 2–6 m'de, sadece > 20 m/s'de).
- Rüzgâr sesi `v²` ile (en etkili hız ipucu), kask içi uğultu.
- Titreşim: hızla birlikte kenar yüküne bağlı (şu an yalnız hıza ve kayma bayrağına bağlı). Buzda yüksek frekans, yumuşak karda düşük.

**Etki:** Orta · **Zorluk:** S · **Dosyalar:** `FollowCamera.cs`, `SceneLook.cs`, `SkierAudio.cs`

---

### 5.14 Grafik işleri için önerilen uygulama sırası

| Aşama | İşler | Görsel doğrulama |
|---|---|---|
| A (1–2 gün) | G1 + G2 (ışık, gölge, renk, SSAO), 5.0 şerit düzeltmesi, G4.1 biçim (duvarları alçalt, kapanan dağı uzaklaştır), uzak dağ halkası | Mevcut 6 açıdan görüntü alma yöntemi + gökyüzü görünen yeni bir "vadi ufku" açısı |
| B (3–4 gün) | G9 poz ve IK (model değişmeden), G10 kapı esnemesi | Tekrar kamerasıyla dönüş ortası yandan görüntü |
| C (4–6 gün) | G5 kar shader'ı + G6 iz haritası + G7 mavi çizgiler | Güneşe karşı ve güneş arkadan iki görüntü, 1. ve 2. manş sonrası pist |
| D (1–2 hafta) | G8 orman (kart, impostor, dağılım), G4 arazi shader'ı ve uzak gölge, G3 gökyüzü ve bulut gölgesi | Panorama ve vadi görüntüleri |
| E | G11 seyirciler, G12 parçacıklar, G9 model iyileştirmesi | Bitiş alanı görüntüsü |

Her aşamada FPS (bkz. 6) ölçülmeli. Görüntü karşılaştırması için aynı kamera konumları sabit tutulmalı.

---

## 6. Performans

**Hedef:** 1080p/1440p'de sabit 60 FPS (16,6 ms). GPU ~10–11 ms, CPU ~6 ms bütçe.

**Mevcut durumun tahmini yükü** (koddan):

| Kalem | Tahmin | Not |
|---|---|---|
| Arazi | Tek dev mesh (iç bölge 4 m × 2 m ızgara + dış bölge) | Tek parça olduğu için **görüş konisi dışında kalan kısmı ayıklanamıyor** (culling yok) |
| Orman | ~1600 ağaç × ~250 üçgen ≈ 400 bin üçgen, chunk'larda | LOD yok. Gölge mesafesi içindeki chunk'ların tamamı gölgeye çiziliyor |
| Seyirci | ~1500 × 4 kutu ≈ 72 bin üçgen, tek mesh | Sorun değil |
| Kapılar | ~27 kapı × 8 GameObject ≈ 216 | Ayrı ayrı çizim |
| Ağlar | Her 10 m'de 2 taraf × (direk + quad) ≈ 380 GameObject | Ayrı ayrı çizim, alfa kesmeli quad'lar gölge de düşürüyor |
| Kayakçı | ~45 primitive | Sorun değil |
| Gölge | 4096, 130 m, kaskat sayısı varsayılan | G1'de 220 m ve 4 kaskat önerildi, maliyet artar |
| Post | MSAA 4x + HDR + bloom + motion blur + vinyet | Makul |

**Öneriler:**
1. **GPU Resident Drawer + Forward+:** Unity 6'da çok sayıda MeshRenderer'ı GPU'dan çizer. URP Asset'te SRP Batcher açık, GPU Resident Drawer = Instanced Drawing, Universal Renderer'da Rendering Path = Forward+, BatchRendererGroup shader stripping = Keep All. GPU occlusion culling için Render Graph uyumluluk modu kapalı olmalı ([GPU Resident Drawer](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/gpu-resident-drawer.html), [GPU culling](https://docs.unity3d.com/6000.1/Documentation/Manual/urp/gpu-culling.html)). Belgeye göre CPU yükünü azaltır ama GPU yükünü biraz artırır, statik batching'i kapatmak ve Depth Priming'i Auto/Forced yapmak öneriliyor ([performans notları](https://docs.unity3d.com/Manual/urp/gpu-resident-drawer-performance.html)). Kod: `SceneLook.SetupPipeline` içinde URP Asset ve Renderer Data alanları (`gpuResidentDrawerMode` vb.). Kurulum menüsünden bir kez ayarlanabilir.
2. **Kapıları ve ağları birleştir:** `MeshBuilder` ile kapı başına tek mesh (kırmızı, mavi, direk, beyaz alt mesh'ler), ağlar taraf başına tek mesh. ~600 GameObject → ~60. Esneyen iç panel (G10) ayrı kalabilir.
3. **Araziyi parçala:** 200×200 m (iç) ve 500×500 m (dış) parçalar. Görüş konisi ayıklaması çalışır, gölge haritasına yalnız gerekli parçalar girer. Uzak parçalar `shadowCastingMode = Off` (uzak gölge G4'te pişirilmiş).
4. **Orman LOD'u ve gölge:** Gölgeyi yalnız LOD0/LOD1 düşürsün, impostor ve uzak chunk'lar gölgesiz. Kart ağaçlarda gölge geçişi için ayrı, sade bir gölge mesh'i (iç koni) kullanmak alfa testli gölge maliyetini azaltır.
5. **Gölge ayarı:** 4 kaskat, bölmeler ~%6/%18/%45, 220 m, 4096 (Yüksek), 2048 (Orta). Soft shadows Medium. Yumuşak gölge kalitesi URP Asset'ten.
6. **SSAO/GTAO:** yarım çözünürlük, Medium kalite. GTAO'da compute yolu ve zamansal birikim.
7. **Kenar yumuşatma:** MSAA 4x ince direkler ve ağlar için iyi, kart ağaçlarda alpha-to-coverage ile birlikte kullanın. GPU sınırına takılırsanız **STP** (Spatial-Temporal Post-processing) ile render ölçeği 0,77 ([belge](https://docs.unity3d.com/Manual/urp/stp/stp-upscaler.html)). STP TAA gerektirir, MSAA ile birlikte kullanılmaz. İnce direklerde TAA bulanıklaştırabilir, test edilmeli.
8. **Özel shader'lar:** SRP Batcher uyumlu (`UnityPerMaterial` CBUFFER), az anahtar kelime varyantı. Parıltı hesabı yalnız 90 m içinde (dallanma yerine mesafe ile çarpım), uzak arazide kapalı (ayrı LOD shader'ı veya `#pragma multi_compile_local _ _FAR`).
9. **İz haritası:** 512×8192 ARGB32 ≈ 16 MB, RG16 ile 8 MB. Kare başına 2–4 küçük damga çizimi önemsiz.
10. **Parçacıklar:** püskürmede ekran kaplamasına (overdraw) dikkat: kameraya çok yakın büyük parçacıkları kırp (`ParticleSystemRenderer.maxParticleSize` 0,5), toz katmanında parçacık sayısı düşük.
11. **CPU tarafı:** Fizik önemsiz (karede 2 raycast). F7'deki analitik normal raycast'i de kaldırır. `ResetTo` içindeki `GetComponentsInChildren` yalnız sıfırlamada çalıştığı için sorun değil. IMGUI HUD her karede bellek ayırabilir, M4'te UI Toolkit veya uGUI'ye geçişte dikkat.
12. **Kalite seviyeleri:** Düşük / Orta / Yüksek: gölge çözünürlüğü ve mesafesi, SSAO açık/kapalı, orman yoğunluğu ve LOD mesafeleri, parıltı açık/kapalı, render ölçeği.
13. **Ölçüm:** Profiler (CPU ve GPU modülleri), Frame Debugger, Rendering Debugger, Render Graph Viewer. Ölçüm, build'de (Development Build) ve sabit bir kamera yolunda (bot sürüşü ile tekrar edilebilir) yapılmalı. Bot, otomatik performans testi için ideal: her değişiklikten sonra aynı inişin ortalama ve en kötü %1 kare süresi kaydedilebilir.

---

## 7. Kaynaklar

**Oyunlar, incelemeler, geliştirici röportajları**
- PC Gamer, *Lonely Mountains: Snow Riders* incelemesi: https://pcgamer.com/games/sports/lonely-mountains-snow-riders-review
- OpenCritic, *Lonely Mountains: Snow Riders*: https://opencritic.com/game/17995/lonely-mountains-snow-riders
- Gaming Debugged, *Lonely Mountains: Snow Riders* (Xbox) incelemesi: https://gamingdebugged.com/2025/03/25/review-lonely-mountains-snow-riders-xbox
- PC Gamer, *Steep* incelemesi: https://pcgamer.com/steep-review
- 80.lv, *Grand Mountain Adventure* geliştirici röportajı: https://80.lv/articles/developing-a-ski-open-world-game-for-mobile
- 148Apps, *Grand Mountain Adventure* incelemesi: https://148apps.com/reviews/grand-mountain-adventure-review
- *Ski Challenge*, App Store sayfası ve kullanıcı yorumları: https://apps.apple.com/app/id1644653416
- Game Brain, *Ski Challenge* özeti: https://gamebrain.co/game/ski-challenge
- PC Games, *Ski Racing 2006* testi: https://www.pcgames.de/Ski-Racing-2006-featuring-Hermann-Maier-Spiel-33364/Tests/Ski-Racing-2006-429700/
- Gameswelt, *Ski Racing 2006* testi: https://www.gameswelt.de/ski-racing-2006-feat-hermann-maier/test/ski-racing-2006-feat-hermann-maier-1036
- Multiplayer.it, *Ski Racing 2006* incelemesi: https://multiplayer.it/recensioni/ski-racing-2006-recensione.html
- GamesRadar, *Winter Sports: The Ultimate Challenge* incelemesi: https://www.gamesradar.com/winter-sports-the-ultimate-challenge-review/2
- Pocket Gamer, *Ultimate Ski Racing* incelemesi: https://www.pocketgamer.com/ultimate-ski-racing/review
- Wikipedia, *Alpine Racer*: https://en.wikipedia.org/wiki/Alpine_Racer
- Unity forum, "Ski physics" başlığı: https://forum.unity.com/threads/ski-physics.394876/
- Unreal Engine röportajı, hız hissi: https://www.unrealengine.com/developer-interviews/how-formula-fusion-nailed-the-feeling-of-fast
- Algılanan hız, FOV ve hareket bulanıklığı çalışması (Springer, 2017): https://rd.springer.com/chapter/10.1007/978-3-319-55834-9_14

**Kayak fiziği ve spor bilimi**
- Komissarov, carving dönüşleri ve ideal carving sınırları (arXiv 1812.02539): https://arxiv.org/abs/1812.02539
- Jentschura & Fahrbach, ideal carving denklemi (arXiv physics/0310086): https://arxiv.org/abs/physics/0310086
- Majerič vd. 2022, elit SL/GS sporcularında rüzgâr tüneli CdA değerleri (Applied Sciences 12(2):902): https://www.mdpi.com/2076-3417/12/2/902
- Supej vd. 2012, GS'de aerodinamik direncin payı: https://www.pubmed.gov/23121340/
- Gilgien vd., Dünya Kupası disiplinlerinde kuvvetler ve hızlar: https://pmc.ncbi.nlm.nih.gov/articles/PMC4717412
- Supej & Holmberg 2019, *Recent Kinematic and Kinetic Advances in Olympic Alpine Skiing* (Frontiers in Physiology): https://www.frontiersin.org/articles/10.3389/fphys.2019.00111/full
- SL ve GS karşılaştırmalı vaka çalışması, zemin tepki kuvvetleri (ISBS bildirisi): https://ojs.ub.uni-konstanz.de/cpa/article/view/6526/5890
- GS parkur kurulumu ve dönüş yarıçapı/kuvvet (BJSM 2020): https://bjsm.bmj.com/content/early/2020/04/26/bjsports-2019-101692.full
- Kayak-kar sürtünmesi derlemesi: https://pmc.ncbi.nlm.nih.gov/articles/PMC8980609
- Wikipedia, *Giant slalom* (parkur ve ekipman kuralları): https://en.wikipedia.org/wiki/Giant_slalom
- FIS Uluslararası Yarışma Kuralları (ICR): https://assets.fis-ski.com/f/252177/bfc1f5fe48/icr_02072020.pdf

**Gerçek yarış ayrıntıları**
- NBC Olympics, mavi çizgiler: https://nbcolympics.com/post/233471
- Hahnenkamm, pist hazırlığı ve boya: https://hahnenkamm.com/en/news/it-all-boils-down-to-the-mix/
- Ratrak fitillerinin düz ışıkta görünürlüğü üzerine araştırma: https://pmc.ncbi.nlm.nih.gov/articles/PMC6463239
- Unofficial Networks, su enjeksiyonu: https://unofficialnetworks.com/2025/01/03/alpine-course-water-injection
- FIS, şampiyona pisti hazırlığı: https://www.fis-ski.com/inside-fis/news/2024-25/preparing-the-perfect-slope-for-the-saalbach-2025-fis-alpine-world-ski-championships
- Swissinfo, efsanevi bir pistin hazırlanışı: https://www.swissinfo.ch/eng/preparing-a-legend/2474586

**Grafik teknikleri**
- GDC 2013, *Sand Rendering in Journey*: https://gdcvault.com/play/1017742/Sand-Rendering-in
- A. Zucconi, Journey kum shader'ı çözümlemesi: https://www.alanzucconi.com/2019/10/08/journey-sand-shader-1/
- Wang & Bowles, *A Robust and Flexible Real-Time Sparkle Effect* (EGSR 2016): https://hal.archives-ouvertes.fr/hal-01327604
- GDC 2014, *Deformable Snow Rendering in Batman: Arkham Origins*: https://www.gdcvault.com/play/1020177/Deformable-Snow-Rendering-in-Batman
- Aynı sunumun slaytları: https://www.slideshare.net/colinbb/gdc2014-deformable-snow-rendering-in-batman-arkham-origins
- SIGGRAPH 2015, *Rendering Techniques in Rise of the Tomb Raider*: https://history.siggraph.org/learning/labs-rd-rendering-techniques-in-rise-of-the-tomb-raider
- SNOWFLOW kar demosu: https://raw.githubusercontent.com/Noniv/snowflow_demo/main/README.md
- 80.lv, UE5'te ayrıntılı kar shader'ı: https://80.lv/articles/setting-up-a-detailed-snow-shader-in-unreal-engine-5
- R. Brucks, octahedral impostor'lar: https://shaderbits.com/blog/octahedral-impostors
- GPU Gems 3, *True Impostors*: https://developer.nvidia.com/gpugems/gpugems3/part-iv-image-effects/chapter-21-true-impostors
- B. Golus, triplanar shader için normal haritalama: https://bgolus.medium.com/normal-mapping-for-a-triplanar-shader-10bf39dca05a
- Catlike Coding, triplanar mapping: https://catlikecoding.com/unity/tutorials/advanced-rendering/triplanar-mapping/
- S. Lague, hidrolik erozyon (MIT): https://github.com/SebLague/Hydraulic-Erosion
- Prosedürel bulut gürültüsü örneği: https://gamedev.net/shaderlab/25-procedural-clouds/
- J. Boysen, prosedürel gökyüzü shader'ı: https://medium.com/@jannik_boysen/procedural-skybox-shader-137f6b0cb77c

**Unity 6 / URP 17 belgeleri**
- GPU Resident Drawer: https://docs.unity3d.com/6000.3/Documentation/Manual/urp/gpu-resident-drawer.html
- GPU Resident Drawer performans notları: https://docs.unity3d.com/Manual/urp/gpu-resident-drawer-performance.html
- GPU occlusion culling: https://docs.unity3d.com/6000.1/Documentation/Manual/urp/gpu-culling.html
- URP Light bileşeni (cookie boyutu ve ofseti): https://docs.unity3d.com/Packages/com.unity.render-pipelines.universal@17.0/manual/light-component.html
- Decal Renderer Feature: https://docs.unity3d.com/Manual/urp/renderer-feature-decal-reference.html
- LOD geçişleri (cross-fade): https://docs.unity3d.com/Manual/lod/lod-transitions-lod-group.html
- GPU Resident Drawer ile LOD çapraz geçişi (forum): https://discussions.unity.com/t/lod-crossfade-in-graphics-resident-drawer/1561993
- SSAO Renderer Feature: https://docs.unity3d.com/Manual/urp/ssao-renderer-feature-reference.html
- URP GTAO önizleme duyurusu (Unity 6.7): https://discussions.unity.com/t/preview-of-urp-ground-truth-ambient-occlusion-gtao/1724061/1
- Full Screen Pass Renderer Feature: https://docs.unity3d.com/Manual/urp/renderer-features/renderer-feature-full-screen-pass.html
- URPFog örnek projesi: https://github.com/unitycoder/urpfog
- Shadow Distance: https://docs.unity3d.com/Manual/shadow-distance.html
- Lighting Mode (Shadowmask): https://docs.unity3d.com/Manual/lighting-mode.html
- Shadowmask ve Shadow Strength sorun kaydı: https://issuetracker.unity3d.com/issues/the-shadowmask-mode-doesnt-take-the-shadow-strength-parameter-into-account
- Alpha to coverage (AlphaToMask): https://docs.unity3d.com/Manual/writing-shader-alpha-to-mask.html
- STP upscaler: https://docs.unity3d.com/Manual/urp/stp/stp-upscaler.html
- Panini Projection: https://docs.unity.cn/Manual/urp/Post-Processing-Panini-Projection.html
- Screen Space Lens Flare: https://docs.unity3d.com/Manual/urp/shared/lens-flare/post-processing-screen-space-lens-flare.html
- Graphics.RenderMeshInstanced: https://docs.unity3d.com/ScriptReference/Graphics.RenderMeshInstanced.html
- MonoBehaviour.OnAudioFilterRead: https://docs.unity3d.com/ScriptReference/MonoBehaviour.OnAudioFilterRead.html
- Input System, Gamepad (titreşim): https://docs.unity3d.com/Packages/com.unity.inputsystem@1.11/manual/Gamepad.html
- Mesh.bindposes (kodla skinned mesh): https://docs.unity3d.com/ScriptReference/Mesh-bindposes.html
