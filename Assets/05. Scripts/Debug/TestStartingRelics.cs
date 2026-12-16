using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 테스트용: 게임 진입 시 플레이어에게 지정한 렐릭들을 지급합니다.
/// 에디터와 Development Build에서만 동작하며, 릴리즈 빌드에서는 아무것도 하지 않습니다.
/// </summary>
public class TestStartingRelics : MonoBehaviour
{
    // 게임 시작시 플레이어에게 기본으로 줄 렐릭 ID 리스트.
    [SerializeField] public List<int> initialRelics;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    void Start()
    {
        StartCoroutine(ApplyInitialRelics());
    }

    IEnumerator ApplyInitialRelics()
    {
        // 렐릭/버프/스탯 시스템 초기화가 끝난 뒤 동작해야 하므로
        // 매니저와 플레이어 인스턴스가 준비될 때까지 대기
        yield return new WaitUntil(() =>
            Managers.relicManager != null
            && Managers.relicManager.relicDataTable != null
            && Managers.relicManager.relicDataTable.Count > 0
            && Managers.buffManager != null
            && Managers.Instance != null
            && Managers.Instance.playerInstance != null);

        RelicManager relicManager = Managers.relicManager;

        foreach (int relicId in initialRelics)
        {
            if (!relicManager.TryAcquireRelic(relicId))
                Debug.LogWarning($"[TestStartingRelics] 렐릭 적용 실패: {relicId}. 다음 렐릭으로 넘어갑니다.");
        }

        Debug.Log($"[TestStartingRelics] 시작 렐릭 지급 완료. 현재 장착 렐릭: [{string.Join(", ", relicManager.GetEquippedRelicIds())}]");
    }
#endif
}
