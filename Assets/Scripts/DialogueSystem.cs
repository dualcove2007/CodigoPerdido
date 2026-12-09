using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Cuadro de diálogo (Pixel, Profesor Byte...). Uno por escena.
/// IMPORTANTE: ponlo en un objeto que SIEMPRE esté activo (ej. "DialogueManager"),
/// NO en el panel, porque el panel se apaga mientras no hay diálogo.
/// Avanzar: E o Enter. Mientras está abierto el jugador no se mueve.
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    public static DialogueSystem Instance { get; private set; }
    public static bool IsOpen { get; private set; }
    public static int LastClosedFrame { get; private set; } = -1;

    [Header("UI")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text lineText;
    [SerializeField] private float charsPerSecond = 45f;

    private string[] lines;
    private int index;
    private bool isTyping;
    private Coroutine typing;
    private int openedFrame = -1;
    private Action onFinish;
    private InputAction advanceAction;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        IsOpen = false;

        advanceAction = new InputAction("Advance", InputActionType.Button);
        advanceAction.AddBinding("<Keyboard>/e");
        advanceAction.AddBinding("<Keyboard>/enter");
        advanceAction.AddBinding("<Gamepad>/buttonWest");

        if (panel != null) panel.SetActive(false);
    }

    private void OnEnable() { advanceAction?.Enable(); }
    private void OnDisable() { advanceAction?.Disable(); }

    private void OnDestroy()
    {
        if (Instance == this) { Instance = null; IsOpen = false; }
    }

    public void StartDialogue(string speaker, string[] dialogueLines, Action finished = null)
    {
        if (IsOpen || dialogueLines == null || dialogueLines.Length == 0) return;

        lines = dialogueLines;
        index = 0;
        onFinish = finished;
        IsOpen = true;
        openedFrame = Time.frameCount;

        AudioManager.Play("dialogue_open", 0.7f);
        if (speakerText != null) speakerText.text = speaker;
        if (panel != null) panel.SetActive(true);
        ShowLine();
    }

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;
        if (advanceAction.WasPressedThisFrame()) Advance();
    }

    private void Advance()
    {
        if (isTyping)
        {
            // Primer toque: completa la línea
            StopCoroutine(typing);
            lineText.text = lines[index];
            isTyping = false;
            return;
        }

        index++;
        if (index >= lines.Length) Close();
        else ShowLine();
    }

    private void ShowLine()
    {
        if (typing != null) StopCoroutine(typing);
        typing = StartCoroutine(TypeLine(lines[index]));
    }

    private IEnumerator TypeLine(string text)
    {
        isTyping = true;
        lineText.text = "";
        float t = 0f;
        int shown = 0;
        while (shown < text.Length)
        {
            t += Time.unscaledDeltaTime * charsPerSecond;
            int target = Mathf.Min(text.Length, Mathf.FloorToInt(t));
            if (target != shown)
            {
                shown = target;
                if (shown % 2 == 0) AudioManager.Play("blip", 0.5f, UnityEngine.Random.Range(0.9f, 1.15f));
                lineText.text = text.Substring(0, shown);
            }
            yield return null;
        }
        isTyping = false;
    }

    private void Close()
    {
        AudioManager.Play("dialogue_close", 0.7f);
        if (panel != null) panel.SetActive(false);
        IsOpen = false;
        LastClosedFrame = Time.frameCount;
        Action cb = onFinish;
        onFinish = null;
        cb?.Invoke();
    }
}
