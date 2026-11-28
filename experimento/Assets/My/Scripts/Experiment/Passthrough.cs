using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Passthrough do Quest: a imagem das cameras do headset aparece atras do
/// que o jogo desenha.
///
/// Fica ligado so antes do lobby, no tutorial de controles e na tela de
/// codigo. Ali o participante precisa achar os botoes nos controles de
/// verdade, e ver as proprias maos ajuda mais do que qualquer imagem. No lobby
/// o jogo entra de vez, com cenario proprio, e o passthrough sai.
///
/// Vem do pacote Unity OpenXR: Meta, sobre o AR Foundation. Ligar e acrescentar
/// uma sessao de AR e um ARCameraManager na camera principal, com o fundo da
/// camera transparente: o que o jogo deixa com alfa zero, o headset preenche
/// com a imagem real. Os recursos "Meta Quest: Session" e "Meta Quest: Camera
/// (Passthrough)" precisam estar ativos no OpenXR do Android; o editor os ativa
/// sozinho (CozyPongBuild).
///
/// Onde nao ha passthrough, no editor ou com os recursos desligados, o fundo
/// transparente aparece preto, que era o fundo destas telas antes.
/// </summary>
public static class Passthrough
{
    /// <summary>Fundo transparente: alfa zero e o que deixa a imagem real aparecer.</summary>
    private static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

    private static Camera _camera;
    private static GameObject _session;
    private static ARCameraManager _cameraManager;
    private static bool _addedCameraManager;

    private static CameraClearFlags _clearFlags;
    private static Color _background;
    private static bool _postProcessing;
    private static AntialiasingMode _antialiasing;

    public static bool IsOn { get; private set; }

    public static void Begin(Camera camera)
    {
        if (IsOn || camera == null) return;
        _camera = camera;
        IsOn = true;

        _clearFlags = camera.clearFlags;
        _background = camera.backgroundColor;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Clear;

        // O pos-processamento do URP devolve alfa 1 em toda a imagem, o que
        // cobriria o passthrough. Fica desligado so enquanto ele estiver ativo.
        UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
        if (data != null)
        {
            _postProcessing = data.renderPostProcessing;
            _antialiasing = data.antialiasing;
            data.renderPostProcessing = false;
            data.antialiasing = AntialiasingMode.None;
        }

        if (_session == null)
        {
            _session = new GameObject("Passthrough Session");
            _session.AddComponent<ARSession>();
            Object.DontDestroyOnLoad(_session);
        }

        _cameraManager = camera.GetComponent<ARCameraManager>();
        _addedCameraManager = _cameraManager == null;
        if (_addedCameraManager) _cameraManager = camera.gameObject.AddComponent<ARCameraManager>();
        _cameraManager.enabled = true;

        Debug.Log("[Passthrough] Ligado.");
    }

    public static void End()
    {
        if (!IsOn) return;
        IsOn = false;

        if (_cameraManager != null)
        {
            if (_addedCameraManager) Object.Destroy(_cameraManager);
            else _cameraManager.enabled = false;
        }
        _cameraManager = null;

        // A sessao de AR fica viva: destrui-la faz o Quest refazer o espaco de
        // rastreamento logo em seguida, e o participante, recem recentrado,
        // aparecia fora do lobby. Desligar o ARCameraManager ja tira o
        // passthrough.

        if (_camera != null)
        {
            _camera.clearFlags = _clearFlags;
            _camera.backgroundColor = _background;
            UniversalAdditionalCameraData data = _camera.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = _postProcessing;
                data.antialiasing = _antialiasing;
            }
        }
        _camera = null;

        Debug.Log("[Passthrough] Desligado.");
    }
}
