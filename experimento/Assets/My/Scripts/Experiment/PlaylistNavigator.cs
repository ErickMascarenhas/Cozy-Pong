using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Transforma o lobby em uma lista de condicoes e conduz a playlist da condicao
/// escolhida do inicio ao fim.
///
/// Fluxo: o participante escolhe uma condicao e vai direto para a primeira
/// faixa. Quando uma faixa termina, a seguinte comeca depois de um intervalo
/// curto e fixo, sem tela de conclusao e sem escurecer o cenario. Depois da
/// ultima faixa aparece a tela de encerramento, que avisa que o experimento
/// terminou. Qualquer escolha feita no lobby recomeca da primeira faixa.
///
/// Nada disso exige alteracao na cena. Objetos de estado, carregadores de
/// transicao e botoes ja existentes sao localizados em tempo de execucao.
///
/// Enquanto a condicao corre, o componente tambem grava. Marcadores e eventos
/// de bola vao para o disco no instante em que acontecem; ao fim de cada faixa
/// o desempenho dela e os metadados da condicao sao regravados, de modo que uma
/// interrupcao perde no maximo a faixa em andamento. O tempo de exposicao nao e
/// imposto pelo jogo: o registro guarda os instantes para que a analise recorte
/// a janela depois.
/// </summary>
public class PlaylistNavigator : MonoBehaviour
{
    public static PlaylistNavigator Instance { get; private set; }

    private static readonly ExperimentCondition[] MenuConditions =
    {
        ExperimentCondition.C1_CozyPongCalm,
        ExperimentCondition.C2_CozyPongLively,
        ExperimentCondition.C3_SoundtrackOnly,
        ExperimentCondition.C4_ExternalMeditation
    };

    /// <summary>
    /// Nome do painel do lobby que lista as condicoes. Quatro botoes, um por
    /// condicao, na ordem em que aparecem na hierarquia.
    /// </summary>
    public const string ConditionMenuName = "Condition Select Menu";

    /// <summary>Titulo da tela de encerramento.</summary>
    public const string CompletionTitle = "Experimento finalizado";

    /// <summary>
    /// Texto da tela de encerramento. Fala em headset e controles, e nao em
    /// equipamento, de proposito: a cinta cardiaca e os eletrodos continuam
    /// gravando depois da exposicao, e quem os retira e a pessoa que acompanha.
    /// </summary>
    public const string CompletionMessage =
        "Obrigado por participar.\n\n" +
        "Você já pode retirar o headset e os controles.\n\n" +
        "Agora, continue o formulário que você começou antes de entrar no experimento. " +
        "A pessoa que está acompanhando você vai orientar os próximos passos.";

    // Tempo que a musica precisa ficar parada no fim do clipe para contar como
    // encerrada. Separa o fim da faixa de um quadro qualquer de transicao.
    private const float EndConfirmSeconds = 0.1f;

    // Faixa que nao comeca a tocar nesse tempo e dada como perdida, para que a
    // condicao nao fique presa em silencio.
    private const float NoAudioTimeoutSeconds = 8f;

    // --- cena -------------------------------------------------------
    private GameObject _lobbyObject;
    private GameObject _inGameObject;
    private GameObject _deadObject;
    private GameObject _winObject;
    private readonly Dictionary<string, ServeManager> _songs = new Dictionary<string, ServeManager>();
    private SongLoader _transitionTemplate;
    private SongLoader _winLoader;
    private SongLoader _inGameToLobbyLoader;
    private Transform _menuContent;
    private GameObject _conditionMenu;
    private GameObject _songMenu;

    // --- tela de encerramento ---------------------------------------
    private Button _winReplayButton;
    private Button _winLobbyButton;
    private TextMeshProUGUI _winTitle;
    private RectTransform _resultBlock;
    private TextMeshProUGUI _winMessage;
    private bool _showingCompletion;
    private bool _winSaved;
    private string _winTitleText;
    private bool _winTitleAutoSize;
    private float _winTitleFontSize;
    private Vector2 _lobbyButtonPosition;

    // --- estado -----------------------------------------------------
    private ExperimentCondition _condition = ExperimentCondition.None;
    private int _index;
    private bool _running;
    private bool _busy;
    private bool _ready;
    private bool _lobbyWasActive;

    // Muda sempre que o fluxo muda de rumo. Corrotinas guardam o valor com que
    // comecaram e desistem se ele deixar de valer.
    private int _generation;

    // --- registro ---------------------------------------------------
    private SessionLogger _logger;
    private FrameRateMonitor _frames;
    private AudioMixer _mixer;
    private bool _recording;
    private double _conditionStart;
    private double _finalElapsed;
    private int _playlistLoops;
    private int _tracksCompleted;
    private int _trackRestarts;
    private float _plannedSecondsPlayed;
    private string _endReason = "";
    private string _currentTrack = "";

    /// <summary>Faixa tocando agora, ou vazio entre faixas.</summary>
    public string CurrentTrackName { get { return _currentTrack; } }

    /// <summary>Tempo desde o inicio da condicao, apenas informativo.</summary>
    public double ElapsedSeconds
    {
        get { return _running ? Time.realtimeSinceStartupAsDouble - _conditionStart : _finalElapsed; }
    }

    public bool IsRunning { get { return _running; } }

    /// <summary>Verdadeiro quando a cena ja foi resolvida e uma condicao pode comecar.</summary>
    public bool IsReady { get { return _ready && !_busy; } }

