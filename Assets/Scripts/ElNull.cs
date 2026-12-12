using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Jefe final El Null (Sala Raíz, Nivel 2). 3 fases, se mueve, teletransporta y dispara en todas direcciones.
/// - Invisible y sin colisión hasta que BossArena llama a Activate().
/// - Al morir abre el LevelPortal de la escena (el portal queda bloqueado hasta entonces).
/// Frames opcionales: 0 reposo, 1 cargando ataque, 2 núcleo expuesto, 3 herido.
/// El Collider2D debe ser Trigger. Pivote del sprite = Bottom.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(Collider2D))]
public class ElNull : MonoBehaviour, IBoss
{
    [Header("Apariencia")]
    [SerializeField] private Sprite[] frames;
    [SerializeField] private Sprite projectileSprite;

    [Header("Combate")]
    [Tooltip("Golpes totales. Se reparten en 3 fases.")]
    [SerializeField, Min(3)] private int maxHits = 9;
    [SerializeField, Min(1f)] private float coreOpenTime = 3f;
    [SerializeField, Min(0.1f)] private float contactDamageCooldown = 0.8f;
    [SerializeField, Min(0f)] private float stompTolerance = 0.45f;

    [Header("Movimiento")]
    [Tooltip("Cuánto se mueve hacia la izquierda desde su posición inicial (borde derecho de la arena).")]
    [SerializeField] private float leftRange = 6f;
    [SerializeField] private float rightRange = 0.3f;
    [SerializeField] private float hoverHeight = 1.5f;

    [Header("Final")]
    public UnityEvent onDefeated;

    private SpriteRenderer sr;
    private Collider2D col;
    private Transform player;
    private BossHealthBar healthBar;
    private Vector3 home;
    private Sprite generatedProjectile;

    private int hits;
    private bool active, vulnerable, defeated, hitLanded;
    private float nextContactTime;

    private int Phase => Mathf.Min(2, hits * 3 / maxHits);
    private float MinX => home.x - leftRange;
    private float MaxX => home.x + rightRange;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
        home = transform.position;
        generatedProjectile = CreatePixelSprite();

        // Invisible hasta que empiece la pelea.
        sr.enabled = false;
        col.enabled = false;

