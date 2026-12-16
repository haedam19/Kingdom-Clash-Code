using UnityEngine;
using BuffSystem;
using StatSystem;

/// <summary>
/// 제3의 게임오브젝트에 부착하여 플레이어와 각 포탑 간의 거리를 감시하고,
/// 플레이어가 포탑의 실제 공격 사거리(BasicAttack.Range 스탯) 안에 있으면
/// 해당 포탑과 플레이어에게 공격속도 버프를 적용합니다.
/// </summary>
public class TurretProximityBuff : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float _attackSpeedBonus = 0.3f;

    private struct Entry
    {
        public TurretController turret;
        public BuffController ctrl;
        public BuffInstanceHandle playerHandle, turretHandle;
        public bool isActive;
    }

    private Entry[] _entries;
    private BuffController _playerCtrl;
    private BuffDescriptor _desc;
    private bool _initialized;

    void Awake()
    {
        _desc = new BuffDescriptor
        {
            displayName = "Turret Proximity",
            buffType = BuffType.LogicDriven,
            buffTarget = BuffTarget.NotSpecified,
            buffCategory = StatCategory.BasicAttack,
            buffStat = Stat.AttackSpeed,
            buffOperation = BuffOperation.Multiplicative,
            value = _attackSpeedBonus,
            duration = 0f
        };
    }

    void Update()
    {
        if (!_initialized) { TryInitialize(); return; }

        // [메모리 누수 방지 및 플레이어 갱신 안전장치]
        PlayerController currentPlayer = Managers.Instance?.PlayerCtrl;
        BuffController currentCtrl = currentPlayer != null && currentPlayer.isActiveAndEnabled 
            ? currentPlayer.GetComponent<BuffController>() 
            : null;

        if (_playerCtrl != currentCtrl)
        {
            // 플레이어가 파괴/교체되었을 때 활성화되어 있던 모든 근접 버프 해제
            if (_entries != null)
            {
                for (int i = 0; i < _entries.Length; i++)
                    if (_entries[i].isActive) Release(ref _entries[i]);
            }
            _playerCtrl = currentCtrl;
            _initialized = false; // 포탑 컴포넌트들도 안전하게 재참조하도록 리셋
            return;
        }

        if (_playerCtrl == null) return;

        Vector2 playerPos = _playerCtrl.transform.position;

        for (int i = 0; i < _entries.Length; i++)
        {
            if (_entries[i].ctrl == null || !_entries[i].ctrl.isActiveAndEnabled)
            {
                if (_entries[i].isActive) Release(ref _entries[i]);
                _entries[i].ctrl = null; // 강한 참조 해제하여 GC 누수 방지
                _entries[i].turret = null;
                continue;
            }

            // 사망한 포탑은 기존 근접 버프를 즉시 해제하고 새 버프도 획득하지 않는다.
            if (_entries[i].turret == null || !_entries[i].turret.isAlive)
            {
                if (_entries[i].isActive) Release(ref _entries[i]);
                continue;
            }

            // 포탑의 현재 사거리를 매 프레임 조회 (사거리 버프/렐릭으로 변동 가능)
            if (_entries[i].turret.stat == null ||
                !_entries[i].turret.stat.TryGetStat(new StatKey(StatCategory.BasicAttack, Stat.Range), out float range))
            {
                if (_entries[i].isActive) Release(ref _entries[i]);
                continue;
            }

            float sqrDist = ((Vector2)_entries[i].ctrl.transform.position - playerPos).sqrMagnitude;
            if (sqrDist <= range * range && !_entries[i].isActive) Acquire(ref _entries[i]);
            else if (sqrDist > range * range && _entries[i].isActive) Release(ref _entries[i]);
        }
    }

    void OnDisable()
    {
        if (_entries == null) return;
        for (int i = 0; i < _entries.Length; i++)
            if (_entries[i].isActive) Release(ref _entries[i]);

        _initialized = false;
        _playerCtrl = null;
        _entries = null;
    }

    void OnDestroy()
    {
        OnDisable();
    }

    private void TryInitialize()
    {
        if (Managers.Instance?.PlayerCtrl == null || Managers.turretManager?.turrets == null || Managers.buffManager == null)
            return;

        _playerCtrl = Resolve(Managers.Instance.PlayerCtrl);
        var turrets = Managers.turretManager.turrets;
        _entries = new Entry[turrets.Length];
        for (int i = 0; i < turrets.Length; i++)
        {
            _entries[i].turret = turrets[i];
            _entries[i].ctrl = turrets[i] != null ? Resolve(turrets[i]) : null;
        }

        _initialized = true;
    }

    private void Acquire(ref Entry e)
    {
        if (Managers.buffManager == null) return;

        e.playerHandle = Managers.buffManager.ApplyLogicDrivenBuff(_desc, _playerCtrl);
        e.turretHandle = Managers.buffManager.ApplyLogicDrivenBuff(_desc, e.ctrl);
        e.isActive = e.playerHandle.IsValid && e.turretHandle.IsValid;

        if (!e.isActive) Release(ref e);
    }

    private void Release(ref Entry e)
    {
        if (Managers.buffManager != null)
        {
            if (e.playerHandle.IsValid) Managers.buffManager.RemoveLogicDrivenBuff(e.playerHandle);
            if (e.turretHandle.IsValid) Managers.buffManager.RemoveLogicDrivenBuff(e.turretHandle);
        }
        e.playerHandle = BuffInstanceHandle.Invalid;
        e.turretHandle = BuffInstanceHandle.Invalid;
        e.isActive = false;
    }

    private static BuffController Resolve(UnitController unit)
    {
        BuffController ctrl = unit.GetComponent<BuffController>();
        return ctrl != null ? ctrl : unit.gameObject.AddComponent<BuffController>();
    }
}
