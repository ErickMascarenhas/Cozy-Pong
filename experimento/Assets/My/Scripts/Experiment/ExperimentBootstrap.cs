using UnityEngine;

/// <summary>
/// Monta, antes de a cena carregar, as duas pecas que nao existem na cena: a
/// tela de identificacao do participante e o navegador de condicoes do lobby.
///
/// Nao ha modo especial de execucao. O jogo abre sempre da mesma forma: pede o
/// codigo do participante, libera o lobby, e a condicao escolhida ali e
/// conduzida e registrada. Quem cronometra a exposicao e a pessoa que acompanha
/// o participante.
/// </summary>
public static class ExperimentBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        ExperimentMode.End();
        ExperimentRandom.Clear();

        // A cor da raquete volta ao padrao a cada abertura do jogo. Ela e
        // salva em PlayerPrefs e sobreviveria de um participante para o
        // seguinte, que veria a raquete com a cor escolhida por outra pessoa.
        PlayerPrefs.DeleteKey("RacketBlade");
        PlayerPrefs.DeleteKey("RacketHandle");
        PlayerPrefs.Save();

#if COZYPONG_EXPOSICAO
        // Versao de exposicao: sem codigo de participante, sem lobby e sem
        // registro. Ver ExhibitionFlow e EXPOSICAO.md.
        PlaylistNavigator.ExhibitionMode = true;
        GameObject playlistHost = new GameObject("[Playlist]");
        Object.DontDestroyOnLoad(playlistHost);
        playlistHost.AddComponent<SessionLogger>();
        playlistHost.AddComponent<FrameRateMonitor>();
        playlistHost.AddComponent<PlaylistNavigator>();
        playlistHost.AddComponent<ExhibitionFlow>();
#else
        // O codigo e pedido toda vez que o jogo abre: quem esta com o
        // dispositivo pode ter mudado desde a ultima vez que ele foi ligado.
        GameObject gateHost = new GameObject("[ParticipantCode]");
        Object.DontDestroyOnLoad(gateHost);
        gateHost.AddComponent<ParticipantCodeGate>();

        GameObject playlistHost = new GameObject("[Playlist]");
        Object.DontDestroyOnLoad(playlistHost);
        playlistHost.AddComponent<SessionLogger>();
        playlistHost.AddComponent<FrameRateMonitor>();
        playlistHost.AddComponent<PlaylistNavigator>();
#endif
    }
}
