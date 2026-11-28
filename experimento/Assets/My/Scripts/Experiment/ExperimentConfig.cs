using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Uma faixa dentro da playlist de uma condicao.
/// </summary>
[System.Serializable]
public class ExperimentTrack
{
    /// <summary>Nome do GameObject da musica em "## INGAME/### GAME LOGIC/Songs".</summary>
    public string songObjectName;

    /// <summary>
    /// Uma bola e servida a cada beatSkipFactor notas do arquivo de beatmap.
    ///
    /// Os dez mapas usados no experimento foram regerados com uma nota por
    /// batida, entao aqui a densidade e simplesmente BPM / beatSkipFactor
    /// bolas por minuto. As demais faixas do projeto mantem subdivisoes
    /// variadas e nao entram em nenhuma playlist experimental.
    /// </summary>
    public int beatSkipFactor;

    /// <summary>Andamento da faixa, em BPM. Documentacao e telemetria.</summary>
    public int bpm;

    /// <summary>Duracao aproximada da faixa, em segundos. Usada so para planejamento.</summary>
    public float approximateSeconds;

    /// <summary>
    /// Faixa de reserva: so entra se alguma anterior for encurtada ou removida.
    /// Em execucao normal o cronometro fecha antes de chegar nela.
    /// </summary>
    public bool isReserve;

    public ExperimentTrack(string songObjectName, int beatSkipFactor, int bpm,
                           float approximateSeconds, bool isReserve = false)
    {
        this.songObjectName = songObjectName;
        this.beatSkipFactor = beatSkipFactor;
        this.bpm = bpm;
        this.approximateSeconds = approximateSeconds;
        this.isReserve = isReserve;
    }

    /// <summary>Intervalo nominal entre bolas, em segundos.</summary>
    public float NominalInterOnsetSeconds
    {
        get { return bpm > 0 ? (60f / bpm) * beatSkipFactor : 0f; }
    }

    /// <summary>Densidade nominal, em bolas por minuto.</summary>
    public float NominalBallsPerMinute
    {
        get
        {
            float ioi = NominalInterOnsetSeconds;
            return ioi > 0f ? 60f / ioi : 0f;
        }
    }
}

/// <summary>
/// Parametrizacao completa de uma condicao experimental.
///
/// Estes valores sao deliberadamente definidos em codigo, e nao em assets do
/// Unity: ficam versionados, sao diffaveis entre commits, nao dependem de
/// desserializacao correta de YAML e podem ser citados diretamente no
/// Capitulo 3 do TCC.
/// </summary>
[System.Serializable]
public class ExperimentConfig
{
    // ---------- identificacao ----------
    public ExperimentCondition condition;

    /// <summary>
    /// Nome mostrado ao participante. E deliberadamente neutro, "Condicao 1" a
    /// "Condicao 4": quem esta prestes a jogar nao pode ler no botao se aquela
    /// e a intervencao ou um controle, nem se ela e calma ou agitada. Um nome
    /// descritivo criaria expectativa antes da exposicao, e expectativa e
    /// exatamente o que o desenho tenta manter constante entre as condicoes.
    ///
    /// A identidade cientifica de cada condicao esta nos comentarios de
    /// <see cref="ExperimentConfigs.Get"/>, no EXPERIMENTO.md e no Capitulo 3.
    /// Nos registros ela aparece pelo codigo curto (C1 a C4), que nao e lido
    /// por ninguem dentro do jogo.
    /// </summary>
    public string label;

    /// <summary>
    /// Linha de apoio mostrada abaixo do nome, no lobby. Pela mesma razao do
    /// campo acima, diz apenas quantas faixas e quanto tempo, sem andamento,
    /// sem genero e sem dizer se ha jogo.
    /// </summary>
    public string description;

    // ---------- exposicao ----------
    /// <summary>
    /// Duracao alvo da exposicao, em segundos. Identica nas quatro condicoes.
    ///
    /// A condicao termina quando a playlist acaba, e as playlists foram
    /// montadas para cair perto deste valor sem repetir faixa alguma: 600,4 s
    /// em C1 e C3, 583,4 s em C2.
    /// </summary>
    public float exposureSeconds = 600f;

