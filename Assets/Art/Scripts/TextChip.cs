using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // Gift-tag chip behind a HUD text (UI_HUD): the chip shows only while its text has something in it, so gameplay
    // can keep clearing the text as before. Cheap: one length check per frame, no allocations.
    public class TextChip : MonoBehaviour
    {
        [SerializeField] TMP_Text text;
        [SerializeField] Graphic[] backing;   // the chip image (and its shadow comes with it)

        bool shown = true;

        void LateUpdate()
        {
            bool on = text && text.isActiveAndEnabled && !string.IsNullOrEmpty(text.text);
            if (on == shown) return;
            shown = on;
            foreach (var g in backing) if (g) g.enabled = on;
        }
    }
}
