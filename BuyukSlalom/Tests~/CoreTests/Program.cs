using System;
using System.Collections.Generic;
using System.Linq;
using BuyukSlalom.Core;
using BuyukSlalom.Core.Career;

static class Program
{
    static int fails = 0, passes = 0;
    static void Check(bool ok, string what) { if (ok) passes++; else { fails++; Console.WriteLine("BAŞARISIZ: " + what); } }
    static bool Near(float a, float b, float tol = 1e-3f) => Math.Abs(a - b) <= tol;

    static int Main()
    {
        TestOutdoorSpeaker();
        TestCsv();
        TestStrength();
        TestRealField();
        TestRaceSim();
        TestCareer();
        TestCalendarTracks();
        TestSecondRunOrder();
        TestSkills();
        TestCosmetics();
        TestSponsors();
        TestRaceProgress();
        Console.WriteLine($"\n{passes} başarılı, {fails} başarısız");
        return fails == 0 ? 0 : 1;
    }

    static void TestOutdoorSpeaker()
    {
        const int sr = 48000, F = 1024;
        // rms: verilen uzaklıkta sabit bir şarkı benzeri işaret (birkaç sinüs + gürültü), oturduktan sonra ölçülür.
        (float rms, float peak, bool ok) Run(OutdoorSpeaker sp, float dist, float inputGain, float seconds, bool silence = false)
        {
            var rnd = new Random(3); var buf = new float[F * 2]; double s = 0; int c = 0; float peak = 0f; bool ok = true;
            int blocks = (int)(seconds * sr / F);
            sp.Distance = dist; sp.Gain = 1f;
            for (int k = 0; k < blocks; k++)
            {
                for (int i = 0; i < F; i++)
                {
                    double t = (k * F + i) / (double)sr;
                    float x = silence ? 0f : inputGain * (float)(0.4 * Math.Sin(t * 1382) + 0.3 * Math.Sin(t * 5529) + 0.2 * Math.Sin(t * 22000) + 0.2 * (rnd.NextDouble() - 0.5));
                    buf[2 * i] = buf[2 * i + 1] = x;
                }
                sp.Process(buf, 2);
                foreach (var y in buf) { if (float.IsNaN(y) || float.IsInfinity(y)) ok = false; peak = Math.Max(peak, Math.Abs(y)); if (k > blocks / 2) { s += y * y; c++; } }
            }
            return ((float)Math.Sqrt(s / Math.Max(1, c)), peak, ok);
        }
        var near = Run(new OutdoorSpeaker(sr), 15f, 0.5f, 6f);
        var mid = Run(new OutdoorSpeaker(sr), 150f, 0.5f, 6f);
        var far = Run(new OutdoorSpeaker(sr), 350f, 0.5f, 6f);
        Check(near.rms > 1.8f * mid.rms && mid.rms > 1.6f * far.rms && far.rms > 0.002f, $"Hoparlör: yaklaştıkça güçlenir ({far.rms:0.000} < {mid.rms:0.000} < {near.rms:0.000})");
        Check(Run(new OutdoorSpeaker(sr), OutdoorSpeaker.Range + 1f, 0.5f, 2f).peak == 0f, "Hoparlör: menzil dışında tam sessiz");
        var loud = Run(new OutdoorSpeaker(sr), 15f, 1f, 8f);
        var quiet = Run(new OutdoorSpeaker(sr), 15f, 0.15f, 8f);
        Check(loud.rms / quiet.rms < 1.5f, $"Hoparlör: kısık ve yüksek kayıtlar dengelenir ({quiet.rms:0.000}, {loud.rms:0.000})");
        Check(near.ok && loud.ok && loud.peak < 1f, $"Hoparlör: taşma ve bozuk örnek yok (tepe {loud.peak:0.00})");
        var one = new OutdoorSpeaker(sr);
        Run(one, 15f, 0.5f, 4f);
        var tail = Run(one, 15f, 0f, 0.5f, true);
        var end = Run(one, 15f, 0f, 6f, true);
        Check(tail.rms > 0.003f && end.rms < 0.0005f, $"Hoparlör: şarkı kesilince yankı sürer, sonra söner ({tail.rms:0.0000}, {end.rms:0.00000})");
        float prev = 0f; bool mono = true;
        for (float d = 600f; d >= 0f; d -= 5f) { float l = OutdoorSpeaker.Loudness(d); if (l < prev) mono = false; prev = l; }
        Check(mono && Math.Abs(OutdoorSpeaker.Loudness(0f) - 1f) < 1e-4f, "Hoparlör: kazanç eğrisi kesintisiz artar");
    }

