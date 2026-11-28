using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // The order TV on the workshop wall (Env_Workshop/TV Screen, a world-space canvas built by AgentScripts/Imports.cs).
    // Pictures instead of words: the wanted toy bobbing on screen, Santa's mood as an icon, round pips, and each
    // player's hat with their score and a check when they're done.
    //   tv.ShowOrder(toyPrefab.name, mood, round, rounds);   // mood: 0 Tidy, 1 Weird, 2 Rush, 3 Fragile, -1 none
    //   tv.SetPlayer(i, present, score, done);               // i 0..3
    //   tv.Flash("3"); tv.Flash("GO!");                       // big pop-in text, fades by itself
    public class TvScreen : MonoBehaviour
    {
        [SerializeField] Image toy, mood, moodBack;
        [SerializeField] Image[] pips, hats, checks;
        [SerializeField] TMP_Text[] scores;
        [SerializeField] TMP_Text flash;
        [SerializeField] Sprite[] toyIcons;     // T_Icon_Toy_*, matched by prefab name
        [SerializeField] Sprite[] moodIcons;    // Tidy, Weird, Rush, Fragile

        RectTransform toyRt;
        float clock, popT = 1f, flashT = 1f;

        void Awake() { toyRt = toy.rectTransform; Clear(); }

        public void Clear()
        {
            toy.enabled = false;
            mood.enabled = moodBack.enabled = false;
            foreach (var p in pips) p.gameObject.SetActive(false);
            for (int i = 0; i < hats.Length; i++) SetPlayer(i, false, 0, false);
            flash.text = "";
        }

        public void ShowOrder(string toyPrefabName, int moodIndex, int round, int rounds)
        {
            toy.enabled = false;
            foreach (var s in toyIcons)
                if (s && s.name == "T_Icon_" + toyPrefabName) { toy.sprite = s; toy.enabled = true; break; }
            bool hasMood = moodIndex >= 0 && moodIndex < moodIcons.Length;
            mood.enabled = moodBack.enabled = hasMood;
            if (hasMood) { mood.sprite = moodIcons[moodIndex]; moodBack.color = Palette.Moods[moodIndex]; }
            for (int i = 0; i < pips.Length; i++)
            {
                pips[i].gameObject.SetActive(i < rounds);
                pips[i].color = i < round - 1 ? Palette.Accent : i == round - 1 ? Color.white : new Color(1, 1, 1, 0.25f);
            }
            popT = 0f;
            Sfx.Play("sfx_jingle", null, 0.6f);
        }

        public void SetPlayer(int i, bool present, int score, bool done)
        {
            if (i < 0 || i >= hats.Length) return;
            hats[i].transform.parent.gameObject.SetActive(present);
            scores[i].text = score.ToString();
            checks[i].enabled = done;
        }

        public void Flash(string text)
        {
            flash.text = text;
            flashT = 0f;
        }

        void Update()
        {
            clock += Time.deltaTime;
            // The toy bobs and tilts like it's showing off; pops in with an overshoot on a new order.
            popT = Mathf.Min(1f, popT + Time.deltaTime / 0.35f);
            float pop = BackOut(popT);
            toyRt.localScale = Vector3.one * pop * (1f + 0.03f * Mathf.Sin(clock * 3f));
            toyRt.localRotation = Quaternion.Euler(0, 0, 4f * Mathf.Sin(clock * 1.7f));
            toyRt.anchoredPosition = new Vector2(toyRt.anchoredPosition.x, 30f + 8f * Mathf.Sin(clock * 2.3f));

            if (flashT < 1f)
            {
                flashT = Mathf.Min(1f, flashT + Time.deltaTime / 0.9f);
                flash.rectTransform.localScale = Vector3.one * (0.6f + 0.6f * BackOut(Mathf.Min(1f, flashT * 3f)));
                var c = flash.color; c.a = 1f - Mathf.Clamp01((flashT - 0.6f) / 0.4f); flash.color = c;
            }
        }

        static float BackOut(float t) { const float s = 1.70158f; t -= 1f; return t * t * ((s + 1f) * t + s) + 1f; }
    }
}
