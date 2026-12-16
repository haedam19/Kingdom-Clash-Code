using System.Collections.Generic;
using UnityEngine;
using BuffSystem;
using StatSystem;

/// <summary>
/// 포탑 사거리 내의 적을 조준하고 있는 용병들에게 공격력 버프를 부여하는 시너지 매니저입니다.
/// 제3의 게임오브젝트에 부착하여 RelicSynergyChecker에 의해 켜고 꺼집니다.
/// </summary>
public class TurretMercenarySynergy : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("용병 공격력 증가량 (Multiplicative, 예: 0.3 = +30%)")]
    [SerializeField] private float _damageBonus = 0.3f;

    // 용병별 활성 버프 핸들 관리
    private readonly Dictionary<UnitController, BuffInstanceHandle> _activeBuffs = new Dictionary<UnitController, BuffInstanceHandle>();
    private readonly List<UnitController> _toRemove = new List<UnitController>();
    private BuffDescriptor _desc;

    void Awake()
    {
        _desc = new BuffDescriptor
        {
            displayName = "Turret Mercenary Synergy",
            buffType = BuffType.LogicDriven,
            buffTarget = BuffTarget.NotSpecified,
            buffCategory = StatCategory.BasicAttack,
            buffStat = Stat.Damage,
            buffOperation = BuffOperation.Multiplicative,
            value = _damageBonus,
            duration = 0f
        };
    }

    void Update()
    {
        if (UnitDirectory.Instance == null || Managers.turretManager == null || Managers.buffManager == null)
            return;

        // 1. 현재 맵에 살아있는 모든 용병 수집
        HashSet<UnitController> currentMercenaries = new HashSet<UnitController>();
        foreach (UnitController unit in UnitDirectory.Instance.AliveUnits)
        {
            if (unit != null && unit.isAlive && unit.type == UnitController.UnitType.Mercenery)
            {
                currentMercenaries.Add(unit);
            }
        }

        // 2. 이미 제거되었거나 사망한 용병의 버프 상태 정리
        _toRemove.Clear();
        foreach (var kvp in _activeBuffs)
        {
            if (!currentMercenaries.Contains(kvp.Key))
                _toRemove.Add(kvp.Key);
        }
        for (int i = 0; i < _toRemove.Count; i++)
        {
            RemoveBuff(_toRemove[i]);
        }

        // 3. 각 용병의 타겟이 포탑 사거리 내에 있는지 검사하여 버프 제어
        foreach (UnitController merc in currentMercenaries)
        {
            bool isTargetInTurretRange = IsTargetInAnyTurretRange(merc.target);
            bool hasBuff = _activeBuffs.ContainsKey(merc);

            if (isTargetInTurretRange && !hasBuff)
            {
                ApplyBuff(merc);
            }
            else if (!isTargetInTurretRange && hasBuff)
            {
                RemoveBuff(merc);
            }
        }
    }

    void OnDisable()
    {
        // 시너지 비활성화 시 모든 용병 버프 강제 제거 및 클리어
        _toRemove.Clear();
        foreach (var key in _activeBuffs.Keys)
        {
            _toRemove.Add(key);
        }
        for (int i = 0; i < _toRemove.Count; i++)
        {
            RemoveBuff(_toRemove[i]);
        }
        _activeBuffs.Clear();
    }

    /// <summary>
    /// 용병의 타겟 오브젝트가 유효하고, 어떤 포탑의 사거리 내에 위치하는지 검사합니다.
    /// </summary>
    private bool IsTargetInAnyTurretRange(GameObject targetObj)
    {
        if (targetObj == null) return false;

        UnitController targetUnit = targetObj.GetComponent<UnitController>();
        if (targetUnit == null || !targetUnit.isAlive) return false;

        Vector2 targetPos = targetObj.transform.position;
        TurretController[] turrets = Managers.turretManager.turrets;

        for (int i = 0; i < turrets.Length; i++)
        {
            TurretController turret = turrets[i];
            if (turret == null || !turret.isAlive) continue;

            // 포탑의 현재 사거리(BasicAttack.Range) 획득
            if (turret.stat != null && turret.stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Range), out float turretRange))
            {
                float sqrDist = ((Vector2)turret.transform.position - targetPos).sqrMagnitude;
                if (sqrDist <= turretRange * turretRange)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void ApplyBuff(UnitController merc)
    {
        if (Managers.buffManager == null) return;

        BuffController buffCtrl = Resolve(merc);
        if (buffCtrl == null) return;

        BuffInstanceHandle handle = Managers.buffManager.ApplyLogicDrivenBuff(_desc, buffCtrl);
        if (handle.IsValid)
        {
            _activeBuffs[merc] = handle;
        }
    }

    private void RemoveBuff(UnitController merc)
    {
        if (Managers.buffManager == null) return;

        if (_activeBuffs.TryGetValue(merc, out BuffInstanceHandle handle))
        {
            if (handle.IsValid)
            {
                Managers.buffManager.RemoveLogicDrivenBuff(handle);
            }
            _activeBuffs.Remove(merc);
        }
    }

    private static BuffController Resolve(UnitController unit)
    {
        if (unit == null) return null;
        BuffController ctrl = unit.GetComponent<BuffController>();
        return ctrl != null ? ctrl : unit.gameObject.AddComponent<BuffController>();
    }
}
