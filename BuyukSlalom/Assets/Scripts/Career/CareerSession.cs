using System.Collections.Generic;
using System.IO;
using System.Linq;
using BuyukSlalom.Core;
using BuyukSlalom.Core.Career;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BuyukSlalom
{
    /// <summary>Menü sahnesi açılınca gösterilecek yer.</summary>
    public enum MenuEntry { Main, Season, Quick }

    /// <summary>
    /// Sahneler arası kariyer durumu: kariyer menüsü ile yarış sahnesi arasında köprü.
    /// Kayıt dosyası: Application.persistentDataPath/kariyer.json
    /// </summary>
    public static class CareerSession
    {
        public const string MenuScene = "KariyerMenu";
        const string SaveFile = "kariyer.json";

        public static CareerState Current { get; private set; }
        public static bool InRace { get; private set; }
        public static MenuEntry Entry { get; set; }

        static RealFieldProvider real;
        public static RealFieldProvider Real
        {
            get
            {
                if (real == null)
                {
                    var roster = RosterLoader.Load();
                    real = new RealFieldProvider(roster != null ? StrengthCalculator.Calculate(roster) : null);
                }
                return real;
            }
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveFile);
        public static bool HasSave => File.Exists(SavePath);

        /// <summary>Adı parkur kimliğinden farklı olan yarış sahneleri. Katalog parkurlarının sahne adı kimlikleriyle aynı.</summary>
        static readonly Dictionary<string, string> TrackScenes = new Dictionary<string, string>
        {
            { "Track_Test", "TestTrack" }
        };

        /// <summary>Parkurun yarış sahnesi; sahnesi kurulmamışsa (Build Settings'te yoksa) test pisti.</summary>
        public static string SceneForTrack(string trackId)
        {
            if (trackId == null) return "TestTrack";
            if (TrackScenes.TryGetValue(trackId, out var s)) return s;
            return Application.CanStreamedLevelBeLoaded(trackId) ? trackId : "TestTrack";
        }

        public static void StartNew(PlayerProfile profile, int difficulty)
        {
            var settings = new CareerSettings();
            Current = CareerState.StartNew(profile, Random.Range(1, int.MaxValue), settings);
            Current.difficulty = difficulty;
            Save();
        }

        public static bool Load()
        {
            if (!HasSave) return false;
            try
            {
                var s = JsonUtility.FromJson<CareerState>(File.ReadAllText(SavePath));
                if (s == null || s.player == null || s.calendar == null) return false;
                s.Repair();
                Current = s;
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[BuyukSlalom] Kariyer kaydı okunamadı: {e.Message}");
                return false;
            }
        }

        public static void Save()
        {
            if (Current == null) return;
            File.WriteAllText(SavePath, JsonUtility.ToJson(Current, true));
        }

        public static void DeleteSave()
        {
            if (HasSave) File.Delete(SavePath);
            Current = null;
        }

        /// <summary>Sıradaki takvim yarışını başlatır.</summary>
        public static void GoToNextRace()
        {
            if (Current == null || Current.SeasonFinished) return;
            InRace = true;
            SceneManager.LoadScene(SceneForTrack(Current.CurrentRace.trackId));
        }

        /// <summary>Yarış sahnesi: kariyerdeki sıradaki yarışın rakipleri.</summary>
        public static List<Athlete> BuildRivals()
        {
            var list = Current.BuildField(Real).Select(r => new Athlete
            {
                id = r.id, name = r.name, country = r.country,
                gap = r.gap, consistency = r.consistency, dnfRate = r.dnfRate, run2Delta = r.run2Delta, real = r.real
            }).ToList();

            // Roster.json henüz yoksa Dünya Kupası kadrosunu yer tutucu rakiplerle doldur.
            if (Current.tier == LeagueTier.DunyaKupasi && !Real.HasData)
            {
                var rng = new System.Random(Current.seed + Current.season);
                var ph = AthleteSimulator.CreatePlaceholderField(30, rng);
                for (int i = 0; i < ph.Count; i++) ph[i].id = $"ph-{i}";
                list.AddRange(ph);
            }
            return list;
        }

        /// <summary>Yarış bitti: sonucu kariyere işler, kaydeder ve menüye döner. misses: iki manşta kaçırılan kapılar.</summary>
        public static void CompleteRace(List<RaceResultEntry> results, int misses, bool missedCut)
        {
            if (Current != null)
            {
                Current.RecordRace(results, misses, missedCut);
                Save();
            }
            InRace = false;
            Entry = MenuEntry.Season;
            SceneManager.LoadScene(MenuScene);
        }

        /// <summary>Hızlı yarıştan menüye döner; menü sahnesi kurulu değilse false.</summary>
        public static bool LeaveQuickRace()
        {
            if (!Application.CanStreamedLevelBeLoaded(MenuScene)) return false;
            Entry = MenuEntry.Quick;
            SceneManager.LoadScene(MenuScene);
            return true;
        }

        public static void AbandonRace()
        {
            InRace = false;
            Entry = MenuEntry.Season;
            SceneManager.LoadScene(MenuScene);
        }

        public static SeasonSummary EndSeason()
        {
            var summary = Current.EndSeason(Real);
            Save();
            return summary;
        }
    }
}
