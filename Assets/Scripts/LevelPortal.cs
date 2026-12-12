using UnityEngine;

/// <summary>
/// Portal azul: lleva al siguiente nivel. Empieza cerrado (invisible y sin colisión).
/// Se abre cuando se recogen todos los fragmentos ("openWhenAllFragments") o cuando
/// otro script (un jefe) llama a Open().
/// Si la escena siguiente no existe todavía, muestra la pantalla de victoria.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LevelPortal : MonoBehaviour
{
    [SerializeField] private string nextSceneName = "Nivel2";
    [SerializeField] private bool startClosed = true;
    [SerializeField] private bool openWhenAllFragments = true;

    private Collider2D col;
    private SpriteRenderer sr;
    private bool open;
    private bool used;
    private bool lockedByBoss;

    /// <summary>Un jefe lo llama para que el portal ignore los fragmentos y solo se abra con Open().</summary>
    public void LockUntilBoss() { lockedByBoss = true; }

    private void Awake()
    {
        col = GetComponent<Collider2D>();
        col.isTrigger = true;
        sr = GetComponentInChildren<SpriteRenderer>(true);
    }

    private void Start()
    {
        SetOpen(!startClosed);

        var gm = GameManager.Instance;
        if (openWhenAllFragments && gm != null)
        {
            gm.OnFragmentsChanged += OnFragments;
            if (gm.HasAllFragments && !lockedByBoss) Open();
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null) GameManager.Instance.OnFragmentsChanged -= OnFragments;
    }

    private void OnFragments(int current, int required)
    {
        if (current >= required && !lockedByBoss) Open();
    }

    private void SetOpen(bool value)
    {
        open = value;
        if (sr != null) sr.enabled = value;
        col.enabled = value;
    }

    public void Open()
    {
        if (open) return;
        SetOpen(true);
        AudioManager.Play("portal");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!open || used) return;
        if (other.GetComponentInParent<PlayerHealth>() == null) return;
        used = true;

        AudioManager.Play("portal");
        if (LevelTimer.Instance != null) LevelTimer.Instance.StopTimer();

        // Si hay siguiente nivel: pantalla "Nivel completado" con botón "Siguiente nivel". Si no: créditos.
        if (Application.CanStreamedLevelBeLoaded(nextSceneName)) GameFlow.ShowLevelComplete(nextSceneName);
        else Cutscene.PlayEnding(GameFlow.ShowVictory);   // final en la habitación y luego los créditos
    }
}
