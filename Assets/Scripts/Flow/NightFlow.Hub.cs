using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // Hub flow M1 (vault/Design/Spec-Hub.md section 4): Title -> HUB_IDLE (walk the house, shop at the counter,
    // ring the bell) -> COUNTDOWN (3 s) -> NIGHT (each elf at their bench) -> RESULTS (finale) -> HUB_IDLE.
    // shortcut: solo and hot-seat only. Online keeps the title -> night flow until Netcode's lobby can run several
    // nights in one session; then the host drives this state machine (ready check, forced start) from these events.
    public partial class NightFlow
    {
        public enum HubState { Idle, Countdown, Night, Results }
        public HubState Hub { get; private set; } = HubState.Results;
        public event System.Action<HubState> HubStateChanged;
        public event System.Action<float, bool> CountdownStarted;   // (seconds, forced by the host)
        public event System.Action<int, int> NightStarted;          // (seed, night)
        public event System.Action<ShopItem> Purchased;
        public event System.Action<int> TreeProgress;               // team quota progress in percent, for the giant tree's lights
        public event System.Action<int> TreeOrnaments;              // ornaments on the tree (one per star earned, saved)

        bool inHubIdle;
        static Transform Anchor(string n) { var go = GameObject.Find(n); return go ? go.transform : null; } // Env_Hub (additive) anchors
        bool HubLoaded => Anchor("HUB_Bell_Interact");

        void SetHub(HubState s) { if (Hub == s) return; Hub = s; SessionLog.Log("hub_state", s.ToString(), night); HubStateChanged?.Invoke(s); }

        // Within 2.5 m and roughly facing it.
        bool AtAnchor(Transform t) =>
            t && Vector3.Distance(elf.transform.position, t.position) < 2.5f
              && Vector3.Dot(elf.AimRay.direction, (t.position - elf.AimRay.origin).normalized) > 0.7f;

        IEnumerator HubIdle()
        {
            SetHub(HubState.Idle);
            UseOverview(false);
            SetHud($"Night {night}", "", "", "", "", "");
            var spawn = Anchor("HUB_Spawn_1");
            if (spawn) elf.Teleport(spawn.position, spawn.eulerAngles.y);
            var bell = Anchor("HUB_Bell_Interact"); var counter = Anchor("HUB_Shop_Interact");
            if (tools) tools.Show(ViewModelTools.Tool.Hands);
            inHubIdle = true;
            TakeConfirm();
            while (true)
            {
                if (Paused) { yield return null; continue; }
                elf.CanMove = !DemoMenuOpen;
                bool atBell = AtAnchor(bell), atShop = shopUI && AtAnchor(counter);
                ShowPrompt(atBell ? $"<b>[{Controls.Key(Controls.Interact)}]</b> ring the bell: start night {night}" : atShop ? $"<b>[{Controls.Key(Controls.Interact)}]</b> open the shop" : null);
                hintText.text = CaptureHint + $"Night {night}   ·   ring the <b>bell</b> under the night board to start   ·   the <b>shop</b> counter is by the tree";
                bool e = Controls.Interact.WasPressedThisFrame();
                if (e && atShop)
                {
                    inHubIdle = false; elf.CanMove = false; ShowPrompt(null);
                    ElfController.SetPointerLocked(false);
                    yield return ShopScreen(0);
                    ElfController.SetPointerLocked(true);
                    inHubIdle = true; TakeConfirm();
                }
                else if (e && atBell) break;
                yield return null;
            }
            inHubIdle = false;
            ShowPrompt(null); hintText.text = "";
            // Solo / hot-seat: the bell starts the night right away, after a 3 s countdown (no ready check).
            SetHub(HubState.Countdown); CountdownStarted?.Invoke(3f, false);
            Sfx.Play("sfx_jingle");
            for (int s = 3; s > 0; s--) { bannerText.text = $"Night {night} starts in <b>{s}</b>"; yield return new WaitForSeconds(1f); }
            bannerText.text = "";
        }

        // Finale: one ornament per star, kept between nights (Spec-Hub 6). Game art's tree listens to TreeOrnaments.
        void AddOrnaments(int stars)
        {
            if (stars <= 0) return;
            SaveGame.Current.treeOrnaments += stars; SaveGame.Save();
            TreeOrnaments?.Invoke(SaveGame.Current.treeOrnaments);
        }
    }
}
