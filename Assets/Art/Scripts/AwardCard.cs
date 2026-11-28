using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // End-of-night award card (UI_AwardCard prefab). Text comes from vault/Design/UI Text.md "Awards".
    //   card.Show("PaperGoblin", "Paper Goblin", "Used paper like it was free. Santa is concerned.", "Red Elf", playerIndex: 1, delay: 0.3f);
    // icon keys: Butterfingers, Fixer, PaperGoblin, NeatFreak, SpeedElf, CandyCaneHunter, Chatterbox.
    // Pops in after `delay` with a little swing, like a gift tag hanging from its string.
    public class AwardCard : MonoBehaviour
    {
        [SerializeField] Image icon, hat;
        [SerializeField] TMP_Text title, blurb, winner;
        [SerializeField] Sprite[] icons;   // T_Award_<key>
        [SerializeField] Sprite[] hats;    // T_Hat_P1..P4

        float t = -1f, wait;
        bool popped;

        public void Show(string key, string awardTitle, string awardBlurb, string winnerName, int playerIndex, float delay = 0f)
        {
            gameObject.SetActive(true);
            foreach (var s in icons) if (s && s.name == "T_Award_" + key) icon.sprite = s;
            title.text = awardTitle;
            blurb.text = awardBlurb;
            winner.text = winnerName;
            hat.enabled = playerIndex >= 0 && playerIndex < hats.Length;
            if (hat.enabled) hat.sprite = hats[playerIndex];
            transform.localScale = Vector3.zero;
            wait = delay; t = 0f; popped = false;
        }

        void Update()
        {
            if (t < 0f) return;
            if (wait > 0f) { wait -= Time.unscaledDeltaTime; return; }
            if (!popped) { popped = true; Sfx.Play("sfx_pop", null, 0.6f); }
            t += Time.unscaledDeltaTime;
            float x = Mathf.Clamp01(t / 0.4f);
            const float s = 1.70158f; float b = x - 1f; b = b * b * ((s + 1f) * b + s) + 1f;
            transform.localScale = Vector3.one * b;
            transform.localRotation = Quaternion.Euler(0, 0, 8f * Mathf.Exp(-t * 3f) * Mathf.Sin(t * 9f));   // swings like a hanging tag
            if (t > 3f) t = -1f;
        }
    }
}
