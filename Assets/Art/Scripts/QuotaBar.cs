using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // Team quota bar (UI_QuotaBar): a candy-cane frame, a gold fill that slides up, the coin bouncing on each gain.
    //   bar.Set(coins, quota);   // label text is Game Dev's, e.g. "Team: {0} of {1} coins" from UI Text.md
    public class QuotaBar : MonoBehaviour
    {
        [SerializeField] Image fill;
        [SerializeField] RectTransform coin;
        [SerializeField] TMP_Text label;

        float shown, target, bounce = 1f;

        public void Set(int coins, int quota, string text = null)
        {
            float t = quota > 0 ? Mathf.Clamp01(coins / (float)quota) : 0f;
            if (t > target) { bounce = 0f; Sfx.Play("sfx_pop", null, 0.4f, 0.05f, 1.3f); }
            target = t;
            if (text != null) label.text = text;
            if (t >= 1f && shown < 1f) Sfx.Play("sfx_score_great", null, 0.8f);
        }

        void Update()
        {
            shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 0.8f);
            fill.fillAmount = shown;
            bounce = Mathf.Min(1f, bounce + Time.unscaledDeltaTime / 0.35f);
            const float s = 1.70158f; float x = bounce - 1f; float b = x * x * ((s + 1f) * x + s) + 1f;
            coin.localScale = Vector3.one * (bounce < 1f ? 0.7f + 0.3f * b + 0.15f * Mathf.Sin(bounce * Mathf.PI) : 1f);
        }
    }
}
