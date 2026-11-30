using TMPro;
using UnityEngine;

namespace ElfWorkshop
{
    // Lives on the UI_HUD prefab root and holds the HUD's own parts, so gameplay prefabs never reference
    // into the HUD from the scene (no cross-prefab links, no scene overrides). NightFlow and EventDirector
    // read it once at Awake via FindAnyObjectByType<HudRefs>().
    public class HudRefs : MonoBehaviour
    {
        public TMP_Text roundText, timerText, scoresText, bannerText, scoreText, detailText, hintText, crosshairLabel;
        public GameObject crosshairRing, crosshairPrompt;
        public StarsView starsView;
        public InventoryStrip inventory;
        public QuotaBar quotaBar;
        public GameObject titleMenu, shopUI, cancelledUI;
        public GearsPanel gears;
        public RewirePanel rewire;
    }
}
