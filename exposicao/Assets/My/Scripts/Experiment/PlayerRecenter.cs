using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Recoloca o participante no centro do lobby, olhando para a frente dele.
///
/// O headset mede a posicao em relacao ao centro do espaco de jogo do Quest, e
/// nao em relacao ao jogo. Se a pessoa coloca o headset fora desse centro, ou
/// virada para outro lado, ela aparece deslocada no lobby, de costas para os
/// paineis. Recentrar move o XR Origin de modo que a cabeca dela caia
/// exatamente no ponto e na direcao em que o origin estava na cena.
///
/// So a posicao horizontal e o giro em torno do eixo vertical mudam: a altura
/// da cabeca continua a real. Chamado depois do tutorial e depois do codigo,
/// para que ela chegue ao lobby ja centrada.
/// </summary>
public static class PlayerRecenter
{
    private static Vector3 _homePosition;
    private static Vector3 _homeForward;
    private static bool _homeSaved;

    /// <summary>
    /// Guarda onde o XR Origin esta na cena, antes de qualquer recentragem.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void SaveHome()
    {
        _homeSaved = false;
        XROrigin origin = Object.FindFirstObjectByType<XROrigin>();
        if (origin == null) return;
        _homePosition = origin.transform.position;
        // Frente e a direcao da tela de condicoes, no lobby, que fica do lado
        // da mesa do adversario. A frente do XR Origin na cena nao serve: ele
        // esta girado, e o jogador acabava de costas para os paineis.
        _homeForward = Vector3.ProjectOnPlane(origin.transform.forward, Vector3.up).normalized;
        GameObject menu = GameObject.Find("Condition Select Menu");
        if (menu == null)
        {
            foreach (Canvas c in Resources.FindObjectsOfTypeAll<Canvas>())
                if (c.gameObject.scene.IsValid() && c.name == "Condition Select Menu") { menu = c.gameObject; break; }
        }
        if (menu != null)
        {
            Vector3 toMenu = Vector3.ProjectOnPlane(menu.transform.position - _homePosition, Vector3.up);
            if (toMenu.sqrMagnitude > 0.01f) _homeForward = toMenu.normalized;
        }
        _homeSaved = _homeForward.sqrMagnitude > 0.5f;
        ListenToSystemRecenter();
    }

    /// <summary>
    /// Troca o ponto de recentragem. A versao de exposicao usa o lugar do
    /// jogador na mesa, de frente para ela, em vez do centro do lobby.
    /// </summary>
    public static void SetHome(Vector3 position, Vector3 forward)
    {
        forward = Vector3.ProjectOnPlane(forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f) return;
        _homePosition = position;
        _homeForward = forward.normalized;
        _homeSaved = true;
    }

    private static readonly List<XRInputSubsystem> _subsystems = new List<XRInputSubsystem>();

    /// <summary>
    /// O recentrar do sistema (segurar o botao Meta) poe a cabeca na origem do
    /// rastreamento, que nao e o ponto de casa depois de uma recentragem do
    /// jogo. Quando ele acontece, o jogo recentra de novo para o ponto de casa.
    /// </summary>
    private static void ListenToSystemRecenter()
    {
        SubsystemManager.GetSubsystems(_subsystems);
        for (int i = 0; i < _subsystems.Count; i++)
        {
            _subsystems[i].trackingOriginUpdated -= OnTrackingOriginUpdated;
            _subsystems[i].trackingOriginUpdated += OnTrackingOriginUpdated;
        }
    }

    private static void OnTrackingOriginUpdated(XRInputSubsystem subsystem)
    {
        RecenterSoon();
    }

    /// <summary>
    /// Recentra alguns quadros depois, quando o rastreamento ja assentou de
    /// qualquer mudanca feita no mesmo quadro, como desligar o passthrough.
    /// </summary>
    public static void RecenterSoon()
    {
        GameObject host = new GameObject("[Recenter]");
        host.AddComponent<DelayedRecenter>();
    }

    private class DelayedRecenter : MonoBehaviour
    {
        private int _frames = 3;

        private void Update()
        {
            if (--_frames > 0) return;
            Recenter();
            Destroy(gameObject);
        }
    }

    public static void Recenter()
    {
        if (!_homeSaved) return;
        XROrigin origin = Object.FindFirstObjectByType<XROrigin>();
        if (origin == null || origin.Camera == null) return;

        origin.MatchOriginUpCameraForward(Vector3.up, _homeForward);

        Vector3 target = _homePosition;
        target.y = origin.Camera.transform.position.y;
        origin.MoveCameraToWorldLocation(target);

        Debug.Log("[Recentrar] Participante recolocado no centro do lobby.");
    }
}
