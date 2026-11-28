using UnityEngine;

/// <summary>
/// Liga os visualizadores de audio, o espectro e as luzes reativas, a faixa
/// que esta tocando.
///
/// Antes so o ServeManager fazia isso, no OnEnable. Na condicao sem jogo ele
/// fica desligado e o OnEnable nunca roda, entao o espectro ficava sem fonte,
/// ou preso a faixa ja parada de uma condicao anterior, e nao reagia a musica.
/// Agora a playlist tambem chama este metodo a cada faixa, com ou sem jogo.
/// </summary>
public static class AudioVisualizers
{
    public static void Bind(AudioSource source)
    {
        if (source == null) return;

        AudioWaveRing[] rings = Object.FindObjectsByType<AudioWaveRing>(FindObjectsSortMode.None);
        for (int i = 0; i < rings.Length; i++) rings[i].musicSource = source;

        AudioReactLight[] lights = Object.FindObjectsByType<AudioReactLight>(FindObjectsSortMode.None);
        for (int i = 0; i < lights.Length; i++) lights[i].musicSource = source;
    }
}
