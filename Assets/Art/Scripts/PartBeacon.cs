using UnityEngine;

namespace ElfWorkshop
{
    // "Pick me up" marker on FX_PartBeam (user: the gold beam looked like the parts). Icy cyan-white, a colour no toy
    // part uses: a tall pulsing column, a glowing ring on the floor, and a bobbing bubble showing THAT part's icon.
    // Builds its pieces at runtime on the existing prefab (no prefab edit needed); reuses the prefab's Beam material.
    //   var b = Instantiate(partBeam, ...);  b.GetComponent<PartBeacon>()?.SetIcon(partSprite);   // T_Part_<Toy>_<Part>
    // Art: Assets/Art/Resources/FX/T_BeaconRing.png, T_BeaconBubble.png (loaded as Texture2D, so import type doesn't matter).
    public class PartBeacon : MonoBehaviour
    {
        static readonly Color Ice = new Color(0.55f, 0.95f, 1f);
        static Sprite ringSprite, bubbleSprite;

        [SerializeField] float height = 3.3f;     // up to the ceiling: readable across a room
        [SerializeField] float iconHeight = 1.35f;

        Transform beam, core, ring, bubble;
        Renderer beamR, coreR;
        SpriteRenderer icon;
        MaterialPropertyBlock mpb;
        float seed;

        static Sprite Load(string name)
        {
            var t = Resources.Load<Texture2D>("FX/" + name);
            return t ? Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width) : null;   // 1 world unit wide
        }

        void Awake()
        {
            seed = Random.value * 10f;
            if (!ringSprite) ringSprite = Load("T_BeaconRing");
            if (!bubbleSprite) bubbleSprite = Load("T_BeaconBubble");
            mpb = new MaterialPropertyBlock();

            beam = transform.Find("Beam");
            if (beam)
            {
                beam.localPosition = new Vector3(0, height / 2, 0);
                beam.localScale = new Vector3(0.34f, height / 2, 0.34f);   // soft outer glow
                var mat = beam.GetComponent<Renderer>().sharedMaterial;
                core = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;   // bright thin core
                Destroy(core.GetComponent<Collider>());
                core.name = "Core";
                core.SetParent(transform, false);
                core.localPosition = beam.localPosition;
                core.localScale = new Vector3(0.09f, height / 2, 0.09f);
                var cr = core.GetComponent<Renderer>();
                beamR = beam.GetComponent<Renderer>(); coreR = cr;
                cr.sharedMaterial = mat; cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; cr.receiveShadows = false;
            }
            var sparkles = GetComponentInChildren<ParticleSystem>();
            if (sparkles)
            {
                var main = sparkles.main;
                main.startColor = new ParticleSystem.MinMaxGradient(Color.white, Ice);
            }

            ring = MakeSprite("Ring", ringSprite, 30).transform;
            ring.localPosition = new Vector3(0, 0.02f, 0);
            ring.localRotation = Quaternion.Euler(90, 0, 0);
            ring.localScale = Vector3.one * 1.1f;

            bubble = MakeSprite("Bubble", bubbleSprite, 31).transform;
            bubble.localScale = Vector3.one * 0.5f;
            icon = MakeSprite("Icon", null, 32);
            icon.transform.SetParent(bubble, false);
            icon.transform.localPosition = new Vector3(0, 0, -0.01f);
            icon.transform.localScale = Vector3.one * 0.78f;
        }

        SpriteRenderer MakeSprite(string n, Sprite s, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingOrder = order;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return sr;
        }

        // Part pictures are 1 px = 1 unit by default; normalise to fit the bubble whatever their import size.
        public void SetIcon(Sprite s)
        {
            if (!icon) return;
            icon.sprite = s;
            if (s) icon.transform.localScale = Vector3.one * (0.78f / Mathf.Max(s.bounds.size.x, s.bounds.size.y));
        }

        void LateUpdate()
        {
            float t = Time.time + seed;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4f);
            if (beamR)
            {
                mpb.SetColor("_BaseColor", new Color(Ice.r, Ice.g, Ice.b, 0.18f + 0.14f * pulse));
                mpb.SetColor("_EmissionColor", Ice * (0.9f + 0.6f * pulse));
                beamR.SetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.55f + 0.3f * pulse));
                mpb.SetColor("_EmissionColor", Color.white * (1.6f + 1f * pulse));
                coreR.SetPropertyBlock(mpb);
            }
            ring.localScale = Vector3.one * (0.95f + 0.2f * pulse);
            ring.Rotate(0, 0, 40f * Time.deltaTime, Space.Self);
            bubble.localPosition = new Vector3(0, iconHeight + Mathf.Sin(t * 2.6f) * 0.08f, 0);
            var cam = Camera.main;
            if (cam) bubble.rotation = Quaternion.LookRotation(bubble.position - cam.transform.position, Vector3.up);   // always faces the player
        }
    }
}
