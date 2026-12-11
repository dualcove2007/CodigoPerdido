using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Reloj de cuenta regresiva del nivel (por defecto 8 minutos). Crea su propio texto en la parte
/// superior central del Canvas del HUD: solo hay que ponerlo en un objeto vacío de la escena.
/// Si llega a cero -> Game Over.
/// </summary>
public class LevelTimer : MonoBehaviour
{
    public static LevelTimer Instance { get; private set; }

    [SerializeField] private float startSeconds = 480f;
    [Tooltip("El reloj se detiene mientras hablas con un personaje.")]
    [SerializeField] private bool pauseDuringDialogue = true;

    public float Remaining { get; private set; }
    public bool Running { get; private set; } = true;

    private TMP_Text label;
    private int lastTickSecond = -1;

    private void Awake() { Instance = this; }
    private void OnDestroy() { if (Instance == this) Instance = null; }

    private void Start()
    {
        Remaining = startSeconds;
        BuildLabel();
        Refresh();
    }

    public void StopTimer() { Running = false; }

    /// <summary>Resta segundos (castigo por morir). Siempre deja al menos 5 s.</summary>
    public void ApplyPenalty(float seconds)
    {
        Remaining = Mathf.Max(5f, Remaining - seconds);
        Refresh();
    }

    private void Update()
    {
        if (!Running || GameFlow.IsEnded) return;
        if (Time.timeScale == 0f) return;
        if (pauseDuringDialogue && DialogueSystem.IsOpen) return;

        Remaining -= Time.deltaTime;
        if (Remaining <= 0f)
        {
            Remaining = 0f;
            Running = false;
            Refresh();
            GameFlow.ShowGameOver("Tiempo agotado: el proyecto quedó corrupto");
            return;
        }

        int sec = Mathf.CeilToInt(Remaining);
        if (Remaining <= 10f && sec != lastTickSecond)
        {
            lastTickSecond = sec;
            AudioManager.Play("tick", 0.7f);
        }
        Refresh();
    }

    private void Refresh()
    {
        if (label == null) return;
        int total = Mathf.CeilToInt(Remaining);
        label.text = (total / 60).ToString("00") + ":" + (total % 60).ToString("00");

        bool danger = Remaining <= 60f;
        label.color = danger ? new Color(1f, 0.3f, 0.3f) : Color.white;
        float pulse = danger ? 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 8f) : 1f;
        label.rectTransform.localScale = new Vector3(pulse, pulse, 1f);
    }

    private void BuildLabel()
    {
        Canvas canvas = null;
        var hud = FindFirstObjectByType<HUD>();
        if (hud != null) canvas = hud.GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            var cgo = new GameObject("TimerCanvas");
            canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = cgo.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
        }

        var go = new GameObject("TxtReloj");
        go.transform.SetParent(canvas.transform, false);
        label = go.AddComponent<TextMeshProUGUI>();
        label.fontSize = 72;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.raycastTarget = false;
        label.outlineWidth = 0.2f;
        label.outlineColor = new Color32(20, 10, 40, 255);
        var rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(420, 100);
        rt.anchoredPosition = new Vector2(0, -20);
    }
}
