using UnityEngine;

/// <summary>Aparición suave (fundido + pequeño zoom) usando tiempo sin escala (sirve en pausa y Game Over).</summary>
public class UIFadeIn : MonoBehaviour
{
    public float duration = 0.35f;
    public float fromScale = 0.94f;
    private CanvasGroup cg;
    private float t;

    private void OnEnable()
    {
        cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        t = 0f;
        Apply();
    }

    private void Update()
    {
        if (t >= 1f) return;
        t = Mathf.Clamp01(t + Time.unscaledDeltaTime / Mathf.Max(0.01f, duration));
        Apply();
    }

    private void Apply()
    {
        float e = 1f - Mathf.Pow(1f - t, 3f);          // ease-out
        cg.alpha = e;
        float s = Mathf.Lerp(fromScale, 1f, e);
        transform.localScale = new Vector3(s, s, 1f);
    }
}