    static void TestCsv()
    {
        string csv = "\uFEFFSezon;Tarih;Yer;Sporcu_ID;İsim;Ülke;Doğum_Yılı;Durum;Manş1;Manş2\n" +
                     "2015/16;2015-10-25;Yer A;;Örnek Sporcu A;aut;1990;OK;1:08,45;1:09,10\n" +
                     "2015/16;2015-10-25;Yer A;;Örnek Sporcu B;SUI;1992;;68,90;\n" +
                     "2015/16;2015-10-25;Yer A;;Örnek Sporcu C;NOR;;DNF1;;\n" +
                     "2015/16;2015-10-25;Yer A;;Örnek Sporcu A;AUT;1990;OK;1:08,45;1:09,10\n" +
                     "2015;2015-12-01;Yer B;x1;Örnek Sporcu D;FRA;1995;XYZ;70;71\n" +
                     "abc;2015-12-01;Yer B;;Örnek Sporcu E;FRA;1995;OK;70;71\n";
        var w = new List<string>();
        var r = CsvRosterParser.Parse(csv, w);
        Check(r.races.Count == 1, "CSV: 1 yarış olmalı (bilinmeyen durumlu satır atlanmalı), bulunan " + r.races.Count);
        Check(r.athletes.Count == 3, "CSV: 3 sporcu olmalı, bulunan " + r.athletes.Count);
        var a = r.races[0].results.First(x => x.athleteId == "ornek-sporcu-a-1990");
        Check(Near(a.run1, 68.45f) && Near(a.run2, 69.10f), $"CSV: süre okuma 1:08,45 → {a.run1}");
        Check(r.athletes.First(x => x.id == "ornek-sporcu-a-1990").country == "AUT", "CSV: ülke büyük harfe çevrilmeli");
        var b = r.races[0].results.First(x => x.athleteId == "ornek-sporcu-b-1992");
        Check(b.status == "DNQ", "CSV: boş durum + yalnız 1. manş → DNQ, bulunan " + b.status);
        Check(w.Count == 3, "CSV: 3 uyarı beklenir (tekrar, bilinmeyen durum, sezon), bulunan " + w.Count + ": " + string.Join(" | ", w));
        Check(CsvRosterParser.TryParseTime("1:08.45", false, out float t) && Near(t, 68.45f), "Süre: 1:08.45");
        Check(!CsvRosterParser.TryParseTime("abc", true, out _), "Süre: geçersiz metin reddedilmeli");
        var wc = new List<string>();
        var rc = CsvRosterParser.Parse("sezon,tarih,yer,isim,ulke,mans1,mans2\n2016,d,v,X Y,ITA,60.5,61.5\n", wc);
        Check(rc.races.Count == 1 && Near(rc.races[0].results[0].run1, 60.5f) && wc.Count == 0, "CSV: virgül ayraçlı dosya");
    }

    static RosterFile SyntheticRoster(int races, int season = 2015)
    {
        var r = new RosterFile();
        r.athletes.Add(new AthleteRecord { id = "a", name = "A", country = "AUT", birthYear = 1990 });
        r.athletes.Add(new AthleteRecord { id = "b", name = "B", country = "SUI", birthYear = 1980 });
        r.athletes.Add(new AthleteRecord { id = "c", name = "C", country = "NOR", birthYear = 1995 });
        for (int i = 0; i < races; i++)
        {
            var race = new RaceRecord { season = season, date = $"d{i}", venue = "v" };
            race.results.Add(new ResultRow { athleteId = "a", status = "OK", run1 = 60f, run2 = 62f });
            race.results.Add(new ResultRow { athleteId = "b", status = "OK", run1 = 61.2f, run2 = 63.24f });
            race.results.Add(new ResultRow { athleteId = "c", status = i % 2 == 0 ? "DNF1" : "DNF2", run1 = i % 2 == 0 ? 0f : 63f });
            r.races.Add(race);
        }
        return r;
    }

