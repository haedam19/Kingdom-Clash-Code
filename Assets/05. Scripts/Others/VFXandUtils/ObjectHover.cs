using UnityEngine;

/// <summary>오브젝트의 기준 위치를 유지하며 위아래로 움직입니다.</summary>
public class ObjectHover : MonoBehaviour
{
    [SerializeField, Min(0f)] private float amplitude = 0.25f;
    [SerializeField, Min(0.01f)] private float period = 4f;
    private Vector3 startPos;
    private float elapsedTime;
    private float randomOffset;
    private bool initialized;

    private void OnEnable()
    {
        startPos = transform.localPosition;
        elapsedTime = 0f;
        randomOffset = Random.Range(0f, 2f * Mathf.PI);
        initialized = true;
    }

    private void OnDisable()
    {
        if (initialized)
            transform.localPosition = startPos;
    }

    private void Update()
    {
        AdvanceHover(Time.deltaTime);
    }

    private void AdvanceHover(float deltaTime)
    {
        if (!initialized)
            return;

        // 잘못된 설정은 부유 효과만 정지하고 기준 좌표를 보존합니다.
        if (period <= 0f || !IsFinite(period) || !IsFinite(amplitude) || !IsFinite(deltaTime))
        {
            transform.localPosition = startPos;
            return;
        }

        elapsedTime = Mathf.Repeat(elapsedTime + Mathf.Max(0f, deltaTime), period);
        float phase = 2f * Mathf.PI * (elapsedTime / period) + randomOffset;
        float deltaY = amplitude * Mathf.Sin(phase);
        transform.localPosition = startPos + Vector3.up * deltaY;
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
