using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using XRDevice = UnityEngine.XR.InputDevice;
using XRUsages = UnityEngine.XR.CommonUsages;

/// <summary>
/// Tutorial de controles, mostrado antes da tela de codigo do participante.
///
/// Nos testes, boa parte das pessoas nao sabia onde ficavam gatilho, grip,
/// analogico e os botoes de face, e o pesquisador precisava ensinar um por um
/// antes de ditar o codigo. Aqui o proprio jogo ensina: mostra os dois
/// controles, destaca um botao por vez, diz o nome e, numa linha so, onde fica
/// e para que serve, e so avanca quando a pessoa aperta aquele botao. Se
/// apertar outro, diz qual foi.
///
/// Termina sozinho no ultimo botao e passa direto para a tela de codigo. O
/// botao Meta fica de fora: ele pertence ao sistema, e nao ao jogo.
///
/// Roda dentro da ParticipantCodeGate, que ja ligou o passthrough e escondeu
/// maos e raquetes, para que a pessoa veja os proprios controles enquanto
/// aperta. Enquanto as maos estao sem raquete, X e A nao trocam a raquete de
/// mao, entao o tutorial nao altera nada do jogo.
///
/// A imagem vem de ferramentas/dev/gerar-imagem-controles.py, e as posicoes
/// dos botoes abaixo foram copiadas da saida daquele script.
/// </summary>
public class ControllerTutorial : MonoBehaviour
{
    private const float Distance = 1.7f;
    private const float Height = -0.05f;
    private const float SuccessHoldSeconds = 0.9f;
    private const string ImageResource = "CozyPong/Tutorial/Controles";

    private static readonly Vector2 PanelSize = new Vector2(1500f, 1220f);
    // O fundo vai do titulo ate o aviso, que agora e a ultima linha.
    private static readonly Vector2 BackgroundCenter = new Vector2(0f, 45f);
    private static readonly Vector2 BackgroundSize = new Vector2(1500f, 1130f);
    private static readonly Vector2 ImageSize = new Vector2(1300f, 699f);
    private static readonly Vector2 ImageCenter = new Vector2(0f, 100f);

    private static readonly Color Gold = new Color(1f, 0.90f, 0.62f);
    private static readonly Color Soft = new Color(0.86f, 0.86f, 0.92f);
    private static readonly Color Dim = new Color(0.66f, 0.66f, 0.76f);
    private static readonly Color LeftColor = new Color(0.30f, 0.85f, 0.84f);
    private static readonly Color RightColor = new Color(0.65f, 0.48f, 0.94f);
    private static readonly Color SuccessColor = new Color(0.45f, 0.90f, 0.55f);
    private static readonly Color HintColor = new Color(1f, 0.72f, 0.40f);

    private enum Control { Trigger, Grip, Primary, Secondary, StickClick, Menu }

    private sealed class Step
    {
        public readonly XRNode Hand;
        public readonly Control Control;
        public readonly string Name;
        public readonly string Hint;
        public readonly Vector2 Anchor;
        public readonly Vector2 RingSize;

        public Step(XRNode hand, Control control, string name, string hint,
                    Vector2 anchor, Vector2 ringSize)
        {
            Hand = hand; Control = control; Name = name; Hint = hint;
            Anchor = anchor; RingSize = ringSize;
        }
    }

    // Posicoes normalizadas na imagem, a partir do canto inferior esquerdo.
    private static readonly Vector2 LeftTrigger = new Vector2(0.2687f, 0.8628f);
    private static readonly Vector2 LeftGrip = new Vector2(0.3113f, 0.4477f);
    private static readonly Vector2 LeftStick = new Vector2(0.2075f, 0.7256f);
    private static readonly Vector2 LeftPrimary = new Vector2(0.2950f, 0.6512f);
    private static readonly Vector2 LeftSecondary = new Vector2(0.3325f, 0.7558f);
    private static readonly Vector2 LeftSystem = new Vector2(0.2375f, 0.5930f);
    private static readonly Vector2 RightTrigger = new Vector2(0.7312f, 0.8628f);
    private static readonly Vector2 RightGrip = new Vector2(0.6887f, 0.4477f);
    private static readonly Vector2 RightStick = new Vector2(0.7925f, 0.7256f);
    private static readonly Vector2 RightPrimary = new Vector2(0.7050f, 0.6512f);
    private static readonly Vector2 RightSecondary = new Vector2(0.6675f, 0.7558f);

