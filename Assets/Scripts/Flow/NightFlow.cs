using System.Collections;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // Runs a night: title -> 5 rounds -> Golden Hat / Coal Elf -> title.
    // Each round Santa posts one toy. Every elf, in turn, builds it from parts on the bench, wraps it
    // in first person, and hands it in; then it is scored on the spot.
    // shortcut: hot-seat turns with one elf body and one mouse (split screen is cut).
    public partial class NightFlow : MonoBehaviour
    {
        [Header("Game")]
        [SerializeField] RoundManager rounds;
        [SerializeField] GiftJudge judge;
        [SerializeField] WrapStation wrapStation;         // flat sheet with flaps + tape roller
        [SerializeField] ElfController elf;
        [SerializeField] Camera overviewCamera;          // top-down rig for title, standings and finale
        [SerializeField] Transform elfSpawn;             // where the elf starts each turn (its forward = facing)
        [SerializeField] Transform toySpot;              // bench top, where the toy gets built
        [SerializeField] Transform partsRow;             // bench top, where loose parts are laid out (+X = along the row)
        [SerializeField] Wrappable[] toyPrefabs;         // round 1 is always [0]; 2-3 and 4-5 get shuffled
        [SerializeField] float toyScale = 0.5f;          // prefabs are diorama-sized; half size reads in first person
        [SerializeField] float revealSeconds = 3.5f;
        [SerializeField] float standingsSeconds = 3.5f;
        [SerializeField] float reach = 3f;               // how far the elf can grab a part

        [Header("HUD")]
        TMP_Text roundText;             // top-left
        TMP_Text timerText;             // top-right
        TMP_Text scoresText;            // bottom-left
        TMP_Text bannerText;            // centre: announcements
        TMP_Text scoreText;             // centre: Santa's number (ScorePop animates it)
        TMP_Text detailText;            // under the score: points breakdown and title
        TMP_Text hintText;              // bottom-centre: what to do now
        GameObject crosshairRing;       // UI_Crosshair/Ring: looking at something usable
        GameObject crosshairPrompt;     // UI_Crosshair/Prompt
        TMP_Text crosshairLabel;        // UI_Crosshair/Prompt/Label
        StarsView starsView;            // Game art's 0-3 star row on the finale
        [SerializeField] ViewModelTools tools;           // Game art's first-person hands / sprayer / tape

        [Header("Workshop")]
        [SerializeField] ConveyorBelt inBelt;            // brings the toy's parts to the bench (null = parts laid on the bench)
        [SerializeField] Transform partsDrop;            // where parts drop onto the incoming belt
        [SerializeField] ConveyorBelt outBelt;           // takes the finished gift away to Santa
        [SerializeField] EventDirector events;           // belt jams / pile-ups from round 2
        [SerializeField] bool finalRoundDouble = true;   // round 5 counts double
        TvScreen tv;                    // Game art's order TV: shows the wanted toy and the scores
        [SerializeField] PartCarrier carrier;            // carries a toy part in front of the elf
        [SerializeField] Material ghostMaterial;         // see-through toy that shows where the next part goes
        [SerializeField] int bagSlots = 5;
        [SerializeField] AwardCard awardCardPrefab;      // Game art's UI_AwardCard: end-of-night award cards
        InventoryStrip inventory;       // Game art's UI_Inventory: the toy's parts, lit when found
        QuotaBar quotaBar;              // Game art's UI_QuotaBar: team coins vs the night's quota
        [SerializeField] Sprite[] partIcons;             // T_Part_<ToyPrefab>_<PartName>
        GameObject titleMenu;           // Game art's UI_TitleMenu: logo, control icons, Solo / Host / Join
        GameObject shopUI;              // Game art's UI_Shop (inactive under the HUD)
        GameObject cancelledUI;         // Game art's UI_Cancelled
        [SerializeField] PauseMenu pausePrefab;          // UI_Pause (Particle & UI skins it)
        [SerializeField] SettingsScreen settingsPrefab;  // UI_Settings
        [SerializeField] GameObject partBeam;            // Game art's FX_PartBeam: a light column over each scattered part
        const float SnapRadius = 0.3f;

        [Header("Finale")]
        [SerializeField] ElfLook[] elfPrefabs;           // Elf_P1..P4
        [SerializeField] Transform podium;               // where the elves line up for the finale (faces the overview camera)
        [SerializeField] CinemachineTargetGroup overviewGroup; // the overview camera frames this group

        [Header("Online")]
        [SerializeField] OnlineLobby online;              // host / join by code; null = local only
        [SerializeField] float waitForOthersSeconds = 120f;

        static readonly string[] ElfNames = { "Gold Elf", "Red Elf", "Cream Elf", "Blue Elf" };

        bool Online => online && online.InSession;
        bool typingCode, busy;
        string code = "";
        readonly List<int> myRounds = new List<int>();

        int players = 1;
        int nightSeed;                                   // emergencies come from this, same on every device online
        bool confirmPressed;
        ToyAssembly currentToy;
        int lastScore;
        string scoreNotes = "";
        int[] roundScores = new int[0];
        int goldenHat = -1, coalElf = -1;
        readonly List<Wrappable> nightToys = new List<Wrappable>();
        readonly List<int[]> nightLog = new List<int[]>(); // this device's scores per round, per elf (coins come from these)
        int night = 1, quota;                              // quota in coins (Economy.cs); a cancelled Christmas replays the night
        readonly List<Transform> bag = new List<Transform>(); // scavenged parts, stowed (inactive) until placed
        bool scavenging;
        readonly List<Transform> stripParts = new List<Transform>(); // inventory strip slot order
        Sprite[] stripIcons;
        IWallet shop;                                      // Shop.cs: upgrades bought with coins over the quota (SaveGame)
        // Netcode swaps in its host-owned mirror for online nights (Net-Coop-M1 "Team wallet"); null = the local save.
        public IWallet Wallet { get => shop; set => shop = value ?? ShopState.Deserialize(SaveGame.Current.shop); }
        int hotGlueLeft;
        int turnRound;

        // Coins for one gift: toy value x score (the score already carries the final-round x2).
        int Coins(int round, int score) => Economy.CoinsForGift(Economy.ToyValue(nightToys[round % nightToys.Count].name), score);

        int TeamCoins()
        {
            int c = demoBonusCoins + teamworkCoins;
            if (Online) { foreach (var s in online.Standings) for (int r = 0; r < s.rounds.Length; r++) c += Coins(r, s.rounds[r]); }
            else for (int r = 0; r < nightLog.Count; r++) foreach (var v in nightLog[r]) c += Coins(r, v);
            return c;
        }

        // Actions any input source can call (keyboard/mouse today).
        public void Confirm() => confirmPressed = true;                // start / hand in the gift / play again
        public void SetPlayers(int count) => players = Mathf.Clamp(count, 1, 4);

        void Update()
        {
            SessionLog.Tick(); // playtest fps sample every ~5 s (dev builds only)
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || Controls.HandIn.WasPressedThisFrame()) Confirm();
            if (typingCode)
            {
                if (kb.backspaceKey.wasPressedThisFrame && code.Length > 0) code = code.Substring(0, code.Length - 1);
                if (kb.escapeKey.wasPressedThisFrame) { typingCode = false; code = ""; }
            }
            else if (!Online && !TypingInField())
            {
                if (kb.digit1Key.wasPressedThisFrame) SetPlayers(1);
                if (kb.digit2Key.wasPressedThisFrame) SetPlayers(2);
                if (kb.digit3Key.wasPressedThisFrame) SetPlayers(3);
                if (kb.digit4Key.wasPressedThisFrame) SetPlayers(4);
            }
            if (Online && online.Started && Time.frameCount % 30 == 0) ShowScores(); // live totals from every device, twice a second
            if (Controls.Pause.WasPressedThisFrame() && !typingCode && !DemoMenuOpen && Time.frameCount != DemoMenuClosedFrame) OnEscape();
        }

        static bool TypingInField()
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            var sel = es ? es.currentSelectedGameObject : null;
            return sel && sel.TryGetComponent<TMPro.TMP_InputField>(out var f) && f.isFocused;
        }

        void OnText(char c)
        {
            if (typingCode && char.IsLetterOrDigit(c) && code.Length < 8) code += char.ToUpperInvariant(c);
        }

        IEnumerator Await(System.Threading.Tasks.Task t)
        {
            busy = true;
            while (!t.IsCompleted) yield return null;
            busy = false;
        }

        AudioSource festiveMusic, emergencyMusic;
        static float MusicVolume => 0.35f * GameSettings.Current.music;

        // During an emergency the festive loop fades out and the emergency loop fades in (about half a second), then back.
        void LateUpdate()
        {
            if (guided && InRound && !Paused) TutTick(); // after the round coroutines wrote their hints
            if (!emergencyMusic || !festiveMusic) return;
            bool alarm = events && events.Blocking;
            float step = Time.unscaledDeltaTime * MusicVolume * 2f;
            emergencyMusic.volume = Mathf.MoveTowards(emergencyMusic.volume, alarm ? MusicVolume : 0f, step);
            festiveMusic.volume = Mathf.MoveTowards(festiveMusic.volume, alarm ? 0f : MusicVolume, step);
            if (alarm && !emergencyMusic.isPlaying) emergencyMusic.Play();
            if (!alarm && emergencyMusic.isPlaying && emergencyMusic.volume <= 0f) emergencyMusic.Stop();
        }

        // Load every clip, FX pool and FX texture up front and compile the loaded shaders, so nothing loads,
        // instantiates or compiles for the first time in the middle of a round.
        IEnumerator Prewarm()
        {
            yield return null; // let the title draw first
            foreach (var c in Resources.LoadAll<AudioClip>("")) if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            Resources.LoadAll<Texture2D>("FX");
            foreach (var fx in Resources.LoadAll<ParticleSystem>("FX")) FxPool.Stop(FxPool.Play(fx.name, new Vector3(0f, -100f, 0f)));
            yield return null;
            Shader.WarmupAllShaders();
        }

                // ---- judge demo menu hooks (DemoMenu.cs, F1) -----------------------------------------------------
        public bool DemoMenuOpen { get; set; }
        public Canvas HudCanvas => hintText.canvas;
        public TMP_FontAsset HudFont => hintText.font;
        bool demoFreeze, demoEnd, demoHandIn, demoJumpFinal, demoFinale;
        int demoBonusCoins;
        bool InRound => currentToy && !UsingOverview;
        bool UsingOverview => overviewCamera && overviewCamera.enabled;

        public void DemoBeltJam() { if (events && InRound) events.DemoTrigger(EventDirector.Kind.BeltJam); }
        public void DemoPileUp() { if (events && InRound) events.DemoTrigger(EventDirector.Kind.PileUp); }
        public void DemoFix() { if (events) events.ForceFix(); }
        public void DemoCoins() { shop.AddCoins(100); SaveShop(); DemoNote("+100 shop coins"); }
        public void DemoFillQuota() { demoBonusCoins += Mathf.Max(0, quota * 3 / 2 - TeamCoins()); UpdateQuotaBar(); }
        public void DemoFailQuota() { demoBonusCoins -= TeamCoins(); demoFinale = true; demoEnd = true; }
        public void DemoGiveParts()
        {
            if (!InRound) return;
            foreach (var t in new List<Transform>(currentToy.LooseParts))
                if (t && t.gameObject.activeInHierarchy && !bag.Contains(t)) { bag.Add(t); t.gameObject.SetActive(false); if (inventory) inventory.SetHave(stripParts.IndexOf(t), true); }
        }
        public void DemoBuild()
        {
            if (!InRound) return;
            foreach (var t in new List<Transform>(currentToy.LooseParts))
            {
                if (!t) continue;
                bag.Remove(t); var beam = t.Find("Beam"); if (beam) Destroy(beam.gameObject);
                t.gameObject.SetActive(true); currentToy.TryPlace(t);
            }
        }
        public void DemoWrap() { if (InRound) wrapStation.DemoWrapAll(); }
        public void DemoHandIn() { if (InRound) demoHandIn = true; }
        public void DemoSkipRound() { if (InRound) demoEnd = true; }
        public void DemoFinalRound() { if (InRound) { demoJumpFinal = true; demoEnd = true; } }
        public void DemoFinale() { demoFinale = true; demoEnd = true; }
        public void DemoShop() { if (!shopUI || shopUI.activeSelf) return; StartCoroutine(ShopScreen(0)); }
        public void DemoFreezeTimer() { demoFreeze = !demoFreeze; DemoNote(demoFreeze ? "Timer frozen" : "Timer running"); }
        public void DemoTimeUp() { if (InRound) demoEnd = true; }
        public void DemoTeleport(Vector3 at) { elf.Teleport(at, elf.transform.eulerAngles.y, 0f); }

        void DemoNote(string text) => StartCoroutine(Flash(text));

        // ---- pause + settings (UI.md screens 4 and 5) ----------------------------------------------------
        public static System.Action InviteFriends;      // Netcode sets this (Steam overlay invite); the button shows for the host
        public bool Paused { get; private set; }
        public int DemoMenuClosedFrame { get; set; } = -1;
        PauseMenu pause;
        SettingsScreen settings;

        void BuildMenus()
        {
            var canvas = hintText.canvas.transform;
            if (pausePrefab)
            {
                pause = Instantiate(pausePrefab, canvas); pause.gameObject.SetActive(false);
                pause.Resume += () => SetPaused(false);
                pause.OpenSettings += () => { pause.Hide(); OpenSettings(); };
                pause.Invite += () => InviteFriends?.Invoke();
                pause.Leave += LeaveNight;
                pause.Quit += Application.Quit;
                pause.SkipTutorial += SkipTutorial;
            }
            if (settingsPrefab)
            {
                settings = Instantiate(settingsPrefab, canvas); settings.gameObject.SetActive(false);
                settings.Closed += () => { if (Paused && pause) pause.Show(Online, CanInvite, guided && InRound); };
            }
        }

        bool CanInvite => Online && online.IsHost && InviteFriends != null;
        bool InRoundNow => currentToy && !(overviewCamera && overviewCamera.enabled);

        void OnEscape()
        {
            if (settings && settings.gameObject.activeSelf) { settings.Close(); return; }   // Esc = Back in menus
            if (Paused) { SetPaused(false); return; }
            if ((InRoundNow || inHubIdle) && !(events && events.PanelOpen) && !(shopUI && shopUI.activeSelf)) SetPaused(true);
        }

        void OpenSettings() { if (settings) settings.Show(); }

        public void SetPaused(bool on)
        {
            Paused = on;
            Time.timeScale = on && !Online ? 0f : 1f;   // solo stops time; online keeps going for the others
            elf.CanMove = !on;
            if (on) { ElfController.SetPointerLocked(false); if (pause) pause.Show(Online, CanInvite, guided && InRound); }
            else { if (pause) pause.Hide(); if (settings && settings.gameObject.activeSelf) settings.Close(); }
            SessionLog.Log(on ? "pause" : "resume", Online ? "online" : "solo");
        }

        // Back to the title without reloading the scene (a reload trips URP keyword-space errors in the Editor).
        void LeaveNight() => ReturnToTitle();

        // Back to the title in place (no scene reload: that trips URP keyword-space errors in the Editor).
        // Netcode's host-left path calls this with leaveSession = false (the session is already gone).
        public void ReturnToTitle(bool leaveSession = true)
        {
            SetPaused(false);
            StopAllCoroutines();                         // the night, the turn and any belt ride
            if (events) events.EndRound();
            UpdateEmergencyFx(); HidePartArrow();
            if (wrapStation) wrapStation.End();
            if (carrier) carrier.Drop();
            if (currentToy) { Destroy(currentToy.gameObject); currentToy = null; }
            carryingGift = giftRemote = remoteSend = false; bag.Clear();
            heldHandle = -1; IsBigOrder = false; if (elf) elf.SpeedScale = 1f; DropCart();
            guided = tutSkip = false; tutStep = -1; inHubIdle = false; if (hintText) hintText.transform.localScale = Vector3.one;
            if (shopUI) shopUI.SetActive(false);
            if (cancelledUI) cancelledUI.SetActive(false);
            if (Online && leaveSession) StartCoroutine(Await(online.Leave()));
            SessionLog.Log("leave_night", $"night {night}");
            StartCoroutine(Loop());                     // Title clears the HUD, podium and stars
        }

        // Only the local/host wallet is saved; an online client's mirror is the host's to keep.
        void SaveShop() { if (shop is ShopState) { SaveGame.Current.shop = shop.Serialize(); SaveGame.Save(); } }

        // Settings that live in this prefab: crosshair size, music level (the emergency crossfade reads MusicVolume).
        void OnSettingsChanged()
        {
            if (crosshairRing) crosshairRing.transform.parent.localScale = Vector3.one * GameSettings.Current.crosshairSize;
            if (festiveMusic && !(events && events.Blocking && emergencyMusic)) festiveMusic.volume = MusicVolume;
        }

        bool TakeConfirm() { bool c = confirmPressed; confirmPressed = false; return c; }
        static bool Clicked() => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        void Awake()
        {
            var h = FindAnyObjectByType<HudRefs>(FindObjectsInactive.Include);
            roundText = h.roundText; timerText = h.timerText; scoresText = h.scoresText; bannerText = h.bannerText;
            scoreText = h.scoreText; detailText = h.detailText; hintText = h.hintText; crosshairLabel = h.crosshairLabel;
            crosshairRing = h.crosshairRing; crosshairPrompt = h.crosshairPrompt; starsView = h.starsView;
            inventory = h.inventory; quotaBar = h.quotaBar; titleMenu = h.titleMenu; shopUI = h.shopUI; cancelledUI = h.cancelledUI;
            tv = FindAnyObjectByType<TvScreen>(FindObjectsInactive.Include); // the one TV lives in the Env map prefab
        }

        void OnEnable()
        {
            judge.Judged += OnJudged;
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnText;
        }

        void OnDisable()
        {
            GameSettings.Changed -= OnSettingsChanged;
            judge.Judged -= OnJudged;
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnText;
        }

        void OnJudged(GiftResult r, int score)
        {
            lastScore = score;
            statPieces[curPlayer] += r.pieceCount; statIntegrity[curPlayer] += r.integrity; statGifts[curPlayer]++;
            scoreText.text = score.ToString();
            detailText.text = $"<size=120%><b>{Title(r)}</b></size>\n{Breakdown(r)}{scoreNotes}";
        }

        void Start()
        {
            rounds.NightEnded += (best, worst) => { goldenHat = best; coalElf = worst; };
            shop = ShopState.Deserialize(SaveGame.Current.shop);
            GameSettings.ApplyAll();
            GameSettings.Changed += OnSettingsChanged; OnSettingsChanged();
            BuildMenus();
            var santa = GameObject.Find("Santa"); if (santa) santa.SetActive(false); // players never see Santa
            StartCoroutine(Prewarm()); // WebGL hitches are first-use costs: pay them on the title screen
            gameObject.AddComponent<DemoMenu>().Init(this, elf); // hidden judge-demo menu (F1)
            var music = Resources.Load<AudioClip>("music_festive"); // Game art's loop: quiet, all night long
            if (music)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.clip = music; src.loop = true; src.volume = MusicVolume; src.spatialBlend = 0f; src.playOnAwake = false;
                src.Play();
                festiveMusic = src;
            }
            var alarm = Resources.Load<AudioClip>("music_emergency"); // Sound Designer's emergency loop, if it shipped
            if (alarm)
            {
                emergencyMusic = gameObject.AddComponent<AudioSource>();
                emergencyMusic.clip = alarm; emergencyMusic.loop = true; emergencyMusic.volume = 0f; emergencyMusic.spatialBlend = 0f; emergencyMusic.playOnAwake = false;
            }
            StartCoroutine(Loop());
        }

        IEnumerator Loop()
        {
            while (true)
            {
                yield return Title();
                hubMode = !Online && HubLoaded; // Spec-Hub: the house between nights (online: the jam flow for now, see NightFlow.Hub.cs)
                if (!hubMode) { yield return Night(); yield return Finale(); continue; }
                while (true) { yield return HubIdle(); yield return Night(); yield return Finale(); }
            }
        }

        // ---- screens -------------------------------------------------------------------------

        IEnumerator Title()
        {
            UseOverview(true);
            SetHud("", "", "", "", "", "");
            if (starsView) starsView.Hide();
            ClearPodium();
            if (tv) tv.Clear();
            Sfx.Play("sfx_jingle");
            TakeConfirm();
            typingCode = false; code = "";
            bool soloClicked = false;
            UnityEngine.UI.Button skipBtn = null;
            TMPro.TMP_InputField codeField = null;
            var menuButtons = new List<UnityEngine.UI.Button>();
            if (titleMenu)
            {
                UnityEngine.UI.Button Btn(string n) { var t = titleMenu.transform.Find(n); return t ? t.GetComponent<UnityEngine.UI.Button>() : null; }
                var f = titleMenu.transform.Find("Input_Code"); if (f) codeField = f.GetComponent<TMPro.TMP_InputField>();
                foreach (var label in titleMenu.GetComponentsInChildren<TMP_Text>(true)) { if (label.text == "spray") label.text = "fold"; else if (label.text == "start") label.text = "jump"; } // left click folds, Space jumps
                var solo = Btn("Btn_Solo"); if (solo) { solo.onClick.AddListener(() => soloClicked = true); menuButtons.Add(solo); }
                var host = Btn("Btn_Host"); if (host) { host.onClick.AddListener(() => { if (!busy && online) StartCoroutine(Await(online.Host())); }); menuButtons.Add(host); }
                var cog = Btn("btn_settings"); if (cog) { cog.onClick.AddListener(OpenSettings); menuButtons.Add(cog); }
                skipBtn = Btn("btn_skip_tutorial");
                if (skipBtn) { skipBtn.gameObject.SetActive(!SaveGame.Current.tutorialDone); skipBtn.onClick.AddListener(() => { SkipTutorial(); skipBtn.gameObject.SetActive(false); }); menuButtons.Add(skipBtn); }
                var join = Btn("Btn_Join");
                if (join)
                {
                    join.onClick.AddListener(() =>
                    {
                        string c = codeField ? codeField.text.Trim().ToUpperInvariant() : "";
                        if (!busy && online && c.Length >= 4) StartCoroutine(Await(online.Join(c)));
                        else if (codeField) codeField.ActivateInputField();
                        else { typingCode = true; code = ""; }
                    });
                    menuButtons.Add(join);
                }
            }
            while (true)
            {
                var kb = Keyboard.current;
                bool menu = titleMenu && !Online && !typingCode;
                if (titleMenu) titleMenu.SetActive(menu);
                string error = online && online.Error.Length > 0 ? $"\n<size=70%>{online.Error}</size>" : "";
                if (Online)
                {
                    if (online.Started) break; // the host started the night: everyone goes
                    bannerText.text = $"<size=140%><b>ELF WORKSHOP</b></size>\nJoin code: <b>{online.Code}</b>\n"
                                    + $"Elves here: <b>{online.PlayerCount}</b> / 4\n\n"
                                    + (online.IsHost ? "<b>Click</b> to start when everyone's in" : "Waiting for the host to start...") + error;
                    if (online.IsHost && !busy && (TakeConfirm() || Clicked())) StartCoroutine(Await(online.StartNight()));
                }
                else if (typingCode)
                {
                    bannerText.text = $"<size=140%><b>ELF WORKSHOP</b></size>\nType the join code:\n<size=150%><b>{code}_</b></size>\n\n"
                                    + "<b>Enter</b> join   ·   <b>Esc</b> cancel" + (busy ? "\nJoining..." : "") + error;
                    if (!busy && TakeConfirm() && code.Length >= 4) StartCoroutine(Await(online.Join(code)));
                }
                else if (menu)
                {
                    // Game art's menu does the talking; just the elf count and any status underneath.
                    bannerText.text = "";
                    var elfCount = titleMenu.transform.Find("ElfCount");
                    if (elfCount) elfCount.GetComponent<TMP_Text>().text = (players == 1 ? "1 elf" : $"{players} elves") + "  <size=70%>(keys 1-4)</size>";
                    hintText.text = (elfCount ? "" : $"Elves on this computer: <b>{players}</b> (keys 1-4)") + (busy ? "Connecting..." : "") + error
                                  + (!skipBtn && !SaveGame.Current.tutorialDone ? "\n<size=80%><b>K</b>: skip the tutorial</size>" : "");
                    if (!skipBtn && !SaveGame.Current.tutorialDone && kb != null && kb.kKey.wasPressedThisFrame) SkipTutorial();
                    bool typing = codeField && (codeField.isFocused || codeField.text.Trim().Length >= 4); // TMP drops focus on Enter before we look
                    if (typing && TakeConfirm() && !busy && online && codeField.text.Trim().Length >= 4) StartCoroutine(Await(online.Join(codeField.text.Trim().ToUpperInvariant())));
                    else if (!typing && !busy && online && kb != null && kb.hKey.wasPressedThisFrame) StartCoroutine(Await(online.Host()));
                    else if (!typing && !busy && online && kb != null && kb.jKey.wasPressedThisFrame && codeField) codeField.ActivateInputField();
                    else if (!busy && (soloClicked || (!typing && TakeConfirm()))) break;
                }
                else
                {
                    bannerText.text = "<size=160%><b>ELF WORKSHOP</b></size>\nFind the parts, build the toy, wrap it, send it to Santa!\n\n"
                                    + $"<size=80%><b>WASD</b> move  <b>{Controls.Key(Controls.Sprint)}</b> run  <b>Mouse</b> look  <b>{Controls.Key(Controls.Interact)}</b> pick up / place\n"
                                    + $"<b>{Controls.Key(Controls.Fold)}</b> fold paper  <b>{Controls.Key(Controls.Tape)}</b> tape  <b>Esc</b> free the mouse</size>\n\n"
                                    + $"Elves here: <b>{players}</b> (keys 1-4, take turns)   <b>Click</b> to start\n"
                                    + (online ? "Online: <b>H</b> host a game   ·   <b>J</b> join with a code" : "") + (busy ? "\nConnecting..." : "") + error;
                    if (!busy && online && kb != null && kb.hKey.wasPressedThisFrame) StartCoroutine(Await(online.Host()));
                    else if (!busy && online && kb != null && kb.jKey.wasPressedThisFrame) { typingCode = true; code = ""; }
                    else if (!busy && (TakeConfirm() || Clicked())) break;
                }
                yield return null;
            }
            typingCode = false;
            foreach (var b in menuButtons) b.onClick.RemoveAllListeners();
            if (titleMenu) titleMenu.SetActive(false);
            hintText.text = "";
            yield return null;
        }

        IEnumerator Night()
        {
            goldenHat = coalElf = -1;
            myRounds.Clear();
            nightSeed = Online ? online.Seed : Random.Range(1, int.MaxValue);
            SetHub(HubState.Night); NightStarted?.Invoke(nightSeed, night);
            if (Online) { players = 1; Random.InitState(online.Seed); } // same toy order on every device
            PickNightToys();
            nightLog.Clear();
            demoBonusCoins = 0; demoEnd = demoHandIn = demoJumpFinal = demoFinale = false; // demo menu never leaks into a new night
            ResetStats();
            bellRang = quotaMet = false;
            teamworkCoins = 0;
            hotGlueLeft = shop.HotGlueFixesPerNight();
            quota = Economy.Quota(Online ? Mathf.Max(1, online.PlayerCount) : players, night);
            SessionLog.Log("night_start", $"night {night} players {(Online ? online.PlayerCount : players)} online {Online}", quota);
            rounds.StartNight(players);
            bool nightOver = false;
            void EndFlag(int a, int b) => nightOver = true;
            rounds.NightEnded += EndFlag;

            while (!nightOver)
            {
                int round = rounds.CurrentRound;
                var prefab = nightToys[(round - 1) % nightToys.Count];
                roundScores = new int[players];
                for (int p = 0; p < players; p++)
                {
                    yield return Turn(round, p, prefab);
                    rounds.SubmitScore(p, lastScore);
                    roundScores[p] = lastScore;
                }
                nightLog.Add(roundScores);
                rounds.EndRound(); // adds to totals; starts the next round or ends the night
                while (!nightOver && (demoFinale || BellOut || (demoJumpFinal && rounds.CurrentRound < rounds.RoundsPerNight)))
                { var zero = new int[players]; for (int p = 0; p < players; p++) rounds.SubmitScore(p, 0); nightLog.Add(zero); rounds.EndRound(); }
                demoJumpFinal = demoFinale = false;
                if (Online) { myRounds.Add(roundScores[0]); StartCoroutine(Await(online.PostScores(myRounds, nightOver))); }
                ShowScores();
                if (players > 1 && !nightOver)
                {
                    UseOverview(true);
                    bannerText.text = Standings(round);
                    yield return new WaitForSeconds(standingsSeconds);
                    bannerText.text = "";
                }
            }
            rounds.NightEnded -= EndFlag;
        }

        IEnumerator Turn(int round, int player, Wrappable prefab)
        {
            UseOverview(false);
            UseStation(Online ? Mathf.Max(0, online.LocalIndex) : 0); // big map: your own bench, belts and panel
            turnRound = round;
            demoEnd = demoHandIn = false;
            unfixedEmergency = false;
            guided = GuidedRound(round); tutSkip = false; stageOverPar = false;
            clocks = !guided; // the guided first round has no clocks (Spec-Onboarding)
            curPlayer = Mathf.Clamp(player, 0, 3);
            wrapStation.SheetScale = shop.SheetScale(); wrapStation.MaxTape = shop.MaxTapeLength();
            wrapStation.MaxStrips = shop.TapeStripCap(); wrapStation.ShowWeakSpots = shop.ShowWeakSpots();
            wrapStation.ClampsLeft = shop.ClampsPerRound();
            IsBigOrder = BigOrderToday(round);
            if (round == 1 && player == 0) elf.Teleport(elfSpawn.position, elfSpawn.eulerAngles.y); // only at night start: stay where you were between rounds
            SpawnToy(prefab);
            UpdateQuotaBar();
            roundText.text = $"Night {night}   ·   Round {round} / {rounds.RoundsPerNight}" + (players > 1 ? $"   ·   {Elf(player)}'s turn" : "")
                           + (quotaBar ? "" : $"\n<size=80%>Team coins <b>{TeamCoins()}</b> / {quota}</size>");
            Sfx.Play("sfx_jingle");
            if (tv)
            {
                tv.ShowOrder(prefab.name, -1, round, rounds.RoundsPerNight);
                if (finalRoundDouble && round == rounds.RoundsPerNight) tv.Flash("FINAL ROUND: double points!");
            }
            bannerText.text = scavenging ? "<b>Find the parts!</b>" : $"New order: <b>{Nice(prefab.name)}</b>!"; // the TV shows the wanted toy
            if ((round == 3 || round == 5) && ProjectedCoins(0, DoneRounds) < quota * 0.9f) // Spec-Rounds-M1 6
            { bannerText.text += "\n<color=#F5A623><b>Quota in danger!</b></color>"; if (tv) tv.Flash("Quota in danger!"); SessionLog.Log("quota_danger", $"round {round}", TeamCoins()); }
            if (clocks && Once(PromptClocks))
                bannerText.text += (night == 1 && round == 2 ? "\n<size=70%>Now it gets real. Round 2 of 5.</size>" : "") + "\n<size=60%>These are your stage clocks. Par is the target time.</size>";
            if (IsBigOrder)
            {
                bannerText.text = $"<color=#F5C542><b>BIG ORDER!</b></color> A giant <b>{Nice(prefab.name)}</b>, worth ×{BigPay}\n<size=70%>"
                    + (UseHandcart ? "Too heavy to lift: put it on your <b>Handcart</b> (E)" : "Too heavy for one elf: grab a handle each and carry it together") + "</size>";
                if (tv) tv.Flash($"BIG ORDER: ×{BigPay} coins!");
                SessionLog.Log("big_order", $"round {round} {prefab.name}", UseHandcart ? 1 : 2);
                BigOrderAnnounced?.Invoke(round);
            }
            yield return new WaitForSeconds(1.5f);
            bannerText.text = "";

            if (tools) tools.Show(ViewModelTools.Tool.Hands);
            // Build: look at a part on the bench, E / right-click to attach it. Bottom part first.
            // Build (vault/Design/Building.md): grab the next part off the belt (E), carry it on a spring,
            // and bring it to the one glowing ghost slot on the bench; it snaps in by itself.
            // Stage clocks (Spec-Rounds-M1): hunt, build, wrap, send each have a par; only the round total sets the payout.
            SessionLog.Log("round_start", $"round {round} elf {player} {prefab.name}", clocks ? Tuning.Cap(currentToy.Required) : 0f);
            float buildStart = Time.time;
            elapsed = 0f;
            bool autoSent = false;                    // the cap, the closing bell or "time's up": the gift goes as it is
            if (events) events.BeginRound(round, nightSeed);
            SetStage(scavenging ? Stage.Hunt : Stage.Build);
            stageOverPar = false;
            if (guided) TutBegin();
            while (!currentToy.Complete)
            {
                if (Paused) { yield return null; continue; }
                if (ClockTick() || demoEnd || tutSkip) { autoSent = true; break; }
                if (scavenging)
                {
                    bool was = events && events.Blocking;
                    if (events) events.Tick(elf.AimRay);
                    CountFix(was);
                    elf.CanMove = !(events && events.PanelOpen) && !DemoMenuOpen;
                    ScavengeTick();
                    if (CurrentStage == Stage.Hunt && currentToy.Placed + bag.Count >= currentToy.Required) SetStage(Stage.Build);
                    UpdateEmergencyFx();
                    string glue = HotGlue(); // reads the G key: always runs, whatever the hint shows
                    if (events && events.Blocking) hintText.text = CaptureHint + $"<color=#{PropsHex}><b>{events.Prompt}</b></color>" + glue;
                    yield return null; continue;
                }
                var held = carrier && carrier.Held ? carrier.Held.transform : null;
                hintText.text = CaptureHint + (held
                    ? $"BUILD   ·   bring the <b>{held.name}</b> to the glowing spot on the bench"
                    : $"BUILD   ·   next: <b>{currentToy.NextPartName}</b>   ·   grab it off the belt with <b>{Controls.Key(Controls.Interact)}</b>");
                if (held)
                {
                    ShowPrompt(null);
                    if (currentToy.IsNext(held) && NearSlot(held))
                    {
                        carrier.Release();
                        currentToy.TryPlace(held);
                        Sfx.Play("sfx_pop", held.position, 1f, 0f);
                        if (tv) tv.Flash($"{currentToy.Placed} of {currentToy.Required}");
                    }
                    else if (InteractPressed() || Clicked()) { carrier.Drop(); Sfx.Play("sfx_bonk", held.position, 0.6f); }
                }
                else
                {
                    var part = LookedAtPart();
                    bool next = part && currentToy.IsNext(part);
                    ShowPrompt(part ? (next ? $"<b>[{Controls.Key(Controls.Interact)}]</b> pick up {part.name}" : $"{part.name}: not yet") : null);
                    if (next && InteractPressed() && part.TryGetComponent<Rigidbody>(out var rb)) carrier.Grab(rb);
                }
                yield return null;
            }
            if (carrier) carrier.Drop();
            statBuild[curPlayer] += Time.time - buildStart;
            SessionLog.Log("build_end", $"round {turnRound} parts {currentToy.Placed}/{currentToy.Required}", Time.time - buildStart);
            if (currentToy.Complete) yield return new WaitForSeconds(0.45f); // let the last part glide in: the sheet is sized from the toy
            Physics.SyncTransforms();
            bag.Clear();
            if (inventory) inventory.gameObject.SetActive(false);
            HidePartArrow(); // stowed leftovers are the toy's (or decoys); the toy cleans them up
            ShowPrompt(null);

            // Wrap (vault/Design/Wrapping.md): fold the four flaps of the sheet over the toy, tape them down.
            // Look at the gift + E (or Enter) hands it in.
            if (!autoSent) { wrapStation.Begin(currentToy.transform); wrapStation.MakeSpringy(SpringyMask(round)); SetStage(Stage.Wrap); }
            TakeConfirm();
            while (!autoSent)
            {
                if (Paused) { yield return null; continue; }
                if (ClockTick() || demoEnd || tutSkip) { autoSent = true; break; }
                bool was = events && events.Blocking;
                if (events) events.Tick(elf.AimRay);
                string glue = HotGlue();
                CountFix(was);
                UpdatePartArrow();
                UpdateEmergencyFx();
                if (demoHandIn && !(events && events.Blocking)) { demoHandIn = false; break; }
                bool panel = events && events.PanelOpen;   // a mini-game has the mouse: freeze the elf and the tools
                elf.CanMove = !panel && !DemoMenuOpen;
                string prompt = panel || carryingGift || heldHandle >= 0 || giftRemote ? null : wrapStation.Tick(elf.AimRay);
                elf.NoSprint = wrapStation.PullingTape || (carryingGift && IsBigOrder);
                ShowPrompt(prompt);
                bool blocked = events && events.Blocking;
                hintText.text = CaptureHint + (blocked
                    ? $"<color=#{PropsHex}><b>{events.Prompt}</b></color>" + (events.FixProgress > 0f ? $"   {Mathf.RoundToInt(events.FixProgress * 100)}%" : "") + glue
                    : (wrapStation.TapeEquipped
                        ? $"TAPE   ·   hold <b>{Controls.Key(Controls.Fold)}</b> and drag across the gift   ·   <b>{Controls.Key(Controls.Tape)}</b> / right click: back to folding   ·   tape left: {wrapStation.TapeLeft}"
                        : $"WRAP   ·   <b>{Controls.Key(Controls.Fold)}</b> flaps ({wrapStation.FlapsFolded}/{wrapStation.FlapCount})   ·   <b>{Controls.Key(Controls.Tape)}</b> tape   ·   <b>{Controls.Key(Controls.Interact)}</b> carry to belt   ·   <b>{Controls.Key(Controls.HandIn)}</b> quick send"));
                // Hand-in: pick the gift up (E), carry it to your outgoing belt, drop it on (E). Enter = quick hand-in.
                bool e = Controls.Interact.WasPressedThisFrame();
                if (remoteSend) { remoteSend = false; break; }
                if (IsBigOrder && !UseHandcart) BigOrderHandles(e, panel); // two carriers: Netcode lifts and moves it
                else if (carryingGift)
                {
                    CarryGift();
                    ShowPrompt(OverOutBelt() ? $"<b>[{Controls.Key(Controls.Interact)}]</b> put it on the belt" : $"<b>[{Controls.Key(Controls.Interact)}]</b> put it down");
                    hintText.text = CaptureHint + (blocked
                        ? $"<color=#{PropsHex}><b>{events.Prompt}</b></color>"
                        : $"Carry the gift to <b>your outgoing belt</b> (belt room) and press <b>{Controls.Key(Controls.Interact)}</b> on it");
                    if (e && OverOutBelt() && blocked) StartCoroutine(Flash("Fix the emergency first!"));
                    else if (e && OverOutBelt()) break;
                    else if (e) PutGiftDown();
                }
                else if (e && !wrapStation.UsedInteract && LookingAtGift() && !wrapStation.TapeEquipped) PickUpGift();
                if (TakeConfirm()) { if (blocked) StartCoroutine(Flash("Fix the emergency first!")); else if (IsBigOrder) StartCoroutine(Flash("Big Order: carry it to the belt!")); else break; }
                yield return null;
            }
            carryingGift = giftRemote = remoteSend = false;
            if (heldHandle >= 0) { HandleHeld?.Invoke(heldHandle, false); heldHandle = -1; } // round over: let go (no stage change)
            DropCart();
            elf.SpeedScale = 1f;
            elf.NoSprint = false;
            wrapStation.ReleaseSpringy(); // unpinned springy flaps don't hold (before the judge looks)
            wrapStation.End();
            ShowPrompt(null);
            bool unfixed = unfixedEmergency || (events && events.Blocking); // sent mid-emergency (cap / bell) counts too
            if (events) events.EndRound();
            UpdateEmergencyFx(); HidePartArrow();
            timerText.text = hintText.text = ""; shownSecond = -1;
            timerText.transform.localScale = Vector3.one; if (timerColor != Color.clear) timerText.color = timerColor;
            // Off it goes on the outgoing belt, then Santa's test.
            // Scored the moment it's handed in (no shake, no wait); it rides off through the hatch while the score shows.
            // Soft fails (Spec-Rounds-M1 5): the payout multiplier rides on the score, so coins scale the same way.
            bool doubled = finalRoundDouble && round == rounds.RoundsPerNight;
            int springy = Mathf.Min(3, wrapStation.PinnedSpringy);
            float bonus = (IsBigOrder ? BigPay : 1f) * (1f + 0.1f * springy) * (tutSkip ? 0f : 1f); // a skipped guided round pays 0 // Spec-Coop-M1: Big Order x2.5, +10% per pinned springy flap
            int parts = currentToy.Required;
            bool late = clocks && elapsed > Tuning.RoundPar(parts) + Tuning.RoundGrace;
            float pay = Tuning.Payout(clocks ? elapsed : 0f, parts, autoSent, unfixed);
            string why = autoSent ? (tutSkip ? "Tutorial skipped" : BellOut ? "Closing bell" : "Out of time: sent as it was") : late ? "Late" : "";
            if (unfixed) why += (why.Length > 0 ? " + " : "") + "Emergency not fixed";
            scoreNotes = (pay < 1f ? $"   ·   {why} ×{pay:0.00}" : "") + (IsBigOrder ? $"   ·   BIG ORDER ×{BigPay}" : "")
                       + (springy > 0 ? $"   ·   Springy flaps pinned +{springy * 10}%" : "") + (doubled ? "   ·   FINAL ROUND ×2" : "");
            if (autoSent) Sfx.Play("sfx_bonk");
            lastScore = 0;
            judge.Judge(currentToy.Shortfall, pay * bonus * (doubled ? 2f : 1f));
            var ride = StartCoroutine(RideOutBelt());
            int earned = Coins(turnRound - 1, lastScore);
            SessionLog.Log("payout", $"round {turnRound} score {lastScore} x{pay:0.00} {why}", earned);
            GiftSent?.Invoke(curPlayer, turnRound, pay > 0f ? Mathf.RoundToInt(earned / pay) : earned, pay, earned);
            RoundFinished?.Invoke(curPlayer, turnRound);
            detailText.text += $"\n<size=170%><color=#F5C542><b>+{earned} coins</b></color></size>"; // what you just earned
            if (tv) tv.Flash($"Santa says: {lastScore}!");
            if (!Online) UpdateQuotaBar(earned, 1);
            CountCleanGift(autoSent);
            StartCoroutine(TutFinish(earned));
            if (!Online) Juice.CoinsEarned(Coins(turnRound - 1, lastScore), judge.Toy ? judge.Toy.transform.position : judge.transform.position); // VFX: "+N" flies into the coin bar
            yield return new WaitForSeconds(revealSeconds);
            scoreText.text = detailText.text = "";

            StopCoroutine(ride); // it may still be riding; it goes with the toy
            Destroy(currentToy.gameObject); // flaps and tape are children of the toy
        }

        IEnumerator Finale()
        {
            UseOverview(true);
            roundText.text = timerText.text = hintText.text = "";
            var totals = rounds.Totals;
            int elves = players;

            if (Online)
            {
                // Everyone plays at their own pace; wait (capped) until every device has posted its last round.
                for (float waited = 0f; waited < waitForOthersSeconds && !AllOnlineDone(); waited += Time.deltaTime)
                {
                    int done = 0; foreach (var s in online.Standings) if (s.done) done++;
                    bannerText.text = $"Done! Waiting for the other elves...\n<size=70%>{done} / {online.Standings.Count} finished</size>";
                    yield return null;
                }
                elves = online.Standings.Count;
                totals = new int[elves];
                for (int i = 0; i < elves; i++) totals[i] = OnlineLobby.Total(online.Standings[i]);
                goldenHat = coalElf = 0; // same rule as RoundManager: ties go to the lowest index
                for (int i = 1; i < elves; i++) { if (totals[i] > totals[goldenHat]) goldenHat = i; if (totals[i] < totals[coalElf]) coalElf = i; }
            }

            int mine = Online ? totals[Mathf.Max(0, online.LocalIndex)] : Max(totals);
            int oldBest = SaveGame.Current.bestNight;
            bool newBest = mine > oldBest;
            if (newBest) SaveGame.Current.bestNight = mine;
            string bestLine = newBest ? $"Best night: {mine}   ·   <color=#{Hex(Palette.Accent)}>NEW BEST!</color>" : $"Best night: {oldBest}";

            // Team coins against the night's quota (vault/Design/Economy.md). Missing it cancels Christmas: replay the night.
            int team = TeamCoins();
            if (Online) quota = Economy.Quota(elves, night);
            int stars = Economy.Stars(team, quota);
            SetHub(HubState.Results); AddOrnaments(stars);
            SessionLog.Log("night_end", $"night {night} team {team} quota {quota}", stars);
            int bestStars = Progression.BestStars(SaveGame.Current.bestStars, stars);
            SaveGame.Current.bestStars = bestStars; SaveGame.Save();
            int toNext = Economy.ToNextStar(team, quota);
            string coinLine = $"\n<size=70%>Team coins <b>{team}</b> / {quota}" + (toNext > 0 && stars > 0 ? $"   ·   {toNext} coins from the next star!" : "") + "</size>";
            if (starsView) starsView.Show(stars, bestStars);
            FillPodium(elves, elves > 1 ? goldenHat : (stars >= 3 ? 0 : -1), elves > 1 ? coalElf : -1);
            bannerText.text = "";
            yield return Awards(Online ? 1 : elves);
            string starLine = coinLine;
            if (stars == 0) starLine = $"\n\n<size=130%><color=#{Hex(Palette.Accent)}><b>Christmas is cancelled!</b></color></size>"
                                     + $"\n<size=70%>{toNext} coins short of the quota. Try night {night} again!</size>" + coinLine;
            else
            {
                night++;
                shop.AddCoins(Economy.Overflow(team, quota));
                SaveShop();
            }

            bannerText.text = (elves == 1
                ? $"Night over: <b>{mine}</b> points\n<size=70%>{bestLine}</size>"
                : $"{Elf(goldenHat)} wins the <color=#{Hex(Palette.Accent)}>Golden Hat</color>!\n"
                + $"{Elf(coalElf)} gets a lump of <b>coal</b>.\n<size=70%>{bestLine}</size>")
                + starLine + "\n\n<size=70%>Click to play again</size>";
            yield return new WaitForSeconds(0.5f);
            TakeConfirm();
            if (stars == 0 && cancelledUI)
            {
                bannerText.text = "";
                var line = cancelledUI.transform.Find("Line"); if (line) line.GetComponent<TMP_Text>().text = $"The team fell {toNext} coins short.";
                var retry = cancelledUI.transform.Find("Btn_Retry")?.GetComponent<UnityEngine.UI.Button>();
                bool again = false;
                if (retry) retry.onClick.AddListener(() => again = true);
                cancelledUI.SetActive(true);
                while (!again && !TakeConfirm()) yield return null;
                if (retry) retry.onClick.RemoveAllListeners();
                cancelledUI.SetActive(false);
            }
            else while (!(TakeConfirm() || Clicked())) yield return null;
            if (shop.Coins > 0 && !hubMode) { yield return null; yield return shopUI ? ShopScreen(stars > 0 ? Economy.Overflow(team, quota) : 0) : Shop(); }
            if (Online) StartCoroutine(Await(online.Leave()));
            yield return null;
        }

        // ---- helpers ---------------------------------------------------------------------------

        void PickNightToys()
        {
            // Round 1 stays the easy toy; rounds 2-3 and 4-5 swap at random so nights differ.
            nightToys.Clear();
            nightToys.AddRange(toyPrefabs);
            int easy = nightToys.FindIndex(t => t && t.name == "Toy_BlockTower"); // round 1 = the guided round's toy (Spec-Onboarding), same for everyone
            if (easy > 0) (nightToys[0], nightToys[easy]) = (nightToys[easy], nightToys[0]);
            for (int i = 1; i + 1 < nightToys.Count; i += 2)
                if (Random.value < 0.5f) (nightToys[i], nightToys[i + 1]) = (nightToys[i + 1], nightToys[i]);
        }

        void SpawnToy(Wrappable prefab)
        {
            var toy = Instantiate(prefab, toySpot.position, toySpot.rotation);
            toy.transform.localScale = Vector3.one * toyScale * (IsBigOrder ? BigScale : 1f);
            Physics.SyncTransforms();
            float bottom = float.MaxValue; // sit the finished toy on the bench by its lowest part
            foreach (var c in toy.GetComponentsInChildren<Collider>()) bottom = Mathf.Min(bottom, c.bounds.min.y);
            if (bottom < float.MaxValue) toy.transform.position += Vector3.up * (toySpot.position.y - bottom);
            var body = toy.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate; // the shaken toy was the main jitter source
            currentToy =toy.gameObject.AddComponent<ToyAssembly>();
            if (ghostMaterial) currentToy.MakeGhost(prefab.gameObject, ghostMaterial);
            scavenging = ScatterParts(prefab); // big map: parts hidden round the workshop; else the old belt / bench
            if (scavenging) { }
            else if (inBelt && partsDrop) StartCoroutine(currentToy.DeliverOnBelt(partsDrop.position, 1.5f, () => inBelt.Running));
            else currentToy.Disassemble(partsRow.position, partsRow.right * 0.4f, partsRow.position.y);
            judge.SetToy(toy);
        }

        // A carried part snaps in when it reaches its slot, or when the crosshair points at the glowing slot.
        bool NearSlot(Transform part)
        {
            var slot = currentToy.SlotPosition(part);
            if ((part.position - slot).sqrMagnitude < SnapRadius * SnapRadius) return true;
            var aim = elf.AimRay;
            var toSlot = slot - aim.origin;
            return toSlot.magnitude < reach && Vector3.Dot(toSlot, aim.direction) > 0f
                && Vector3.Cross(aim.direction, toSlot).magnitude < SnapRadius * 0.8f;
        }

        bool LookingAtGift() =>
            Physics.Raycast(elf.AimRay, out var hit, reach) && hit.collider.transform.IsChildOf(currentToy.transform);

        bool carryingGift;
        bool hubMode;                                    // solo / hot-seat with Env_Hub loaded: nights start from the hub's bell

        // Co-op hand-off hooks (vault/Tech/Net-Coop-M1.md, Job 1 Big Order): GiftReady fires when the elf lifts the
        // wrapped gift; Netcode may then freeze the local copy and drive it with the host's pose until it's sent.
        public event System.Action<Transform> GiftReady;
        public bool IsBigOrder { get; private set; }

        // ---- Co-op jobs (vault/Design/Spec-Coop-M1.md): gameplay + events here, networking in Netcode ----------
        public event System.Action<int> BigOrderAnnounced;          // (round)
        public event System.Action<int, bool> HandleHeld;           // (handle 0 = left / 1 = right, held) by this elf
        public event System.Action SendPressed;                     // E over the belt while the network carries it
        public event System.Action<int, int> TeamworkBonus;         // (elf, coins)
        const float BigScale = 1.6f, BigPay = 2.5f, HandcartSpeed = 0.6f;
        int heldHandle = -1, teamworkCoins;
        bool UseHandcart => shop.HasHandcart() && !(Online && online.PlayerCount >= 2); // a team carries; solo pushes the cart

        // Once a night from night 2, round 3: needs a second elf online, or the Handcart.
        bool BigOrderToday(int round) => night >= 2 && round == 3 && ((Online && online.PlayerCount >= 2) || shop.HasHandcart());

        // Teamwork bonuses (helper, carrier, fixer) go into the team's night coins, so they count toward the quota.
        public void AddTeamworkBonus(int elf, int coins)
        {
            if (coins <= 0) return;
            teamworkCoins += coins;
            SessionLog.Log("teamwork_bonus", $"elf {elf}", coins);
            TeamworkBonus?.Invoke(elf, coins);
            UpdateQuotaBar();
        }

        // Netcode set the carried Big Order down: it's a local gift again (still in the Send stage).
        public void UnfreezeGift() => giftRemote = false;

        // From round 3, 1-2 seeded springy flaps (same on every device).
        int SpringyMask(int round)
        {
            if (round < 3) return 0;
            var rng = new System.Random(nightSeed * 13 + round * 7);
            int mask = 1 << rng.Next(4);
            if (rng.Next(2) == 1) mask |= 1 << rng.Next(4);
            return mask;
        }

        // Big Order without a Handcart: E grabs the handle on your side (E again lets go, so does walking off).
        // Once Netcode lifts it (FreezeGiftForNetwork), E over the belt is the one send press.
        void BigOrderHandles(bool e, bool panel)
        {
            if (heldHandle >= 0 && !giftRemote && Vector3.Distance(elf.transform.position, currentToy.transform.position) > 2.5f) SetHandle(-1);
            bool looking = !panel && LookingAtGift() && !wrapStation.TapeEquipped && !wrapStation.UsedInteract;
            if (giftRemote) ShowPrompt(OverOutBelt() ? $"<b>[{Controls.Key(Controls.Interact)}]</b> send it" : heldHandle >= 0 ? $"carrying together   ·   <b>[{Controls.Key(Controls.Interact)}]</b> let go" : null);
            else if (heldHandle >= 0) ShowPrompt($"holding a handle: wait for a teammate   ·   <b>[{Controls.Key(Controls.Interact)}]</b> let go");
            else if (looking) ShowPrompt($"<b>[{Controls.Key(Controls.Interact)}]</b> grab a handle   ·   needs two elves");
            if (!e) return;
            if (giftRemote && OverOutBelt()) { SendPressed?.Invoke(); return; }
            if (heldHandle >= 0) { SetHandle(-1); return; }
            if (!looking) return;
            SetHandle(currentToy.transform.InverseTransformPoint(elf.transform.position).x < 0f ? 0 : 1);
        }

        void SetHandle(int h)
        {
            if (heldHandle == h) return;
            if (heldHandle >= 0) HandleHeld?.Invoke(heldHandle, false);
            heldHandle = h;
            if (h < 0) { if (!giftRemote && currentToy && CurrentStage == Stage.Send) SetStage(Stage.Wrap); return; }
            HandleHeld?.Invoke(h, true);
            if (CurrentStage != Stage.Send) { SetStage(Stage.Send); wrapStation.End(); GiftReady?.Invoke(currentToy.transform); }
        }   // the current gift is a two-carrier Big Order (set by the Big Order round; none yet)
        bool giftRemote, remoteSend;

        // ---- Stage clocks, soft fails, closing bell (vault/Design/Spec-Rounds-M1.md) ----------------------------
        public enum Stage { Hunt, Build, Wrap, Send }
        public event System.Action<int, Stage> StageChanged;                       // (elf, stage)
        public event System.Action<int, Stage, float, float, float> StageClock;    // (elf, stage, seconds in stage, par, grace), once a second
        public event System.Action<int, int, int, float, int> GiftSent;            // (elf, round, raw coins, multiplier, coins)
        public event System.Action<int, int, int> QuotaChanged;                    // (team coins, quota, projected stars or -1 before round 3)
        public event System.Action<float> ClosingBellStarted;                      // seconds left
        public event System.Action<int, int> RoundFinished;                        // (elf, round)
        [SerializeField] RoundTuning tuning;
        RoundTuning Tuning => tuning ? tuning : (tuning = ScriptableObject.CreateInstance<RoundTuning>());
        public Stage CurrentStage { get; private set; }
        public bool StageClocksOn => clocks;               // false in the guided round: the strip shows no par/over-par
        float elapsed, stageStart, bellEnd;
        bool clocks, unfixedEmergency, bellRang;
        int clockSecond = -1;
        static readonly Color Amber = new Color(0.96f, 0.65f, 0.14f), Red = new Color(0.88f, 0.21f, 0.17f);

        void SetStage(Stage st)
        {
            if (currentToy && elapsed - stageStart > Tuning.Par(CurrentStage, currentToy.Required)) stageOverPar = true; // for the arrow fade
            CurrentStage = st; stageStart = elapsed; clockSecond = shownSecond = -1;
            SessionLog.Log("stage", $"round {turnRound} {st}", elapsed);
            StageChanged?.Invoke(curPlayer, st);
            if (st == Stage.Wrap && events) events.Arm(Mathf.Lerp(Tuning.EmergencyWrapMin, Tuning.EmergencyWrapMax, events.WrapDelay));
        }

        // Every frame of a round. True = stop now and send the gift as it is (the cap or the closing bell).
        bool ClockTick()
        {
            if (!demoFreeze) elapsed += Time.deltaTime;
            if (events && CurrentStage == Stage.Hunt && elapsed >= Tuning.EmergencyHuntAt) events.Arm(0f);
            if (events && events.Expired) // soft fail: x0.5 and the emergency clears itself
            {
                unfixedEmergency = true; events.AutoClear();
                StartCoroutine(Flash($"<color=#E0362B><b>Emergency not fixed!</b></color>\nThis gift pays ×{Tuning.UnfixedEmergency:0.##}"));
            }
            float inStage = elapsed - stageStart, par = Tuning.Par(CurrentStage, currentToy.Required), grace = Tuning.Grace(CurrentStage);
            if ((int)inStage != clockSecond) { clockSecond = (int)inStage; StageClock?.Invoke(curPlayer, CurrentStage, inStage, par, grace); }
            if (Online && !bellRang && OtherElfDone())
            {
                bellRang = true; bellEnd = Time.time + Tuning.ClosingBell;
                ClosingBellStarted?.Invoke(Tuning.ClosingBell);
                SessionLog.Log("closing_bell", $"round {turnRound}", Tuning.ClosingBell);
                Sfx.Play("sfx_jingle");
                StartCoroutine(Flash($"<b>Closing bell in {Tuning.ClosingBell:0} s!</b>"));
            }
            ShowClock(inStage, par, grace);
            return BellOut || (clocks && elapsed >= Tuning.Cap(currentToy.Required));
        }

        bool BellOut => bellRang && Time.time >= bellEnd;
        bool OtherElfDone()
        {
            for (int i = 0; i < online.Standings.Count; i++) if (i != online.LocalIndex && online.Standings[i].done) return true;
            return false;
        }

        // The stage strip's clock (UI.md): amber over par, red over par + grace; the round's late / auto-send line under it.
        void ShowClock(float inStage, float par, float grace)
        {
            if (timerColor == Color.clear) timerColor = timerText.color;
            int parts = currentToy.Required;
            float late = Tuning.RoundPar(parts) + Tuning.RoundGrace, cap = Tuning.Cap(parts);
            int sec = (int)elapsed;
            if (sec != shownSecond)
            {
                shownSecond = sec;
                string line = clocks ? $"{Clock(inStage)}<size=60%>  par {Clock(par)}</size>" : ""; // the HUD stage strip names the stage
                if (clocks && elapsed > late) line += $"\n<size=60%>Late ×{Tuning.Payout(elapsed, parts, false, false):0.00}   ·   sends itself in {Mathf.CeilToInt(cap - elapsed)}</size>";
                if (bellRang) line += $"\n<size=60%>Closing bell {Mathf.Max(0, Mathf.CeilToInt(bellEnd - Time.time))}</size>";
                timerText.text = line;
            }
            bool hurry = (clocks && cap - elapsed <= 15f) || (bellRang && bellEnd - Time.time <= 15f);
            timerText.color = hurry || (clocks && inStage > par + grace) ? Red : clocks && inStage > par ? Amber : timerColor;
            timerText.transform.localScale = Vector3.one * (hurry && !Juice.ReduceMotion ? 1.15f + 0.15f * Mathf.Abs(Mathf.Sin(Time.time * 6f)) : 1f);
        }

        static string Clock(float s) => $"{(int)s / 60}:{(int)s % 60:00}";

        // Rounds this device has finished tonight (online: posted), for "on pace" and the quota warnings.
        int DoneRounds => Online ? myRounds.Count : nightLog.Count;

        // Team coins so far + the average per finished gift x the gifts still to come (Spec-Rounds-M1 6).
        int ProjectedCoins(int pending, int doneRounds)
        {
            int elves = Online ? Mathf.Max(1, online.Standings.Count) : players;
            int finished = 0;
            if (Online) foreach (var st in online.Standings) finished += st.rounds.Length;
            else finished = nightLog.Count * players;
            finished += doneRounds - DoneRounds; // the pending gift
            int c = TeamCoins() + pending;
            if (finished <= 0) return c;
            return c + Mathf.FloorToInt(c / (float)finished * Mathf.Max(0, rounds.RoundsPerNight * elves - finished));
        }
        public void FreezeGiftForNetwork()
        {
            if (!currentToy) return;
            giftRemote = true; carryingGift = false;
            currentToy.GetComponent<Rigidbody>().isKinematic = true;
        }
        public void ApplyGiftPose(Vector3 pos, Quaternion rot)
        {
            if (giftRemote && currentToy) currentToy.GetComponent<Rigidbody>().Move(pos, rot);
        }
        public void SendGiftNow() { if (giftRemote) remoteSend = true; } // host accepted SendPress: hand it in like Enter
        int shownSecond = -1;
        Color timerColor = Color.clear;

        bool quotaOutlined;
        int lastQuotaCoins = -1, lastQuotaStars = -2;
        bool quotaMet;
        // pending: coins of the gift just scored but not logged yet (shown on the result card).
        void UpdateQuotaBar(int pending = 0, int pendingRounds = 0)
        {
            if (!quotaBar) return;
            quotaBar.gameObject.SetActive(true);
            if (!quotaOutlined) // readable over the gold fill
            {
                quotaOutlined = true;
                var label = quotaBar.GetComponentInChildren<TMP_Text>(true);
                if (label) { label.outlineWidth = 0.2f; label.outlineColor = new Color32(0x3B, 0x22, 0x14, 0xFF); }
            }
            int c = TeamCoins() + pending;
            int done = DoneRounds + pendingRounds;
            int stars = done >= 2 ? Economy.Stars(ProjectedCoins(pending, done), quota) : -1; // "On pace" after round 2
            quotaBar.Set(c, quota, $"Team: {c} of {quota} coins" + (stars >= 0 ? $"   ·   on pace for {stars}★" : ""));
            if (c != lastQuotaCoins || stars != lastQuotaStars) { lastQuotaCoins = c; lastQuotaStars = stars; QuotaChanged?.Invoke(c, quota, stars); TreeProgress?.Invoke(quota > 0 ? c * 100 / quota : 0); }
            if (c >= quota && !quotaMet) { quotaMet = true; StartCoroutine(Flash("<color=#F5C542><b>Quota met!</b></color>")); if (tv) tv.Flash("Quota met!"); }
        }

        // ---- night awards (UI Text.md "Awards"): stats per elf this night, one card per elf --------------------
        int curPlayer;
        readonly int[] statPieces = new int[4], statGifts = new int[4], statFixes = new int[4];
        readonly float[] statIntegrity = new float[4], statBuild = new float[4];

        void ResetStats() { System.Array.Clear(statPieces, 0, 4); System.Array.Clear(statGifts, 0, 4); System.Array.Clear(statFixes, 0, 4); System.Array.Clear(statIntegrity, 0, 4); System.Array.Clear(statBuild, 0, 4); }

        void CountFix(bool wasBlocking) { if (wasBlocking && events && !events.Blocking) statFixes[curPlayer]++; }

        IEnumerator Awards(int elves)
        {
            if (!awardCardPrefab || elves < 1) yield break;
            // (key, title, blurb, stat per elf; higher wins, 0 = nobody)
            var awards = new (string key, string title, string blurb, System.Func<int, float> stat)[]
            {
                ("Fixer", "Fixer", "Fixed the belt before Santa noticed.", p => statFixes[p]),
                ("PaperGoblin", "Paper Goblin", "Used paper like it was free. Santa is concerned.", p => statGifts[p] > 0 ? (float)statPieces[p] / statGifts[p] - 6f : 0f),
                ("NeatFreak", "Neat Freak", "Corners so sharp they need a warning.", p => statGifts[p] > 0 ? statIntegrity[p] / statGifts[p] : 0f),
                ("SpeedElf", "Speed Elf", "Built so fast the toy never met its parts.", p => statBuild[p] > 0f ? 1000f / statBuild[p] : 0f),
            };
            var card = Instantiate(awardCardPrefab, bannerText.canvas.transform);
            var given = new bool[4];
            int shown = 0;
            foreach (var a in awards)
            {
                if (shown >= elves) break;
                int best = -1;
                for (int p = 0; p < elves && p < 4; p++)
                    if (!given[p] && a.stat(p) > 0f && (best < 0 || a.stat(p) > a.stat(best))) best = p;
                if (best < 0) continue;
                given[best] = true; shown++;
                int who = Online ? Mathf.Max(0, online.LocalIndex) : best;
                card.Show(a.key, a.title, a.blurb, Elf(who), who, 0.1f);
                yield return new WaitForSeconds(2.6f);
            }
            Destroy(card.gameObject);
        }

        // Hot Glue (shop): G fixes the current emergency instantly, a few times a night. Returns the HUD hint.
        string HotGlue()
        {
            if (!events || !events.Blocking || hotGlueLeft <= 0) return "";
            if (Controls.HotGlue.WasPressedThisFrame()) { events.ForceFix(); hotGlueLeft--; return ""; }
            return $"   ·   <b>{Controls.Key(Controls.HotGlue)}</b> Hot Glue ({hotGlueLeft})";
        }

        // Between nights: spend coins over the quota. Keys 1-4 buy, click / Enter goes on.
        // Game art's shop screen: Buy buttons (or keys 1-4), Next night (or Enter) goes on.
        IEnumerator ShopScreen(int overflow)
        {
            int keepPlayers = players;
            bool next = false;
            var buttons = new List<UnityEngine.UI.Button>();
            T Get<T>(Transform root, string path) where T : Component { var t = root.Find(path); return t ? t.GetComponent<T>() : null; }
            void Buy(int i) { if (shop.Buy(ShopState.Catalog[i].Item)) { Sfx.Play("sfx_pop"); SaveShop(); Purchased?.Invoke(ShopState.Catalog[i].Item); } }
            var ui = shopUI.transform;
            for (int i = 0; i < ShopState.Catalog.Length; i++)
            {
                int k = i;
                var b = Get<UnityEngine.UI.Button>(ui, $"Card_{ShopState.Catalog[i].Item}/Btn_Buy");
                if (b) { b.onClick.AddListener(() => Buy(k)); buttons.Add(b); }
            }
            var nextBtn = Get<UnityEngine.UI.Button>(ui, "Btn_NextNight");
            if (nextBtn) { nextBtn.onClick.AddListener(() => next = true); buttons.Add(nextBtn); }
            var overflowText = Get<TMP_Text>(ui, "Overflow");
            if (Once(PromptShop)) StartCoroutine(Flash("Spend your leftover coins at the shop!"));
            if (overflowText) overflowText.text = overflow > 0 ? $"+{overflow} coins left over from the quota!" : "";
            bannerText.text = "";
            shopUI.SetActive(true);
            TakeConfirm();
            while (!next && !TakeConfirm())
            {
                var amount = Get<TMP_Text>(ui, "Wallet/Amount"); if (amount) amount.text = shop.Coins.ToString();
                for (int i = 0; i < ShopState.Catalog.Length; i++)
                {
                    var it = ShopState.Catalog[i];
                    var card = ui.Find($"Card_{it.Item}"); if (!card) continue;
                    var name = Get<TMP_Text>(card, "Name"); if (name) name.text = it.Name;
                    var blurb = Get<TMP_Text>(card, "Blurb"); if (blurb) blurb.text = it.Blurb;
                    var btn = Get<UnityEngine.UI.Button>(card, "Btn_Buy");
                    var owned = card.Find("Owned");
                    if (btn) { btn.gameObject.SetActive(!shop.Owns(it.Item)); btn.interactable = shop.CanBuy(it.Item); var l = Get<TMP_Text>(btn.transform, "Label"); if (l) l.text = $"Buy · {it.Price}"; }
                    if (owned) owned.gameObject.SetActive(shop.Owns(it.Item));
                    if (Keyboard.current != null && Keyboard.current[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame) Buy(i);
                }
                yield return null;
            }
            foreach (var b in buttons) b.onClick.RemoveAllListeners();
            shopUI.SetActive(false);
            players = keepPlayers;
        }

        IEnumerator Shop()
        {
            int keepPlayers = players; // the digit keys also pick the elf count on the title screen
            TakeConfirm();
            while (true)
            {
                var sb = new StringBuilder($"<size=130%><b>WORKSHOP SHOP</b></size>\n<size=80%>Coins: <b>{shop.Coins}</b></size>\n\n");
                for (int i = 0; i < ShopState.Catalog.Length; i++)
                {
                    var it = ShopState.Catalog[i];
                    string state = shop.Owns(it.Item) ? "<color=#7CFC8A>owned</color>" : shop.CanBuy(it.Item) ? $"<b>[{i + 1}]</b> buy" : "<color=#999999>not enough coins</color>";
                    sb.Append($"<b>{it.Name}</b>  {it.Price}c   {state}\n<size=70%>{it.Blurb}</size>\n");
                }
                bannerText.text = sb + "\n<size=70%>Click to go on</size>";
                var kb = Keyboard.current;
                for (int i = 0; i < ShopState.Catalog.Length && kb != null; i++)
                    if (kb[UnityEngine.InputSystem.Key.Digit1 + i].wasPressedThisFrame && shop.Buy(ShopState.Catalog[i].Item))
                    { Sfx.Play("sfx_pop"); SaveShop(); }
                if (TakeConfirm() || Clicked()) break;
                yield return null;
            }
            players = keepPlayers;
        }

        // ---- scavenging (vault/Design/Building.md): parts lie at MAT_01..12, E stows them, E at the bench places one --

        static void NudgeFree(Transform part)
        {
            var c = part.GetComponent<Collider>(); if (!c) return;
            for (int k = 0; k < 12; k++)
            {
                Physics.SyncTransforms();
                var b = c.bounds; bool hit = false;
                foreach (var o in Physics.OverlapBox(b.center, b.extents * 0.85f, part.rotation, ~0, QueryTriggerInteraction.Ignore))
                    if (o != c && !o.transform.IsChildOf(part)) { hit = true; break; }
                if (!hit) return;
                part.position += Vector3.up * 0.1f;
            }
        }

        bool ScatterParts(Wrappable prefab)
        {
            var anchors = new List<Transform>();
            foreach (var t in FindObjectsByType<Transform>()) if (t.name.StartsWith("MAT_") && t.position.y < 1.6f && t.name != "MAT_12") anchors.Add(t); // any number of part spots; none above elf eye level; MAT_12 sits under the tree branches
            anchors.Sort((a, b) => string.CompareOrdinal(a.name, b.name)); // same order on every device (shared seed)
            if (anchors.Count < 6) { Debug.LogError($"Scavenging off: only {anchors.Count} MAT_ part spots in the scene (need 6+), parts come on the belt instead"); return false; }
            var rng = new System.Random(nightSeed * 17 + turnRound); // same layout on every device; each elf hunts their own copy
            for (int i = anchors.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (anchors[i], anchors[j]) = (anchors[j], anchors[i]); }
            var spots = new List<Vector3>(); foreach (var a in anchors) spots.Add(a.position);
            currentToy.Scatter(spots, new List<Transform>()); // no decoys (Idea's Building.md); Scatter still takes them
            foreach (var t in currentToy.LooseParts) NudgeFree(t); // never left inside a prop or decor collider
            stripParts.Clear(); stripParts.AddRange(currentToy.LooseParts);
            if (inventory)
            {
                var sprites = new Sprite[stripParts.Count];
                for (int i = 0; i < sprites.Length; i++)
                {
                    string want = $"T_Part_{prefab.name}_{stripParts[i].name.Replace(" ", "")}";
                    foreach (var sp in partIcons) if (sp && (sp.name == want || sp.name == want + "_0")) sprites[i] = sp; // imported sprites get "_0"
                }
                inventory.gameObject.SetActive(true);
                inventory.Show(sprites);
                stripIcons = sprites;
            }
            if (partBeam)
                foreach (var t in currentToy.LooseParts)
                        if (t.TryGetComponent<Collider>(out var c))
                        {
                            var b = Instantiate(partBeam, c.transform).transform;
                            b.name = "Beam";
                            int si = stripParts.IndexOf(t); // Game art's beacon: ice beam, floor ring, a bubble with this part's picture
                            b.gameObject.AddComponent<PartBeacon>().SetIcon(stripIcons != null && si >= 0 && si < stripIcons.Length ? stripIcons[si] : null);
                            b.position = new Vector3(c.bounds.center.x, c.bounds.min.y, c.bounds.center.z);
                            b.rotation = Quaternion.identity;
                            var ls = c.transform.lossyScale; b.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
                        }
            return true;
        }

        // Forgiving pickup: the part nearest the crosshair (within 12 degrees and reach), or any part right at your feet.
        // No raycast, so shelves, gift rows and the part's own neighbours can never hide it.
        Transform PickablePart()
        {
            var aim = elf.AimRay;
            var feet = elf.transform.position;
            Transform best = null; float bestScore = float.MaxValue;
            foreach (var t in currentToy.LooseParts)
            {
                if (!t || !t.gameObject.activeInHierarchy) continue; // already in the bag
                var c = t.GetComponent<Collider>();
                var p = c ? c.bounds.center : t.position;
                var to = p - aim.origin;
                float angle = Vector3.Angle(aim.direction, to);
                float flat = new Vector2(p.x - feet.x, p.z - feet.z).magnitude;
                float score = flat < 1.1f && to.magnitude < 2.6f ? angle * 0.1f   // standing on it: always grabbable
                            : to.magnitude < reach && angle < 12f ? angle : float.MaxValue;
                if (score < bestScore) { bestScore = score; best = t; }
            }
            return best;
        }

        // HUD helper: an arrow to the nearest part still out there (or to the bench once you have them all).
        RectTransform partArrow; TMP_Text partArrowLabel;
        void UpdatePartArrow()
        {
            if (!partArrow)
            {
                var tex = Resources.Load<Texture2D>("FX/T_PartArrow");
                var go = new GameObject("PartArrow", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                partArrow = (RectTransform)go.transform;
                partArrow.SetParent(hintText.canvas.transform, false);
                partArrow.sizeDelta = new Vector2(64f, 64f);
                var img = go.GetComponent<UnityEngine.UI.Image>(); img.raycastTarget = false;
                if (tex) img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                partArrowLabel = Instantiate(hintText, hintText.canvas.transform);
                partArrowLabel.name = "PartArrowLabel";
                partArrowLabel.enableAutoSizing = false; partArrowLabel.fontSize = 26f;
                partArrowLabel.alignment = TextAlignmentOptions.Center;
                ((RectTransform)partArrowLabel.transform).sizeDelta = new Vector2(260f, 40f);
            }
            Transform target = null; float bestD = float.MaxValue; string label = "";
            if (events && events.Blocking && events.Target) // an emergency beats everything: point at the fix
            {
                target = events.Target; bestD = Vector3.Distance(elf.transform.position, target.position);
                label = events.Active == EventDirector.Kind.BeltJam ? "<color=#FF5A4A>FIX PANEL</color>" : "<color=#FF5A4A>PILE-UP</color>";
            }
            else foreach (var t in currentToy.LooseParts)
            {
                if (!t || !t.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(elf.transform.position, t.position);
                if (d < bestD) { bestD = d; target = t; label = t.name; }
            }
            if (!target && bag.Count > 0) { target = toySpot; bestD = Vector3.Distance(elf.transform.position, toySpot.position); label = "Bench"; }
            if (!target && CurrentStage == Stage.Send && outBelt) { target = outBelt.transform; bestD = Vector3.Distance(elf.transform.position, target.position); label = "Your belt"; }
            TrackProgress();
            float alpha = events && events.Blocking ? 1f : GuideAlpha(); // the guide fades as the player gets good (Spec-Onboarding 4)
            bool show = target && bestD > 2f && alpha > 0f;
            partArrow.gameObject.SetActive(show); partArrowLabel.gameObject.SetActive(show);
            partArrow.GetComponent<UnityEngine.UI.Image>().color = new Color(1f, 1f, 1f, alpha); partArrowLabel.alpha = alpha;
            if (!show) return;

            var cam = elf.Eye;
            var sp = cam.WorldToScreenPoint(target.position + Vector3.up * 2.1f); // above the beacon's icon bubble
            var centre = new Vector3(Screen.width, Screen.height) * 0.5f;
            if (sp.z < 0f) { sp = centre - (sp - centre); sp.y = 0f; } // behind you: point down-and-around
            float m = 90f;
            bool onScreen = sp.z > 0f && sp.x > m && sp.x < Screen.width - m && sp.y > m && sp.y < Screen.height - m;
            var pos = new Vector3(Mathf.Clamp(sp.x, m, Screen.width - m), Mathf.Clamp(sp.y, m, Screen.height - m), 0f);
            partArrow.gameObject.SetActive(!onScreen); // on screen the beacon speaks for itself: just the label
            var dir = (new Vector3(sp.x, sp.y) - centre).normalized;
            partArrow.position = pos;
            partArrow.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            partArrowLabel.transform.position = onScreen ? pos : pos - dir * 60f;
            partArrowLabel.text = $"<b>{label}</b>  {Mathf.RoundToInt(bestD)} m";
        }

        // Emergency: a beacon on the fix panel / pile and a big red pulsing line at the top centre.
        GameObject emergencyBeacon; TMP_Text emergencyBanner;
        void UpdateEmergencyFx()
        {
            bool on = events && events.Blocking && events.Target;
            if (on && Once(events.Active == EventDirector.Kind.BeltJam ? PromptEmergency : PromptPileUp)) // one-time prompts (Spec-Onboarding 3)
                StartCoroutine(Flash(events.Active == EventDirector.Kind.BeltJam ? "Something broke! Run to the Fix panel (repair corner) + E" : "Boxes in the way! Hold E on each box"));
            if (on && !emergencyBeacon && partBeam)
            {
                emergencyBeacon = Instantiate(partBeam, events.Target.position, Quaternion.identity);
                emergencyBeacon.name = "EmergencyBeacon";
                emergencyBeacon.AddComponent<PartBeacon>().SetIcon(null);
            }
            if (!on && emergencyBeacon) Destroy(emergencyBeacon);
            if (on && emergencyBeacon) emergencyBeacon.transform.position = new Vector3(events.Target.position.x, 0f, events.Target.position.z);
            if (!emergencyBanner)
            {
                emergencyBanner = Instantiate(hintText, hintText.canvas.transform);
                emergencyBanner.name = "EmergencyBanner";
                var rt = (RectTransform)emergencyBanner.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -120f); rt.sizeDelta = new Vector2(1500f, 170f);
                emergencyBanner.enableAutoSizing = false; emergencyBanner.fontSize = 52f;
                emergencyBanner.alignment = TextAlignmentOptions.Center;
                emergencyBanner.color = new Color(0.95f, 0.2f, 0.15f);
                emergencyBanner.outlineWidth = 0.25f; emergencyBanner.outlineColor = new Color32(0x2A, 0x10, 0x08, 0xFF);
            }
            emergencyBanner.gameObject.SetActive(on);
            if (on)
            {
                int fixIn = Mathf.CeilToInt(events.TimeLeft);
                bool urgent = events.TimeLeft <= 10f;
                emergencyBanner.text = $"<b>{events.Prompt}</b>\n<size=120%><b>FIX IN {fixIn}s!</b></size>";
                emergencyBanner.transform.localScale = Vector3.one * (1f + (urgent ? 0.16f : 0.08f) * Mathf.Sin(Time.time * (urgent ? 16f : 8f)));
            }
        }

        void HidePartArrow() { if (partArrow) { partArrow.gameObject.SetActive(false); partArrowLabel.gameObject.SetActive(false); } }

        void ScavengeTick()
        {
            bool atBench = Vector3.Distance(elf.transform.position, toySpot.position) < 2.2f
                        && Vector3.Dot(elf.AimRay.direction, (toySpot.position - elf.AimRay.origin).normalized) > 0.6f;
            Transform part = PickablePart();
            UpdatePartArrow();

            // Any order: at the bench, the bag part whose ghost slot is nearest the crosshair goes in.
            Transform best = null; float bestD = float.MaxValue;
            if (atBench)
                foreach (var t in bag)
                {
                    if (!t || !currentToy.IsLoosePart(t)) continue;
                    var slot = currentToy.SlotPosition(t);
                    float d = Vector3.Cross(elf.AimRay.direction, slot - elf.AimRay.origin).magnitude;
                    if (d < bestD) { bestD = d; best = t; }
                }

            if (part)
            {
                bool full = bag.Count >= bagSlots;
                ShowPrompt(full ? "Bag full: build at your bench first" : $"<b>[{Controls.Key(Controls.Interact)}]</b> pick up {part.name}");
                if (!full && InteractPressed())
                {
                    bag.Add(part); Juice.PickedUp(part); part.gameObject.SetActive(false); Sfx.Play("sfx_pop", part.position, 0.7f);
                    if (inventory) inventory.SetHave(stripParts.IndexOf(part), true);
                }
            }
            else if (best)
            {
                ShowPrompt($"<color=#7CFC8A><b>[{Controls.Key(Controls.Interact)}]</b> place {best.name}</color>");
                if (InteractPressed() || Clicked())
                {
                    bag.Remove(best);
                    var beam = best.Find("Beam"); if (beam) Destroy(beam.gameObject);
                    var eye = elf.Eye.transform;
                    best.position = eye.position + eye.forward * 0.5f - eye.up * 0.2f; // out of your hands, glides into its slot
                    best.gameObject.SetActive(true);
                    currentToy.TryPlace(best);
                    Sfx.Play("sfx_pop", best.position, 1f, 0f);
                    if (tv) tv.Flash($"{currentToy.Placed} of {currentToy.Required}");
                }
            }
            else ShowPrompt(atBench ? "<color=#AAAAAA>You don't have these parts yet</color>" : null);

            StringBuilder sb = null;
            if (!inventory) { sb = new StringBuilder("BAG  "); for (int i = 0; i < bagSlots; i++) sb.Append(i < bag.Count && bag[i] ? $"[{bag[i].name}]  " : "[  ]  "); }
            int found = currentToy.Placed + bag.Count;
            hintText.text = CaptureHint + (found < currentToy.Required
                ? $"Follow the arrow and beams: {found}/{currentToy.Required} parts   ·   <b>{Controls.Key(Controls.Interact)}</b> pick up   ·   <b>{Controls.Key(Controls.Sprint)}</b> run\n"
                : $"All parts found! Back to your bench   ·   look at the ghost + <b>{Controls.Key(Controls.Interact)}</b>\n") + (inventory ? "" : sb.ToString()); // the strip shows the bag
        }

        // Big map (Game art's Env_Workshop): Station_N roots with Spawn, ToySpot, PartsDrop, InBelt, OutBelt, FixPanel.
        // Missing anchors keep the serialized single-bench refs, so the old layout still works.
        void UseStation(int i)
        {
            var st = GameObject.Find($"Station_{i + 1}")?.transform ?? GameObject.Find("Station_1")?.transform;
            if (!st) return;
            Transform C(string n) => st.Find(n);
            if (C("Spawn")) elfSpawn = C("Spawn");
            if (C("ToySpot")) toySpot = C("ToySpot");
            if (C("PartsDrop")) partsDrop = C("PartsDrop");
            var bin = Belt(C("InBelt")); if (bin) inBelt = bin;
            var bout = Belt(C("OutBelt")); if (bout) outBelt = bout;
            var siren = GameObject.Find($"MARK_Siren{i + 1}")?.GetComponentInChildren<SirenLight>(true);
            if (events) events.Configure(outBelt, C("FixPanel"), siren, GameObject.Find("MARK_PileUp")?.transform);
        }

        static ConveyorBelt Belt(Transform t)
        {
            if (!t) return null;
            var box = t.GetComponentInChildren<BoxCollider>();
            if (!box) return null;
            var belt = box.GetComponent<ConveyorBelt>();
            if (!belt) { belt = box.gameObject.AddComponent<ConveyorBelt>(); belt.SetScroller(t.GetComponentInChildren<BeltScroll>()); }
            return belt;
        }
        // How far the toy root sits above the gift's lowest point, so it rests on belts and floors by its bottom.
        float RootAboveBottom()
        {
            Physics.SyncTransforms();
            float bottom = float.MaxValue;
            foreach (var c in currentToy.GetComponentsInChildren<Collider>()) bottom = Mathf.Min(bottom, c.bounds.min.y);
            return bottom < float.MaxValue ? currentToy.transform.position.y - bottom : 0f;
        }

        void PickUpGift()
        {
            carryingGift = true;
            if (IsBigOrder) { elf.SpeedScale = HandcartSpeed; SpawnCart(); } // the Handcart: one elf pushes it, slowly
            SetStage(Stage.Send);
            wrapStation.End();
            var me = elf.GetComponent<CharacterController>(); // the carried gift must not shove the elf
            foreach (var c in currentToy.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(me, c, true);
            Sfx.Play("sfx_pop");
            GiftReady?.Invoke(currentToy.transform);
        }

        // Carried gift floats low in front of the elf (kinematic; its flaps and tape come along).
        // Game art's Coop/Handcart under the solo Big Order (Spec-Coop-M1 4). Its colliders are stripped: it must not shove
        // the elf or count as part of the gift. shortcut: CartDeck is the deck height read off the model's bounds; use a "Deck"
        // child if Game art adds one.
        [SerializeField] GameObject handcartPrefab;
        GameObject cart; float cartLift;
        const float CartDeck = 0.55f;
        void SpawnCart()
        {
            if (!handcartPrefab || cart) return;
            cart = Instantiate(handcartPrefab);
            cart.name = "Handcart";
            foreach (var c in cart.GetComponentsInChildren<Collider>()) Destroy(c);
            cartLift = RootAboveBottom();
        }
        void DropCart() { if (cart) Destroy(cart); cart = null; }

        void CarryGift()
        {
            var eye = elf.Eye.transform;
            var flat = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            var target = eye.position + flat * 0.85f - Vector3.up * 0.55f;
            if (cart) // the gift rides on the cart's deck, the cart rolls on the floor in front of the elf
            {
                float floor = elf.transform.position.y;
                cart.transform.SetPositionAndRotation(new Vector3(target.x, floor, target.z) + flat * 0.25f, Quaternion.LookRotation(flat));
                target.y = floor + CartDeck + cartLift;
                target += flat * 0.25f;
            }
            var body = currentToy.GetComponent<Rigidbody>();
            body.MovePosition(Vector3.Lerp(body.position, target, Mathf.Clamp01(Time.deltaTime * 12f)));
        }

        public bool GiftOverBelt => currentToy && OverOutBelt(); // netcode hook: a carrying teammate's E sends too

        bool OverOutBelt()
        {
            if (!outBelt) return false;
            var p = currentToy.transform.position;
            var onBelt = outBelt.OnBelt(p);
            return new Vector2(p.x - onBelt.x, p.z - onBelt.z).magnitude < 0.7f;
        }

        void PutGiftDown()
        {
            carryingGift = false;
            elf.SpeedScale = 1f; DropCart();
            SetStage(Stage.Wrap); // the wrapping is editable again until it's picked up
            var body = currentToy.GetComponent<Rigidbody>();
            var p = body.position;
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                body.MovePosition(new Vector3(p.x, hit.point.y + RootAboveBottom() + 0.01f, p.z));
            Sfx.Play("sfx_bonk", p, 0.6f);
        }

        // The finished gift goes onto the outgoing belt (from wherever it is) and rides toward Santa.
        IEnumerator RideOutBelt()
        {
            if (!outBelt) yield break;
            var body = currentToy.GetComponent<Rigidbody>();
            var belt = outBelt.transform;
            // Onto the belt: straight down if it was carried over it, a hop if handed in from afar (Enter/timer)...
            Vector3 lift = Vector3.up * RootAboveBottom();
            Vector3 from = body.position, onBelt = outBelt.OnBelt(from) + lift;
            float hopTime = OverOutBelt() ? 0.25f : 0.6f;
            for (float t = 0f; t < 1f; t += Time.fixedDeltaTime / hopTime)
            {
                float k = t * t * (3f - 2f * t);
                body.MovePosition(Vector3.Lerp(from, onBelt, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * (hopTime > 0.3f ? 0.3f : 0.05f));
                yield return new WaitForFixedUpdate();
            }
            // ...then ride to the far end, through the "To Santa" hatch, and out of sight (Santa is never seen).
            Vector3 to = outBelt.OnBelt(onBelt + belt.forward * 100f, 0f) + lift;
            float rideTime = Mathf.Clamp(Vector3.Distance(onBelt, to) / 0.8f, 0.8f, 6f);
            for (float t = 0f; t < 1f; t += Time.fixedDeltaTime / rideTime)
            {
                body.MovePosition(Vector3.Lerp(onBelt, to, t));
                yield return new WaitForFixedUpdate();
            }
            body.MovePosition(to);
            FxPool.Play("FX_Puff", to); // into the To Santa hatch
            yield return new WaitForFixedUpdate();
            judge.transform.position = to; // confetti bursts where the gift is
            foreach (var r in currentToy.GetComponentsInChildren<Renderer>()) r.enabled = false; // behind the hatch now
        }

        Transform LookedAtPart()
        {
            if (!Physics.Raycast(elf.AimRay, out var hit, reach)) return null;
            return currentToy.IsLoosePart(hit.collider.transform) ? hit.collider.transform : null;
        }

        static bool InteractPressed() =>
            Controls.Interact.WasPressedThisFrame() ||
            (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame);

        void ShowPrompt(string label)
        {
            if (crosshairRing) crosshairRing.SetActive(label != null);
            if (crosshairPrompt) crosshairPrompt.SetActive(label != null);
            if (crosshairLabel && label != null) crosshairLabel.text = label;
        }

        IEnumerator Flash(string msg)
        {
            bannerText.text = msg;
            yield return new WaitForSeconds(0.8f);
            if (bannerText.text == msg) bannerText.text = "";
        }

        void UseOverview(bool overview)
        {
            overviewCamera.enabled = overview;
            if (quotaBar && overview) quotaBar.gameObject.SetActive(false);
            if (inventory && overview) inventory.gameObject.SetActive(false);
            if (overviewCamera.TryGetComponent<AudioListener>(out var a)) a.enabled = overview;
            elf.Eye.enabled = !overview;
            if (elf.Eye.TryGetComponent<AudioListener>(out var b)) b.enabled = !overview;
            elf.CanMove = !overview;
            if (crosshairRing) crosshairRing.transform.parent.gameObject.SetActive(!overview);
            if (wrapStation) wrapStation.End();
            if (overview) ElfController.SetPointerLocked(false);
        }

        readonly List<ElfLook> podiumElves = new List<ElfLook>();

        // The finale payoff: Game art's elves line up, the winner raised in the Golden Hat, the Coal Elf slumped.
        void FillPodium(int count, int golden, int coal)
        {
            ClearPodium();
            var hub = GameObject.Find("HUB_Podium"); // Level design's anchor in Env_Hub, in front of the tree (loaded additively)
            if (hub) podium = hub.transform;
            if (!podium || elfPrefabs == null || elfPrefabs.Length == 0) return;
            for (int i = 0; i < count; i++)
            {
                var pos = podium.position + podium.right * ((i - (count - 1) * 0.5f) * 1.05f); // room for the new elves' bigger hats
                if (i == golden) pos += Vector3.up * 0.35f;
                var rot = podium.rotation * (i == coal && coal != golden ? Quaternion.Euler(0f, 0f, 25f) : Quaternion.identity);
                var elf = Instantiate(elfPrefabs[i % elfPrefabs.Length], pos, rot);
                elf.SetGolden(i == golden);
                elf.SetCoal(i == coal && coal != golden);
                podiumElves.Add(elf);
                if (overviewGroup) overviewGroup.AddMember(elf.transform, 1f, 0.7f);
            }
        }

        void ClearPodium()
        {
            foreach (var e in podiumElves)
                if (e) { if (overviewGroup) overviewGroup.RemoveMember(e.transform); Destroy(e.gameObject); }
            podiumElves.Clear();
        }

        void ShowScores()
        {
            var totals = rounds.Totals;
            var sb = new StringBuilder();
            if (Online)
            {
                for (int i = 0; i < online.Standings.Count; i++)
                {
                    var s = online.Standings[i];
                    sb.Append($"{Elf(i)}  {OnlineLobby.Total(s)}  <size=70%>r{s.rounds.Length}{(s.done ? " done" : "")}{(i == online.LocalIndex ? "  (you)" : "")}</size>\n");
                }
            }
            else for (int p = 0; p < totals.Length; p++) sb.Append($"{Elf(p)}  {totals[p]}\n");
            scoresText.text = sb.ToString();
            if (tv)
                for (int i = 0; i < 4; i++)
                {
                    if (Online) { bool here = i < online.Standings.Count; tv.SetPlayer(i, here, here ? OnlineLobby.Total(online.Standings[i]) : 0, here && online.Standings[i].done); }
                    else tv.SetPlayer(i, i < totals.Length, i < totals.Length ? totals[i] : 0, false);
                }
        }

        string Standings(int round)
        {
            var sb = new StringBuilder($"Round {round} scores\n\n");
            for (int p = 0; p < roundScores.Length; p++) sb.Append($"{Elf(p)}  +{roundScores[p]}\n");
            return sb.ToString();
        }

        // Points per part of the score, matching ScoreCalculator.Score.
        static string Breakdown(GiftResult r)
        {
            var w = ScoreWeights.Default;
            float sum = w.coverage + w.integrity + w.absurdity;
            float build = 1f - 0.4f * Mathf.Clamp01(r.buildShortfall);
            int Pts(float weight, float v) => Mathf.RoundToInt(ScoreCalculator.MaxScore * weight * Mathf.Clamp01(v) / sum * build);
            var s = $"Covered {r.coverage:P0} +{Pts(w.coverage, r.coverage)}   ·   Held {r.integrity:P0} +{Pts(w.integrity, r.integrity)}"
                  + $"   ·   Silly {r.pieceCount} pcs +{Pts(w.absurdity, ScoreCalculator.Absurdity01(r.pieceCount))}";
            if (r.buildShortfall > 0f) s += $"   ·   Wonky build ×{build:0.00}";
            return s;
        }

        static string Title(GiftResult r)
        {
            if (r.pieceCount == 0) return "Forgot the Paper";
            if (r.pieceCount > 20) return "Paper Goblin";
            if (r.buildShortfall >= 0.5f) return "Some Assembly Required";
            if (r.integrity >= 0.95f && r.coverage >= 0.6f) return "Neat Freak";
            if (r.integrity < 0.5f) return "Paper Pirate";
            if (r.coverage < 0.3f) return "Peekaboo Present";
            return "Busy Elf";
        }

        void SetHud(params string[] t)
        {
            roundText.text = t[0]; timerText.text = t[1]; scoresText.text = t[2];
            bannerText.text = t[3]; scoreText.text = t[4]; detailText.text = t[5]; hintText.text = "";
        }

        // Cream Elf's colour would vanish on the cream banner tag, so it uses the leather brown.
        static string Elf(int p) => p < 0 ? "Nobody" : $"<color=#{Hex(p == 2 ? Palette.ElfLeather : Palette.Players[p])}>{ElfNames[p]}</color>";
        static string CaptureHint => ElfController.PointerLocked ? "" : "<b>Click</b> to capture the mouse   ·   or hold <b>middle mouse</b> / <b>arrow keys</b> to look\n";
        static int Max(int[] a) { int m = 0; foreach (var v in a) m = Mathf.Max(m, v); return m; }
        bool AllOnlineDone() { foreach (var s in online.Standings) if (!s.done) return false; return online.Standings.Count > 0; }
        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
        static readonly string PropsHex = Hex(Palette.Props); // per-frame HUD lines
        static string Nice(string prefabName) => Regex.Replace(prefabName.Replace("Toy_", ""), "(?<=[a-z])(?=[A-Z])", " ").ToLower();
    }
}
