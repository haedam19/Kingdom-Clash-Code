using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
public sealed class NotifyGroup : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private NotifyItemUI _notifyItemPrefab;

    [Header("Rules")]
    [SerializeField, Min(1)] private int _maxVisible = 3;

    [Tooltip("노티 간 세로 간격(px)")]
    [SerializeField, Min(0f)] private float _spacing = 20f;

    [Header("Animation")]
    [Tooltip("왼쪽 바깥 시작 위치 여유(px). 값이 클수록 더 왼쪽에서 시작.")]
    [SerializeField, Min(0f)] private float _offscreenPadding = 10f;

    [SerializeField, Min(0f)] private float _enterSeconds = 0.12f;
    [SerializeField, Min(0f)] private float _moveSeconds = 0.12f;

    [Header("Time")]
    [SerializeField] private bool _useUnscaledTime = true;

    [Header("FallBack Contents")]
    [SerializeField]Sprite _fallbackIcon;
    [SerializeField]string _fallbackText = "Item Acquired";

    private readonly List<NotifyItemUI> _active = new();
    private readonly Queue<Request> _queue = new();

    private bool _isProcessing;
    private Coroutine _processCoroutine;

    private RectTransform _rectTransform;

    private struct Request
    {
        public Sprite Icon;
        public string Text;
        public float? VisibleSeconds;
    }

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
    }

    /// <summary>
    /// 아이템 획득 시 호출. 큐에 등록하고 가능한 경우 즉시 출현시킨다.
    /// (NotifyItemUI.Setup과 동일한 시그니처)
    /// </summary>
    public void EntryNotify(Sprite iconSprite, string text, float? visibleSeconds = null)
    {
        if (_notifyItemPrefab == null)
        {
            Debug.LogError("[NotifyGroup] NotifyItem Prefab이 할당되지 않았습니다.");
            return;
        }

        _queue.Enqueue(new Request
        {
            Icon = iconSprite ?? _fallbackIcon,
            Text = text ?? _fallbackText,
            VisibleSeconds = visibleSeconds
        });
        TryProcessQueue();
    }

    private void TryProcessQueue()
    {
        if (_isProcessing) return;
        if (_queue.Count == 0) return;
        if (_active.Count >= _maxVisible) return;

        _processCoroutine = StartCoroutine(CoProcessQueue());
    }

    private IEnumerator CoProcessQueue()
    {
        _isProcessing = true;

        while (_queue.Count > 0 && _active.Count < _maxVisible)
        {
            // 1) 기존 노티들을 한 칸씩 아래로 이동
            ShiftActiveDownOneSlot();

            // 2) 새 노티 생성 + 세팅
            Request req = _queue.Dequeue();

            NotifyItemUI item = Instantiate(_notifyItemPrefab, _rectTransform);
            item.Setup(req.Icon, req.Text);

            // 새 노티는 리스트 맨 앞(슬롯 0)
            _active.Insert(0, item);
            item.OnDisposed += HandleItemDisposed;

            // 3) 시작 위치(왼쪽 바깥) -> 목표 위치(x=0, y=0)로 슬라이드 인
            float w = GetItemWidth(item);
            float startX = -w - _offscreenPadding;

            Vector2 startPos = new Vector2(startX, 0f);
            Vector2 endPos = new Vector2(0f, 0f);

            item.PlayEnter(startPos, endPos, _enterSeconds);

            // 4) 진입 애니메이션이 끝난 뒤 수명 시작
            yield return Wait(_enterSeconds);
            item.BeginLife(req.VisibleSeconds);
        }

        _isProcessing = false;
        _processCoroutine = null;
    }

    private void ShiftActiveDownOneSlot()
    {
        float step = GetStepY();

        for (int i = 0; i < _active.Count; i++)
        {
            // 현재 i번은 새 노티가 들어오면 (i+1) 슬롯로 내려감
            Vector2 target = new Vector2(0f, -(i + 1) * step);
            _active[i].MoveTo(target, _moveSeconds);
        }
    }

    private void RearrangeActiveToSlots()
    {
        float step = GetStepY();

        for (int i = 0; i < _active.Count; i++)
        {
            Vector2 target = new Vector2(0f, -i * step);
            _active[i].MoveTo(target, _moveSeconds);
        }
    }

    private void HandleItemDisposed(NotifyItemUI item)
    {
        if (item == null) return;

        item.OnDisposed -= HandleItemDisposed;
        _active.Remove(item);

        // 남은 것들을 위로 당겨서 빈 슬롯 메우기
        RearrangeActiveToSlots();

        // 큐에 남아있고, 자리가 있으면 다음 노티 출현
        TryProcessQueue();
    }

    private float GetStepY()
    {
        float h = GetPrefabHeight();
        return h + _spacing;
    }

    private float GetPrefabHeight()
    {
        // NotifyItem은 고정 sizeDelta(예: 400x100) 쓰는 전제
        RectTransform rt = _notifyItemPrefab.RectTransform;
        if (rt != null) return rt.sizeDelta.y;

        // 혹시 null이면 fallback
        var prefabRt = _notifyItemPrefab.GetComponent<RectTransform>();
        return prefabRt != null ? prefabRt.sizeDelta.y : 100f;
    }

    private float GetItemWidth(NotifyItemUI item)
    {
        RectTransform rt = item.RectTransform;
        return rt != null ? rt.sizeDelta.x : 400f;
    }

    private object Wait(float seconds)
    {
        if (seconds <= 0f) return null;
        return _useUnscaledTime
            ? (object)new WaitForSecondsRealtime(seconds)
            : new WaitForSeconds(seconds);
    }
}
