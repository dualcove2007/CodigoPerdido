using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Jefe final El Null para la Sala Raíz (Nivel 2).
/// Requiere SpriteRenderer y Collider2D. El Collider2D del jefe debe ser Trigger.
/// La arena se activa mediante BossArena, que llama a Activate().
///
/// Orden opcional de sprites:
/// frames[0] = reposo
/// frames[1] = preparando ataque
/// frames[2] = núcleo expuesto (vulnerable)
/// frames[3] = recibiendo daño
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
public class ElNull : MonoBehaviour, IBoss
{
    [Header("Apariencia")]
    [SerializeField] private Sprite[] frames;
    [Tooltip("Si no se asigna, el jefe crea un proyectil pixelado sencillo.")]
    [SerializeField] private Sprite projectileSprite;

    [Header("Combate")]
    [SerializeField, Min(1)] private int hitsToDefeat = 6;
    [SerializeField, Min(1f)] private float vulnerableTime = 3f;
    [SerializeField, Min(0.1f)] private float contactDamageCooldown = 0.8f;
    [SerializeField, Min(0f)] private float stompTolerance = 0.45f;

    [Header("Final")]
    [SerializeField] private bool showVictoryOnDefeat = true;
    public UnityEvent onDefeated;

    private SpriteRenderer spriteRenderer;
    private Collider2D bossCollider;
    private Transform player;
    private BossHealthBar healthBar;
    private Vector3 startPosition;
    private Sprite generatedProjectile;

    private int hits;
    private bool active;
    private bool vulnerable;
    private bool defeated;
    private bool playerHitDuringWindow;
    private float nextContactDamageTime;

    private bool SecondPhase => hits >= Mathf.CeilToInt(hitsToDefeat / 2f);

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        bossCollider = GetComponent<Collider2D>();
        bossCollider.isTrigger = true;
        startPosition = transform.position;

