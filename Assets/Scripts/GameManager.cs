using System;
using UnityEngine;

/// <summary>
/// Cuenta monedas y fragmentos de código del nivel. Uno por escena (objeto "GameManager").
/// El HUD y otros scripts se suscriben a sus eventos.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Objetivo del nivel")]
    [SerializeField] private int fragmentsRequired = 3;

    public int Coins { get; private set; }
    public int Fragments { get; private set; }
    public int FragmentsRequired => fragmentsRequired;
    public bool HasAllFragments => Fragments >= fragmentsRequired;

    public event Action<int> OnCoinsChanged;
    /// <summary>(fragmentos actuales, fragmentos requeridos)</summary>
    public event Action<int, int> OnFragmentsChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void AddCoins(int amount)
    {
        Coins += amount;
        OnCoinsChanged?.Invoke(Coins);
    }

    public void AddFragment()
    {
        Fragments = Mathf.Min(Fragments + 1, fragmentsRequired);
        OnFragmentsChanged?.Invoke(Fragments, fragmentsRequired);

        if (HasAllFragments)
            Debug.Log("[Juego] ¡Todos los fragmentos recogidos!");
    }
}