    /// <summary>Duracao do esmaecimento de audio imediatamente antes do corte.</summary>
    public float endFadeSeconds = 2f;

    /// <summary>
    /// Silencio entre o fim de uma faixa e o inicio da seguinte, em segundos.
    ///
    /// E o intervalo que a condicao sem jogo ja tinha: o escurecimento de
    /// transicao da cena dura 0,5 s, e a faixa seguinte comecava a tocar assim
    /// que ele terminava. As tres condicoes com trilha passam a usar este mesmo
    /// valor, sem escurecer o cenario, para que a pausa entre faixas nao seja
    /// mais uma diferenca entre elas.
    /// </summary>
    public float trackGapSeconds = 0.5f;

    // ---------- o que a condicao usa ----------
    /// <summary>Serve bolas e pontua. Falso em C3 e C4.</summary>
    public bool usesGameplay;

    /// <summary>Reproduz a playlist. Falso em C4.</summary>
    public bool usesSoundtrack;

    /// <summary>
    /// Desenho do visualizador de espectro nesta condicao.
    ///
    /// Antes era escolhido pelo jogador no lobby. Passou a ser fixo pelo mesmo
    /// motivo da semente e do volume: o que aparece na frente do participante
    /// precisa ser igual para todos dentro da mesma condicao, senao a variacao
    /// visual entra na medida sem estar prevista.
    /// </summary>
    public VisualStyle visualStyle = VisualStyle.NeonWave;

    /// <summary>Participante usa o HMD. Falso em C3 e C4.</summary>
    public bool usesHeadset;

    /// <summary>Escurece a tela do operador para nao servir de estimulo visual.</summary>
    public bool blankDisplay;

    /// <summary>
    /// Esconde tudo no cenario menos as maos do participante e o visualizador
    /// do espectro sonoro. Usado na condicao sem jogo: mesa, chao, raquete e
    /// canhao nao teriam funcao ali e so acrescentariam estimulo visual nao
    /// previsto. O fundo continua sendo o ceu; ver <see cref="spaceSky"/>.
    /// </summary>
    public bool blackout;

    /// <summary>
    /// Impoe o ceu estrelado da cena, o mesmo do lobby e de C1. Usado em C3,
    /// que nao tem ServeManager ativo para trazer o ceu da faixa.
    /// </summary>
    public bool spaceSky;

    /// <summary>
    /// Centra o visualizador do espectro na cabeca do participante, no plano
    /// horizontal, para que a onda fique a mesma distancia dele em todas as
    /// direcoes. Em C3, sem mesa, nao ha outro ponto de referencia.
    /// </summary>
    public bool centerSpectrumOnPlayer;

    /// <summary>
    /// Caminho, dentro de Resources, do material de skybox desta condicao.
    /// Vazio mantem a skybox definida na cena.
    ///
    /// E o que sustenta parte do contraste visual entre as duas configuracoes
    /// do jogo, depois que a pontuacao e o regime de erro deixaram de
    /// diferencia-las.
    /// </summary>
    public string skyboxResource = "";

    /// <summary>
    /// Indice do ceu, na lista de cada musica, que esta condicao impoe. Valor
    /// negativo mantem o ceu que a musica traz.
    ///
    /// Existe para que o cenario nao dependa da faixa sorteada: em C1 todas as
    /// faixas passam a usar o mesmo ceu estrelado, o indice 0.
    /// </summary>
    public int songSkyboxIndex = -1;


    /// <summary>
    /// Se a soma das duracoes ja tocadas nao alcancar exposureSeconds, repete a
    /// ULTIMA faixa em vez de encerrar ou voltar ao inicio da lista.
    ///
    /// Nenhuma condicao usa isto: as playlists foram montadas para cair perto
    /// dos 600 s sem repetir faixa alguma, a pedido do usuario. O mecanismo
    /// segue aqui porque continua correto, e serve se as playlists mudarem.
    ///
    /// A soma usa as duracoes declaradas na playlist, e nao o relogio, para que
    /// a decisao seja identica para todos os participantes: uma pausa no menu
    /// de mao nao pode fazer uma pessoa ouvir uma faixa a mais que outra.
    ///
    /// Repetir a ultima, e nao a primeira, mantem o fecho no ponto final do
    /// arco de andamento da playlist, em vez de voltar ao inicio dele.
    /// </summary>
    public bool repeatLastTrackWhenShort;

