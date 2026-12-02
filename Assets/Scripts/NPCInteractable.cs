using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Personaje con el que se habla: Pixel, Profesor Byte...
/// Pon un Collider2D con "Is Trigger" (zona de interacción) en el objeto.
/// - Pulsa E dentro de la zona para hablar (o activa "autoStart" para que hable solo al llegar).
/// - "promptIcon": un objeto hijo (ej. letra "E") que se muestra cuando puedes interactuar.
/// - "onFirstTalkFinished": acciones al terminar la primera conversación
///   (ej. activar el icono de la Memoria USB Dorada en el HUD).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class NPCInteractable : MonoBehaviour
{
    [Header("Diálogo")]
    public string npcName = "Pixel";
    [TextArea(2, 4)] public string[] lines;
    [Tooltip("Opcional: lo que dice si le vuelves a hablar. Si está vacío repite 'lines'.")]
    [TextArea(2, 4)] public string[] linesWhenRepeated;

    [Header("Comportamiento")]
    [Tooltip("Habla solo la primera vez que el jugador entra en la zona.")]
    public bool autoStart = false;
    public GameObject promptIcon;
    public UnityEvent onFirstTalkFinished;

    private bool playerInside;
    private bool talkedOnce;
    private InputAction interactAction;

    private void Awake()
    {
        interactAction = new InputAction("Interact", InputActionType.Button);
        interactAction.AddBinding("<Keyboard>/e");
        interactAction.AddBinding("<Gamepad>/buttonWest");
        if (promptIcon != null) promptIcon.SetActive(false);
    }

    private void OnEnable() { interactAction.Enable(); }
    private void OnDisable() { interactAction.Disable(); }

    private void Update()
    {
        if (promptIcon != null)
            promptIcon.SetActive(playerInside && !DialogueSystem.IsOpen && !autoStart);

        if (!playerInside || DialogueSystem.IsOpen || autoStart) return;
        if (Time.frameCount <= DialogueSystem.LastClosedFrame) return;   // evita reabrir al cerrar con E

        if (interactAction.WasPressedThisFrame()) Talk();
    }

    private void Talk()
    {
        if (DialogueSystem.Instance == null)
        {
            Debug.LogWarning("[NPC] No hay DialogueSystem en la escena.", this);
            return;
        }

        string[] toSay = (talkedOnce && linesWhenRepeated != null && linesWhenRepeated.Length > 0)
            ? linesWhenRepeated : lines;

        bool first = !talkedOnce;
        DialogueSystem.Instance.StartDialogue(npcName, toSay, () =>
        {
            if (first) onFirstTalkFinished?.Invoke();
        });
        talkedOnce = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null) return;
        playerInside = true;

        if (autoStart && !talkedOnce) Talk();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerHealth>() == null) return;
        playerInside = false;
    }
}
