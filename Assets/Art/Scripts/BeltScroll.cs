using UnityEngine;

namespace ElfWorkshop
{
    // On Conveyor/Belt Surface: slides the belt texture so the belt looks like it moves.
    // Game Dev sets speed (m/s) to match the gifts riding it; 0 = stopped (e.g. while the belt is broken).
    public class BeltScroll : MonoBehaviour
    {
        public float speed = 0.6f;
        Material mat;
        float offset;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        void Awake() => mat = GetComponent<Renderer>().material;   // own instance so belts can run at different speeds

        void Update()
        {
            offset = (offset - speed * Time.deltaTime) % 1f;      // texture tiles once per metre
            mat.SetTextureOffset(BaseMap, new Vector2(0f, offset));
        }
    }
}
