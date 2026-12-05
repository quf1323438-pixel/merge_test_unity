using UnityEngine;
using UnityEngine.EventSystems;

public class CardDrop : MonoBehaviour, IDropHandler
{
    [SerializeField]
    private HandManager handManager;

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || eventData.pointerDrag == null)
        {
            return;
        }

        CardDrag drag = eventData.pointerDrag.GetComponent<CardDrag>();
        if (drag == null || !drag.IsDragging)
        {
            return;
        }

        CardView view = eventData.pointerDrag.GetComponent<CardView>();
        if (view != null)
        {
            CardTarget target = null;
            GameObject hit = eventData.pointerCurrentRaycast.gameObject;
            if (hit != null) target = hit.GetComponentInParent<CardTarget>();
            handManager.UseCard(view, target);
        }
    }
}
