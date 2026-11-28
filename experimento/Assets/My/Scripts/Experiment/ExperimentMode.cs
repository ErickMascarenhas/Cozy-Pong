using UnityEngine;

/// <summary>
/// Qual condicao esta em curso.
///
/// Uma condicao comeca quando o participante escolhe uma no lobby e termina
/// quando ele volta para o lobby. Enquanto ela estiver em curso valem os seus
/// parametros: regime de bolas, limiares, volumes, ceu e cenario.
///
/// O tempo de exposicao nao e controlado aqui. Quem cronometra os vinte minutos
/// e a pessoa que acompanha o participante, do lado de fora; o jogo apenas
/// registra quando cada coisa aconteceu, para que a analise possa recortar a
/// janela depois.
/// </summary>
public static class ExperimentMode
{
    /// <summary>Verdadeiro enquanto uma condicao estiver em curso.</summary>
    public static bool HasCondition { get; private set; }

    public static ExperimentConfig Config { get; private set; }
    public static ExperimentCondition Condition { get; private set; }
    public static int Seed { get; private set; }

    /// <summary>Codigo curto da condicao corrente, para nomes de arquivo e logs.</summary>
    public static string ConditionCode { get { return ShortCode(Condition); } }

    public static void Begin(ExperimentCondition condition)
    {
        ExperimentConfig config = ExperimentConfigs.Get(condition);
        if (config == null || condition == ExperimentCondition.None) return;

        Config = config;
        Condition = condition;
        Seed = ExperimentConfigs.DefaultSeed;
        HasCondition = true;

        // Mesma semente sempre: a sequencia de pontos de saida e de chegada e
        // identica entre participantes, e a condicao deixa de carregar variancia
        // de sorteio.
        ExperimentRandom.Reseed(Seed);
        Debug.Log("[Condicao] " + config.label + " iniciada, semente " + Seed + ".");
    }

    public static void End()
    {
        HasCondition = false;
        Config = null;
        Condition = ExperimentCondition.None;
        ExperimentRandom.Clear();
    }

    public static string ShortCode(ExperimentCondition condition)
    {
        switch (condition)
        {
            case ExperimentCondition.C1_CozyPongCalm: return "C1";
            case ExperimentCondition.C2_CozyPongLively: return "C2";
            case ExperimentCondition.C3_SoundtrackOnly: return "C3";
            case ExperimentCondition.C4_ExternalMeditation: return "C4";
            case ExperimentCondition.FAM_Familiarization: return "FAM";
            case ExperimentCondition.EXPO_Exhibition: return "EXPO";
            default: return "NONE";
        }
    }
}
