using UnityEngine;
using UnityEngine.EventSystems;

namespace ElfWorkshop
{
    // Gift-tag button feel (vault/Design/UI.md §2): a small fixed hand-placed tilt, and on hover or controller focus
    // it snaps straight and grows to 1.06 with a back-out ease. Touches only localScale/localRotation, so it works
    // inside layout groups. Reduce motion: no grow animation, the tilt still snaps to 0 on focus.
    public class GiftButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] float tilt = 1.5f;       // degrees; the sign and amount come from the name, so rebuilds don't jitter
        [SerializeField] float hoverScale = 1.06f;

        float rest, t, target;
        bool pointer, selected;

        void Awake()
        {
            int h = 0; foreach (char c in name) h = h * 31 + c;
            rest = ((h & 0xff) / 255f * 2f - 1f) * tilt;
            transform.localRotation = Quaternion.Euler(0, 0, rest);
        }

        void OnDisable() { pointer = selected = false; target = t = 0f; Apply(); }

        void Update()
        {
            if (Mathf.Approximately(t, target)) return;
            t = Juice.ReduceMotion ? target : Mathf.MoveTowards(t, target, Time.unscaledDeltaTime * 7f);
            Apply();
        }

        void Apply()
        {
            float s = 1f + (hoverScale - 1f) * Back(t);
            transform.localScale = new Vector3(s, s, 1f);
            transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(rest, 0f, Mathf.Clamp01(t)));
        }

        void Set() { target = pointer || selected ? 1f : 0f; }
        public void OnPointerEnter(PointerEventData e) { pointer = true; Set(); Sfx.Play("sfx_pop", null, 0.3f); }
        public void OnPointerExit(PointerEventData e) { pointer = false; Set(); }
        public void OnSelect(BaseEventData e) { selected = true; Set(); }
        public void OnDeselect(BaseEventData e) { selected = false; Set(); }

        static float Back(float x) { const float s = 1.70158f; x -= 1f; return x * x * ((s + 1f) * x + s) + 1f; }
    }
}
