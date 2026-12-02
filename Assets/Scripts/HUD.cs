using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Muestra la vida (baterías), las monedas y los fragmentos en pantalla.
/// Ponlo en un objeto "HUD" dentro del Canvas del nivel.
/// </summary>
public class HUD : MonoBehaviour
{
    [Header("Textos")]
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text fragmentsText;

    [Header("Vida (baterías)")]
    [Tooltip("Las imágenes de las baterías, de izquierda a derecha.")]
    [SerializeField] private Image[] batteryIcons;
    [SerializeField] private Sprite batteryFull;
    [SerializeField] private Sprite batteryEmpty;

    private PlayerHealth health;
    private GameManager gm;

    private void Start()
    {
        health = FindFirstObjectByType<PlayerHealth>();
        if (health != null)
        {
            health.OnHealthChanged += UpdateHealth;
            UpdateHealth(health.Current, health.maxHealth);
        }
        else
        {
            Debug.LogWarning("[HUD] No encontré al jugador (PlayerHealth).", this);
        }

        gm = GameManager.Instance;
        if (gm != null)
        {
            gm.OnCoinsChanged += UpdateCoins;
            gm.OnFragmentsChanged += UpdateFragments;
            UpdateCoins(gm.Coins);
            UpdateFragments(gm.Fragments, gm.FragmentsRequired);
        }
        else
        {
            Debug.LogWarning("[HUD] No hay GameManager en la escena.", this);
        }
    }

    private void OnDestroy()
    {
        if (health != null) health.OnHealthChanged -= UpdateHealth;
        if (gm != null)
        {
            gm.OnCoinsChanged -= UpdateCoins;
            gm.OnFragmentsChanged -= UpdateFragments;
        }
    }

    private void UpdateHealth(int current, int max)
    {
        if (batteryIcons == null) return;

        for (int i = 0; i < batteryIcons.Length; i++)
        {
            if (batteryIcons[i] == null) continue;
            batteryIcons[i].gameObject.SetActive(i < max);
            batteryIcons[i].sprite = i < current ? batteryFull : batteryEmpty;
        }
    }

    private void UpdateCoins(int coins)
    {
        if (coinsText != null) coinsText.text = coins.ToString();
    }

    private void UpdateFragments(int current, int required)
    {
        if (fragmentsText != null) fragmentsText.text = current + "/" + required;
    }
}
