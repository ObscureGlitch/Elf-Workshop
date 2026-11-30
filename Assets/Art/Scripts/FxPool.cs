using System.Collections.Generic;
using UnityEngine;

namespace ElfWorkshop
{
    // Shared pooled particle FX (prefabs in Assets/Art/Resources/FX, built by AgentScripts/ParticleUiBuild.cs).
    //   FxPool.Play("FX_Coin", pos);        one-shot bursts return to the pool by themselves when done
    //   var s = FxPool.Play("FX_Snow", pos); FxPool.Stop(s);   looping effects: stop them yourself
    //   FxPool.StopAll();                    e.g. when a round or screen ends
    // Up to Cap copies per effect; when all are busy the oldest is restarted. No per-call allocations after warm-up.
    public static class FxPool
    {
        const int Cap = 6;
        static readonly Dictionary<string, List<ParticleSystem>> pools = new Dictionary<string, List<ParticleSystem>>();
        static Transform root;

        public static ParticleSystem Play(string name, Vector3 pos) => Play(name, pos, Quaternion.identity);

        public static ParticleSystem Play(string name, Vector3 pos, Quaternion rot)
        {
            var ps = Get(name);
            if (!ps) return null;
            ps.transform.SetPositionAndRotation(pos, rot);
            ps.Clear(true);
            ps.Play(true);
            return ps;
        }

        public static void Stop(ParticleSystem ps)
        {
            if (ps) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting); // let live particles finish, no pop
        }

        public static void StopAll()
        {
            foreach (var list in pools.Values)
                foreach (var ps in list) if (ps) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        static ParticleSystem Get(string name)
        {
            if (!root) // first use, or the old root went with a scene change
            {
                pools.Clear();
                root = new GameObject("FxPool").transform;
                Object.DontDestroyOnLoad(root.gameObject);
            }
            if (!pools.TryGetValue(name, out var list)) pools[name] = list = new List<ParticleSystem>(Cap);

            for (int i = 0; i < list.Count; i++)
                if (list[i] && !list[i].IsAlive(true)) return list[i];

            if (list.Count < Cap)
            {
                var prefab = Resources.Load<ParticleSystem>("FX/" + name);
                if (!prefab) { Debug.LogWarning($"FxPool: no Resources/FX/{name}"); return null; }
                var ps = Object.Instantiate(prefab, root);
                FxQuality.Scale(ps);   // the one Effects quality setting (VFX.md)
                list.Add(ps);
                return ps;
            }

            var oldest = list[0]; // all busy: recycle the oldest and move it to the back
            list.RemoveAt(0); list.Add(oldest);
            return oldest;
        }
    }
}
