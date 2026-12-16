using System;
using UnityEngine;

/// <summary>월드의 앵커 위치를 화면 UI 좌표로 변환해 공통 상호작용 프롬프트를 표시합니다.</summary>
public class UI_InteractionPrompt : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;
    [SerializeField] private RectTransform _panel;
    [Tooltip("지정하지 않으면 MainCamera를 사용합니다.")]
    [SerializeField] private Camera _worldCamera;

    private Transform _target;
    private Transform _visibleAnchor;

    public event Action<Transform> Shown;

    private void Awake()
    {
        Hide();
    }

    public void SetTarget(Transform anchor)
    {
        _target = anchor;
        if (_target == null)
            SetVisible(false);
    }

    public void Hide()
    {
        _target = null;
        SetVisible(false);
    }

    private void LateUpdate()
    {
        // 카메라와 NPC의 이동이 반영된 뒤 표시 위치를 맞춥니다.
        Camera worldCamera = _worldCamera != null ? _worldCamera : Camera.main;
        if (_target == null || !_target.gameObject.activeInHierarchy || _canvas == null || worldCamera == null)
        {
            SetVisible(false);
            return;
        }

        Vector3 viewportPoint = worldCamera.WorldToViewportPoint(_target.position);
        if (viewportPoint.z <= 0f || viewportPoint.x < 0f || viewportPoint.x > 1f ||
            viewportPoint.y < 0f || viewportPoint.y > 1f)
        {
            SetVisible(false);
            return;
        }

        RectTransform canvasRect = _canvas.transform as RectTransform;
        Camera uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
        Vector2 screenPoint = worldCamera.WorldToScreenPoint(_target.position);
        if (_panel != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, screenPoint, uiCamera, out Vector2 localPoint))
        {
            _panel.anchoredPosition = localPoint;
            SetVisible(true);
        }
        else
        {
            SetVisible(false);
        }
    }

    private void SetVisible(bool visible)
    {
        if (_panel == null)
            return;

        if (_panel.gameObject.activeSelf != visible)
            _panel.gameObject.SetActive(visible);

        if (!visible || !_panel.gameObject.activeInHierarchy)
        {
            _visibleAnchor = null;
            return;
        }

        if (_visibleAnchor == _target)
            return;

        _visibleAnchor = _target;
        Shown?.Invoke(_visibleAnchor);
    }

    private void OnDisable()
    {
        Hide();
    }
}
