using System.Collections;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class WristMenuManager : MonoBehaviour
{
    /// <summary>
    /// Atalho do lobby: devolve os paineis movidos com a mao livre as
    /// posicoes originais. Substitui o antigo "Silenciar jogo".
    /// </summary>
    public void ResetMenus()
    {
        OppositeHandGrab.ResetPanels();
    }

    public static bool IsMenuOpen = false;

    /// <summary>
    /// Desliga o menu por completo: o botao Menu deixa de abrir o menu e de
    /// pausar a partida. Usado na versao de exposicao.
    /// </summary>
    public static bool Disabled = false;

    [Header("Inputs")]
    public InputActionReference toggleMenuButton;
    public InputActionReference shortcutAction1;
    public InputActionReference shortcutAction2;

    [Header("Referencias")]
    public Transform targetHand;
    public Transform headCamera;
    public GameObject pauseOverlay;

    [Header("Estados do Jogo")]
    public GameObject lobbyObject;
    public GameObject inGameObject;
    public GameObject deadObject;

    [Header("UI")]
    public GameObject menuCanvas;
    public GameObject lobbyPanel;
    public GameObject inGamePanel;
    public GameObject deadPanel;

    [Header("Visuais")]
    public Vector3 positionOffset = new Vector3(0, 0.1f, 0);
    public float smoothSpeed = 15f;

    [Space(10)]
    [Header("Eventos: LOBBY")]
    public UnityEvent onLobbyAction1;
    public UnityEvent onLobbyAction2;

    [Header("Eventos: IN-GAME")]
    public UnityEvent onInGameAction1;
    public UnityEvent onInGameAction2;

    [Header("Eventos: MORTO")]
    public UnityEvent onDeadAction1;
    public UnityEvent onDeadAction2;

    private void Awake()
    {
        IsMenuOpen = false;
        if (menuCanvas) menuCanvas.SetActive(false);
    }

    private void OnEnable()
    {
        if (toggleMenuButton)
        {
            toggleMenuButton.action.Enable();
            toggleMenuButton.action.performed += OnToggleMenu;
        }
        if (shortcutAction1) shortcutAction1.action.Enable();
        if (shortcutAction2) shortcutAction2.action.Enable();
    }

    private void OnDisable()
    {
        if (toggleMenuButton) toggleMenuButton.action.performed -= OnToggleMenu;
    }

    private void Update()
    {
        FollowHand();
        if (IsMenuOpen)
        {
            CheckShortcuts();
        }
    }

    public void CloseMenu()
    {
        IsMenuOpen = false;
        if (menuCanvas) menuCanvas.SetActive(false);
        if (pauseOverlay) pauseOverlay.SetActive(false);
    }

    private void FollowHand()
    {
        if (targetHand == null || headCamera == null) return;
        Vector3 targetPos = targetHand.TransformPoint(positionOffset);
        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * smoothSpeed);
        Vector3 directionToHead = transform.position - headCamera.position;
        directionToHead.y = 0;
        if (directionToHead != Vector3.zero)
        {
            Quaternion targetRot = Quaternion.LookRotation(directionToHead);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * smoothSpeed);
        }
    }

    private void OnToggleMenu(InputAction.CallbackContext context)
    {
        if (Disabled) return;
        IsMenuOpen = !IsMenuOpen;
        if (menuCanvas) menuCanvas.SetActive(IsMenuOpen);
        if (pauseOverlay)
        {
            if (IsMenuOpen && inGameObject != null && inGameObject.activeSelf) pauseOverlay.SetActive(true);
            else pauseOverlay.SetActive(false);
        }
        ServeManager activeManager = FindFirstObjectByType<ServeManager>();
        if (activeManager != null)
        {
            if (IsMenuOpen) activeManager.PauseGame();
            else activeManager.ResumeGame();
        }
        if (IsMenuOpen)
        {
            if (targetHand != null) transform.position = targetHand.TransformPoint(positionOffset);
            UpdateContextContent();
        }
    }

    private void UpdateContextContent()
    {
        if (lobbyPanel) lobbyPanel.SetActive(false);
        if (inGamePanel) inGamePanel.SetActive(false);
        if (deadPanel) deadPanel.SetActive(false);

        if (lobbyObject != null && lobbyObject.activeSelf)
        {
            if (lobbyPanel) lobbyPanel.SetActive(true);
        }
        else if (deadObject != null && deadObject.activeSelf)
        {
            if (deadPanel) deadPanel.SetActive(true);
        }
        else if (inGameObject != null && inGameObject.activeSelf)
        {
            if (inGamePanel) inGamePanel.SetActive(true);
        }
    }

    private void CheckShortcuts()
    {
        if (shortcutAction1 != null && shortcutAction1.action.WasPressedThisFrame())
        {
            if (lobbyObject != null && lobbyObject.activeSelf)
            {
                onLobbyAction1.Invoke();
            }
            else if (inGameObject != null && inGameObject.activeSelf)
            {
                onInGameAction1.Invoke();
            }
            else if (deadObject != null && deadObject.activeSelf)
            {
                onDeadAction1.Invoke();
            }
        }

        if (shortcutAction2 != null && shortcutAction2.action.WasPressedThisFrame())
        {
            if (lobbyObject != null && lobbyObject.activeSelf)
            {
                onLobbyAction2.Invoke();
            }
            if (inGameObject != null && inGameObject.activeSelf)
            {
                onInGameAction2.Invoke();
            }
            else if (deadObject != null && deadObject.activeSelf)
            {
                onDeadAction2.Invoke();
            }
        }
    }
    public void QuitGame()
    {
        UnityEngine.Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void RestartObjectSequence(GameObject objToRestart)
    {
        StartCoroutine(RestartRoutine(objToRestart));
    }

    public void ToggleMute()
    {
        // Suspenso durante o experimento: silenciar a trilha no meio da
        // exposicao mudaria o estimulo sem deixar registro.
        if (ExperimentMode.HasCondition) return;

        if (AudioListener.volume > 0)
        {
            _volumeBeforeMute = AudioListener.volume;
            AudioListener.volume = 0f;
        }
        else
        {
            // Antes isto voltava sempre para 1, descartando o valor escolhido.
            AudioListener.volume = _volumeBeforeMute > 0f ? _volumeBeforeMute : 1f;
        }
    }

    private float _volumeBeforeMute = 1f;

    private IEnumerator RestartRoutine(GameObject obj)
    {
        if (obj != null)
        {
            obj.SetActive(false);
            yield return null;
            obj.SetActive(true);
        }
    }
}