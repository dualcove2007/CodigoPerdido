using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pule por código las pantallas que están armadas en las escenas:
///   - MenuPrincipal: título con efecto glitch, botones, panel de Instrucciones.
///   - Niveles: panel de Pausa (sliders y botones).
/// Se aplica SOLO al cargar la escena (no hay que agregar nada en el editor) y busca los objetos por nombre
/// (PanelMenu, Titulo, BtnJugar, PanelPausa, BtnCntinuar...). Si algún objeto no existe, simplemente lo salta.
/// Para quitar el pulido: borra este script (las pantallas vuelven a verse como antes).
/// </summary>
public static class ScreenPolish
{
    private const string Marker = "UI_Polished";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Polish();   // la primera escena ya está cargada
    }

    private static void OnSceneLoaded(Scene s, LoadSceneMode m) { Polish(); }

    private static void Polish()
    {
        var panelMenu = Find("PanelMenu");
        if (panelMenu != null) PolishMenu(panelMenu);

        var panelPausa = Find("PanelPausa");
        if (panelPausa != null) PolishPause(panelPausa);
    }

    // ------------------------------------------------------------------ utilidades
    private static RectTransform Find(string name)
    {
        foreach (var rt in Resources.FindObjectsOfTypeAll<RectTransform>())
            if (rt != null && rt.name == name && rt.gameObject.scene.IsValid()) return rt;
        return null;
    }

    private static bool AlreadyDone(Transform t)
    {
        if (t.Find(Marker) != null) return true;
        new GameObject(Marker, typeof(RectTransform)).transform.SetParent(t, false);
        return false;
    }

    private static void RestyleButton(string name, Color accent, Vector2 pos, Vector2 size)
    {
        var rt = Find(name);
        if (rt == null) return;
        var btn = rt.GetComponent<Button>();
        var img = rt.GetComponent<Image>();
        var label = rt.GetComponentInChildren<TMP_Text>(true);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        UIStyle.StyleExistingButton(btn, img, label, accent);
    }

    // ------------------------------------------------------------------ MENÚ PRINCIPAL
    private static void PolishMenu(RectTransform panelMenu)
    {
        if (AlreadyDone(panelMenu)) return;

        var canvasTf = panelMenu.parent;
        var fondo = Find("Fondo");

        // 1) Fondo: oscurecer un poco + viñeta + scanlines (justo encima de la imagen de fondo)
        int idx = fondo != null ? fondo.GetSiblingIndex() + 1 : 0;
        var dim = UIStyle.AddImage(canvasTf, "FX_Oscuro", UIStyle.White, new Color(0.02f, 0.03f, 0.08f, 0.45f), false);
        UIStyle.Stretch(dim.rectTransform);
        dim.rectTransform.SetSiblingIndex(idx);
        UIStyle.AddScreenFX(canvasTf);
        // AddScreenFX agrega al final; los subimos justo después de "FX_Oscuro"
        var vig = canvasTf.Find("FX_Vineta"); if (vig != null) vig.SetSiblingIndex(idx + 1);
        var scan = canvasTf.Find("FX_Scanlines"); if (scan != null) scan.SetSiblingIndex(idx + 2);

        // 2) Tarjeta translúcida detrás de los botones
        var card = UIStyle.AddWindow(panelMenu, "TarjetaMenu", new Vector2(0.5f, 0.5f), new Vector2(0, -50),
                                     new Vector2(860, 480), UIStyle.Cyan, "MENU.exe");
        card.SetAsFirstSibling();

        // 3) Título con glitch
        var titulo = Find("Titulo");
        TMP_Text tmp = titulo != null ? titulo.GetComponent<TMP_Text>() : null;
        if (tmp != null)
        {
            tmp.text = "CÓDIGO PERDIDO";
            UIStyle.StyleText(tmp, 132, UIStyle.Cyan, TextAlignmentOptions.Center, true, 10f);
            UIStyle.AddGlow(tmp, new Color(0.15f, 0.35f, 0.9f, 1f), 0.2f);
            titulo.anchoredPosition = new Vector2(0, 330);
            titulo.sizeDelta = new Vector2(1600, 180);

            var ghostA = MakeGhost(titulo, tmp, "GhostA", new Color(1f, 0.25f, 0.75f, 0.75f));
            var ghostB = MakeGhost(titulo, tmp, "GhostB", new Color(0.35f, 1f, 0.55f, 0.55f));

            var tag = UIStyle.AddText(panelMenu, "Tagline", "> boot --sector 11:32 p. m._", 32, UIStyle.Green,
                                      TextAlignmentOptions.Center, false, 4f);
            UIStyle.Place(tag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 450), new Vector2(1200, 50));

            var story = UIStyle.AddText(panelMenu, "Historia",
                "El Null borró el código del juego y te arrastró adentro.\nRecupéralo antes de las <color=#FFD966>11:59 p. m.</color>",
                32, UIStyle.TextDim, TextAlignmentOptions.Center, false, 1f);
            UIStyle.Place(story.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 245), new Vector2(1400, 100));

            var g = titulo.gameObject.AddComponent<GlitchTitle>();
            g.Setup(titulo, ghostA, ghostB, tag);
        }

        // 4) Botones
        var size = new Vector2(720, 96);
        RestyleButton("BtnJugar", UIStyle.Green, new Vector2(0, 30), size);
        RestyleButton("BtnInstrucciones", UIStyle.Cyan, new Vector2(0, -90), size);
        RestyleButton("BtnSalir", UIStyle.Magenta, new Vector2(0, -210), size);

        // 5) Pie de pantalla
        var foot = UIStyle.AddText(panelMenu, "Pie", "RATÓN  ·  TOCAR  ·  ENTER para seleccionar", 24, UIStyle.TextDim,
                                   TextAlignmentOptions.Center, false, 3f);
        UIStyle.Place(foot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -470), new Vector2(1200, 40));

        PolishInstructions();
    }

    private static TMP_Text MakeGhost(RectTransform title, TMP_Text src, string name, Color c)
    {
        var rt = UIStyle.NewRect(name, title.parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = src.font;
        t.text = src.text;
        t.fontSize = src.fontSize;
        t.fontStyle = src.fontStyle;
        t.alignment = src.alignment;
        t.characterSpacing = src.characterSpacing;
        t.color = c;
        t.raycastTarget = false;
        rt.anchorMin = title.anchorMin; rt.anchorMax = title.anchorMax; rt.pivot = title.pivot;
        rt.anchoredPosition = title.anchoredPosition;
        rt.sizeDelta = title.sizeDelta;
        rt.SetSiblingIndex(title.GetSiblingIndex());   // detrás del título
        return t;
    }

    // ------------------------------------------------------------------ INSTRUCCIONES
    private static void PolishInstructions()
    {
        var oscuro = Find("FondoOscuro");
        var oldText = Find("TxtInstrucciones");
        if (oscuro == null) return;

        var bg = oscuro.GetComponent<Image>();
        if (bg != null) bg.color = new Color(0.02f, 0.03f, 0.07f, 0.94f);
        if (oldText != null) oldText.gameObject.SetActive(false);

        var vig = UIStyle.AddImage(oscuro, "FX_Vineta", UIStyle.Vignette, Color.white, false);
        UIStyle.Stretch(vig.rectTransform);
        UIStyle.AddScanlines(oscuro);

        var win = UIStyle.AddWindow(oscuro, "TarjetaInstrucciones", new Vector2(0.5f, 0.5f), new Vector2(0, 60),
                                    new Vector2(1560, 800), UIStyle.Cyan, "MANUAL.md");

        // ---- columnas
        var h1 = UIStyle.AddText(win, "HCont", "CONTROLES", 40, UIStyle.Cyan, TextAlignmentOptions.Center, true, 8f);
        UIStyle.Place(h1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-400, 285), new Vector2(700, 60));
        var h2 = UIStyle.AddText(win, "HObj", "OBJETIVO", 40, UIStyle.Gold, TextAlignmentOptions.Center, true, 8f);
        UIStyle.Place(h2.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(400, 285), new Vector2(700, 60));

        var divider = UIStyle.AddImage(win, "Divisor", UIStyle.White, new Color(1f, 1f, 1f, 0.12f), false);
        UIStyle.Place(divider.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(3, 560));

        // ---- controles (teclas + acción)
        KeyRow(win, 195, new[] { "A", "D", "←", "→" }, "Moverse");
        KeyRow(win, 105, new[] { "ESPACIO", "W", "↑" }, "Saltar\n<size=24><color=#8C9EC7>doble salto en el nivel 2</color></size>");
        KeyRow(win, 15, new[] { "E" }, "Interactuar / avanzar diálogo");
        KeyRow(win, -75, new[] { "ESC" }, "Pausa");

        var touch = UIStyle.AddText(win, "Celular",
            "<color=#4DE6FF>EN CELULAR</color>  usa los botones en pantalla:  <  >   SALTO   E   II", 26,
            UIStyle.TextDim, TextAlignmentOptions.Center, false, 1f);
        UIStyle.Place(touch.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-400, -175), new Vector2(720, 70));

        // ---- objetivo
        string bullet = "<color=#FFD966>▸</color> ";
        var obj = UIStyle.AddText(win, "Objetivo",
            bullet + "Recupera <b>3 fragmentos</b> de código en cada nivel para abrir el portal.\n" +
            bullet + "<b>Pisa</b> a los enemigos para derrotarlos. A los jefes, solo cuando su punto débil esté expuesto.\n" +
            bullet + "Las <b>baterías</b> te curan y las <b>monedas</b> suman puntos.\n" +
            bullet + "Cada nivel tiene un reloj de <b>8 minutos</b>. ¡No te quedes sin tiempo!\n" +
            bullet + "Usa las <b>paredes de cobertura</b> en las peleas contra los jefes.",
            29, UIStyle.Text, TextAlignmentOptions.TopLeft, false, 0f);
        obj.paragraphSpacing = 22f;
        UIStyle.Place(obj.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(400, -5), new Vector2(700, 500));

        // ---- consejo inferior
        var tip = UIStyle.AddText(win, "Consejo",
            "<color=#FFD966>TIP</color>  Si te quedas sin baterías puedes continuar desde el último checkpoint (cuesta 20 segundos).",
            27, UIStyle.TextDim, TextAlignmentOptions.Center, false, 1f);
        UIStyle.Place(tip.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -335), new Vector2(1400, 50));

        // ---- botón volver
        RestyleButton("BtnVolver", UIStyle.Magenta, new Vector2(0, -410), new Vector2(560, 96));

        UIStyle.FadeIn(win.gameObject, 0.3f, 0.97f);
    }

    /// <summary>Fila de la tabla de controles: teclas (keycaps) a la izquierda y la acción a la derecha.</summary>
    private static void KeyRow(RectTransform parent, float y, string[] keys, string action)
    {
        const float colLeft = -750f + 20f;     // borde izquierdo de la columna izquierda (relativo al centro de la ventana)
        float x = colLeft;
        for (int i = 0; i < keys.Length; i++)
        {
            string k = keys[i];
            float w = Mathf.Max(64f, 30f + 22f * k.Length);
            var cap = UIStyle.AddImage(parent, "Tecla_" + k, UIStyle.RoundFill, UIStyle.ButtonHi);
            UIStyle.Place(cap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x + w * 0.5f, y), new Vector2(w, 64));
            var ring = UIStyle.AddImage(cap.transform, "Borde", UIStyle.RoundRing, new Color(UIStyle.Cyan.r, UIStyle.Cyan.g, UIStyle.Cyan.b, 0.8f));
            UIStyle.Stretch(ring.rectTransform);
            var t = UIStyle.AddText(cap.transform, "T", k, k.Length > 3 ? 26 : 32, UIStyle.Text, TextAlignmentOptions.Center, true, 1f);
            UIStyle.Stretch(t.rectTransform);
            x += w + 10f;
        }
        var a = UIStyle.AddText(parent, "Accion", action, 31, UIStyle.Text, TextAlignmentOptions.MidlineLeft, false, 0f);
        UIStyle.Place(a.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-200f, y), new Vector2(340, 90));
    }

    // ------------------------------------------------------------------ PAUSA
    private static void PolishPause(RectTransform panel)
    {
        if (AlreadyDone(panel)) return;

        var bg = panel.GetComponent<Image>();
        if (bg != null) { bg.sprite = null; bg.color = new Color(0.01f, 0.02f, 0.06f, 0.82f); }

        // capas de fondo (primero en la jerarquía para quedar detrás de todo)
        UIStyle.AddScreenFX(panel);
        var vig = panel.Find("FX_Vineta"); if (vig != null) vig.SetSiblingIndex(0);
        var scan = panel.Find("FX_Scanlines"); if (scan != null) scan.SetSiblingIndex(1);

        var card = UIStyle.AddWindow(panel, "TarjetaPausa", new Vector2(0.5f, 0.5f), Vector2.zero,
                                     new Vector2(1000, 920), UIStyle.Cyan, "PAUSA.exe  —  proceso suspendido");
        card.SetSiblingIndex(2);
        UIStyle.FadeIn(card.gameObject, 0.25f, 0.96f);

        // título
        var title = Find("TxtPausa");
        if (title != null)
        {
            var t = title.GetComponent<TMP_Text>();
            if (t != null)
            {
                t.text = "PAUSA";
                UIStyle.StyleText(t, 100, UIStyle.Cyan, TextAlignmentOptions.Center, true, 14f);
                UIStyle.AddGlow(t, new Color(0.15f, 0.35f, 0.9f, 1f), 0.2f);
            }
            title.anchoredPosition = new Vector2(0, 335);
            title.sizeDelta = new Vector2(900, 120);
        }

        // sliders con sus etiquetas
        StyleSliderRow("TxtVolumen", "SliderVolumen", "VOLUMEN", UIStyle.Cyan, 190f);
        StyleSliderRow("TxtBrillo", "SliderBrillo", "BRILLO", UIStyle.Gold, 70f);

        // botones
        var size = new Vector2(760, 96);
        RestyleButton("BtnCntinuar", UIStyle.Green, new Vector2(0, -110), size);
        RestyleButton("BotonReiniciar", UIStyle.Gold, new Vector2(0, -225), size);
        RestyleButton("BtnMenuPrincipal", UIStyle.Magenta, new Vector2(0, -340), size);

        var hint = UIStyle.AddText(panel, "PistaPausa", "ESC  ·  continuar", 24, UIStyle.TextDim, TextAlignmentOptions.Center, false, 4f);
        UIStyle.Place(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -425), new Vector2(600, 36));
    }

    private static void StyleSliderRow(string labelName, string sliderName, string text, Color accent, float labelY)
    {
        var label = Find(labelName);
        if (label != null)
        {
            var t = label.GetComponent<TMP_Text>();
            if (t != null)
            {
                t.text = text;
                UIStyle.StyleText(t, 30, UIStyle.TextDim, TextAlignmentOptions.MidlineLeft, true, 6f);
            }
            label.anchoredPosition = new Vector2(0, labelY);
            label.sizeDelta = new Vector2(700, 44);
        }

        var sl = Find(sliderName);
        if (sl == null) return;
        sl.anchoredPosition = new Vector2(0, labelY - 50f);
        sl.sizeDelta = new Vector2(700, 40);

        var back = sl.Find("Background");
        if (back != null)
        {
            var i = back.GetComponent<Image>();
            if (i != null) { i.sprite = UIStyle.RoundFill; i.type = Image.Type.Sliced; i.color = new Color(0.02f, 0.03f, 0.08f, 1f); }
        }
        var fill = sl.Find("Fill Area/Fill");
        if (fill != null)
        {
            var i = fill.GetComponent<Image>();
            if (i != null) { i.sprite = UIStyle.RoundFill; i.type = Image.Type.Sliced; i.color = accent; }
        }
        var handle = sl.Find("Handle Slide Area/Handle");
        if (handle != null)
        {
            var i = handle.GetComponent<Image>();
            if (i != null) { i.sprite = UIStyle.RoundFill; i.type = Image.Type.Sliced; i.color = Color.white; }
            var hrt = handle.GetComponent<RectTransform>();
            hrt.sizeDelta = new Vector2(24, 14);   // la altura se estira con el área; x = ancho de la perilla
        }
    }
}