    static void TestStrength()
    {
        var s = StrengthCalculator.Calculate(SyntheticRoster(10));
        var a = s.First(x => x.athleteId == "a");
        var b = s.First(x => x.athleteId == "b");
        var c = s.First(x => x.athleteId == "c");
        float W = StrengthCalculator.PriorWeight, P = StrengthCalculator.PriorGap;
        Check(Near(a.gap, (20 * 0f + W * P) / (20 + W)), $"Güç: A gap {a.gap}");
        Check(Near(b.gap, (20 * 0.02f + W * P) / (20 + W)), $"Güç: B gap {b.gap}");
        Check(a.points == 1000 && b.points == 800 && c.points == 0, $"Güç: puanlar {a.points}/{b.points}/{c.points}");
        // C: 5 yarışta 1. manşta DNF (1 deneme), 5 yarışta 1. manş bitti 2. manşta DNF (2 deneme): 10 hata / 15 deneme
        Check(Near(c.dnfRate, (10 + W * StrengthCalculator.PriorDnf) / (15 + W)), $"Güç: C dnf {c.dnfRate}");
        Check(a.dnfRate < 0.05f, "Güç: A hiç DNF olmadı, DNF oranı düşük olmalı");
        Check(Near(b.run2Delta, 0f, 1e-4f), $"Güç: B'nin 2. manş farkı değişmiyor, run2Delta {b.run2Delta}");
        var field = StrengthCalculator.SeasonField(s, 2015, 2);
        Check(field.Count == 2 && field[0].athleteId == "a" && field[1].athleteId == "b", "Güç: sezon kadrosu puana göre");
    }

    static void TestRealField()
    {
        var p = new RealFieldProvider(StrengthCalculator.Calculate(SyntheticRoster(6, 2015)));
        Check(p.FieldFor(2015, 50).Count == 3, "Kadro: veri olan sezon 3 sporcu");
        var later = p.FieldFor(2018, 50);
        Check(later.All(x => x.id != "b"), "Kadro: 1980 doğumlu B 2018'de 38 yaşında, kadroda olmamalı");
        var cNow = p.FieldFor(2015, 50).First(x => x.id == "c").gap;
        var cLater = later.First(x => x.id == "c").gap;
        Check(cLater < cNow, $"Kadro: genç C (20-23 yaş) gelişmeli: {cNow:0.0000} → {cLater:0.0000}");
        Check(new RealFieldProvider(null).FieldFor(2015, 50).Count == 0, "Kadro: veri yoksa boş");
    }

    static void TestRaceSim()
    {
        var rng = new Random(1);
        double sum = 0; int n = 0, dnf = 0;
        for (int i = 0; i < 20000; i++)
        {
            var f = RaceSim.RunFactor(0.02f, 0.006f, 0.1f, 0f, 0, rng);
            if (f.HasValue) { sum += f.Value; n++; } else dnf++;
        }
        Check(Math.Abs(sum / n - 1.02) < 0.001, $"RaceSim: ortalama {sum / n:0.0000} ≈ 1.02");
        Check(Math.Abs(dnf / 20000.0 - 0.1) < 0.01, $"RaceSim: DNF oranı {dnf / 20000.0:0.000} ≈ 0.10");
    }

    static void TestCalendarTracks()
    {
        var cs = new CareerSettings();
        var wc = Enumerable.Range(0, cs.worldCupRaces).Select(i => cs.TrackFor(LeagueTier.DunyaKupasi, i)).ToList();
        Check(wc[wc.Count - 1] == "Parkur_08_Final", "Takvim: Dünya Kupası'nın son yarışı final parkuru, bulunan " + wc[wc.Count - 1]);
        Check(wc.Take(wc.Count - 1).All(t => t != "Parkur_08_Final"), "Takvim: final parkuru yalnız son yarışta");
        var reg = Enumerable.Range(0, cs.regionalRaces).Select(i => cs.TrackFor(LeagueTier.Bolgesel, i)).ToList();
        Check(reg.All(t => t.StartsWith("Parkur_B")) && reg.Distinct().Count() == 3, "Takvim: bölgesel lig 3 bölgesel parkuru döndürür: " + string.Join(",", reg));
        var old = new CareerSettings { continentalTracks = new string[0] };
        Check(old.TrackFor(LeagueTier.KitaKupasi, 0) == CareerSettings.DefaultContinentalTracks[0], "Takvim: boş liste (eski kayıt) varsayılana döner");
        var s = CareerState.StartNew(new PlayerProfile { name = "T", country = "TUR", startSeason = 2016, startAge = 19 }, 42);
        Check(s.calendar.Count == cs.regionalRaces && s.calendar.All(r => r.trackId.StartsWith("Parkur_B")), "Takvim: yeni kariyerin bölgesel takvimi bölgesel parkurlarda");
    }

