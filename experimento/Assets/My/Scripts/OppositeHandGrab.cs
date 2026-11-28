using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using XRDevice = UnityEngine.XR.InputDevice;
using XRUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// Pegar com o grip da mao livre, a que nao esta com a raquete.
///
/// Segurando o grip com essa mao encostada na raquete, a raquete passa a
/// seguir a mao livre; ao soltar, a nova posicao em relacao a mao da raquete
/// vira a pegada. E a forma direta de mudar a pegada, alem do botao "Mudar"
/// das preferencias.
///
/// Segurando o grip com o raio dessa mao apontado para um painel, o painel
/// acompanha o raio enquanto o botao estiver apertado, e continua virado para
/// o jogador. Sem raquete (condicao sem jogo), as duas maos podem mover paineis.
///
/// Nada disso funciona antes do lobby: na tela de codigo, o grip e um dos
/// botoes do codigo.
/// </summary>
public class OppositeHandGrab : MonoBehaviour
{
    // Distancia maxima da mao livre a raquete para pega-la, em metros.
    private const float RacketReach = 0.15f;

    // Pose original de cada painel ja movido, para "Reiniciar menus".
    private static readonly Dictionary<Transform, Pose> _original = new Dictionary<Transform, Pose>();

    private GripManager _grip;
    private FreeGripManager _free;
    private WristMenuManager _wrist;
    private Camera _camera;

    private readonly bool[] _wasPressed = new bool[2];
    private int _activeHand = -1;        // 0 esquerda, 1 direita
    private bool _holdingRacket;

    private Transform _panel;
    private Transform _panelHolder;
    private Vector3 _panelLocalOffset;
    private Quaternion _panelStartRotation;
    private float _panelStartYaw;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        GameObject host = new GameObject("[OppositeHandGrab]");
        host.AddComponent<OppositeHandGrab>();
    }

    private void Update()
    {
        if (_grip == null) _grip = FindFirstObjectByType<GripManager>(FindObjectsInactive.Include);
        if (_grip == null) return;
        if (_free == null) _free = _grip.freeGripManager;
        if (_camera == null) _camera = Camera.main;

        if (ParticipantCodeGate.IsBlocking)
        {
            Release();
            return;
        }

        for (int hand = 0; hand < 2; hand++)
        {
            bool pressed = GripPressed(hand);
            bool rising = pressed && !_wasPressed[hand];
            _wasPressed[hand] = pressed;

            if (hand == _activeHand && !pressed) Release();
            else if (rising && _activeHand < 0 && IsFreeHand(hand)) TryGrab(hand);
        }

        if (_panel != null && _panelHolder != null) FollowPanel();
    }

    private bool IsFreeHand(int hand)
    {
        if (_grip.HandsOnly) return true;
        bool right = hand == 1;
        return right != _grip.RacketInRightHand;
    }

    private static bool GripPressed(int hand)
    {
        XRDevice device = InputDevices.GetDeviceAtXRNode(hand == 1 ? XRNode.RightHand : XRNode.LeftHand);
        bool value;
        return device.isValid && device.TryGetFeatureValue(XRUsages.gripButton, out value) && value;
    }

    // ------------------------------------------------------------------
    // pegar
    // ------------------------------------------------------------------

    private void TryGrab(int hand)
    {
        Transform anchor = hand == 1 ? _grip.rightHandAnchor : _grip.leftHandAnchor;

        if (!_grip.HandsOnly && _free != null && anchor != null && NearRacket(anchor.position))
        {
            if (_free.BeginHeld(anchor))
            {
                _activeHand = hand;
                _holdingRacket = true;
            }
            return;
        }

        XRRayInteractor ray = hand == 1 ? _grip.rightRayInteractor : _grip.leftRayInteractor;
        if (ray == null || !ray.isActiveAndEnabled) return;

        RaycastResult result;
        if (!ray.TryGetCurrentUIRaycastResult(out result) || result.gameObject == null) return;

        Canvas canvas = result.gameObject.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        canvas = canvas.rootCanvas;
        if (!IsMovable(canvas)) return;

        _panel = canvas.transform;
        if (!_original.ContainsKey(_panel)) _original[_panel] = new Pose(_panel.position, _panel.rotation);
        _panelHolder = ray.transform;
        _panelLocalOffset = _panelHolder.InverseTransformPoint(_panel.position);
        _panelStartRotation = _panel.rotation;
        _panelStartYaw = YawFromCamera(_panel.position);
        _activeHand = hand;
    }

    private bool NearRacket(Vector3 point)
    {
        GameObject racket = _free.CurrentRacket;
        if (racket == null || !racket.activeInHierarchy) return false;
        Collider[] colliders = racket.GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++)
        {
            Collider c = colliders[i];
            if (!c.enabled) continue;
            bool convex = !(c is MeshCollider) || ((MeshCollider)c).convex;
            Vector3 closest = convex ? c.ClosestPoint(point) : c.bounds.ClosestPoint(point);
            if ((closest - point).sqrMagnitude <= RacketReach * RacketReach) return true;
        }
        return false;
    }

    /// <summary>
    /// Paineis do mundo: nao os presos a camera, nao o menu de pulso, que ja
    /// acompanha a mao, e nao as telas de antes do lobby.
    /// </summary>
    private bool IsMovable(Canvas canvas)
    {
        if (canvas.renderMode != RenderMode.WorldSpace) return false;
        if (!canvas.gameObject.scene.IsValid() || canvas.gameObject.scene.name == "DontDestroyOnLoad") return false;
        if (_camera != null && canvas.transform.IsChildOf(_camera.transform)) return false;
        if (_wrist == null) _wrist = FindFirstObjectByType<WristMenuManager>(FindObjectsInactive.Include);
        if (_wrist != null && _wrist.menuCanvas != null && canvas.transform.IsChildOf(_wrist.menuCanvas.transform))
            return false;
        return true;
    }

    // ------------------------------------------------------------------
    // seguir e soltar
    // ------------------------------------------------------------------

    private void FollowPanel()
    {
        Vector3 position = _panelHolder.TransformPoint(_panelLocalOffset);
        float turn = Mathf.DeltaAngle(_panelStartYaw, YawFromCamera(position));
        _panel.SetPositionAndRotation(position, Quaternion.Euler(0f, turn, 0f) * _panelStartRotation);
    }

    private float YawFromCamera(Vector3 position)
    {
        if (_camera == null) return 0f;
        Vector3 direction = position - _camera.transform.position;
        return Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
    }

    /// <summary>
    /// Devolve todos os paineis movidos as posicoes da cena. Chamado pelo
    /// atalho "Reiniciar menus" do menu de pulso e pelo "Reiniciar sala".
    /// </summary>
    public static void ResetPanels()
    {
        foreach (KeyValuePair<Transform, Pose> entry in _original)
            if (entry.Key != null) entry.Key.SetPositionAndRotation(entry.Value.position, entry.Value.rotation);
        _original.Clear();
    }

    private void Release()
    {
        if (_holdingRacket && _free != null) _free.EndHeld();
        _holdingRacket = false;
        _panel = null;
        _panelHolder = null;
        _activeHand = -1;
    }
}
