using UnityEngine;
using TMPro;

/// <summary>
/// Tela de conclusao de uma faixa.
///
/// A partir da versao experimental ela nao mostra mais desempenho: nem
/// pontuacao, nem porcentagem, nem nota, nem a contagem por tipo de acerto. O
/// que resta e a confirmacao de que a musica terminou e os botoes de navegacao.
///
/// O calculo continua acontecendo e o recorde continua sendo gravado fora do
/// experimento, porque essas metricas alimentam a analise posterior; elas
/// apenas nao sao exibidas ao jogador em momento algum.
/// </summary>
public class ScoreResultUI : MonoBehaviour
{
    [Header("Estatisticas (nunca exibidas)")]
    public TextMeshProUGUI totalScoreText;
    public TextMeshProUGUI perfectCountText;
    public TextMeshProUGUI okCountText;
    public TextMeshProUGUI badCountText;
    public TextMeshProUGUI missCountText;
    public TextMeshProUGUI maxComboText;

    [Header("Nota (nunca exibida)")]
    public TextMeshProUGUI gradeText;
    public TextMeshProUGUI percentageText;

    [Header("Cores")]
    public Color sGoldColor = new Color(1f, 0.84f, 0f);
    public Color sPinkColor = new Color(1f, 0.41f, 0.71f);
    public Color sSilverColor = new Color(0.75f, 0.75f, 0.75f);

    private void OnEnable()
    {
        HideBreakdown();

        // Ao fim de uma condicao esta tela vira o aviso de encerramento. O
        // desempenho de cada faixa ja foi gravado no instante em que ela
        // terminou; gravar de novo aqui duplicaria a ultima linha.
        if (PlaylistNavigator.Instance != null && PlaylistNavigator.Instance.IsShowingCompletion) return;

        DisplayResults();
    }

    /// <summary>
    /// Retira de cena o bloco de resultados. Esconde o avo dos campos de valor,
    /// e nao apenas os campos, porque os rotulos que os acompanham ("Perfect",
    /// "Total Score") sao objetos irmaos: esconder so os numeros deixaria uma
    /// lista de rotulos vazios.
    /// </summary>
    private void HideBreakdown()
    {
        TextMeshProUGUI anchor = totalScoreText != null ? totalScoreText : perfectCountText;
        if (anchor == null) return;

        Transform values = anchor.transform.parent;
        if (values == null) return;

        Transform block = values.parent != null ? values.parent : values;
        if (block.gameObject.activeSelf) block.gameObject.SetActive(false);

        // Rede de seguranca: se a hierarquia mudar e o avo nao for o bloco
        // esperado, ao menos os valores individuais somem.
        HideIfVisible(totalScoreText);
        HideIfVisible(perfectCountText);
        HideIfVisible(okCountText);
        HideIfVisible(badCountText);
        HideIfVisible(missCountText);
        HideIfVisible(maxComboText);
        HideIfVisible(gradeText);
        HideIfVisible(percentageText);
    }

    private static void HideIfVisible(Component element)
    {
        if (element != null && element.gameObject.activeSelf) element.gameObject.SetActive(false);
    }

    public void DisplayResults()
    {
        GameScoreManager mgr = GameScoreManager.Instance;
        if (mgr == null) return;

        float percentage = ParticipantLog.Percentage(mgr);
        string grade = ParticipantLog.GradeFor(percentage, mgr.totalMisses == 0);
        ParticipantLog.RecordTrack(mgr, percentage, grade);

        if (ExperimentMode.HasCondition) return;
        if (string.IsNullOrEmpty(mgr.currentSongID)) return;

        PlayerPrefs.SetInt(mgr.currentSongID + "_Played", 1);
        int currentHighScore = PlayerPrefs.GetInt(mgr.currentSongID + "_Score", -1);
        if (mgr.totalScore > currentHighScore)
        {
            PlayerPrefs.SetInt(mgr.currentSongID + "_Score", mgr.totalScore);
            PlayerPrefs.SetString(mgr.currentSongID + "_Grade", grade);
            PlayerPrefs.Save();
        }
    }

}
