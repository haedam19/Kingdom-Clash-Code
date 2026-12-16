using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>미니맵 입력을 월드 좌표로 변환해 카메라와 플레이어에 전달합니다.</summary>
[DisallowMultipleComponent]
public class MinimapInteraction : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
    IDragHandler, IInitializePotentialDragHandler
{
    [SerializeField] private RawImage minimapImage;
    [Tooltip("미지정 시 미니맵 이미지의 RenderTexture를 출력하는 카메라를 찾습니다.")]
    [SerializeField] private Camera minimapCamera;
    [SerializeField] private float mapPlaneZ;
    [Tooltip("미지정 시 MainCamera의 CameraFollow를 연결합니다.")]
    [SerializeField] private CameraFollow cameraFollow;
    [Tooltip("미지정 시 CameraFollow의 추적 대상에서 이동 컴포넌트를 찾습니다.")]
    [SerializeField] private TilemapAStarClickMover playerMover;

    private Vector2 dragScreenPosition;
    private Camera dragEventCamera;
    public bool IsLeftDragging { get; private set; }

    private void Start()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (minimapImage == null)
            minimapImage = GetComponentInChildren<RawImage>();

        if (minimapCamera == null && minimapImage != null && minimapImage.texture != null)
        {
            foreach (Camera candidate in Camera.allCameras)
            {
                if (candidate.targetTexture != null && candidate.targetTexture == minimapImage.texture)
                {
                    minimapCamera = candidate;
                    break;
                }
            }
        }

        if (cameraFollow == null && Camera.main != null)
            cameraFollow = Camera.main.GetComponent<CameraFollow>();
        if (cameraFollow != null)
        {
            cameraFollow.SetMinimapInteraction(this);
            if (playerMover == null && cameraFollow.target != null)
                playerMover = cameraFollow.target.GetComponent<TilemapAStarClickMover>();
        }
    }

    /// <summary>UI 내부 위치를 UV 좌표로 변환하고 미니맵 카메라에서 맵 평면으로 투영합니다.</summary>
    public bool TryScreenToWorld(Vector2 screenPosition, Camera eventCamera, out Vector3 worldPosition)
    {
        ResolveReferences();
        worldPosition = Vector3.zero;
        if (minimapImage == null || minimapCamera == null)
            return false;

        RectTransform rectTransform = minimapImage.rectTransform;
        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rectTransform, screenPosition, eventCamera, out Vector2 localPoint) ||
            !rect.Contains(localPoint))
            return false;

        Rect uv = minimapImage.uvRect;
        Vector3 viewportPoint = new Vector3(
            uv.x + (localPoint.x - rect.xMin) / rect.width * uv.width,
            uv.y + (localPoint.y - rect.yMin) / rect.height * uv.height, 0f);
        Ray ray = minimapCamera.ViewportPointToRay(viewportPoint);
        Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, mapPlaneZ));
        if (!plane.Raycast(ray, out float distance))
            return false;

        worldPosition = ray.GetPoint(distance);
        return true;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!TryScreenToWorld(eventData.position, eventData.pressEventCamera, out Vector3 worldPosition))
            return;

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            IsLeftDragging = cameraFollow != null && !cameraFollow.IsFollowing && !cameraFollow.inCameraEvent;
            dragScreenPosition = eventData.position;
            dragEventCamera = eventData.pressEventCamera;
        }
        else if (eventData.button == PointerEventData.InputButton.Right && playerMover != null)
        {
            // 이동 허용 여부, 목적지 보정, 직선 이동과 A* 선택은 기존 로직에 맡깁니다.
            worldPosition.z = playerMover.transform.position.z;
            playerMover.SetDestination(worldPosition);
        }
    }

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;
        dragScreenPosition = eventData.position;
        dragEventCamera = eventData.pressEventCamera;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            IsLeftDragging = false;
    }

    public bool TryGetDragWorldPosition(out Vector3 worldPosition)
    {
        worldPosition = Vector3.zero;
        return IsLeftDragging && TryScreenToWorld(dragScreenPosition, dragEventCamera, out worldPosition);
    }

    private void OnDisable()
    {
        IsLeftDragging = false;
    }
}
