using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public bool inCameraEvent = false; // 이벤트에서 카메라 제어 중이면 true; 아니면 false.

    [Header("World Bounds")]
    [SerializeField] private float worldMinX = -40f;
    [SerializeField] private float worldMaxX = 455f;
    [SerializeField] private float worldMinY = -190f;
    [SerializeField] private float worldMaxY = 200f;

    private Camera viewCamera;

    bool isFollowing = true;
    public bool IsFollowing
    {
        get { return isFollowing; }
    }

    private MinimapInteraction minimapInteraction;
    public bool IsDragScrolling
    {
        get { return minimapInteraction != null && minimapInteraction.IsLeftDragging; }
    }

    [Header("Follow Mode Config")]
    public Transform target;
    public Vector3 offset;
    [Range(1, 10)]
    public float smoothFactor;
    [HideInInspector]
    public Vector3 minValues, maxValues; // 카메라가 한 프레임 내에서 따라갈 수 있는 최소/최대 좌표 (매 프레임 갱신)

    [Header("Scroll Mode Config")]
    [SerializeField]
    [Range(1, 100)]
    float scrollSpeed;

    [Header("Camera Shake Config")]
    public float shakeDuration = 0.5f;
    public float shakeMagnitude = 0.1f;
    private float currentShakeTime = 0;
    private bool isShaking = false;

    // Z축을 고정할 값 (고정된 Z축 값)
    private float fixedZ;

    // 자동으로 min/max 값을 설정할 때 사용할 플래그
    public bool autoSetBounds = true;
    public Vector3 boundPadding = new Vector3(10, 10, 0); // 여유 공간 추가


    private void Awake()
    {
        viewCamera = GetComponent<Camera>();
        fixedZ = transform.position.z;
    }

    private void Start()
    {
        if (autoSetBounds)
        {
            SetCameraBounds();
        }
    }

    public void SetMinimapInteraction(MinimapInteraction interaction)
    {
        minimapInteraction = interaction;
    }

    private void FixedUpdate()
    {
        if (inCameraEvent)
            return;

        if (isFollowing)
            Follow();
        else if (Input.GetKey(KeyCode.Space))
            ImmediatelyMoveToTarget();
        else if (IsDragScrolling)
        {
            if (minimapInteraction.TryGetDragWorldPosition(out Vector3 worldPosition))
            {
                worldPosition.z = fixedZ;
                transform.position = ClampToWorldBounds(worldPosition);
            }
        }
        else
        {

            Vector3 cameraMovement = Vector3.zero;
            // Check mouse cursor's x position to move left or right
            if (Input.mousePosition.x >= 0 && Input.mousePosition.x <= 50)
                cameraMovement += Vector3.left;
            else if (Input.mousePosition.x >= Screen.width - 50 && Input.mousePosition.x <= Screen.width)
                cameraMovement += Vector3.right;

            // Check mouse cursor's y position to move up or down
            if (Input.mousePosition.y >= 0 && Input.mousePosition.y <= 50)
                cameraMovement += Vector3.down;
            else if (Input.mousePosition.y >= Screen.height - 50 && Input.mousePosition.y <= Screen.height)
                cameraMovement += Vector3.up;

            cameraMovement.Normalize();
            Vector3 nextPos = transform.position + cameraMovement * Time.fixedDeltaTime * scrollSpeed;
            transform.position = ClampToWorldBounds(nextPos);
        }
    }

    private void LateUpdate()
    {
        // 이벤트 이동과 해상도 변경 후에도 렌더링 전에 화면 전체를 맵 안에 둔다.
        transform.position = ClampToWorldBounds(transform.position);
    }

    public void ToggleFollow()
    {
        ImmediatelyMoveToTarget();
        isFollowing = !isFollowing;
    } 

    void Follow()
    {
        Vector3 targetPosition = target.position + offset;
        targetPosition.z = fixedZ;

        SetCameraBounds();
        Vector3 boundPosition = new Vector3(
            Mathf.Clamp(targetPosition.x, minValues.x, maxValues.x),
            Mathf.Clamp(targetPosition.y, minValues.y, maxValues.y),
            fixedZ
        );

        Vector3 smoothPosition = Vector3.Lerp(transform.position, boundPosition, smoothFactor * Time.fixedDeltaTime);

        // 카메라가 타겟을 따라가는 위치를 먼저 계산한 후에 쉐이크 적용
        if (isShaking && currentShakeTime > 0)
        {
            smoothPosition += Random.insideUnitSphere * shakeMagnitude;
            currentShakeTime -= Time.deltaTime;
        }
        else
        {
            StopShake();
        }
        transform.position = ClampToWorldBounds(smoothPosition);
    }

    public void StartShake()
    {
        isShaking = true;
        currentShakeTime = shakeDuration;
    }

    public void StopShake()
    {
        isShaking = false;
    }

    // 자동으로 카메라의 min/max 값을 설정
    void SetCameraBounds()
    {
        Vector3 currentPosition = transform.position;

        // 최소값과 최대값을 현재 카메라 위치에 여유 공간을 더해 설정
        minValues = currentPosition - boundPadding;
        maxValues = currentPosition + boundPadding;
    }

    private Vector3 ClampToWorldBounds(Vector3 position)
    {
        // 카메라의 현재 뷰포트 크기를 매번 읽어 화면비 변경을 즉시 반영한다.
        float halfHeight = viewCamera.orthographicSize;
        float aspect = viewCamera.pixelHeight > 0
            ? (float)viewCamera.pixelWidth / viewCamera.pixelHeight
            : viewCamera.aspect;
        float halfWidth = halfHeight * aspect;
        float minCenterX = worldMinX + halfWidth;
        float maxCenterX = worldMaxX - halfWidth;
        float minCenterY = worldMinY + halfHeight;
        float maxCenterY = worldMaxY - halfHeight;

        // 맵보다 뷰포트가 클 때는 해당 축의 맵 중앙에 고정한다.
        float x = minCenterX <= maxCenterX
            ? Mathf.Clamp(position.x, minCenterX, maxCenterX)
            : (worldMinX + worldMaxX) / 2f;
        float y = minCenterY <= maxCenterY
            ? Mathf.Clamp(position.y, minCenterY, maxCenterY)
            : (worldMinY + worldMaxY) / 2f;
        return new Vector3(x, y, fixedZ);
    }

    public void ImmediatelyMoveToTarget()
    {
        transform.position = ClampToWorldBounds(new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            fixedZ));
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawLineStrip(new Vector3[]
        {
            new Vector3(worldMinX, worldMinY, 0),
            new Vector3(worldMaxX, worldMinY, 0),
            new Vector3(worldMaxX, worldMaxY, 0),
            new Vector3(worldMinX, worldMaxY, 0),
            
        },
        true);
    }
}

