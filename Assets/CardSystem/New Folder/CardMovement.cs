using UnityEngine;

public class CardMovement : MonoBehaviour
{
    [SerializeField]
    private float moveSpeed = 7200f; //카드의 이동 속도

    [SerializeField]
    private float rotateSpeed = 180f;

    private Vector3 targetPosition;
    private Quaternion targetRotation;

    private void Awake()
    {
        targetPosition = transform.localPosition;
        targetRotation = transform.localRotation;
    }

    private void Update()
    {
        // 매 프레임 목표 위치를 향해 조금씩 이동한다.
        transform.localPosition = Vector3.MoveTowards(
            transform.localPosition,
            targetPosition,
            moveSpeed * Time.deltaTime
        );

        transform.localRotation = Quaternion.RotateTowards(
            transform.localRotation,
            targetRotation,
            rotateSpeed * Time.deltaTime
        );
    }

    public void MoveTo(Vector3 position, float angle)
    {
        targetPosition = position;
        targetRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