    private static readonly Vector2 TriggerRing = new Vector2(150f, 100f);
    private static readonly Vector2 GripRing = new Vector2(100f, 180f);
    private static readonly Vector2 StickRing = new Vector2(135f, 135f);
    private static readonly Vector2 FaceRing = new Vector2(95f, 95f);
    private static readonly Vector2 SystemRing = new Vector2(70f, 70f);

    /// <summary>
    /// A ordem agrupa por tipo de botao: primeiro os dois gatilhos, depois os
    /// dois grips, e assim por diante. Ver o mesmo botao nas duas maos, em
    /// seguida, ensina que eles existem aos pares; so os botoes de face mudam
    /// de nome entre as maos.
    /// </summary>
    private static readonly Step[] Steps =
    {
        new Step(XRNode.LeftHand, Control.Trigger, "Gatilho esquerdo",
                 "Indicador. Aponte e aperte para clicar.", LeftTrigger, TriggerRing),
        new Step(XRNode.RightHand, Control.Trigger, "Gatilho direito",
                 "Indicador. Aponte e aperte para clicar.", RightTrigger, TriggerRing),
        new Step(XRNode.LeftHand, Control.Grip, "Grip esquerdo",
                 "Dedo médio, na lateral. Fecha a mão.", LeftGrip, GripRing),
        new Step(XRNode.RightHand, Control.Grip, "Grip direito",
                 "Dedo médio, na lateral. Fecha a mão.", RightGrip, GripRing),
        new Step(XRNode.LeftHand, Control.Primary, "Botão X",
                 "Polegar. Raquete na mão esquerda.", LeftPrimary, FaceRing),
        new Step(XRNode.LeftHand, Control.Secondary, "Botão Y",
                 "Polegar, acima do X. Atalho do menu.", LeftSecondary, FaceRing),
        new Step(XRNode.RightHand, Control.Primary, "Botão A",
                 "Polegar. Raquete na mão direita.", RightPrimary, FaceRing),
        new Step(XRNode.RightHand, Control.Secondary, "Botão B",
                 "Polegar, acima do A. Atalho do menu.", RightSecondary, FaceRing),
        new Step(XRNode.LeftHand, Control.StickClick, "Analógico esquerdo",
                 "Polegar. Aperte para baixo até clicar.", LeftStick, StickRing),
        new Step(XRNode.RightHand, Control.StickClick, "Analógico direito",
                 "Polegar. Aperte para baixo até clicar.", RightStick, StickRing),
        new Step(XRNode.LeftHand, Control.Menu, "Botão Menu",
                 "Polegar, três tracinhos. Abre o menu.", LeftSystem, SystemRing)
    };

    private readonly bool[] _wasPressed = new bool[Steps.Length];

    private Camera _camera;
    private Canvas _canvas;
    private RectTransform _imageRect;
    private Image _ring;
    private TextMeshProUGUI _progress;
    private TextMeshProUGUI _name;
    private TextMeshProUGUI _hint;
    private TextMeshProUGUI _prompt;
    private TextMeshProUGUI _leftCaption;
    private TextMeshProUGUI _rightCaption;
    private WristMenuManager _wrist;

    private int _index;
    private bool _armed;
    private float _successTimer = -1f;
    private Color _ringColor;

    private static Sprite _ringSprite;

    /// <summary>Verdadeiro depois do ultimo botao.</summary>
    public bool Finished { get; private set; }

    // ------------------------------------------------------------------
    // ciclo de vida
    // ------------------------------------------------------------------

    public void Begin(Camera camera)
    {
        _camera = camera;
        BuildInterface();
        WorldPanel.Place(_camera, _canvas.transform, Distance, Height, true);
        ShowStep(0);
    }

    private void OnDestroy()
    {
        if (_canvas != null) Destroy(_canvas.gameObject);
    }

    private void Update()
    {
        if (Finished || _canvas == null) return;

        WorldPanel.Place(_camera, _canvas.transform, Distance, Height, false);
        WorldPanel.KeepWristMenuClosed(ref _wrist);
        PulseRing();

        if (_successTimer >= 0f)
        {
            _successTimer += Time.deltaTime;
            if (_successTimer >= SuccessHoldSeconds)
            {
                _successTimer = -1f;
                if (_index + 1 < Steps.Length) ShowStep(_index + 1);
                else Finish();
                return;
            }
            ReadAll(null);
            return;
        }

        ReadAll(Steps[_index]);
    }

