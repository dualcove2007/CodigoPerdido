using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Movimiento y salto del protagonista (Código Perdido) - v3
/// Novedades: retroceso al recibir daño (Knockback) y bloqueo de input durante la pausa.
/// Requiere: Rigidbody2D (Dynamic, Freeze Rotation Z) + CapsuleCollider2D.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Movimiento")]
    public float moveSpeed = 6f;

    [Header("Salto")]
    public float jumpForce = 12f;
    [Tooltip("Se activa en el nivel 2 (Pixel te da el doble salto).")]
    public bool doubleJumpUnlocked = false;
    public float coyoteTime = 0.1f;
    public float jumpBufferTime = 0.1f;
    [Range(0f, 1f)]
    public float jumpCutMultiplier = 0.5f;

    [Header("Detección de suelo")]
    public LayerMask groundLayer;
    [Tooltip("Qué tan por debajo de los pies se busca suelo.")]
    public float groundCheckDistance = 0.1f;

    [Header("Visual (opcional)")]
    public SpriteRenderer spriteRenderer;

    [Header("Depuración")]
    [Tooltip("Muestra en la Console lo que pasa al pulsar saltar. Desactívalo cuando todo funcione.")]
    public bool debugLog = false;

    public bool IsGrounded { get; private set; }
    public float HorizontalInput { get; private set; }
    public float VerticalVelocity => rb.linearVelocity.y;

    private Rigidbody2D rb;
    private Collider2D col;
    private InputAction moveAction;
    private InputAction jumpAction;

    private float coyoteCounter;
    private float jumpBufferCounter;
    private int extraJumpsLeft;
    private float knockbackTimer;

    // Para los botones táctiles (fase móvil)
    [HideInInspector] public float touchMove;
    private bool touchJumpPressed;
    private bool touchJumpReleased;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();

        // Sin fricción: al rozar una pared o plataforma en el aire no se queda pegado, resbala.
        PhysicsMaterial2D slippery = new PhysicsMaterial2D("SinFriccion") { friction = 0f, bounciness = 0f };
        col.sharedMaterial = slippery;
        if (rb != null) rb.sharedMaterial = slippery;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        moveAction = new InputAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/a")
            .With("Positive", "<Keyboard>/d");
        moveAction.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow")
            .With("Positive", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick/x");

        jumpAction = new InputAction("Jump", InputActionType.Button);
        jumpAction.AddBinding("<Keyboard>/space");
        jumpAction.AddBinding("<Keyboard>/w");
        jumpAction.AddBinding("<Keyboard>/upArrow");
        jumpAction.AddBinding("<Gamepad>/buttonSouth");
    }

    private void Start()
    {
        if (groundLayer.value == 0)
            Debug.LogWarning("[Player] Ground Layer está en 'Nothing'. Selecciona la Layer 'Ground' en el Inspector.", this);
    }

    private void OnEnable()
    {
        moveAction.Enable();
        jumpAction.Enable();
    }

    private void OnDisable()
    {
        moveAction.Disable();
        jumpAction.Disable();
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;   // juego en pausa

        // --- Input ---
        float kb = moveAction.ReadValue<float>();
        HorizontalInput = Mathf.Abs(touchMove) > Mathf.Abs(kb) ? touchMove : kb;

        bool jumpPressed = jumpAction.WasPressedThisFrame() || touchJumpPressed;
        bool jumpReleased = jumpAction.WasReleasedThisFrame() || touchJumpReleased;
        touchJumpPressed = false;
        touchJumpReleased = false;

        // Sin control mientras hay un diálogo abierto
        if (DialogueSystem.IsOpen) { HorizontalInput = 0f; jumpPressed = false; }

        // --- Suelo ---
        IsGrounded = CheckGround();

        if (IsGrounded)
        {
            coyoteCounter = coyoteTime;
            extraJumpsLeft = doubleJumpUnlocked ? 1 : 0;
        }
        else
        {
            coyoteCounter -= Time.deltaTime;
        }

        if (jumpPressed && debugLog)
        {
            Debug.Log($"[Player] Saltar pulsado | grounded={IsGrounded} | coyote={coyoteCounter:F2}");
        }

        // --- Salto con buffer + coyote ---
        if (jumpPressed) jumpBufferCounter = jumpBufferTime;
        else jumpBufferCounter -= Time.deltaTime;

        if (jumpBufferCounter > 0f)
        {
            if (coyoteCounter > 0f)
            {
                DoJump();
                coyoteCounter = 0f;
                jumpBufferCounter = 0f;
            }
            else if (extraJumpsLeft > 0)
            {
                DoJump();
                extraJumpsLeft--;
                jumpBufferCounter = 0f;
            }
        }

        if (jumpReleased && rb.linearVelocity.y > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * jumpCutMultiplier);
        }

        // --- Voltear sprite (no mientras te empujan) ---
        if (spriteRenderer != null && knockbackTimer <= 0f && Mathf.Abs(HorizontalInput) > 0.01f)
        {
            spriteRenderer.flipX = HorizontalInput < 0f;
        }
    }

    private void FixedUpdate()
    {
        // Durante el retroceso no se pisa la velocidad horizontal
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }

        rb.linearVelocity = new Vector2(HorizontalInput * moveSpeed, rb.linearVelocity.y);
    }

    /// <summary>Lanza una caja delgada hacia abajo desde los pies del collider.</summary>
    private bool CheckGround()
    {
        Bounds b = col.bounds;
        Vector2 origin = new Vector2(b.center.x, b.min.y + 0.05f);
        Vector2 size = new Vector2(b.size.x * 0.8f, 0.1f);

        RaycastHit2D hit = Physics2D.BoxCast(origin, size, 0f, Vector2.down, groundCheckDistance, groundLayer);
        return hit.collider != null;
    }

    private void DoJump()
    {
        bool isDouble = !IsGrounded && coyoteCounter <= 0f;
        AudioManager.Play(isDouble ? "double_jump" : "jump", 0.8f);
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
    }

    /// <summary>Rebote al pisar un enemigo.</summary>
    public void Bounce(float force = -1f)
    {
        float f = force > 0f ? force : jumpForce * 0.7f;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, f);
    }

    /// <summary>Empuja al jugador (por daño) y le quita el control un momento.</summary>
    public void Knockback(Vector2 velocity, float duration)
    {
        rb.linearVelocity = velocity;
        knockbackTimer = duration;
    }

    // Métodos para los botones táctiles (fase móvil)
    public void TouchJumpDown() { touchJumpPressed = true; }
    public void TouchJumpUp() { touchJumpReleased = true; }

    private void OnDrawGizmosSelected()
    {
        Collider2D c = col != null ? col : GetComponent<Collider2D>();
        if (c == null) return;
        Bounds b = c.bounds;
        Gizmos.color = IsGrounded ? Color.green : Color.red;
        Vector3 center = new Vector3(b.center.x, b.min.y + 0.05f - groundCheckDistance * 0.5f, 0f);
        Gizmos.DrawWireCube(center, new Vector3(b.size.x * 0.8f, 0.1f + groundCheckDistance, 0f));
    }
}
