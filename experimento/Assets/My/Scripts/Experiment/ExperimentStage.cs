using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Deixa o cenario no estado que a condicao pede.
///
/// Na condicao sem jogo o participante nao deve ver nada alem das proprias maos,
/// do visualizador do espectro sonoro e do ceu estrelado, parado como em C1:
/// mesa, chao, raquete, canhao e interface saem de cena, e o espectro fica
/// centrado na cabeca dele. Nas demais condicoes tudo volta.
///
/// O fundo segue o seletor de cenario do lobby (<see cref="SceneryChoice"/>).
/// Em Padrao ele e o da condicao; com outra escolha, o escolhido, inclusive na
/// condicao sem jogo, que continua escondendo o resto da cena.
///
/// O que e desligado sao os renderizadores, e nao os objetos: a hierarquia das
/// musicas precisa continuar ativa para que a trilha toque.
/// </summary>
public static class ExperimentStage
{
    private static readonly List<Renderer> _hiddenRenderers = new List<Renderer>();
    private static readonly List<Canvas> _hiddenCanvases = new List<Canvas>();

    private static Camera _camera;
    private static CameraClearFlags _clearFlags;
    private static Color _background;
    private static bool _cameraChanged;

    private static AudioWaveRing _spectrum;
    private static AudioWaveRing _centeredSpectrum;
    private static VisualStyle _previousStyle;
    private static bool _styleChanged;

    // Ultimo estado pedido, para poder ser reafirmado quando algo do jogo o
    // desfizer, como reiniciar a faixa pelo menu de mao.
    private static GameObject _root;
    private static ExperimentConfig _config;

    /// <summary>Cor de fundo da condicao sem jogo. Escura, mas nao preta absoluta.</summary>
    public static readonly Color BlackoutColor = new Color(0.02f, 0.02f, 0.04f, 1f);

