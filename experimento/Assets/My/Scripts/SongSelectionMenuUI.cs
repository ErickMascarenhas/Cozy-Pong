using UnityEngine;
using TMPro;

public class SongSelectionMenuUI : MonoBehaviour
{
    [Tooltip("ID no ServeManager dessa musica")]
    [HideInInspector] public string songID;
    public TextMeshProUGUI maxScoreText;
    public TextMeshProUGUI maxGradeText;

    private void Awake()
    {
        songID = gameObject.name;
    }

    private void OnEnable()
    {
        LoadSongStats();
    }

    /// <summary>
    /// Recorde e nota nunca sao exibidos. Pontuacao visivel no lobby e pressao
    /// de desempenho, e a versao experimental do jogo nao pontua nem perde.
    /// </summary>
    public void LoadSongStats()
    {
        if (maxScoreText) maxScoreText.text = "";
        if (maxGradeText) maxGradeText.text = "";
    }
}
