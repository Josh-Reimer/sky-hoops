using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SkyHoops.EditorTools
{
    /// <summary>
    /// "Sky Hoops" menu, and command-line builds:
    /// Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod SkyHoops.EditorTools.AndroidBuild.Apk
    /// </summary>
    public static class AndroidBuild
    {
        const string Scene = "Assets/Scenes/Main.unity";

        [MenuItem("Sky Hoops/Build APK")]
        public static void Apk() => Build("Builds/SkyHoops.apk", false);

        [MenuItem("Sky Hoops/Build debug APK")]
        public static void DebugApk() => Build("Builds/SkyHoops-debug.apk", false, BuildOptions.Development | BuildOptions.AllowDebugging);

        [MenuItem("Sky Hoops/Build AAB (for Google Play)")]
        public static void Aab() => Build("Builds/SkyHoops.aab", true);

        static void Build(string path, bool bundle, BuildOptions extra = BuildOptions.None)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Android Build Support is not installed. Add it in Unity Hub: Installs > (gear) > Add modules.");

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Vulkan corrupted per-frame geometry (trails, score text) in testing; OpenGL ES 3 did not.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icon/AppIcon.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            EditorUserBuildSettings.buildAppBundle = bundle;
            Directory.CreateDirectory("Builds");

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.CompressWithLz4HC | extra
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android build failed; see the errors above.");
            Debug.Log("Built " + Path.GetFullPath(path));
        }
    }

    /// <summary>
    /// Debug builds list the network addresses of the computer that made them. Leave those out, because the APK is public.
    /// The editor can still find a running game on the same network, or be given its address.
    /// </summary>
    class RemoveBuilderAddresses : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            foreach (string file in Directory.GetFiles(path, "boot.config", SearchOption.AllDirectories))
                File.WriteAllLines(file, File.ReadAllLines(file).Where(line => !line.StartsWith("player-connection-ip=")));
        }
    }
}
