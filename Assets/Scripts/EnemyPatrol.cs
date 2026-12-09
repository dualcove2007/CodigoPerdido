using UnityEngine;

/// <summary>
/// Enemigo que patrulla de izquierda a derecha (Bug Rastrero).
/// - Si lo tocas de lado, el jugador pierde vida.
/// - Si lo pisas desde arriba, el enemigo se aplasta y el jugador rebota.
/// Requiere: Rigidbody2D (Dynamic, Freeze Rotation Z) + un Collider2D.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class EnemyPatrol : MonoBehaviour
{
    [Header("Patrulla")]
    public float speed = 2f;
    [Tooltip("Cuánto se aleja (en unidades) hacia cada lado de donde empieza.")]
    public float patrolDistance = 3f;
    public bool turnAtEdges = true;
    public bool turnAtWalls = true;
    public LayerMask groundLayer;

    [Header("Daño")]
    public int damage = 1;
    [Tooltip("Qué tan por debajo de su borde superior cuenta todavía como 'pisotón'.")]
    public float stompTolerance = 0.2f;

    [Header("Visual")]
    public SpriteRenderer spriteRenderer;
    public Sprite squashedSprite;
    public float deathDelay = 0.3f;
    [Tooltip("Marca esto si el dibujo original mira a la derecha (los sprites de este proyecto sí).")]
    public bool spriteFacesRight = true;

    private Rigidbody2D rb;
    private Collider2D col;
    private SimpleSpriteAnimator anim;

    private float startX;
    private int dir = 1;
    private bool dead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        anim = GetComponent<SimpleSpriteAnimator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        startX = transform.position.x;
    }

    private void Update()
    {
        if (dead || spriteRenderer == null) return;
        spriteRenderer.flipX = spriteFacesRight ? dir < 0 : dir > 0;
    }

    private void FixedUpdate()
    {
        if (dead) return;

        // Límites de la patrulla
        float dx = transform.position.x - startX;
        if (dx > patrolDistance) dir = -1;
        else if (dx < -patrolDistance) dir = 1;

        Bounds b = col.bounds;

        // ¿Se acaba la plataforma adelante?
        if (turnAtEdges)
        {
            Vector2 origin = new Vector2(b.center.x + dir * (b.extents.x + 0.05f), b.min.y + 0.1f);
            if (!Physics2D.Raycast(origin, Vector2.down, 0.4f, groundLayer))
                dir = -dir;
        }

        // ¿Hay una pared adelante?
        if (turnAtWalls)
        {
            Vector2 origin = new Vector2(b.center.x + dir * b.extents.x, b.center.y);
            if (Physics2D.Raycast(origin, Vector2.right * dir, 0.1f, groundLayer))
                dir = -dir;
        }

        rb.linearVelocity = new Vector2(dir * speed, rb.linearVelocity.y);
    }

    private void OnCollisionEnter2D(Collision2D c) { HandleContact(c); }
    private void OnCollisionStay2D(Collision2D c) { HandleContact(c); }

    private void HandleContact(Collision2D c)
    {
        if (dead) return;

        PlayerHealth health = c.collider.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        float playerFeet = c.collider.bounds.min.y;
        float enemyTop = col.bounds.max.y;

        if (playerFeet >= enemyTop - stompTolerance)
        {
            // Pisotón
            PlayerController player = health.GetComponent<PlayerController>();
            if (player != null) player.Bounce();
            Die();
        }
        else
        {
            health.TakeDamage(damage, transform.position);
        }
    }

    public void Die()
    {
        if (dead) return;
        dead = true;
        AudioManager.Play("stomp");

        if (anim != null) anim.enabled = false;
        if (squashedSprite != null && spriteRenderer != null) spriteRenderer.sprite = squashedSprite;

        col.enabled = false;
        rb.linearVelocity = Vector2.zero;
        rb.simulated = false;

        Destroy(gameObject, deathDelay);
    }

    private void OnDrawGizmosSelected()
    {
        // Muestra el recorrido de la patrulla
        float cx = Application.isPlaying ? startX : transform.position.x;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(new Vector3(cx - patrolDistance, transform.position.y, 0f),
                        new Vector3(cx + patrolDistance, transform.position.y, 0f));
    }
}