    // ---------- fisica e julgamento ----------
    /// <summary>
    /// Tempo apos o instante previsto de rebatida ate a bola expirar e contar
    /// Miss. A vida da bola passa a ser o tempo de voo mais esta folga, e nao um
    /// prazo fixo: assim a janela de acerto tardio cabe sempre dentro dela.
    /// </summary>
    public float missGraceSeconds = 0.6f;

    /// <summary>Altura extra do arco da bola. Menor = trajetoria mais reta e mais rapida.</summary>
    public float arcHeight = 0.25f;

    public float velocityHomeRunThreshold = 3.5f;
    public float velocityOkThreshold = 1.5f;

    /// <summary>Limiar de erro de sincronizacao para Perfect, em segundos.</summary>
    public float timingPerfectThreshold = 0.2f;

    /// <summary>Limiar de erro de sincronizacao para Ok, em segundos.</summary>
    public float timingOkThreshold = 0.4f;

    // ---------- audio ----------
    /// <summary>Volume mestre aplicado ao AudioMixer, em dB. Travado durante a sessao.</summary>
    public float masterVolumeDb;

    public float musicVolumeDb;
    public float sfxVolumeDb = -3f;

    // ---------- visual ----------
    /// <summary>Cicla o matiz da luz reativa. Sempre falso no experimento.</summary>
    public bool lightHueCycle;

    public Color lightColor = new Color(1f, 0.85f, 0.65f);
    public float lightMinIntensity = 0.5f;
    public float lightMaxIntensity = 1.6f;

    // ---------- playlist ----------
    public List<ExperimentTrack> playlist = new List<ExperimentTrack>();

    /// <summary>Soma das duracoes aproximadas da playlist, em segundos.</summary>
    public float TotalPlaylistSeconds
    {
        get
        {
            float t = 0f;
            for (int i = 0; i < playlist.Count; i++) t += playlist[i].approximateSeconds;
            return t;
        }
    }
}

/// <summary>
/// As configuracoes das condicoes experimentais.
///
/// PLAYLISTS
/// Cinco faixas por condicao. Os dez mapas correspondentes foram regerados
/// sobre a grade metrica estimada do proprio audio, com uma nota por batida,
/// de modo que a densidade e BPM / 4 bolas por minuto: 18,8 a 23,0 em C1 e
/// 27,5 a 33,3 em C2. As faixas foram escolhidas por duracao e por apoio
/// ritmico medido, isto e, pela fracao de batidas em que o audio de fato
/// apresenta um ataque detectavel.
///
/// A ordem das faixas segue o principio iso da musicoterapia: a intervencao
/// parte de um andamento proximo ao estado provavel do participante logo apos
/// o estressor e o conduz gradualmente. Em C1 o andamento decresce de 92 para
/// 75 BPM; em C2 cresce de 110 para 133 BPM.
/// </summary>
public static class ExperimentConfigs
{
    /// <summary>Duracao padrao da exposicao. Ver Secao 3.9 do TCC.</summary>
    public const float DefaultExposureSeconds = 1200f;

    /// <summary>Semente padrao. Fixada para que a sequencia espacial seja identica entre participantes.</summary>
    public const int DefaultSeed = 20260901;

