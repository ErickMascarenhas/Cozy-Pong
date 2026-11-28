using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;

/// <summary>
/// Ponto na ponta do raio de apontar, onde ele toca a interface.
///
/// O raio para no primeiro painel que atinge. Com os paineis translucidos, a
/// ponta dele ainda se via contra o cenario; com os paineis opacos, ela some
/// contra o fundo e nao da para saber para onde se aponta. Este ponto marca o
/// contato: branco, com contorno escuro para aparecer sobre qualquer cor, sempre
/// virado para quem olha, um pouco a frente do painel e com o mesmo tamanho
/// aparente a qualquer distancia.
///
/// O XRInteractorLineVisual posiciona o reticulo e o liga so quando o raio toca
/// algo valido. Aqui ele e criado para cada raio da cena, ao carregar.
/// </summary>
public class RayReticle : MonoBehaviour
{
    // Diametro aparente: 1,4 cm a 1 m de distancia.
    private const float AngularSize = 0.014f;
    // Distancia a frente do ponto de contato, em direcao a quem olha.
    private const float LiftMeters = 0.004f;
    private const float CanvasUnits = 100f;

    private static Sprite _sprite;

    private Transform _visual;
    private Camera _camera;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        XRInteractorLineVisual[] lines = Resources.FindObjectsOfTypeAll<XRInteractorLineVisual>();
        for (int i = 0; i < lines.Length; i++)
        {
            XRInteractorLineVisual line = lines[i];
            if (line == null || !line.gameObject.scene.IsValid() || line.reticle != null) continue;

            GameObject reticle = new GameObject("Ray Reticle (" + line.name + ")");
            reticle.AddComponent<RayReticle>();
            reticle.SetActive(false);
            line.reticle = reticle;
        }
    }

    private void Awake()
    {
        GameObject visual = new GameObject("Dot", typeof(RectTransform));
        visual.transform.SetParent(transform, false);
        _visual = visual.transform;

        Canvas canvas = visual.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        // Desenhado depois de todos os paineis.
        canvas.sortingOrder = 32000;
        RectTransform rect = (RectTransform)_visual;
        rect.sizeDelta = new Vector2(CanvasUnits, CanvasUnits);

        GameObject dot = new GameObject("Image", typeof(RectTransform));
        dot.transform.SetParent(_visual, false);
        RectTransform dotRect = (RectTransform)dot.transform;
        dotRect.anchorMin = Vector2.zero;
        dotRect.anchorMax = Vector2.one;
        dotRect.offsetMin = Vector2.zero;
        dotRect.offsetMax = Vector2.zero;
        Image image = dot.AddComponent<Image>();
        image.sprite = DotSprite();
        image.raycastTarget = false;
    }

    private void LateUpdate()
    {
        if (_camera == null) _camera = Camera.main;
        if (_camera == null || _visual == null) return;

        Vector3 eye = _camera.transform.position;
        Vector3 toEye = eye - transform.position;
        float distance = toEye.magnitude;
        if (distance < 0.001f) return;

        Vector3 direction = toEye / distance;
        _visual.position = transform.position + direction * LiftMeters;
        _visual.rotation = Quaternion.LookRotation(-direction, _camera.transform.up);
        _visual.localScale = Vector3.one * (distance * AngularSize / CanvasUnits);
    }

    /// <summary>Disco branco com contorno escuro, gerado uma vez.</summary>
    private static Sprite DotSprite()
    {
        if (_sprite != null) return _sprite;

        const int size = 64;
        const float outer = 30f;
        const float ring = 6f;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[size * size];
        Vector2 center = new Vector2((size - 1) / 2f, (size - 1) / 2f);
        Color dark = new Color(0.09f, 0.03f, 0.18f, 1f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), center);
                float alpha = Mathf.Clamp01(outer - d + 0.5f);
                float white = Mathf.Clamp01(outer - ring - d + 0.5f);
                Color c = Color.Lerp(dark, Color.white, white);
                c.a = alpha;
                pixels[y * size + x] = c;
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        _sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        return _sprite;
    }
}