        if (projectileSprite == null)
            generatedProjectile = CreatePixelSprite();
    }

    private void Start()
    {
        PlayerHealth health = FindFirstObjectByType<PlayerHealth>();
        if (health != null)
            player = health.transform;

        SetFrame(0);
    }

    /// <summary>Lo llama BossArena cuando el jugador entra en la Sala Raíz.</summary>
    public void Activate()
    {
        if (active || defeated)
            return;

        active = true;
        healthBar = BossHealthBar.Create("EL NULL — NÚCLEO DEL SISTEMA", hitsToDefeat);
        healthBar.SetValue(hitsToDefeat);

        AudioManager.PlayMusicTrack("music_boss");
        AudioManager.Play("boss_roar");
        StartCoroutine(BattleLoop());
    }

    private IEnumerator BattleLoop()
    {
        yield return new WaitForSeconds(1.5f);

        while (!defeated)
        {
            yield return SecondPhase ? SecondPhaseAttack() : FirstPhaseAttack();
            yield return OpenCore();

            if (playerHitDuringWindow)
            {
                playerHitDuringWindow = false;
                yield return Hurt();
                if (hits >= hitsToDefeat)
                {
                    yield return Defeat();
                    yield break;
                }
            }

            yield return new WaitForSeconds(0.65f);
        }
    }

    // Primera fase: una secuencia de proyectiles dirigidos al jugador.
    private IEnumerator FirstPhaseAttack()
    {
        SetFrame(1);
        AudioManager.Play("boss_charge");
        yield return new WaitForSeconds(0.8f);

        if (player != null)
        {
            Vector2 origin = transform.position + Vector3.up * 0.7f;
            Vector2 direction = ((Vector2)player.position - origin).normalized;

            for (int i = -1; i <= 1; i++)
            {
                Vector2 spread = Rotate(direction, i * 14f);
                BossProjectile.Spawn(GetProjectile(), origin, spread * 7f,
                    0f, 1, 4f);
                yield return new WaitForSeconds(0.18f);
            }
        }

        SetFrame(0);
        yield return new WaitForSeconds(0.45f);
    }

    // Segunda fase: ráfaga horizontal y proyectiles que caen desde arriba.
    private IEnumerator SecondPhaseAttack()
    {
        SetFrame(1);
        AudioManager.Play("boss_charge");
        yield return new WaitForSeconds(0.55f);

        Vector2 origin = transform.position + Vector3.up * 0.5f;
        for (int i = -1; i <= 1; i++)
        {
            BossProjectile.Spawn(GetProjectile(),
                origin + Vector2.up * (i * 0.45f),
                new Vector2(i == 0 ? -8f : -6.5f, i * 1.2f),
                0f, 1, 3.5f);
        }

        if (player != null)
        {
            Vector2 rainOrigin = new Vector2(player.position.x + Random.Range(-2.5f, 2.5f), transform.position.y + 4f);
            BossProjectile.Spawn(GetProjectile(), rainOrigin,
                new Vector2(0f, -2f), 0f, 1, 3f);
        }

        AudioManager.Play("slam");
        yield return new WaitForSeconds(0.9f);
        SetFrame(0);
    }

    private IEnumerator OpenCore()
    {
        vulnerable = true;
        SetFrame(2);
        AudioManager.Play("boss_eye");

        float elapsed = 0f;
        while (elapsed < vulnerableTime && vulnerable && !playerHitDuringWindow)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }

        vulnerable = false;
        if (!playerHitDuringWindow)
            SetFrame(0);
    }

    private IEnumerator Hurt()
    {
        SetFrame(3);
        AudioManager.Play("boss_hit");
        yield return new WaitForSeconds(0.55f);
        SetFrame(0);
    }

    private IEnumerator Defeat()
    {
        defeated = true;
        vulnerable = false;

        if (healthBar != null)
            healthBar.Hide();

        AudioManager.Play("boss_explosion");

        Color[] palette =
        {
            new Color(0.35f, 1f, 1f),
            new Color(0.65f, 0.3f, 1f),
            new Color(1f, 0.25f, 0.8f),
            Color.white
        };

        for (int i = 0; i < 5; i++)
        {
            BossProjectile.Burst(transform.position, 16, palette);
            yield return new WaitForSeconds(0.18f);
        }

        BossProjectile.Burst(transform.position, 40, palette);
        spriteRenderer.enabled = false;
        bossCollider.enabled = false;

        onDefeated?.Invoke();
        AudioManager.RestoreSceneMusic();

        yield return new WaitForSeconds(0.8f);

        if (showVictoryOnDefeat)
            GameFlow.ShowVictory();

        Destroy(gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!active || defeated || Time.time < nextContactDamageTime)
            return;

        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null)
            return;

        PlayerController controller = health.GetComponent<PlayerController>();
        float playerFeet = other.bounds.min.y;
        float bossTop = bossCollider.bounds.max.y;

        bool stomp = controller != null &&
                     playerFeet >= bossTop - stompTolerance &&
                     controller.VerticalVelocity <= 0.5f;

        if (stomp)
        {
            nextContactDamageTime = Time.time + 0.45f;
            controller.Bounce();

            if (vulnerable)
            {
                hits++;
                playerHitDuringWindow = true;
                vulnerable = false;

                if (healthBar != null)
                    healthBar.SetValue(hitsToDefeat - hits);
            }
            else
            {
                AudioManager.Play("block");
            }
        }
        else
        {
            nextContactDamageTime = Time.time + contactDamageCooldown;
            health.TakeDamage(1, transform.position);
        }
    }

    private void SetFrame(int index)
    {
        if (frames != null && index >= 0 && index < frames.Length && frames[index] != null)
            spriteRenderer.sprite = frames[index];
    }

    private Sprite GetProjectile()
    {
        return projectileSprite != null ? projectileSprite : generatedProjectile;
    }

    private static Vector2 Rotate(Vector2 vector, float degrees)
    {
        float radians = degrees * Mathf.Deg2Rad;
        float sin = Mathf.Sin(radians);
        float cos = Mathf.Cos(radians);
        return new Vector2(vector.x * cos - vector.y * sin,
                           vector.x * sin + vector.y * cos).normalized;
    }

    private static Sprite CreatePixelSprite()
    {
        Texture2D texture = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[64];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color(0.35f, 0.95f, 1f, 1f);

        texture.SetPixels(pixels);
        texture.Apply();

        return Sprite.Create(texture, new Rect(0, 0, 8, 8),
            new Vector2(0.5f, 0.5f), 100f);
    }

}
