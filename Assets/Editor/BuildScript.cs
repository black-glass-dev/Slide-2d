using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor-only build pipeline used by GitHub Actions (game-ci/unity-builder)
/// and by developers locally (Unity menu: Tools > Slide Deco > Build Android APK).
/// Target: Android, 16:9 landscape, IL2CPP (C++ compiled with the Android NDK), ARM64, APK.
/// </summary>
public static class BuildScript
{
    const string CompanyName = "BlackGlass";
    const string ProductName = "Slide Deco";
    const string PackageId = "com.blackglass.slidedeco";
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string ApkFileName = "SlideDeco.apk";

    static string ProjectRoot
    {
        get { return Directory.GetParent(Application.dataPath).FullName; }
    }

    /// <summary>Entry point called by CI: -executeMethod BuildScript.BuildAndroid -appVersion X.Y.Z</summary>
    public static void BuildAndroid()
    {
        string version = GetArgument("-appVersion", "0.2.0");

        ConfigureAndroidPlayerSettings(version);
        RenderSetup.Ensure();      // URP 2D pipeline + lit sprite material, before the player is built
        EnsureMainScene();

        string outputDir = Path.Combine(ProjectRoot, "build", "Android");
        Directory.CreateDirectory(outputDir);

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = Path.Combine(outputDir, ApkFileName),
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;
        Debug.Log("Android build result: " + summary.result + " | size: " + summary.totalSize + " bytes | errors: " + summary.totalErrors);

        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("Android build FAILED.");
            EditorApplication.Exit(1);
        }
    }

    [MenuItem("Tools/Slide Deco/Create Main Scene")]
    public static void CreateMainSceneMenu()
    {
        if (File.Exists(Path.Combine(ProjectRoot, ScenePath)))
        {
            Debug.Log("Main scene already exists: " + ScenePath);
            return;
        }
        CreateMainScene();
    }

    [MenuItem("Tools/Slide Deco/Build Android APK")]
    public static void BuildAndroidMenu()
    {
        BuildAndroid();
    }

    static void ConfigureAndroidPlayerSettings(string version)
    {
        EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        PlayerSettings.companyName = CompanyName;
        PlayerSettings.productName = ProductName;
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageId);

        // 16:9 landscape only.
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        PlayerSettings.bundleVersion = version;
        PlayerSettings.Android.bundleVersionCode = ToVersionCode(version);

        // IL2CPP: the game code is converted to C++ and compiled by the Android NDK toolchain.
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Medium);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;

        // One installable .apk (not an .aab bundle).
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.development = false;
    }

    static void EnsureMainScene()
    {
        if (!File.Exists(Path.Combine(ProjectRoot, ScenePath)))
        {
            CreateMainScene();
        }
    }

    static void CreateMainScene()
    {
        string fullPath = Path.Combine(ProjectRoot, ScenePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath));

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject game = new GameObject("Game");
        game.AddComponent<GameApp>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();
        Debug.Log("Created scene: " + ScenePath);
    }

    static string GetArgument(string name, string fallback)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == name)
            {
                return args[i + 1];
            }
        }
        return fallback;
    }

    /// <summary>Converts "major.minor.patch" to an Android versionCode (major*1000000 + minor*1000 + patch).</summary>
    static int ToVersionCode(string version)
    {
        string[] parts = version.Split('.');
        return ParsePart(parts, 0) * 1000000 + ParsePart(parts, 1) * 1000 + ParsePart(parts, 2);
    }

    static int ParsePart(string[] parts, int index)
    {
        int value;
        if (index < parts.Length && int.TryParse(parts[index], out value))
        {
            return value;
        }
        return 0;
    }
}
