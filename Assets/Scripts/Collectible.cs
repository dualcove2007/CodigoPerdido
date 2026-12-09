using UnityEngine;

public enum CollectibleType { Coin, Fragment, Battery }

/// <summary>
/// Objeto recogible: moneda, fragmento de código o batería (cura vida).
/// Requiere un Collider2D con "Is Trigger" activado.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Collectible : MonoBehaviour
{
    public CollectibleType type = CollectibleType.Coin;
    [Tooltip("Monedas que suma, o vida que cura si es batería.")]
    public int value = 1;

    [Header("Flotar (opcional)")]
    public float bobHeight = 0.08f;
    public float bobSpeed = 3f;

    private Vector3 startPos;
    private float phase;
    private bool collected;

    private void Awake()
    {
        startPos = transform.position;
        phase = Random.Range(0f, 6.28f);
    }

    private void Update()
    {
        if (collected || bobHeight <= 0f) return;
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        switch (type)
        {
            case CollectibleType.Coin:
                AudioManager.Play("coin", 0.8f, Random.Range(0.95f, 1.08f));
                if (GameManager.Instance != null) GameManager.Instance.AddCoins(value);
                else Debug.LogWarning("[Collectible] No hay GameManager en la escena.", this);
                break;

            case CollectibleType.Fragment:
                AudioManager.Play("fragment");
                if (GameManager.Instance != null) GameManager.Instance.AddFragment();
                else Debug.LogWarning("[Collectible] No hay GameManager en la escena.", this);
                break;

            case CollectibleType.Battery:
                if (health.Current >= health.maxHealth) return;   // con vida completa no se gasta
                AudioManager.Play("battery");
                health.Heal(value);
                break;
        }

        collected = true;
        Destroy(gameObject);
    }
}
