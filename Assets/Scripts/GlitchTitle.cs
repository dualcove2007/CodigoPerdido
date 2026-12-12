using TMPro;
using UnityEngine;

/// <summary>Efecto glitch del título: dos copias de colores que se desplazan en ráfagas + cursor parpadeante.</summary>
public class GlitchTitle : MonoBehaviour
{
    private RectTransform main;
    private TMP_Text a, b, tagline;
    private Vector2 home;
    private float nextBurst, burstEnd, nextBlink;
    private bool cursor = true;
    private string tagBase;

    public void Setup(RectTransform main, TMP_Text ghostA, TMP_Text ghostB, TMP_Text tagline)
    {
        this.main = main; a = ghostA; b = ghostB; this.tagline = tagline;
        home = main.anchoredPosition;
        if (this.tagline != null) tagBase = this.tagline.text.TrimEnd('_');
        nextBurst = Time.unscaledTime + 1.5f;
    }

    private void Update()
    {
        if (main == null || a == null || b == null) return;
        float now = Time.unscaledTime;

        if (now >= nextBurst) { burstEnd = now + Random.Range(0.10f, 0.22f); nextBurst = now + Random.Range(2.2f, 4.5f); }

        Vector2 offA, offB;
        if (now < burstEnd)
        {
            offA = new Vector2(Random.Range(-16f, -4f), Random.Range(-5f, 5f));
            offB = new Vector2(Random.Range(4f, 16f), Random.Range(-5f, 5f));
            main.anchoredPosition = home + new Vector2(Random.Range(-3f, 3f), 0f);
        }
        else
        {
            offA = new Vector2(-3f, 0f);     // desfase mínimo permanente (borde cromático sutil)
            offB = new Vector2(3f, 0f);
            main.anchoredPosition = home;
        }
        a.rectTransform.anchoredPosition = home + offA;
        b.rectTransform.anchoredPosition = home + offB;

        if (tagline != null && now >= nextBlink)
        {
            nextBlink = now + 0.5f;
            cursor = !cursor;
            tagline.text = tagBase + (cursor ? "_" : " ");
        }
    }
}
