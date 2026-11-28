using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // Emergency mini-game #1, "Rewire" (Among Us style): drag each coloured plug on the left to the socket with the
    // same colour (and shape, for colour-blind players) on the right. Mouse-driven uGUI; the cursor unlocks while open.
    //   panel.Open();  panel.OnSolved.AddListener(...) or panel.Solved += ...;  panel.Close();
    // Lives under a Screen Space canvas with a GraphicRaycaster and an EventSystem. Builds its own layout on first Open.
    public class RewirePanel : MonoBehaviour
    {
        [SerializeField] Sprite panelSprite, socketSprite, plugSprite;
        [SerializeField] Sprite[] shapeSprites;   // Circle, Star, Square, Triangle
        public UnityEvent OnSolved = new UnityEvent();
        public event Action Solved;

        public bool IsOpen => gameObject.activeSelf;

        static readonly Color[] WireColors =
        {
            new Color32(0xD2, 0x39, 0x3D, 255),   // red
            new Color32(0xF5, 0xC5, 0x42, 255),   // gold
            new Color32(0x3A, 0x86, 0xFF, 255),   // blue
            new Color32(0x3C, 0xB0, 0x5A, 255),   // green
        };

        RectTransform root, board;
        readonly RectTransform[] left = new RectTransform[4], right = new RectTransform[4], plugs = new RectTransform[4], wires = new RectTransform[4];
        readonly bool[] done = new bool[4];
        int dragging = -1;
        float openT = 1f, solvedT = -1f;
        CursorLockMode prevLock;
        bool prevVisible;

        public void Open()
        {
            Build();
            gameObject.SetActive(true);
            Shuffle();
            prevLock = Cursor.lockState; prevVisible = Cursor.visible;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            openT = 0f; solvedT = -1f;
            Sfx.Play("sfx_windup", null, 0.5f);
        }

        public void Close()
        {
            Cursor.lockState = prevLock; Cursor.visible = prevVisible;
            dragging = -1;
            gameObject.SetActive(false);
        }

        void Update()
        {
            if (openT < 1f)
            {
                openT = Mathf.Min(1f, openT + Time.unscaledDeltaTime / 0.3f);
                root.localScale = Vector3.one * Back(openT);
            }
            for (int i = 0; i < 4; i++) StretchWire(i);
            if (solvedT >= 0f)
            {
                solvedT += Time.unscaledDeltaTime;
                board.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(solvedT * 30f) * Mathf.Max(0f, 1f - solvedT));
                if (solvedT > 0.8f) { solvedT = -1f; Close(); }
            }
        }

        // ------------------------------------------------------------------ dragging (called by the plug handles)

        internal void BeginDrag(int i) { if (!done[i] && solvedT < 0f) { dragging = i; Sfx.Play("sfx_pop", null, 0.5f); } }

        internal void Drag(int i, PointerEventData e)
        {
            if (dragging != i) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(board, e.position, e.pressEventCamera, out var p))
                plugs[i].anchoredPosition = p;
        }

        internal void EndDrag(int i)
        {
            if (dragging != i) return;
            dragging = -1;
            var target = right[i];
            if ((plugs[i].anchoredPosition - target.anchoredPosition).magnitude < 70f)
            {
                plugs[i].anchoredPosition = target.anchoredPosition;
                done[i] = true;
                Sfx.Play("sfx_tape_rip", null, 0.4f, 0.05f, 1.6f);   // a snappy click
                if (Array.TrueForAll(done, d => d)) Win();
            }
            else
            {
                plugs[i].anchoredPosition = left[i].anchoredPosition + new Vector2(60f, 0f);   // springs back
                Sfx.Play("sfx_bonk", null, 0.6f);
            }
        }

        void Win()
        {
            solvedT = 0f;
            Sfx.Play("sfx_score_great");
            OnSolved.Invoke();
            Solved?.Invoke();
        }

        // ------------------------------------------------------------------ layout

        void Shuffle()
        {
            var ys = new[] { 165f, 55f, -55f, -165f };
            var lo = (float[])ys.Clone(); var ro = (float[])ys.Clone();
            for (int k = 3; k > 0; k--) { int a = UnityEngine.Random.Range(0, k + 1); (lo[k], lo[a]) = (lo[a], lo[k]); int b = UnityEngine.Random.Range(0, k + 1); (ro[k], ro[b]) = (ro[b], ro[k]); }
            for (int i = 0; i < 4; i++)
            {
                left[i].anchoredPosition = new Vector2(-330f, lo[i] - 40f);
                right[i].anchoredPosition = new Vector2(330f, ro[i] - 40f);
                plugs[i].anchoredPosition = left[i].anchoredPosition + new Vector2(60f, 0f);
                done[i] = false;
            }
        }

        void StretchWire(int i)
        {
            if (!wires[i]) return;
            Vector2 a = left[i].anchoredPosition, b = plugs[i].anchoredPosition;
            var d = b - a;
            wires[i].anchoredPosition = (a + b) * 0.5f;
            wires[i].sizeDelta = new Vector2(d.magnitude, 22f);
            wires[i].localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        void Build()
        {
            if (board) return;
            root = (RectTransform)transform;
            root.sizeDelta = new Vector2(900, 640);
            var bg = gameObject.GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            bg.sprite = panelSprite; bg.preserveAspect = true;
            board = Child("Board", root, new Vector2(820, 470), Vector2.zero);
            for (int i = 0; i < 4; i++)
            {
                wires[i] = Child($"Wire {i}", board, new Vector2(10, 22), Vector2.zero);
                var wi = wires[i].gameObject.AddComponent<Image>(); wi.color = WireColors[i]; wi.raycastTarget = false;
                left[i] = Socket($"Left {i}", i);
                right[i] = Socket($"Right {i}", i);
            }
            for (int i = 0; i < 4; i++)   // plugs last so they draw on top
            {
                plugs[i] = Child($"Plug {i}", board, new Vector2(90, 90), Vector2.zero);
                var pi = plugs[i].gameObject.AddComponent<Image>(); pi.sprite = plugSprite; pi.color = WireColors[i];
                var h = plugs[i].gameObject.AddComponent<RewirePlug>(); h.panel = this; h.index = i;
                if (shapeSprites != null && i < shapeSprites.Length) Icon(plugs[i], shapeSprites[i], 34f);
            }
        }

        RectTransform Socket(string name, int i)
        {
            var s = Child(name, board, new Vector2(110, 110), Vector2.zero);
            var img = s.gameObject.AddComponent<Image>(); img.sprite = socketSprite; img.raycastTarget = false;
            var ring = Child("Colour", s, new Vector2(124, 124), Vector2.zero);
            var ri = ring.gameObject.AddComponent<Image>(); ri.color = WireColors[i]; ri.raycastTarget = false;
            ring.SetAsFirstSibling();
            if (shapeSprites != null && i < shapeSprites.Length) Icon(s, shapeSprites[i], 30f);
            return s;
        }

        static void Icon(RectTransform parent, Sprite s, float size)
        {
            var ic = Child("Shape", parent, Vector2.one * size, Vector2.zero);
            var img = ic.gameObject.AddComponent<Image>(); img.sprite = s; img.raycastTarget = false; img.color = new Color(1, 1, 1, 0.85f);
        }

        static RectTransform Child(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false); rt.sizeDelta = size; rt.anchoredPosition = pos;
            return rt;
        }

        static float Back(float t) { const float s = 1.70158f; t -= 1f; return t * t * ((s + 1f) * t + s) + 1f; }
    }
}