    static void TestSecondRunOrder()
    {
        var times = Enumerable.Range(1, 41).Select(i => i % 10 == 0 ? -1f : 60f + i).OrderBy(_ => _ * 7919 % 13).ToList();
        var o = RaceRules.SecondRunOrder(times, t => t);
        Check(o.Count == 30 && o[29] == 61f && o.All(t => t >= 0f), "2. manş: en hızlı 30 kalır, lider son start alır, DNF yok");
        Check(o.SequenceEqual(times.Where(t => t >= 0f).OrderBy(t => t).Take(30).OrderByDescending(t => t)), "2. manş: ters sıra");
        Check(RaceRules.SecondRunOrder(new[] { 3f, -1f, 1f, 2f }, t => t).SequenceEqual(new[] { 3f, 2f, 1f }), "2. manş: 30'dan az bitiren varsa hepsi kalır");
    }

    static void TestSkills()
    {
        var none = SkillEffects.None;
        Check(Near(none.carveRadius, 1f) && Near(none.turnLoss, 1f) && Near(none.dragTuck, 1f) && Near(none.balanceGain, 1f) && Near(none.lateral, 1f)
            && Near(none.fallTime, 1f) && Near(none.skidEfficiency, 1f) && Near(none.dragStanding, 1f), "Yetenek: seviye 0 fiziği değiştirmez");
        var max = SkillEffects.From(new[] { 10, 10, 10, 10, 10 });
        Check(max.carveRadius < 1f && max.carveSlip > 1f && max.dragTuck < 1f && max.balanceGain < 1f, "Yetenek: seviye 10 iyileştirir");
        Check(Near(max.PressureFor(1), 0f) && none.PressureFor(1) > none.PressureFor(5) && Near(none.PressureFor(20), 0f) && Near(none.PressureFor(-1), 0f), "Yetenek: baskı yalnız öndekilere, Zihinsel 10 sıfırlar");
        Check(Near(SkillEffects.From(new[] { 99 }).carveRadius, max.carveRadius), "Yetenek: seviye 10'da kırpılır, kısa dizi hata vermez");
        var p = new PlayerProgress();
        Check(p.AddXp(99) == 0 && p.AddXp(1) == 1 && p.pointsFree == 1 && p.xp == 0 && p.NextPointCost == 110, "Yetenek: ilk puan 100 XP, sonraki 110");
        Check(p.Improve(Skill.Denge) && p.Level(Skill.Denge) == 1 && !p.Improve(Skill.Denge), "Yetenek: puan yoksa geliştirilemez");
        Check(p.AddXp(1000000) == 49 && p.Maxed, "Yetenek: toplam 50 puanda durur");
        for (int i = 0; i < 20; i++) p.Improve(Skill.Denge);
        Check(p.Level(Skill.Denge) == 10 && p.pointsFree == 40, "Yetenek: seviye 10'u aşmaz, puan boşa gitmez");
        Check(PlayerProgress.XpForRace(1, 0, LeagueTier.Bolgesel) == 135 && PlayerProgress.XpForRace(1, 1, LeagueTier.Bolgesel) == 120 && PlayerProgress.XpForRace(-1, 0, LeagueTier.DunyaKupasi) == 25, "XP: birincilik 120 + temiz iniş 15, DNF 25");
        int prev = int.MaxValue;
        for (int r = 1; r <= 45; r++) { int x = PlayerProgress.XpForRace(r, 0, LeagueTier.KitaKupasi); Check(x <= prev && x > 25, $"XP: {r}. sıra bir öncekinden fazla kazandırmaz"); prev = x; }
        var camp = new PlayerProgress { money = 3200 };
        Check(camp.GoToCamp(LeagueTier.Bolgesel) == 1 && camp.money == 1700 && camp.GoToCamp(LeagueTier.Bolgesel) == 1 && camp.money == 200, "Kamp: para düşer, deneyim gelir");
        camp.money = 99999;
        Check(camp.GoToCamp(LeagueTier.Bolgesel) == -1 && camp.money == 99999, "Kamp: sezonda en çok 2");
    }

