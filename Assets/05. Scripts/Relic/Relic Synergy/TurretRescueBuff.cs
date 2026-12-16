using UnityEngine;
using BuffSystem;
using StatSystem;

/// <summary>
/// 체력이 일정 비율 이하인 포탑이 일정 거리 안에 있고, 그 포탑을 향해 이동할 때
/// 플레이어의 이동 속도를 증가시킵니다. 제3의 게임오브젝트에 부착하여 관리합니다.
/// </summary>
public class TurretRescueBuff : MonoBehaviour
{
    [Header("Rescue Conditions")]
    [Tooltip("포탑 체력 비율 임계값 (예: 0.4 = 체력 40% 이하일 때)")]
    [Range(0f, 1f)]
    [SerializeField] private float _healthThreshold = 0.4f;

    [Tooltip("포탑 방향 이동 판정 문턱값 (내적값, 1에 가까울수록 포탑과 완전히 일치하는 방향으로 이동해야 함. 0.5 = 약 ±60도 이내)")]
    [Range(-1f, 1f)]
    [SerializeField] private float _dotThreshold = 0.5f;

    [Tooltip("구출 판정 최대 거리 (월드 유닛). 이 거리보다 먼 포탑은 방향이 맞아도 버프를 발동시키지 않음. (참고: 메인 카메라 가로 시야 폭이 100 조금 넘음)")]
    [SerializeField] private float _distThreshold = 50f;

    [Header("Buff Settings")]
    [Tooltip("이동 속도 증가량 (Multiplicative, 예: 0.3 = +30%)")]
    [SerializeField] private float _moveSpeedBonus = 0.3f;

    private BuffInstanceHandle _buffHandle = BuffInstanceHandle.Invalid;
    private BuffController _playerBuffCtrl;
    private BuffDescriptor _desc;
    private bool _initialized;

    void Awake()
    {
        _desc = new BuffDescriptor
        {
            displayName = "Rescue Move Speed",
            buffType = BuffType.LogicDriven,
            buffTarget = BuffTarget.NotSpecified,
            buffCategory = StatCategory.BaseStat,
            buffStat = Stat.MovementSpeed,
            buffOperation = BuffOperation.Multiplicative,
            value = _moveSpeedBonus,
            duration = 0f
        };
    }

    void Update()
    {
        if (!_initialized) { TryInitialize(); return; }

        if (_playerBuffCtrl == null || !_playerBuffCtrl.isActiveAndEnabled)
        {
            if (_buffHandle.IsValid) Release();
            _playerBuffCtrl = Resolve(Managers.Instance?.PlayerCtrl);
            if (_playerBuffCtrl == null) return;
        }

        bool shouldBuff = CheckRescueCondition();

        if (shouldBuff && !_buffHandle.IsValid)
        {
            Acquire();
        }
        else if (!shouldBuff && _buffHandle.IsValid)
        {
            Release();
        }
    }

    void OnDisable()
    {
        if (_buffHandle.IsValid) Release();
        _initialized = false;
        _playerBuffCtrl = null;
    }

    void OnDestroy()
    {
        if (_buffHandle.IsValid) Release();
        _playerBuffCtrl = null;
    }

    private void TryInitialize()
    {
        if (Managers.Instance?.PlayerCtrl != null && Managers.turretManager?.turrets != null && Managers.buffManager != null)
        {
            _playerBuffCtrl = Resolve(Managers.Instance.PlayerCtrl);
            _initialized = true;
        }
    }

    /// <summary>
    /// 플레이어의 엄밀한 이동 상태(정지 확인 및 가고자 하는 방향 벡터)를 판별합니다.
    /// </summary>
    private bool GetPlayerMovement(PlayerController player, out Vector2 moveDirection)
    {
        moveDirection = Vector2.zero;
        if (player == null || !player.isAlive) return false;

        // 1. A* 길찾기 무버 컴포넌트가 이동 중인 경우
        TilemapAStarClickMover clickMover = player.GetComponent<TilemapAStarClickMover>();
        if (clickMover != null && clickMover.IsPathMoving)
        {
            moveDirection = clickMover.CurrentMoveDirection;
            return true;
        }

        // 2. 레거시 클릭 이동 또는 컨트롤러 내 자체적인 isMoving 플래그 활성화 상태인 경우
        if (player.isMoving)
        {
            if (player.rb != null && player.rb.velocity.sqrMagnitude > 0.01f)
            {
                moveDirection = player.rb.velocity.normalized;
            }
            else
            {
                // 타겟 방향이 있으나 아직 정지 관성이 남아있지 않은 경우 등을 위해 전방 방향 추정
                moveDirection = player.transform.right; // fallback
            }
            return true;
        }

        // 3. 물리적인 강제 이동(넉백, 대시 등)이 있는 상태
        if (player.rb != null && player.rb.velocity.sqrMagnitude > 0.01f)
        {
            moveDirection = player.rb.velocity.normalized;
            return true;
        }

        return false;
    }

    private bool CheckRescueCondition()
    {
        PlayerController player = Managers.Instance.PlayerCtrl;
        if (player == null) return false;

        // 플레이어의 실제 이동 상태 및 이동 방향 획득 (정지 상태 검증 우회)
        if (!GetPlayerMovement(player, out Vector2 moveDirection)) return false;

        Vector2 playerPos = player.transform.position;
        TurretController[] turrets = Managers.turretManager.turrets;

        for (int i = 0; i < turrets.Length; i++)
        {
            TurretController turret = turrets[i];
            if (turret == null || !turret.isAlive) continue;

            // 1. 포탑 체력 비율 검증
            float hpRate = turret.health / turret.MaxHealth;
            if (hpRate > _healthThreshold) continue;

            // 2. 포탑과의 거리 검증
            Vector2 toTurret = (Vector2)turret.transform.position - playerPos;
            if (toTurret.sqrMagnitude > _distThreshold * _distThreshold) continue;

            // 3. 이동 방향과 포탑 방향의 내적 비교
            Vector2 dirToTurret = toTurret.normalized;
            float dot = Vector2.Dot(moveDirection.normalized, dirToTurret);

            if (dot >= _dotThreshold)
            {
                return true;
            }
        }

        return false;
    }

    private void Acquire()
    {
        if (Managers.buffManager == null) return;
        _buffHandle = Managers.buffManager.ApplyLogicDrivenBuff(_desc, _playerBuffCtrl);
    }

    private void Release()
    {
        if (Managers.buffManager != null && _buffHandle.IsValid)
        {
            Managers.buffManager.RemoveLogicDrivenBuff(_buffHandle);
        }
        _buffHandle = BuffInstanceHandle.Invalid;
    }

    private static BuffController Resolve(UnitController unit)
    {
        if (unit == null) return null;
        BuffController ctrl = unit.GetComponent<BuffController>();
        return ctrl != null ? ctrl : unit.gameObject.AddComponent<BuffController>();
    }
}
