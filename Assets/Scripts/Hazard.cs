using UnityEngine;

/// <summary>
/// Obstáculo que hace daño al tocarlo: pinchos de cables, descargas eléctricas...
/// Requiere un Collider2D con "Is Trigger" activado.
/// - Pinchos: déjalo sin "intermittent".
/// - Descarga eléctrica: activa "intermittent" (se enciende y apaga solo, con aviso parpadeante).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Hazard : MonoBehaviour
{
    [Header("Daño")]
    public int damage = 1;

    [Header("Intermitente (descargas)")]
    public bool intermittent = false;
    public float onTime = 1.5f;
    public float offTime = 1.5f;
    [Tooltip("Desfase para que varias descargas no se enciendan a la vez.")]
    public float startOffset = 0f;
    [Tooltip("Segundos antes de encenderse en los que parpadea como aviso.")]
    public float warnTime = 0.4f;

    private Collider2D col;
    private SpriteRenderer[] renderers;
    private bool isOn = true;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        renderers = GetComponentsInChildren<SpriteRenderer>();
    }

    private void Update()
    {
        if (!intermittent) return;

        float cycle = onTime + offTime;
        float t = (Time.time + startOffset) % cycle;

        bool on = t < onTime;
        bool warning = !on && t > cycle - warnTime;

        if (on != isOn)
        {
            isOn = on;
            if (on && Camera.main != null && Mathf.Abs(Camera.main.transform.position.x - transform.position.x) < 12f)
                AudioManager.Play("zap", 0.6f);
            col.enabled = on;
        }

        bool blink = ((int)(Time.time * 14f)) % 2 == 0;
        bool visible = on || (warning && blink);
        foreach (var r in renderers) r.enabled = visible;
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health != null) health.TakeDamage(damage, transform.position);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health != null) health.TakeDamage(damage, transform.position);
    }
}
