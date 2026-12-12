using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Menú principal: Jugar, Instrucciones y Salir.
/// Ponlo en un objeto vacío de la escena MenuPrincipal (por ejemplo "MenuManager").
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Escena del juego (el nombre debe coincidir EXACTO)")]
    [SerializeField] private string gameSceneName = "Nivel1";

    [Header("Paneles")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject instructionsPanel;

    private void Start()
    {
        Time.timeScale = 1f;   // por si venimos de una pausa
        ShowMenu();
    }

    // --- Botones (se enlazan en el OnClick de cada botón) ---

    public void Play()
    {
        AudioManager.Play("click");
        Time.timeScale = 1f;
        // Intro en la habitación y luego el nivel 1
        Cutscene.PlayIntro(() => SceneManager.LoadScene(gameSceneName));
    }

    public void ShowInstructions()
    {
        AudioManager.Play("click");
        menuPanel.SetActive(false);
        instructionsPanel.SetActive(true);
    }

    public void ShowMenu()
    {
        if (instructionsPanel.activeSelf) AudioManager.Play("click");   // al volver desde Instrucciones
        instructionsPanel.SetActive(false);
        menuPanel.SetActive(true);
    }

    public void Quit()
    {
        AudioManager.Play("click");
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // en el editor solo detiene el Play
#else
        Application.Quit();
#endif
    }
}
