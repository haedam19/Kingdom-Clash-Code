using System;
using UnityEngine;

/// <summary>
/// 등록된 NPC/건물 중 플레이어가 상호작용할 수 있는 가장 가까운 대상을 찾고,
/// 현재 대상과 해당 대상에 배정된 팝업 이름을 제공합니다.
/// UIInteractionManager가 매 프레임 입력 검사 전에 대상을 갱신하고 입력과 팝업 열기를 담당합니다.
/// </summary>
public class NpcUiInteraction : MonoBehaviour
{
    [Serializable]
    public struct Entry
    {
        public string name;

        [Tooltip("상호작용 기준점 (NPC 또는 건물)")]
        public Transform npc;

        [Tooltip("상호작용 프롬프트 표시 위치. 지정하지 않으면 프롬프트만 숨깁니다.")]
        public Transform promptAnchor;

        [Tooltip("상호작용 가능 거리 (월드 유닛)")]
        public float range;

        [Tooltip("열릴 팝업 클래스 이름 (= Popup 프리팹 이름, 예: PUI_BuildingUpgrade)")]
        public string popupName;
    }

    [SerializeField] private Entry[] _entries;
    
    /// <summary>마지막 탐색에서 선택된 대상입니다. 상호작용할 대상이 없으면 null입니다.</summary>
    public Entry? CurrentTarget { get; private set; }

    /// <summary>키 입력과 무관하게 현재 상호작용 대상을 갱신합니다.</summary>
    public void RefreshTarget()
    {
        CurrentTarget = null;
        if (!isActiveAndEnabled) return;

        Managers managers = Managers.Instance;
        if (managers == null || managers.playerInstance == null) return;

        PlayerController player = managers.PlayerCtrl;
        if (player == null || !player.isAlive) return;

        int index = FindNearestInRange(player.transform.position);
        if (index >= 0)
            CurrentTarget = _entries[index];
    }

    /// <summary>추가 탐색 없이 현재 대상의 팝업 이름만 반환합니다.</summary>
    public string QueryPopupName()
    {
        return CurrentTarget?.popupName;
    }

    private void OnDisable()
    {
        CurrentTarget = null;
    }

    /// <summary>범위 내에서 가장 가까운 엔트리의 인덱스를 반환합니다. 없으면 -1.</summary>
    private int FindNearestInRange(Vector2 playerPos)
    {
        int best = -1;
        float bestSqrDist = float.MaxValue;

        if (_entries == null) return best;

        for (int i = 0; i < _entries.Length; i++)
        {
            if (_entries[i].npc == null || string.IsNullOrEmpty(_entries[i].popupName)) continue;

            float sqrDist = ((Vector2)_entries[i].npc.position - playerPos).sqrMagnitude;
            if (sqrDist <= _entries[i].range * _entries[i].range && sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                best = i;
            }
        }

        return best;
    }

    void OnDrawGizmosSelected()
    {
        if (_entries == null) return;

        Gizmos.color = Color.cyan;
        for (int i = 0; i < _entries.Length; i++)
            if (_entries[i].npc != null)
                Gizmos.DrawWireSphere(_entries[i].npc.position, _entries[i].range);
    }
}
