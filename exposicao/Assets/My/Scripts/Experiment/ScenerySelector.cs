using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Seletor de cenario do lobby, no lugar onde antes ficava o do visualizador
/// de espectro.
///
/// As opcoes sao escritas aqui, a partir de <see cref="SceneryChoice.Labels"/>,
/// para que a lista e o enum nunca saiam de ordem. O On Value Changed do
/// Dropdown chama <see cref="SetScenery"/>.
/// </summary>
[RequireComponent(typeof(TMP_Dropdown))]
public class ScenerySelector : MonoBehaviour
{
    private TMP_Dropdown _dropdown;

    private void Awake()
    {
        _dropdown = GetComponent<TMP_Dropdown>();
        _dropdown.ClearOptions();
        _dropdown.AddOptions(new List<string>(SceneryChoice.Labels));
    }

    private void OnEnable()
    {
        // O lobby e desligado durante cada condicao e religado na volta; a
        // lista precisa mostrar a escolha em vigor, e nao a primeira opcao.
        if (_dropdown != null) _dropdown.SetValueWithoutNotify((int)SceneryChoice.Current);
    }

    /// <summary>Chamado pelo On Value Changed do Dropdown.</summary>
    public void SetScenery(int index)
    {
        SceneryChoice.Set(index);
    }
}
