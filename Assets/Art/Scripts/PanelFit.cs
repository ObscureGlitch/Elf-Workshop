using UnityEngine;
using UnityEngine.UI;

namespace ElfWorkshop
{
    // Settings card hugs its rows (Game art, PR #10 review): the panel's height is the fixed chrome (padding, header,
    // tabs, footer, the keep-settings strip when shown) plus exactly the active rows. Counted directly, because the
    // rows' 64/56 px minimums don't show up as the content's preferred size, so a ContentSizeFitter undershoots.
    // Only writes sizes when the row count or chrome changes.
    public class PanelFit : MonoBehaviour
    {
        [SerializeField] RectTransform content;
        [SerializeField] float row = 56f;

        RectTransform panel;
        VerticalLayoutGroup panelLayout, contentLayout;
        LayoutElement contentSize;
        float lastHeight = -1f;

        void Awake()
        {
            panel = (RectTransform)transform;
            panelLayout = GetComponent<VerticalLayoutGroup>();
            contentLayout = content.GetComponent<VerticalLayoutGroup>();
            contentSize = content.GetComponent<LayoutElement>();
        }

        void LateUpdate()
        {
            int rows = 0;
            for (int i = 0; i < content.childCount; i++) if (content.GetChild(i).gameObject.activeSelf) rows++;
            float body = rows == 0 ? 0f : rows * row + (rows - 1) * contentLayout.spacing;

            float chrome = panelLayout.padding.top + panelLayout.padding.bottom;
            int shown = 0;
            for (int i = 0; i < panel.childCount; i++)
            {
                var c = panel.GetChild(i);
                if (!c.gameObject.activeSelf) continue;
                shown++;
                if (c == content) continue;
                var le = c.GetComponent<LayoutElement>();
                chrome += le && le.preferredHeight > 0 ? le.preferredHeight : ((RectTransform)c).rect.height;
            }
            chrome += Mathf.Max(0, shown - 1) * panelLayout.spacing;

            float h = chrome + body;
            if (Mathf.Approximately(h, lastHeight)) return;
            lastHeight = h;
            contentSize.preferredHeight = body; contentSize.minHeight = body;
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, h);
        }
    }
}
