using TMPro;
using UnityEngine;

namespace ElfWorkshop
{
    // One soft pulse each time a countdown's text changes (e.g. "Keep these settings? 9" once a second).
    // Far under 3 pulses per second; Reduce motion: none.
    public class TickPulse : MonoBehaviour
    {
        [SerializeField] TMP_Text text;
        [SerializeField] float amount = 0.08f;

        string last;
        float t = 1f;

        void OnEnable() { last = text ? text.text : null; t = 1f; transform.localScale = Vector3.one; }

        void Update()
        {
            if (!text) return;
            if (text.text != last) // the owner sets the text every frame; only a changed number pulses
            {
                last = text.text;
                if (!Juice.ReduceMotion) t = 0f;
            }
            if (t >= 1f) return;
            t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.25f);
            float s = 1f + amount * Mathf.Sin(t * Mathf.PI);
            transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
