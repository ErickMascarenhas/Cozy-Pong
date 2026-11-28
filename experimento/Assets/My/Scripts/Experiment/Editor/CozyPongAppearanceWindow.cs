using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Janela de aparencia: brilho da skybox da condicao animada e origem dos
/// icones da tela de codigo do participante.
///
/// Os valores ficam em um asset dentro de Resources, entao valem tambem na
/// build. Enquanto o asset nao existir, o jogo usa os padroes, que sao o
/// comportamento atual.
/// </summary>
public class CozyPongAppearanceWindow : EditorWindow
{
    private const string SettingsPath = "Assets/Resources/CozyPong/CozyPongSettings.asset";
    private const string IconFolder = "Assets/My/Icons";

    /// <summary>Ordem do enum CodeButton.</summary>
    private static readonly string[] IconNames =
    {
        "LG", "X", "Y", "L",
        "RG", "A", "B", "R"
    };

    private CozyPongSettings _settings;
    private Vector2 _scroll;

    [MenuItem("Cozy Pong/Aparencia", false, 10)]
    public static void Open()
    {
        CozyPongAppearanceWindow window = GetWindow<CozyPongAppearanceWindow>(true, "Aparencia");
        window.minSize = new Vector2(420, 460);
    }

    private void OnEnable()
    {
        _settings = LoadOrCreate();
        FillProjectIcons(_settings, false);
    }

    private void OnGUI()
    {
        if (_settings == null) _settings = LoadOrCreate();
        if (_settings == null)
        {
            EditorGUILayout.HelpBox("Nao foi possivel criar o asset de configuracoes.", MessageType.Error);
            return;
        }

        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        EditorGUI.BeginChangeCheck();

        EditorGUILayout.LabelField("Skybox da condicao animada", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(
            "1,00 e o brilho original da imagem. Valores menores suavizam o " +
            "clarao do horizonte, que fica em vista durante a condicao inteira.",
            EditorStyles.wordWrappedMiniLabel);
        _settings.skyboxBrightness = EditorGUILayout.Slider(
            "Brilho", _settings.skyboxBrightness, 0.2f, 2f);

        EditorGUILayout.Space();
        if (GUILayout.Button("Gerar ou atualizar o material de skybox", GUILayout.Height(28)))
            SkyboxMaterialBuilder.Build();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Tutorial de controles", EditorStyles.boldLabel);
        _settings.showControllerTutorial = EditorGUILayout.ToggleLeft(
            "Mostrar antes do codigo do participante", _settings.showControllerTutorial);
        EditorGUILayout.LabelField(
            "Ensina gatilho, grip, X, Y, A, B, analogicos e Menu, um por vez. " +
            "Desligue apenas para os seus proprios testes.",
            EditorStyles.wordWrappedMiniLabel);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Icones do codigo do participante", EditorStyles.boldLabel);
        _settings.useProjectIcons = EditorGUILayout.ToggleLeft(
            "Usar os icones de " + IconFolder, _settings.useProjectIcons);
        EditorGUILayout.LabelField(
            "Desligado usa os icones proprios da tela. Pode ser ligado e " +
            "desligado a qualquer momento.",
            EditorStyles.wordWrappedMiniLabel);

        EditorGUILayout.Space();
        DrawIconTable();

        if (EditorGUI.EndChangeCheck())
        {
            EditorUtility.SetDirty(_settings);
            AssetDatabase.SaveAssetIfDirty(_settings);
            ApplyBrightnessToMaterial();
        }

        EditorGUILayout.Space();
        if (GUILayout.Button("Recarregar icones da pasta")) FillProjectIcons(_settings, true);

        EditorGUILayout.EndScrollView();
    }

    private void DrawIconTable()
    {
        EditorGUILayout.LabelField("Correspondencia usada", EditorStyles.miniBoldLabel);
        for (int i = 0; i < IconNames.Length; i++)
        {
            Sprite sprite = _settings.projectIcons != null && i < _settings.projectIcons.Length
                ? _settings.projectIcons[i] : null;
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(((CodeButton)i).ToString(), GUILayout.Width(150));
            EditorGUILayout.LabelField(IconNames[i] + ".png", GUILayout.Width(70));
            EditorGUILayout.LabelField(sprite != null ? "ok" : "nao encontrado",
                                       sprite != null ? EditorStyles.miniLabel : EditorStyles.boldLabel);
            EditorGUILayout.EndHorizontal();
        }
    }

    private static CozyPongSettings LoadOrCreate()
    {
        CozyPongSettings settings = AssetDatabase.LoadAssetAtPath<CozyPongSettings>(SettingsPath);
        if (settings != null) return settings;

        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
        settings = CreateInstance<CozyPongSettings>();
        AssetDatabase.CreateAsset(settings, SettingsPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Cozy Pong] Configuracoes de aparencia criadas em " + SettingsPath);
        return settings;
    }

    /// <summary>
    /// Liga os oito icones da pasta do projeto. Os nomes dos arquivos ja
    /// descrevem os botoes, entao a correspondencia e direta: LG e RG sao os
    /// grips, X e Y os botoes da mao esquerda, A e B os da direita, e L e R os
    /// cliques dos analogicos. LT e RT sao gatilhos e nao entram no codigo.
    /// </summary>
    private static void FillProjectIcons(CozyPongSettings settings, bool verbose)
    {
        if (settings == null) return;
        if (settings.projectIcons == null || settings.projectIcons.Length != IconNames.Length)
            settings.projectIcons = new Sprite[IconNames.Length];

        bool changed = false;
        int missing = 0;
        for (int i = 0; i < IconNames.Length; i++)
        {
            if (settings.projectIcons[i] != null && !verbose) continue;
            string path = IconFolder + "/" + IconNames[i] + ".png";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) missing++;
            if (settings.projectIcons[i] != sprite)
            {
                settings.projectIcons[i] = sprite;
                changed = true;
            }
        }

        if (changed)
        {
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssetIfDirty(settings);
        }
        if (verbose)
        {
            Debug.Log("[Cozy Pong] Icones do projeto recarregados" +
                      (missing > 0 ? " (" + missing + " nao encontrados)" : "") + ".");
        }
    }

    private void ApplyBrightnessToMaterial()
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/Resources/CozyPong/Skybox_C2_Lively.mat");
        if (material == null || !material.HasProperty("_Exposure")) return;
        material.SetFloat("_Exposure", _settings.skyboxBrightness);
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
    }
}
