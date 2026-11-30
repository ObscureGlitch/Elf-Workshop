using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // Shows which settings tab is open (UI_Settings "tabs" row): the clicked tab wears the felt-green pill with a
    // cream label, the others cream with ink. Listens to the tabs' own clicks; SettingsScreen keeps the logic.
    public class TabGroup : MonoBehaviour
    {
        [SerializeField] Button[] tabs;
        [SerializeField] Sprite idle, active;
        [SerializeField] SpriteState idleStates, activeStates;
        [SerializeField] Color idleText, activeText;

        void Awake()
        {
            for (int i = 0; i < tabs.Length; i++) { int k = i; tabs[i].onClick.AddListener(() => Select(k)); }
            Select(0);
        }

        public void Select(int k)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                bool on = i == k;
                ((Image)tabs[i].targetGraphic).sprite = on ? active : idle;
                tabs[i].spriteState = on ? activeStates : idleStates;
                var label = tabs[i].GetComponentInChildren<TMP_Text>(true);
                if (label) label.color = on ? activeText : idleText;
            }
        }
    }
}
