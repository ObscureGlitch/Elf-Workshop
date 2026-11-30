using UnityEngine;

namespace ElfWorkshop
{
    // Round clocks and soft-fail payouts (vault/Design/Spec-Rounds-M1.md, sections 3 and 5). Starting values, tune in playtests.
    [CreateAssetMenu(menuName = "Elf Workshop/Round Tuning")]
    public class RoundTuning : ScriptableObject
    {
        [Header("Stage par / grace (s)")]
        public float HuntBase = 30f, HuntPerPart = 7f, HuntGrace = 10f;
        public float BuildPar = 10f, BuildGrace = 5f;
        public float WrapPar = 30f, WrapGrace = 10f;
        public float SendPar = 5f;
        [Header("Round cap and payouts")]
        public float CapExtra = 30f;          // cap = round par + grace + this
        public float LateFloor = 0.5f;        // late payout falls linearly 1 -> this, from par+grace to the cap
        public float CapPayout = 0.25f;       // auto-sent at the cap or by the closing bell
        public float UnfixedEmergency = 0.5f; // the 30 s emergency countdown ran out
        public float PayoutFloor = 0.25f;     // combined multipliers never go below this
        public float ClosingBell = 60f;       // online: after the first elf sends round 5
        [Header("Emergencies (s)")]
        public float EmergencyWrapMin = 8f, EmergencyWrapMax = 14f, EmergencyHuntAt = 40f;

        public float Par(NightFlow.Stage s, int parts) => s switch
        {
            NightFlow.Stage.Hunt => HuntBase + HuntPerPart * parts,
            NightFlow.Stage.Build => BuildPar,
            NightFlow.Stage.Wrap => WrapPar,
            _ => SendPar,
        };
        public float Grace(NightFlow.Stage s) => s switch
        {
            NightFlow.Stage.Hunt => HuntGrace,
            NightFlow.Stage.Build => BuildGrace,
            NightFlow.Stage.Wrap => WrapGrace,
            _ => 0f,
        };
        public float RoundPar(int parts) => HuntBase + HuntPerPart * parts + BuildPar + WrapPar + SendPar;
        public float RoundGrace => HuntGrace + BuildGrace + WrapGrace;
        public float Cap(int parts) => RoundPar(parts) + RoundGrace + CapExtra;

        // Payout multiplier for a gift sent `elapsed` seconds into the round (Spec 5).
        public float Payout(float elapsed, int parts, bool autoSent, bool unfixed)
        {
            float late = RoundPar(parts) + RoundGrace, cap = Cap(parts);
            float m = autoSent ? CapPayout : elapsed <= late ? 1f : Mathf.Lerp(1f, LateFloor, (elapsed - late) / Mathf.Max(1f, cap - late));
            if (unfixed) m *= UnfixedEmergency;
            return Mathf.Max(PayoutFloor, m);
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD // run: unity command script eval --code "ScriptableObject.CreateInstance<ElfWorkshop.RoundTuning>().SelfCheck(); return 1;"
        // Spec 8, acceptance test 2 (numbers): 4-part toy, par+grace 128 s, cap 158 s.
        public void SelfCheck()
        {
            Check(Mathf.Approximately(RoundPar(4), 103f) && Mathf.Approximately(Cap(4), 158f), "round par / cap");
            Check(Mathf.Approximately(Payout(120f, 4, false, false), 1f), "in grace pays 1");
            Check(Mathf.Abs(Payout(148f, 4, false, false) - 0.667f) < 0.01f, "20 s late pays ~0.67");
            Check(Mathf.Approximately(Payout(158f, 4, true, false), 0.25f), "cap pays 0.25");
            Check(Mathf.Approximately(Payout(10f, 4, false, true), 0.5f), "unfixed halves");
            Check(Mathf.Approximately(Payout(158f, 4, true, true), 0.25f), "floor 0.25");
        }
        static void Check(bool ok, string what) { if (!ok) throw new System.InvalidOperationException("RoundTuning self-check failed: " + what); }
#endif
    }
}
