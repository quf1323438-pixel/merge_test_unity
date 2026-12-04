using UnityEngine;
using UnityEngine.EventSystems;

public class CardDrag : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform cardRect;
    private RectTransform parentRect;
    private CardMovement movement;
    private CardHover hover;
    private CanvasGroup canvasGroup;
    private Vector2 pointerOffset;
    private HandManager handManager;

    public bool IsDragging { get; private set; }

    public void Initialize(HandManager manager)
    {
        handManager = manager;
    }

    private void Awake()
    {
        cardRect = GetComponent<RectTransform>();
        movement = GetComponent<CardMovement>();
        hover = GetComponent<CardHover>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    public void OnPointerDown(PointerEventData eventData) //오브젝트 위에서 마우스 클릭 이벤트
    {
        // 마우스로 누른 시점의 카드 부모를 기억한다.
        parentRect = transform.parent.GetComponent<RectTransform>();
    }

    public void OnBeginDrag(PointerEventData eventData) //클릭한 상태, 일정거리 이상 드래그 발생
    {
        if (eventData.button != PointerEventData.InputButton.Left || !handManager.CanUseCards())
        {
            return;
        }

        Vector2 pointerPosition;

        // 화면 기준 마우스 위치를 특정 UI의 로컬 위치로 바꿔주는 메서드 RectTransformUtility
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect, eventData.pressPosition, eventData.pressEventCamera, out pointerPosition))
        {
            return;
        }

        IsDragging = true;
        movement.enabled = false;
        hover.SetDragging(true);

        // 그림에 가려진 CardDrop도 마우스로 감지할 수 있게 한다.
        canvasGroup.blocksRaycasts = false;

        pointerOffset = (Vector2)cardRect.localPosition - pointerPosition;
    }

    // 드래그가 유지될 떄
    public void OnDrag(PointerEventData eventData)
    {
        if (!IsDragging)
        {
            return;
        }

        Vector2 pointerPosition;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect, eventData.position, eventData.pressEventCamera, out pointerPosition))
        {
            cardRect.localPosition = new Vector3(
                pointerPosition.x + pointerOffset.x,
                pointerPosition.y + pointerOffset.y,
                0f
            );
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        FinishDrag();
    }

    private void FinishDrag()
    {
        if (!IsDragging)
        {
            return;
        }

        IsDragging = false;
        canvasGroup.blocksRaycasts = true;
        hover.SetDragging(false);

        // 이동을 다시 켜면 CardMovement가 기억한 손패 위치로 돌아간다.
        movement.enabled = true;
    }

    private void OnDisable()
    {
        FinishDrag();
    }
}