    static void TestCosmetics()
    {
        Check(CosmeticCatalog.All.Select(c => c.id).Distinct().Count() == CosmeticCatalog.All.Length, "Dolap: kimlikler benzersiz");
        Check(CosmeticCatalog.All.All(c => (c.source == CosmeticSource.Magaza) == (c.price > 0)), "Dolap: yalnız satılanların fiyatı var");
        Check(CosmeticCatalog.All.Where(c => c.source == CosmeticSource.Sponsor || c.source == CosmeticSource.Basari).All(c => c.howTo.Length > 0), "Dolap: satılmayan eşyanın nasıl kazanıldığı yazılı");
        foreach (LeagueTier t in Enum.GetValues(typeof(LeagueTier)))
            Check(CosmeticCatalog.Find(CosmeticCatalog.SponsorItemFor(t))?.source == CosmeticSource.Sponsor, "Dolap: her ligin sponsor eşyası var: " + t);
        Check(CosmeticCatalog.Find(CosmeticCatalog.ChampionHelmet) != null && CosmeticCatalog.Find(CosmeticCatalog.WorldChampionSuit) != null, "Dolap: şampiyonluk eşyaları var");
        var p = new PlayerProgress { money = 1500 };
        Check(p.Wear("tulum_mavi") && p.suit == "tulum_mavi", "Dolap: başlangıç eşyası giyilir");
        Check(!p.Wear("tulum_cam") && p.Buy("tulum_cam") && p.money == 300 && !p.Buy("tulum_cam") && p.Wear("tulum_cam"), "Dolap: alınmadan giyilmez, iki kez alınmaz");
        Check(!p.Buy("tulum_gece") && !p.Buy(CosmeticCatalog.ChampionHelmet) && p.money == 300, "Dolap: para yetmezse ya da satılık değilse alınmaz");
        var broken = new PlayerProgress { suit = "yok", helmet = null, goggles = "tulum_mavi", skills = new[] { 3 }, owned = null };
        broken.Repair();
        Check(broken.suit == CosmeticCatalog.DefaultSuit && broken.goggles == CosmeticCatalog.DefaultGoggles && broken.skills.Length == SkillInfo.Count && broken.skills[0] == 3 && broken.owned != null, "Dolap: bozuk kayıt onarılır");
    }

