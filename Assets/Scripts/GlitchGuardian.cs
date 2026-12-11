using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Glitch Guardián (mini jefe del nivel 1). Estatua corrupta con un ojo en el pecho.
/// Ataques: golpe al suelo (ondas de choque) y lanzamiento de bloques de píxeles.
/// Cuando el ojo se abre es vulnerable: pisarlo le quita 1 golpe. 3 golpes y cae.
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
    [SerializeField] private int hitsToDefeat = 3;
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

    private float Speed => 1f + 0.3f * hits;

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
        groundY = col.bounds.min.y;
        var ph = FindFirstObjectByType<PlayerHealth>();
        if (ph != null) player = ph.transform;
        Pose(0);
    }

    public void Activate()
    {
        if (active) return;
        active = true;
        bar = BossHealthBar.Create("GLITCH GUARDIÁN", hitsToDefeat);
        bar.SetValue(hitsToDefeat);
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
        bool punchNext = true;
        while (!defeated)
        {
            int n = hits >= 2 ? 2 : 1;
            for (int i = 0; i < n; i++)
            {
                yield return punchNext ? Punch() : Throw();
                punchNext = !punchNext;
                yield return new WaitForSeconds(0.4f / Speed);
            }

            yield return Vulnerable();

            if (gotHit)
            {
                gotHit = false;
                yield return Hurt();
                if (hits >= hitsToDefeat) { yield return Defeat(); yield break; }
            }
            yield return new WaitForSeconds(0.5f / Speed);
        }
    }

    private IEnumerator Punch()
    {
        Pose(2);
        AudioManager.Play("boss_charge", 0.8f);
        yield return Shake(0.8f / Speed, 0.04f);

        Pose(3);
        AudioManager.Play("slam");
        float sp = 7f * (1f + 0.15f * hits);
        SpawnWave(-1, sp);
        SpawnWave(1, sp);
        yield return Shake(0.25f, 0.08f);
        yield return new WaitForSeconds(0.5f);
        Pose(0);
    }

    private void SpawnWave(int dir, float speed)
    {
        Vector2 pos = new Vector2(transform.position.x + dir * 1.3f, groundY + 0.22f);
        BossProjectile.Spawn(waveSprite, pos, new Vector2(dir * speed, 0f), 0f, 1, 3.5f, dir < 0);
    }

    private IEnumerator Throw()
    {
        Pose(2);
        yield return new WaitForSeconds(0.5f / Speed);
        int n = 2 + hits;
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
        float dur = Mathf.Max(2.5f, vulnerableTime - 0.5f * hits);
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
                if (bar != null) bar.SetValue(hitsToDefeat - hits);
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