    /// <summary>
    /// Versao de exposicao: a tela de fim so agradece, sem botoes e sem o aviso
    /// do experimento.
    /// </summary>
    public static bool ExhibitionMode;

    /// <summary>Titulo da tela de fim na versao de exposicao.</summary>
    public const string ExhibitionCompletionTitle = "Obrigado por jogar!";
    public int TrackIndex { get { return _index; } }
    public ExperimentCondition Condition { get { return _condition; } }

    /// <summary>Verdadeiro enquanto a tela de conclusao exibe o aviso de encerramento.</summary>
    public bool IsShowingCompletion { get { return _showingCompletion; } }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        _logger = GetComponent<SessionLogger>();
        _frames = GetComponent<FrameRateMonitor>();
    }

    private void Start()
    {
        StartCoroutine(SetUp());
    }

    // ------------------------------------------------------------------
    // montagem
    // ------------------------------------------------------------------

    private IEnumerator SetUp()
    {
        yield return null;
        yield return null;

        if (!ResolveScene())
        {
            enabled = false;
            yield break;
        }

        BuildConditionMenu();
        _lobbyWasActive = _lobbyObject != null && _lobbyObject.activeInHierarchy;
        _ready = true;
    }

    private bool ResolveScene()
    {
        WristMenuManager wrist = FindFirstObjectByType<WristMenuManager>(FindObjectsInactive.Include);
        if (wrist == null || wrist.inGameObject == null || wrist.lobbyObject == null)
        {
            Debug.LogWarning("[Playlist] WristMenuManager sem os objetos de estado atribuidos; " +
                             "o menu de condicoes nao sera montado.");
            return false;
        }

        _lobbyObject = wrist.lobbyObject;
        _inGameObject = wrist.inGameObject;
        _deadObject = wrist.deadObject;

        ServeManager[] managers = _inGameObject.GetComponentsInChildren<ServeManager>(true);
        for (int i = 0; i < managers.Length; i++)
        {
            string key = managers[i].transform.parent != null
                ? managers[i].transform.parent.name
                : managers[i].name;
            if (!_songs.ContainsKey(key)) _songs.Add(key, managers[i]);
        }

        ResolveWinObject();
        ResolveLoaders();
        ResolveWinWidgets();

        SongSelectionMenuUI entry = FirstSceneObject<SongSelectionMenuUI>();
        if (entry != null)
        {
            _menuContent = entry.transform.parent;
            Canvas songCanvas = entry.GetComponentInParent<Canvas>();
            if (songCanvas != null) _songMenu = songCanvas.gameObject;
        }

        _conditionMenu = FindInLobby(ConditionMenuName);

        return _songs.Count > 0 && (_conditionMenu != null || _menuContent != null);
    }

    private GameObject FindInLobby(string name)
    {
        if (_lobbyObject == null) return null;
        Transform[] all = _lobbyObject.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
            if (all[i].name == name) return all[i].gameObject;
        return null;
    }

    /// <summary>
    /// A tela de conclusao e o unico objeto de estado que contem a tela de
    /// resultados, entao basta subir a partir dela ate o irmao do lobby.
    /// </summary>
    private void ResolveWinObject()
    {
        ScoreResultUI result = FirstSceneObject<ScoreResultUI>();
        if (result == null || _lobbyObject == null || _lobbyObject.transform.parent == null) return;

        Transform t = result.transform;
        while (t.parent != null && t.parent != _lobbyObject.transform.parent) t = t.parent;
        if (t.parent == _lobbyObject.transform.parent) _winObject = t.gameObject;

        // O bloco de numeros que a tela escondia e exatamente o espaco livre
        // para o aviso de encerramento. E o mesmo bloco que ScoreResultUI oculta.
        TextMeshProUGUI anchor = result.totalScoreText != null ? result.totalScoreText : result.perfectCountText;
        if (anchor != null && anchor.transform.parent != null && anchor.transform.parent.parent != null)
            _resultBlock = anchor.transform.parent.parent as RectTransform;
    }

    /// <summary>
    /// Localiza os carregadores de transicao ja existentes na cena. Reaproveitar
    /// as listas deles e mais seguro que repetir aqui quais objetos ligar e
    /// desligar: se a cena mudar, a transicao acompanha.
    /// </summary>
    private void ResolveLoaders()
    {
        SongLoader[] loaders = Resources.FindObjectsOfTypeAll<SongLoader>();
        for (int i = 0; i < loaders.Length; i++)
        {
            SongLoader l = loaders[i];
            if (!l.gameObject.scene.IsValid()) continue;

            if (_transitionTemplate == null && l.songObject != null)
                _transitionTemplate = l;

            if (_winLoader == null &&
                Contains(l.ItemsToDisable, _inGameObject) &&
                Contains(l.ItemsToEnable, _winObject))
                _winLoader = l;

            if (_inGameToLobbyLoader == null &&
                Contains(l.ItemsToDisable, _inGameObject) &&
                Contains(l.ItemsToEnable, _lobbyObject))
                _inGameToLobbyLoader = l;
        }
    }

    private void ResolveWinWidgets()
    {
        if (_winObject == null) return;

        Button[] buttons = _winObject.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            SongLoader target = FirstPersistentLoader(buttons[i]);
            if (target == null) continue;
            if (target.parentToDisableChildren != null) _winLobbyButton = buttons[i];
            else _winReplayButton = buttons[i];
        }

        // Titulo: o texto maior que nao pertence a um botao nem ao bloco de
        // resultados.
        TextMeshProUGUI[] texts = _winObject.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TextMeshProUGUI t = texts[i];
            if (t.GetComponentInParent<Button>(true) != null) continue;
            if (_resultBlock != null && t.transform.IsChildOf(_resultBlock)) continue;
            if (_winTitle == null || t.fontSize > _winTitle.fontSize) _winTitle = t;
        }
    }

    private static SongLoader FirstPersistentLoader(Button button)
    {
        int n = button.onClick.GetPersistentEventCount();
        for (int i = 0; i < n; i++)
        {
            SongLoader l = button.onClick.GetPersistentTarget(i) as SongLoader;
            if (l != null) return l;
        }
        return null;
    }

    private static bool Contains(GameObject[] list, GameObject item)
    {
        if (list == null || item == null) return false;
        for (int i = 0; i < list.Length; i++) if (list[i] == item) return true;
        return false;
    }

    private static T FirstSceneObject<T>() where T : Component
    {
        T[] all = Resources.FindObjectsOfTypeAll<T>();
        for (int i = 0; i < all.Length; i++)
            if (all[i].gameObject.scene.IsValid()) return all[i];
        return null;
    }

    // ------------------------------------------------------------------
    // menu de condicoes
    // ------------------------------------------------------------------

    private void BuildConditionMenu()
    {
        // A lista rolavel de musicas nao e mais usada: sao quatro condicoes, e
        // quatro itens nao justificam uma Scroll View.
        if (_conditionMenu != null)
        {
            if (_songMenu != null && _songMenu != _conditionMenu) _songMenu.SetActive(false);
            WireConditionButtons();
            return;
        }

        Debug.LogWarning("[Playlist] Painel '" + ConditionMenuName + "' nao encontrado no lobby. " +
                         "Usando a lista de musicas como alternativa. Salve a cena com o painel " +
                         "para que os quatro botoes sejam usados.");
        BuildFallbackMenuFromSongList();
    }

    /// <summary>
    /// Liga os botoes ja montados na cena as condicoes, na ordem da hierarquia.
    /// Cada botao recebe o rotulo da condicao no primeiro texto que tiver e a
    /// descricao no segundo, se houver.
    /// </summary>
    private void WireConditionButtons()
    {
        Button[] buttons = _conditionMenu.GetComponentsInChildren<Button>(true);
        if (buttons.Length == 0)
        {
            Debug.LogError("[Playlist] '" + ConditionMenuName + "' nao tem nenhum botao.");
            return;
        }
        if (buttons.Length != MenuConditions.Length)
        {
            Debug.LogWarning("[Playlist] '" + ConditionMenuName + "' tem " + buttons.Length +
                             " botoes e ha " + MenuConditions.Length + " condicoes. " +
                             "Serao ligados os " + Mathf.Min(buttons.Length, MenuConditions.Length) +
                             " primeiros, na ordem da hierarquia.");
        }

        int count = Mathf.Min(buttons.Length, MenuConditions.Length);
        for (int i = 0; i < count; i++)
        {
            ExperimentCondition condition = MenuConditions[i];
            ExperimentConfig config = ExperimentConfigs.Get(condition);
            Button button = buttons[i];

            DisablePersistentCalls(button);
            button.onClick.RemoveAllListeners();

            // Condicao sem playlist e conduzida fora do aplicativo. O botao dela
            // nao tem o que fazer no lobby, entao sai de cena em vez de ficar
            // ali apagado; o painel fica com as condicoes que o jogo conduz.
            bool playable = config.playlist != null && config.playlist.Count > 0;
            button.gameObject.SetActive(playable);
            if (!playable)
            {
                Debug.Log("[Playlist] Botao '" + button.name + "' -> " + config.label +
                          " (conduzida fora do aplicativo, oculto)");
                continue;
            }

            ExperimentCondition captured = condition;
            button.onClick.AddListener(delegate { StartCondition(captured); });
            button.interactable = true;

            if (button.transform.Find("Title") != null)
            {
                SetChildText(button.gameObject, "Title", config.label);
                SetChildText(button.gameObject, "Author", config.description);
                SetChildText(button.gameObject, "Score", "");
                SetChildText(button.gameObject, "Grade", "");
            }
            else
            {
                TextMeshProUGUI[] labels = button.GetComponentsInChildren<TextMeshProUGUI>(true);
                if (labels.Length > 0) labels[0].text = config.label;
                if (labels.Length > 1) labels[1].text = config.description;
            }

            SongSelectionMenuUI stats = button.GetComponent<SongSelectionMenuUI>();
            if (stats != null) Destroy(stats);

            Debug.Log("[Playlist] Botao '" + button.name + "' -> " + config.label);
        }
    }

    private void BuildFallbackMenuFromSongList()
    {
        if (_menuContent == null || _menuContent.childCount == 0) return;

        GameObject template = _menuContent.GetChild(0).gameObject;
        List<GameObject> originals = new List<GameObject>();
        for (int i = 0; i < _menuContent.childCount; i++)
            originals.Add(_menuContent.GetChild(i).gameObject);

        for (int i = 0; i < MenuConditions.Length; i++)
            CreateEntry(template, MenuConditions[i], i);

        for (int i = 0; i < originals.Count; i++) originals[i].SetActive(false);

        RenamePanelTitle();
    }

    private void CreateEntry(GameObject template, ExperimentCondition condition, int order)
    {
        ExperimentConfig config = ExperimentConfigs.Get(condition);
        GameObject entry = Instantiate(template, _menuContent);
        entry.name = "Condition " + ExperimentMode.ShortCode(condition);
        entry.transform.SetSiblingIndex(order);
        entry.SetActive(config.playlist != null && config.playlist.Count > 0);

        SongSelectionMenuUI stats = entry.GetComponent<SongSelectionMenuUI>();
        if (stats != null) Destroy(stats);

        Button button = entry.GetComponent<Button>();
        if (button != null)
        {
            DisablePersistentCalls(button);
            button.onClick.RemoveAllListeners();
            bool playable = config.playlist != null && config.playlist.Count > 0;
            if (playable)
            {
                ExperimentCondition captured = condition;
                button.onClick.AddListener(delegate { StartCondition(captured); });
            }
            button.interactable = playable;
        }

        SetChildText(entry, "Title", config.label);
        SetChildText(entry, "Author", config.description);
        SetChildText(entry, "Score", "");
        SetChildText(entry, "Grade", "");
    }

    private static void DisablePersistentCalls(Button button)
    {
        int n = button.onClick.GetPersistentEventCount();
        for (int i = 0; i < n; i++)
            button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);
    }

    private static void SetChildText(GameObject root, string childName, string value)
    {
        Transform t = root.transform.Find(childName);
        if (t == null) return;
        TextMeshProUGUI label = t.GetComponent<TextMeshProUGUI>();
        if (label != null) label.text = value;
    }

    private void RenamePanelTitle()
    {
        Canvas canvas = _menuContent.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        TextMeshProUGUI[] labels = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].transform.IsChildOf(_menuContent)) continue;
            string text = labels[i].text != null ? labels[i].text.Trim() : "";
            if (text.Equals("Songs", System.StringComparison.OrdinalIgnoreCase))
            {
                labels[i].text = "Condições";
                return;
            }
        }
    }

    // ------------------------------------------------------------------
    // playlist
    // ------------------------------------------------------------------

    public void StartCondition(ExperimentCondition condition)
    {
        if (_busy || !_ready || _running) return;

        ExperimentMode.Begin(condition);
        if (ExperimentMode.Config == null) return;

        _generation++;
        _condition = condition;
        _index = 0;
        _playlistLoops = 0;
        _tracksCompleted = 0;
        _trackRestarts = 0;
        _plannedSecondsPlayed = 0f;
        _endReason = "";
        _currentTrack = "";
        _running = true;
        _conditionStart = Time.realtimeSinceStartupAsDouble;

        // O registro abre antes de travar o audio para que o marcador
        // AUDIO_LOCKED chegue ao arquivo; na ordem inversa ele se perdia.
        BeginRecording(ExperimentMode.Config);
        LockAudio(ExperimentMode.Config);
        StartCoroutine(EnterFirstTrack(_generation));
    }

    /// <summary>
    /// Do lobby para a primeira faixa. E a unica troca com escurecimento: sai-se
    /// de um cenario para outro. Entre faixas nao ha escurecimento algum.
    /// </summary>
    private IEnumerator EnterFirstTrack(int generation)
    {
        _busy = true;

        CanvasGroup fade = _transitionTemplate != null ? _transitionTemplate.transitionCanvas : null;
        float fadeDuration = _transitionTemplate != null ? _transitionTemplate.fadeDuration : 0.5f;
        float darkDuration = _transitionTemplate != null ? _transitionTemplate.stayDarkDuration : 1f;

        yield return Fade(fade, 0f, 1f, fadeDuration);

        if (!_running || generation != _generation)
        {
            yield return Fade(fade, 1f, 0f, fadeDuration);
            _busy = false;
            yield break;
        }

        if (_transitionTemplate != null && _transitionTemplate.ItemsToDisable != null)
            foreach (GameObject go in _transitionTemplate.ItemsToDisable)
                if (go != null) go.SetActive(false);

        if (_winObject != null) _winObject.SetActive(false);
        if (_deadObject != null) _deadObject.SetActive(false);

        if (_transitionTemplate != null && _transitionTemplate.ItemsToEnable != null)
            foreach (GameObject go in _transitionTemplate.ItemsToEnable)
                if (go != null) go.SetActive(true);

        bool started = ActivateTrack(0, false);

        yield return new WaitForSeconds(darkDuration);
        yield return Fade(fade, 1f, 0f, fadeDuration);

        _busy = false;
        if (!started) AbortToLobby("faixa_ausente");
    }

    /// <summary>
    /// Liga a faixa pedida e comeca a observar o fim dela. Tudo acontece no
    /// mesmo quadro, para que nenhuma imagem seja desenhada com o cenario entre
    /// uma faixa e outra.
    /// </summary>
    private bool ActivateTrack(int index, bool isRepeat)
    {
        ExperimentConfig config = ExperimentMode.Config;
        if (config == null || config.playlist == null || index < 0 || index >= config.playlist.Count)
            return false;

        ExperimentTrack track = config.playlist[index];
        ServeManager serve;
        if (!_songs.TryGetValue(track.songObjectName, out serve) || serve == null)
        {
            Debug.LogError("[Playlist] Faixa ausente na cena: '" + track.songObjectName + "'.");
            Mark("TRACK_MISSING", track.songObjectName);
            return false;
        }

        _generation++;
        _index = index;

        DeactivateAllSongs();

        serve.ConfigureForExperiment(config, track);
        serve.enabled = config.usesGameplay;

        if (_inGameObject != null && !_inGameObject.activeSelf) _inGameObject.SetActive(true);

        GameObject songObject = SongRoot(serve);
        songObject.SetActive(true);

        // Sem jogo o ServeManager fica desligado e nao liga o espectro a
        // musica; a playlist o faz aqui, nas tres condicoes.
        AudioSource music = serve.MusicSource;
        if (music == null) music = songObject.GetComponentInChildren<AudioSource>(true);
        AudioVisualizers.Bind(music);

        _currentTrack = track.songObjectName;
        if (isRepeat) Mark("TRACK_REPEAT", track.songObjectName + " | repeticao " + _playlistLoops);
        Mark("TRACK_START", string.Format("{0} | {1} BPM | skip {2} | {3:F1} bolas/min",
             track.songObjectName, track.bpm, track.beatSkipFactor, track.NominalBallsPerMinute));

        ExperimentStage.Apply(_inGameObject, config);

        StartCoroutine(WatchTrack(serve, songObject, _generation));
        return true;
    }

    /// <summary>
    /// Observa a faixa ate ela terminar.
    ///
    /// E o mesmo mecanismo nas tres condicoes com trilha. Antes, as condicoes
    /// com jogo esperavam a tela de conclusao, que no experimento nunca era
    /// aberta, e a playlist parava depois da primeira faixa.
    ///
    /// Tambem percebe quando a faixa e reiniciada pelo menu de mao: a partida e
    /// desligada e religada, e isso nao pode ser confundido com o fim.
    /// </summary>
    private IEnumerator WatchTrack(ServeManager serve, GameObject songObject, int generation)
    {
        AudioSource source = serve != null ? serve.MusicSource : null;
        if (source == null && songObject != null)
        {
            AudioSource[] sources = songObject.GetComponentsInChildren<AudioSource>(true);
            if (sources.Length > 0) source = sources[0];
        }

        bool started = false;
        bool sawInactive = false;
        float quiet = 0f;
        float waiting = 0f;

        while (_running && generation == _generation)
        {
            if (songObject == null || source == null)
            {
                Mark("TRACK_NO_AUDIO", _currentTrack);
                break;
            }

            if (!songObject.activeInHierarchy)
            {
                sawInactive = true;
                quiet = 0f;
                yield return null;
                continue;
            }

            if (sawInactive)
            {
                sawInactive = false;
                started = false;
                quiet = 0f;
                waiting = 0f;
                OnTrackRestarted();
            }

            bool paused = IsPaused(serve);
            if (source.isPlaying)
            {
                started = true;
                quiet = 0f;
            }
            else if (started && !paused && AtClipEnd(source))
            {
                quiet += Time.unscaledDeltaTime;
                if (quiet >= EndConfirmSeconds) break;
            }
            else
            {
                quiet = 0f;
                if (!started && !paused)
                {
                    waiting += Time.unscaledDeltaTime;
                    if (waiting >= NoAudioTimeoutSeconds)
                    {
                        Mark("TRACK_NO_AUDIO", _currentTrack);
                        break;
                    }
                }
            }

            yield return null;
        }

        if (!_running || generation != _generation) yield break;
        OnTrackFinished();
    }

    private static bool IsPaused(ServeManager serve)
    {
        if (WristMenuManager.IsMenuOpen || AudioListener.pause) return true;
        return serve != null && serve.enabled && serve.isServingPaused;
    }

    /// <summary>
    /// Uma faixa pausada para no meio do clipe; uma faixa encerrada volta ao
    /// inicio ou fica no ultimo trecho dele.
    /// </summary>
    private static bool AtClipEnd(AudioSource source)
    {
        AudioClip clip = source.clip;
        if (clip == null) return true;
        int samples = source.timeSamples;
        return samples == 0 || samples >= clip.samples - clip.frequency / 20;
    }

    private void OnTrackRestarted()
    {
        _trackRestarts++;
        Mark("TRACK_RESTART", _currentTrack);
        // Reiniciar religa a partida inteira. A skybox ja foi reafirmada pelo
        // ServeManager; aqui cobre a condicao sem jogo, que nao tem um.
        ExperimentStage.Apply(_inGameObject, ExperimentMode.Config);
    }

    private void OnTrackFinished()
    {
        ExperimentConfig config = ExperimentMode.Config;
        if (config == null || config.playlist == null || _index >= config.playlist.Count)
        {
            AbortToLobby("configuracao_ausente");
            return;
        }

        ExperimentTrack track = config.playlist[_index];
        EndTrack("concluida");
        _tracksCompleted++;
        _plannedSecondsPlayed += track.approximateSeconds;
        SaveTrackResult(track);

        if (_index + 1 < config.playlist.Count)
        {
            StartCoroutine(NextTrackAfterGap(_index + 1, false, _generation));
        }
        else if (config.repeatLastTrackWhenShort && _plannedSecondsPlayed < config.exposureSeconds)
        {
            _playlistLoops++;
            StartCoroutine(NextTrackAfterGap(_index, true, _generation));
        }
        else
        {
            StartCoroutine(Complete("playlist_concluida"));
        }
    }

    /// <summary>
    /// Espera o intervalo fixo entre faixas e liga a seguinte. Sem escurecer e
    /// sem tela de conclusao: o cenario continua exatamente como estava.
    /// </summary>
    private IEnumerator NextTrackAfterGap(int nextIndex, bool isRepeat, int generation)
    {
        _busy = true;
        ExperimentConfig config = ExperimentMode.Config;
        float gap = config != null ? Mathf.Max(0f, config.trackGapSeconds) : 0.5f;
        if (gap > 0f) yield return new WaitForSeconds(gap);

        _busy = false;
        if (!_running || generation != _generation) yield break;

        if (!ActivateTrack(nextIndex, isRepeat)) AbortToLobby("faixa_ausente");
    }

    /// <summary>
    /// Encerra a condicao e leva a tela de conclusao, que passa a dizer que o
    /// experimento terminou.
    /// </summary>
    private IEnumerator Complete(string reason)
    {
        if (!_running) yield break;

        _busy = true;
        _generation++;
        _endReason = reason;
        _finalElapsed = ElapsedSeconds;
        EndTrack("interrompida por " + reason);
        Mark("PLAYLIST_COMPLETE", reason + " | " + _tracksCompleted + " faixas concluidas");
        _running = false;
        EndRecording();

        _showingCompletion = true;

        CanvasGroup fade = _winLoader != null ? _winLoader.transitionCanvas
                         : _transitionTemplate != null ? _transitionTemplate.transitionCanvas : null;
        float fadeDuration = _winLoader != null ? _winLoader.fadeDuration : 0.5f;
        float darkDuration = _winLoader != null ? _winLoader.stayDarkDuration : 1f;

        yield return Fade(fade, 0f, 1f, fadeDuration);

        if (_winLoader != null)
        {
            if (_winLoader.ItemsToDisable != null)
                foreach (GameObject go in _winLoader.ItemsToDisable)
                    if (go != null) go.SetActive(false);
            if (_winLoader.ItemsToEnable != null)
                foreach (GameObject go in _winLoader.ItemsToEnable)
                    if (go != null) go.SetActive(true);
        }
        else
        {
            if (_inGameObject != null) _inGameObject.SetActive(false);
            if (_winObject != null) _winObject.SetActive(true);
        }

        DeactivateAllSongs();
        ExperimentStage.End();
        _index = 0;
        _condition = ExperimentCondition.None;
        ExperimentMode.End();

        ConfigureCompletionScreen();

        yield return new WaitForSeconds(darkDuration);
        yield return Fade(fade, 1f, 0f, fadeDuration);
        _busy = false;
    }

    /// <summary>
    /// Versao de exposicao: interrompe a partida, se houver, e deixa a cena
    /// vazia para a tela inicial, sem passar pelo lobby.
    /// </summary>
    public void ResetForExhibition()
    {
        StopAllCoroutines();
        StopPlaylist();
        _busy = false;
        DeactivateAllSongs();
        if (_inGameObject != null) _inGameObject.SetActive(false);
        if (_winObject != null) _winObject.SetActive(false);
        if (_deadObject != null) _deadObject.SetActive(false);
        if (_showingCompletion) RestoreCompletionScreen();
        if (_winLobbyButton != null) _winLobbyButton.gameObject.SetActive(true);
        if (_resultBlock != null) _resultBlock.gameObject.SetActive(true);
        if (_transitionTemplate != null && _transitionTemplate.transitionCanvas != null)
            _transitionTemplate.transitionCanvas.alpha = 0f;
        if (_winLoader != null && _winLoader.transitionCanvas != null)
            _winLoader.transitionCanvas.alpha = 0f;
    }

    /// <summary>Encerra por falha e devolve o participante ao lobby.</summary>
    private void AbortToLobby(string reason)
    {
        if (_running) _endReason = reason;
        StopPlaylist();

        if (_inGameToLobbyLoader != null)
        {
            _inGameToLobbyLoader.LoadSong();
            return;
        }
        DeactivateAllSongs();
        if (_inGameObject != null) _inGameObject.SetActive(false);
        if (_lobbyObject != null) _lobbyObject.SetActive(true);
    }

    /// <summary>Interrompe a condicao, por exemplo ao voltar ao lobby pelo menu de mao.</summary>
    private void StopPlaylist()
    {
        if (!_running) return;

        _generation++;
        _finalElapsed = ElapsedSeconds;
        if (string.IsNullOrEmpty(_endReason)) _endReason = "volta_ao_lobby";
        EndTrack("interrompida");
        _running = false;
        _busy = false;
        EndRecording();
        ExperimentStage.End();
        _index = 0;
        _condition = ExperimentCondition.None;
        ExperimentMode.End();
    }

    private void DeactivateAllSongs()
    {
        foreach (KeyValuePair<string, ServeManager> pair in _songs)
        {
            if (pair.Value == null) continue;
            SongRoot(pair.Value).SetActive(false);
        }
    }

    private static GameObject SongRoot(ServeManager serve)
    {
        return serve.transform.parent != null ? serve.transform.parent.gameObject : serve.gameObject;
    }

    private static IEnumerator Fade(CanvasGroup group, float from, float to, float duration)
    {
        if (group == null || duration <= 0f) yield break;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            group.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        group.alpha = to;
    }

    // ------------------------------------------------------------------
    // tela de encerramento
    // ------------------------------------------------------------------

    private void ConfigureCompletionScreen()
    {
        if (!_winSaved)
        {
            if (_winTitle != null)
            {
                _winTitleText = _winTitle.text;
                _winTitleAutoSize = _winTitle.enableAutoSizing;
                _winTitleFontSize = _winTitle.fontSize;
            }
            RectTransform lobbyRect = _winLobbyButton != null ? _winLobbyButton.transform as RectTransform : null;
            if (lobbyRect != null) _lobbyButtonPosition = lobbyRect.anchoredPosition;
            _winSaved = true;
        }

        if (ExhibitionMode)
        {
            // A exposicao agradece no painel compacto do ExhibitionFlow; a tela
            // de conclusao da cena, alta e com o texto no topo, fica escondida.
            if (_winObject != null) _winObject.SetActive(false);
            if (_winReplayButton != null) _winReplayButton.gameObject.SetActive(false);
            if (_winLobbyButton != null) _winLobbyButton.gameObject.SetActive(false);
            if (_resultBlock != null) _resultBlock.gameObject.SetActive(false);
            if (_winMessage != null) _winMessage.gameObject.SetActive(false);
            if (_winTitle != null)
            {
                _winTitle.text = ExhibitionCompletionTitle;
                _winTitle.enableAutoSizing = true;
                _winTitle.fontSizeMax = _winTitleFontSize;
                _winTitle.fontSizeMin = Mathf.Min(6f, _winTitleFontSize);
            }
            return;
        }

        // Reiniciar a musica nao faz sentido depois do fim, e poderia comecar
        // uma faixa fora de qualquer condicao. Voltar ao lobby continua possivel.
        if (_winReplayButton != null) _winReplayButton.gameObject.SetActive(false);
        if (_winLobbyButton != null)
        {
            RectTransform rect = _winLobbyButton.transform as RectTransform;
            if (rect != null) rect.anchoredPosition = new Vector2(0f, _lobbyButtonPosition.y);
        }

        if (_winTitle != null)
        {
            _winTitle.text = CompletionTitle;
            _winTitle.enableAutoSizing = true;
            _winTitle.fontSizeMax = _winTitleFontSize;
            _winTitle.fontSizeMin = Mathf.Min(6f, _winTitleFontSize);
        }

        EnsureCompletionMessage();
        if (_winMessage != null)
        {
            _winMessage.text = CompletionMessage;
            _winMessage.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Cria o texto do aviso no espaco que o bloco de resultados ocupava. A
    /// fonte, o material e a cor vem do titulo, para o aviso ter a mesma cara
    /// do resto da tela.
    /// </summary>
    private void EnsureCompletionMessage()
    {
        if (_winMessage != null || _winTitle == null) return;

        Transform parent = _resultBlock != null && _resultBlock.parent != null
            ? _resultBlock.parent
            : _winTitle.transform.parent;

        GameObject go = new GameObject("Completion Message", typeof(RectTransform));
        go.layer = _winTitle.gameObject.layer;
        RectTransform rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);

        if (_resultBlock != null)
        {
            rect.anchorMin = _resultBlock.anchorMin;
            rect.anchorMax = _resultBlock.anchorMax;
            rect.pivot = _resultBlock.pivot;
            rect.anchoredPosition = _resultBlock.anchoredPosition;
            rect.sizeDelta = _resultBlock.sizeDelta;
        }
        else
        {
            RectTransform title = _winTitle.rectTransform;
            rect.anchorMin = title.anchorMin;
            rect.anchorMax = title.anchorMax;
            rect.pivot = title.pivot;
            rect.anchoredPosition = title.anchoredPosition - new Vector2(0f, title.sizeDelta.y + 10f);
            rect.sizeDelta = new Vector2(title.sizeDelta.x * 0.9f, 120f);
        }

        TextMeshProUGUI message = go.AddComponent<TextMeshProUGUI>();
        message.font = _winTitle.font;
        message.fontSharedMaterial = _winTitle.fontSharedMaterial;
        message.color = _winTitle.color;
        message.alignment = TextAlignmentOptions.Center;
        message.textWrappingMode = TextWrappingModes.Normal;
        message.enableAutoSizing = true;
        message.fontSizeMin = 4f;
        message.fontSizeMax = Mathf.Max(5f, _winTitleFontSize * 0.7f);
        message.raycastTarget = false;
        _winMessage = message;
    }

    private void RestoreCompletionScreen()
    {
        _showingCompletion = false;
        if (!_winSaved) return;

        if (_winReplayButton != null) _winReplayButton.gameObject.SetActive(true);
        if (_winLobbyButton != null)
        {
            RectTransform rect = _winLobbyButton.transform as RectTransform;
            if (rect != null) rect.anchoredPosition = _lobbyButtonPosition;
        }
        if (_winTitle != null)
        {
            _winTitle.text = _winTitleText;
            _winTitle.enableAutoSizing = _winTitleAutoSize;
            _winTitle.fontSize = _winTitleFontSize;
        }
        if (_winMessage != null) _winMessage.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------
    // registro
    // ------------------------------------------------------------------

    private void Mark(string name, string detail)
    {
        if (_logger != null) _logger.Marker(name, detail);
    }

    private void EndTrack(string outcome)
    {
        if (string.IsNullOrEmpty(_currentTrack)) return;
        Mark("TRACK_END", _currentTrack + " | " + outcome);
        _currentTrack = "";
    }

    private void BeginRecording(ExperimentConfig config)
    {
        _recording = false;
        if (!CozyPongSettings.Instance.recordSessions) return;
        if (_logger == null) return;
        if (!ParticipantSession.IsIdentified)
        {
            Debug.LogWarning("[Playlist] Sem codigo de participante; a condicao nao sera gravada.");
            return;
        }

        _recording = _logger.Begin(ParticipantSession.Code, config);
        if (!_recording) return;

        Mark("SESSION_START", config.label);
        Mark("BUILD", Application.productName + " " + Application.version +
             " / Unity " + Application.unityVersion);
        Mark("SEED", ExperimentMode.Seed.ToString());
        Mark("EXPOSURE_START", "sem limite no aplicativo; o tempo e controlado por quem acompanha");
        if (_frames != null) _frames.BeginSampling();
        WriteMetaSnapshot("em_andamento");
    }

    /// <summary>
    /// Grava tudo o que a faixa que acabou de terminar produziu: a linha de
    /// desempenho do participante e os metadados atualizados da condicao.
    /// Marcadores e eventos de bola ja estao no disco desde que aconteceram.
    /// </summary>
    private void SaveTrackResult(ExperimentTrack track)
    {
        if (!_recording) return;

        ExperimentConfig config = ExperimentMode.Config;
        if (config != null && config.usesGameplay && GameScoreManager.Instance != null)
            ParticipantLog.RecordTrack(GameScoreManager.Instance, track.songObjectName);

        WriteMetaSnapshot("em_andamento");
    }

    private void WriteMetaSnapshot(string reason)
    {
        if (!_recording || _logger == null) return;
        ExperimentConfig config = ExperimentMode.Config;
        if (config == null) return;
        _logger.WriteMeta(config, _frames, reason, ElapsedSeconds,
                          _playlistLoops, _tracksCompleted, _trackRestarts);
    }

    private void EndRecording()
    {
        if (!_recording || _logger == null) return;

        if (_frames != null) _frames.EndSampling();
        string reason = string.IsNullOrEmpty(_endReason) ? "volta_ao_lobby" : _endReason;
        Mark("EXPOSURE_END", reason + " | " + _finalElapsed.ToString("F2") + " s");
        Mark("SESSION_END", "");

        ExperimentConfig config = ExperimentMode.Config;
        if (config != null)
        {
            _logger.WriteMeta(config, _frames, reason, _finalElapsed,
                              _playlistLoops, _tracksCompleted, _trackRestarts);
        }
        _logger.Close();
        _recording = false;
    }

    /// <summary>
    /// No Quest o aplicativo pausa quando o headset sai do rosto ou o menu do
    /// sistema abre. A interrupcao fica marcada, e os metadados vao para o disco
    /// antes, porque o sistema pode encerrar um aplicativo pausado.
    /// </summary>
    private void OnApplicationPause(bool paused)
    {
        if (!_running) return;
        if (paused)
        {
            Mark("APP_PAUSE", _currentTrack);
            WriteMetaSnapshot("aplicativo_pausado");
        }
        else
        {
            Mark("APP_RESUME", _currentTrack);
        }
    }

    private void OnApplicationQuit()
    {
        if (_running) WriteMetaSnapshot("aplicativo_encerrado");
    }

    /// <summary>
    /// Fixa os volumes da condicao no mixer. A trilha precisa chegar ao
    /// participante no mesmo nivel em todas as sessoes, e o nivel nao pode
    /// variar entre participantes.
    /// </summary>
    private void LockAudio(ExperimentConfig config)
    {
        if (_mixer == null) ResolveMixer();
        AudioListener.volume = 1f;
        AudioListener.pause = false;
        if (_mixer == null) return;

        _mixer.SetFloat("MasterVolume", config.masterVolumeDb);
        _mixer.SetFloat("MusicVolume", config.musicVolumeDb);
        _mixer.SetFloat("SFXVolume", config.sfxVolumeDb);
        Mark("AUDIO_LOCKED", string.Format("master {0} dB, music {1} dB, sfx {2} dB",
             config.masterVolumeDb, config.musicVolumeDb, config.sfxVolumeDb));
    }

    private void ResolveMixer()
    {
        AudioSettingsManager settings =
            FindFirstObjectByType<AudioSettingsManager>(FindObjectsInactive.Include);
        if (settings != null && settings.mainMixer != null)
        {
            _mixer = settings.mainMixer;
            return;
        }
        foreach (KeyValuePair<string, ServeManager> pair in _songs)
        {
            ServeManager serve = pair.Value;
            if (serve == null) continue;
            AudioSource[] sources = SongRoot(serve).GetComponentsInChildren<AudioSource>(true);
            if (sources.Length > 0 && sources[0].outputAudioMixerGroup != null)
            {
                _mixer = sources[0].outputAudioMixerGroup.audioMixer;
                return;
            }
        }
    }

    /// <summary>
    /// Limite opcional de duracao. Fica desligado por padrao: quem cronometra a
    /// exposicao e a pessoa que acompanha o participante.
    /// </summary>
    private bool ReachedExposureLimit()
    {
        float limit = CozyPongSettings.Instance.exposureLimitMinutes;
        if (limit <= 0f) return false;
        return ElapsedSeconds >= limit * 60.0;
    }

    private void Update()
    {
        if (!_ready) return;

        if (_lobbyObject != null)
        {
            bool active = _lobbyObject.activeInHierarchy;
            if (active && !_lobbyWasActive)
            {
                if (_running) StopPlaylist();
                if (_showingCompletion) RestoreCompletionScreen();
            }
            _lobbyWasActive = active;
        }

        if (_running && !_busy && ReachedExposureLimit()) StartCoroutine(Complete("limite_de_tempo"));
    }
}