    public static void Apply(GameObject inGameRoot, ExperimentConfig config)
    {
        Restore();
        if (inGameRoot == null || config == null) return;
        _root = inGameRoot;
        _config = config;

        ApplySkybox(config);
        ApplySceneryOverride();

        AudioWaveRing spectrum = inGameRoot.GetComponentInChildren<AudioWaveRing>(true);
        ApplyVisualStyle(spectrum, config);
        CenterSpectrum(spectrum, config);

        if (SceneryChoice.BlackBackdrop(config)) BlackOutCamera();
        else if (SceneryChoice.Overrides) ShowSkyOnCamera();

        if (!config.blackout) return;

        Transform keep = spectrum != null ? spectrum.transform : null;

        Renderer[] renderers = inGameRoot.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled) continue;
            if (keep != null && r.transform.IsChildOf(keep)) continue;
            r.enabled = false;
            _hiddenRenderers.Add(r);
        }

        Canvas[] canvases = inGameRoot.GetComponentsInChildren<Canvas>(true);
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (c == null || !c.enabled) continue;
            if (keep != null && c.transform.IsChildOf(keep)) continue;
            c.enabled = false;
            _hiddenCanvases.Add(c);
        }

        SetHandsOnly(true);
    }

    public static void Restore()
    {
        for (int i = 0; i < _hiddenRenderers.Count; i++)
            if (_hiddenRenderers[i] != null) _hiddenRenderers[i].enabled = true;
        _hiddenRenderers.Clear();

        for (int i = 0; i < _hiddenCanvases.Count; i++)
            if (_hiddenCanvases[i] != null) _hiddenCanvases[i].enabled = true;
        _hiddenCanvases.Clear();

        if (_cameraChanged && _camera != null)
        {
            _camera.clearFlags = _clearFlags;
            _camera.backgroundColor = _background;
        }
        _cameraChanged = false;

        if (_styleChanged && _spectrum != null) _spectrum.SetVisualStyle((int)_previousStyle);
        _styleChanged = false;
        _spectrum = null;

        if (_centeredSpectrum != null) _centeredSpectrum.CenterOn(null);
        _centeredSpectrum = null;

        SetHandsOnly(false);
    }

    /// <summary>
    /// Volta a aplicar o ultimo estado pedido. Sem condicao em andamento nao
    /// faz nada.
    /// </summary>
    public static void Reapply()
    {
        if (_root == null || _config == null) return;
        Apply(_root, _config);
    }

    /// <summary>
    /// Desfaz tudo e esquece a condicao. Chamado quando ela termina ou e
    /// interrompida; depois disso <see cref="Reapply"/> nao tem mais efeito.
    /// </summary>
    public static void End()
    {
        Restore();
        _root = null;
        _config = null;
    }

    /// <summary>
    /// Fixa o desenho do visualizador de espectro que a condicao pede.
    ///
    /// Cada condicao tem o seu, e o participante nao escolhe: o que ele ve
    /// precisa ser o mesmo que os outros participantes daquela condicao viram.
    /// O estilo anterior fica guardado para que sair da condicao devolva o
    /// cenario ao estado em que estava.
    /// </summary>
    private static void ApplyVisualStyle(AudioWaveRing spectrum, ExperimentConfig config)
    {
        if (spectrum == null) return;
        if (!_styleChanged)
        {
            _spectrum = spectrum;
            _previousStyle = spectrum.currentStyle;
            _styleChanged = true;
        }
        spectrum.SetVisualStyle((int)config.visualStyle);
    }

    /// <summary>
    /// Aplica a skybox da condicao, se ela definir uma. E o que sustenta o
    /// contraste visual entre as duas configuracoes do jogo.
    /// </summary>
    private static void ApplySkybox(ExperimentConfig config)
    {
        if (config.spaceSky)
        {
            Material space = SceneryChoice.SpaceSkybox;
            if (space != null && RenderSettings.skybox != space)
            {
                RenderSettings.skybox = space;
                DynamicGI.UpdateEnvironment();
            }
            return;
        }
        if (string.IsNullOrEmpty(config.skyboxResource)) return;
        Material material = LoadSkybox(config.skyboxResource);
        if (material == null) return;
        RenderSettings.skybox = material;
        DynamicGI.UpdateEnvironment();
    }

    /// <summary>
    /// Centra o espectro na cabeca do participante, quando a condicao pede.
    /// </summary>
    private static void CenterSpectrum(AudioWaveRing spectrum, ExperimentConfig config)
    {
        if (spectrum == null || !config.centerSpectrumOnPlayer) return;
        Camera camera = Camera.main;
        if (camera == null) return;
        spectrum.CenterOn(camera.transform);
        _centeredSpectrum = spectrum;
    }

    /// <summary>
    /// Troca o ceu da condicao pelo do seletor de cenario, quando ele impoe
    /// um. Em Padrao e em Vazio nao faz nada: Vazio apaga a camera, e o ceu da
    /// condicao continua valendo para a iluminacao ambiente.
    /// </summary>
    private static void ApplySceneryOverride()
    {
        Material material = SceneryChoice.OverrideSkybox();
        if (material == null || RenderSettings.skybox == material) return;
        RenderSettings.skybox = material;
        DynamicGI.UpdateEnvironment();
    }

    /// <summary>
    /// Carrega de Resources um material de skybox, com o brilho ajustado.
    /// </summary>
    public static Material LoadSkybox(string resource)
    {
        Material material = Resources.Load<Material>(resource);
        if (material == null)
        {
            Debug.LogWarning("[Cenario] Skybox '" + resource +
                             "' nao encontrada em Resources. Rode " +
                             "'Cozy Pong > Gerar material de skybox' uma vez.");
            return null;
        }
        // O brilho e ajustavel pelo menu Cozy Pong > Aparencia, porque o clarao
        // do horizonte fica em vista durante vinte minutos.
        float brightness = CozyPongSettings.Instance.skyboxBrightness;
        if (material.HasProperty("_Exposure")) material.SetFloat("_Exposure", brightness);
        return material;
    }

    public static void SetHandsOnly(bool handsOnly)
    {
        GripManager grip = Object.FindFirstObjectByType<GripManager>(FindObjectsInactive.Include);
        if (grip != null) grip.SetHandsOnly(handsOnly);
    }

    private static void BlackOutCamera()
    {
        if (!RememberCamera()) return;
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = BlackoutColor;
    }

    /// <summary>
    /// Garante o ceu na camera quando o seletor impoe um. Necessario na
    /// condicao sem jogo, cujo fundo seria preto.
    /// </summary>
    private static void ShowSkyOnCamera()
    {
        if (!RememberCamera()) return;
        _camera.clearFlags = CameraClearFlags.Skybox;
    }

    // Guarda o estado da camera de antes da condicao, que e o do lobby, para
    // que Restore o devolva.
    private static bool RememberCamera()
    {
        _camera = Camera.main;
        if (_camera == null) return false;
        _clearFlags = _camera.clearFlags;
        _background = _camera.backgroundColor;
        _cameraChanged = true;
        return true;
    }
}
