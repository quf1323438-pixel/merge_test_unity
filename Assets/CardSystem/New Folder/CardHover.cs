using UnityEngine;
using UnityEngine.EventSystems;

// Unity가 마우스의 진입과 이탈을 알려주도록 인터페이스를 붙인다.
public class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField]
    private RectTransform visual;

    [SerializeField]
    private Canvas visualCanvas;

    [SerializeField]
    private float hoverHeight = 130f;

    [SerializeField]
    private float hoverScale = 1.5f;

    private bool isHovered;
    private bool isDragging;

    private void Update()
    {
        Vector3 position = Vector3.zero;
        Vector3 scale = Vector3.one;
        Quaternion rotation = Quaternion.identity;

        if (isDragging)
        {
            scale = Vector3.one * hoverScale;
            rotation = Quaternion.Inverse(transform.localRotation);
        }
        else if (isHovered)
        {
            // 부모 카드의 기울기와 반대로 돌려 이미지를 똑바로 세운다.
            rotation = Quaternion.Inverse(transform.localRotation);
            scale = Vector3.one * hoverScale;

            // 부모가 기울어져 있어도 화면 위쪽으로 올라가도록 변환한다.
            position = rotation * new Vector3(0f, hoverHeight, 0f);
        }

        visual.localPosition = Vector3.MoveTowards(
            visual.localPosition,
            position,
            1600f * Time.deltaTime
        );

        visual.localScale = Vector3.MoveTowards(
            visual.localScale,
            scale,
            5f * Time.deltaTime
        );

        visual.localRotation = Quaternion.RotateTowards(
            visual.localRotation,
            rotation,
            360f * Time.deltaTime
        );
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isDragging)
        {
            return;
        }

        isHovered = true;

        // 이 카드의 그림만 다른 카드들보다 앞에 표시한다.
        visualCanvas.overrideSorting = true;
        visualCanvas.sortingOrder = 100;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isDragging)
        {
            return;
        }

        isHovered = false;
        visualCanvas.overrideSorting = false;
    }

    public void SetDragging(bool dragging)
    {
        isDragging = dragging;
        isHovered = false;
        visualCanvas.overrideSorting = dragging;
        visualCanvas.sortingOrder = 100;

        if (dragging)
        {
            // 보이던 그림의 위치를 유지하면서 카드 본체가 마우스를 따라가게 한다.
            transform.position = visual.position;
            transform.localRotation = Quaternion.identity;
            visual.localPosition = Vector3.zero;
            visual.localRotation = Quaternion.identity;
        }
    }
}
