using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace MakingJam.Editor
{
    public static class ItchBuild
    {
        [MenuItem("Tools/Build/Itch WebGL")]
        public static void Build()
        {
            NPC.NpcLogicChecks.Run();
            ChallengeLogicChecks.Run();
            var output = Path.GetFullPath("Builds/Itch");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("WebGL build failed: " + report.summary.result);
            UnityEngine.Debug.Log("Itch WebGL build: " + output);
        }
    }
}
