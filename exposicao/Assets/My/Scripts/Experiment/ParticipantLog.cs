using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Registro local de desempenho por participante.
///
/// Um arquivo por codigo de participante, em
/// Application.persistentDataPath/ParticipantData, com uma linha por faixa
/// concluida. Serve para a analise posterior; nada disso e mostrado ao jogador.
///
/// E independente do registro do <see cref="SessionLogger"/>, que existe por
/// condicao jogada e guarda nota a nota. Este aqui acumula ao longo do tempo e
/// e o que permite separar o desempenho de cada pessoa em um dispositivo
/// compartilhado. Durante uma condicao, a linha de cada faixa e gravada no
/// instante em que ela termina.
/// </summary>
public static class ParticipantLog
{
    public const string FolderName = "ParticipantData";

    private const string Header =
        "utc,participant,mode,condition,track,notes,perfect,ok,bad,miss," +
        "max_combo,score,percentage,grade";

    public static string LastError { get; private set; }

    public static string DirectoryPath
    {
        get { return Path.Combine(Application.persistentDataPath, FolderName); }
    }

    /// <summary>
    /// Acrescenta uma linha com o desempenho da faixa que acabou de terminar.
    /// Sem participante identificado, nao grava: um arquivo sem dono nao
    /// serviria para nada na analise.
    /// </summary>
    public static void RecordTrack(GameScoreManager manager)
    {
        if (manager == null) return;
        float percentage = Percentage(manager);
        RecordTrack(manager, percentage, GradeFor(percentage, manager.totalMisses == 0));
    }

    /// <summary>Fracao do maximo possivel, so para o registro. Nunca vai a tela.</summary>
    public static float Percentage(GameScoreManager manager)
    {
        int totalNotes = manager.totalHits + manager.totalMisses;
        if (totalNotes <= 0) return 0f;

        int best = 0;
        int combo = 0;
        int multiplier = 1;
        for (int i = 0; i < totalNotes; i++)
        {
            combo++;
            if (combo >= 14) multiplier = 8;
            else if (combo >= 6) multiplier = 4;
            else if (combo >= 2) multiplier = 2;
            else multiplier = 1;
            best += 200 * multiplier;
        }
        return best > 0 ? Mathf.Clamp((float)manager.totalScore / best * 100f, 0f, 100f) : 0f;
    }

    public static string GradeFor(float percentage, bool isFullCombo)
    {
        if (percentage >= 85f) return "S";
        if (percentage >= 70f || isFullCombo) return "A";
        if (percentage >= 50f) return "B";
        if (percentage >= 35f) return "C";
        return "D";
    }

    /// <summary>Linha da faixa informada, com o nome vindo de quem conduz a playlist.</summary>
    public static void RecordTrack(GameScoreManager manager, string trackName)
    {
        if (manager == null) return;
        float percentage = Percentage(manager);
        RecordTrack(manager, percentage, GradeFor(percentage, manager.totalMisses == 0), trackName);
    }

    public static void RecordTrack(GameScoreManager manager, float percentage, string grade)
    {
        if (manager == null) return;
        RecordTrack(manager, percentage, grade, manager.currentSongID);
    }

    public static void RecordTrack(GameScoreManager manager, float percentage, string grade, string trackName)
    {
        if (manager == null) return;
        if (!ParticipantSession.IsIdentified) return;

        try
        {
            System.IO.Directory.CreateDirectory(DirectoryPath);
            string path = Path.Combine(DirectoryPath, Sanitize(ParticipantSession.Code) + ".csv");
            bool isNew = !File.Exists(path);

            using (StreamWriter writer = new StreamWriter(path, true, new UTF8Encoding(false)))
            {
                if (isNew) writer.WriteLine(Header);

                StringBuilder sb = new StringBuilder(180);
                sb.Append(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)).Append(',');
                sb.Append(Csv(ParticipantSession.Code)).Append(',');
                sb.Append(Csv(CurrentMode())).Append(',');
                sb.Append(Csv(ExperimentMode.HasCondition ? ExperimentMode.ConditionCode : "")).Append(',');
                sb.Append(Csv(trackName)).Append(',');
                sb.Append(manager.totalHits + manager.totalMisses).Append(',');
                sb.Append(manager.hitCounts[HitType.Perfect]).Append(',');
                sb.Append(manager.hitCounts[HitType.Ok]).Append(',');
                sb.Append(manager.hitCounts[HitType.Bad]).Append(',');
                sb.Append(manager.hitCounts[HitType.Miss]).Append(',');
                sb.Append(manager.maxCombo).Append(',');
                sb.Append(manager.totalScore).Append(',');
                sb.Append(percentage.ToString("F2", CultureInfo.InvariantCulture)).Append(',');
                sb.Append(Csv(grade));
                writer.WriteLine(sb.ToString());
            }
            LastError = null;
        }
        catch (Exception e)
        {
            LastError = e.Message;
            Debug.LogError("[Participante] Falha ao gravar o desempenho: " + e.Message);
        }
    }

    private static string CurrentMode()
    {
        return ExperimentMode.HasCondition ? "condicao" : "livre";
    }

    private static string Csv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        bool needsQuotes = value.IndexOf(',') >= 0 || value.IndexOf('"') >= 0 ||
                           value.IndexOf('\n') >= 0 || value.IndexOf('\r') >= 0;
        if (!needsQuotes) return value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private static string Sanitize(string value)
    {
        if (string.IsNullOrEmpty(value)) return "sem-codigo";
        StringBuilder sb = new StringBuilder(value.Length);
        foreach (char c in value)
            if (char.IsLetterOrDigit(c) || c == '-' || c == '_') sb.Append(c);
        return sb.Length > 0 ? sb.ToString() : "sem-codigo";
    }
}
