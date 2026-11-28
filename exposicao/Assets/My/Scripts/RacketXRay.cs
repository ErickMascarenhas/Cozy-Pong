using UnityEngine;

/// <summary>
/// Deixa a raquete visivel atraves da mesa.
///
/// Uma copia da malha da raquete, filha dela, e desenhada com o shader
/// CozyPong/Racket XRay, que so aparece onde a raquete esta escondida por
/// outro objeto. Quando ela passa por baixo do tampo, o jogador ve a silhueta
/// e percebe que a raquete ficou presa, em vez de achar que ela sumiu.
///
/// A silhueta usa a cor da lamina, e e instalada em todas as raquetes da cena
/// ao carregar.
/// </summary>
public class RacketXRay : MonoBehaviour
{
    private const string MaterialResource = "CozyPong/RacketXRay";
    private const float Alpha = 0.35f;

    private RacketColorManager _colors;
    private Material _material;
    private Color _lastColor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        Material template = Resources.Load<Material>(MaterialResource);
        if (template == null)
        {
            Debug.LogWarning("[Raquete] Material de silhueta ausente em Resources/" + MaterialResource + ".");
            return;
        }

        RacketColorManager[] rackets = Resources.FindObjectsOfTypeAll<RacketColorManager>();
        for (int i = 0; i < rackets.Length; i++)
        {
            RacketColorManager racket = rackets[i];
            if (racket == null || !racket.gameObject.scene.IsValid() || racket.racketRenderer == null) continue;
            if (racket.GetComponentInChildren<RacketXRay>(true) != null) continue;

            MeshFilter source = racket.racketRenderer.GetComponent<MeshFilter>();
            if (source == null || source.sharedMesh == null) continue;

            GameObject copy = new GameObject("XRay Silhouette");
            copy.transform.SetParent(source.transform, false);
            copy.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            MeshRenderer renderer = copy.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            RacketXRay xray = copy.AddComponent<RacketXRay>();
            xray._colors = racket;
            xray._material = new Material(template);
            renderer.sharedMaterial = xray._material;
            xray.UpdateColor(true);
        }
    }

    private void LateUpdate()
    {
        UpdateColor(false);
    }

    private void UpdateColor(bool force)
    {
        if (_colors == null || _material == null) return;
        Color blade = _colors.bladeColor;
        if (!force && blade == _lastColor) return;
        _lastColor = blade;
        blade.a = Alpha;
        _material.SetColor("_Color", blade);
    }

    private void OnDestroy()
    {
        if (_material != null) Destroy(_material);
    }
}
