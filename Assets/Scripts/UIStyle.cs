using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Estilo visual compartido ("terminal / IDE glitch") para todas las pantallas estáticas:
/// menú, instrucciones, pausa, Game Over, Nivel completado y Victoria.
/// Todos los sprites (paneles redondeados, bordes, viñeta, scanlines) se generan por código,
/// así que NO hay que importar arte nuevo.
/// </summary>
public static class UIStyle
{
    // ------------------------------------------------------------ PALETA
    public static readonly Color Bg        = new Color(0.04f, 0.05f, 0.10f, 1f);
    public static readonly Color Panel     = new Color(0.07f, 0.08f, 0.15f, 0.96f);
    public static readonly Color PanelDark = new Color(0.04f, 0.05f, 0.10f, 0.98f);
    public static readonly Color Cyan      = new Color(0.30f, 0.90f, 1.00f, 1f);
    public static readonly Color Magenta   = new Color(1.00f, 0.25f, 0.75f, 1f);
    public static readonly Color Green     = new Color(0.35f, 1.00f, 0.55f, 1f);
    public static readonly Color Red       = new Color(1.00f, 0.28f, 0.34f, 1f);
    public static readonly Color Gold      = new Color(1.00f, 0.85f, 0.40f, 1f);
    public static readonly Color Text      = new Color(0.90f, 0.94f, 1.00f, 1f);
    public static readonly Color TextDim   = new Color(0.55f, 0.62f, 0.78f, 1f);
    public static readonly Color ButtonBg  = new Color(0.11f, 0.13f, 0.25f, 1f);
    public static readonly Color ButtonHi  = new Color(0.17f, 0.22f, 0.42f, 1f);

    // ------------------------------------------------------------ SPRITES PROCEDURALES
    private static Sprite roundFill, roundRing, vignette, white;

    /// <summary>Rectángulo redondeado relleno (9-slice).</summary>
    public static Sprite RoundFill { get { if (roundFill == null) roundFill = MakeRound(false); return roundFill; } }
    /// <summary>Solo el borde del rectángulo redondeado (9-slice).</summary>
    public static Sprite RoundRing { get { if (roundRing == null) roundRing = MakeRound(true); return roundRing; } }
    /// <summary>Cuadrado blanco liso (para barras y separadores).</summary>
    public static Sprite White
    {
        get
        {
            if (white == null)
            {
                var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                var px = new Color[16];
                for (int i = 0; i < 16; i++) px[i] = Color.white;
                t.SetPixels(px); t.Apply();
                t.hideFlags = HideFlags.HideAndDontSave;
                white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
                white.hideFlags = HideFlags.HideAndDontSave;
            }
            return white;
        }
    }

    private static Sprite MakeRound(bool ring)
    {
        const int size = 64;
        const float radius = 16f;
        const float thickness = 3f;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // distancia firmada a un rectángulo redondeado centrado
                float dx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                float dy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude;
                float inside = Mathf.Min(Mathf.Max(dx, dy), 0f);
                float d = outside + inside - radius;           // <0 dentro
                float a = Mathf.Clamp01(0.5f - d);             // borde suave de 1px
                if (ring) a *= Mathf.Clamp01(d + thickness + 0.5f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px); tex.Apply();
        tex.hideFlags = HideFlags.HideAndDontSave;
        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                               SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
        sp.hideFlags = HideFlags.HideAndDontSave;
        return sp;
    }

