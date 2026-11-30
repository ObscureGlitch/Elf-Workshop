using System;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace ElfWorkshop
{
    // Playtest log (vault/Process/Playtest Log.md): one CSV per play session in
    // <save folder>/sessions/ (persistentDataPath, or beside -savePath), one row per event: time_s,event,detail,value.
    // On in the Editor and development builds, off in release (Enabled = Debug.isDebugBuild).
    // Call Log(...) from anywhere; NightFlow calls Tick() every frame for the ~5 s fps sample.
    public static class SessionLog
    {
        public static bool Enabled = Debug.isDebugBuild;
        public static string FilePath { get; private set; }

        static StreamWriter writer;
        static int frames;
        static float sampleStart = -1f;
        const float FpsEvery = 5f;

        public static void Log(string evt, string detail = "", float value = 0f)
        {
            if (!Enabled) return;
            if (writer == null) Open();
            // detail is free text: keep the CSV valid by quoting it
            writer.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0:0.00},{1},\"{2}\",{3:0.##}",
                Time.realtimeSinceStartup, evt, detail.Replace("\"", "'"), value));
            writer.Flush(); // a crash still leaves a usable log
        }

        public static void Tick()
        {
            if (!Enabled) return;
            float now = Time.realtimeSinceStartup;
            if (sampleStart < 0f) { sampleStart = now; frames = 0; return; }
            frames++;
            if (now - sampleStart < FpsEvery) return;
            Log("fps", "", frames / (now - sampleStart));
            sampleStart = now; frames = 0;
        }

        static void Open()
        {
            // Next to the save (so -savePath test runs keep their logs apart); ms + pid: two processes started together don't collide.
            var dir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(SaveGame.FilePath)) ?? Application.persistentDataPath, "sessions");
            Directory.CreateDirectory(dir);
            FilePath = Path.Combine(dir, $"session_{DateTime.Now:yyyyMMdd_HHmmss_fff}_{System.Diagnostics.Process.GetCurrentProcess().Id}.csv");
            writer = new StreamWriter(FilePath, false);
            writer.WriteLine("time_s,event,detail,value");
            Application.quitting += () => { writer?.Dispose(); writer = null; };
            Log("session_start", $"{Application.version} {SystemInfo.operatingSystem} {SystemInfo.graphicsDeviceName}");
        }
    }
}
