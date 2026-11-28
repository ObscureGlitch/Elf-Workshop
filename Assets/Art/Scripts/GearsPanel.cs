using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // Emergency mini-game #2, "Unjam gears": some gears are jammed (red, shaking). Click each jammed gear 3 times to
    // knock it loose; when every gear is free the whole train spins up and the panel reports solved.
    //   panel.Open();  panel.OnSolved.AddListener(...) or panel.Solved += ...;  panel.Close();
    // Same setup as RewirePanel: under a Screen Space canvas with a GraphicRaycaster and an EventSystem.
    public class GearsPanel : MonoBehaviour
    {
        [SerializeField] Sprite panelSprite, gearSprite;
        public UnityEvent OnSolved = new UnityEvent();
        public event Action Solved;

        static readonly Vector2[] Spots = { new(-270, 40), new(-110, -60), new(50, 40), new(210, -60), new(330, 70) };
        static readonly float[] Sizes = { 190, 150, 190, 150, 120 };
        static readonly Color Free = new Color32(0xF5, 0xC5, 0x42, 255), Stuck = new Color32(0xD2, 0x39, 0x3D, 255);

        RectTransform root, board;
        readonly RectTransform[] gears = new RectTransform[5];
        readonly Image[] images = new Image[5];
        readonly int[] hitsLeft = new int[5];
        readonly float[] kick = new float[5];
        float spin, openT = 1f, solvedT = -1f;
        CursorLockMode prevLock;
        bool prevVisible;

        public void Open()
        {
            Build();
            gameObject.SetActive(true);
            // Jam 2 or 3 random gears.
            for (int i = 0; i < 5; i++) hitsLeft[i] = 0;
            int jams = UnityEngine.Random.Range(2, 4);
            while (jams > 0) { int k = UnityEngine.Random.Range(0, 5); if (hitsLeft[k] == 0) { hitsLeft[k] = 3; jams--; } }
            for (int i = 0; i < 5; i++) images[i].color = hitsLeft[i] > 0 ? Stuck : Free;
            prevLock = Cursor.lockState; prevVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            openT = 0f; solvedT = -1f; spin = 0f;
            Sfx.Play("sfx_windup", null, 0.5f);
        }

        public void Close()
        {
            Cursor.lockState = prevLock; Cursor.visible = prevVisible;
            gameObject.SetActive(false);
        }

        internal void Hit(int i)
        {
            if (solvedT >= 0f) return;
            kick[i] = 1f;
            if (hitsLeft[i] <= 0) { Sfx.Play("sfx_pop", null, 0.3f); return; }
            hitsLeft[i]--;
            Sfx.Play("sfx_bonk", null, 0.8f, 0.1f);
            if (hitsLeft[i] == 0) { images[i].color = Free; Sfx.Play("sfx_tape_rip", null, 0.5f, 0.05f, 1.4f); }
            else images[i].color = Color.Lerp(Free, Stuck, hitsLeft[i] / 3f);
            if (Array.TrueForAll(hitsLeft, h => h == 0)) { solvedT = 0f; Sfx.Play("sfx_score_great"); OnSolved.Invoke(); Solved?.Invoke(); }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (openT < 1f) { openT = Mathf.Min(1f, openT + dt / 0.3f); root.localScale = Vector3.one * Back(openT); }
            if (solvedT >= 0f) spin = Mathf.MoveTowards(spin, 240f, dt * 400f);   // whole train spins up once free
            for (int i = 0; i < 5; i++)
            {
                if (!gears[i]) continue;
                kick[i] = Mathf.MoveTowards(kick[i], 0f, dt * 5f);
                float dir = i % 2 == 0 ? 1f : -1f;                                  // neighbours turn opposite ways
                float shake = hitsLeft[i] > 0 ? Mathf.Sin(Time.unscaledTime * 40f + i) * 4f : 0f;
                gears[i].localRotation = Quaternion.Euler(0, 0, gears[i].localEulerAngles.z + dir * spin * dt * (190f / Sizes[i]) + shake * dt * 60f);
                gears[i].localScale = Vector3.one * (1f + 0.12f * kick[i]);
            }
            if (solvedT >= 0f) { solvedT += dt; if (solvedT > 1.0f) { solvedT = -1f; Close(); } }
        }

        void Build()
        {
            if (board) return;
            root = (RectTransform)transform;
            root.sizeDelta = new Vector2(900, 640);
            var bg = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            bg.sprite = panelSprite; bg.preserveAspect = true;
            board = (RectTransform)new GameObject("Board", typeof(RectTransform)).transform;
            board.SetParent(root, false); board.sizeDelta = new Vector2(820, 470); board.anchoredPosition = new Vector2(0, -40);
            for (int i = 0; i < 5; i++)
            {
                var g = (RectTransform)new GameObject($"Gear {i}", typeof(RectTransform)).transform;
                g.SetParent(board, false); g.sizeDelta = Vector2.one * Sizes[i]; g.anchoredPosition = Spots[i];
                images[i] = g.gameObject.AddComponent<Image>(); images[i].sprite = gearSprite;
                var h = g.gameObject.AddComponent<GearClick>(); h.panel = this; h.index = i;
                gears[i] = g;
            }
        }

        static float Back(float t) { const float s = 1.70158f; t -= 1f; return t * t * ((s + 1f) * t + s) + 1f; }
    }
}
