using System.Collections;
using TMPro;
using UnityEngine;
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

        bool hasCheckpoint = continueFromCheckpoint != null;
        screen = BuildScreen("GameOverScreen", new Color(0.12f, 0.0f, 0.03f, 0.93f));
        float h = hasCheckpoint ? 900f : 780f;
        var win = UIStyle.AddWindow(screen.transform, "Ventana", new Vector2(0.5f, 0.5f), Vector2.zero,
                                    new Vector2(1180f, h), UIStyle.Red, "BUILD OUTPUT  —  ERROR");

        float top = h * 0.5f;
        var title = UIStyle.AddText(win, "Titulo", "COMPILACIÓN FALLIDA", 92, UIStyle.Red,
                                    TextAlignmentOptions.Center, true, 6f);
        UIStyle.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, top - 170f), new Vector2(1100, 120));
        UIStyle.AddGlow(title, new Color(1f, 0.1f, 0.2f, 1f), 0.22f);

        // caja de error estilo consola, con barra roja a la izquierda
        var box = UIStyle.AddImage(win, "CajaError", UIStyle.RoundFill, new Color(0f, 0f, 0f, 0.45f));
        UIStyle.Place(box.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, top - 300f), new Vector2(1040, 150));
        var bar = UIStyle.AddImage(box.transform, "Barra", UIStyle.RoundFill, UIStyle.Red);
        bar.rectTransform.anchorMin = new Vector2(0, 0); bar.rectTransform.anchorMax = new Vector2(0, 1);
        bar.rectTransform.pivot = new Vector2(0, 0.5f);
        bar.rectTransform.anchoredPosition = new Vector2(8, 0);
        bar.rectTransform.sizeDelta = new Vector2(8, -24);
        var err = UIStyle.AddText(box.transform, "Error", "<color=#FF4757>error CS0001:</color> " + reason, 38,
                                  UIStyle.Text, TextAlignmentOptions.MidlineLeft, false, 0f);
        UIStyle.Stretch(err.rectTransform);
        err.rectTransform.offsetMin = new Vector2(40, 8); err.rectTransform.offsetMax = new Vector2(-24, -8);
        err.fontSize = 38;
        err.enableAutoSizing = true; err.fontSizeMin = 26; err.fontSizeMax = 38;

        var sum = UIStyle.AddText(win, "Resumen", "Build failed  ·  1 error(s)  ·  0 warning(s)", 28, UIStyle.TextDim,
                                  TextAlignmentOptions.Center, false, 2f);
        UIStyle.Place(sum.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, top - 410f), new Vector2(1000, 50));

        Button first;
        Vector2 size = new Vector2(760, 96);
        float y0 = top - 520f, step = 118f;
        if (hasCheckpoint)
        {
            first = UIStyle.AddButton(win, "Continuar desde el checkpoint", new Vector2(0.5f, 0.5f), new Vector2(0, y0), size, UIStyle.Cyan, () =>
            {
                AudioManager.Play("click");
                HideScreen();
                continueFromCheckpoint();
            });
            UIStyle.AddButton(win, "Reiniciar nivel", new Vector2(0.5f, 0.5f), new Vector2(0, y0 - step), size, UIStyle.Gold, () => { AudioManager.Play("click"); ReloadCurrent(); });
            UIStyle.AddButton(win, "Menú principal", new Vector2(0.5f, 0.5f), new Vector2(0, y0 - step * 2f), size, UIStyle.Magenta, () => { AudioManager.Play("click"); GoToMenu(); });
        }
        else
        {
            first = UIStyle.AddButton(win, "Reintentar", new Vector2(0.5f, 0.5f), new Vector2(0, y0), size, UIStyle.Cyan, () => { AudioManager.Play("click"); ReloadCurrent(); });
            UIStyle.AddButton(win, "Menú principal", new Vector2(0.5f, 0.5f), new Vector2(0, y0 - step), size, UIStyle.Magenta, () => { AudioManager.Play("click"); GoToMenu(); });
        }
        UIStyle.FadeIn(win.gameObject);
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
    /// <summary>Pantalla entre niveles: resumen del nivel, botón "Siguiente nivel" y "Menú principal".</summary>
    public static void ShowLevelComplete(string nextScene)
    {
        if (IsEnded) return;
        IsEnded = true;
        Time.timeScale = 0f;
        AudioManager.Play("victory");

        screen = BuildScreen("LevelCompleteScreen", new Color(0.01f, 0.06f, 0.07f, 0.94f));
        var win = UIStyle.AddWindow(screen.transform, "Ventana", new Vector2(0.5f, 0.5f), Vector2.zero,
                                    new Vector2(1180f, 800f), UIStyle.Green, "BUILD OUTPUT  —  OK");

        var title = UIStyle.AddText(win, "Titulo", "NIVEL COMPLETADO", 92, UIStyle.Green, TextAlignmentOptions.Center, true, 6f);
        UIStyle.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(1100, 120));
        UIStyle.AddGlow(title, new Color(0.1f, 0.8f, 0.35f, 1f), 0.2f);

        var sub = UIStyle.AddText(win, "Sub", "Módulo compilado sin errores.\nSiguiente: <color=#4DE6FF>El Servidor Corrupto</color>", 36,
                                  UIStyle.Text, TextAlignmentOptions.Center, false, 1f);
        UIStyle.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1000, 110));

        AddStatsRow(win, new Vector2(0, 20));

        var next = UIStyle.AddButton(win, "Siguiente nivel", new Vector2(0.5f, 0.5f), new Vector2(0, -130), new Vector2(760, 96), UIStyle.Green, () =>
        {
            AudioManager.Play("click");
            HideScreen();
            Time.timeScale = 1f;
            LoadScene(nextScene);
        });
        UIStyle.AddButton(win, "Menú principal", new Vector2(0.5f, 0.5f), new Vector2(0, -250), new Vector2(760, 96), UIStyle.Magenta, () => { AudioManager.Play("click"); GoToMenu(); });
        UIStyle.FadeIn(win.gameObject);
        Select(next);
    }

    // ---------------------------------------------------------------- VICTORIA
    public static void ShowVictory()
    {
        if (IsEnded) return;
        IsEnded = true;
        Time.timeScale = 0f;
        AudioManager.Play("victory");

        screen = BuildScreen("VictoryScreen", new Color(0.01f, 0.05f, 0.08f, 0.96f));
        var win = UIStyle.AddWindow(screen.transform, "Ventana", new Vector2(0.5f, 0.5f), Vector2.zero,
                                    new Vector2(1280f, 960f), UIStyle.Green, "BUILD COMPLETED SUCCESSFULLY  ✔");

        var title = UIStyle.AddText(win, "Titulo", "BUILD COMPLETED SUCCESSFULLY", 66, UIStyle.Green, TextAlignmentOptions.Center, true, 4f);
        UIStyle.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 345), new Vector2(1200, 100));
        UIStyle.AddGlow(title, new Color(0.1f, 0.8f, 0.35f, 1f), 0.2f);

        var sub = UIStyle.AddText(win, "Sub", "11:59 p. m.  —  Proyecto entregado a tiempo.", 34, UIStyle.Gold,
                                  TextAlignmentOptions.Center, false, 1f);
        UIStyle.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 265), new Vector2(1100, 60));

        var sep = UIStyle.AddImage(win, "Separador", UIStyle.White, new Color(UIStyle.Green.r, UIStyle.Green.g, UIStyle.Green.b, 0.35f), false);
        UIStyle.Place(sep.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 215), new Vector2(900, 3));

        var game = UIStyle.AddText(win, "Juego", "CÓDIGO PERDIDO", 72, UIStyle.Cyan, TextAlignmentOptions.Center, true, 8f);
        UIStyle.Place(game.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(1100, 100));
        UIStyle.AddGlow(game, new Color(0.0f, 0.5f, 0.8f, 1f), 0.18f);

        string credits =
            "<size=28><color=#8C9EC7>DISEÑO, HISTORIA Y PROGRAMACIÓN</color></size>\n" +
            "<size=44><color=#FFD966>" + CreditsAuthor + "</color></size>\n\n" +
            "<size=28><color=#8C9EC7>HECHO CON</color></size>\n" +
            "<size=44><color=#E6F0FF>Unity</color></size>";
        var cr = UIStyle.AddText(win, "Creditos", credits, 40, UIStyle.Text, TextAlignmentOptions.Center, false, 2f);
        UIStyle.Place(cr.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -35), new Vector2(1100, 250));

        AddStatsRow(win, new Vector2(0, -215));

        var thanks = UIStyle.AddText(win, "Gracias", "Gracias por jugar", 34, UIStyle.TextDim, TextAlignmentOptions.Center, false, 4f);
        UIStyle.Place(thanks.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -298), new Vector2(900, 50));

        var menu = UIStyle.AddButton(win, "Menú principal", new Vector2(0.5f, 0.5f), new Vector2(0, -375), new Vector2(760, 96), UIStyle.Cyan, () => { AudioManager.Play("click"); GoToMenu(); });
        UIStyle.FadeIn(win.gameObject);
        Select(menu);
    }

    /// <summary>Fila con fragmentos, monedas y tiempo restante (si existen en la escena).</summary>
    private static void AddStatsRow(RectTransform parent, Vector2 pos)
    {
        var gm = GameManager.Instance;
        var lt = LevelTimer.Instance;
        if (gm == null && lt == null) return;

        var chips = new System.Collections.Generic.List<(string label, string value, Color c)>();
        if (gm != null)
        {
            chips.Add(("FRAGMENTOS", gm.Fragments + "/" + gm.FragmentsRequired, UIStyle.Cyan));
            chips.Add(("MONEDAS", gm.Coins.ToString(), UIStyle.Gold));
        }
        if (lt != null)
        {
            int secs = Mathf.Max(0, Mathf.FloorToInt(lt.Remaining));
            chips.Add(("TIEMPO RESTANTE", (secs / 60).ToString("00") + ":" + (secs % 60).ToString("00"), UIStyle.Green));
        }

        float w = 300f, gap = 24f;
        float total = chips.Count * w + (chips.Count - 1) * gap;
        for (int i = 0; i < chips.Count; i++)
        {
            float x = -total * 0.5f + w * 0.5f + i * (w + gap) + pos.x;
            var chip = UIStyle.AddImage(parent, "Stat_" + chips[i].label, UIStyle.RoundFill, new Color(0f, 0f, 0f, 0.35f));
            UIStyle.Place(chip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, pos.y), new Vector2(w, 110));
            var ring = UIStyle.AddImage(chip.transform, "Borde", UIStyle.RoundRing, new Color(chips[i].c.r, chips[i].c.g, chips[i].c.b, 0.5f));
            UIStyle.Stretch(ring.rectTransform);
            var l = UIStyle.AddText(chip.transform, "Etiqueta", chips[i].label, 22, UIStyle.TextDim, TextAlignmentOptions.Center, false, 3f);
            UIStyle.Place(l.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -26), new Vector2(w - 20, 30));
            var v = UIStyle.AddText(chip.transform, "Valor", chips[i].value, 48, chips[i].c, TextAlignmentOptions.Center, true, 2f);
            UIStyle.Place(v.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -14), new Vector2(w - 20, 64));
        }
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
        UIStyle.AddScreenFX(root.transform);
        return root;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private static void Select(Button b)
    {
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(b.gameObject);
    }
}
