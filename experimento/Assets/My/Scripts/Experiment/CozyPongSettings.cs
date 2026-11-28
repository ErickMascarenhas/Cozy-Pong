using UnityEngine;

/// <summary>
/// Ajustes de aparencia que o pesquisador pode mexer sem tocar em codigo.
///
/// Fica em Resources para que a build o carregue sozinho. Se o asset nao
/// existir, valem os valores padrao desta classe, que sao exatamente o
/// comportamento atual do jogo: nada muda por nao ter criado o arquivo.
///
/// Crie ou abra pelo menu Cozy Pong > Aparencia.
/// </summary>
[CreateAssetMenu(fileName = "CozyPongSettings", menuName = "Cozy Pong/Configuracoes de aparencia")]
public class CozyPongSettings : ScriptableObject
{
    public const string ResourcePath = "CozyPong/CozyPongSettings";

    [Header("Registro em disco")]
    [Tooltip("Grava os CSVs de cada condicao jogada. Desligue apenas para testar sem sujar os dados.")]
    public bool recordSessions = true;

    [Tooltip("Encerra a condicao sozinho depois deste tempo, em minutos. " +
             "Zero deixa o controle do tempo com quem acompanha o participante, " +
             "que e o padrao.")]
    [Range(0f, 60f)]
    public float exposureLimitMinutes = 0f;

    [Header("Skybox da condicao animada")]
    [Tooltip("Multiplica o brilho da imagem do ceu. 1 e o valor original.")]
    [Range(0.2f, 2f)]
    public float skyboxBrightness = 1f;

    [Header("Tutorial de controles")]
    [Tooltip("Mostra o tutorial de controles antes da tela de codigo do participante, " +
             "toda vez que o jogo abre. Desligue apenas para testes do proprio pesquisador.")]
    public bool showControllerTutorial = true;

    [Header("Icones da tela de codigo do participante")]
    [Tooltip("Desligado usa os icones proprios da tela. Ligado usa os icones de Assets/My/Icons.")]
    public bool useProjectIcons = false;

    [Tooltip("Preenchidos pelo menu Cozy Pong > Aparencia, na ordem do enum CodeButton: " +
             "grip, primario, secundario e analogico da mao esquerda, depois os da direita.")]
    public Sprite[] projectIcons = new Sprite[8];

    private static CozyPongSettings _instance;

    /// <summary>Os ajustes salvos, ou os padroes se o asset nao existir.</summary>
    public static CozyPongSettings Instance
    {
        get
        {
            if (_instance != null) return _instance;
            _instance = Resources.Load<CozyPongSettings>(ResourcePath);
            if (_instance == null) _instance = CreateInstance<CozyPongSettings>();
            return _instance;
        }
    }

    public Sprite ProjectIconFor(CodeButton button)
    {
        int index = (int)button;
        if (projectIcons == null || index < 0 || index >= projectIcons.Length) return null;
        return projectIcons[index];
    }
}
