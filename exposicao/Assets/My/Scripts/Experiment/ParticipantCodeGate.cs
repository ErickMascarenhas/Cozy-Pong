using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using XRDevice = UnityEngine.XR.InputDevice;
using XRUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// Tela de identificacao do participante, mostrada antes de liberar o lobby.
///
/// O mesmo dispositivo e usado por varias pessoas, e o desempenho de cada uma
/// precisa ser separavel na analise. Em vez de digitar nome ou matricula dentro
/// da experiencia, o participante informa um codigo de quatro toques nos botoes
/// dos controles, ditado em voz alta por quem o acompanha.
///
/// Sao oito botoes possiveis: grip, primario, secundario e clique do analogico,
/// em cada mao. Menu e Meta pertencem ao sistema e o gatilho fica reservado
/// para acionar os dois botoes desta propria tela. Repeticoes sao permitidas,
/// entao o espaco de codigos e 8^4 = 4096.
///
/// A leitura dos botoes usa UnityEngine.XR.InputDevices, e nao caminhos de
/// binding do Input System: os nomes das feature usages sao estaveis entre
/// OpenXR e o plugin da Oculus, enquanto os caminhos de binding variam com o
/// layout do controle reconhecido.
///
/// Antes da tela de codigo roda o tutorial de controles (ControllerTutorial).
/// A tela de codigo aparece assim que o ultimo botao do tutorial e apertado.
/// O tutorial pode ser desligado em Cozy Pong > Aparencia.
///
/// Durante as duas telas o passthrough fica ligado e as maos virtuais ficam
/// escondidas, para que a pessoa veja os proprios controles enquanto aperta
/// os botoes. Os raios de apontar continuam, porque Confirmar e Apagar sao
/// clicados apontando. Tudo volta ao normal quando o lobby abre.
///
/// O jogo ja abre assim: lobby escondido e passthrough ligado no primeiro
/// quadro, antes de qualquer imagem ser desenhada, sem relance do lobby. E o
/// participante e recentrado ao fim do tutorial e ao fim do codigo, para chegar
/// ao lobby no centro e de frente para os paineis.
/// </summary>
public class ParticipantCodeGate : MonoBehaviour
{
    private const float Distance = 1.5f;
    private const float Height = -0.10f;

    private static readonly CodeButton[] AllButtons =
    {
        CodeButton.LeftGrip, CodeButton.LeftPrimary, CodeButton.LeftSecondary, CodeButton.LeftThumbstick,
        CodeButton.RightGrip, CodeButton.RightPrimary, CodeButton.RightSecondary, CodeButton.RightThumbstick
    };

    private readonly List<CodeButton> _entered = new List<CodeButton>();
    private readonly bool[] _wasPressed = new bool[8];

    private Camera _camera;
    private WristMenuManager _wrist;
    private GameObject _lobbyObject;
    private Canvas _canvas;
    private Image[] _slots;
    private TextMeshProUGUI _status;
    private Button _submitButton;
    private bool _finished;

    private GripManager _grip;
    private bool _lobbyWasActive = true;

    public static bool IsBlocking { get; private set; }

    // ------------------------------------------------------------------
    // ciclo de vida
    // ------------------------------------------------------------------

    private void Awake()
    {
        // Marcado ja no Awake: o gerenciador da sessao consulta isto no primeiro
        // quadro e nao pode comecar a exposicao antes da identificacao.
        IsBlocking = true;
    }

    private void Start()
    {
        StartCoroutine(Begin());
    }

    private IEnumerator Begin()
    {
        // Tudo isto roda no Start, antes do primeiro quadro ser desenhado: o
        // participante ja abre o jogo no passthrough, sem ver o lobby.
        if (!HideGame())
        {
            Debug.LogWarning("[Participante] Sem camera principal; a identificacao foi ignorada.");
            Destroy(gameObject);
            yield break;
        }

        // Outros componentes da cena terminam de iniciar nos primeiros quadros
        // e podem religar o lobby; o estado e reafirmado depois deles.
        yield return null;
        yield return null;
        HideGame();

        if (CozyPongSettings.Instance.showControllerTutorial)
        {
            ControllerTutorial tutorial = gameObject.AddComponent<ControllerTutorial>();
            tutorial.Begin(_camera);
            while (!tutorial.Finished) yield return null;
            Destroy(tutorial);
            PlayerRecenter.RecenterSoon();
        }

        BuildInterface();
        Place(true);
        Refresh();
    }