    private static List<ExperimentTrack> CalmPlaylist()
    {
        // Tres faixas, andamento decrescente de 92 para 85 BPM, somando 600,4 s
        // de audio: a exposicao inteira, sem repetir nada.
        //
        // O fator de subdivisao e 8, e nao 4: uma bola a cada oito batidas, o
        // que deixa a condicao relaxante mais lenta sem sair do compasso. A
        // densidade fica em 10,6 a 11,5 bolas por minuto. O arquivo de mapa nao
        // muda: a grade completa de batidas continua sendo lida, porque e
        // contra ela que o erro de sincronia e_i e medido, e o fator so decide
        // quais batidas viram bola.
        //
        // "Daily Vlog" entrou no lugar de "Your Little Wings" por ser curta o
        // bastante para a soma cair nos 600 s. O mapa dela foi gerado pelo
        // mesmo procedimento das outras: 96,5% das batidas com ataque
        // detectavel e regiao com pulso cobrindo 94% da faixa.
        return new List<ExperimentTrack>
        {
            new ExperimentTrack("Colorful Flowers",  8, 92, 243.9f),
            new ExperimentTrack("Slowly",            8, 89, 249.9f),
            new ExperimentTrack("Daily Vlog",        8, 85, 106.6f)
        };
    }

    private static List<ExperimentTrack> LivelyPlaylist()
    {
        // Tres faixas, as mais rapidas da selecao, andamento crescente de 120
        // para 133 BPM e densidade de 30,0 a 33,3 bolas por minuto, cerca de
        // tres vezes a de C1. Somam 583,4 s, 17 s a menos que os 600,4 s de C1,
        // e nenhuma faixa se repete.
        return new List<ExperimentTrack>
        {
            new ExperimentTrack("Helen 2",    4, 120, 224.0f),
            new ExperimentTrack("Herbal Tea", 4, 130, 184.8f),
            new ExperimentTrack("DAYDREAM",   4, 133, 174.6f)
        };
    }

    /// <summary>
    /// Rodizio da versao de exposicao: cada partida toca a faixa seguinte.
    /// Andamento entre C1 e C2, uma bola a cada oito batidas como em C1.
    /// </summary>
    public static readonly ExperimentTrack[] ExhibitionTracks =
    {
        new ExperimentTrack("AETHER",        8, 95, 0f),
        new ExperimentTrack("DAWN IN TOKYO", 8, 97, 0f),
        new ExperimentTrack("Warm Horizon",  8, 110, 0f)
    };

    /// <summary>Faixa da proxima partida de exposicao, indice em ExhibitionTracks.</summary>
    public static int ExhibitionTrackIndex;

