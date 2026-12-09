using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Slider de volumen general (efectos + música). Se guarda solo (PlayerPrefs).
/// Ponlo en un objeto que SIEMPRE esté activo (por ejemplo "PauseManager"), no en el panel de pausa.
/// Sirve igual en el menú principal si algún día pones el slider ahí.
/// </summary>
public class VolumeSettings : MonoBehaviour
{
    [SerializeField] private Slider slider;
    private float lastClickTime;

    private void Awake()
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(AudioManager.Volume);
        slider.onValueChanged.AddListener(OnChanged);
    }

    private void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(OnChanged);
    }

    private void OnChanged(float v)
    {
        AudioManager.Volume = v;
        // sonido de prueba mientras arrastras (sin saturar)
        if (Time.unscaledTime - lastClickTime > 0.15f)
        {
            lastClickTime = Time.unscaledTime;
            AudioManager.Play("coin", 0.5f);
        }
    }
}
