using UnityEngine;

/// <summary>
/// Proyectil de jefe: onda de choque, bloques de píxeles, mensajes de error y partículas.
/// Se crea por código con BossProjectile.Spawn(...). Mueve el objeto sin físicas.
/// </summary>
public class BossProjectile : MonoBehaviour
{
    private Vector2 velocity;
    private float gravity;
    private int damage;
    private float life;
    private float floorY = float.NegativeInfinity;
    private float spin;
    /// <summary>Ignora colisiones con cosas de la capa Ground cuya cara de arriba esté por debajo de esta Y (el suelo, para las ondas).</summary>
    public float ignoreBelowY = float.NegativeInfinity;

    private static Sprite pixelSprite;

    public static BossProjectile Spawn(Sprite sprite, Vector2 pos, Vector2 vel, float gravity, int damage, float life,
                                       bool flipX = false, float floorY = float.NegativeInfinity, float spin = 0f)
    {
        var go = new GameObject("BossProjectile");
        go.transform.position = pos;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 6;
        sr.flipX = flipX;

        if (damage > 0 && sprite != null)
        {
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = sprite.bounds.size * 0.8f;
        }

        var p = go.AddComponent<BossProjectile>();
        p.velocity = vel; p.gravity = gravity; p.damage = damage; p.life = life; p.floorY = floorY; p.spin = spin;
        return p;
    }

    /// <summary>Explosión de cuadritos de colores (sin daño).</summary>
    public static void Burst(Vector2 pos, int count, Color[] palette)
    {
        if (pixelSprite == null)
        {
            var tex = new Texture2D(4, 4);
            tex.filterMode = FilterMode.Point;
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            tex.SetPixels(px); tex.Apply();
            pixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        }
        for (int i = 0; i < count; i++)
        {
            Vector2 v = new Vector2(Random.Range(-6f, 6f), Random.Range(2f, 10f));
            var p = Spawn(pixelSprite, pos + Random.insideUnitCircle * 0.5f, v, 14f, 0, Random.Range(0.8f, 1.6f));
            var sr = p.GetComponent<SpriteRenderer>();
            sr.color = palette[Random.Range(0, palette.Length)];
            sr.sortingOrder = 20;
            p.transform.localScale = Vector3.one * Random.Range(2f, 5f);
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        float dt = Time.deltaTime;
        velocity.y -= gravity * dt;
        transform.position += (Vector3)(velocity * dt);
        if (spin != 0f) transform.Rotate(0, 0, spin * dt);

        life -= dt;
        if (life <= 0f || (gravity > 0f && velocity.y < 0f && transform.position.y <= floorY))
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (damage <= 0) return;

        // Las plataformas y el suelo (capa "Ground") sirven de cobertura: el proyectil se destruye al chocar.
        if (!other.isTrigger && other.gameObject.layer == LayerMask.NameToLayer("Ground") && other.bounds.max.y > ignoreBelowY)
        {
            Destroy(gameObject);
            return;
        }
        var ph = other.GetComponentInParent<PlayerHealth>();
        if (ph == null || ph.IsInvulnerable) return;
        ph.TakeDamage(damage, transform.position);
        Destroy(gameObject);
    }
}
