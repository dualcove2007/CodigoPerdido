using UnityEngine;

/// <summary>
/// Plataforma glitch: aparece y desaparece cada 'interval' segundos.
/// Parpadea poco antes de desaparecer para avisar al jugador.
/// Va en el objeto de la plataforma (con su Collider2D y SpriteRenderer; también vale en hijos).
/// Usa el reloj del juego, así que se detiene con la pausa.
/// </summary>
public class GlitchPlatform : MonoBehaviour
{
    [Tooltip("Segundos visible y segundos invisible.")]
    public float interval = 2f;
    [Tooltip("Desfase para que varias plataformas no estén sincronizadas.")]
    public float startOffset = 0f;
    public bool startVisible = true;
    public float warnTime = 0.5f;
    [Range(0f, 1f)] public float ghostAlpha = 0f;

    private Collider2D[] cols;
    private SpriteRenderer[] srs;
    private bool lastSolid = true;

    private void Awake()
    {
        cols = GetComponentsInChildren<Collider2D>();
        srs = GetComponentsInChildren<SpriteRenderer>();
    }

    // Solo suena si la plataforma esta cerca de la camara (si no, sonarian todas a la vez)
    private bool IsNearCamera()
    {
        Camera cam = Camera.main;
        return cam != null && Mathf.Abs(cam.transform.position.x - transform.position.x) < 12f;
    }

    private void Update()
    {
        float period = interval * 2f;
        float t = (Time.time + startOffset + (startVisible ? 0f : interval)) % period;

        bool solid = t < interval;
        bool warning = solid && t > interval - warnTime;

        if (solid != lastSolid)
        {
            lastSolid = solid;
            if (IsNearCamera()) AudioManager.Play("glitch", 0.5f);
            foreach (var c in cols) c.enabled = solid;
        }

        float alpha = solid ? 1f : ghostAlpha;
        if (warning) alpha = ((int)(Time.time * 14f)) % 2 == 0 ? 1f : 0.25f;

        foreach (var s in srs)
        {
            Color col = s.color;
            col.a = alpha;
            s.color = col;
        }
    }
}
