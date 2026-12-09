using UnityEngine;

/// <summary>
/// Checkpoint: al tocarlo guarda el punto de reaparición del jugador y cambia de sprite.
/// Requiere un Collider2D con "Is Trigger" activado.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Header("Sprites")]
    public Sprite inactiveSprite;
    public Sprite activeSprite;

    [Header("Reaparición")]
    [Tooltip("Dónde aparece el jugador respecto al checkpoint (el pivote del jugador está en su centro).")]
    public Vector2 respawnOffset = new Vector2(0f, 0.7f);
    public bool healOnActivate = false;

    private SpriteRenderer sr;
    private bool active;

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        if (sr != null && inactiveSprite != null) sr.sprite = inactiveSprite;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (active) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        active = true;
        AudioManager.Play("checkpoint");
        health.SetRespawnPoint(transform.position + (Vector3)respawnOffset);
        if (sr != null && activeSprite != null) sr.sprite = activeSprite;
        if (healOnActivate) health.Heal(health.maxHealth);

        Debug.Log("[Checkpoint] Guardado.");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position + (Vector3)respawnOffset, 0.15f);
    }
}
