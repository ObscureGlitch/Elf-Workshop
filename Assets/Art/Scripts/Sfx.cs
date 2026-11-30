using System.Collections.Generic;
using UnityEngine;

namespace ElfWorkshop
{
    // One-line sound effects. Clips live in Assets/Art/Audio/Resources (made by Tools/make_sfx.py).
    //   Sfx.Play("sfx_crinkle", sheet.position);   // 3D, at a spot in the world
    //   Sfx.Play("sfx_score_ding");                // 2D, UI and stingers
    // Pooled AudioSources: no allocations per play (WebGL GC hitches). Each play gets a small random pitch.
    public static class Sfx
    {
        const int Voices = 16;
        static readonly Dictionary<string, AudioClip> clips = new();
        static AudioSource[] pool;
        static int next;

        public static void Play(string name, Vector3? at = null, float volume = 1f, float pitchJitter = 0.08f, float pitch = 1f)
        {
            if (!clips.TryGetValue(name, out var clip)) clips[name] = clip = Resources.Load<AudioClip>(name);
            if (!clip) { Debug.LogWarning($"Sfx: no clip named {name}"); return; }

            var src = Voice();
            src.clip = clip;
            src.volume = volume * GameSettings.Current.sfx; // Settings > Audio > Effects
            src.pitch = pitch * (1f + Random.Range(-pitchJitter, pitchJitter));
            src.spatialBlend = at.HasValue ? 0.8f : 0f;   // mostly 3D, still audible from across the workshop
            if (at.HasValue) src.transform.position = at.Value;
            src.Play();
        }

        // Round-robin, preferring a voice that's free; steals the oldest when all 16 are busy.
        static AudioSource Voice()
        {
            if (pool == null || !pool[0])
            {
                var root = new GameObject("Sfx Pool");
                Object.DontDestroyOnLoad(root);
                pool = new AudioSource[Voices];
                for (int i = 0; i < Voices; i++)
                {
                    var v = new GameObject("Voice " + i);
                    v.transform.SetParent(root.transform, false);
                    pool[i] = v.AddComponent<AudioSource>();
                    pool[i].playOnAwake = false;
                    pool[i].minDistance = 2f;
                }
            }
            for (int i = 0; i < Voices; i++)
            {
                var s = pool[(next + i) % Voices];
                if (!s.isPlaying) { next = (next + i + 1) % Voices; return s; }
            }
            var oldest = pool[next];
            next = (next + 1) % Voices;
            return oldest;
        }
    }
}