        // El portal solo se abre al derrotarlo.
        LevelPortal portal = FindFirstObjectByType<LevelPortal>();
        if (portal != null) portal.LockUntilBoss();
    }

    private void Start()
    {
        PlayerHealth h = FindFirstObjectByType<PlayerHealth>();
        if (h != null) player = h.transform;
        SetFrame(0);
    }

    public void Activate()
    {
        if (active || defeated) return;
        active = true;
        StartCoroutine(Intro());
    }

    private IEnumerator Intro()
    {
        AudioManager.PlayMusicTrack("music_boss");
        AudioManager.Play("boss_roar");
        sr.enabled = true;
        for (int i = 0; i < 10; i++)           // aparece parpadeando (glitch)
        {
            sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(0.07f);
        }
        sr.enabled = true;
        col.enabled = true;

        healthBar = BossHealthBar.Create("EL NULL — NÚCLEO DEL SISTEMA", maxHits);
        healthBar.SetValue(maxHits);
        yield return new WaitForSeconds(0.8f);
        yield return BattleLoop();
    }

    // ---------------------------------------------------------------- bucle principal
    private IEnumerator BattleLoop()
    {
        while (!defeated)
        {
            int phase = Phase;
            if (phase == 0) yield return AttackPhase1();
            else if (phase == 1) yield return AttackPhase2();
            else yield return AttackPhase3();

            yield return OpenCore();

            if (hitLanded)
            {
                hitLanded = false;
                int before = hits - 1;
                yield return Hurt();
                if (hits >= maxHits) { yield return Defeat(); yield break; }
                if (Phase != before * 3 / maxHits) yield return PhaseShift();
            }
            yield return new WaitForSeconds(0.3f);
        }
    }

    // ---------------------------------------------------------------- ataques
    private IEnumerator AttackPhase1()
    {
        for (int round = 0; round < 2; round++)
        {
            yield return StrafeTo(RandomX(), 3.5f);
            yield return Charge(0.6f);
            yield return AimedFan(3, 16f, 6.5f);
            RandomShots(2, 5f);
            yield return new WaitForSeconds(0.4f);
        }
    }

    private IEnumerator AttackPhase2()
    {
        yield return StrafeTo(RandomX(), 5f);
        yield return Charge(0.5f);
        yield return Ring(8, 5.5f);
        yield return new WaitForSeconds(0.35f);

        yield return StrafeTo(RandomX(), 5f);
        yield return Charge(0.4f);
        yield return AimedFan(5, 14f, 7.5f);
        yield return Rain(4, 2.5f);
        yield return new WaitForSeconds(0.3f);
    }

    private IEnumerator AttackPhase3()
    {
        yield return Blink();
        yield return Charge(0.35f);
        yield return Ring(12, 6f);
        RandomShots(3, 6f);
        yield return new WaitForSeconds(0.35f);

        yield return DashAcross();

        yield return Blink();
        yield return Charge(0.3f);
        yield return AimedFan(5, 12f, 8.5f);
        yield return Rain(6, 3f);
        yield return Ring(10, 5f);
    }

    private IEnumerator Charge(float time)
    {
        SetFrame(1);
        AudioManager.Play("boss_charge");
        yield return new WaitForSeconds(time);
    }

    private IEnumerator AimedFan(int count, float spreadDeg, float speed)
    {
        Vector2 origin = Center();
        Vector2 dir = player != null ? ((Vector2)player.position + Vector2.up * 0.8f - origin).normalized : Vector2.left;
        AudioManager.Play("throw");
        for (int i = 0; i < count; i++)
        {
            float off = (i - (count - 1) / 2f) * spreadDeg;
            Shoot(origin, Rotate(dir, off) * speed, 4f);
            yield return new WaitForSeconds(0.05f);
        }
        SetFrame(0);
    }

    private IEnumerator Ring(int count, float speed)
    {
        Vector2 origin = Center();
        float start = Random.Range(0f, 360f);
        AudioManager.Play("slam");
        for (int i = 0; i < count; i++)
        {
            float a = start + i * 360f / count;
            Shoot(origin, Rotate(Vector2.right, a) * speed, 3.5f);
        }
        SetFrame(0);
        yield return new WaitForSeconds(0.4f);
    }

    private void RandomShots(int count, float speed)
    {
        Vector2 origin = Center();
        for (int i = 0; i < count; i++)
        {
            Vector2 d = Random.insideUnitCircle.normalized;
            if (d.y < -0.3f) d.y = -d.y * 0.5f;      // evita disparar demasiado al suelo
            Shoot(origin, d.normalized * speed, 3.5f);
        }
    }

    // Mensajes de error que caen desde el techo en posiciones al azar de la arena.
    private IEnumerator Rain(int count, float fallSpeed)
    {
        AudioManager.Play("glitch");
        for (int i = 0; i < count; i++)
        {
            Vector2 pos = new Vector2(Random.Range(MinX, MaxX), home.y + 6.5f);
            BossProjectile.Spawn(GetProjectile(), pos, new Vector2(0f, -fallSpeed - Random.Range(0f, 1.5f)),
                0f, 1, 4f);
            yield return new WaitForSeconds(0.22f);
        }
    }

    // Fase 3: se agacha en un extremo, avisa y cruza la arena a toda velocidad (se puede saltar).
    private IEnumerator DashAcross()
    {
        bool fromRight = transform.position.x > (MinX + MaxX) / 2f;
        float startX = fromRight ? MaxX : MinX;
        float endX = fromRight ? MinX : MaxX;

        yield return MoveTo(new Vector3(startX, home.y, 0f), 9f);
        SetFrame(1);
        AudioManager.Play("boss_charge");
        yield return Shake(0.8f);
        AudioManager.Play("slam");
        yield return MoveTo(new Vector3(endX, home.y, 0f), 13f);
        SetFrame(0);
        yield return new WaitForSeconds(0.2f);
    }

    private IEnumerator Blink()
    {
        AudioManager.Play("glitch");
        for (int i = 0; i < 6; i++)
        {
            sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(0.05f);
        }
        float x = RandomX();
        if (player != null && Mathf.Abs(x - player.position.x) < 2f)
            x = Mathf.Clamp(player.position.x + (player.position.x < (MinX + MaxX) / 2f ? 4f : -4f), MinX, MaxX);
        transform.position = new Vector3(x, home.y + hoverHeight, 0f);
        sr.enabled = true;
    }

    // ---------------------------------------------------------------- núcleo / daño / final
    private IEnumerator OpenCore()
    {
        // baja al suelo para poder ser pisado
        yield return MoveTo(new Vector3(Mathf.Clamp(transform.position.x, MinX, MaxX), home.y, 0f), 8f);

        vulnerable = true;
        SetFrame(2);
        AudioManager.Play("boss_eye");

        float time = coreOpenTime - Phase * 0.4f;
        float t = 0f;
        while (t < time && vulnerable && !hitLanded)
        {
            t += Time.deltaTime;
            yield return null;
        }
        vulnerable = false;
        if (!hitLanded) SetFrame(0);
    }

    private IEnumerator Hurt()
    {
        SetFrame(3);
        AudioManager.Play("boss_hit");
        BossProjectile.Burst(Center(), 12, new[] { new Color(1f, 0.3f, 0.8f), Color.white });
        yield return Shake(0.55f);
        SetFrame(0);
    }

    private IEnumerator PhaseShift()
    {
        AudioManager.Play("boss_roar");
        BossProjectile.Burst(Center(), 30, new[] { new Color(0.35f, 1f, 1f), new Color(0.65f, 0.3f, 1f), Color.white });
        yield return MoveTo(new Vector3(transform.position.x, home.y + hoverHeight, 0f), 6f);
        yield return Shake(0.6f);
    }

    private IEnumerator Defeat()
    {
        defeated = true;
        vulnerable = false;
        if (healthBar != null) healthBar.Hide();
        AudioManager.Play("boss_explosion");

        Color[] palette = { new Color(0.35f, 1f, 1f), new Color(0.65f, 0.3f, 1f), new Color(1f, 0.25f, 0.8f), Color.white };
        for (int i = 0; i < 6; i++)
        {
            BossProjectile.Burst(Center(), 16, palette);
            yield return new WaitForSeconds(0.18f);
        }
        BossProjectile.Burst(Center(), 40, palette);
        sr.enabled = false;
        col.enabled = false;

        onDefeated?.Invoke();
        AudioManager.RestoreSceneMusic();

        yield return new WaitForSeconds(0.6f);
        LevelPortal portal = FindFirstObjectByType<LevelPortal>(FindObjectsInactive.Include);
        if (portal != null) portal.Open();      // el portal aparece solo ahora
        else GameFlow.ShowVictory();
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!active || defeated || Time.time < nextContactTime) return;
        PlayerHealth health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        PlayerController pc = health.GetComponent<PlayerController>();
        bool stomp = pc != null && other.bounds.min.y >= col.bounds.max.y - stompTolerance && pc.VerticalVelocity <= 0.5f;

        if (stomp)
        {
            nextContactTime = Time.time + 0.45f;
            pc.Bounce();
            if (vulnerable)
            {
                hits++;
                hitLanded = true;
                vulnerable = false;
                if (healthBar != null) healthBar.SetValue(maxHits - hits);
            }
            else AudioManager.Play("block");
        }
        else
        {
            nextContactTime = Time.time + contactDamageCooldown;
            health.TakeDamage(1, transform.position);
        }
    }

    // ---------------------------------------------------------------- utilidades
    private float RandomX() { return Random.Range(MinX, MaxX); }
    private Vector2 Center() { return (Vector2)transform.position + Vector2.up * 1.2f; }

    private IEnumerator StrafeTo(float x, float speed)
    {
        yield return MoveTo(new Vector3(x, home.y + hoverHeight, 0f), speed);
    }

    private IEnumerator MoveTo(Vector3 target, float speed)
    {
        while (!defeated && (transform.position - target).sqrMagnitude > 0.0004f)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            yield return null;
        }
    }

    private IEnumerator Shake(float time)
    {
        Vector3 basePos = transform.position;
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            transform.position = basePos + new Vector3(Random.Range(-0.08f, 0.08f), 0f, 0f);
            yield return null;
        }
        transform.position = basePos;
    }

    private void Shoot(Vector2 origin, Vector2 velocity, float life)
    {
        BossProjectile.Spawn(GetProjectile(), origin, velocity, 0f, 1, life);
    }

    private void SetFrame(int i)
    {
        if (frames != null && i >= 0 && i < frames.Length && frames[i] != null) sr.sprite = frames[i];
    }

    private Sprite GetProjectile() { return projectileSprite != null ? projectileSprite : generatedProjectile; }

    private static Vector2 Rotate(Vector2 v, float deg)
    {
        float r = deg * Mathf.Deg2Rad, s = Mathf.Sin(r), c = Mathf.Cos(r);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c).normalized;
    }

    private static Sprite CreatePixelSprite()
    {
        Texture2D tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        Color[] px = new Color[64];
        for (int i = 0; i < 64; i++) px[i] = new Color(0.35f, 0.95f, 1f, 1f);
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 100f);
    }
}
