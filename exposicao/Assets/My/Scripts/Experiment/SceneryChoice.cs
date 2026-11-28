using UnityEngine;

/// <summary>
/// Cenario de fundo escolhido no lobby.
///
/// <see cref="Scenery.Default"/> deixa cada lugar com o seu: espaco no lobby, em
/// C1 e em C3, e por do sol em C2. O ceu nunca gira. As demais opcoes
/// impoem o mesmo fundo em todos os lugares, lobby incluido.
///
/// O cenario e so o fundo. A mesa, o chao e a interface continuam onde estao,
/// e a condicao sem jogo continua escondendo o que nao tem funcao nela.
/// </summary>
public enum Scenery
{
    Default = 0,
    Void = 1,
    Space = 2,
    Sunset = 3
}

public static class SceneryChoice
{
    /// <summary>Rotulos do seletor, na ordem do enum.</summary>
    public static readonly string[] Labels = { "Padrão", "Vazio", "Espaço", "Pôr do sol" };

    /// <summary>Ceu do por do sol, o mesmo que C2 usa por padrao.</summary>
    public const string SunsetResource = "CozyPong/Skybox_C2_Lively";

    /// <summary>
    /// Escolha em vigor. Volta a Padrao a cada abertura do aplicativo, pelo
    /// mesmo motivo da cor da raquete: quem coloca o headset encontra sempre o
    /// cenario previsto no protocolo, e nao o que ficou da ultima pessoa.
    /// </summary>
    public static Scenery Current { get; private set; } = Scenery.Default;

    /// <summary>Ceu estrelado da cena, o do lobby, de C1 e de C3.</summary>
    public static Material SpaceSkybox { get { return _spaceSkybox; } }

    /// <summary>Verdadeiro quando a escolha impoe um fundo a todos os lugares.</summary>
    public static bool Overrides { get { return Current != Scenery.Default; } }

    // Ceu estrelado da cena, o do lobby e de C1. Guardado ao carregar, antes
    // de qualquer musica trocar o ceu.
    private static Material _spaceSkybox;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CaptureSceneSky()
    {
        Current = Scenery.Default;
        _spaceSkybox = RenderSettings.skybox;
    }

    /// <summary>Chamado pelo seletor do lobby.</summary>
    public static void Set(int index)
    {
        Scenery next = (Scenery)Mathf.Clamp(index, 0, Labels.Length - 1);
        if (next == Current) return;
        Current = next;
        Debug.Log("[Cenario] " + Labels[(int)next] + ".");

        if (ExperimentMode.HasCondition) ExperimentStage.Reapply();
        else ApplyOutsideCondition();
    }

    /// <summary>Codigo curto da escolha, para os metadados da sessao.</summary>
    public static string Code(Scenery scenery)
    {
        switch (scenery)
        {
            case Scenery.Void: return "vazio";
            case Scenery.Space: return "espaco";
            case Scenery.Sunset: return "por_do_sol";
            default: return "padrao";
        }
    }

    /// <summary>
    /// Fundo fora de condicao, isto e, no lobby. Em Padrao e o ceu estrelado
    /// da cena, que e o que o lobby sempre mostrou.
    /// </summary>
    public static void ApplyOutsideCondition()
    {
        Camera camera = Camera.main;
        if (Current == Scenery.Void)
        {
            if (camera != null)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = ExperimentStage.BlackoutColor;
            }
            return;
        }

        if (camera != null) camera.clearFlags = CameraClearFlags.Skybox;
        SetSky(Current == Scenery.Sunset ? SunsetSkybox() : _spaceSkybox);
    }

    /// <summary>
    /// Ceu imposto pela escolha, ou nulo quando ela nao impoe ceu: em Padrao
    /// vale o da condicao, e em Vazio o fundo e a cor solida da camera.
    /// </summary>
    public static Material OverrideSkybox()
    {
        switch (Current)
        {
            case Scenery.Space: return _spaceSkybox;
            case Scenery.Sunset: return SunsetSkybox();
            default: return null;
        }
    }

    /// <summary>
    /// Fundo preto na condicao: so quando a escolha for Vazio. Em Padrao
    /// nenhuma condicao tem fundo preto; C3 mostra o ceu estrelado.
    /// </summary>
    public static bool BlackBackdrop(ExperimentConfig config)
    {
        return Current == Scenery.Void;
    }

    private static Material SunsetSkybox()
    {
        return ExperimentStage.LoadSkybox(SunsetResource);
    }

    private static void SetSky(Material material)
    {
        if (material == null || RenderSettings.skybox == material) return;
        RenderSettings.skybox = material;
        DynamicGI.UpdateEnvironment();
    }
}
