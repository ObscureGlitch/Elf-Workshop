using System.Collections;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ElfWorkshop
{
    // Runs a night: title -> 5 rounds -> Golden Hat / Coal Elf -> title.
    // Each round Santa posts one toy; every elf wraps a fresh copy of it, then Santa judges it.
    // shortcut: hot-seat turns on one mouse until per-elf input lands (task 8); then turns run at once.
    public class NightFlow : MonoBehaviour
    {
        [Header("Game")]
        [SerializeField] RoundManager rounds;
        [SerializeField] GiftJudge judge;
        [SerializeField] WrapTool wrapTool;
        [SerializeField] Transform toySpot;             // bench top, where Santa's toy appears
        [SerializeField] Wrappable[] toyPrefabs;         // one per round, in order (wraps around)
        [SerializeField] float wrapSeconds = 25f;
        [SerializeField] float revealSeconds = 3f;
        [SerializeField] float standingsSeconds = 3.5f;

        [Header("HUD")]
        [SerializeField] TMP_Text roundText;            // top-left
        [SerializeField] TMP_Text timerText;            // top-right
        [SerializeField] TMP_Text scoresText;           // bottom-left
        [SerializeField] TMP_Text bannerText;           // centre: announcements
        [SerializeField] TMP_Text scoreText;            // centre: Santa's number (ScorePop animates it)
        [SerializeField] TMP_Text detailText;           // under the score: why

        int players = 2;
        bool confirmPressed; // set by Confirm(), consumed by the flow
        Wrappable currentToy;

        // Actions any input source can call (keyboard today, per-elf gamepads with task 8).
        public void Confirm() => confirmPressed = true;           // start / done wrapping / play again
        public void SetPlayers(int count) => players = Mathf.Clamp(count, 2, 4);

        // shortcut: shared keyboard; per-elf input will call Confirm()/SetPlayers() too.
        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame) Confirm();
            if (kb.digit2Key.wasPressedThisFrame) SetPlayers(2);
            if (kb.digit3Key.wasPressedThisFrame) SetPlayers(3);
            if (kb.digit4Key.wasPressedThisFrame) SetPlayers(4);
        }

        bool TakeConfirm() { bool c = confirmPressed; confirmPressed = false; return c; }
        int lastScore;
        int[] roundScores = new int[0];
        int goldenHat = -1, coalElf = -1;

        void OnEnable() => judge.Judged += OnJudged;
        void OnDisable() => judge.Judged -= OnJudged;
        void OnJudged(GiftResult r, int score)
        {
            lastScore = score;
            scoreText.text = score.ToString();
            detailText.text = $"covered {r.coverage:P0}  ·  held on {r.integrity:P0}  ·  {r.pieceCount} pieces";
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

        IEnumerator Title()
        {
            wrapTool.enabled = false;
            SetHud("", "", "", "", "");
            TakeConfirm();
            while (!TakeConfirm())
            {
                bannerText.text = $"<size=150%>ELF WORKSHOP</size>\n\nElves: <b>{players}</b>   (press 2, 3 or 4)\nSpace to start the night";
                yield return null;
            }
        }

        IEnumerator Night()
        {
            goldenHat = coalElf = -1;
            rounds.StartNight(players);
            bool nightOver = false;
            rounds.NightEnded += EndFlag;
            void EndFlag(int a, int b) => nightOver = true;

            while (!nightOver)
            {
                int round = rounds.CurrentRound;
                var prefab = toyPrefabs[(round - 1) % toyPrefabs.Length];
                roundScores = new int[players];
                for (int p = 0; p < players; p++)
                {
                    yield return Turn(round, p, prefab);
                    rounds.SubmitScore(p, lastScore);
                    roundScores[p] = lastScore;
                }
                ShowScores();
                rounds.EndRound(); // adds to totals; starts the next round or ends the night
                ShowScores();
                bannerText.text = Standings(round);
                yield return new WaitForSeconds(standingsSeconds);
                bannerText.text = "";
            }
            rounds.NightEnded -= EndFlag;
        }

        IEnumerator Turn(int round, int player, Wrappable prefab)
        {
            SpawnToy(prefab);
            roundText.text = $"Round {round} / {rounds.RoundsPerNight}";
            timerText.text = "";
            bannerText.text = $"Santa wants a <b>{Nice(prefab.name)}</b>!\n{Elf(player)}, start wrapping";
            yield return new WaitForSeconds(1.5f);
            bannerText.text = "";

            wrapTool.enabled = true;
            TakeConfirm(); // ignore presses from before the turn began
            for (float left = wrapSeconds; left > 0f; left -= Time.deltaTime)
            {
                timerText.text = Mathf.CeilToInt(left).ToString();
                if (TakeConfirm()) break; // "done!"
                yield return null;
            }
            wrapTool.enabled = false;
            timerText.text = "";

            bannerText.text = "Santa shakes it...";
            lastScore = 0;
            judge.Judge();
            yield return null;
            while (judge.Judging) yield return null;
            bannerText.text = "";
            yield return new WaitForSeconds(revealSeconds);
            scoreText.text = "";
            detailText.text = "";

            wrapTool.Clear();
            Destroy(currentToy.gameObject);
        }

        IEnumerator Finale()
        {
            wrapTool.enabled = false;
            roundText.text = timerText.text = "";
            bannerText.text = $"{Elf(goldenHat)} wins the <color=#{Hex(Palette.Accent)}>Golden Hat</color>!\n"
                            + $"{Elf(coalElf)} gets a lump of coal.\n\n<size=70%>Space to play again</size>";
            TakeConfirm();
            while (!TakeConfirm()) yield return null;
        }

        void SpawnToy(Wrappable prefab)
        {
            // Facing the camera; sits on the bench by its lowest collider.
            currentToy = Instantiate(prefab, toySpot.position, Quaternion.Euler(0f, 180f, 0f));
            var cols = currentToy.GetComponentsInChildren<Collider>();
            float bottom = float.MaxValue;
            foreach (var c in cols) bottom = Mathf.Min(bottom, c.bounds.min.y);
            if (cols.Length > 0) currentToy.transform.position += Vector3.up * (toySpot.position.y - bottom);

            var body = currentToy.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            currentToy.gameObject.AddComponent<Turntable>().Init(judge);
            judge.SetToy(currentToy);
        }

        void ShowScores()
        {
            var totals = rounds.Totals;
            var sb = new StringBuilder();
            for (int p = 0; p < totals.Length; p++) sb.Append($"{Elf(p)}  {totals[p]}\n");
            scoresText.text = sb.ToString();
        }

        string Standings(int round)
        {
            var sb = new StringBuilder($"Round {round} scores\n\n");
            for (int p = 0; p < roundScores.Length; p++) sb.Append($"{Elf(p)}  +{roundScores[p]}\n");
            return sb.ToString();
        }

        void SetHud(string round, string timer, string scores, string banner, string score)
        {
            roundText.text = round; timerText.text = timer; scoresText.text = scores;
            bannerText.text = banner; scoreText.text = score; detailText.text = "";
        }

        static string Elf(int p) => p < 0 ? "Nobody" : $"<color=#{Hex(Palette.Players[p])}>P{p + 1}</color>";
        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
        static string Nice(string prefabName) => Regex.Replace(prefabName.Replace("Toy_", ""), "(?<=[a-z])(?=[A-Z])", " ").ToLower();
    }
}
