using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace ElfWorkshop
{
    // A build started outside Steam needs steam_appid.txt next to the exe, or SteamAPI.Init fails.
    // shortcut: test app 480; switch the file to our own app id once Steamworks gives us one.
    public class SteamAppIdCopy : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platformGroup != UnityEditor.BuildTargetGroup.Standalone || !File.Exists("steam_appid.txt")) return;
            File.Copy("steam_appid.txt", Path.Combine(Path.GetDirectoryName(report.summary.outputPath), "steam_appid.txt"), true);
        }
    }
}
