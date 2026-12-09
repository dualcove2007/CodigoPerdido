using UnityEngine;

/// <summary>
/// Bug Volador (nivel 2): va y viene en horizontal mientras sube y baja en onda de seno.
/// - Si lo tocas de lado/abajo, el jugador pierde vida.
/// - Si lo pisas desde arriba, muere y el jugador rebota.
/// Requiere: Rigidbody2D + Collider2D (NO trigger). El script lo deja en Kinematic y sin gravedad.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class FlyingEnemy : MonoBehaviour
{
    [Header("Vuelo")]
    public float speed = 2.5f;
    [Tooltip("Cuánto se aleja hacia cada lado de donde empieza.")]
    public float patrolDistance = 4f;
    [Tooltip("Altura de la onda (arriba y abajo).")]
    public float amplitude = 1.2f;
    [Tooltip("Qué tan rápido oscila.")]
    public float frequency = 2f;

    [Header("Daño")]
    public int damage = 1;
    public float stompTolerance = 0.2f;

    [Header("Visual")]
    public SpriteRenderer spriteRenderer;
    public bool spriteFacesRight = true;
    public float deathDelay = 0.3f;

    private Rigidbody2D rb;
    private Collider2D col;
    private SimpleSpriteAnimator anim;
    private Vector2 startPos;
    private float x;
    private float wave;
    private int dir = 1;
    private bool dead;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        anim = GetComponent<SimpleSpriteAnimator>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        startPos = transform.position;
        x = startPos.x;
    }

    private void Update()
    {
        if (dead || spriteRenderer == null) return;
        spriteRenderer.flipX = spriteFacesRight ? dir < 0 : dir > 0;
    }

    private void FixedUpdate()
    {
        if (dead) return;

        x += dir * speed * Time.fixedDeltaTime;
        if (x > startPos.x + patrolDistance) dir = -1;
        else if (x < startPos.x - patrolDistance) dir = 1;

        wave += Time.fixedDeltaTime * frequency;
        float y = startPos.y + Mathf.Sin(wave) * amplitude;

        rb.MovePosition(new Vector2(x, y));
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
        AudioManager.Play("enemy_die");
        if (anim != null) anim.enabled = false;
        col.enabled = false;
        rb.simulated = false;
        Destroy(gameObject, deathDelay);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 c = Application.isPlaying ? (Vector3)startPos : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(c + Vector3.left * patrolDistance, c + Vector3.right * patrolDistance);
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireCube(c, new Vector3(patrolDistance * 2f, amplitude * 2f, 0f));
    }
}
