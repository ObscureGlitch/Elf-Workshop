using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // Finale stars: three big stars that pop in one by one, and a "Best:" line with three small ones.
    // Add to an empty RectTransform under the HUD canvas, set starSprite = Assets/Art/UI/T_Star.png, then:
    //   stars.Show(earned, best);   // 0..3 each
    //   stars.Hide();
    // Builds its own children on first use. Gold only for earned stars (gold = good things).
    public class StarsView : MonoBehaviour
    {
        [SerializeField] Sprite starSprite;
        [SerializeField] float bigSize = 110f, smallSize = 40f, popGap = 0.22f, popSeconds = 0.25f;

        static readonly Color Empty = new(0.45f, 0.45f, 0.45f, 0.35f);
        Image[] big, small;
        TMP_Text bestLabel;
        int earned;
        float clock = -1f;   // < 0: not animating

        public void Show(int stars, int best)
        {
            Build();
            gameObject.SetActive(true);
            earned = Mathf.Clamp(stars, 0, 3);
            best = Mathf.Clamp(best, 0, 3);
            for (int i = 0; i < 3; i++)
            {
                big[i].color = i < earned ? Color.white : Empty;
                big[i].rectTransform.localScale = i < earned ? Vector3.zero : Vector3.one; // earned ones pop in
                small[i].color = i < best ? Color.white : Empty;
            }
            clock = 0f;
        }

        public void Hide() { clock = -1f; gameObject.SetActive(false); }

        void Update()
        {
            if (clock < 0f) return;
            float before = clock;
            clock += Time.deltaTime;
            for (int i = 0; i < earned; i++)
            {
                float start = i * popGap;
                if (before < start && clock >= start)
                    Sfx.Play(i == 2 ? "sfx_score_great" : "sfx_pop", null, 0.8f, 0f, 1f + 0.15f * i); // rising pops, a fanfare on 3
                float x = Mathf.Clamp01((clock - start) / popSeconds);
                big[i].rectTransform.localScale = Vector3.one * BackOut(x);
            }
            if (clock > earned * popGap + popSeconds) clock = -1f;
        }

        void Build()
        {
            if (big != null) return;
            var row = Child("Stars", transform, new Vector2(bigSize * 3.4f, bigSize), new Vector2(0, smallSize * 0.8f));
            big = new Image[3];
            for (int i = 0; i < 3; i++)
                big[i] = Star($"Star {i + 1}", row, bigSize, new Vector2((i - 1) * bigSize * 1.15f, i == 1 ? bigSize * 0.12f : 0f));

            var bestRow = Child("Best", transform, new Vector2(smallSize * 7f, smallSize), new Vector2(0, -bigSize * 0.75f));
            var label = Child("Label", bestRow, new Vector2(smallSize * 3f, smallSize), new Vector2(-smallSize * 1.9f, 0));
            bestLabel = label.gameObject.AddComponent<TextMeshProUGUI>();
            bestLabel.text = "Best:";
            bestLabel.fontSize = smallSize * 0.8f;
            bestLabel.fontStyle = FontStyles.Bold;
            bestLabel.color = Palette.ElfLeather;
            bestLabel.alignment = TextAlignmentOptions.Right;
            bestLabel.raycastTarget = false;
            small = new Image[3];
            for (int i = 0; i < 3; i++)
                small[i] = Star($"Best {i + 1}", bestRow, smallSize, new Vector2(i * smallSize * 1.05f, 0));
        }

        Image Star(string name, Transform parent, float size, Vector2 pos)
        {
            var img = Child(name, parent, Vector2.one * size, pos).gameObject.AddComponent<Image>();
            img.sprite = starSprite; img.preserveAspect = true; img.raycastTarget = false;
            return img;
        }

        static RectTransform Child(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            return rt;
        }

        static float BackOut(float t)
        {
            const float s = 1.70158f;
            t -= 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }
    }
}
