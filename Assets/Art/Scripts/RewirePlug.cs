using UnityEngine;
using UnityEngine.EventSystems;

namespace ElfWorkshop
{
    // Drag handle on each plug (added at runtime by RewirePanel).
    public class RewirePlug : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        internal RewirePanel panel;
        internal int index;
        public void OnBeginDrag(PointerEventData e) => panel.BeginDrag(index);
        public void OnDrag(PointerEventData e) => panel.Drag(index, e);
        public void OnEndDrag(PointerEventData e) => panel.EndDrag(index);
    }
}
