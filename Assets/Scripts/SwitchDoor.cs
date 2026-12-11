using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Compuerta de energía: un muro sólido que se apaga cuando TODOS sus interruptores están encendidos.
/// Ponla en un objeto con BoxCollider2D (NO trigger) y los sprites como hijos.
/// Si la lista "switches" está vacía, usa todos los SwitchLever de la escena.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SwitchDoor : MonoBehaviour
{
    public SwitchLever[] switches;
    [Tooltip("Segundos que tarda en desvanecerse.")]
    public float fadeTime = 0.8f;
    public UnityEvent onOpened;

    public bool IsOpen { get; private set; }

    private Collider2D col;
    private SpriteRenderer[] srs;

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        col.isTrigger = false;
        srs = GetComponentsInChildren<SpriteRenderer>();
        if (switches == null || switches.Length == 0)
            switches = FindObjectsByType<SwitchLever>(FindObjectsSortMode.None);
    }

    private void OnEnable() { SwitchLever.OnAnySwitchChanged += Check; }
    private void OnDisable() { SwitchLever.OnAnySwitchChanged -= Check; }

    private void Update()
    {
        if (IsOpen) return;
        // Zumbido visual: la energía titila según cuántos interruptores faltan
        int on = CountOn();
        float flicker = 0.75f + 0.25f * Mathf.Sin(Time.time * (8f + 6f * on));
        foreach (var s in srs) { Color c = s.color; c.a = flicker; s.color = c; }
    }

    private int CountOn()
    {
        int n = 0;
        foreach (var s in switches) if (s != null && s.IsOn) n++;
        return n;
    }

    private void Check(SwitchLever changed)
    {
        if (IsOpen) return;
        int on = CountOn();
        if (on < switches.Length)
        {
            Debug.Log("[Compuerta] Interruptores: " + on + "/" + switches.Length);
            return;
        }
        IsOpen = true;
        StartCoroutine(Open());
    }

    private IEnumerator Open()
    {
        AudioManager.Play("glitch");
        col.enabled = false;
        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.deltaTime;
            bool blink = ((int)(t * 20f)) % 2 == 0;
            float a = Mathf.Lerp(1f, 0f, t / fadeTime) * (blink ? 1f : 0.3f);
            foreach (var s in srs) { Color c = s.color; c.a = a; s.color = c; }
            yield return null;
        }
        AudioManager.Play("portal");
        foreach (var s in srs) s.enabled = false;
        Debug.Log("[Compuerta] ¡Abierta!");
        onOpened?.Invoke();
    }
}
