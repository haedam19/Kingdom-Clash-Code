using UnityEngine;

/// <summary>
/// 건물 업그레이드 UI 체인과 실제 건물 업그레이드 로직을 연결합니다.
/// UpgradeChain이 결제를 처리한 뒤 알리는 구매 단계만 받아 게임 상태에 반영합니다.
/// </summary>
[DefaultExecutionOrder(100)]
public class BuildingUpgradeAdapter : MonoBehaviour
{
    [Header("업그레이드 체인")]
    [SerializeField] private UpgradeChain _nexusUpgradeChain;
    [SerializeField] private UpgradeChain _turretUpgradeChain;

    void Start()
    {
        if (_nexusUpgradeChain == null)
        {
            Debug.LogError("[BuildingUpgradeAdapter] Nexus UpgradeChain 참조가 없습니다.");
        }
        else
        {
            _nexusUpgradeChain.Upgraded += HandleNexusUpgraded;
        }

        if (_turretUpgradeChain == null)
        {
            Debug.LogError("[BuildingUpgradeAdapter] Turret UpgradeChain 참조가 없습니다.");
        }
        else
        {
            _turretUpgradeChain.Upgraded += HandleTurretUpgraded;
        }
    }

    void OnDestroy()
    {
        if (_nexusUpgradeChain != null)
            _nexusUpgradeChain.Upgraded -= HandleNexusUpgraded;

        if (_turretUpgradeChain != null)
            _turretUpgradeChain.Upgraded -= HandleTurretUpgraded;
    }

    private void HandleNexusUpgraded(int purchasedCellIndex)
    {
        if (Managers.turretManager == null)
        {
            Debug.LogError("[BuildingUpgradeAdapter] TurretManager를 찾지 못해 넥서스 업그레이드를 적용하지 못했습니다.");
            return;
        }

        Managers.turretManager.NexusUpgrade(purchasedCellIndex + 1);
    }

    private void HandleTurretUpgraded(int purchasedCellIndex)
    {
        if (Managers.turretManager == null)
        {
            Debug.LogError("[BuildingUpgradeAdapter] TurretManager를 찾지 못해 포탑 업그레이드를 적용하지 못했습니다.");
            return;
        }

        Managers.turretManager.TurretUpgrade(purchasedCellIndex + 1);
    }
}
