using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

/// <summary>
/// Menú de pausa: Esc (o Start del mando) abre/cierra. Opciones: Continuar y Volver al menú principal.
/// IMPORTANTE: ponlo en un objeto que SIEMPRE esté activo (por ejemplo "PauseManager"),
/// NO en el panel de pausa, porque ese panel está apagado mientras juegas.
/// </summary>
public class PauseMenu : MonoBehaviour
{

    private void ClearSelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }
    [SerializeField] private GameObject pausePanel;
    [Header("Escena del menú (el nombre debe coincidir EXACTO)")]
    [SerializeField] private string mainMenuSceneName = "MenuPrincipal";

    public static bool IsPaused { get; private set; }

    private InputAction pauseAction;

    private void Awake()
    {
        pauseAction = new InputAction("Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Gamepad>/start");
    }

    private void OnEnable()
    {
        pauseAction.performed += OnPausePressed;
        pauseAction.Enable();
    }

    private void OnDisable()
    {
        pauseAction.performed -= OnPausePressed;
        pauseAction.Disable();
    }

    private void Start()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
    }

    private void OnPausePressed(InputAction.CallbackContext ctx)
    {
        if (GameFlow.IsEnded) return;   // no se puede pausar en Game Over / Victoria
        if (IsPaused) Resume();
        else Pause();
    }

    // --- Botones ---

    public void Pause()
    {
        AudioManager.Play("pause");
        ClearSelection();
        IsPaused = true;
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        AudioManager.Play("resume");
        ClearSelection();
        IsPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
    }

    public void Restart()
    {
        AudioManager.Play("click");
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        AudioManager.Play("click");
        IsPaused = false;
        Time.timeScale = 1f;   // si no, el menú principal quedaría congelado
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
