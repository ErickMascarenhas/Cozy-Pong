using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XRDevice = UnityEngine.XR.InputDevice;
using XRUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// Fluxo da versao de exposicao (APK compilado com COZYPONG_EXPOSICAO).
///
/// A pessoa coloca o headset e ve, no ceu do espaco, o aviso para apertar
/// qualquer botao. Ao apertar, conta "3, 2, 1" e joga uma musica inteira. No
/// fim aparece "Obrigado por jogar!". Sem lobby, sem codigo de participante,
/// sem menu de pulso e sem registro em disco.
///
/// A troca de pessoa e percebida pelo sensor de proximidade do headset: ao
/// ser tirado, o Quest tira o foco do aplicativo. Se o foco volta depois de
/// pelo menos <see cref="SwapSeconds"/> e uma partida tinha comecado, o jogo
/// volta a tela inicial, ja com a musica seguinte do rodizio. Uma ida rapida
/// ao menu Meta nao reinicia nada.
/// </summary>
public class ExhibitionFlow : MonoBehaviour
{
    private const string TrackPref = "CozyPongExpo.NextTrack";
    private const float SwapSeconds = 3f;
    private const float Distance = 1.6f;
    private const float Height = 0f;

    private Camera _camera;
    private WristMenuManager _wrist;
    private GameObject _lobbyObject;
    private GripManager _grip;

    private Canvas _canvas;
    private TextMeshProUGUI _title;
    private TextMeshProUGUI _prompt;
    private RectTransform _background;
    private bool _thanksShown;
    private const float Margin = 60f;

    private bool _waitingForPress;
    private bool _needsRelease;
    private bool _matchStarted;
    private bool _focusLost;
    private DateTime _focusLostAt;

    private void Start()
    {
        StartCoroutine(Boot());
    }

    private IEnumerator Boot()
    {
        WristMenuManager.Disabled = true;
        SetTableHome();
        HideLobby();
        // Componentes da cena terminam de iniciar nos primeiros quadros e podem
        // religar o lobby; o estado e reafirmado depois deles.
        yield return null;
        yield return null;
        HideLobby();

        BuildInterface();
        while (PlaylistNavigator.Instance == null || !PlaylistNavigator.Instance.IsReady)
        {
            HideLobby();
            yield return null;
        }
        ShowStartScreen();
    }

    // ------------------------------------------------------------------
    // estados
    // ------------------------------------------------------------------

    private void ShowStartScreen()
    {
        _matchStarted = false;
        HideLobby();
        if (SceneryChoice.SpaceSkybox != null && RenderSettings.skybox != SceneryChoice.SpaceSkybox)
        {
            RenderSettings.skybox = SceneryChoice.SpaceSkybox;
            DynamicGI.UpdateEnvironment();
        }
        if (_grip == null) _grip = FindFirstObjectByType<GripManager>(FindObjectsInactive.Include);
        // Pessoa nova: as duas raquetes voltam a pegada original, na direita.
        if (_grip != null)
        {
            _grip.ResetRacket(false);
            _grip.ResetRacket(true);
            _grip.SetRightHand();
        }

        _thanksShown = false;
        SetLayout(false);
        _title.text = "Cozy Pong";
        _prompt.text = "Aperte qualquer botão para começar";
        _canvas.gameObject.SetActive(true);
        Place(true);
        PlayerRecenter.RecenterSoon();

        _waitingForPress = true;
        // Um botao que ja estava apertado, da pessoa anterior, nao conta.
        _needsRelease = true;
    }

