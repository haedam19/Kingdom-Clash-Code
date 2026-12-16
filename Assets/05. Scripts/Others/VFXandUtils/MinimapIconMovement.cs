using UnityEngine;

public class MinimapIconMovement : MonoBehaviour
{
    private Vector3 offset;

    void Start()
    {
        // 부모 오브젝트가 존재하는지 확인
        if (transform.parent != null)
        {
            // 부모 오브젝트와의 초기 오프셋 계산
            offset = transform.position - transform.parent.position;
        }
    }

    void Update()
    {
        // 부모 오브젝트가 존재할 경우에만 위치 업데이트
        if (transform.parent != null)
        {
            transform.position = transform.parent.position + offset;
        }
    }
}
