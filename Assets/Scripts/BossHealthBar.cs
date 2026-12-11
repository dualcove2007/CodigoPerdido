using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Barra de vida del jefe (por segmentos), abajo al centro. Se crea por código.</summary>
public class BossHealthBar : MonoBehaviour
{
    private Image[] segments;
    private Color on = new Color(0.8f, 0.3f, 1f);
    private Color off = new Color(0.15f, 0.08f, 0.22f);

    public static BossHealthBar Create(string title, int max)
    {
        var root = new GameObject("BossHealthBar");
        var bar = root.AddComponent<BossHealthBar>();

        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // marco
        var frame = new GameObject("Marco").AddComponent<Image>();
        frame.transform.SetParent(root.transform, false);
        frame.color = new Color(0.05f, 0.02f, 0.1f, 0.85f);
        frame.raycastTarget = false;
        var frt = frame.rectTransform;
        frt.anchorMin = frt.anchorMax = new Vector2(0.5f, 0f);
        frt.pivot = new Vector2(0.5f, 0f);
        frt.sizeDelta = new Vector2(940, 56);
        frt.anchoredPosition = new Vector2(0, 40);

        // titulo
        var t = new GameObject("Titulo").AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(root.transform, false);
        t.text = title;
        t.fontSize = 34;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = new Color(1f, 0.85f, 1f);
        t.raycastTarget = false;
        var trt = t.rectTransform;
        trt.anchorMin = trt.anchorMax = new Vector2(0.5f, 0f);
        trt.pivot = new Vector2(0.5f, 0f);
        trt.sizeDelta = new Vector2(940, 50);
        trt.anchoredPosition = new Vector2(0, 100);

        // segmentos
        bar.segments = new Image[max];
        float total = 920f, gap = 8f;
        float w = (total - gap * (max - 1)) / max;
        for (int i = 0; i < max; i++)
        {
            var seg = new GameObject("Seg" + i).AddComponent<Image>();
            seg.transform.SetParent(frame.transform, false);
            seg.raycastTarget = false;
            seg.color = bar.on;
            var rt = seg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(w, 36);
            rt.anchoredPosition = new Vector2(10 + i * (w + gap), 0);
            bar.segments[i] = seg;
        }
        return bar;
    }

    public void SetValue(int current)
    {
        for (int i = 0; i < segments.Length; i++)
            segments[i].color = i < current ? on : off;
    }

    public void Hide() { Destroy(gameObject); }
}
