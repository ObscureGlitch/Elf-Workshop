using System.Collections.Generic;
using UnityEngine;

namespace ElfWorkshop
{
    // One-line sound effects. Clips live in Assets/Art/Audio/Resources (made by Tools/make_sfx.py).
    //   Sfx.Play("sfx_crinkle", sheet.position);   // 3D, at a spot in the world
    //   Sfx.Play("sfx_score_ding");                // 2D, UI and stingers
    // Each play gets a small random pitch so repeated sounds don't machine-gun.
    public static class Sfx
    {
        static readonly Dictionary<string, AudioClip> clips = new();

        public static void Play(string name, Vector3? at = null, float volume = 1f, float pitchJitter = 0.08f)
        {
            if (!clips.TryGetValue(name, out var clip)) clips[name] = clip = Resources.Load<AudioClip>(name);
            if (!clip) { Debug.LogWarning($"Sfx: no clip named {name}"); return; }

            var go = new GameObject(name);
            var src = go.AddComponent<AudioSource>();
            src.clip = clip;
            src.volume = volume;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            if (at.HasValue)
            {
                go.transform.position = at.Value;
                src.spatialBlend = 0.8f;   // mostly 3D, still audible from across the workshop
                src.minDistance = 2f;
            }
            src.Play();
            Object.Destroy(go, clip.length / src.pitch + 0.1f);
        }
    }
}
