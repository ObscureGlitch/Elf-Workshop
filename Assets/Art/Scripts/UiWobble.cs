using UnityEngine;
using UnityEngine.EventSystems;

namespace ElfWorkshop
{
    // Playful idle motion for UI pieces: a gentle bob and wiggle, and a squishy grow on hover (buttons).
    // Visual only, no allocations. Each instance gets its own phase so a row of buttons doesn't move in lockstep.
    public class UiWobble : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] float bob = 6f;          // pixels
        [SerializeField] float wiggle = 2f;       // degrees
        [SerializeField] float speed = 1.6f;
        [SerializeField] float hoverScale = 1.12f;
        [SerializeField] float fall = 0f;         // pixels per second downward (snowflakes); wraps at the bottom

        RectTransform rt;
        Vector2 basePos;
        float phase, hover, target;

        void Awake()
        {
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            phase = Random.value * 10f;
        }

        void Update()
        {
            float t = Time.unscaledTime * speed + phase;
            if (fall > 0f)
            {
                basePos.y -= fall * Time.unscaledDeltaTime;
                if (basePos.y < -700f) basePos.y = 700f;
            }
            rt.anchoredPosition = basePos + new Vector2(fall > 0f ? Mathf.Sin(t * 0.7f) * 20f : 0f, Mathf.Sin(t) * bob);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.8f + 1f) * wiggle);
            hover = Mathf.MoveTowards(hover, target, Time.unscaledDeltaTime * 6f);
            float s = 1f + (hoverScale - 1f) * Back(hover);
            rt.localScale = new Vector3(s, s, 1f);
        }

        public void OnPointerEnter(PointerEventData e) { target = 1f; Sfx.Play("sfx_pop", null, 0.4f); }
        public void OnPointerExit(PointerEventData e) => target = 0f;

        static float Back(float x) { const float s = 1.70158f; x -= 1f; return x * x * ((s + 1f) * x + s) + 1f; }
    }
}
