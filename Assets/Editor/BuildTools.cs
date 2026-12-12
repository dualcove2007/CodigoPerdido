#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menú: CodigoPerdido > Compilar > Windows (PC) / Android (APK) / Ambos.
/// Deja los resultados en la carpeta "Builds" (junto a Assets). Antes de compilar aplica la configuración
/// del jugador (nombre, identificador de paquete, orientación horizontal, IL2CPP + ARM64 en Android).
///
/// Por línea de comandos (sin abrir el editor):
///   Unity -batchmode -quit -projectPath . -executeMethod BuildTools.BuildWindowsCLI
///   Unity -batchmode -quit -projectPath . -executeMethod BuildTools.BuildAndroidCLI
/// </summary>
public static class BuildTools
{
    // ====== EDITA ESTO ======
    private const string Company     = "DualCove";
    private const string ProductName = "Código Perdido";
    private const string AndroidId   = "com.dualcove.codigoperdido";
    private const string Version     = "1.0";
    private const int    AndroidVersionCode = 1;   // súbelo en 1 cada vez que publiques una nueva versión
    // ========================

    private static readonly string[] Scenes =
    {
        "Assets/Scenes/MenuPrincipal.unity",
        "Assets/Scenes/Nivel1.unity",
        "Assets/Scenes/Nivel2.unity",
    };

    [MenuItem("CodigoPerdido/Compilar/Windows (PC)")]
    public static void BuildWindows() { Build(BuildTarget.StandaloneWindows64); }

    [MenuItem("CodigoPerdido/Compilar/Android (APK)")]
    public static void BuildAndroid() { Build(BuildTarget.Android); }

    [MenuItem("CodigoPerdido/Compilar/Ambos")]
    public static void BuildBoth() { Build(BuildTarget.StandaloneWindows64); Build(BuildTarget.Android); }

    // Para -executeMethod (salen con código de error si falla)
    public static void BuildWindowsCLI() { ExitWith(Build(BuildTarget.StandaloneWindows64)); }
    public static void BuildAndroidCLI() { ExitWith(Build(BuildTarget.Android)); }

    private static void ExitWith(bool ok) { if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1); }

    private static void ApplySettings()
    {
        PlayerSettings.companyName = Company;
        PlayerSettings.productName = ProductName;
        PlayerSettings.bundleVersion = Version;

        // Horizontal en todas las plataformas (como dice el README)
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        // Windows: ventana 1920x1080 redimensionable
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, AndroidId);

        // Android
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AndroidId);
        PlayerSettings.Android.bundleVersionCode = AndroidVersionCode;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = false;   // APK para instalar directo (el .aab es solo para Google Play)
    }

    private static bool Build(BuildTarget target)
    {
        ApplySettings();

        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds"));
        string outPath;
        BuildTargetGroup group;
        if (target == BuildTarget.Android)
        {
            group = BuildTargetGroup.Android;
            outPath = Path.Combine(root, "Android", "CodigoPerdido.apk");
        }
        else
        {
            group = BuildTargetGroup.Standalone;
            outPath = Path.Combine(root, "Windows", "CodigoPerdido.exe");
        }
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));

        var opts = new BuildPlayerOptions
        {
            scenes = Scenes,
            locationPathName = outPath,
            target = target,
            targetGroup = group,
            options = BuildOptions.None,
        };

        Debug.Log($"[BuildTools] Compilando {target} → {outPath}");
        BuildReport report = BuildPipeline.BuildPlayer(opts);
        BuildSummary s = report.summary;

        if (s.result == BuildResult.Succeeded)
        {
            Debug.Log($"[BuildTools] ✔ {target} OK  ({s.totalSize / (1024 * 1024)} MB, {s.totalTime:mm\\:ss})  {outPath}");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(outPath);
            return true;
        }
        Debug.LogError($"[BuildTools] ✘ {target} falló: {s.result}  (errores: {s.totalErrors}). Revisa la Consola.");
        return false;
    }
}
#endif
