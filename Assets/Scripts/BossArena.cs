using UnityEngine;

/// <summary>
/// Zona (Collider2D con Is Trigger) que despierta al jefe cuando el jugador entra.
/// Arrastra el objeto del jefe al campo "boss".
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BossArena : MonoBehaviour
{
    [SerializeField] private GameObject boss;
    private bool triggered;

    private void Reset() { GetComponent<Collider2D>().isTrigger = true; }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (triggered || boss == null) return;
        if (other.GetComponentInParent<PlayerHealth>() == null) return;

        var b = boss.GetComponent<IBoss>();
        if (b == null) { Debug.LogWarning("[BossArena] El objeto 'boss' no tiene un script de jefe.", this); return; }
        triggered = true;
        b.Activate();
    }
}
