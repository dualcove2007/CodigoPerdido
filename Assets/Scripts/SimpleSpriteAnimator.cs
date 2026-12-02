using UnityEngine;

/// <summary>
/// Animación simple por cuadros para cualquier objeto: enemigos, monedas, fragmentos, etc.
/// Arrastra los sprites en orden a 'Frames' y ajusta los cuadros por segundo.
/// </summary>
public class SimpleSpriteAnimator : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 6f;
    public bool loop = true;
    [Tooltip("Empieza en un cuadro al azar (útil para que varias monedas no giren idénticas).")]
    public bool randomStart = false;

    private SpriteRenderer sr;
    private float timer;
    private int index;

    private void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
    }

    private void Start()
    {
        if (randomStart && frames != null && frames.Length > 0)
            index = Random.Range(0, frames.Length);
        Show();
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0 || sr == null) return;

        float secondsPerFrame = 1f / Mathf.Max(fps, 0.01f);
        timer += Time.deltaTime;
        while (timer >= secondsPerFrame)
        {
            timer -= secondsPerFrame;
            index++;
            if (index >= frames.Length)
                index = loop ? 0 : frames.Length - 1;
        }
        Show();
    }

    private void Show()
    {
        if (sr != null && frames != null && frames.Length > 0 && frames[index] != null)
            sr.sprite = frames[index];
    }
}
