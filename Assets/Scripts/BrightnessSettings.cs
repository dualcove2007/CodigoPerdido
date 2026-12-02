using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Controla el brillo del nivel con un Slider, cambiando la intensidad de la Global Light 2D.
/// El valor se guarda (PlayerPrefs) y se aplica solo al cargar cada nivel.
/// Ponlo en un objeto que SIEMPRE esté activo (por ejemplo "PauseManager"), no en el panel de pausa.
/// </summary>
public class BrightnessSettings : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Slider slider;
    [Tooltip("Opcional: si lo dejas vacío, busca la Global Light 2D de la escena.")]
    [SerializeField] private Light2D globalLight;

    [Header("Rango de intensidad")]
    [SerializeField] private float minIntensity = 0.3f;
    [SerializeField] private float maxIntensity = 1.5f;
    [Tooltip("Intensidad normal del juego (la que tiene tu Global Light 2D).")]
    [SerializeField] private float defaultIntensity = 1f;

    private const string PrefKey = "brightness";

    private void Awake()
    {
        if (globalLight == null) globalLight = FindGlobalLight();
        if (globalLight == null)
            Debug.LogWarning("[Brightness] No encontré ninguna Global Light 2D en la escena.", this);

        float saved = Mathf.Clamp(PlayerPrefs.GetFloat(PrefKey, defaultIntensity), minIntensity, maxIntensity);

        if (slider != null)
        {
            slider.minValue = minIntensity;
            slider.maxValue = maxIntensity;
            slider.SetValueWithoutNotify(saved);
            slider.onValueChanged.AddListener(OnSliderChanged);
        }

        Apply(saved);
    }

    private void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(OnSliderChanged);
    }

    private void OnSliderChanged(float value)
    {
        Apply(value);
        PlayerPrefs.SetFloat(PrefKey, value);
    }

    private void Apply(float value)
    {
        if (globalLight != null) globalLight.intensity = value;
    }

    private static Light2D FindGlobalLight()
    {
        Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsSortMode.None);
        foreach (Light2D l in lights)
        {
            if (l.lightType == Light2D.LightType.Global) return l;
        }
        return null;
    }
}
