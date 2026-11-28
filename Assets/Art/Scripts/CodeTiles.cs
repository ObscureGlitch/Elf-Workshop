using TMPro;
using UnityEngine;

namespace ElfWorkshop
{
    // Shows the lobby join code as letters on gift-box tiles. Game Dev keeps writing UI_Lobby/CodeText as before;
    // this mirrors it onto the tiles (CodeText itself stays hidden). Each new letter pops in.
    public class CodeTiles : MonoBehaviour
    {
        [SerializeField] TMP_Text source;
        [SerializeField] TMP_Text[] letters;

        string shown = null;
        float pop = 1f;

        void LateUpdate()
        {
            if (source.text != shown)
            {
                shown = source.text;
                for (int i = 0; i < letters.Length; i++) letters[i].text = i < shown.Length ? shown[i].ToString() : "?";
                pop = 0f;
            }
            if (pop < 1f)
            {
                pop = Mathf.Min(1f, pop + Time.unscaledDeltaTime / 0.5f);
                for (int i = 0; i < letters.Length; i++)
                {
                    float x = Mathf.Clamp01(pop * 1.6f - i * 0.15f);
                    const float s = 1.70158f; float b = x - 1f; b = b * b * ((s + 1f) * b + s) + 1f;
                    letters[i].transform.parent.localScale = Vector3.one * b;
                }
            }
        }
    }
}
