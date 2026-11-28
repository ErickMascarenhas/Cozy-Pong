using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

/// <summary>
/// Passthrough no OpenXR do Android e build do APK sem abrir janela.
///
/// O passthrough das telas de antes do lobby (Passthrough) depende de dois
/// recursos do pacote Unity OpenXR: Meta, "Meta Quest: Session" e "Meta Quest:
/// Camera (Passthrough)", alem de "Composition Layers Support", que o OpenXR
/// exige com esse pacote. O OpenXR os cria desligados quando o pacote entra no
/// projeto. Aqui eles sao ligados ao abrir o editor, pelo menu Cozy Pong e
/// antes de toda build feita por BuildApk, para que ninguem gere um APK sem
/// passthrough por esquecimento.
///
/// Build pela linha de comando, a partir de uma copia do projeto num caminho
/// sem acentos:
///
///   Unity.exe -batchmode -quit -projectPath "C:\...\VR Room Project"
///     -buildTarget Android -executeMethod CozyPongBuild.BuildApk
///     -cozyOutput "C:\...\CozyPong.apk" -logFile build.log
/// </summary>
public static class CozyPongBuild
{
    // O terceiro nao e de passthrough, mas o OpenXR recusa a build sem ele: o
    // pacote Composition Layers chega como dependencia do Unity OpenXR: Meta.
    private static readonly string[] PassthroughFeatures =
        { "ARSessionFeature", "ARCameraFeature", "OpenXRCompositionLayersFeature" };
    private const string DefaultOutput = "Builds/CozyPong.apk";

    [InitializeOnLoadMethod]
    private static void EnableOnLoad()
    {
        if (Application.isBatchMode) return;
        EditorApplication.delayCall += () => EnablePassthroughFeatures(false);
    }

    [MenuItem("Cozy Pong/Ativar passthrough no OpenXR (Android)", false, 30)]
    private static void EnableFromMenu()
    {
        EnablePassthroughFeatures(true);
    }

    /// <summary>
    /// Liga os recursos de passthrough no Android. Devolve falso se o
    /// pacote nao estiver no projeto.
    /// </summary>
    public static bool EnablePassthroughFeatures(bool verbose)
    {
        FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
        OpenXRSettings settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        if (settings == null)
        {
            Debug.LogWarning("[Passthrough] OpenXR sem configuracao para Android.");
            return false;
        }

        OpenXRFeature[] features = settings.GetFeatures();
        int found = 0;
        bool changed = false;
        for (int i = 0; i < features.Length; i++)
        {
            OpenXRFeature feature = features[i];
            if (feature == null || Array.IndexOf(PassthroughFeatures, feature.GetType().Name) < 0) continue;
            found++;
            if (feature.enabled) continue;
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
            changed = true;
            Debug.Log("[Passthrough] Recurso OpenXR ligado no Android: " + feature.GetType().Name + ".");
        }

        if (changed)
        {
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
        }

        if (found < PassthroughFeatures.Length)
        {
            Debug.LogWarning("[Passthrough] Recursos do pacote Unity OpenXR: Meta nao encontrados (" +
                             found + " de " + PassthroughFeatures.Length + "). Sem eles, o fundo " +
                             "das telas de antes do lobby fica preto.");
            return false;
        }
        if (verbose && !changed) Debug.Log("[Passthrough] Os recursos ja estavam ligados.");
        return true;
    }

    /// <summary>Ponto de entrada de -executeMethod.</summary>
    public static void BuildApk()
    {
        string output = Argument("-cozyOutput") ?? DefaultOutput;
        string folder = Path.GetDirectoryName(Path.GetFullPath(output));
        if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

        if (!EnablePassthroughFeatures(true))
        {
            Debug.LogError("[Build] Passthrough indisponivel; build cancelada.");
            EditorApplication.Exit(2);
            return;
        }

        List<string> scenes = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.enabled) scenes.Add(scene.path);
        Debug.Log("[Build] Cenas: " + string.Join(", ", scenes));

        // Sem intro: o jogo abre direto no passthrough do tutorial.
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = output,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };

        // -cozyExpo gera a versao de exposicao: outro identificador e outro
        // nome, para conviver no Quest com a do experimento, e o simbolo que
        // troca o fluxo inicial. As configuracoes do projeto voltam ao que eram.
        bool expo = HasFlag("-cozyExpo");
        string previousId = PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android);
        string previousName = PlayerSettings.productName;
        if (expo)
        {
            options.extraScriptingDefines = new[] { "COZYPONG_EXPOSICAO" };
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, ExpoIdentifier);
            PlayerSettings.productName = ExpoProductName;
            Debug.Log("[Build] Versao de exposicao: " + ExpoIdentifier + ".");
        }

        BuildReport report;
        try
        {
            report = BuildPipeline.BuildPlayer(options);
        }
        finally
        {
            if (expo)
            {
                PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, previousId);
                PlayerSettings.productName = previousName;
                AssetDatabase.SaveAssets();
            }
        }
        BuildSummary summary = report.summary;
        Debug.Log("[Build] Resultado: " + summary.result + ", " + summary.totalErrors + " erro(s), " +
                  (summary.totalSize / (1024f * 1024f)).ToString("F1") + " MB em " + output + ".");
        EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    private const string ExpoIdentifier = "com.UFAL.CozyPong.Expo";
    private const string ExpoProductName = "Cozy Pong Exposição";

    private static bool HasFlag(string name)
    {
        return Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;
    }

    private static string Argument(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }
}
