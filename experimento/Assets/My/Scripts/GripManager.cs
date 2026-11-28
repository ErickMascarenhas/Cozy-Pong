using UnityEngine;
using UnityEngine.XR;

public class GripManager : MonoBehaviour
{
    [Header("FreeGripManager")]
    public FreeGripManager freeGripManager;

    [Header("Raquetes")]
    [Tooltip("Racket Left")]
    public GameObject racketLeft;
    [Tooltip("Racket Right")]
    public GameObject racketRight;

    [Header("Mao Esquerda")]
    public UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor leftRayInteractor;
    public GameObject leftHandModel;
    [Tooltip("RacketAnchor")]
    public Transform leftHandAnchor;

    [Header("Mao Direita")]
    public UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor rightRayInteractor;
    public GameObject rightHandModel;
    [Tooltip("RacketAnchor")]
    public Transform rightHandAnchor;

    private bool _isRightHand = true;
    private bool _handsOnly = false;
    private bool _modelsHidden = false;

    /// <summary>A raquete esta na mao direita. Sem efeito com HandsOnly.</summary>
    public bool RacketInRightHand { get { return _isRightHand; } }

    /// <summary>Duas maos e nenhuma raquete: condicao sem jogo e telas iniciais.</summary>
    public bool HandsOnly { get { return _handsOnly; } }

    private void Start()
    {
        _isRightHand = true;
        UpdateRacketState(forceUpdate: true);
    }

    /// <summary>
    /// Duas maos e nenhuma raquete.
    ///
    /// Usado na condicao sem jogo, em que nao ha o que rebater, e na tela de
    /// identificacao do participante, em que as duas maos precisam apontar.
    /// Enquanto estiver ligado, a troca de mao fica suspensa.
    /// </summary>
    public void SetHandsOnly(bool handsOnly)
    {
        if (_handsOnly == handsOnly) return;
        _handsOnly = handsOnly;

        if (!handsOnly)
        {
            UpdateRacketState(forceUpdate: true);
            return;
        }

        if (racketLeft) racketLeft.SetActive(false);
        if (racketRight) racketRight.SetActive(false);
        ToggleHand(leftRayInteractor, leftHandModel, true);
        ToggleHand(rightRayInteractor, rightHandModel, true);
        if (freeGripManager != null) freeGripManager.SetCurrentReferences(null, null, null);
    }

    /// <summary>
    /// Esconde ou mostra os modelos das maos, sem mexer nos raios de apontar.
    ///
    /// Usado antes do lobby, com o passthrough ligado: a pessoa ve os proprios
    /// controles pela camera do headset, e uma mao virtual por cima deles so
    /// atrapalharia. Os raios continuam, porque a tela de codigo e clicada
    /// apontando.
    /// </summary>
    public void SetModelsHidden(bool hidden)
    {
        if (_modelsHidden == hidden) return;
        _modelsHidden = hidden;

        if (_handsOnly)
        {
            ToggleHand(leftRayInteractor, leftHandModel, true);
            ToggleHand(rightRayInteractor, rightHandModel, true);
        }
        else
        {
            UpdateRacketState(forceUpdate: true);
        }
    }

    public void SetLeftHand()
    {
        if (_handsOnly) return;
        if (!_isRightHand) return;
        _isRightHand = false;
        UpdateRacketState();
    }

    public void SetRightHand()
    {
        if (_handsOnly) return;
        if (_isRightHand) return;
        _isRightHand = true;
        UpdateRacketState();
    }

    // Y e B, com o menu de pulso fechado: devolvem a raquete daquela mao a
    // pegada original. Com o menu aberto, os dois sao atalhos do menu.
    private bool _leftSecondaryWas, _rightSecondaryWas;

    private void Update()
    {
        bool left = SecondaryPressed(XRNode.LeftHand), right = SecondaryPressed(XRNode.RightHand);
        if (!WristMenuManager.IsMenuOpen)
        {
            if (left && !_leftSecondaryWas) ResetRacket(false);
            if (right && !_rightSecondaryWas) ResetRacket(true);
        }
        _leftSecondaryWas = left;
        _rightSecondaryWas = right;
    }

    private static bool SecondaryPressed(XRNode node)
    {
        bool value;
        InputDevice device = InputDevices.GetDeviceAtXRNode(node);
        return device.isValid && device.TryGetFeatureValue(CommonUsages.secondaryButton, out value) && value;
    }

    /// <summary>Devolve a raquete da mao pedida a pegada original.</summary>
    public void ResetRacket(bool right)
    {
        GameObject racket = right ? racketRight : racketLeft;
        if (racket == null) return;
        if (freeGripManager != null && freeGripManager.CurrentRacket == racket)
        {
            // Solta uma pegada em ajuste antes, senao ela regravaria o offset.
            freeGripManager.EndHeld();
            freeGripManager.ResetGrip();
        }
        else
        {
            RacketPhysics physics = racket.GetComponent<RacketPhysics>();
            if (physics != null) physics.ResetCustomOffset();
        }
    }

    private void UpdateRacketState(bool forceUpdate = false)
    {
        if (_handsOnly) return;
        if (racketLeft) racketLeft.SetActive(false);
        if (racketRight) racketRight.SetActive(false);

        GameObject currentRacket = null;
        Transform currentAnchor = null;
        GameObject currentModelToVis = null;

        if (_isRightHand)
        {
            currentRacket = racketRight;
            currentAnchor = rightHandAnchor;
            currentModelToVis = rightHandModel;
            ToggleHand(rightRayInteractor, rightHandModel, false);
            ToggleHand(leftRayInteractor, leftHandModel, true);
        }
        else
        {
            currentRacket = racketLeft;
            currentAnchor = leftHandAnchor;
            currentModelToVis = leftHandModel;
            ToggleHand(leftRayInteractor, leftHandModel, false);
            ToggleHand(rightRayInteractor, rightHandModel, true);
        }
        if (currentRacket != null) currentRacket.SetActive(true);
        if (freeGripManager != null) freeGripManager.SetCurrentReferences(currentRacket, currentAnchor, currentModelToVis);
    }

    private void ToggleHand(UnityEngine.XR.Interaction.Toolkit.Interactors.XRRayInteractor ray, GameObject model, bool state)
    {
        if (ray != null) ray.enabled = state;
        if (model != null) model.SetActive(state && !_modelsHidden);
    }
}