    /// <summary>
    /// Esconde o lobby, liga o passthrough e esconde as maos virtuais. Pode ser
    /// chamado mais de uma vez. Falso se nao houver camera.
    /// </summary>
    private bool HideGame()
    {
        if (_camera == null) _camera = Camera.main;
        if (_camera == null) return false;

        if (_wrist == null)
        {
            _wrist = FindFirstObjectByType<WristMenuManager>(FindObjectsInactive.Include);
            if (_wrist != null)
            {
                _lobbyObject = _wrist.lobbyObject;
                if (_lobbyObject != null) _lobbyWasActive = _lobbyObject.activeSelf;
            }
        }
        if (_lobbyObject != null && _lobbyObject.activeSelf) _lobbyObject.SetActive(false);

        Passthrough.Begin(_camera);

        ExperimentStage.SetHandsOnly(true);
        if (_grip == null) _grip = FindFirstObjectByType<GripManager>(FindObjectsInactive.Include);
        if (_grip != null) _grip.SetModelsHidden(true);
        return true;
    }

    private void OnDestroy()
    {
        IsBlocking = false;
        // Garantia, caso o objeto seja destruido antes do Confirmar.
        Passthrough.End();
    }

    // ------------------------------------------------------------------
    // leitura dos botoes
    // ------------------------------------------------------------------

    private void Update()
    {
        if (_finished || _canvas == null) return;

        Place(false);
        WorldPanel.KeepWristMenuClosed(ref _wrist);

        XRDevice left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        XRDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);

