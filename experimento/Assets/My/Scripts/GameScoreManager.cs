using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum HitType
{
    Miss, // errou
    Bad, // forte demais
    Ok, // fraco/parado
    Perfect // ideal
}

/// <summary>
/// Contabiliza as rebatidas.
///
/// Nao existe mais vida, caixas de erro nem derrota: e impossivel perder. A
/// contagem de acertos continua acontecendo, porque a telemetria da sessao
/// depende dela, mas nada disso chega a tela durante a partida. O unico retorno
/// que o jogador recebe ao acertar e o mesmo de antes: a particula, o som e a
/// vibracao.
///
/// A razao e metodologica. Placar visivel, barra de vida e contador de erros
/// sao pressao de desempenho, e pressao de desempenho e justamente o construto
/// que o estudo mede: deixa-los na tela contaminaria a variavel dependente com
/// a propria interface.
///
/// As referencias de interface continuam aqui apenas para que este componente
/// possa desliga-las.
/// </summary>
public class GameScoreManager : MonoBehaviour
{
    public static GameScoreManager Instance;

    [Header("Estado Atual (interno, nunca exibido)")]
    public int totalScore = 0;
    public int currentComboMultiplier = 1;
    public int consecutiveHits = 0;
    public int maxCombo = 0;

    [Header("Estatisticas (internas, nunca exibidas)")]
    public int totalHits = 0;
    public int totalMisses = 0;
    public Dictionary<HitType, int> hitCounts = new Dictionary<HitType, int>();

    [Header("Interface desativada durante a partida")]
    [Tooltip("Mantidos apenas para que sejam ocultados; nada e escrito neles")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI comboText;
    public TextMeshProUGUI healthText;
    public TextMeshProUGUI feedbackText;
    public Image healthBarFill;
    public Image comboBarFill;
    public Image comboBarBackground;
    public GameObject[] errorBoxes;

    [HideInInspector] public string currentSongID;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        InitializeHitCounts();
    }

    private void Start()
    {
        ResetGame();
    }

    public void ResetGame()
    {
        totalScore = 0;
        currentComboMultiplier = 1;
        consecutiveHits = 0;
        totalHits = 0;
        totalMisses = 0;
        maxCombo = 0;
        InitializeHitCounts();
        HideScoringInterface();
    }

    /// <summary>
    /// Desliga tudo que informaria pontuacao, vida, erros ou tipo do ultimo
    /// acerto. Cada elemento e desligado no seu Canvas, e nao apenas no proprio
    /// objeto, porque molduras e mascaras dessas barras sao objetos irmaos que
    /// continuariam visiveis.
    /// </summary>
    private void HideScoringInterface()
    {
        HideCanvasOf(scoreText);
        HideCanvasOf(comboText);
        HideCanvasOf(healthText);
        HideCanvasOf(feedbackText);
        HideCanvasOf(healthBarFill);
        HideCanvasOf(comboBarFill);
        HideCanvasOf(comboBarBackground);

        if (errorBoxes != null)
            for (int i = 0; i < errorBoxes.Length; i++)
                if (errorBoxes[i] != null) errorBoxes[i].SetActive(false);
    }

    private static void HideCanvasOf(Component element)
    {
        if (element == null) return;
        Canvas canvas = element.GetComponentInParent<Canvas>();
        GameObject target = canvas != null ? canvas.gameObject : element.gameObject;
        if (target.activeSelf) target.SetActive(false);
    }

    private void InitializeHitCounts()
    {
        hitCounts.Clear();
        foreach (HitType type in System.Enum.GetValues(typeof(HitType))) hitCounts[type] = 0;
    }

    public void RegisterHit(HitType type)
    {
        ProcessCombo(type);

        int scoreChange = 0;
        switch (type)
        {
            case HitType.Miss:
                totalMisses++;
                break;
            case HitType.Bad:
                scoreChange = 50;
                totalMisses++;
                break;
            case HitType.Ok:
                scoreChange = 100;
                totalHits++;
                break;
            case HitType.Perfect:
                scoreChange = 200;
                totalHits++;
                break;
        }

        if (hitCounts.ContainsKey(type)) hitCounts[type]++;
        totalScore += scoreChange * currentComboMultiplier;
    }

    private void ProcessCombo(HitType type)
    {
        bool resetsCombo = (type == HitType.Miss || type == HitType.Bad);

        if (resetsCombo)
        {
            consecutiveHits = 0;
            currentComboMultiplier = 1;
        }
        else
        {
            consecutiveHits++;
            if (consecutiveHits > maxCombo) maxCombo = consecutiveHits;
            if (consecutiveHits >= 14) currentComboMultiplier = 8;
            else if (consecutiveHits >= 6) currentComboMultiplier = 4;
            else if (consecutiveHits >= 2) currentComboMultiplier = 2;
            else currentComboMultiplier = 1;
        }
    }
}
