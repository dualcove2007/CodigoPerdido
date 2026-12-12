using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pantallas de "Compilación fallida" (Game Over) y "Build completed successfully" (Victoria),
/// y transiciones entre escenas con fundido. Todo se construye por código: NO hay que armar
/// nada en la escena.
///
///   GameFlow.ShowGameOver("motivo");   GameFlow.ShowVictory();   GameFlow.LoadScene("Nivel2");
/// </summary>
public static class GameFlow
{
    // ====== EDITA ESTO ======
    public const string CreditsAuthor = "Duvan Alexander Contreras Vera";
    public const string MainMenuScene = "MenuPrincipal";
    // ========================

    public static bool IsEnded { get; private set; }

    private static GameObject screen;
    private static GameFlowRunner runner;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        IsEnded = false; screen = null; runner = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene s, LoadSceneMode m)
    {
        IsEnded = false; screen = null; runner = null;
    }

    private static GameFlowRunner Runner()
    {
        if (runner == null)
        {
            var go = new GameObject("GameFlowRunner");
            runner = go.AddComponent<GameFlowRunner>();
        }
        return runner;
    }

    // ---------------------------------------------------------------- GAME OVER
    /// <summary>
    /// 'continueFromCheckpoint': si no es null, aparece el botón "Continuar desde el checkpoint"
    /// (conserva monedas, fragmentos y tiempo). "Reiniciar nivel" empieza el nivel desde cero.
    /// </summary>
    public static void ShowGameOver(string reason, System.Action continueFromCheckpoint = null)
    {
        if (IsEnded) return;
        IsEnded = true;
        Time.timeScale = 0f;
        AudioManager.Play("gameover");

        screen = BuildScreen("GameOverScreen", new Color(0.09f, 0f, 0.03f, 0.94f));
        AddText(screen.transform, "Compilación fallida", 100, new Color(1f, 0.28f, 0.34f), new Vector2(0.5f, 0.74f), 1400, 150, true);
        AddText(screen.transform, "error CS0001: " + reason, 40, new Color(1f, 0.85f, 0.85f), new Vector2(0.5f, 0.60f), 1600, 90, false);
        AddText(screen.transform, "Build failed - 1 error(s), 0 warning(s)", 30, new Color(0.7f, 0.6f, 0.7f), new Vector2(0.5f, 0.52f), 1400, 60, false);

        Button first;
        if (continueFromCheckpoint != null)
        {
            first = AddButton(screen.transform, "Continuar desde el checkpoint", new Vector2(0.5f, 0.38f), () =>
            {
                AudioManager.Play("click");
                HideScreen();
                continueFromCheckpoint();
            });
            AddButton(screen.transform, "Reiniciar nivel", new Vector2(0.5f, 0.26f), () => { AudioManager.Play("click"); ReloadCurrent(); });
            AddButton(screen.transform, "Menú principal", new Vector2(0.5f, 0.14f), () => { AudioManager.Play("click"); GoToMenu(); });
        }
        else
        {
            first = AddButton(screen.transform, "Reintentar", new Vector2(0.5f, 0.36f), () => { AudioManager.Play("click"); ReloadCurrent(); });
            AddButton(screen.transform, "Menú principal", new Vector2(0.5f, 0.23f), () => { AudioManager.Play("click"); GoToMenu(); });
        }
        Select(first);
    }

    /// <summary>Cierra la pantalla de Game Over y reanuda el juego (sin recargar la escena).</summary>
    private static void HideScreen()
    {
        if (screen != null) Object.Destroy(screen);
        screen = null;
        IsEnded = false;
        Time.timeScale = 1f;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    // ---------------------------------------------------------------- NIVEL COMPLETADO
    /// <summary>Pantalla entre niveles: botón "Siguiente nivel" y "Menú principal".</summary>
    public static void ShowLevelComplete(string nextScene)
    {
        if (IsEnded) return;
        IsEnded = true;
        Time.timeScale = 0f;
        AudioManager.Play("victory");

        screen = BuildScreen("LevelCompleteScreen", new Color(0.02f, 0.06f, 0.10f, 0.95f));
        AddText(screen.transform, "Nivel completado", 90, new Color(0.35f, 1f, 0.55f), new Vector2(0.5f, 0.70f), 1500, 140, true);
        AddText(screen.transform, "Módulo compilado sin errores. Siguiente: El Servidor Corrupto.", 36, new Color(0.85f, 0.95f, 1f), new Vector2(0.5f, 0.58f), 1600, 70, false);

        var next = AddButton(screen.transform, "Siguiente nivel", new Vector2(0.5f, 0.40f), () =>
        {
            AudioManager.Play("click");
            HideScreen();
            Time.timeScale = 1f;
            LoadScene(nextScene);
        });
        AddButton(screen.transform, "Menú principal", new Vector2(0.5f, 0.27f), () => { AudioManager.Play("click"); GoToMenu(); });
        Select(next);
    }

    // ---------------------------------------------------------------- VICTORIA
    public static void ShowVictory()
    {
        if (IsEnded) return;
        IsEnded = true;
        Time.timeScale = 0f;
        AudioManager.Play("victory");

        screen = BuildScreen("VictoryScreen", new Color(0.02f, 0.06f, 0.10f, 0.95f));
        AddText(screen.transform, "Build completed successfully", 84, new Color(0.35f, 1f, 0.55f), new Vector2(0.5f, 0.82f), 1700, 130, true);
        AddText(screen.transform, "11:59 p. m. — Proyecto entregado a tiempo.", 38, new Color(0.85f, 0.95f, 1f), new Vector2(0.5f, 0.70f), 1600, 70, false);

        string credits =
            "CÓDIGO PERDIDO\n\n" +
            "Diseño, historia y programación\n" + CreditsAuthor + "\n\n" +
            "Hecho con Unity\n\n" +
            "Gracias por jugar";
        AddText(screen.transform, credits, 40, new Color(1f, 0.95f, 0.8f), new Vector2(0.5f, 0.45f), 1400, 420, false);

        var menu = AddButton(screen.transform, "Menú principal", new Vector2(0.5f, 0.12f), () => { AudioManager.Play("click"); GoToMenu(); });
        Select(menu);
    }

    // ---------------------------------------------------------------- ESCENAS
    public static void ReloadCurrent()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public static void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuScene);
    }

    /// <summary>Carga una escena con un fundido a negro.</summary>
    public static void LoadScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"[GameFlow] La escena '{sceneName}' no está en Build Profiles / Build Settings.");
            return;
        }
        Runner().StartCoroutine(FadeAndLoad(sceneName));
    }

    private static IEnumerator FadeAndLoad(string sceneName)
    {
        var root = new GameObject("Fade");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var imgGo = new GameObject("Black");
        imgGo.transform.SetParent(root.transform, false);
        var img = imgGo.AddComponent<Image>();
        img.color = new Color(0, 0, 0, 0);
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;

        float t = 0f;
        while (t < 0.6f)
        {
            t += Time.unscaledDeltaTime;
            img.color = new Color(0, 0, 0, Mathf.Clamp01(t / 0.6f));
            yield return null;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    // ---------------------------------------------------------------- UI por código
    private static GameObject BuildScreen(string name, Color bg)
    {
        EnsureEventSystem();

        var root = new GameObject(name);
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        var bgGo = new GameObject("Fondo");
        bgGo.transform.SetParent(root.transform, false);
        var img = bgGo.AddComponent<Image>();
        img.color = bg;
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        return root;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private static void AddText(Transform parent, string text, float size, Color color, Vector2 anchor, float w, float h, bool bold)
    {
        var go = new GameObject("Texto");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        if (bold) t.fontStyle = FontStyles.Bold;
        var rt = t.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = Vector2.zero;
    }

    private static Button AddButton(Transform parent, string label, Vector2 anchor, UnityAction onClick)
    {
        var go = new GameObject("Boton_" + label);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.16f, 0.12f, 0.30f, 1f);
        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.normalColor = new Color(0.16f, 0.12f, 0.30f, 1f);
        colors.highlightedColor = new Color(0.35f, 0.25f, 0.65f, 1f);
        colors.selectedColor = new Color(0.35f, 0.25f, 0.65f, 1f);
        colors.pressedColor = new Color(0.55f, 0.40f, 0.90f, 1f);
        btn.colors = colors;
        btn.onClick.AddListener(onClick);
        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.sizeDelta = new Vector2(860, 100);
        rt.anchoredPosition = Vector2.zero;

        var tgo = new GameObject("Texto");
        tgo.transform.SetParent(go.transform, false);
        var t = tgo.AddComponent<TextMeshProUGUI>();
        t.text = label;
        t.fontSize = 46;
        t.alignment = TextAlignmentOptions.Center;
        t.color = Color.white;
        t.raycastTarget = false;
        var trt = t.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
        return btn;
    }

    private static void Select(Button b)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
    }
}
