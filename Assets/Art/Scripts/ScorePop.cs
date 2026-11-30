using System.Collections;
using TMPro;
using UnityEngine;

namespace ElfWorkshop
{
    // Visual only: makes Game Dev's score text pop when GiftJudge.Judged fires. No scoring logic here.
    // Count-up with a back-out pop, confetti at the gift, and a gold flash on a great wrap (ART_DIRECTION.md §6).
    public class ScorePop : MonoBehaviour
    {
        [SerializeField] GiftJudge judge;
        [SerializeField] TMP_Text text;
        [SerializeField] ParticleSystem confettiPrefab;   // Assets/Art/Prefabs/FX_Confetti
        [SerializeField] float countUpSeconds = 0.6f;
        [SerializeField] float popSeconds = 0.35f;

        static readonly int GreatScore = Mathf.RoundToInt(ScoreCalculator.MaxScore * 0.8f);
        const float BadIntegrity = 0.5f;   // under half the paper left after the test: burst

        Color baseColor;
        Vector3 baseScale;
        Coroutine running;

        void Awake()
        {
            baseColor = text.color;
            baseScale = text.rectTransform.localScale;
        }

        void OnEnable()
        {
            if (!judge) judge = FindAnyObjectByType<GiftJudge>(FindObjectsInactive.Include); // lives in the Gameplay prefab
            judge.Judged += OnJudged;
        }
        void OnDisable() => judge.Judged -= OnJudged;

        // Drumroll: the text wobbles while the gift is being shaken.
        void Update()
        {
            if (running != null) return;
            float z = judge.Judging ? Mathf.Sin(Time.time * 30f) * 6f : 0f;
            text.rectTransform.localRotation = Quaternion.Euler(0, 0, z);
        }

        void OnJudged(GiftResult result, int score)
        {
            if (running != null) StopCoroutine(running);
            bool great = score >= GreatScore;
            Sfx.Play(great ? "sfx_score_great" : "sfx_score_ding");
            var gift = judge.Toy ? judge.Toy.transform.position : judge.transform.position;
            if (result.integrity < BadIntegrity) Juice.Burst(gift);      // a bad wrap falls apart, cartoon style
            Juice.Coins(gift + Vector3.up * 0.15f, score / 40);           // up to ~25 coins at a full 1000
            running = StartCoroutine(Pop(score, great));
        }

        IEnumerator Pop(int score, bool great)
        {
            var rt = text.rectTransform;
            rt.localRotation = Quaternion.identity;
            text.color = baseColor;

            if (confettiPrefab && Juice.ScoreFx)
            {
                var fx = Instantiate(confettiPrefab, judge.transform.position + Vector3.up * 0.5f, Quaternion.identity);
                if (great) fx.emission.SetBurst(0, new ParticleSystem.Burst(0f, 120)); // twice the normal burst (prefab max 200)
                fx.Play();
                Destroy(fx.gameObject, 3f);
            }

            float total = Mathf.Max(countUpSeconds, popSeconds);
            for (float t = 0; t < total; t += Time.deltaTime)
            {
                text.text = Mathf.RoundToInt(score * EaseOutCubic(Mathf.Clamp01(t / countUpSeconds))).ToString();
                rt.localScale = baseScale * BackOut(Mathf.Clamp01(t / popSeconds));
                yield return null;
            }
            text.text = score.ToString();
            rt.localScale = baseScale;

            if (great)
            {
                // Gold only means "good" (ART_DIRECTION.md §3): three flashes at under 3 per second
                // (0.34 s each), then the number stays gold. Reduce motion skips the flashing.
                for (int i = 0; i < 3 && !Juice.ReduceMotion; i++)
                {
                    text.color = Palette.Accent; rt.localScale = baseScale * 1.15f;
                    yield return new WaitForSeconds(0.17f);
                    text.color = Palette.Highlight; rt.localScale = baseScale;
                    yield return new WaitForSeconds(0.17f);
                }
                text.color = Palette.Accent;
            }
            running = null;
        }

        static float EaseOutCubic(float t) => 1f - Mathf.Pow(1f - t, 3f);

        // Overshoots to about 1.1 and settles at 1.
        static float BackOut(float t)
        {
            const float s = 1.70158f;
            t -= 1f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }
    }
}