    /// <summary>Oscurece los bordes de la pantalla (centro transparente).</summary>
    public static Sprite Vignette
    {
        get
        {
            if (vignette == null)
            {
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                        float r = Mathf.Sqrt(u * u * 0.8f + v * v);          // un poco más ancho que alto
                        float a = Mathf.SmoothStep(0.35f, 1.25f, r) * 0.85f;
                        px[y * n + x] = new Color(0f, 0f, 0.02f, a);
                    }
                tex.SetPixels(px); tex.Apply();
                tex.hideFlags = HideFlags.HideAndDontSave;
                vignette = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
                vignette.hideFlags = HideFlags.HideAndDontSave;
            }
            return vignette;
        }
    }

    private static Texture2D scanTex;

    /// <summary>Líneas horizontales tipo monitor CRT: un solo quad con UV repetido (barato).</summary>
    public static RawImage AddScanlines(Transform parent)
    {
        if (scanTex == null)
        {
            scanTex = new Texture2D(1, 4, TextureFormat.RGBA32, false);
            scanTex.wrapMode = TextureWrapMode.Repeat;
            scanTex.filterMode = FilterMode.Point;
            scanTex.SetPixels(new[]
            {
                new Color(0f, 0f, 0f, 0.22f), new Color(0f, 0f, 0f, 0f),
                new Color(0f, 0f, 0f, 0f),    new Color(0f, 0f, 0f, 0f)
            });
            scanTex.Apply();
            scanTex.hideFlags = HideFlags.HideAndDontSave;
        }
        var rt = NewRect("FX_Scanlines", parent);
        var raw = rt.gameObject.AddComponent<RawImage>();
        raw.texture = scanTex;
        raw.uvRect = new Rect(0f, 0f, 1f, 270f);     // 1080 / 4 px por línea
        raw.raycastTarget = false;
        Stretch(rt);
        return raw;
    }

    // ------------------------------------------------------------ CONSTRUCTORES
    public static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    public static Image AddImage(Transform parent, string name, Sprite sprite, Color color, bool sliced = true)
    {
        var rt = NewRect(name, parent);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = (sprite != null && sliced) ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI AddText(Transform parent, string name, string text, float size, Color color,
                                          TextAlignmentOptions align = TextAlignmentOptions.Center,
                                          bool bold = false, float spacing = 0f)
    {
        var rt = NewRect(name, parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.characterSpacing = spacing;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        if (bold) t.fontStyle = FontStyles.Bold;
        return t;
    }

    /// <summary>Estilo para un TMP que ya existe en la escena.</summary>
    public static void StyleText(TMP_Text t, float size, Color color, TextAlignmentOptions align, bool bold, float spacing = 0f)
    {
        if (t == null) return;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.characterSpacing = spacing;
        t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        t.enableAutoSizing = false;
    }

    /// <summary>Sombra + borde de color detrás de un texto (da el efecto "glow/neón").</summary>
    public static void AddGlow(TMP_Text t, Color glow, float outline = 0.18f)
    {
        if (t == null) return;
        t.fontMaterial = new Material(t.fontSharedMaterial);   // instancia propia para no tocar el asset
        t.outlineColor = glow;
        t.outlineWidth = outline;
    }

    /// <summary>Panel tipo ventana: fondo redondeado + borde + barra de título con 3 puntitos.</summary>
    public static RectTransform AddWindow(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size,
                                          Color accent, string title)
    {
        var root = NewRect(name, parent);
        Place(root, anchor, pos, size);
        root.gameObject.AddComponent<CanvasGroup>();

        // sombra
        var sh = AddImage(root, "Sombra", RoundFill, new Color(0f, 0f, 0f, 0.55f));
        Stretch(sh.rectTransform);
        sh.rectTransform.offsetMin = new Vector2(-14, -26);
        sh.rectTransform.offsetMax = new Vector2(14, 2);

        var fill = AddImage(root, "Fondo", RoundFill, Panel);
        Stretch(fill.rectTransform);

        var ring = AddImage(root, "Borde", RoundRing, new Color(accent.r, accent.g, accent.b, 0.9f));
        Stretch(ring.rectTransform);

        // barra de título
        var bar = AddImage(root, "BarraTitulo", White, new Color(accent.r, accent.g, accent.b, 0.14f), false);
        bar.rectTransform.anchorMin = new Vector2(0, 1); bar.rectTransform.anchorMax = new Vector2(1, 1);
        bar.rectTransform.pivot = new Vector2(0.5f, 1f);
        bar.rectTransform.anchoredPosition = new Vector2(0, -4);
        bar.rectTransform.sizeDelta = new Vector2(-8, 64);

        Color[] dots = { new Color(1f, 0.35f, 0.38f), new Color(1f, 0.80f, 0.30f), new Color(0.35f, 0.95f, 0.50f) };
        for (int i = 0; i < 3; i++)
        {
            var d = AddImage(bar.transform, "Punto" + i, RoundFill, dots[i]);
            Place(d.rectTransform, new Vector2(0, 0.5f), new Vector2(34 + i * 34, 0), new Vector2(18, 18));
        }
        var tt = AddText(bar.transform, "Titulo", title, 26, new Color(TextDim.r, TextDim.g, TextDim.b, 1f),
                         TextAlignmentOptions.Center, false, 4f);
        Stretch(tt.rectTransform);
        return root;
    }

    /// <summary>Botón estilizado nuevo (para pantallas creadas por código).</summary>
    public static Button AddButton(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size,
                                   Color accent, UnityEngine.Events.UnityAction onClick)
    {
        var rt = NewRect("Boton_" + label, parent);
        Place(rt, anchor, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        if (onClick != null) btn.onClick.AddListener(onClick);
        var txt = AddText(rt, "Texto", label, 40, Text, TextAlignmentOptions.Center, true, 3f);
        Stretch(txt.rectTransform);
        StyleExistingButton(btn, img, txt, accent);
        return btn;
    }

    /// <summary>Convierte un botón que ya existe en la escena al estilo nuevo.</summary>
    public static void StyleExistingButton(Button btn, Image img, TMP_Text label, Color accent)
    {
        if (btn == null || img == null) return;
        img.sprite = RoundFill;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        btn.transition = Selectable.Transition.ColorTint;
        var c = btn.colors;
        c.normalColor = ButtonBg;
        c.highlightedColor = ButtonHi;
        c.selectedColor = ButtonHi;
        c.pressedColor = new Color(accent.r * 0.6f, accent.g * 0.6f, accent.b * 0.6f, 1f);
        c.disabledColor = new Color(0.2f, 0.2f, 0.25f, 0.6f);
        c.colorMultiplier = 1f;
        c.fadeDuration = 0.08f;
        btn.colors = c;

        // borde de acento + barrita lateral
        var old = img.transform.Find("Borde"); if (old != null) Object.Destroy(old.gameObject);
        var ring = AddImage(img.transform, "Borde", RoundRing, new Color(accent.r, accent.g, accent.b, 0.55f));
        Stretch(ring.rectTransform);
        var oldBar = img.transform.Find("Acento"); if (oldBar != null) Object.Destroy(oldBar.gameObject);
        var bar = AddImage(img.transform, "Acento", RoundFill, accent);
        bar.rectTransform.anchorMin = new Vector2(0, 0.5f); bar.rectTransform.anchorMax = new Vector2(0, 0.5f);
        bar.rectTransform.pivot = new Vector2(0f, 0.5f);
        bar.rectTransform.anchoredPosition = new Vector2(14, 0);
        bar.rectTransform.sizeDelta = new Vector2(8, 54);

        if (label != null)
        {
            label.text = label.text.ToUpperInvariant();
            StyleText(label, 40, Text, TextAlignmentOptions.Center, true, 3f);
        }

        var fx = btn.GetComponent<ButtonFX>();
        if (fx == null) fx = btn.gameObject.AddComponent<ButtonFX>();
        fx.Setup(ring, bar, label, accent);
    }

    /// <summary>Capas decorativas de pantalla completa: viñeta + scanlines. Se pone encima del fondo.</summary>
    public static void AddScreenFX(Transform parent, bool scan = true)
    {
        var v = AddImage(parent, "FX_Vineta", Vignette, Color.white, false);
        Stretch(v.rectTransform);
        if (scan) AddScanlines(parent);
    }

    public static void FadeIn(GameObject go, float duration = 0.35f, float fromScale = 0.94f)
    {
        var f = go.GetComponent<UIFadeIn>();
        if (f == null) f = go.AddComponent<UIFadeIn>();
        f.duration = duration; f.fromScale = fromScale;
    }
}
