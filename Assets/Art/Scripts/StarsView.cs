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

        static readonly Color Empty = Palette.StarEmpty;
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
                big[i].rectTransform.localScale = clock < start ? Vector3.zero : Vector3.one * Stamp(x);
                if (before < start + popSeconds * 0.5f && clock >= start + popSeconds * 0.5f) { Juice.Kick(0.25f); Celebrate(i); }
            }
            if (clock > earned * popGap + popSeconds) clock = -1f;
        }

        // Finale payoff (Game art review of PR #16): flat paper cards, not cubes. Each star's landing drops a flurry from
        // above the view on its side (the centre star splits left and right), so the stars stay clear; the last earned
        // star adds a sideways fan from behind the star row (bigger for 3 stars) and a gold shine. Mostly cream and gold,
        // red and pine green as accents. World-space, behind the overlay UI. Switch: Juice.ScoreFx.
        static ParticleSystem cards;
        static readonly Color[] CardColours = { Palette.Walls, Palette.Walls, Palette.Walls, Palette.Accent, Palette.Accent, Palette.Accent, Palette.Props, Palette.ElfPrimary };
        static readonly Vector3 CardSize = new Vector3(0.03f, 0.048f, 0.0015f);   // 1:1.6 paper card, about crosshair size at 2.5 m

        void Celebrate(int star)
        {
            if (!Juice.ScoreFx) return;
            var cam = ViewCamera();
            var ps = Cards();
            if (!cam || !ps) return;
            var t = cam.transform;
            float side = star - 1;   // -1, 0, 1: which star of the row
            var top = t.position + t.forward * 2.6f + t.up * 1.9f;   // just above the top of the view
            int n = FxQuality.Count(26);
            for (int k = 0; k < n; k++)
            {
                float s = side != 0f ? side : (k % 2 == 0 ? -1f : 1f);   // the middle star's flurry falls either side of it
                var at = top + t.right * (s * Random.Range(0.6f, 1.6f)) + t.forward * Random.Range(-0.3f, 0.6f);
                Card(ps, at, t.right * (s * Random.Range(0.05f, 0.35f)) - t.up * Random.Range(0.1f, 0.35f));
            }
            if (star != earned - 1) return;
            var behind = t.position + t.forward * 3.8f + t.up * 1.1f;   // behind the star row: fans out sideways
            int big = FxQuality.Count(earned == 3 ? 130 : 70);
            for (int k = 0; k < big; k++)
            {
                float s = k % 2 == 0 ? -1f : 1f;
                Card(ps, behind + Random.insideUnitSphere * 0.15f,
                     t.right * (s * Random.Range(1.6f, 3.2f)) + t.up * Random.Range(0.6f, 1.8f) + t.forward * Random.Range(-0.3f, 0.3f));
            }
            FxPool.Play("FX_StarShine", t.position + t.forward * 2.2f + t.up * 0.9f);
        }

        static void Card(ParticleSystem ps, Vector3 at, Vector3 velocity)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = at, velocity = velocity,
                startSize3D = CardSize * Random.Range(0.85f, 1.15f),
                rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                startColor = CardColours[Random.Range(0, CardColours.Length)],
            };
            ps.Emit(p, 1);
        }

        // One long-lived copy of FX_Confetti (its mesh and material), retuned to flutter: slow fall, drag, tumble, a little noise.
        static ParticleSystem Cards()
        {
            if (cards) return cards;
            var prefab = Resources.Load<ParticleSystem>("FX/FX_Confetti");
            if (!prefab) return null;
            cards = Instantiate(prefab);
            cards.name = "Finale Cards";
            var main = cards.main;
            main.loop = false; main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 3.4f; main.gravityModifier = 0.12f;
            main.startSize3D = true; main.startRotation3D = true;
            main.maxParticles = FxQuality.Cap(320);
            var emission = cards.emission; emission.enabled = false;
            var colour = cards.colorOverLifetime; colour.enabled = false;
            var size = cards.sizeOverLifetime; size.enabled = false;
            var spin = cards.rotationOverLifetime;
            spin.enabled = true; spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-7f, 7f); spin.y = new ParticleSystem.MinMaxCurve(-4f, 4f); spin.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
            var drag = cards.limitVelocityOverLifetime;
            drag.enabled = true; drag.limit = 50f; drag.drag = 1.4f;   // paper: quick to lose its burst speed, slow terminal fall
            var noise = cards.noise;
            noise.enabled = true; noise.strength = 0.35f; noise.frequency = 0.6f; noise.scrollSpeed = 0.4f;
            noise.quality = ParticleSystemNoiseQuality.Low;
            return cards;
        }

        // Camera.main can be null in first person (the elf camera is untagged): take the top enabled camera.
        static Camera ViewCamera()
        {
            if (Camera.main) return Camera.main;
            Camera best = null;
            foreach (var c in Camera.allCameras) if (!best || c.depth > best.depth) best = c;
            return best;
        }

        void Build()
        {
            if (big != null && big.Length == 3 && big[0] && small != null && small.Length == 3) return; // also rebuild after an Editor script reload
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

        // Stamp: comes down from 1.8x, hits 1 at half time, squashes to 0.9 and springs back to 1.
        static float Stamp(float t)
        {
            if (t < 0.5f) { float k = t / 0.5f; return Mathf.Lerp(1.8f, 1f, k * k); }
            return 1f - 0.1f * Mathf.Sin((t - 0.5f) / 0.5f * Mathf.PI);
        }
    }
}
