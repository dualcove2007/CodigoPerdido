using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Controles táctiles para celular: flechas izquierda/derecha, botón de salto y botón E (interactuar / avanzar diálogos).
/// Se crea solo en las escenas de nivel (nombre que empiece por "Nivel") cuando el dispositivo es móvil
/// o tiene pantalla táctil. En el editor, F2 los muestra/oculta para probar con el mouse.
/// El botón E simula la tecla E con un teclado virtual, así funciona con NPC, palancas y diálogos sin tocar otros scripts.
/// El botón de pausa ya es el del HUD.
/// </summary>
public class TouchControls : MonoBehaviour
{
    private static bool forceShow;
    private static Keyboard virtualKeyboard;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        forceShow = false;
        virtualKeyboard = null;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!scene.name.StartsWith("Nivel")) return;
        if (FindFirstObjectByType<TouchControls>() != null) return;
        new GameObject("TouchControls").AddComponent<TouchControls>();
    }

    // ---- TAMAÑOS (en unidades del canvas de referencia 1920x1080). Ajusta aquí a tu gusto ----
    private const float ArrowSize = 260f;    // lado de cada flecha  (antes 150)
    private const float ArrowGap = 70f;      // espacio entre las dos flechas (antes 30)
    private const float ArrowBottomMargin = 20f; // distancia de las flechas al borde inferior (0 = totalmente pegadas)
    private const float ArrowLeftMargin = 20f;  // distancia de las flechas al borde izquierdo (más = más a la derecha)
    private const float Margin = 70f;        // distancia al borde de la pantalla
    private const float JumpWidth = 340f;    // botón SALTO (antes 260x200)
    private const float JumpHeight = 260f;
    private const float EButtonSize = 190f;  // botón E (antes 140)
    private const float ButtonGap = 40f;     // espacio entre SALTO y E

    private PlayerController player;
    private GameObject panel;
    private bool left, right;

    private void Awake()
    {
        BuildUI();
        panel.SetActive(ShouldShow());
    }

    private static bool ShouldShow()
    {
        return forceShow || Application.isMobilePlatform;
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
        {
            forceShow = !forceShow;
            panel.SetActive(ShouldShow());
        }
#endif
        if (!panel.activeSelf) return;

        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null) player.touchMove = (right ? 1f : 0f) - (left ? 1f : 0f);
    }

    // ------------------------------------------------------------ acciones
    private void JumpDown() { if (player != null) player.TouchJumpDown(); }
    private void JumpUp() { if (player != null) player.TouchJumpUp(); }

    private static void SendKey(Key key, bool down)
    {
        if (virtualKeyboard == null) virtualKeyboard = Keyboard.current;
        if (virtualKeyboard == null) virtualKeyboard = InputSystem.AddDevice<Keyboard>("TouchKeyboard");
        InputSystem.QueueStateEvent(virtualKeyboard, down ? new KeyboardState(key) : new KeyboardState());
    }

    // ------------------------------------------------------------ interfaz
    private void BuildUI()
    {
        var canvasGo = new GameObject("CanvasTactil");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 400;   // por debajo de Game Over / pausa / escenas
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        panel = canvasGo;

        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // izquierda / derecha (abajo a la izquierda)
        MakeButton("<", new Vector2(0f, 0f), new Vector2(ArrowSize, ArrowSize), new Vector2(ArrowLeftMargin, ArrowBottomMargin), ArrowSize * 0.6f,
            () => left = true, () => left = false);
        MakeButton(">", new Vector2(0f, 0f), new Vector2(ArrowSize, ArrowSize), new Vector2(ArrowLeftMargin + ArrowSize + ArrowGap, ArrowBottomMargin), ArrowSize * 0.6f,
            () => right = true, () => right = false);

        // saltar (abajo a la derecha) y E (encima, centrado sobre el salto)
        MakeButton("SALTO", new Vector2(1f, 0f), new Vector2(JumpWidth, JumpHeight), new Vector2(-Margin, Margin), 70,
            JumpDown, JumpUp);
        float eX = -Margin - (JumpWidth - EButtonSize) * 0.5f;
        MakeButton("E", new Vector2(1f, 0f), new Vector2(EButtonSize, EButtonSize), new Vector2(eX, Margin + JumpHeight + ButtonGap), 90,
            () => SendKey(Key.E, true), () => SendKey(Key.E, false));
    }

    private void MakeButton(string label, Vector2 anchor, Vector2 size, Vector2 offset, float fontSize,
                            System.Action onDown, System.Action onUp)
    {
        var go = new GameObject("Boton_" + label);
        go.transform.SetParent(panel.transform, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.1f, 0.08f, 0.25f, 0.55f);

        var rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;                        // se ancla por la esquina (abajo-izq o abajo-der)
        rt.sizeDelta = size;
        rt.anchoredPosition = offset;

        var tgo = new GameObject("Texto");
        tgo.transform.SetParent(go.transform, false);
        var t = tgo.AddComponent<TextMeshProUGUI>();
        t.text = label;
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1f, 1f, 1f, 0.9f);
        t.raycastTarget = false;
        var trt = t.rectTransform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;

        var hold = go.AddComponent<HoldButton>();
        hold.Setup(img, onDown, onUp);
    }

    private void OnDisable()
    {
        left = right = false;
        if (player != null) player.touchMove = 0f;
    }

    /// <summary>Botón que reacciona al presionar y al soltar (también si el dedo se sale).</summary>
    private class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private Image image;
        private System.Action onDown, onUp;
        private bool held;

        public void Setup(Image img, System.Action down, System.Action up) { image = img; onDown = down; onUp = up; }

        public void OnPointerDown(PointerEventData e)
        {
            if (held) return;
            held = true;
            image.color = new Color(0.45f, 0.35f, 0.95f, 0.75f);
            onDown?.Invoke();
        }

        public void OnPointerUp(PointerEventData e) { Release(); }
        public void OnPointerExit(PointerEventData e) { Release(); }

        private void OnDisable() { Release(); }

        private void Release()
        {
            if (!held) return;
            held = false;
            image.color = new Color(0.1f, 0.08f, 0.25f, 0.55f);
            onUp?.Invoke();
        }
    }
}