    private IEnumerator Countdown()
    {
        _waitingForPress = false;
        _matchStarted = true;

        int index = PlayerPrefs.GetInt(TrackPref, 0);
        int count = ExperimentConfigs.ExhibitionTracks.Length;
        index = ((index % count) + count) % count;
        ExperimentConfigs.ExhibitionTrackIndex = index;
        // A posicao avanca ja no inicio: se a pessoa sair no meio, a proxima
        // ouve a musica seguinte, e nao a mesma de novo.
        PlayerPrefs.SetInt(TrackPref, (index + 1) % count);
        PlayerPrefs.Save();

        PlayerRecenter.RecenterSoon();
        _title.text = "";
        for (int n = 3; n >= 1; n--)
        {
            _prompt.text = "<size=200%>" + n + "</size>";
            yield return new WaitForSeconds(1f);
        }
        _canvas.gameObject.SetActive(false);

        Debug.Log("[Exposicao] Partida com " + ExperimentConfigs.ExhibitionTracks[index].songObjectName + ".");
        PlaylistNavigator.Instance.StartCondition(ExperimentCondition.EXPO_Exhibition);
    }

    private void ResetForNextPerson()
    {
        Debug.Log("[Exposicao] Headset recolocado; voltando a tela inicial.");
        StopAllCoroutines();
        if (PlaylistNavigator.Instance != null) PlaylistNavigator.Instance.ResetForExhibition();
        ShowStartScreen();
    }

    // ------------------------------------------------------------------
    // quadro a quadro
    // ------------------------------------------------------------------

    private void Update()
    {
        WorldPanel.KeepWristMenuClosed(ref _wrist);
        if (_thanksShown) Place(false);
        else if (_matchStarted && PlaylistNavigator.Instance != null &&
                 PlaylistNavigator.Instance.IsShowingCompletion) ShowThanks();
        if (!_waitingForPress) return;

        HideLobby();
        Place(false);

        bool any = AnyButtonPressed();
        if (_needsRelease)
        {
            if (!any) _needsRelease = false;
            return;
        }
        if (any) StartCoroutine(Countdown());
    }

    private static readonly InputFeatureUsage<bool>[] Buttons =
    {
        XRUsages.triggerButton, XRUsages.gripButton, XRUsages.primaryButton,
        XRUsages.secondaryButton, XRUsages.primary2DAxisClick
    };

    private static bool AnyButtonPressed()
    {
        if (Pressed(InputDevices.GetDeviceAtXRNode(XRNode.LeftHand))) return true;
        if (Pressed(InputDevices.GetDeviceAtXRNode(XRNode.RightHand))) return true;
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.spaceKey.isPressed;
    }

    private static bool Pressed(XRDevice device)
    {
        if (!device.isValid) return false;
        for (int i = 0; i < Buttons.Length; i++)
        {
            bool value;
            if (device.TryGetFeatureValue(Buttons[i], out value) && value) return true;
        }
        return false;
    }

    // ------------------------------------------------------------------
    // troca de pessoa
    // ------------------------------------------------------------------

    private void OnApplicationFocus(bool focused) { OnFocusChanged(focused); }
    private void OnApplicationPause(bool paused) { OnFocusChanged(!paused); }

    private void OnFocusChanged(bool focused)
    {
        if (!focused)
        {
            if (!_focusLost)
            {
                _focusLost = true;
                _focusLostAt = DateTime.UtcNow;
                // Fora de foco (menu Meta, headset tirado) a partida e a
                // musica param, e voltam de onde estavam com o foco.
                _pausedServe = FindFirstObjectByType<ServeManager>();
                if (_pausedServe != null && !_pausedServe.isServingPaused) _pausedServe.PauseGame();
                else _pausedServe = null;
            }
            return;
        }

        if (!_focusLost) return;
        _focusLost = false;
        double away = (DateTime.UtcNow - _focusLostAt).TotalSeconds;
        if (away >= SwapSeconds && _matchStarted && _canvas != null)
        {
            _pausedServe = null;
            ResetForNextPerson();
            return;
        }
        if (_pausedServe != null) _pausedServe.ResumeGame();
        _pausedServe = null;
    }

    private ServeManager _pausedServe;

    // ------------------------------------------------------------------
    // cena e interface
    // ------------------------------------------------------------------

