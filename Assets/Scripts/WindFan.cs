using UnityEngine;

/// <summary>
/// Ventilador gigante: empuja al jugador mientras está dentro de su zona.
/// Requiere: Collider2D con "Is Trigger" activado (la zona de viento).
/// Puede ser intermitente (se enciende y apaga).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class WindFan : MonoBehaviour
{
    [Header("Viento")]
    [Tooltip("Dirección del empuje. (1,0) derecha, (-1,0) izquierda, (0,1) arriba.")]
    public Vector2 direction = Vector2.right;
    [Tooltip("Fuerza horizontal: unidades por segundo.")]
    public float pushSpeed = 3f;
    [Tooltip("Fuerza vertical (solo si la dirección tiene componente Y).")]
    public float liftAccel = 25f;
    public float maxUpSpeed = 8f;

    [Header("Intermitente (opcional)")]
    public bool intermittent = false;
    public float onTime = 3f;
    public float offTime = 2f;
    public float startOffset = 0f;

    [Header("Visual (opcional)")]
    [Tooltip("Objeto que gira (las aspas). Se detiene cuando el ventilador se apaga.")]
    public Transform blades;
    public float spinSpeed = 360f;

    private bool IsOn()
    {
        if (!intermittent) return true;
        float cycle = onTime + offTime;
        return ((Time.time + startOffset) % cycle) < onTime;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (blades != null && IsOn())
            blades.Rotate(0f, 0f, -spinSpeed * Time.deltaTime);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (Time.timeScale == 0f || !IsOn()) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        var rb = player.GetComponent<Rigidbody2D>();
        Vector2 dir = direction.normalized;

        // El PlayerController pisa la velocidad X cada frame, así que el empuje horizontal se hace moviendo la posición.
        rb.position += new Vector2(dir.x * pushSpeed * Time.fixedDeltaTime, 0f);

        // Vertical: sí se puede por velocidad
        if (Mathf.Abs(dir.y) > 0.01f)
        {
            float vy = rb.linearVelocity.y + dir.y * liftAccel * Time.fixedDeltaTime;
            if (dir.y > 0f) vy = Mathf.Min(vy, maxUpSpeed);
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, vy);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 c = transform.position;
        Gizmos.DrawLine(c, c + (Vector3)(direction.normalized * 2f));
    }
}