    public static ExperimentConfig Get(ExperimentCondition condition)
    {
        switch (condition)
        {
            case ExperimentCondition.C1_CozyPongCalm:
                return new ExperimentConfig
                {
                    condition = condition,
                    // Intervencao avaliada: jogo com trilha lo-fi calma e
                    // densidade baixa. O participante ve so "Condicao 1".
                    label = "Condição 1",
                    description = "3 faixas - cerca de 10 minutos",
                    usesGameplay = true,
                    usesSoundtrack = true,
                    visualStyle = VisualStyle.NeonWave,
                    songSkyboxIndex = 0,
                    usesHeadset = true,
                    blankDisplay = false,
                    missGraceSeconds = 0.60f,
                    arcHeight = 0.25f,
                    velocityHomeRunThreshold = 3.5f,
                    velocityOkThreshold = 1.5f,
                    timingPerfectThreshold = 0.25f,
                    timingOkThreshold = 0.50f,
                    lightHueCycle = false,
                    lightColor = new Color(1f, 0.84f, 0.66f),
                    lightMinIntensity = 0.6f,
                    lightMaxIntensity = 1.4f,
                    playlist = CalmPlaylist()
                };

            case ExperimentCondition.C2_CozyPongLively:
                return new ExperimentConfig
                {
                    condition = condition,
                    // Controle de projeto: mesmo jogo, trilha rapida, densidade
                    // alta, bola mais reta e ceu proprio.
                    label = "Condição 2",
                    description = "3 faixas - cerca de 10 minutos",
                    usesGameplay = true,
                    usesSoundtrack = true,
                    visualStyle = VisualStyle.SharpBars,
                    usesHeadset = true,
                    blankDisplay = false,
                    skyboxResource = "CozyPong/Skybox_C2_Lively",
                    missGraceSeconds = 0.40f,
                    arcHeight = 0.15f,
                    velocityHomeRunThreshold = 3.5f,
                    velocityOkThreshold = 1.5f,
                    timingPerfectThreshold = 0.15f,
                    timingOkThreshold = 0.30f,
                    lightHueCycle = false,
                    lightColor = new Color(0.72f, 0.82f, 1f),
                    lightMinIntensity = 0.7f,
                    lightMaxIntensity = 2.2f,
                    playlist = LivelyPlaylist()
                };

            case ExperimentCondition.C3_SoundtrackOnly:
                return new ExperimentConfig
                {
                    condition = condition,
                    // Controle passivo: playlist identica a de C1, mesma ordem
                    // e mesmo volume, sem jogo. Continua no headset, com o
                    // cenario apagado e so as maos e o espectro em cena.
                    label = "Condição 3",
                    description = "3 faixas - cerca de 10 minutos",
                    usesGameplay = false,
                    usesSoundtrack = true,
                    visualStyle = VisualStyle.NeonWave,
                    usesHeadset = true,
                    blankDisplay = true,
                    blackout = true,
                    spaceSky = true,
                    centerSpectrumOnPlayer = true,
                    lightHueCycle = false,
                    playlist = CalmPlaylist()
                };

            case ExperimentCondition.C4_ExternalMeditation:
                return new ExperimentConfig
                {
                    condition = condition,
                    // Controle ativo, conduzido por aplicativo de terceiros. O
                    // botao aparece no lobby apenas para completar a lista; ele
                    // fica desabilitado porque nao ha playlist a tocar aqui.
                    label = "Condição 4",
                    description = "Conduzida fora da aplicação",
                    usesGameplay = false,
                    usesSoundtrack = false,
                    usesHeadset = false,
                    blankDisplay = true,
                    lightHueCycle = false,
                    playlist = new List<ExperimentTrack>()
                };

            case ExperimentCondition.FAM_Familiarization:
                return new ExperimentConfig
                {
                    condition = condition,
                    label = "FAM - Familiarizacao com RV",
                    description = "Sessao de orientacao. Tarefa neutra e curta, sem servir bolas " +
                                  "e sem reproduzir a jogabilidade do Cozy Pong.",
                    exposureSeconds = 240f,
                    usesGameplay = false,
                    usesSoundtrack = false,
                    usesHeadset = true,
                    blankDisplay = false,
                    // A familiarizacao acontece no ambiente do lobby, que tem
                    // musica de fundo propria. Ela fica muda para que o
                    // participante nao seja exposto a trilha antes da primeira
                    // condicao.
                    musicVolumeDb = -80f,
                    lightHueCycle = false,
                    playlist = new List<ExperimentTrack>()
                };

            case ExperimentCondition.EXPO_Exhibition:
                return new ExperimentConfig
                {
                    condition = condition,
                    label = "Exposição",
                    description = "",
                    usesGameplay = true,
                    usesSoundtrack = true,
                    visualStyle = VisualStyle.NeonWave,
                    songSkyboxIndex = 0,
                    usesHeadset = true,
                    missGraceSeconds = 0.60f,
                    arcHeight = 0.25f,
                    velocityHomeRunThreshold = 3.5f,
                    velocityOkThreshold = 1.5f,
                    timingPerfectThreshold = 0.25f,
                    timingOkThreshold = 0.50f,
                    lightHueCycle = false,
                    lightColor = new Color(1f, 0.84f, 0.66f),
                    lightMinIntensity = 0.6f,
                    lightMaxIntensity = 1.4f,
                    playlist = new List<ExperimentTrack>
                    {
                        ExhibitionTracks[((ExhibitionTrackIndex % ExhibitionTracks.Length) +
                                          ExhibitionTracks.Length) % ExhibitionTracks.Length]
                    }
                };

            default:
                return new ExperimentConfig
                {
                    condition = ExperimentCondition.None,
                    label = "Fora do experimento",
                    playlist = new List<ExperimentTrack>()
                };
        }
    }
}