    /// <summary>
    /// Ponto de casa da exposicao: atras dos pontos onde a bola chega para ser
    /// rebatida, olhando para o canhao, do outro lado da mesa.
    /// </summary>
    private static void SetTableHome()
    {
        ServeManager serve = null;
        foreach (ServeManager s in Resources.FindObjectsOfTypeAll<ServeManager>())
            if (s.gameObject.scene.IsValid() && s.targetAirPoints != null && s.targetAirPoints.Length > 0 &&
                s.spawnPoints != null && s.spawnPoints.Length > 0) { serve = s; break; }
        if (serve == null)
        {
            Debug.LogWarning("[Exposicao] Sem ServeManager; recentragem continua no lobby.");
            return;
        }

        Vector3 hit = Average(serve.targetAirPoints);
        Vector3 cannon = Average(serve.spawnPoints);
        Vector3 forward = Vector3.ProjectOnPlane(cannon - hit, Vector3.up).normalized;
        Vector3 home = hit - forward * PlayerBehindHit;
        PlayerRecenter.SetHome(home, forward);
        Debug.Log("[Exposicao] Casa na mesa: " + home + ", frente " + forward + ".");
    }

    // Distancia entre a cabeca e o ponto de rebatida: o braco estendido com a raquete.
    private const float PlayerBehindHit = 0.45f;

    private static Vector3 Average(Transform[] points)
    {
        Vector3 sum = Vector3.zero;
        int n = 0;
        for (int i = 0; i < points.Length; i++)
            if (points[i] != null) { sum += points[i].position; n++; }
        return n > 0 ? sum / n : Vector3.zero;
    }

    private void HideLobby()
    {
        if (_lobbyObject == null)
        {
            if (_wrist == null) _wrist = FindFirstObjectByType<WristMenuManager>(FindObjectsInactive.Include);
            if (_wrist != null) _lobbyObject = _wrist.lobbyObject;
        }
        if (_lobbyObject != null && _lobbyObject.activeSelf) _lobbyObject.SetActive(false);
    }

    /// <summary>
    /// Agradecimento no fim da musica: so o texto, centrado, num retangulo
    /// justo com a mesma margem dos quatro lados, na altura dos olhos.
    /// </summary>
    private void ShowThanks()
    {
        _thanksShown = true;
        SetLayout(true);
        _title.text = PlaylistNavigator.ExhibitionCompletionTitle;
        Vector2 text = _title.GetPreferredValues(_title.text);
        _title.rectTransform.sizeDelta = text;
        _background.sizeDelta = text + new Vector2(2f * Margin, 2f * Margin);
        _canvas.gameObject.SetActive(true);
        Place(true);
    }

    private void SetLayout(bool thanks)
    {
        _prompt.gameObject.SetActive(!thanks);
        _title.rectTransform.anchoredPosition = thanks ? Vector2.zero : new Vector2(0f, 110f);
        if (!thanks)
        {
            _title.rectTransform.sizeDelta = new Vector2(900f, 110f);
            _background.sizeDelta = new Vector2(1000f, 460f);
        }
    }

    private void Place(bool immediate)
    {
        if (_camera == null) _camera = Camera.main;
        if (_canvas == null || _camera == null) return;
        WorldPanel.Place(_camera, _canvas.transform, Distance, Height, immediate);
    }

    private void BuildInterface()
    {
        _canvas = WorldPanel.CreateCanvas(transform, "Exhibition Canvas", new Vector2(1000f, 460f));
        RectTransform rect = _canvas.GetComponent<RectTransform>();

        _background = WorldPanel.AddImage(rect, "Background", new Color(0.05f, 0.04f, 0.09f, 0.92f),
                                          Vector2.zero, new Vector2(1000f, 460f)).rectTransform;
        _title = WorldPanel.AddText(rect, "Title", "Cozy Pong", 64, FontStyles.Bold,
                                    new Color(1f, 0.90f, 0.62f), new Vector2(0f, 110f), new Vector2(900f, 110f));
        _prompt = WorldPanel.AddText(rect, "Prompt", "", 40, FontStyles.Normal,
                                     new Color(0.90f, 0.90f, 0.96f), new Vector2(0f, -60f), new Vector2(900f, 220f));
        _canvas.gameObject.SetActive(false);
    }
}
