using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 렐릭 시너지 발동 조건을 검사하는 컴포넌트.
/// Inspector에서 카테고리별 필요 수량을 정의하고,
/// 모든 조건을 동시에 충족하면 Activate, 그렇지 않으면 Deactivate를 호출합니다.
/// RelicCategoryCounter.OnCountChanged에 CheckSynergy를 바인딩하여 사용합니다.
/// </summary>
public class RelicSynergyChecker : MonoBehaviour
{
    [Serializable]
    public struct SynergyRequirement
    {
        [Tooltip("렐릭 카테고리 이름 (예: Lord, Turret)")]
        public string category;

        [Tooltip("시너지 발동에 필요한 최소 장착 수")]
        public int requiredCount;
    }

    [Header("Synergy Conditions")]
    [Tooltip("모든 항목을 동시에 충족해야 시너지가 발동됩니다.")]
    [SerializeField] private List<SynergyRequirement> _requirements;

    [Header("Events")]
    [SerializeField] private UnityEvent _activate;
    [SerializeField] private UnityEvent _deactivate;

    private bool _isActive;

    /// <summary>
    /// 현재 시너지가 활성 상태인지 여부를 반환합니다.
    /// </summary>
    public bool IsActive => _isActive;

    public bool MatchesPair(string first, int firstCount, string second, int secondCount)
    {
        if (_requirements == null || _requirements.Count != 2) return false;
        bool foundFirst = false;
        bool foundSecond = false;
        foreach (SynergyRequirement requirement in _requirements)
        {
            foundFirst |= requirement.category == first && requirement.requiredCount == firstCount;
            foundSecond |= requirement.category == second && requirement.requiredCount == secondCount;
        }
        return foundFirst && foundSecond;
    }

    /// <summary>
    /// 시너지 발동 조건을 검사합니다.
    /// 모든 SynergyRequirement의 카테고리별 장착 수가 requiredCount 이상이면 Activate,
    /// 하나라도 미달이면 Deactivate를 호출합니다.
    /// 상태가 변경되지 않으면 이벤트를 중복 호출하지 않습니다.
    /// </summary>
    public void CheckSynergy()
    {
        RelicCategoryCounter counter = RelicCategoryCounter.Instance;
        if (counter == null)
            return;

        bool allMet = true;
        for (int i = 0; i < _requirements.Count; i++)
        {
            if (counter.GetCount(_requirements[i].category) < _requirements[i].requiredCount)
            {
                allMet = false;
                break;
            }
        }

        if (allMet && !_isActive)
        {
            _isActive = true;
            _activate?.Invoke();
        }
        else if (!allMet && _isActive)
        {
            _isActive = false;
            _deactivate?.Invoke();
        }
    }
}