    // ------------------------------------------------------------------
    // leitura dos botoes
    // ------------------------------------------------------------------

    /// <summary>
    /// Le os onze botoes de uma vez. Isso serve a duas coisas: detectar o
    /// botao pedido, e dizer a pessoa qual ela apertou quando errou.
    ///
    /// So conta a borda de subida. O botao pedido ainda precisa ter sido
    /// solto desde que o passo comecou, para que um botao segurado no passo
    /// anterior nao avance dois passos seguidos.
    /// </summary>
    private void ReadAll(Step current)
    {
        XRDevice left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        XRDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        Keyboard keyboard = Keyboard.current;

        Step wrong = null;
        bool hit = false;

        for (int i = 0; i < Steps.Length; i++)
        {
            Step step = Steps[i];
            bool pressed = IsPressed(step, step.Hand == XRNode.LeftHand ? left : right);

            // No editor, espaco simula o botao pedido.
            if (step == current && keyboard != null && keyboard.spaceKey.isPressed) pressed = true;

            bool rising = pressed && !_wasPressed[i];
            _wasPressed[i] = pressed;

            if (current == null) continue;

            if (step == current)
            {
                if (!pressed) _armed = true;
                else if (rising && _armed) hit = true;
            }
            else if (rising)
            {
                wrong = step;
            }
        }

        if (current == null) return;

        if (hit) Succeed(current, current.Hand == XRNode.LeftHand ? left : right);
        else if (wrong != null) HintWrong(wrong);
    }

    private static bool IsPressed(Step step, XRDevice device)
    {
        if (!device.isValid) return false;

        InputFeatureUsage<bool> usage;
        switch (step.Control)
        {
            case Control.Trigger: usage = XRUsages.triggerButton; break;
            case Control.Grip: usage = XRUsages.gripButton; break;
            case Control.Primary: usage = XRUsages.primaryButton; break;
            case Control.Secondary: usage = XRUsages.secondaryButton; break;
            case Control.StickClick: usage = XRUsages.primary2DAxisClick; break;
            default: usage = XRUsages.menuButton; break;
        }

        bool value;
        return device.TryGetFeatureValue(usage, out value) && value;
    }

    // ------------------------------------------------------------------
    // fluxo
    // ------------------------------------------------------------------

    private void ShowStep(int index)
    {
        _index = index;
        _successTimer = -1f;

        Step step = Steps[index];
        // So arma quando o botao for visto solto: ver ReadAll.
        _armed = false;

        Color handColor = step.Hand == XRNode.LeftHand ? LeftColor : RightColor;

        _progress.text = "Passo " + (index + 1) + " de " + Steps.Length;
        _name.text = step.Name;
        _name.color = handColor;
        _hint.text = step.Hint;
        _prompt.text = "Aperte este botão.";
        _prompt.color = Gold;

        _leftCaption.color = step.Hand == XRNode.LeftHand ? LeftColor : Dim;
        _rightCaption.color = step.Hand == XRNode.RightHand ? RightColor : Dim;

        _ringColor = handColor;
        MoveRing(step.Anchor, step.RingSize);
        _ring.enabled = true;
    }

    private void Succeed(Step step, XRDevice device)
    {
        _successTimer = 0f;
        _ringColor = SuccessColor;
        _prompt.text = "Isso!";
        _prompt.color = SuccessColor;

        // Um toque de vibracao na mao certa confirma pelo corpo, e nao so
        // pela tela.
        if (device.isValid) device.SendHapticImpulse(0u, 0.4f, 0.12f);
    }

    private void HintWrong(Step pressed)
    {
        _prompt.text = "Esse foi o " + InSentence(pressed.Name) + ". Tente o destacado.";
        _prompt.color = HintColor;
    }

    /// <summary>"Botão X" vira "botão X", no meio da frase.</summary>
    private static string InSentence(string name)
    {
        return char.ToLowerInvariant(name[0]) + name.Substring(1);
    }

