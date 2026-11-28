using UnityEngine;

namespace ElfWorkshop
{
    // On the Siren prefab: when on, a red spot light sweeps round and the light pulses; off = dark and still.
    //   siren.SetOn(true) when the belt breaks, SetOn(false) when it's fixed.
    public class SirenLight : MonoBehaviour
    {
        [SerializeField] Light spin;
        [SerializeField] float turnsPerSecond = 1.2f;
        [SerializeField] float intensity = 6f;
        bool on;

        void Awake() => SetOn(false);

        public void SetOn(bool value)
        {
            on = value;
            if (spin) spin.enabled = on;
            // no siren sound: the user wants emergencies silent (red light and TV alert stay)
        }

        void Update()
        {
            if (!on || !spin) return;
            spin.transform.Rotate(0f, 360f * turnsPerSecond * Time.deltaTime, 0f, Space.World);
            spin.intensity = intensity * (0.75f + 0.25f * Mathf.Sin(Time.time * 12f));
        }
    }
}