    static void TestSponsors()
    {
        foreach (LeagueTier t in Enum.GetValues(typeof(LeagueTier)))
            for (int seed = 0; seed < 200; seed++)
            {
                int races = new CareerSettings().RacesFor(t);
                var o = SponsorFactory.CreateOffers(t, races, new Random(seed));
                bool ok = o.Count == 4 && o.Select(x => x.brand).Distinct().Count() == 4 && o.Select(x => x.goal).Distinct().Count() == 4
                    && o.All(x => x.target >= 1 && x.target <= races && x.reward > x.signingBonus && x.signingBonus > 0)
                    && o.Count(x => x.cosmeticId.Length > 0) == 1 && o[3].cosmeticId.Length > 0;
                if (!ok) { Check(false, $"Sponsor: teklifler geçersiz ({t}, {seed})"); return; }
            }
        Check(true, "Sponsor: teklifler geçerli");
        var streak = SponsorFactory.Create("A", "a", SponsorGoal.KesintisizBitis, 0, LeagueTier.Bolgesel, 6);
        Check(streak.target == 3 && !streak.ApplyRace(5, 0) && !streak.ApplyRace(5, 0) && !streak.ApplyRace(-1, 0) && streak.progress == 0, "Sponsor: DNF seriyi sıfırlar");
        Check(!streak.ApplyRace(9, 0) && !streak.ApplyRace(9, 0) && streak.ApplyRace(9, 0), "Sponsor: üst üste 3 bitiş tamamlar");
        var clean = SponsorFactory.Create("A", "a", SponsorGoal.HatasizYaris, 0, LeagueTier.Bolgesel, 6);
        clean.ApplyRace(4, 1);
        Check(clean.progress == 0 && !clean.ApplyRace(30, 0) && clean.progress == 1, "Sponsor: kapı kaçırılan yarış sayılmaz");

        var p = new PlayerProgress { money = 0 };
        p.offers = SponsorFactory.CreateOffers(LeagueTier.Bolgesel, 6, new Random(3));
        var a = p.offers[0]; var b = p.offers[1]; var c = p.offers[2];
        Check(p.Sign(a) && p.Sign(b) && !p.Sign(c) && p.contracts.Count == 2 && p.offers.Count == 2 && p.money == a.signingBonus + b.signingBonus, "Sponsor: en çok iki anlaşma, imza parası ödenir");
        Check(!p.Sign(a), "Sponsor: aynı teklif iki kez imzalanmaz");
        var q = new PlayerProgress { money = 0 };
        var win = SponsorFactory.Create("W", "w", SponsorGoal.Galibiyet, 0, LeagueTier.Bolgesel, 6);
        win.cosmeticId = CosmeticCatalog.SponsorItemFor(LeagueTier.Bolgesel);
        var rank = SponsorFactory.Create("S", "s", SponsorGoal.SezonSirasi, 1, LeagueTier.Bolgesel, 6);
        q.offers.Add(win); q.offers.Add(rank); q.Sign(win); q.Sign(rank);
        int before = q.money;
        Check(q.ApplyRace(2, 0).Count == 0 && q.ApplyRace(1, 0).Count == 1 && q.money == before + win.reward && q.Owns(win.cosmeticId), "Sponsor: hedef tutunca ödül ve eşya gelir");
        Check(q.ApplyRace(1, 0).Count == 0 && q.money == before + win.reward, "Sponsor: ödül bir kez ödenir");
        var closed = q.CloseSeason(10);
        Check(closed.Count == 2 && closed.All(x => x.state == SponsorState.Tamam) && q.contracts.Count == 0, "Sponsor: sezon sırası hedefi sezon sonunda sonuçlanır");
        var late = new PlayerProgress();
        var hard = SponsorFactory.Create("S", "s", SponsorGoal.SezonSirasi, 2, LeagueTier.Bolgesel, 6);
        late.offers.Add(hard); late.Sign(hard);
        Check(late.CloseSeason(6)[0].state == SponsorState.Kacti, "Sponsor: sıra tutmazsa ödül yok");
    }

    static void TestRaceProgress()
    {
        var c = CareerState.StartNew(new PlayerProfile { name = "T", country = "TUR", startSeason = 2016, startAge = 19 }, 42);
        Check(c.progress.offers.Count == 4, "Gelişim: kariyer sponsor teklifleriyle başlar");
        List<RaceResultEntry> Field(float mine) => c.BuildField(null).Select(f => new RaceResultEntry(f.id, f.name, f.country, false, 100f + f.gap * 100f))
            .Append(new RaceResultEntry(CareerState.PlayerId, "T", "TUR", true, mine)).ToList();
        var rep = c.RecordRace(Field(50f));
        Check(rep.rank == 1 && rep.xp == 135 && rep.skillPoints == 1 && c.progress.pointsFree == 1 && c.calendar[0].playerRank == 1 && rep.racePoints == 100, $"Gelişim: birincilik raporu ({rep.rank}, {rep.xp}, {rep.skillPoints})");
        rep = c.RecordRace(Field(-1f), 2);
        Check(rep.rank == -1 && rep.xp == 25 && c.calendar[1].playerRank == -1 && c.calendar[2].playerRank == 0, "Gelişim: DNF raporu ve takvim");
        while (!c.SeasonFinished) c.RecordRace(Field(50f));
        var sum = c.EndSeason(null);
        Check(sum.rank == 1 && sum.unlocked.Contains(CosmeticCatalog.ChampionHelmet) && c.progress.Owns(CosmeticCatalog.ChampionHelmet), "Gelişim: lig birinciliği altın kaskı açar");
        Check(!c.progress.Owns(CosmeticCatalog.WorldChampionSuit), "Gelişim: kristal küre yalnız Dünya Kupası'nda");
        Check(c.progress.offers.Count == 4 && c.progress.contracts.Count == 0 && c.lastRace.rank == 0, "Gelişim: yeni sezonda yeni teklifler, rapor sıfırlanır");
        var cut = CareerState.StartNew(new PlayerProfile(), 9);
        var cutRep = cut.RecordRace(new List<RaceResultEntry> { new RaceResultEntry(CareerState.PlayerId, "T", "TUR", true, -1f) }, 0, true);
        Check(cutRep.rank == -2 && cut.calendar[0].playerRank == -2 && cutRep.xp == 25, "Gelişim: ilk 30 dışı DNF'den ayrı görünür");
        var old = CareerState.StartNew(new PlayerProfile(), 7);
        old.version = 1; old.progress = null; old.lastRace = null;
        old.Repair();
        Check(old.progress.offers.Count == 4 && old.lastRace != null && old.version == 2, "Gelişim: eski kayıt onarılır");
    }

