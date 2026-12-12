using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Glitch Guardián (mini jefe del nivel 1). Estatua corrupta con un ojo en el pecho.
/// Ataques: golpe al suelo (ondas de choque) y lanzamiento de bloques de píxeles.
/// Cuando el ojo se abre es vulnerable: pisarlo le quita 1 golpe. 9 golpes en 3 fases (se desliza, salta y hace llover bloques).
/// Al caer suelta el fragmento (fragmentReward) y lanza onDefeated.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class GlitchGuardian : MonoBehaviour, IBoss
{
    [Header("Sprites: 0 reposo, 1 ojo abierto, 2 preparar golpe, 3 golpe, 4 herido")]
    [SerializeField] private Sprite[] frames;
    [SerializeField] private Sprite waveSprite;
    [SerializeField] private Sprite blockSprite;

    [Header("Combate")]
    [Tooltip("Golpes totales. Se reparten en 3 fases.")]
    [SerializeField, Min(3)] private int maxHits = 9;
    [Header("Movimiento")]
    [SerializeField] private float leftRange = 2.5f;
    [SerializeField] private float rightRange = 1.0f;
    [Tooltip("Segundos que el ojo permanece abierto.")]
    [SerializeField] private float vulnerableTime = 4f;
    [SerializeField] private float stompTolerance = 0.4f;
    [SerializeField] private int contactDamage = 1;

    [Header("Recompensa")]
    [Tooltip("El fragmento que aparece al derrotarlo (déjalo desactivado en la escena).")]
    [SerializeField] private GameObject fragmentReward;
    public UnityEvent onDefeated;

    private SpriteRenderer sr;
    private Collider2D col;
    private BossHealthBar bar;
    private Transform player;
    private Vector3 basePos;
    private float groundY;
    private int hits;
    private bool active, vulnerable, defeated, gotHit;
    private float nextHitTime;

    private float Speed => 1f + 0.12f * hits;
    private int Phase => Mathf.Min(2, hits * 3 / maxHits);
    private float homeX;
    private float MinX => homeX - leftRange;
    private float MaxX => homeX + rightRange;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
        if (fragmentReward != null) fragmentReward.SetActive(false);
    }

    private void Start()
    {
        basePos = transform.position;
        homeX = basePos.x;
        groundY = col.bounds.min.y;
        var ph = FindFirstObjectByType<PlayerHealth>();
        if (ph != null) player = ph.transform;
        Pose(0);
    }

    public void Activate()
    {
        if (active) return;
        active = true;
        bar = BossHealthBar.Create("GLITCH GUARDIÁN", maxHits);
        bar.SetValue(maxHits);
        AudioManager.PlayMusicTrack("music_boss");
        AudioManager.Play("boss_roar");
        StartCoroutine(Fight());
    }

    private void Pose(int i)
    {
        if (frames != null && i < frames.Length && frames[i] != null) sr.sprite = frames[i];
    }

    // ------------------------------------------------------------ combate
    private IEnumerator Fight()
    {
        yield return new WaitForSeconds(1.4f);
        while (!defeated)
        {
            int phase = Phase;
            if (phase == 0)
            {
                yield return Punch();
                yield return Pause();
                yield return Throw(3);
            }
            else if (phase == 1)
            {
                yield return Slide(Random.Range(MinX, MaxX), 3.5f);
                yield return Punch();
                yield return Rain(4);
                yield return Slide(Random.Range(MinX, MaxX), 3.5f);
                yield return Throw(5);
            }
            else
            {
                yield return Leap(PlayerTargetX());
                yield return Punch();
                yield return Rain(6);
                yield return Throw(6);
                yield return Leap(PlayerTargetX());
                yield return Punch();
                yield return Rain(5);
            }
            yield return Pause();

            yield return Vulnerable();

            if (gotHit)
            {
                gotHit = false;
                int before = (hits - 1) * 3 / maxHits;
                yield return Hurt();
                if (hits >= maxHits) { yield return Defeat(); yield break; }
                if (Phase != Mathf.Min(2, before))
                {
                    AudioManager.Play("boss_roar");
                    BossProjectile.Burst(transform.position + Vector3.up, 30, new[] { new Color(0.7f, 0.3f, 1f), new Color(0.3f, 1f, 1f), Color.white });
                    yield return Shake(0.7f, 0.1f);
                }
            }
            yield return new WaitForSeconds(0.4f / Speed);
        }
    }

    private IEnumerator Pause() { yield return new WaitForSeconds(0.4f / Speed); }

    private float PlayerTargetX()
    {
        float x = player != null ? player.position.x : homeX;
        return Mathf.Clamp(x, MinX - 4f, MaxX);   // puede saltar hacia el jugador, pero nunca más allá de su límite derecho
    }

    private IEnumerator Slide(float x, float speed)
    {
        x = Mathf.Clamp(x, MinX, MaxX);
        Pose(2);
        while (!defeated && Mathf.Abs(basePos.x - x) > 0.03f)
        {
            basePos.x = Mathf.MoveTowards(basePos.x, x, speed * Speed * Time.deltaTime);
            transform.position = basePos;
            yield return null;
        }
        Pose(0);
    }

    // Salto en arco hacia el jugador; al caer suelta ondas de choque.
    private IEnumerator Leap(float targetX)
    {
        Pose(2);
        AudioManager.Play("boss_charge", 0.8f);
        yield return Shake(0.5f / Speed, 0.05f);

        float x0 = basePos.x, y0 = basePos.y;
        float T = 0.85f / Speed, t = 0f;
        AudioManager.Play("throw", 0.9f, 0.7f);
        while (t < T)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / T);
            basePos.x = Mathf.Lerp(x0, targetX, u);
            transform.position = new Vector3(basePos.x, y0 + 4f * 3.2f * u * (1f - u), basePos.z);
            yield return null;
        }
        basePos.x = targetX;
        transform.position = basePos;

        Pose(3);
        AudioManager.Play("slam");
        SpawnWave(-1, 8f);
        SpawnWave(1, 8f);
        yield return Shake(0.3f, 0.1f);
        yield return new WaitForSeconds(0.3f);
        Pose(0);
    }

    // Bloques que caen del cielo cerca del jugador (las paredes de cobertura los detienen).
    private IEnumerator Rain(int count)
    {
        AudioManager.Play("glitch");
        for (int i = 0; i < count; i++)
        {
            float px = player != null ? player.position.x : homeX;
            float x = px + Random.Range(-3f, 3f);
            Vector2 pos = new Vector2(x, groundY + 7f);
            BossProjectile.Spawn(blockSprite, pos, new Vector2(0f, -2f), 10f, 1, 4f, false, groundY, 270f);
            yield return new WaitForSeconds(0.25f / Speed);
        }
    }

    private IEnumerator Punch()
    {
        Pose(2);
        AudioManager.Play("boss_charge", 0.8f);
        yield return Shake(0.8f / Speed, 0.04f);

        Pose(3);
        AudioManager.Play("slam");
        float sp = 7f * (1f + 0.07f * hits);
        SpawnWave(-1, sp);
        SpawnWave(1, sp);
        yield return Shake(0.25f, 0.08f);
        yield return new WaitForSeconds(0.5f);
        Pose(0);
    }

    private void SpawnWave(int dir, float speed)
    {
        Vector2 pos = new Vector2(transform.position.x + dir * 1.3f, groundY + 0.22f);
        BossProjectile p = BossProjectile.Spawn(waveSprite, pos, new Vector2(dir * speed, 0f), 0f, 1, 3.5f, dir < 0);
        p.ignoreBelowY = groundY + 0.1f;   // el suelo no la detiene, las paredes sí
    }

    private IEnumerator Throw(int n)
    {
        Pose(2);
        yield return new WaitForSeconds(0.5f / Speed);
        for (int i = 0; i < n; i++)
        {
            Pose(3);
            AudioManager.Play("throw", 0.8f, Random.Range(0.9f, 1.1f));
            if (player != null)
            {
                Vector2 origin = new Vector2(transform.position.x, groundY + col.bounds.size.y * 0.8f);
                Vector2 target = player.position;
                float T = Random.Range(0.9f, 1.2f), g = 14f;
                Vector2 v = new Vector2((target.x - origin.x) / T, ((target.y - origin.y) + 0.5f * g * T * T) / T);
                BossProjectile.Spawn(blockSprite, origin, v, g, 1, 4f, false, groundY, 360f);
            }
            yield return new WaitForSeconds(0.2f);
            Pose(2);
            yield return new WaitForSeconds(0.35f / Speed);
        }
        Pose(0);
    }

    private IEnumerator Vulnerable()
    {
        vulnerable = true;
        Pose(1);
        AudioManager.Play("boss_eye");
        float dur = Mathf.Max(2.2f, vulnerableTime - 0.25f * hits);
        float t = 0f;
        while (t < dur && vulnerable)
        {
            t += Time.deltaTime;
            yield return null;
        }
        vulnerable = false;
        if (!gotHit) Pose(0);
    }

    private IEnumerator Hurt()
    {
        Pose(4);
        AudioManager.Play("boss_hit");
        yield return Shake(0.7f, 0.08f);
        Pose(0);
    }

    private IEnumerator Defeat()
    {
        defeated = true;
        if (bar != null) bar.Hide();
        AudioManager.Play("boss_explosion");
        Pose(4);

        Color[] pal = { new Color(0.7f, 0.3f, 1f), new Color(1f, 0.25f, 0.8f), new Color(0.3f, 1f, 1f),
                        new Color(0.75f, 0.7f, 0.85f), Color.white };
        for (int i = 0; i < 7; i++)
        {
            BossProjectile.Burst(transform.position + new Vector3(Random.Range(-1f, 1f), Random.Range(-0.8f, 1.2f)), 14, pal);
            yield return Shake(0.2f, 0.1f);
        }
        BossProjectile.Burst(transform.position, 40, pal);

        sr.enabled = false;
        col.enabled = false;

        if (fragmentReward != null)
        {
            fragmentReward.transform.position = new Vector3(basePos.x, groundY + 1.0f, fragmentReward.transform.position.z);
            fragmentReward.SetActive(true);
        }
        onDefeated?.Invoke();
        AudioManager.RestoreSceneMusic();
        Destroy(gameObject, 0.2f);
    }

    private IEnumerator Shake(float duration, float amount)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            transform.position = basePos + new Vector3(Random.Range(-amount, amount), 0f, 0f);
            yield return null;
        }
        transform.position = basePos;
    }

    // ------------------------------------------------------------ contacto con el jugador
    private void OnTriggerStay2D(Collider2D other)
    {
        if (!active || defeated || Time.time < nextHitTime) return;
        var ph = other.GetComponentInParent<PlayerHealth>();
        if (ph == null) return;
        var pc = ph.GetComponent<PlayerController>();

        float feet = other.bounds.min.y;
        float top = col.bounds.max.y;
        bool stomp = pc != null && feet >= top - stompTolerance && pc.VerticalVelocity <= 0.5f;

        if (stomp)
        {
            nextHitTime = Time.time + 0.5f;
            pc.Bounce();
            if (vulnerable)
            {
                hits++;
                gotHit = true;
                vulnerable = false;
                if (bar != null) bar.SetValue(maxHits - hits);
            }
            else
            {
                AudioManager.Play("block");   // la piedra rebota: solo si el ojo está abierto le haces daño
            }
        }
        else
        {
            ph.TakeDamage(contactDamage, transform.position);
        }
    }
}
