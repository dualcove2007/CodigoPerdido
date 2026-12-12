using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Escenas con imagen de fondo y texto que se escribe letra por letra (intro y final en la habitación).
/// Todo se construye por código: no hay que poner nada en la escena.
///   Cutscene.PlayIntro(() => cargar nivel);   Cutscene.PlayEnding(() => créditos);
/// Avanzar: Espacio / Enter / clic / toque. El botón "Saltar" termina la escena.
/// Las imágenes están en Assets/Resources/Cutscenes/ (room_intro, room_glitch, room_final).
/// </summary>
public class Cutscene : MonoBehaviour
{
    public class Panel
    {
        public string image;
        public string sound;      // efecto al mostrar el panel (opcional)
        public string[] lines;
        public Panel(string image, string sound, params string[] lines) { this.image = image; this.sound = sound; this.lines = lines; }
    }

    private static bool playing;

    // ------------------------------------------------------------ guiones
    public static void PlayIntro(Action onDone)
    {
        Play(new[]
        {
            new Panel("room_intro", null,
                "11:32 p. m. Mi habitación.",
                "El proyecto final de videojuegos se entrega a las 11:59 p. m. Solo me falta compilarlo... y por fin dormir.",
                "Un último vistazo al código. Todo se ve bien."),
            new Panel("room_glitch", "glitch",
                "¿Qué...? La pantalla... ¡algo se está comiendo mi código!",
                "EL NULL: Tu código ya no te pertenece. Ahora soy el vacío, y tú vas a ser parte de él.",
                "Una luz me jala hacia el monitor... ¡Estoy dentro de mi propio juego!",
                "Tengo hasta las 11:59 p. m. Debo recuperar los fragmentos del Código Perdido y vencer a El Null."),
        }, onDone);
    }

    public static void PlayEnding(Action onDone)
    {
        Play(new[]
        {
            new Panel("room_glitch", "boss_explosion",
                "El Null se deshace en una lluvia de píxeles. El código vuelve a su lugar, línea por línea."),
            new Panel("room_final", "portal",
                "Abro los ojos. Estoy de vuelta en mi habitación, frente al monitor.",
                "En la consola, la compilación termina. El reloj marca las 11:59 p. m.",
                "Lo logré. Proyecto entregado a tiempo."),
        }, onDone);
    }

    // ------------------------------------------------------------ construcción
    public static void Play(Panel[] panels, Action onDone)
    {
        if (playing) return;
        playing = true;
        Time.timeScale = 1f;

        var root = new GameObject("Cutscene");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();

        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        var c = root.AddComponent<Cutscene>();
        c.panels = panels;
        c.onDone = onDone;
        c.Build();
    }

    private Panel[] panels;
    private Action onDone;
    private RawImage picture;
    private Image fade;
    private TextMeshProUGUI text;
    private TextMeshProUGUI hint;
    private bool skip;
    private bool typing;
    private bool finishTyping;

