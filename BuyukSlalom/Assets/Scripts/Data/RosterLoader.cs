using System.IO;
using BuyukSlalom.Core;
using UnityEngine;

namespace BuyukSlalom
{
    /// <summary>StreamingAssets/Roster.json dosyasını okur. Dosya yoksa null döner (oyun yer tutucu kadroyla çalışır).</summary>
    public static class RosterLoader
    {
        public const string FileName = "Roster.json";

        public static string FilePath => Path.Combine(Application.streamingAssetsPath, FileName);

        public static RosterFile Load()
        {
            string path = FilePath;
            if (!File.Exists(path)) return null;
            try
            {
                var roster = JsonUtility.FromJson<RosterFile>(File.ReadAllText(path));
                if (roster == null || roster.athletes == null || roster.races == null)
                {
                    Debug.LogWarning($"[BuyukSlalom] {FileName} okunamadı veya boş.");
                    return null;
                }
                return roster;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[BuyukSlalom] {FileName} okunurken hata: {e.Message}");
                return null;
            }
        }

        public static void Save(RosterFile roster, string path = null)
        {
            path ??= FilePath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(roster, true));
        }
    }
}
