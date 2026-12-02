using UnityEngine;

/// <summary>
/// Cámara que sigue al jugador con suavizado y se queda dentro de los límites del nivel.
/// Ponlo en la Main Camera (ortográfica).
/// </summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothTime = 0.15f;
    public Vector2 offset = new Vector2(0f, 1f);

    [Header("Límites del nivel (en unidades de Unity)")]
    public bool useBounds = true;
    public float levelLeft = 0f;
    public float levelRight = 96f;    // 9600 px / 100 PPU
    public float levelBottom = 0f;
    public float levelTop = 10.8f;    // 1080 px / 100 PPU

    private Vector3 velocity;
    private Camera cam;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desired = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            transform.position.z);

        if (useBounds && cam != null)
        {
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;

            // Si el nivel es más pequeño que la vista, se centra en vez de romperse
            desired.x = levelRight - levelLeft <= halfW * 2f
                ? (levelLeft + levelRight) * 0.5f
                : Mathf.Clamp(desired.x, levelLeft + halfW, levelRight - halfW);

            desired.y = levelTop - levelBottom <= halfH * 2f
                ? (levelBottom + levelTop) * 0.5f
                : Mathf.Clamp(desired.y, levelBottom + halfH, levelTop - halfH);
        }

        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
    }
}
