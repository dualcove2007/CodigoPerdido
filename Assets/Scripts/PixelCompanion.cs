using UnityEngine;

/// <summary>
/// Pixel flota detrás del protagonista con un vaivén suave.
/// Ponlo en el objeto Pixel. NO necesita Rigidbody ni collider propio.
///
/// Es "a prueba de caídas":
/// - Si Pixel (o un hijo suyo) tiene un Rigidbody2D, se deja en Kinematic y sin gravedad.
/// - Todos sus colliders pasan a ser Trigger, así que nunca chocan con el suelo ni con el jugador.
/// - Si por cualquier motivo se aleja demasiado del jugador (o cae bajo el nivel),
///   se teletransporta de vuelta junto a él.
/// - Si pierde al jugador, lo vuelve a buscar solo.
/// Si quieres que además hable, añade un NPCInteractable (con "autoStart") en un objeto hijo.
/// </summary>
[DefaultExecutionOrder(500)]
[DisallowMultipleComponent]
public class PixelCompanion : MonoBehaviour
{
    public Transform target;
    [Tooltip("Posición respecto al jugador. La X se invierte según hacia dónde mire.")]
    public Vector2 offset = new Vector2(-1.2f, 1.6f);
    public float followSpeed = 4f;
    public float bobHeight = 0.15f;
    public float bobSpeed = 3f;

    [Header("Seguridad")]
    [Tooltip("Si Pixel queda más lejos que esto del punto donde debería estar, reaparece junto al jugador.")]
    public float maxDistance = 8f;
    [Tooltip("Si Pixel baja de esta altura (Y), reaparece junto al jugador.")]
    public float minY = -3f;

    private SpriteRenderer playerSprite;
    private SpriteRenderer mySprite;

    private void Awake()
    {
        MakeWeightless();
    }

    private void Start()
    {
        mySprite = GetComponentInChildren<SpriteRenderer>();
        FindTarget();
        SnapToTarget();
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            FindTarget();
            if (target == null) return;
            SnapToTarget();
        }

        Vector3 desired = DesiredPosition(true);

        // Red de seguridad: si algo lo sacó de su sitio, vuelve de golpe
        bool tooFar = (desired - transform.position).sqrMagnitude > maxDistance * maxDistance;
        bool fell = transform.position.y < minY;
        if (tooFar || fell)
        {
            if (fell) Debug.LogWarning("[Pixel] Estaba cayendo (Y=" + transform.position.y.ToString("0.0") + "). Lo regresé junto al jugador.", this);
            SnapToTarget();
            return;
        }

        float k = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, desired, k);

        if (mySprite != null) mySprite.flipX = playerSprite != null && playerSprite.flipX;
    }

    /// <summary>Pixel flota: sin física de ningún tipo (nada que lo haga caer, empujar o atravesar el suelo).</summary>
    private void MakeWeightless()
    {
        // 1) Si Pixel cuelga de un objeto con física, se suelta para moverse libre
        if (transform.parent != null && transform.parent.GetComponentInParent<Rigidbody2D>() != null)
        {
            Debug.LogWarning("[Pixel] Estaba dentro de un objeto con Rigidbody2D (" + transform.parent.name + "). Lo saqué de ahí.", this);
            transform.SetParent(null, true);
        }

        // 2) Sus propios Rigidbody2D se eliminan: Pixel se mueve solo por script
        foreach (Rigidbody2D rb in GetComponentsInChildren<Rigidbody2D>(true))
        {
            Debug.LogWarning("[Pixel] Tenía un Rigidbody2D (" + rb.bodyType + ", gravedad " + rb.gravityScale + "). Lo quité para que no caiga.", rb.gameObject);
            Destroy(rb);
        }

        // 3) Sus colliders no chocan con nada (las zonas de diálogo siguen funcionando como trigger)
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>(true))
            c.isTrigger = true;
    }

    private void FindTarget()
    {
        if (target == null)
        {
            PlayerController p = FindFirstObjectByType<PlayerController>();
            if (p != null) target = p.transform;
        }
        if (target != null && playerSprite == null)
            playerSprite = target.GetComponentInChildren<SpriteRenderer>();
    }

    private void SnapToTarget()
    {
        if (target == null) return;
        transform.position = DesiredPosition(false);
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
