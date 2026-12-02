using UnityEngine;

/// <summary>
/// Crea paredes invisibles en los bordes del nivel para que el jugador y los enemigos no se salgan.
/// Ponlo en un objeto vacío "LevelBounds". Las medidas están en unidades de Unity
/// (nivel de 9600 x 1080 px con 100 PPU = 96 x 10.8).
/// </summary>
public class LevelBounds : MonoBehaviour
{
    [Header("Límites del nivel")]
    public float left = 0f;
    public float right = 96f;
    public float bottom = 0f;
    public float top = 10.8f;

    [Header("Paredes")]
    public float wallThickness = 1f;
    [Tooltip("Cuánto sobresalen las paredes por arriba y por abajo del nivel.")]
    public float extraHeight = 20f;
    public bool ceiling = false;

    private void Awake()
    {
        // Sin fricción, para que el jugador no se quede pegado a la pared
        PhysicsMaterial2D slippery = new PhysicsMaterial2D("SinFriccion")
        {
            friction = 0f,
            bounciness = 0f
        };

        float height = (top - bottom) + extraHeight;
        float midY = (top + bottom) * 0.5f;

        CreateWall("Pared izquierda", new Vector2(left - wallThickness * 0.5f, midY),
                   new Vector2(wallThickness, height), slippery);
        CreateWall("Pared derecha", new Vector2(right + wallThickness * 0.5f, midY),
                   new Vector2(wallThickness, height), slippery);

        if (ceiling)
        {
            float width = (right - left) + wallThickness * 2f;
            CreateWall("Techo", new Vector2((left + right) * 0.5f, top + wallThickness * 0.5f),
                       new Vector2(width, wallThickness), slippery);
        }
    }

    private void CreateWall(string wallName, Vector2 position, Vector2 size, PhysicsMaterial2D material)
    {
        GameObject go = new GameObject(wallName);
        go.transform.SetParent(transform);
        go.transform.position = position;

        int groundLayer = LayerMask.NameToLayer("Ground");
        if (groundLayer >= 0) go.layer = groundLayer;   // así los enemigos también dan la vuelta en ellas

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = size;
        box.sharedMaterial = material;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
        Vector3 center = new Vector3((left + right) * 0.5f, (top + bottom) * 0.5f, 0f);
        Vector3 size = new Vector3(right - left, top - bottom, 0f);
        Gizmos.DrawWireCube(center, size);
    }
}
