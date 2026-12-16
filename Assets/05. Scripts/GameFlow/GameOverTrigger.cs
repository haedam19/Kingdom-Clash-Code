using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameOverTrigger : MonoBehaviour
{
    private bool hasTriggered = false;

    private void OnDisable()
    {
#if UNITY_EDITOR
        // 에디터에서 플레이가 아닌 상태(= PIE 종료 포함)이면 무시
        if (!Application.isPlaying)
            return;

        // 에디터에서 플레이 모드 종료 중인 경우도 무시
        if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode && !UnityEditor.EditorApplication.isPlaying)
            return;
#endif

        // 중복 실행 방지
        if (hasTriggered)
            return;

        hasTriggered = true;

        if (gameObject.activeInHierarchy)
        {
            StartCoroutine(TriggerGameOverSafely());
        }
}

    private IEnumerator TriggerGameOverSafely()
    {
        // 한 프레임 대기
        yield return null;

#if UNITY_EDITOR
        // 다시 한 번 체크 (Play 모드가 여전히 활성 상태인지)
        if (!Application.isPlaying ||
            (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode && !UnityEditor.EditorApplication.isPlaying))
            yield break;
#endif

        // Null 체크와 함께 안전하게 호출
        if (Managers.Instance != null)
        {
            try
            {
                Managers.Instance.Lose();
            }
            catch (System.Exception ex)
            {
#if UNITY_EDITOR
                Debug.LogWarning($"GameOverTrigger: Exception during Lose() call - {ex.Message}");
#endif
            }
        }
    }

    private void OnEnable()
    {
        // 재활성화시 플래그 리셋
        hasTriggered = false;
    }
}