    /// <summary>
    /// Ultimo botao apertado: o tutorial some e a tela de codigo assume, sem
    /// tela de encerramento no meio.
    /// </summary>
    private void Finish()
    {
        Finished = true;
        if (_canvas != null) _canvas.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------
    // interface
    // ------------------------------------------------------------------

    private void BuildInterface()
    {
        _canvas = WorldPanel.CreateCanvas(transform, "Controller Tutorial Canvas", PanelSize);
        RectTransform rect = _canvas.GetComponent<RectTransform>();

        WorldPanel.AddImage(rect, "Background", new Color(0.05f, 0.04f, 0.09f, 0.97f),
                            BackgroundCenter, BackgroundSize);

        WorldPanel.AddText(rect, "Title", "Conheça os controles", 46, FontStyles.Bold,
                           Gold, new Vector2(0f, 540f), new Vector2(1300f, 70f));
        _progress = WorldPanel.AddText(rect, "Progress", "", 26, FontStyles.Normal,
                                       Dim, new Vector2(0f, 488f), new Vector2(1300f, 40f));

        Image picture = WorldPanel.AddImage(rect, "Controllers", Color.white, ImageCenter, ImageSize);
        picture.preserveAspect = true;
        Texture2D texture = Resources.Load<Texture2D>(ImageResource);
        if (texture != null)
        {
            picture.sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                                           new Vector2(0.5f, 0.5f), 100f);
        }
        else
        {
            picture.color = new Color(0f, 0f, 0f, 0f);
            Debug.LogWarning("[Tutorial] Imagem dos controles ausente em Resources/" + ImageResource + ".");
        }
        _imageRect = picture.rectTransform;

        _ring = WorldPanel.AddImage(_imageRect, "Highlight", Color.white, Vector2.zero, FaceRing);
        _ring.sprite = RingSprite();
        _ring.raycastTarget = false;

        float captionY = ImageCenter.y - ImageSize.y / 2f + 30f;
        _leftCaption = WorldPanel.AddText(rect, "Left Caption", "Controle esquerdo", 30, FontStyles.Bold,
                                          LeftColor, new Vector2((0.2625f - 0.5f) * ImageSize.x, captionY),
                                          new Vector2(420f, 44f));
        _rightCaption = WorldPanel.AddText(rect, "Right Caption", "Controle direito", 30, FontStyles.Bold,
                                           RightColor, new Vector2((0.7375f - 0.5f) * ImageSize.x, captionY),
                                           new Vector2(420f, 44f));

        _name = WorldPanel.AddText(rect, "Step Name", "", 48, FontStyles.Bold,
                                   Gold, new Vector2(0f, -300f), new Vector2(1300f, 64f));
        _hint = WorldPanel.AddText(rect, "Hint", "", 32, FontStyles.Normal,
                                   Soft, new Vector2(0f, -368f), new Vector2(1320f, 50f));
        _prompt = WorldPanel.AddText(rect, "Prompt", "", 34, FontStyles.Bold,
                                     Gold, new Vector2(0f, -440f), new Vector2(1320f, 56f));
    }

    private void MoveRing(Vector2 anchor, Vector2 size)
    {
        RectTransform ring = _ring.rectTransform;
        ring.anchorMin = ring.anchorMax = anchor;
        ring.anchoredPosition = Vector2.zero;
        ring.sizeDelta = size;
    }

    private void PulseRing()
    {
        if (_ring == null || !_ring.enabled) return;
        float wave = Mathf.Sin(Time.unscaledTime * 6f);
        _ring.rectTransform.localScale = Vector3.one * (1f + 0.10f * wave);
        Color color = _ringColor;
        color.a = 0.80f + 0.20f * wave;
        _ring.color = color;
    }

    /// <summary>Anel suavizado gerado uma vez, sem depender de asset.</summary>
    private static Sprite RingSprite()
    {
        if (_ringSprite != null) return _ringSprite;

        const int size = 128;
        const float outer = 60f;
        const float thickness = 9f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        Color32[] pixels = new Color32[size * size];
        Vector2 center = new Vector2((size - 1) / 2f, (size - 1) / 2f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float fromEdge = Mathf.Min(outer - distance, distance - (outer - thickness));
                byte alpha = (byte)(Mathf.Clamp01(fromEdge + 0.5f) * 255f);
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();

        _ringSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        return _ringSprite;
    }
}
