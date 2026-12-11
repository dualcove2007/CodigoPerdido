using System;
using UnityEngine;

/// <summary>
/// Vida del protagonista: daño, invulnerabilidad temporal con parpadeo, retroceso,
/// curación y reaparición. Ponlo en el Player (junto a PlayerController).
/// Otros scripts (enemigos, trampas) llaman a TakeDamage(); el HUD se suscribe a OnHealthChanged.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerHealth : MonoBehaviour
{
    [Header("Vida")]
    public int maxHealth = 3;
    [Tooltip("Segundos sin poder recibir daño después de un golpe.")]
    public float invulnerabilityTime = 1.2f;

    [Header("Retroceso al recibir daño")]
    public Vector2 knockbackForce = new Vector2(6f, 7f);
    public float knockbackDuration = 0.25f;

    [Header("Al morir")]
    [Tooltip("Segundos que se restan al reloj al continuar desde el checkpoint.")]
    public float deathTimePenalty = 20f;

    [Header("Caídas")]
    [Tooltip("Si el jugador baja de esta altura (Y), cuenta como caída: pierde 1 de vida y reaparece.")]
    public float fallLimitY = -5f;

    public int Current { get; private set; }
    public bool IsInvulnerable => invulnTimer > 0f;

    /// <summary>(vida actual, vida máxima)</summary>
    public event Action<int, int> OnHealthChanged;
    public event Action OnDied;

    private PlayerController controller;
    private PlayerAnimator playerAnimator;
    private SpriteRenderer sr;
    private Rigidbody2D rb;

    private Vector3 respawnPoint;
    private float invulnTimer;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        playerAnimator = GetComponent<PlayerAnimator>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();

        Current = maxHealth;
        respawnPoint = transform.position;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(Current, maxHealth);
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;

        // Parpadeo mientras es invulnerable
        if (invulnTimer > 0f)
        {
            invulnTimer -= Time.deltaTime;
            if (sr != null) sr.enabled = ((int)(invulnTimer * 12f)) % 2 == 0;
            if (invulnTimer <= 0f && sr != null) sr.enabled = true;
        }

        if (transform.position.y < fallLimitY) Fall();
    }

    /// <summary>Quita vida. 'sourcePosition' es de dónde viene el golpe (para empujar al jugador lejos de ahí).</summary>
    public void TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (invulnTimer > 0f) return;

        Current = Mathf.Max(0, Current - amount);
        Debug.Log($"[Vida] {Current}/{maxHealth}");
        OnHealthChanged?.Invoke(Current, maxHealth);

        if (Current <= 0)
        {
            Die();
            return;
        }

        invulnTimer = invulnerabilityTime;
        AudioManager.Play("hurt");

        float dir = Mathf.Sign(transform.position.x - sourcePosition.x);
        if (dir == 0f) dir = 1f;
        controller.Knockback(new Vector2(dir * knockbackForce.x, knockbackForce.y), knockbackDuration);

        if (playerAnimator != null) playerAnimator.PlayHurt(knockbackDuration);
    }

    public void Heal(int amount)
    {
        Current = Mathf.Min(maxHealth, Current + amount);
        OnHealthChanged?.Invoke(Current, maxHealth);
    }

    /// <summary>Los checkpoints llaman a esto para guardar dónde reaparecer.</summary>
    public void SetRespawnPoint(Vector3 point)
    {
        respawnPoint = point;
    }

    private void Fall()
    {
        AudioManager.Play("fall");
        Current = Mathf.Max(0, Current - 1);
        OnHealthChanged?.Invoke(Current, maxHealth);

        if (Current <= 0)
        {
            Die();
            return;
        }

        Teleport(respawnPoint);
        invulnTimer = invulnerabilityTime;
    }

    private void Die()
    {
        OnDied?.Invoke();
        AudioManager.Play("death");
        GameFlow.ShowGameOver("Te quedaste sin baterías", ReviveAtCheckpoint);
    }

    /// <summary>Lo llama la pantalla de Game Over: vuelve al último checkpoint con la vida llena.</summary>
    private void ReviveAtCheckpoint()
    {
        Current = maxHealth;
        Teleport(respawnPoint);
        invulnTimer = invulnerabilityTime;
        if (sr != null) sr.enabled = true;
        OnHealthChanged?.Invoke(Current, maxHealth);
        if (LevelTimer.Instance != null) LevelTimer.Instance.ApplyPenalty(deathTimePenalty);
    }

    private void Teleport(Vector3 point)
    {
        rb.linearVelocity = Vector2.zero;
        rb.position = point;
        transform.position = point;
    }
}
