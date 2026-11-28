using System.Text;
using UnityEngine;

/// <summary>
/// Os oito botoes aceitos no codigo do participante.
///
/// Menu, Meta e gatilho ficam de fora: os dois primeiros pertencem ao sistema e
/// o gatilho e o que aciona os botoes da propria tela de identificacao.
/// </summary>
public enum CodeButton
{
    LeftGrip,
    LeftPrimary,
    LeftSecondary,
    LeftThumbstick,
    RightGrip,
    RightPrimary,
    RightSecondary,
    RightThumbstick
}

/// <summary>
/// Quem esta com o dispositivo agora.
///
/// Varias pessoas usam o mesmo Meta Quest, entao o desempenho precisa ser
/// atribuivel a alguem sem que nada identificavel seja digitado dentro da
/// experiencia. O participante informa um codigo de quatro toques nos botoes
/// dos controles, ditado por quem o acompanha, e esse codigo passa a etiquetar
/// tudo o que ele jogar.
/// </summary>
public static class ParticipantSession
{
    public const int CodeLength = 4;

    /// <summary>Codigo do participante corrente, ou vazio se ninguem se identificou.</summary>
    public static string Code { get; private set; }

    public static bool IsIdentified { get { return !string.IsNullOrEmpty(Code); } }

    public static void SetCode(string code)
    {
        Code = string.IsNullOrEmpty(code) ? null : code;
        if (IsIdentified) Debug.Log("[Participante] Identificado como " + Code + ".");
    }

    public static void Clear()
    {
        Code = null;
    }

    /// <summary>Duas letras por botao: mao (L/R) e botao (G, P, S, T).</summary>
    public static string ShortCode(CodeButton button)
    {
        switch (button)
        {
            case CodeButton.LeftGrip: return "LG";
            case CodeButton.LeftPrimary: return "LP";
            case CodeButton.LeftSecondary: return "LS";
            case CodeButton.LeftThumbstick: return "LT";
            case CodeButton.RightGrip: return "RG";
            case CodeButton.RightPrimary: return "RP";
            case CodeButton.RightSecondary: return "RS";
            case CodeButton.RightThumbstick: return "RT";
            default: return "??";
        }
    }

    /// <summary>Rotulo legivel, para a pessoa que dita a combinacao conferir.</summary>
    public static string Label(CodeButton button)
    {
        switch (button)
        {
            case CodeButton.LeftGrip: return "Grip E";
            case CodeButton.LeftPrimary: return "X";
            case CodeButton.LeftSecondary: return "Y";
            case CodeButton.LeftThumbstick: return "Analog E";
            case CodeButton.RightGrip: return "Grip D";
            case CodeButton.RightPrimary: return "A";
            case CodeButton.RightSecondary: return "B";
            case CodeButton.RightThumbstick: return "Analog D";
            default: return "?";
        }
    }

    public static bool IsLeftHand(CodeButton button)
    {
        return button == CodeButton.LeftGrip || button == CodeButton.LeftPrimary ||
               button == CodeButton.LeftSecondary || button == CodeButton.LeftThumbstick;
    }

    /// <summary>Monta o codigo a partir da sequencia pressionada. Repeticoes sao permitidas.</summary>
    public static string Compose(System.Collections.Generic.IList<CodeButton> buttons)
    {
        if (buttons == null || buttons.Count == 0) return null;
        StringBuilder sb = new StringBuilder(buttons.Count * 3);
        for (int i = 0; i < buttons.Count; i++)
        {
            if (i > 0) sb.Append('-');
            sb.Append(ShortCode(buttons[i]));
        }
        return sb.ToString();
    }
}