    static void TestCareer()
    {
        var real = new RealFieldProvider(StrengthCalculator.Calculate(SyntheticRoster(8, 2015)));
        var profile = new PlayerProfile { name = "Test", country = "TUR", startSeason = 2015, startAge = 18 };
        var c = CareerState.StartNew(profile, 42);
        Check(c.tier == LeagueTier.Bolgesel && c.calendar.Count == 6, "Kariyer: Bölgesel ligde 6 yarışla başlar");
        Check(c.generated.Count(g => g.tier == LeagueTier.Bolgesel) == 40 && c.generated.Count(g => g.tier == LeagueTier.KitaKupasi) == 40, "Kariyer: her alt ligde 40 sporcu");
        Check(c.generated.Select(g => g.id).Distinct().Count() == c.generated.Count, "Kariyer: sporcu kimlikleri benzersiz");

        var c2 = CareerState.StartNew(profile, 42);
        Check(c.generated.Select(g => g.name + g.gap).SequenceEqual(c2.generated.Select(g => g.name + g.gap)), "Kariyer: aynı seed aynı sporcular");

        var rng = new Random(5);
        for (int season = 0; season < 6; season++)
        {
            var startTier = c.tier;
            while (!c.SeasonFinished)
            {
                var field = c.BuildField(real);
                Check(field.Count > 0, "Kariyer: rakip listesi boş olmamalı");
                // Oyuncu ilk iki sezonda hep kazanır, sonra ortalarda
                var results = field.Select(f => new RaceResultEntry(f.id, f.name, f.country, false, 100f + f.gap * 100f + (float)rng.NextDouble())).ToList();
                float mine = season < 2 ? 50f : 100f + 0.03f * 100f;
                results.Add(new RaceResultEntry(CareerState.PlayerId, profile.name, profile.country, true, mine));
                c.RecordRace(results);
            }
            var sum = c.EndSeason(real);
            Console.WriteLine($"  {SeasonName.Of(sum.season)} {LeagueTierNames.Of(sum.tier)}: {sum.rank}. sıra, {sum.points} puan, yükseldi: {sum.promoted}, yükselen üretilmiş: {sum.promotedGenerated.Count}");
            if (season < 2) Check(sum.promoted && sum.rank == 1 && c.tier == startTier + 1, $"Kariyer: sezon {season + 1} şampiyonluk → yükselme");
            Check(c.season == profile.startSeason + season + 1, "Kariyer: sezon ilerlemeli");
            Check(c.raceIndex == 0 && c.standings.Count == 0, "Kariyer: yeni sezon sıfırdan başlamalı");
            int reg = c.generated.Count(g => g.tier == LeagueTier.Bolgesel);
            int kita = c.generated.Count(g => g.tier == LeagueTier.KitaKupasi);
            Check(reg == 40 && kita == 40, $"Kariyer: lig büyüklükleri dengeli (bölgesel {reg}, kıta {kita}, DK {c.generated.Count(g => g.tier == LeagueTier.DunyaKupasi)})");
            Check(c.generated.Select(g => g.id).Distinct().Count() == c.generated.Count, "Kariyer: kimlikler benzersiz kalmalı");
            Check(c.generated.All(g => c.season - g.birthYear < 38), "Kariyer: 38 yaş üstü emekli olmalı");
        }
        Check(c.tier == LeagueTier.DunyaKupasi, "Kariyer: iki şampiyonluktan sonra Dünya Kupası'nda");
        Check(c.history.Count == 6, "Kariyer: 6 sezonluk geçmiş");
        var dkField = c.BuildField(real);
        Check(dkField.Any(f => f.real), "Kariyer: Dünya Kupası kadrosunda gerçek sporcular var");
    }
}
