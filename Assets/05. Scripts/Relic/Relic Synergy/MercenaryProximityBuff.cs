using UnityEngine;
using System.Collections.Generic;
using BuffSystem;
using StatSystem;

public class MercenaryProximityBuff : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("플레이어와 용병 간의 유효 버프 거리")]
    [SerializeField] private float _range = 5f;

    [Tooltip("용병 1명당 공격력 고정 증가 수치 (합연산)")]
    [SerializeField] private float _damageBonusPerMercenary = 10f;

    [Tooltip("최대 버프 적용 용병 수 제한")]
    [SerializeField] private int _maxMercenaries = 3;

    [Tooltip("버프 갱신 및 클리어 주기 (초 단위)")]
    [SerializeField] private float _updateInterval = 0.2f;

    private readonly List<BuffInstanceHandle> _activeHandles = new List<BuffInstanceHandle>();
    private float _nextUpdateTime;

    void Update()
    {
        if (Time.time < _nextUpdateTime || Managers.Instance?.PlayerCtrl == null || UnitDirectory.Instance == null || Managers.buffManager == null)
            return;
        
        _nextUpdateTime = Time.time + _updateInterval;

        // 1. 기존에 걸려있던 모든 버프 일괄 제거
        ClearAllBuffs();

        // 2. 플레이어 주변에 있는 살아있는 용병 수집
        Vector2 playerPos = Managers.Instance.PlayerCtrl.transform.position;
        List<BuffController> rangeMercs = new List<BuffController>();

        foreach (UnitController unit in UnitDirectory.Instance.AliveUnits)
        {
            if (unit != null && unit.isAlive && unit.type == UnitController.UnitType.Mercenery && Vector2.Distance(playerPos, unit.transform.position) <= _range)
            {
                BuffController ctrl = unit.GetComponent<BuffController>() ?? unit.gameObject.AddComponent<BuffController>();
                if (ctrl != null) rangeMercs.Add(ctrl);
            }
        }

        int count = Mathf.Min(rangeMercs.Count, _maxMercenaries);
        if (count <= 0) return; // 주변에 용병이 0명이면 공격력 버프 추가 없음

        float bonus = count * _damageBonusPerMercenary;
        BuffDescriptor desc = new BuffDescriptor
        {
            displayName = "Mercenary Proximity Flat Damage",
            buffType = BuffType.LogicDriven,
            buffTarget = BuffTarget.NotSpecified,
            buffCategory = StatCategory.BasicAttack,
            buffStat = Stat.Damage,
            buffOperation = BuffOperation.Additive,
            value = bonus,
            duration = 0f
        };

        // 3. 플레이어 및 감지된 용병들에게 버프 적용 후 핸들 저장
        BuffController playerCtrl = Managers.Instance.PlayerCtrl.GetComponent<BuffController>() ?? Managers.Instance.PlayerCtrl.gameObject.AddComponent<BuffController>();
        BuffInstanceHandle playerHandle = Managers.buffManager.ApplyLogicDrivenBuff(desc, playerCtrl);
        if (playerHandle.IsValid) _activeHandles.Add(playerHandle);

        foreach (BuffController merc in rangeMercs)
        {
            BuffInstanceHandle handle = Managers.buffManager.ApplyLogicDrivenBuff(desc, merc);
            if (handle.IsValid) _activeHandles.Add(handle);
        }
    }

    void OnDisable()
    {
        ClearAllBuffs();
    }

    private void ClearAllBuffs()
    {
        if (Managers.buffManager == null) return;
        foreach (BuffInstanceHandle handle in _activeHandles)
        {
            if (handle.IsValid) Managers.buffManager.RemoveLogicDrivenBuff(handle);
        }
        _activeHandles.Clear();
    }
}
