using UnityEngine;
using BuffSystem;
using StatSystem;

/// <summary>
/// 렐릭 합성 시 일정 시간 동안 플레이어에게 광폭화(공격력 및 이속 증가) 버프를 부여합니다.
/// 합성을 반복함에 따라 최대 3회까지 합연산으로 중첩 적용됩니다.
/// 제3의 게임오브젝트에 부착하여 RelicSynergyChecker에 의해 켜고 꺼지며,
/// 활성화 동안 RelicEvents.SynthesisCompleted를 구독해 합성 완료마다 발동합니다.
/// </summary>
public class RelicSynthesisFrenzy : MonoBehaviour
{
    [Header("Frenzy Timer")]
    [Tooltip("광폭화 지속 시간 (초)")]
    [SerializeField] private float _frenzyDuration = 5f;

    [Header("Attack Damage Settings (Additive)")]
    [Tooltip("공격력 초기 증가량 (합연산)")]
    [SerializeField] private float _initAttackDamage = 10f;
    [Tooltip("공격력 중첩당 추가 증가량 (합연산)")]
    [SerializeField] private float _stackAttackDamage = 5f;

    [Header("Movement Speed Settings (Additive)")]
    [Tooltip("이동속도 초기 증가 계수 (합연산)")]
    [SerializeField] private float _initMoveSpeed = 2f;
    [Tooltip("이동속도 중첩당 추가 증가량 (합연산)")]
    [SerializeField] private float _stackMoveSpeed = 1f;

    private const int MaxStacks = 3;
    private int _currentStack;

    // 버프 핸들 및 타이머
    private BuffInstanceHandle _atkHandle = BuffInstanceHandle.Invalid;
    private BuffInstanceHandle _moveHandle = BuffInstanceHandle.Invalid;
    private float _frenzyTimer;

    // 캐시
    private BuffController _playerBuffCtrl;
    private BuffDescriptor _atkDesc;
    private BuffDescriptor _moveDesc;

    void Awake()
    {
        // 초기 값으로 디스크립터 생성 (합연산 BuffOperation.Additive 사용)
        _atkDesc = new BuffDescriptor
        {
            displayName = "Frenzy Attack Damage",
            buffType = BuffType.LogicDriven,
            buffTarget = BuffTarget.NotSpecified,
            buffCategory = StatCategory.BasicAttack,
            buffStat = Stat.Damage,
            buffOperation = BuffOperation.Additive,
            value = _initAttackDamage,
            duration = 0f
        };

        _moveDesc = new BuffDescriptor
        {
            displayName = "Frenzy Move Speed",
            buffType = BuffType.LogicDriven,
            buffTarget = BuffTarget.NotSpecified,
            buffCategory = StatCategory.BaseStat,
            buffStat = Stat.MovementSpeed,
            buffOperation = BuffOperation.Additive,
            value = _initMoveSpeed,
            duration = 0f
        };
    }

    void Update()
    {
        // [메모리 누수 방지 및 플레이어 갱신 안전장치]
        PlayerController currentPlayer = Managers.Instance?.PlayerCtrl;
        BuffController currentCtrl = currentPlayer != null && currentPlayer.isActiveAndEnabled 
            ? currentPlayer.GetComponent<BuffController>() 
            : null;

        if (_playerBuffCtrl != currentCtrl)
        {
            ReleaseFrenzy();
            _playerBuffCtrl = currentCtrl;
        }

        // 광폭화 타이머 처리
        if (_frenzyTimer > 0f)
        {
            _frenzyTimer -= Time.deltaTime;
            if (_frenzyTimer <= 0f)
            {
                ReleaseFrenzy();
            }
        }
    }

    void OnEnable()
    {
        // 시너지 활성화 동안만 합성 이벤트를 수신한다
        RelicEvents.SynthesisCompleted += HandleSynthesisCompleted;
    }

    void OnDisable()
    {
        RelicEvents.SynthesisCompleted -= HandleSynthesisCompleted;

        // 시너지가 비활성화되면 즉시 해제 및 모든 상태 리셋
        ReleaseFrenzy();
        _playerBuffCtrl = null;
    }

    /// <summary>
    /// 렐릭 합성이 일어났을 때 광폭화를 발동시킵니다. (RelicEvents.SynthesisCompleted 구독)
    /// 최대 3스택까지 수치를 갱신하며 지속시간을 리프레시합니다.
    /// </summary>
    public void TriggerFrenzy()
    {
        // 시너지 체커에 의해 이 컴포넌트가 활성화(enabled)되어 있을 때만 동작
        if (!isActiveAndEnabled) return;

        if (_playerBuffCtrl == null)
        {
            PlayerController currentPlayer = Managers.Instance?.PlayerCtrl;
            if (currentPlayer != null)
            {
                _playerBuffCtrl = Resolve(currentPlayer);
            }
        }

        if (_playerBuffCtrl == null) return;

        if (_currentStack == 0)
        {
            // 1스택: 신규 등록
            _currentStack = 1;

            _atkDesc.value = _initAttackDamage;
            _moveDesc.value = _initMoveSpeed;

            _atkHandle = Managers.buffManager.ApplyLogicDrivenBuff(_atkDesc, _playerBuffCtrl);
            _moveHandle = Managers.buffManager.ApplyLogicDrivenBuff(_moveDesc, _playerBuffCtrl);
        }
        else
        {
            // 중첩 증가 (최대 3회 제한)
            if (_currentStack < MaxStacks)
            {
                _currentStack++;
            }

            // 계수식 계산: 초기치 + (증분 * (스택 - 1))
            float newAtkValue = _initAttackDamage + (_stackAttackDamage * (_currentStack - 1));
            float newMoveValue = _initMoveSpeed + (_stackMoveSpeed * (_currentStack - 1));

            // 버프 수치 실시간 업데이트 및 리프레시
            Managers.buffManager.UpdateLogicDrivenBuffValue(_atkHandle, newAtkValue, true);
            Managers.buffManager.UpdateLogicDrivenBuffValue(_moveHandle, newMoveValue, true);
        }

        _frenzyTimer = _frenzyDuration;
    }

    private void HandleSynthesisCompleted(RelicEvents.SynthesisResult result)
    {
        TriggerFrenzy();
    }

    private void ReleaseFrenzy()
    {
        if (Managers.buffManager != null)
        {
            if (_atkHandle.IsValid) Managers.buffManager.RemoveLogicDrivenBuff(_atkHandle);
            if (_moveHandle.IsValid) Managers.buffManager.RemoveLogicDrivenBuff(_moveHandle);
        }

        _atkHandle = BuffInstanceHandle.Invalid;
        _moveHandle = BuffInstanceHandle.Invalid;
        _frenzyTimer = 0f;
        _currentStack = 0;
    }

    private static BuffController Resolve(UnitController unit)
    {
        if (unit == null) return null;
        BuffController ctrl = unit.GetComponent<BuffController>();
        return ctrl != null ? ctrl : unit.gameObject.AddComponent<BuffController>();
    }
}