    private void Build()
    {
        var picGo = new GameObject("Imagen");
        picGo.transform.SetParent(transform, false);
        picture = picGo.AddComponent<RawImage>();
        picture.color = Color.black;
        Stretch(picture.rectTransform);
        picture.raycastTarget = false;

        // caja de texto
        var box = new GameObject("CajaTexto");
        box.transform.SetParent(transform, false);
        var boxImg = box.AddComponent<Image>();
        boxImg.color = new Color(0.04f, 0.02f, 0.10f, 0.88f);
        boxImg.raycastTarget = false;
        var brt = boxImg.rectTransform;
        brt.anchorMin = new Vector2(0.5f, 0f); brt.anchorMax = new Vector2(0.5f, 0f);
        brt.pivot = new Vector2(0.5f, 0f);
        brt.sizeDelta = new Vector2(1700, 170);
        brt.anchoredPosition = new Vector2(0, 30);

        var tgo = new GameObject("Texto");
        tgo.transform.SetParent(box.transform, false);
        text = tgo.AddComponent<TextMeshProUGUI>();
        text.fontSize = 40;
        text.color = new Color(0.95f, 0.95f, 1f);
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;
        var trt = text.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(40, 30); trt.offsetMax = new Vector2(-40, -18);

        var hgo = new GameObject("Pista");
        hgo.transform.SetParent(box.transform, false);
        hint = hgo.AddComponent<TextMeshProUGUI>();
        hint.text = "Espacio / clic / toque para continuar";
        hint.fontSize = 28;
        hint.color = new Color(0.6f, 0.8f, 1f, 0.9f);
        hint.alignment = TextAlignmentOptions.BottomRight;
        hint.raycastTarget = false;
        var hrt = hint.rectTransform;
        hrt.anchorMin = Vector2.zero; hrt.anchorMax = Vector2.one;
        hrt.offsetMin = new Vector2(40, 12); hrt.offsetMax = new Vector2(-40, -12);
        hint.gameObject.SetActive(false);

        // botón saltar
        var sgo = new GameObject("BotonSaltar");
        sgo.transform.SetParent(transform, false);
        var simg = sgo.AddComponent<Image>();
        simg.color = new Color(0.12f, 0.08f, 0.25f, 0.85f);
        var sbtn = sgo.AddComponent<Button>();
        sbtn.onClick.AddListener(() => { skip = true; AudioManager.Play("click"); });
        var srt = simg.rectTransform;
        srt.anchorMin = srt.anchorMax = new Vector2(1f, 1f);
        srt.pivot = new Vector2(1f, 1f);
        srt.sizeDelta = new Vector2(260, 80);
        srt.anchoredPosition = new Vector2(-40, -40);
        var sl = new GameObject("Texto");
        sl.transform.SetParent(sgo.transform, false);
        var st = sl.AddComponent<TextMeshProUGUI>();
        st.text = "Saltar";
        st.fontSize = 34;
        st.alignment = TextAlignmentOptions.Center;
        st.raycastTarget = false;
        Stretch(st.rectTransform);

        // fundido negro encima de todo
        var fgo = new GameObject("Fundido");
        fgo.transform.SetParent(transform, false);
        fade = fgo.AddComponent<Image>();
        fade.color = Color.black;
        fade.raycastTarget = false;
        Stretch(fade.rectTransform);
        fgo.transform.SetSiblingIndex(2);   // debajo del botón y de la caja? -> se reordena abajo
        fgo.transform.SetAsLastSibling();

        StartCoroutine(Run());
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    // ------------------------------------------------------------ reproducción
    private IEnumerator Run()
    {
        yield return Fade(1f, 1f, 0f);

        foreach (Panel p in panels)
        {
            if (skip) break;
            Texture2D tex = Resources.Load<Texture2D>("Cutscenes/" + p.image);
            if (tex != null) { tex.filterMode = FilterMode.Point; picture.texture = tex; picture.color = Color.white; }
            else picture.color = Color.black;
            if (!string.IsNullOrEmpty(p.sound)) AudioManager.Play(p.sound);
            text.text = "";
            yield return Fade(0.4f, 1f, 0f);

            foreach (string line in p.lines)
            {
                if (skip) break;
                yield return TypeLine(line);
                hint.gameObject.SetActive(!skip);
                yield return WaitForAdvance();
                hint.gameObject.SetActive(false);
            }
            if (!skip) yield return Fade(0.35f, 0f, 1f);
        }

        yield return Fade(0.35f, fade.color.a, 1f);
        playing = false;
        Destroy(gameObject);
        onDone?.Invoke();
    }

    private IEnumerator TypeLine(string line)
    {
        text.text = line;
        text.maxVisibleCharacters = 0;
        typing = true;
        finishTyping = false;
        float t = 0f;
        int shown = 0;
        while (shown < line.Length && !finishTyping && !skip)
        {
            t += Time.unscaledDeltaTime * 55f;
            int target = Mathf.Min(line.Length, Mathf.FloorToInt(t));
            if (target > shown)
            {
                if (target % 3 == 0) AudioManager.Play("blip", 0.25f, 1.3f);
                shown = target;
                text.maxVisibleCharacters = shown;
            }
            if (Pressed()) finishTyping = true;
            yield return null;
        }
        text.maxVisibleCharacters = int.MaxValue;
        typing = false;
        yield return null;   // evita que el mismo clic cuente como "avanzar"
    }

    private IEnumerator WaitForAdvance()
    {
        while (!skip && !Pressed()) yield return null;
    }

    private static bool Pressed()
    {
        var k = Keyboard.current;
        if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame)) return true;
        var m = Mouse.current;
        if (m != null && m.leftButton.wasPressedThisFrame) return true;
        var ts = Touchscreen.current;
        if (ts != null && ts.primaryTouch.press.wasPressedThisFrame) return true;
        var g = Gamepad.current;
        return g != null && g.buttonSouth.wasPressedThisFrame;
    }

    private IEnumerator Fade(float duration, float from, float to)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            Color c = fade.color; c.a = Mathf.Lerp(from, to, t / duration);
            fade.color = c;
            yield return null;
        }
        Color e = fade.color; e.a = to; fade.color = e;
    }
}
