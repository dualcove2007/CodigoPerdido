using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interruptor (palanca) de la Sala de Interruptores (nivel 2, zona 4).
/// Pon un Collider2D con "Is Trigger" (zona donde se puede accionar).
/// - Se acciona pulsando E (o el botón oeste del mando) dentro de la zona.
/// - Si "activateOnTouch" está activo, basta con tocarlo.
/// Una vez encendido se queda encendido (también si el jugador muere y reaparece).
/// La compuerta (SwitchDoor) escucha el evento OnAnySwitchChanged.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SwitchLever : MonoBehaviour
{
    public static event Action<SwitchLever> OnAnySwitchChanged;

    [Header("Sprites")]
    public Sprite offSprite;
    public Sprite onSprite;

    [Header("Comportamiento")]
    public bool activateOnTouch = false;
    [Tooltip("Nombre que sale en la consola (Rojo, Verde, Azul...).")]
    public string switchName = "Interruptor";

    public bool IsOn { get; private set; }

    private SpriteRenderer sr;
    private bool playerInside;
    private InputAction interactAction;
    private Vector3 baseScale;

    private void Reset() { GetComponent<Collider2D>().isTrigger = true; }

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        baseScale = transform.localScale;
        if (sr != null && offSprite != null) sr.sprite = offSprite;

        interactAction = new InputAction("Interact", InputActionType.Button);
        interactAction.AddBinding("<Keyboard>/e");
        interactAction.AddBinding("<Gamepad>/buttonWest");
    }

    private void OnEnable() { interactAction.Enable(); }
    private void OnDisable() { interactAction.Disable(); }

    private void Update()
    {
        // Aviso: late suavemente mientras el jugador está cerca y aún está apagado
        if (!IsOn && playerInside)
            transform.localScale = baseScale * (1f + 0.06f * Mathf.Sin(Time.time * 10f));
        else
            transform.localScale = baseScale;

        if (IsOn || !playerInside || DialogueSystem.IsOpen) return;
        if (Time.timeScale == 0f) return;   // en pausa
        if (interactAction.WasPressedThisFrame()) TurnOn();
    }

    public void TurnOn()
    {
        if (IsOn) return;
        IsOn = true;
        if (sr != null && onSprite != null) sr.sprite = onSprite;
        AudioManager.Play("click");
        AudioManager.Play("zap", 0.4f, 1.4f);
        Debug.Log("[Interruptor] " + switchName + " encendido.");
        OnAnySwitchChanged?.Invoke(this);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null) return;
        playerInside = true;
        if (activateOnTouch) TurnOn();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null) return;
        playerInside = false;
    }
}
