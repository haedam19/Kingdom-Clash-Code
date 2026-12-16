using UnityEngine;
using UnityEngine.UI;

/// <summary>메인 카메라가 보여주는 맵 영역을 미니맵의 정규화된 UI 영역으로 표시합니다.</summary>
[DefaultExecutionOrder(100)]
[RequireComponent(typeof(RawImage))]
public class MinimapCameraViewport : MonoBehaviour
{
    [SerializeField] private RawImage minimapImage;
    [SerializeField] private RectTransform viewportRect;
    [Tooltip("미지정 시 MainCamera를 사용합니다.")]
    [SerializeField] private Camera viewCamera;
    [Tooltip("미지정 시 미니맵의 RenderTexture를 출력하는 카메라를 찾습니다.")]
    [SerializeField] private Camera minimapCamera;
    [Tooltip("카메라 화면과 교차시킬 2D 맵 평면의 Z 좌표입니다.")]
    [SerializeField] private float mapPlaneZ;

    private void OnEnable()
    {
        if (minimapImage == null)
            minimapImage = GetComponent<RawImage>();

        SetVisible(false);
    }

    private void LateUpdate()
    {
        // CameraFollow의 경계 보정 이후, 실제 렌더링에 사용될 카메라 위치를 읽습니다.
        if (viewCamera == null)
            viewCamera = Camera.main;

        if (minimapImage == null || viewportRect == null || viewCamera == null)
        {
            SetVisible(false);
            return;
        }

        if (minimapCamera == null || minimapCamera.targetTexture != minimapImage.texture)
        {
            minimapCamera = null;
            if (minimapImage.texture != null)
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
        }

        Rect uvRect = minimapImage.uvRect;
        if (minimapCamera == null || Mathf.Approximately(uvRect.width, 0f) ||
            Mathf.Approximately(uvRect.height, 0f))
        {
            SetVisible(false);
            return;
        }

        Plane mapPlane = new Plane(Vector3.forward, new Vector3(0f, 0f, mapPlaneZ));
        Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
        Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
        for (int i = 0; i < 4; i++)
        {
            // 고정 해상도 대신 카메라의 실제 뷰포트 네 모서리를 맵 평면에 투영합니다.
            Ray ray = viewCamera.ViewportPointToRay(new Vector3(i % 2, i / 2, 0f));
            if (!mapPlane.Raycast(ray, out float distance))
            {
                SetVisible(false);
                return;
            }

            Vector3 point = minimapCamera.WorldToViewportPoint(ray.GetPoint(distance));
            if (point.z <= 0f)
            {
                SetVisible(false);
                return;
            }

            Vector2 normalizedPoint = new Vector2(
                (point.x - uvRect.x) / uvRect.width,
                (point.y - uvRect.y) / uvRect.height);
            min = Vector2.Min(min, normalizedPoint);
            max = Vector2.Max(max, normalizedPoint);
        }

        min = new Vector2(Mathf.Clamp01(min.x), Mathf.Clamp01(min.y));
        max = new Vector2(Mathf.Clamp01(max.x), Mathf.Clamp01(max.y));
        if (max.x <= min.x || max.y <= min.y)
        {
            SetVisible(false);
            return;
        }

        // 앵커 비율로 배치해 CanvasScaler와 미니맵 크기 변경을 자동으로 반영합니다.
        viewportRect.anchorMin = min;
        viewportRect.anchorMax = max;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;
        SetVisible(true);
    }

    private void SetVisible(bool visible)
    {
        if (viewportRect != null && viewportRect.gameObject.activeSelf != visible)
            viewportRect.gameObject.SetActive(visible);
    }

    private void OnDisable()
    {
        SetVisible(false);
    }
}
