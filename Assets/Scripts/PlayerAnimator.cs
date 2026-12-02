using UnityEngine;

/// <summary>
/// Animaciones del protagonista cambiando sprites por código (sin Animator).
/// Lee el estado de PlayerController y elige: reposo, correr, saltar, caer o daño.
/// Ponlo en el mismo objeto que PlayerController (el Player).
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerAnimator : MonoBehaviour
{
    [Header("Sprites: arrastra aquí los 11 cortes del spritesheet, EN ORDEN (0 a 10)")]
    public Sprite[] frames;

    [Header("Qué cuadros usa cada animación (índices en 'frames')")]
    public int[] idle = { 0, 1 };
    public int[] run = { 2, 3, 4, 5, 6, 7 };
    public int[] jump = { 8 };
    public int[] fall = { 9 };
    public int[] hurt = { 10 };

    [Header("Velocidad (cuadros por segundo)")]
    public float idleFps = 3f;
    public float runFps = 12f;
    public float airFps = 8f;

    [Tooltip("Velocidad vertical mínima para considerar que está subiendo.")]
    public float airThreshold = 0.1f;

    private PlayerController player;
    private SpriteRenderer sr;

    private int[] current;
    private float currentFps = 1f;
    private float timer;
    private int frameIndex;
    private float hurtTimer;

    private void Awake()
    {
        player = GetComponent<PlayerController>();
        sr = GetComponentInChildren<SpriteRenderer>();
    }

    private void Start()
    {
        if (frames == null || frames.Length < 11)
            Debug.LogWarning("[PlayerAnimator] Faltan sprites en 'Frames'. Arrastra los 11 cortes del spritesheet.", this);
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0 || sr == null) return;

        if (hurtTimer > 0f)
        {
            hurtTimer -= Time.deltaTime;
            Play(hurt, idleFps);
        }
        else if (!player.IsGrounded)
        {
            Play(player.VerticalVelocity > airThreshold ? jump : fall, airFps);
        }
        else if (Mathf.Abs(player.HorizontalInput) > 0.01f)
        {
            Play(run, runFps);
        }
        else
        {
            Play(idle, idleFps);
        }

        Tick();
    }

    /// <summary>Muestra la pose de daño durante 'duration' segundos.</summary>
    public void PlayHurt(float duration = 0.4f)
    {
        hurtTimer = duration;
    }

    private void Play(int[] sequence, float fps)
    {
        currentFps = fps;
        if (sequence == current) return;
        current = sequence;
        frameIndex = 0;
        timer = 0f;
    }

    private void Tick()
    {
        if (current == null || current.Length == 0) return;

        float secondsPerFrame = 1f / Mathf.Max(currentFps, 0.01f);
        timer += Time.deltaTime;
        while (timer >= secondsPerFrame)
        {
            timer -= secondsPerFrame;
            frameIndex = (frameIndex + 1) % current.Length;
        }

        int spriteIndex = current[frameIndex];
        if (spriteIndex >= 0 && spriteIndex < frames.Length && frames[spriteIndex] != null)
            sr.sprite = frames[spriteIndex];
    }
}
