using UnityEngine;

namespace BasketWar.Bootstrap
{
    /// <summary>
    /// Presentation-only pulse used by the generated arena's magical team lights.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArenaLightPulse : MonoBehaviour
    {
        [SerializeField] private Light targetLight;
        [SerializeField, Min(0f)] private float minimumIntensity = 4f;
        [SerializeField, Min(0f)] private float maximumIntensity = 7f;
        [SerializeField, Min(0.01f)] private float cyclesPerSecond = 0.35f;
        [SerializeField, Range(0f, 1f)] private float phaseOffset;

        private void Awake()
        {
            if (targetLight == null)
            {
                targetLight = GetComponent<Light>();
            }
        }

        private void Update()
        {
            if (targetLight == null)
            {
                return;
            }

            float wave = Mathf.Sin((Time.unscaledTime * cyclesPerSecond + phaseOffset) * Mathf.PI * 2f);
            targetLight.intensity = Mathf.Lerp(minimumIntensity, maximumIntensity, wave * 0.5f + 0.5f);
        }

        public void Configure(
            Light lightReference,
            float lowIntensity,
            float highIntensity,
            float frequency,
            float phase)
        {
            targetLight = lightReference;
            minimumIntensity = Mathf.Max(0f, lowIntensity);
            maximumIntensity = Mathf.Max(minimumIntensity, highIntensity);
            cyclesPerSecond = Mathf.Max(0.01f, frequency);
            phaseOffset = Mathf.Repeat(phase, 1f);
        }
    }
}
