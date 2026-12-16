using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public sealed class NotifyItemUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _label;

    [Header("Timing (defaults)")]
    private float _defaultEnterSeconds = 0.12f;
    private float _defaultMoveSeconds = 0.12f;
    private float _defaultVisibleSeconds = 1.2f;
    private float _defaultFadeSeconds = 0.25f;

    [Header("Options")]
    [SerializeField] private bool _useUnscaledTime = true;

    private RectTransform _rectTransform;
    private CanvasGroup _canvasGroup;

    private Coroutine _moveCoroutine;
    private Coroutine _lifeCoroutine;
    private Coroutine _fadeCoroutine;

    public event Action<NotifyItemUI> OnExpired;   // 수명 타이머로 자연 종료 시작 시점
    public event Action<NotifyItemUI> OnDisposed;  // 실제로 사라져서 슬롯이 비는 시점(그룹은 이걸로 관리 추천)

    public bool IsMoving { get; private set; }
    public bool IsFading { get; private set; }
    public bool IsBusy => IsMoving || IsFading;

    public RectTransform RectTransform => _rectTransform;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _canvasGroup = GetComponent<CanvasGroup>();
    }

    private float DeltaTime => _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

    // --- Public API ---------------------------------------------------------

    /// <summary>
    /// 아이콘/텍스트 세팅. bgColor는 고정이라 제외.
    /// </summary>
    public void Setup(Sprite iconSprite, string text)
    {
        if (_label != null) _label.text = text ?? string.Empty;

        if (_icon != null)
        {
            if (iconSprite != null)
            {
                _icon.sprite = iconSprite;
                _icon.enabled = true;
                _icon.gameObject.SetActive(true);
            }
            else
            {
                _icon.sprite = null;
                _icon.enabled = false;
                _icon.gameObject.SetActive(false);
            }
        }

        _canvasGroup.alpha = 1f;
    }

    /// <summary>
    /// 왼쪽 바깥 startPos에서 endPos까지 진입.
    /// </summary>
    public void PlayEnter(Vector2 startPos, Vector2 endPos, float? durationSeconds = null, AnimationCurve curve = null)
    {
        _rectTransform.anchoredPosition = startPos;
        MoveTo(endPos, durationSeconds ?? _defaultEnterSeconds, curve);
    }

    /// <summary>
    /// 그룹 재배치(기존 노티 한 칸씩 이동)에 사용.
    /// </summary>
    public void MoveTo(Vector2 targetAnchoredPos, float? durationSeconds = null, AnimationCurve curve = null)
    {
        CancelMove();
        _moveCoroutine = StartCoroutine(CoMoveTo(
            targetAnchoredPos,
            Mathf.Max(0f, durationSeconds ?? _defaultMoveSeconds),
            curve));
    }

    /// <summary>
    /// 일정 시간 표시 후 자동 페이드/종료.
    /// </summary>
    public void BeginLife(float? visibleSeconds = null)
    {
        CancelLife();
        _lifeCoroutine = StartCoroutine(CoLife(Mathf.Max(0f, visibleSeconds ?? _defaultVisibleSeconds)));
    }

    /// <summary>
    /// 페이드아웃 후 Destroy.
    /// </summary>
    public void FadeOutAndDispose(float? fadeSeconds = null)
    {
        CancelFade();
        _fadeCoroutine = StartCoroutine(CoFadeOutAndDispose(Mathf.Max(0f, fadeSeconds ?? _defaultFadeSeconds)));
    }

    /// <summary>
    /// 강제 종료.
    /// instant=true면 즉시 Destroy.
    /// </summary>
    public void ForceClose(bool instant = false)
    {
        CancelAllCoroutinesInternal();

        if (instant)
        {
            _canvasGroup.alpha = 0f;
            Dispose();
        }
        else
        {
            FadeOutAndDispose(Mathf.Min(_defaultFadeSeconds, 0.15f));
        }
    }

    // --- Internals ---------------------------------------------------------

    private IEnumerator CoMoveTo(Vector2 target, float duration, AnimationCurve curve)
    {
        IsMoving = true;

        Vector2 start = _rectTransform.anchoredPosition;

        if (duration <= 0f)
        {
            _rectTransform.anchoredPosition = target;
            IsMoving = false;
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            t += DeltaTime;
            float u = Mathf.Clamp01(t / duration);

            float w = curve != null ? curve.Evaluate(u) : (u * u * (3f - 2f * u));

            _rectTransform.anchoredPosition = Vector2.LerpUnclamped(start, target, w);
            yield return null;
        }

        _rectTransform.anchoredPosition = target;
        IsMoving = false;
    }

    private IEnumerator CoLife(float visibleSeconds)
    {
        float t = 0f;
        while (t < visibleSeconds)
        {
            t += DeltaTime;
            yield return null;
        }

        OnExpired?.Invoke(this);
        FadeOutAndDispose(_defaultFadeSeconds);
    }

    private IEnumerator CoFadeOutAndDispose(float fadeSeconds)
    {
        IsFading = true;

        float startA = _canvasGroup.alpha;

        if (fadeSeconds <= 0f)
        {
            _canvasGroup.alpha = 0f;
            IsFading = false;
            Dispose();
            yield break;
        }

        float t = 0f;
        while (t < fadeSeconds)
        {
            t += DeltaTime;
            float u = Mathf.Clamp01(t / fadeSeconds);
            _canvasGroup.alpha = Mathf.Lerp(startA, 0f, u);
            yield return null;
        }

        _canvasGroup.alpha = 0f;
        IsFading = false;
        Dispose();
    }

    private void Dispose()
    {
        OnDisposed?.Invoke(this);
        Destroy(gameObject);
    }

    private void CancelMove()
    {
        if (_moveCoroutine != null)
        {
            StopCoroutine(_moveCoroutine);
            _moveCoroutine = null;
        }
        IsMoving = false;
    }

    private void CancelLife()
    {
        if (_lifeCoroutine != null)
        {
            StopCoroutine(_lifeCoroutine);
            _lifeCoroutine = null;
        }
    }

    private void CancelFade()
    {
        if (_fadeCoroutine != null)
        {
            StopCoroutine(_fadeCoroutine);
            _fadeCoroutine = null;
        }
        IsFading = false;
    }

    private void CancelAllCoroutinesInternal()
    {
        CancelMove();
        CancelLife();
        CancelFade();
    }
}
