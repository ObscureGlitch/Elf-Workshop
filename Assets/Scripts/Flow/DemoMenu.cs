using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // Hidden judge-demo menu: F1 (or `) toggles it in any state. Each button is a one-line call into NightFlow's
    // Demo* hooks. Built on first open; when closed it costs one key check per frame. Only affects this player.
    public class DemoMenu : MonoBehaviour
    {
        NightFlow flow;
        ElfController elf;
        GameObject panel;
        bool wasLocked;

        public void Init(NightFlow f, ElfController e) { flow = f; elf = e; }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !(kb.f1Key.wasPressedThisFrame || kb.backquoteKey.wasPressedThisFrame || (panel && panel.activeSelf && kb.escapeKey.wasPressedThisFrame))) return;
            if (!panel) Build();
            bool open = !panel.activeSelf;
            panel.SetActive(open);
            if (open) { wasLocked = ElfController.PointerLocked; ElfController.SetPointerLocked(false); }
            else if (wasLocked) ElfController.SetPointerLocked(true);
            flow.DemoMenuOpen = open; // NightFlow keeps the elf still while the menu has the mouse
            if (!open) flow.DemoMenuClosedFrame = Time.frameCount; // that Esc closed this menu, it doesn't also pause
        }

        void Build()
        {
            var canvas = flow.HudCanvas;
            panel = new GameObject("DemoMenu", typeof(RectTransform), typeof(Image), typeof(GridLayoutGroup));
            var rt = (RectTransform)panel.transform;
            rt.SetParent(canvas.transform, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f); rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(24f, 0f); rt.sizeDelta = new Vector2(660f, 756f);
            panel.GetComponent<Image>().color = new Color(0.17f, 0.11f, 0.08f, 0.92f);
            var grid = panel.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(310f, 52f); grid.spacing = new Vector2(10f, 8f);
            grid.padding = new RectOffset(14, 14, 14, 14); grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2;

            Add("Belt jam now", flow.DemoBeltJam);
            Add("Gift pile-up now", flow.DemoPileUp);
            Add("Fix emergency", flow.DemoFix);
            Add("+100 coins", flow.DemoCoins);
            Add("Fill quota (3 stars)", flow.DemoFillQuota);
            Add("Fail quota (cancelled)", flow.DemoFailQuota);
            Add("Give all parts", flow.DemoGiveParts);
            Add("Auto-build toy", flow.DemoBuild);
            Add("Auto-wrap gift", flow.DemoWrap);
            Add("Hand in gift now", flow.DemoHandIn);
            Add("Skip round", flow.DemoSkipRound);
            Add("Jump to final round", flow.DemoFinalRound);
            Add("Show finale + awards", flow.DemoFinale);
            Add("Open the shop", flow.DemoShop);
            Add("Freeze timer (toggle)", flow.DemoFreezeTimer);
            Add("Time's up now", flow.DemoTimeUp);
            Add("Go: wrapping hall", () => flow.DemoTeleport(new Vector3(0f, 0.05f, -2f)));
            Add("Go: belt room", () => flow.DemoTeleport(new Vector3(5f, 0.05f, 8f)));
            Add("Go: repair corner", () => flow.DemoTeleport(new Vector3(-6f, 0.05f, 8f)));
            Add("Go: kitchen", () => flow.DemoTeleport(new Vector3(-17.5f, 0.05f, -7f)));
            Add("Go: postal office", () => flow.DemoTeleport(new Vector3(15f, 0.05f, -9f)));
            Add("Go: living room", () => flow.DemoTeleport(new Vector3(-16f, 0.05f, 1f)));
            Add("Go: lounge", () => flow.DemoTeleport(new Vector3(-2f, 0.05f, -8f)));
            Add("Close (F1)", () => { panel.SetActive(false); flow.DemoMenuOpen = false; if (wasLocked) ElfController.SetPointerLocked(true); });
            panel.SetActive(false);
        }

        void Add(string label, Action action)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(panel.transform, false);
            go.GetComponent<Image>().color = new Color(0.95f, 0.89f, 0.78f);
            go.GetComponent<Button>().onClick.AddListener(() => action());
            var text = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(go.transform, false);
            var trt = (RectTransform)text.transform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            text.font = flow.HudFont; text.fontSize = 26f; text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.24f, 0.13f, 0.08f); text.text = label; text.raycastTarget = false;
        }
    }
}
