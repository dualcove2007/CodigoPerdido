using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plataforma móvil: va de A a B y vuelve. El jugador que está encima se mueve con ella.
/// Requiere: Collider2D (NO trigger) y SpriteRenderer. El Rigidbody2D se añade solo (Kinematic).
/// Mueve el objeto "PuntoB" (hijo opcional) o usa 'offset' para definir hasta dónde llega.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour
{
    [Header("Recorrido")]
    [Tooltip("Desplazamiento desde la posición inicial hasta el punto B (en unidades).")]
    public Vector2 offset = new Vector2(4f, 0f);
    public float speed = 2f;
    [Tooltip("Segundos de espera en cada extremo.")]
    public float waitTime = 0.5f;
    [Tooltip("Desfase inicial en segundos, para que varias plataformas no vayan sincronizadas.")]
    public float startDelay = 0f;

    private Rigidbody2D rb;
    private Vector2 a, b, target;
    private float waitTimer;
    private readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        a = rb.position;
        b = a + offset;
        target = b;
        waitTimer = startDelay;
    }

    private void FixedUpdate()
    {
        if (Time.timeScale == 0f) return;

        if (waitTimer > 0f) { waitTimer -= Time.fixedDeltaTime; return; }

        Vector2 old = rb.position;
        Vector2 next = Vector2.MoveTowards(old, target, speed * Time.fixedDeltaTime);
        rb.MovePosition(next);

        // Arrastra a quien esté encima
        Vector2 delta = next - old;
        foreach (var r in riders)
            if (r != null) r.position += delta;

        if (next == target)
        {
            target = (target == b) ? a : b;
            waitTimer = waitTime;
        }
    }

    private void OnCollisionEnter2D(Collision2D c)
    {
        if (c.rigidbody == null || c.rigidbody.bodyType != RigidbodyType2D.Dynamic) return;
        // Solo si lo pisan desde arriba
        foreach (var p in c.contacts)
            if (p.normal.y < -0.5f) { riders.Add(c.rigidbody); return; }
    }

    private void OnCollisionExit2D(Collision2D c)
    {
        if (c.rigidbody != null) riders.Remove(c.rigidbody);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 start = Application.isPlaying ? (Vector3)a : transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(start, start + (Vector3)offset);
        Gizmos.DrawWireSphere(start + (Vector3)offset, 0.25f);
    }
}
