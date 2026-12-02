using UnityEngine;

/// <summary>
/// Pixel flota detrás del protagonista con un vaivén suave.
/// Ponlo en el objeto Pixel. NO necesita Rigidbody ni collider propio:
/// si tiene un Rigidbody2D, el script lo deja en Kinematic y sin gravedad para que no se caiga.
/// Si quieres que además hable, añade un NPCInteractable (con "autoStart") en un objeto hijo.
/// </summary>
public class PixelCompanion : MonoBehaviour
{
    public Transform target;
    [Tooltip("Posición respecto al jugador. La X se invierte según hacia dónde mire.")]
    public Vector2 offset = new Vector2(-1.2f, 1.6f);
    public float followSpeed = 4f;
    public float bobHeight = 0.15f;
    public float bobSpeed = 3f;

    private SpriteRenderer playerSprite;
    private SpriteRenderer mySprite;

    private void Awake()
    {
        // Pixel flota: nunca debe caerse por la gravedad
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void Start()
    {
        mySprite = GetComponentInChildren<SpriteRenderer>();
        if (target == null)
        {
            PlayerController p = FindFirstObjectByType<PlayerController>();
            if (p != null) target = p.transform;
        }
        if (target != null)
        {
            playerSprite = target.GetComponentInChildren<SpriteRenderer>();
            transform.position = DesiredPosition(false);   // aparece ya junto al jugador
        }
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = DesiredPosition(true);
        float k = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desired, k);

        if (mySprite != null) mySprite.flipX = playerSprite != null && playerSprite.flipX;
    }

    private Vector3 DesiredPosition(bool withBob)
    {
        bool facingLeft = playerSprite != null && playerSprite.flipX;
        float sign = facingLeft ? -1f : 1f;

        Vector3 desired = target.position + new Vector3(offset.x * sign, offset.y, 0f);
        if (withBob) desired.y += Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        desired.z = transform.position.z;
        return desired;
    }
}
