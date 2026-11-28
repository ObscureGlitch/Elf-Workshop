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
    // in first person, and hands it in; then Santa shakes and scores it.
    // shortcut: hot-seat turns with one elf body and one mouse (split screen is cut).
    public class NightFlow : MonoBehaviour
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
        [SerializeField] float buildSeconds = 20f;
        [SerializeField] float wrapSeconds = 30f;
        [SerializeField] float revealSeconds = 3.5f;
        [SerializeField] float standingsSeconds = 3.5f;
        [SerializeField] float reach = 3f;               // how far the elf can grab a part

        [Header("HUD")]
        [SerializeField] TMP_Text roundText;             // top-left
        [SerializeField] TMP_Text timerText;             // top-right
        [SerializeField] TMP_Text scoresText;            // bottom-left
        [SerializeField] TMP_Text bannerText;            // centre: announcements
        [SerializeField] TMP_Text scoreText;             // centre: Santa's number (ScorePop animates it)
        [SerializeField] TMP_Text detailText;            // under the score: points breakdown and title
        [SerializeField] TMP_Text hintText;              // bottom-centre: what to do now
        [SerializeField] GameObject crosshairRing;       // UI_Crosshair/Ring: looking at something usable
        [SerializeField] GameObject crosshairPrompt;     // UI_Crosshair/Prompt
        [SerializeField] TMP_Text crosshairLabel;        // UI_Crosshair/Prompt/Label
        [SerializeField] StarsView starsView;            // Game art's 0-3 star row on the finale
        [SerializeField] ViewModelTools tools;           // Game art's first-person hands / sprayer / tape

        [Header("Workshop")]
        [SerializeField] ConveyorBelt inBelt;            // brings the toy's parts to the bench (null = parts laid on the bench)
        [SerializeField] Transform partsDrop;            // where parts drop onto the incoming belt
        [SerializeField] ConveyorBelt outBelt;           // takes the finished gift away to Santa
        [SerializeField] float handInTravel = 1.8f;      // metres the gift rides the outgoing belt before Santa tests it
        [SerializeField] float outBeltTop = 0.75f;       // height of the outgoing belt surface
        [SerializeField] EventDirector events;           // belt jams / pile-ups from round 2
        [SerializeField] bool finalRoundDouble = true;   // round 5 counts double
        [SerializeField] TvScreen tv;                    // Game art's order TV: shows the wanted toy and the scores
        [SerializeField] PartCarrier carrier;            // carries a toy part in front of the elf
        [SerializeField] Material ghostMaterial;         // see-through toy that shows where the next part goes
        const float SnapRadius = 0.3f;

        [Header("Finale")]
        [SerializeField] ElfLook[] elfPrefabs;           // Elf_P1..P4
        [SerializeField] Transform podium;               // where the elves line up for the finale (faces the overview camera)
        [SerializeField] CinemachineTargetGroup overviewGroup; // the overview camera frames this group

        [Header("Online")]
        [SerializeField] OnlineLobby online;              // host / join by code; null = local only
        [SerializeField] float waitForOthersSeconds = 120f;

        const string BestKey = "ElfWorkshop.BestNight", BestStarsKey = "ElfWorkshop.BestStars";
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

        // Actions any input source can call (keyboard/mouse today).
        public void Confirm() => confirmPressed = true;                // start / hand in the gift / play again
        public void SetPlayers(int count) => players = Mathf.Clamp(count, 1, 4);

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) Confirm();
            if (typingCode)
            {
                if (kb.backspaceKey.wasPressedThisFrame && code.Length > 0) code = code.Substring(0, code.Length - 1);
                if (kb.escapeKey.wasPressedThisFrame) { typingCode = false; code = ""; }
            }
            else if (!Online)
            {
                if (kb.digit1Key.wasPressedThisFrame) SetPlayers(1);
                if (kb.digit2Key.wasPressedThisFrame) SetPlayers(2);
                if (kb.digit3Key.wasPressedThisFrame) SetPlayers(3);
                if (kb.digit4Key.wasPressedThisFrame) SetPlayers(4);
            }
            if (Online && online.Started) ShowScores(); // live totals from every device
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

        bool TakeConfirm() { bool c = confirmPressed; confirmPressed = false; return c; }
        static bool Clicked() => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;

        void OnEnable()
        {
            judge.Judged += OnJudged;
            if (Keyboard.current != null) Keyboard.current.onTextInput += OnText;
        }

        void OnDisable()
        {
            judge.Judged -= OnJudged;
            if (Keyboard.current != null) Keyboard.current.onTextInput -= OnText;
        }

        void OnJudged(GiftResult r, int score)
        {
            lastScore = score;
            scoreText.text = score.ToString();
            detailText.text = $"<size=120%><b>{Title(r)}</b></size>\n{Breakdown(r)}{scoreNotes}";
        }

        void Start()
        {
            rounds.NightEnded += (best, worst) => { goldenHat = best; coalElf = worst; };
            StartCoroutine(Loop());
        }

        IEnumerator Loop()
        {
            while (true)
            {
                yield return Title();
                yield return Night();
                yield return Finale();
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
            while (true)
            {
                var kb = Keyboard.current;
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
                else
                {
                    bannerText.text = "<size=160%><b>ELF WORKSHOP</b></size>\nBuild and wrap Santa's toys before the timer runs out!\n\n"
                                    + "<b>WASD</b> move   <b>Mouse</b> look   <b>Space</b> jump   <b>E</b> / right-click attach part\n"
                                    + "<b>Left click</b> paper   <b>Right click</b> / <b>T</b> tape   <b>Enter</b> hand it in   <b>Esc</b> free the mouse\n\n"
                                    + $"Here: <b>{players}</b> elf/elves (1-4, take turns)   <b>Click</b> to start\n"
                                    + (online ? "Online: <b>H</b> host a game   ·   <b>J</b> join with a code" : "") + (busy ? "\nConnecting..." : "") + error;
                    if (!busy && online && kb != null && kb.hKey.wasPressedThisFrame) StartCoroutine(Await(online.Host()));
                    else if (!busy && online && kb != null && kb.jKey.wasPressedThisFrame) { typingCode = true; code = ""; }
                    else if (!busy && (TakeConfirm() || Clicked())) break;
                }
                yield return null;
            }
            typingCode = false;
            yield return null;
        }

        IEnumerator Night()
        {
            goldenHat = coalElf = -1;
            myRounds.Clear();
            nightSeed = Online ? online.Seed : Random.Range(1, int.MaxValue);
            if (Online) { players = 1; Random.InitState(online.Seed); } // same toy order on every device
            PickNightToys();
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
                rounds.EndRound(); // adds to totals; starts the next round or ends the night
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
            elf.Teleport(elfSpawn.position, elfSpawn.eulerAngles.y);
            SpawnToy(prefab);
            roundText.text = $"Round {round} / {rounds.RoundsPerNight}" + (players > 1 ? $"   ·   {Elf(player)}'s turn" : "");
            Sfx.Play("sfx_jingle");
            if (tv)
            {
                tv.ShowOrder(prefab.name, -1, round, rounds.RoundsPerNight);
                if (finalRoundDouble && round == rounds.RoundsPerNight) tv.Flash("FINAL ROUND: double points!");
            }
            bannerText.text = tv ? $"New order: <b>{Nice(prefab.name)}</b>!" : $"Santa wants a <b>{Nice(prefab.name)}</b>!";
            yield return new WaitForSeconds(1.5f);
            bannerText.text = "";

            if (tools) tools.Show(ViewModelTools.Tool.Hands);
            // Build: look at a part on the bench, E / right-click to attach it. Bottom part first.
            // Build (vault/Design/Building.md): grab the next part off the belt (E), carry it on a spring,
            // and bring it to the one glowing ghost slot on the bench; it snaps in by itself.
            for (float left = buildSeconds; left > 0f && !currentToy.Complete; left -= Time.deltaTime)
            {
                timerText.text = Mathf.CeilToInt(left).ToString();
                var held = carrier && carrier.Held ? carrier.Held.transform : null;
                hintText.text = CaptureHint + (held
                    ? $"BUILD   ·   bring the <b>{held.name}</b> to the glowing spot on the bench"
                    : $"BUILD   ·   next: <b>{currentToy.NextPartName}</b>   ·   grab it off the belt with <b>E</b>");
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
                    ShowPrompt(part ? (next ? $"<b>[E]</b> pick up {part.name}" : $"{part.name}: not yet") : null);
                    if (next && InteractPressed() && part.TryGetComponent<Rigidbody>(out var rb)) carrier.Grab(rb);
                }
                yield return null;
            }
            if (carrier) carrier.Drop();
            ShowPrompt(null);

            // Wrap (vault/Design/Wrapping.md): fold the four flaps of the sheet over the toy, tape them down.
            // Look at the gift + E (or Enter) hands it in.
            wrapStation.Begin(currentToy.transform);
            if (events) events.BeginRound(round, nightSeed);
            TakeConfirm();
            for (float left = wrapSeconds; left > 0f; left -= Time.deltaTime)
            {
                timerText.text = Mathf.CeilToInt(left).ToString();
                if (events) events.Tick(elf.AimRay);
                bool panel = events && events.PanelOpen;   // a mini-game has the mouse: freeze the elf and the tools
                elf.CanMove = !panel;
                string prompt = panel ? null : wrapStation.Tick(elf.AimRay);
                ShowPrompt(prompt);
                bool blocked = events && events.Blocking;
                hintText.text = CaptureHint + (blocked
                    ? $"<color=#{Hex(Palette.Props)}><b>{events.Prompt}</b></color>" + (events.FixProgress > 0f ? $"   {Mathf.RoundToInt(events.FixProgress * 100)}%" : "")
                    : (wrapStation.TapeEquipped
                        ? $"TAPE   ·   hold <b>click</b> and drag across the gift   ·   <b>T</b> / right click: back to folding   ·   tape left: {wrapStation.TapeLeft}"
                        : $"WRAP   ·   <b>click</b> a flap to fold it ({wrapStation.FlapsFolded}/{wrapStation.FlapCount})   ·   <b>T</b> / right click: tape   ·   look at the gift + <b>E</b> to hand it in"));
                bool handIn = TakeConfirm() || (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && LookingAtGift());
                if (handIn && blocked) StartCoroutine(Flash("Fix the emergency first!"));
                else if (handIn) break;
                yield return null;
            }
            wrapStation.End();
            ShowPrompt(null);
            bool unfixed = events && events.Blocking;
            if (events) events.EndRound();
            timerText.text = hintText.text = "";

            // Off it goes on the outgoing belt, then Santa's test.
            yield return RideOutBelt();
            bool doubled = finalRoundDouble && round == rounds.RoundsPerNight;
            scoreNotes = (unfixed ? $"   ·   Emergency not fixed ×{EventDirector.UnfixedMultiplier:0.00}" : "") + (doubled ? "   ·   FINAL ROUND ×2" : "");
            bannerText.text = "Santa shakes it...";
            lastScore = 0;
            judge.Judge(currentToy.Shortfall, (unfixed ? EventDirector.UnfixedMultiplier : 1f) * (doubled ? 2f : 1f));
            yield return null;
            while (judge.Judging) yield return null;
            bannerText.text = "";
            yield return new WaitForSeconds(revealSeconds);
            scoreText.text = detailText.text = "";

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
            int oldBest = PlayerPrefs.GetInt(BestKey, 0);
            bool newBest = mine > oldBest;
            if (newBest) { PlayerPrefs.SetInt(BestKey, mine); PlayerPrefs.Save(); }
            string bestLine = newBest ? $"Best night: {mine}   ·   <color=#{Hex(Palette.Accent)}>NEW BEST!</color>" : $"Best night: {oldBest}";

            // Team stars: everyone's points together against a quota for this many elves (solo: just yours).
            int team = 0; foreach (var v in totals) team += v;
            int quota = Progression.Quota(elves, rounds.RoundsPerNight, finalRoundDouble);
            int stars = Progression.Stars(team, quota);
            int bestStars = Progression.BestStars(PlayerPrefs.GetInt(BestStarsKey, 0), stars);
            PlayerPrefs.SetInt(BestStarsKey, bestStars); PlayerPrefs.Save();
            int toNext = Progression.ToNextStar(team, quota);
            string starLine = toNext > 0 ? $"\n<size=70%>{toNext} points from the next star!</size>" : "";
            if (starsView) starsView.Show(stars, bestStars);
            FillPodium(elves, elves > 1 ? goldenHat : (stars >= 3 ? 0 : -1), elves > 1 ? coalElf : -1);

            bannerText.text = (elves == 1
                ? $"Night over: <b>{mine}</b> points\n<size=70%>{bestLine}</size>"
                : $"{Elf(goldenHat)} wins the <color=#{Hex(Palette.Accent)}>Golden Hat</color>!\n"
                + $"{Elf(coalElf)} gets a lump of <b>coal</b>.\n<size=70%>{bestLine}</size>")
                + starLine + "\n\n<size=70%>Click to play again</size>";
            yield return new WaitForSeconds(0.5f);
            TakeConfirm();
            while (!(TakeConfirm() || Clicked())) yield return null;
            if (Online) StartCoroutine(Await(online.Leave()));
            yield return null;
        }

        // ---- helpers ---------------------------------------------------------------------------

        void PickNightToys()
        {
            // Round 1 stays the easy toy; rounds 2-3 and 4-5 swap at random so nights differ.
            nightToys.Clear();
            nightToys.AddRange(toyPrefabs);
            for (int i = 1; i + 1 < nightToys.Count; i += 2)
                if (Random.value < 0.5f) (nightToys[i], nightToys[i + 1]) = (nightToys[i + 1], nightToys[i]);
        }

        void SpawnToy(Wrappable prefab)
        {
            var toy = Instantiate(prefab, toySpot.position, toySpot.rotation);
            toy.transform.localScale = Vector3.one * toyScale;
            Physics.SyncTransforms();
            float bottom = float.MaxValue; // sit the finished toy on the bench by its lowest part
            foreach (var c in toy.GetComponentsInChildren<Collider>()) bottom = Mathf.Min(bottom, c.bounds.min.y);
            if (bottom < float.MaxValue) toy.transform.position += Vector3.up * (toySpot.position.y - bottom);
            var body = toy.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate; // the shaken toy was the main jitter source
            currentToy =toy.gameObject.AddComponent<ToyAssembly>();
            if (ghostMaterial) currentToy.MakeGhost(prefab.gameObject, ghostMaterial);
            if (inBelt && partsDrop) StartCoroutine(currentToy.DeliverOnBelt(partsDrop.position, 1.5f, () => inBelt.Running));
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

        // The finished gift slides onto the outgoing belt and rides toward Santa; the shake happens there.
        IEnumerator RideOutBelt()
        {
            if (!outBelt) yield break;
            var body = currentToy.GetComponent<Rigidbody>();
            // Hop from the bench onto the near end of the outgoing belt (top ~0.15 m above the bench)...
            var belt = outBelt.transform;
            Vector3 beltStart = belt.position - belt.forward * 1.7f + Vector3.up * (outBeltTop - toySpot.position.y);
            Vector3 from = body.position, onBelt = new Vector3(beltStart.x, from.y + beltStart.y, beltStart.z);
            for (float t = 0f; t < 1f; t += Time.fixedDeltaTime / 0.5f)
            {
                float k = t * t * (3f - 2f * t);
                body.MovePosition(Vector3.Lerp(from, onBelt, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.25f);
                yield return new WaitForFixedUpdate();
            }
            // ...then ride it away toward the chute.
            Vector3 to = onBelt + belt.forward * handInTravel;
            for (float t = 0f; t < 1f; t += Time.fixedDeltaTime / 1.6f)
            {
                body.MovePosition(Vector3.Lerp(onBelt, to, t));
                yield return new WaitForFixedUpdate();
            }
            body.MovePosition(to);
            yield return new WaitForFixedUpdate();
            judge.transform.position = to; // confetti bursts where the gift is
        }

        Transform LookedAtPart()
        {
            if (!Physics.Raycast(elf.AimRay, out var hit, reach)) return null;
            return currentToy.IsLoosePart(hit.collider.transform) ? hit.collider.transform : null;
        }

        static bool InteractPressed() =>
            (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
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
            if (!podium || elfPrefabs == null || elfPrefabs.Length == 0) return;
            for (int i = 0; i < count; i++)
            {
                var pos = podium.position + podium.right * ((i - (count - 1) * 0.5f) * 0.9f);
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
        static string Nice(string prefabName) => Regex.Replace(prefabName.Replace("Toy_", ""), "(?<=[a-z])(?=[A-Z])", " ").ToLower();
    }
}
