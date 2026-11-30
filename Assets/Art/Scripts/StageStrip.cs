using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // HUD stage strip (vault/Design/UI.md screen 6, Spec-Rounds-M1): Hunt · Build · Wrap · Send as four gift-tag pills.
    // Listens to NightFlow's StageChanged / StageClock / RoundFinished; the clock text itself stays NightFlow's timerText.
    //   current stage: felt green, cream label;  done: check mark;  over par: hourglass;  over par + grace: felt red.
    // State is never colour alone (check / hourglass icons). Reduce motion: no pop on stage change.
    public class StageStrip : MonoBehaviour
    {
        [SerializeField] Image[] pills = new Image[4];
        [SerializeField] TMP_Text[] labels = new TMP_Text[4];
        [SerializeField] GameObject[] checks = new GameObject[4];
        [SerializeField] GameObject[] hourglasses = new GameObject[4];
        [SerializeField] Sprite idle, current, late;
        [SerializeField] Color inkText, creamText;

        NightFlow flow;
        int stage = -1;
        bool overPar, overGrace;
        float pop = 1f;

        void Start()
        {
            flow = FindAnyObjectByType<NightFlow>();
            if (flow) { flow.StageChanged += OnStage; flow.StageClock += OnClock; flow.RoundFinished += OnDone; }
            gameObject.SetActive(false); // shows on the first stage of a round
        }

        void OnDestroy()
        {
            if (flow) { flow.StageChanged -= OnStage; flow.StageClock -= OnClock; flow.RoundFinished -= OnDone; }
        }

        void OnStage(int elf, NightFlow.Stage s)
        {
            gameObject.SetActive(true);
            stage = (int)s; overPar = overGrace = false;
            pop = Juice.ReduceMotion ? 1f : 0f;
            Refresh();
        }

        void OnClock(int elf, NightFlow.Stage s, float inStage, float par, float grace)
        {
            bool p = inStage > par, g = inStage > par + grace;
            if (p == overPar && g == overGrace) return;
            overPar = p; overGrace = g;
            Refresh();
        }

        void OnDone(int elf, int round) { gameObject.SetActive(false); stage = -1; }

        void Refresh()
        {
            for (int i = 0; i < pills.Length; i++)
            {
                bool cur = i == stage, done = i < stage;
                pills[i].sprite = cur ? (overGrace ? late : current) : idle;
                var tint = Color.white; if (!cur && !done) tint.a = 0.7f; // upcoming stages sit back
                pills[i].color = tint;
                pills[i].transform.localScale = Vector3.one;
                labels[i].color = cur ? creamText : inkText;
                checks[i].SetActive(done);
                hourglasses[i].SetActive(cur && overPar);
            }
        }

        void Update()
        {
            if (pop >= 1f || stage < 0) return;
            pop = Mathf.Min(1f, pop + Time.unscaledDeltaTime / 0.25f);
            float s = 1f + 0.12f * Mathf.Sin(pop * Mathf.PI); // one soft bump
            pills[stage].transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
