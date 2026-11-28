using UnityEngine;

namespace ElfWorkshop
{
    // Cozy fire flicker: wobbles a light's intensity with smooth noise. No allocations.
    [RequireComponent(typeof(Light))]
    public class FlickerLight : MonoBehaviour
    {
        [SerializeField] float amount = 0.25f;   // +-25% of the base intensity
        [SerializeField] float speed = 6f;

        Light lightRef;
        float baseIntensity, seed;

        void Awake()
        {
            lightRef = GetComponent<Light>();
            baseIntensity = lightRef.intensity;
            seed = Random.value * 100f;
        }

        void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;
            lightRef.intensity = baseIntensity * (1f + amount * n);
        }
    }
}
