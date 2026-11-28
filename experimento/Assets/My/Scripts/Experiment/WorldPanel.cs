using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// Pecas comuns dos paineis montados em codigo antes do lobby: a tela de
/// codigo do participante e o tutorial de controles.
///
/// Os dois sao construidos em tempo de execucao, sem prefab, e seguem a
/// cabeca da mesma forma. Manter isso num lugar so garante que a passagem de
/// um para o outro nao mude o comportamento do painel.
/// </summary>
public static class WorldPanel
{
    public const float FollowSpeed = 3.5f;
    public const float YawDeadZone = 22f;

    /// <summary>Canvas de mundo com escala de 1 mm por unidade.</summary>
    public static Canvas CreateCanvas(Transform parent, string name, Vector2 size)
    {
        GameObject canvasObject = new GameObject(name);
        canvasObject.transform.SetParent(parent, false);

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 4f;
        canvasObject.AddComponent<GraphicRaycaster>();
        canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();

        RectTransform rect = canvas.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.localScale = Vector3.one * 0.001f;
        return canvas;
    }

    /// <summary>
    /// Mantem o painel a frente do olhar. So reposiciona quando a cabeca sai
    /// de um cone confortavel: seguir a cada quadro daria a impressao de que o
    /// painel escapa do olhar.
    /// </summary>
    public static void Place(Camera camera, Transform panel, float distance, float height, bool immediate)
    {
        if (camera == null || panel == null) return;

        Vector3 forward = camera.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
        forward.Normalize();

        Vector3 target = camera.transform.position + forward * distance + Vector3.up * height;

        Vector3 current = panel.position - camera.transform.position;
        current.y = 0f;
        float yaw = current.sqrMagnitude > 0.001f
            ? Vector3.Angle(current.normalized, forward)
            : 999f;

        if (immediate || yaw > YawDeadZone)
        {
            float t = immediate ? 1f : Time.deltaTime * FollowSpeed;
            panel.position = Vector3.Lerp(panel.position, target, t);
        }
        panel.rotation = Quaternion.Slerp(
            panel.rotation,
            Quaternion.LookRotation(panel.position - camera.transform.position, Vector3.up),
            immediate ? 1f : Time.deltaTime * FollowSpeed);
    }

    public static Image AddImage(RectTransform parent, string name, Color color,
                                 Vector2 position, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Image image = go.AddComponent<Image>();
        image.color = color;
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return image;
    }

    public static TextMeshProUGUI AddText(RectTransform parent, string name, string text,
                                          float size, FontStyles style, Color color,
                                          Vector2 position, Vector2 box)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = box;
        return label;
    }

    public static Button AddButton(RectTransform parent, string name, string label,
                                   Vector2 position, Color color, UnityEngine.Events.UnityAction action)
    {
        Image background = AddImage(parent, name, color, position, new Vector2(320f, 96f));
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        button.colors = colors;

        AddText(background.rectTransform, "Label", label, 34, FontStyles.Bold,
                Color.white, Vector2.zero, new Vector2(300f, 80f));
        button.onClick.AddListener(action);
        return button;
    }

    /// <summary>
    /// Fecha o menu do pulso se ele tiver sido aberto. Enquanto um destes
    /// paineis esta na frente, o botao Menu nao tem o que mostrar, e o menu
    /// aberto cobriria a tela.
    /// </summary>
    public static void KeepWristMenuClosed(ref WristMenuManager wrist)
    {
        if (!WristMenuManager.IsMenuOpen) return;
        if (wrist == null) wrist = Object.FindFirstObjectByType<WristMenuManager>(FindObjectsInactive.Include);
        if (wrist != null) wrist.CloseMenu();
    }
}
