using UnityEngine;

namespace ElfWorkshop
{
    // The one Effects quality setting (vault/Design/VFX.md): scales every pooled effect, FxPool's and Juice's.
    //   FxQuality.Current = FxQuality.Level.High;   // settings menu; saved in PlayerPrefs
    //   FxQuality.Scale(ps);                         // once, when a pooled copy is created
    // shortcut: a change applies to copies created after it; FxPool.StopAll + a new scene recreates them. Upgrade if the
    // settings menu needs a live preview.
    public static class FxQuality
    {
        public enum Level { Low, Medium, High }

        const string Key = "fx.quality";
        static int level = -1;

        public static Level Current
        {
            get { if (level < 0) level = Mathf.Clamp(PlayerPrefs.GetInt(Key, (int)Level.Medium), 0, 2); return (Level)level; }
            set { level = (int)value; PlayerPrefs.SetInt(Key, level); PlayerPrefs.Save(); }
        }

        // Low = the jam's WebGL limits, Medium = the tuned default, High = denser.
        static readonly float[] Mult = { 0.5f, 1f, 1.5f };
        static readonly int[] PerEffect = { 300, 600, 1000 };

        public static float Emission => Mult[(int)Current];

        // Live-particle cap for one effect copy.
        public static int Cap(int mediumMax) => Mathf.Clamp(Mathf.CeilToInt(mediumMax * Emission), 1, PerEffect[(int)Current]);

        // Particles for one Emit() call; never rounds a requested burst down to nothing.
        public static int Count(int mediumCount) => mediumCount <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(mediumCount * Emission));

        // Scales a freshly created pooled copy: its cap, its rate and its bursts. Allocates once per copy, never per frame.
        public static void Scale(ParticleSystem ps)
        {
            if (!ps) return;
            float m = Emission;
            var main = ps.main;
            main.maxParticles = Cap(main.maxParticles);
            var emission = ps.emission;
            emission.rateOverTimeMultiplier *= m;
            emission.rateOverDistanceMultiplier *= m;
            var bursts = new ParticleSystem.Burst[emission.burstCount];
            emission.GetBursts(bursts);
            for (int i = 0; i < bursts.Length; i++)
            {
                var c = bursts[i].count;   // constant mode stores its value in constantMax
                c.constantMin *= m; c.constantMax *= m; c.curveMultiplier *= m;
                bursts[i].count = c;
            }
            emission.SetBursts(bursts);
        }
    }
}
