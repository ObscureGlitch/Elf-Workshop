using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // Visual only. Put it on NightFlow's BannerText: a cream gift-tag panel sized to the text,
    // a back-out pop whenever the text changes, and extra flair for the end-of-night lines.
    // Creates its own panel at runtime, so no scene wiring beyond adding the component.
    [RequireComponent(typeof(TMP_Text))]
    public class BannerStyle : MonoBehaviour
    {
        [SerializeField] Sprite panelSprite;          // Assets/Art/UI/T_UI_Pill.png (9-sliced)
        [SerializeField] Vector2 padding = new(60, 36);
        [SerializeField] float popSeconds = 0.3f;

        TMP_Text text;
        RectTransform panel;
        Image panelImage;
        string shown = "";
        float popT = 1f;

        void Awake()
        {
            text = GetComponent<TMP_Text>();
            text.color = Palette.ElfLeather;   // chocolate text on the cream tag
            var go = new GameObject("Banner Panel", typeof(RectTransform), typeof(Image));
            panel = (RectTransform)go.transform;
            panel.SetParent(transform.parent, false);
            panel.SetSiblingIndex(transform.GetSiblingIndex()); // drawn just behind the text
            panelImage = go.GetComponent<Image>();
            panelImage.sprite = panelSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.raycastTarget = false;
            go.SetActive(false);
        }

        void LateUpdate()
        {
            if (text.text != shown) Changed(text.text);
            if (!panel.gameObject.activeSelf || popT >= 1f) return;   // settled: nothing to animate or re-size until the text changes

            popT = Mathf.Min(1f, popT + Time.deltaTime / popSeconds);
            float s = BackOut(popT);
            transform.localScale = panel.localScale = Vector3.one * s;

            var rt = (RectTransform)transform;
            panel.anchorMin = rt.anchorMin; panel.anchorMax = rt.anchorMax; panel.pivot = rt.pivot;
            panel.anchoredPosition = rt.anchoredPosition;
            var size = text.GetRenderedValues(false);
            panel.sizeDelta = new Vector2(Mathf.Max(size.x, 120f), Mathf.Max(size.y, 40f)) + padding;
        }

        void Changed(string now)
        {
            shown = now;
            bool any = !string.IsNullOrWhiteSpace(now);
            panel.gameObject.SetActive(any);
            if (!any) return;
            popT = 0f;

            // shortcut: reads NightFlow's wording; switch to an event if the finale text changes
            bool golden = now.Contains("Golden Hat");
            panelImage.color = golden ? Color.Lerp(Color.white, Palette.Accent, 0.55f) : Color.white;
            if (golden) Sfx.Play("sfx_score_great");
            else if (now.Contains("ELF WORKSHOP")) Sfx.Play("sfx_jingle");
        }

        static float BackOut(float t)
        {
            const float s = 1.70158f;
            t -= 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }
    }
}
