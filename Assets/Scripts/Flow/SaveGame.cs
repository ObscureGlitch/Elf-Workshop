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
            public bool tutorialDone;    // Spec-Onboarding: guided first round done or skipped
            public int shownPrompts;     // one-time prompts already shown (bitset)
            public int cleanGifts;       // gifts finished inside par: fades the guide arrow
            public int treeOrnaments;    // Spec-Hub 6: one per star earned, kept between nights
        }

        public static Data Current { get; private set; } = Load();

        // "-savePath <file>" (Netcode's two-process tests) keeps test runs away from the real player save.
        internal static string FilePath => ArgAfter("-savePath") ?? Path.Combine(Application.persistentDataPath, "save.json");

        internal static string ArgAfter(string flag) // also used by SessionLog
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, flag);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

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
