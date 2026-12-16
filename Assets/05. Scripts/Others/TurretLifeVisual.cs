using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class TurretLifeVisual : MonoBehaviour
{
    [Header("Component References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator rootAnimator;

    [Header("Configs")]
    [SerializeField] private Sprite aliveSprite; // 애니메이션 클립에서 결정하긴 하지만 즉시 갱신을 위해 참조 별도로 저장
    [SerializeField] private Sprite deadSprite; // 사망 상태에서는 애니메이션 없음. 무조건 해당 스프라이트만 사용
    [SerializeField] private float deathDuration = 1f;
    [SerializeField] private float reviveDuration = 1f;
    [SerializeField, Range(0f, 1f)] private float deadBrightness = 0.5f;

    private TurretController controller;
    private Color originalColor;
    private Coroutine colorTransition;
    private bool initialized;

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        Initialize();

        if (controller == null || controller.isAlive)
            ApplyAliveStateImmediate();
        else
            ApplyDeadStateImmediate();
    }

    private void OnDisable()
    {
        StopColorTransition();
    }

    public void Initialize()
    {
        if (initialized)
            return;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (rootAnimator == null)
            rootAnimator = GetComponent<Animator>();
        if (controller == null)
            controller = GetComponent<TurretController>();

        if (spriteRenderer == null)
        {
            Debug.LogError($"[TurretLifeVisual] {gameObject.name}: SpriteRenderer가 할당되지 않았습니다.", this);
            return;
        }

        originalColor = spriteRenderer.color;
        initialized = true;
    }

    public void PlayDead()
    {
        Initialize();
        if (!initialized)
            return;

        StopColorTransition();

        if (rootAnimator != null)
            rootAnimator.enabled = false;
        if (deadSprite != null)
            spriteRenderer.sprite = deadSprite;

        StartColorTransition(deadBrightness, deathDuration);
    }

    public void PlayRevive()
    {
        Initialize();
        if (!initialized)
            return;

        StopColorTransition();
        if (rootAnimator != null)
            rootAnimator.enabled = true;
        if (aliveSprite != null)
            spriteRenderer.sprite = aliveSprite;

        StartColorTransition(originalColor.r, originalColor.g, originalColor.b, reviveDuration);
    }

    private void ApplyAliveStateImmediate()
    {
        if (!initialized)
            return;

        StopColorTransition();
        if (rootAnimator != null)
            rootAnimator.enabled = true;

        spriteRenderer.color = originalColor;
    }

    private void ApplyDeadStateImmediate()
    {
        if (!initialized)
            return;

        StopColorTransition();
        if (rootAnimator != null)
            rootAnimator.enabled = false;
        if (deadSprite != null)
            spriteRenderer.sprite = deadSprite;

        Color color = spriteRenderer.color;
        color.r = deadBrightness;
        color.g = deadBrightness;
        color.b = deadBrightness;
        color.a = originalColor.a;
        spriteRenderer.color = color;
    }

    private void StartColorTransition(float brightness, float duration)
    {
        StartColorTransition(brightness, brightness, brightness, duration);
    }

    private void StartColorTransition(float red, float green, float blue, float duration)
    {
        if (duration <= 0f)
        {
            SetRgb(red, green, blue);
            return;
        }

        colorTransition = StartCoroutine(TransitionRgb(red, green, blue, duration));
    }

    private IEnumerator TransitionRgb(float red, float green, float blue, float duration)
    {
        Color startColor = spriteRenderer.color;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            SetRgb(
                Mathf.Lerp(startColor.r, red, t),
                Mathf.Lerp(startColor.g, green, t),
                Mathf.Lerp(startColor.b, blue, t));
            yield return null;
        }

        SetRgb(red, green, blue);
        colorTransition = null;
    }

    private void SetRgb(float red, float green, float blue)
    {
        Color color = spriteRenderer.color;
        color.r = red;
        color.g = green;
        color.b = blue;
        spriteRenderer.color = color;
    }

    private void StopColorTransition()
    {
        if (colorTransition == null)
            return;

        StopCoroutine(colorTransition);
        colorTransition = null;
    }
}