        for (int i = 0; i < AllButtons.Length; i++)
        {
            CodeButton button = AllButtons[i];
            bool pressed = ReadButton(button, left, right) || ReadKeyboardFallback(i);
            if (pressed && !_wasPressed[i]) Append(button);
            _wasPressed[i] = pressed;
        }
    }

    private static bool ReadButton(CodeButton button, XRDevice left, XRDevice right)
    {
        XRDevice device = ParticipantSession.IsLeftHand(button) ? left : right;
        if (!device.isValid) return false;

        InputFeatureUsage<bool> usage;
        switch (button)
        {
            case CodeButton.LeftGrip:
            case CodeButton.RightGrip:
                usage = XRUsages.gripButton; break;
            case CodeButton.LeftPrimary:
            case CodeButton.RightPrimary:
                usage = XRUsages.primaryButton; break;
            case CodeButton.LeftSecondary:
            case CodeButton.RightSecondary:
                usage = XRUsages.secondaryButton; break;
            default:
                usage = XRUsages.primary2DAxisClick; break;
        }

        bool value;
        return device.TryGetFeatureValue(usage, out value) && value;
    }

    /// <summary>
    /// Teclas 1 a 8 no editor, para conferir a tela sem o dispositivo. No
    /// aparelho nao ha teclado, entao isto simplesmente nunca dispara.
    /// </summary>
    private static bool ReadKeyboardFallback(int index)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return false;
        switch (index)
        {
            case 0: return keyboard.digit1Key.isPressed;
            case 1: return keyboard.digit2Key.isPressed;
            case 2: return keyboard.digit3Key.isPressed;
            case 3: return keyboard.digit4Key.isPressed;
            case 4: return keyboard.digit5Key.isPressed;
            case 5: return keyboard.digit6Key.isPressed;
            case 6: return keyboard.digit7Key.isPressed;
            case 7: return keyboard.digit8Key.isPressed;
            default: return false;
        }
    }

    private void Append(CodeButton button)
    {
        if (_entered.Count >= ParticipantSession.CodeLength) return;
        _entered.Add(button);
        Refresh();
    }

    private void ResetEntry()
    {
        _entered.Clear();
        Refresh();
    }

    private void Submit()
    {
        if (_entered.Count != ParticipantSession.CodeLength) return;

        ParticipantSession.SetCode(ParticipantSession.Compose(_entered));
        _finished = true;

        Passthrough.End();
        if (_grip != null) _grip.SetModelsHidden(false);
        ExperimentStage.SetHandsOnly(false);
        PlayerRecenter.RecenterSoon();
        // Volta ao estado anterior, e nao a ativo: numa sessao armada quem
        // decide o que fica em cena e o gerenciador da sessao.
        if (_lobbyObject != null) _lobbyObject.SetActive(_lobbyWasActive);

        IsBlocking = false;
        Destroy(gameObject);
    }

    // ------------------------------------------------------------------
    // posicionamento
    // ------------------------------------------------------------------

    private void Place(bool immediate)
    {
        if (_canvas == null) return;
        WorldPanel.Place(_camera, _canvas.transform, Distance, Height, immediate);
    }

    // ------------------------------------------------------------------
    // interface
    // ------------------------------------------------------------------

    private void BuildInterface()
    {
        _canvas = WorldPanel.CreateCanvas(transform, "Participant Code Canvas", new Vector2(1100f, 720f));
        RectTransform rect = _canvas.GetComponent<RectTransform>();

        WorldPanel.AddImage(rect, "Background", new Color(0.05f, 0.04f, 0.09f, 0.97f),
                            Vector2.zero, new Vector2(1100f, 720f));

        WorldPanel.AddText(rect, "Title", "Código do participante", 46, FontStyles.Bold,
                           new Color(1f, 0.90f, 0.62f), new Vector2(0f, 285f), new Vector2(1000f, 70f));

        WorldPanel.AddText(rect, "Instruction",
                           "Pressione os quatro botões que o pesquisador ditar.\n" +
                           "Grip, X/A, Y/B ou clique do analógico, em qualquer mão.",
                           28, FontStyles.Normal, new Color(0.86f, 0.86f, 0.92f),
                           new Vector2(0f, 205f), new Vector2(1000f, 90f));

        // "Caixa de texto": nao aceita teclado, so recebe o icone de cada toque.
        WorldPanel.AddImage(rect, "Field", new Color(0.10f, 0.08f, 0.18f, 1f),
                            new Vector2(0f, 40f), new Vector2(860f, 210f));

        _slots = new Image[ParticipantSession.CodeLength];
        float step = 200f;
        float start = -(step * (ParticipantSession.CodeLength - 1)) / 2f;
        for (int i = 0; i < _slots.Length; i++)
        {
            Image box = WorldPanel.AddImage(rect, "Slot " + i, new Color(0.16f, 0.13f, 0.28f, 1f),
                                            new Vector2(start + i * step, 40f), new Vector2(170f, 170f));
            Image icon = WorldPanel.AddImage(box.rectTransform, "Icon", Color.white,
                                             Vector2.zero, new Vector2(150f, 150f));
            icon.enabled = false;
            icon.preserveAspect = true;
            _slots[i] = icon;
        }

        _status = WorldPanel.AddText(rect, "Status", "", 30, FontStyles.Bold,
                                     new Color(0.72f, 0.72f, 0.80f),
                                     new Vector2(0f, -105f), new Vector2(1000f, 50f));

        WorldPanel.AddButton(rect, "Reset", "Apagar", new Vector2(-200f, -215f),
                             new Color(0.30f, 0.16f, 0.30f), ResetEntry);
        _submitButton = WorldPanel.AddButton(rect, "Submit", "Confirmar", new Vector2(200f, -215f),
                                             new Color(0.28f, 0.20f, 0.52f), Submit);
    }

    private void Refresh()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            bool filled = i < _entered.Count;
            _slots[i].enabled = filled;
            if (filled) _slots[i].sprite = IconFor(_entered[i]);
        }

        bool complete = _entered.Count == ParticipantSession.CodeLength;
        if (_submitButton != null) _submitButton.interactable = complete;
        if (_status != null)
        {
            _status.text = complete
                ? "Código " + ParticipantSession.Compose(_entered) + " — confirme para continuar."
                : _entered.Count + " de " + ParticipantSession.CodeLength + " botões";
        }
    }

    private static readonly Dictionary<CodeButton, Sprite> _icons = new Dictionary<CodeButton, Sprite>();

    /// <summary>
    /// Por padrao usa os icones proprios desta tela. O menu Cozy Pong >
    /// Aparencia troca para os icones de Assets/My/Icons, e volta atras a
    /// qualquer momento.
    /// </summary>
    private static Sprite IconFor(CodeButton button)
    {
        CozyPongSettings settings = CozyPongSettings.Instance;
        if (settings.useProjectIcons)
        {
            Sprite fromProject = settings.ProjectIconFor(button);
            if (fromProject != null) return fromProject;
            Debug.LogWarning("[Participante] Icone do projeto ausente para " + button +
                             "; usando o icone proprio.");
        }

        Sprite sprite;
        if (_icons.TryGetValue(button, out sprite) && sprite != null) return sprite;

        Texture2D texture = Resources.Load<Texture2D>(
            "CozyPong/Buttons/" + ParticipantSession.ShortCode(button));
        if (texture == null)
        {
            Debug.LogWarning("[Participante] Icone ausente para " + button + ".");
            return null;
        }
        sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                               new Vector2(0.5f, 0.5f), 100f);
        _icons[button] = sprite;
        return sprite;
    }
}
