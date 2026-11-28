using UnityEngine;
using UnityEngine.EventSystems;

namespace ElfWorkshop
{
    public class GearClick : MonoBehaviour, IPointerClickHandler
    {
        internal GearsPanel panel;
        internal int index;
        public void OnPointerClick(PointerEventData e) => panel.Hit(index);
    }
}
