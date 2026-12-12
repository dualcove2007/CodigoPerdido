using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Hover/selección de botones: escala suave, borde y barra de acento se iluminan. Funciona con Time.timeScale = 0.</summary>
public class ButtonFX : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
{
    private Image ring, bar;
    private TMP_Text label;
    private Color accent;
    private bool hot, down;
    private float k;                  // 0 = reposo, 1 = resaltado

    public void Setup(Image ring, Image bar, TMP_Text label, Color accent)
    {
        this.ring = ring; this.bar = bar; this.label = label; this.accent = accent;
        Apply(0f);
    }

    public void OnPointerEnter(PointerEventData e) { hot = true; }
    public void OnPointerExit(PointerEventData e) { hot = false; }
    public void OnSelect(BaseEventData e) { hot = true; }
    public void OnDeselect(BaseEventData e) { hot = false; }
    public void OnPointerDown(PointerEventData e) { down = true; }
    public void OnPointerUp(PointerEventData e) { down = false; }

    private void OnDisable() { k = 0f; down = false; hot = false; Apply(0f); }

    private void Update()
    {
        float target = hot ? 1f : 0f;
        k = Mathf.MoveTowards(k, target, Time.unscaledDeltaTime * 9f);
        Apply(k);
    }

    private void Apply(float t)
    {
        float s = Mathf.Lerp(1f, down ? 1.0f : 1.04f, t);
        transform.localScale = new Vector3(s, s, 1f);
        if (ring != null) ring.color = new Color(accent.r, accent.g, accent.b, Mathf.Lerp(0.55f, 1f, t));
        if (bar != null)
        {
            bar.color = Color.Lerp(accent, Color.white, t * 0.35f);
            bar.rectTransform.sizeDelta = new Vector2(8f, Mathf.Lerp(54f, 70f, t));
        }
        if (label != null) label.color = Color.Lerp(UIStyle.Text, Color.white, t);
    }
}
