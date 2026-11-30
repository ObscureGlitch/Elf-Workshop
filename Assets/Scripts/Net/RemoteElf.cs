using UnityEngine;

namespace ElfWorkshop
{
    // Another player's elf: glides toward the latest pose, wears a name tag in its hat colour, plays sent arm gestures.
    public class RemoteElf : MonoBehaviour
    {
        const float Smooth = 12f; // per second; poses arrive at ~15 Hz, this hides the steps
        public const byte Fixing = 1, Carrying = 2, Use = 4; // pose flags (Use: holding E, for the co-op jobs)

        Vector3 targetPos;
        float targetYaw, smoothYaw, walkPhase;
        Vector3 smoothPos;
        TextMesh tag;
        string label;
        ElfGesture gestures;
        byte lastEmote;
        public float LastHeard { get; private set; }
        public int Seat { get; private set; }
        public Vector3 Feet => targetPos;            // latest reported position, not the smoothed one
        public bool UseHeld { get; private set; }

        public static RemoteElf Spawn(GameObject prefab, int player, Vector3 pos, float yaw)
        {
            var go = prefab ? Instantiate(prefab) : GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = $"RemoteElf_P{player + 1}";
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false; // don't block aim rays or shove the local elf
            var r = go.AddComponent<RemoteElf>();
            r.Seat = player;
            r.MakeTag(player);
            r.gestures = go.AddComponent<ElfGesture>();
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            r.smoothPos = pos;
            r.smoothYaw = yaw;
            r.SetPose(pos, yaw, 0, 0);
            return r;
        }

        void MakeTag(int player)
        {
            var t = new GameObject("NameTag").AddComponent<TextMesh>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.GetComponent<MeshRenderer>().sharedMaterial = t.font.material;
            t.text = $"Elf {player + 1}";
            t.color = Palette.Players[player % Palette.Players.Length];
            t.anchor = TextAnchor.MiddleCenter;
            t.alignment = TextAlignment.Center;
            t.characterSize = 0.05f;
            t.fontSize = 48;
            t.fontStyle = FontStyle.Bold;
            t.richText = true;
            tag = t;
            label = t.text;
            t.transform.SetParent(transform, false);
            t.transform.localPosition = Vector3.up * 1.7f;
        }

        int lastFlags = -1; // rebuild the name tag only when fixing/carrying changes

        public void SetPose(Vector3 pos, float yaw, byte flags, byte emote)
        {
            if (tag && flags != lastFlags) tag.text = label + ((flags & Fixing) != 0 ? "\n<size=36>fixing!</size>" : "");
            if (gestures) gestures.Carrying = (flags & Carrying) != 0;
            UseHeld = (flags & Use) != 0;
            if (emote != lastEmote && emote != 0 && gestures) gestures.Play(emote); // a new gesture started over there
            lastEmote = emote;
            lastFlags = flags;
            targetPos = pos;
            targetYaw = yaw;
            LastHeard = Time.unscaledTime;
        }

        void Update()
        {
            float k = 1f - Mathf.Exp(-Smooth * Time.deltaTime);
            var before = smoothPos;
            smoothPos = Vector3.Lerp(smoothPos, targetPos, k);
            smoothYaw = Mathf.LerpAngle(smoothYaw, targetYaw, k);
            // Static models (no rig): a little walk bob and a lean into the movement so they read as alive.
            var vel = Time.deltaTime > 0f ? (smoothPos - before) / Time.deltaTime : Vector3.zero;
            vel.y = 0f;
            float walk = Mathf.Clamp01(vel.magnitude / 3.5f);
            walkPhase += Time.deltaTime * 14f * walk;
            transform.position = smoothPos + Vector3.up * (Mathf.Abs(Mathf.Sin(walkPhase)) * 0.03f * walk);
            var lean = Quaternion.AngleAxis(6f * walk, Vector3.Cross(Vector3.up, vel.sqrMagnitude > 1e-4f ? vel.normalized : Vector3.forward));
            transform.rotation = lean * Quaternion.Euler(0f, smoothYaw, 0f);
            var cam = Camera.main ? Camera.main : null;
            if (!cam) foreach (var c in Camera.allCameras) if (c.enabled) { cam = c; break; }
            if (cam && tag) tag.transform.rotation = Quaternion.LookRotation(tag.transform.position - cam.transform.position);
        }
    }
}
