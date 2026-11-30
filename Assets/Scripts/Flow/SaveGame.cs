using System;
using System.IO;
using UnityEngine;

namespace ElfWorkshop
{
    // Player progress in persistentDataPath/save.json: shop purchases and coins, best night score, best stars.
    // First run imports the jam's PlayerPrefs keys so nobody loses their shop.
    public static class SaveGame
    {
        [Serializable]
        public class Data
        {
            public int version = 1;
            public string shop = "";     // ShopState.Serialize()
            public int bestNight;
            public int bestStars;
        }

        public static Data Current { get; private set; } = Load();

        static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

        static Data Load()
        {
            try { if (File.Exists(FilePath)) return JsonUtility.FromJson<Data>(File.ReadAllText(FilePath)) ?? new Data(); }
            catch (Exception e) { Debug.LogWarning($"Save: unreadable file, starting fresh ({e.Message})"); }
            return new Data // jam-era PlayerPrefs
            {
                shop = PlayerPrefs.GetString("ElfWorkshop.Shop", ""),
                bestNight = PlayerPrefs.GetInt("ElfWorkshop.BestNight", 0),
                bestStars = PlayerPrefs.GetInt("ElfWorkshop.BestStars", 0),
            };
        }

        // Write to a temp file first so a crash mid-write never leaves a half-written save.
        public static void Save()
        {
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(Current, true));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null); else File.Move(tmp, FilePath);
        }
    }
}
