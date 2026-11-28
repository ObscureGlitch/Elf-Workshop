using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // HUD pocket strip (UI_Inventory): 5 felt slots with part pictures. Missing parts show as faded silhouettes,
    // carried ones in full colour with a pop and a check.
    //   strip.Show(partIcons);          // the toy's parts in build order (up to 5)
    //   strip.SetHave(index, true);     // picked up
    // Part pictures: Assets/Art/UI/Parts/T_Part_<ToyPrefab>_<PartName>.png (rendered from the real toys).
    public class InventoryStrip : MonoBehaviour
    {
        [SerializeField] Image[] icons = new Image[5];
        [SerializeField] Image[] checks = new Image[5];
        static readonly Color Missing = new Color(0.25f, 0.2f, 0.18f, 0.35f);
        readonly float[] pop = { 1, 1, 1, 1, 1 };

        public void Show(Sprite[] parts)
        {
            for (int i = 0; i < icons.Length; i++)
            {
                bool used = parts != null && i < parts.Length && parts[i];
                icons[i].transform.parent.gameObject.SetActive(used);
                if (!used) continue;
                icons[i].sprite = parts[i];
                icons[i].enabled = true;
                icons[i].color = Missing;
                checks[i].enabled = false;
            }
        }

        public void SetHave(int i, bool have)
        {
            if (i < 0 || i >= icons.Length) return;
            icons[i].color = have ? Color.white : Missing;
            checks[i].enabled = have;
            if (have) { pop[i] = 0f; Sfx.Play("sfx_pop", null, 0.6f, 0.05f, 1.2f); }
        }

        void Update()
        {
            for (int i = 0; i < icons.Length; i++)
            {
                if (pop[i] >= 1f) continue;
                pop[i] = Mathf.Min(1f, pop[i] + Time.unscaledDeltaTime / 0.3f);
                const float s = 1.70158f; float x = pop[i] - 1f; float b = x * x * ((s + 1f) * x + s) + 1f;
                icons[i].rectTransform.localScale = Vector3.one * b;
            }
        }
    }
}
