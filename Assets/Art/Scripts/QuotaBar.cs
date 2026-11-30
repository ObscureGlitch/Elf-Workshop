using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // Team quota bar (UI_QuotaBar): a candy-cane frame, a gold fill that slides up, the coin bouncing on each gain.
    //   bar.Set(coins, quota);   // label text is Game Dev's, e.g. "Team: {0} of {1} coins" from UI Text.md
    //   Juice.CoinsEarned(n, giftWorldPos);   // big gold "+N" with a coin flies from the gift into this bar
    // The label's coin number counts up instead of jumping. No per-frame allocations.
    public class QuotaBar : MonoBehaviour
    {
        [SerializeField] Image fill;
        [SerializeField] RectTransform coin;
        [SerializeField] TMP_Text label;
        [SerializeField] GameObject danger;   // broken-bauble icon: "quota in danger" is never colour alone

        // The fill runs to 150% of quota, so the 1/2/3-star markers sit at 100/125/150% (Economy.Stars).
        public const float Range = 1.5f;
        NightFlow flow;
        bool met;

        static QuotaBar instance;

        // Team coins / quota, not capped (1.25 = 125%), for the hub tree (TreeLights). -1 until a night sets it.
        public static float Progress { get; private set; } = -1f;
        float shown, target, bounce = 1f;

        // Count-up: the label text with the coin number swapped for {0}, drawn with SetText (no garbage).
        string format, lastText;
        int lastCoins = -1;
        float countFrom, countTo, countT = 1f;
        const float CountSeconds = 0.9f;

        // Flyer: a coin icon + "+N" label, built once, reused for every gift.
        RectTransform flyer;
        TMP_Text flyerText;
        Vector3 flyFrom;
        float flyT = -1f;   // < 0: idle
        const float PopIn = 0.3f, Hold = 0.35f, Fly = 0.5f;
        float flash = 1f;
        Color fillBase;

        void Awake() { if (fill) fillBase = fillGold = fill.color; }
        Color fillGold;

        void Start()
        {
            flow = FindAnyObjectByType<NightFlow>();
            if (flow) flow.QuotaChanged += OnQuota;
            if (danger) danger.SetActive(false);
        }

        void OnDestroy() { if (flow) flow.QuotaChanged -= OnQuota; }

        // stars = projected stars, -1 before round 3. Projected 0 = "Quota in danger!": amber fill + bauble icon.
        void OnQuota(int coins, int quota, int stars)
        {
            bool atRisk = stars == 0;
            fillBase = atRisk ? Color.Lerp(Palette.Accent, Palette.Props, 0.45f) : fillGold;
            if (fill && flash >= 1f) fill.color = fillBase;
            if (danger) danger.SetActive(atRisk);
        }
        void OnEnable() => instance = this;
        void OnDisable() { if (instance == this) instance = null; if (flyer) flyer.gameObject.SetActive(false); flyT = -1f; }

        public void Set(int coins, int quota, string text = null)
        {
            Progress = quota > 0 ? coins / (float)quota : 0f;   // VFX TreeLights: uncapped coins/quota
            float t = quota > 0 ? Mathf.Clamp01(coins / (quota * Range)) : 0f;
            if (t > target) { bounce = 0f; Sfx.Play("sfx_pop", null, 0.4f, 0.05f, 1.3f); }
            target = t;
            // Plain words for the danger case: "on pace for 0★" reads like a bug (Game art, PR #14). The amber fill and
            // the bauble sticker carry the alarm. NightFlow builds the text; only called when the bar changes.
            if (text != null && text.EndsWith("on pace for 0★")) text = text.Substring(0, text.Length - "on pace for 0★".Length) + "short of quota";
            if (text != null && (text != lastText || coins != lastCoins))
            {
                string n = coins.ToString();
                int at = text.IndexOf(n);
                if (lastCoins >= 0 && coins > lastCoins && at >= 0)
                {
                    format = text.Substring(0, at) + "{0}" + text.Substring(at + n.Length);
                    countFrom = countT < 1f ? Mathf.Lerp(countFrom, countTo, countT) : lastCoins;
                    countTo = coins; countT = 0f;
                }
                else { countT = 1f; label.text = text; }
                lastText = text; lastCoins = coins;
            }
            bool nowMet = quota > 0 && coins >= quota;
            if (nowMet && !met) Sfx.Play("sfx_score_great", null, 0.8f);
            met = nowMet;
        }

        public static void Earned(int coins, Vector3 world)
        {
            if (instance && instance.isActiveAndEnabled && coins > 0) instance.StartFly(coins, world);
        }

        void StartFly(int coins, Vector3 world)
        {
            var canvas = label ? label.canvas : GetComponentInParent<Canvas>();
            if (!canvas || !coin) return;
            var root = (RectTransform)canvas.rootCanvas.transform;
            if (!flyer) BuildFlyer(root);
            var cam = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            var main = Camera.main;
            Vector2 screen = main ? (Vector2)main.WorldToScreenPoint(world) : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (main && main.WorldToScreenPoint(world).z < 0f) screen = new Vector2(Screen.width * 0.5f, Screen.height * 0.6f); // behind you: start mid-screen
            RectTransformUtility.ScreenPointToWorldPointInRectangle(root, screen, cam, out flyFrom);
            flyerText.text = "+" + coins;   // one string per gift, not per frame
            flyer.position = flyFrom;
            flyer.localScale = Vector3.zero;
            flyer.gameObject.SetActive(true);
            flyer.SetAsLastSibling();
            flyT = 0f;
            Sfx.Play("sfx_pop", null, 0.7f, 0.05f, 1.1f);
        }

        void BuildFlyer(RectTransform root)
        {
            flyer = (RectTransform)new GameObject("Coins Earned", typeof(RectTransform)).transform;
            flyer.SetParent(root, false);
            flyer.sizeDelta = new Vector2(320f, 110f);
            var icon = (RectTransform)Instantiate(coin.gameObject, flyer).transform;   // the bar's own coin picture
            foreach (var c in icon.GetComponentsInChildren<MonoBehaviour>()) if (!(c is Graphic)) c.enabled = false;
            icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
            icon.pivot = new Vector2(0f, 0.5f);
            icon.anchoredPosition = Vector2.zero;
            icon.sizeDelta = new Vector2(96f, 96f);
            icon.localScale = Vector3.one;
            var txt = (RectTransform)new GameObject("Amount", typeof(RectTransform)).transform;
            txt.SetParent(flyer, false);
            txt.anchorMin = new Vector2(0f, 0f); txt.anchorMax = new Vector2(1f, 1f);
            txt.offsetMin = new Vector2(104f, 0f); txt.offsetMax = Vector2.zero;
            flyerText = txt.gameObject.AddComponent<TextMeshProUGUI>();
            if (label) flyerText.font = label.font;
            flyerText.fontSize = 84f;
            flyerText.fontStyle = FontStyles.Bold;
            flyerText.color = Palette.Accent;              // gold = good things
            flyerText.outlineColor = Palette.ElfLeather;   // dark outline, as the score numbers (ART_DIRECTION.md §7)
            flyerText.outlineWidth = 0.25f;
            flyerText.alignment = TextAlignmentOptions.Left;
            flyerText.raycastTarget = false;
            foreach (var g in flyer.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            flyer.gameObject.SetActive(false);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            shown = Mathf.MoveTowards(shown, target, dt * 0.8f);
            fill.fillAmount = shown;
            bounce = Mathf.Min(1f, bounce + dt / 0.35f);
            coin.localScale = Vector3.one * (bounce < 1f ? 0.7f + 0.3f * BackOut(bounce) + 0.15f * Mathf.Sin(bounce * Mathf.PI) : 1f);

            if (countT < 1f)
            {
                countT = Mathf.Min(1f, countT + dt / CountSeconds);
                float e = 1f - (1f - countT) * (1f - countT);
                label.SetText(format, Mathf.Round(Mathf.Lerp(countFrom, countTo, e)));
            }

            if (flash < 1f)
            {
                flash = Mathf.Min(1f, flash + dt / 0.35f);   // one flash per gift, far under 3 per second
                fill.color = Color.Lerp(Palette.Highlight, fillBase, flash);
            }

            if (flyT < 0f || !flyer) return;
            flyT += dt;
            if (flyT < PopIn) { flyer.localScale = Vector3.one * 1.2f * BackOut(flyT / PopIn); return; }
            if (flyT < PopIn + Hold) { flyer.localScale = Vector3.one * 1.2f; return; }
            float k = Mathf.Min(1f, (flyT - PopIn - Hold) / Fly);
            float ease = k * k * k;   // ease-in: lifts off slowly, then zips into the bar
            flyer.position = Vector3.LerpUnclamped(flyFrom, coin.position, ease);
            flyer.localScale = Vector3.one * Mathf.Lerp(1.2f, 0.35f, ease);
            if (k < 1f) return;
            flyer.gameObject.SetActive(false);
            flyT = -1f;
            bounce = 0f;
            if (!Juice.ReduceMotion) flash = 0f;
            Sfx.Play("sfx_pop", null, 0.6f, 0.05f, 1.4f);
        }

        static float BackOut(float t)
        {
            const float s = 1.70158f;
            t -= 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }
    }
}
