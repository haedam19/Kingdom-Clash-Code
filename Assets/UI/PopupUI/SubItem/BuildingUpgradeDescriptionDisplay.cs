using TMPro;
using UnityEngine;

/// <summary>
/// 건물 업그레이드 UI에 다음 업그레이드 효과를 표시합니다.
/// 초기 표시는 TurretManager의 레벨을 기준으로 맞추고, 이후 구매는 UpgradeChain 이벤트로 갱신합니다.
/// </summary>
public class BuildingUpgradeDescriptionDisplay : MonoBehaviour
{
    private static readonly string[] NexusUpgradeDescriptions =
    {
        "Max Health +5%",
        "Max Health +5%\nAetherling spawn interval -10%",
        "Max Health +5%\nAetherlings spawned per lane +1"
    };

    private static readonly string[] TurretUpgradeDescriptions =
    {
        "Max Health +5%\nAttack Speed +10%",
        "Max Health +10%\nAttack Damage +30%",
        "Max Health +15%\nHealth regeneration +0.25% per second"
    };

    [Header("업그레이드 체인")]
    [SerializeField] private UpgradeChain _nexusUpgradeChain;
    [SerializeField] private UpgradeChain _turretUpgradeChain;

    [Header("설명 텍스트")]
    [SerializeField] private TextMeshProUGUI _nexusDescriptionText;
    [SerializeField] private TextMeshProUGUI _turretDescriptionText;

    private int _lastNexusLevel = int.MinValue;
    private int _lastTurretLevel = int.MinValue;

    void OnEnable()
    {
        _lastNexusLevel = int.MinValue;
        _lastTurretLevel = int.MinValue;

        if (_nexusUpgradeChain != null)
            _nexusUpgradeChain.Upgraded += HandleNexusUpgraded;

        if (_turretUpgradeChain != null)
            _turretUpgradeChain.Upgraded += HandleTurretUpgraded;

        RefreshDescriptions();
    }

    void OnDisable()
    {
        if (_nexusUpgradeChain != null)
            _nexusUpgradeChain.Upgraded -= HandleNexusUpgraded;

        if (_turretUpgradeChain != null)
            _turretUpgradeChain.Upgraded -= HandleTurretUpgraded;
    }

    private void HandleNexusUpgraded(int purchasedCellIndex)
    {
        RefreshText(_nexusDescriptionText, NexusUpgradeDescriptions, purchasedCellIndex + 1, ref _lastNexusLevel);
    }

    private void HandleTurretUpgraded(int purchasedCellIndex)
    {
        RefreshText(_turretDescriptionText, TurretUpgradeDescriptions, purchasedCellIndex + 1, ref _lastTurretLevel);
    }

    private void RefreshDescriptions()
    {
        TurretManager manager = Managers.turretManager;
        if (manager == null)
        {
            RefreshText(_nexusDescriptionText, NexusUpgradeDescriptions, int.MaxValue, ref _lastNexusLevel);
            RefreshText(_turretDescriptionText, TurretUpgradeDescriptions, int.MaxValue, ref _lastTurretLevel);
            return;
        }

        RefreshText(_nexusDescriptionText, NexusUpgradeDescriptions, manager.NexusLevel, ref _lastNexusLevel);
        RefreshText(_turretDescriptionText, TurretUpgradeDescriptions, manager.TurretLevel, ref _lastTurretLevel);
    }

    private static void RefreshText(TextMeshProUGUI text, string[] descriptions, int level, ref int lastLevel)
    {
        if (text == null || level == lastLevel)
            return;

        lastLevel = level;
        text.text = GetDescription(descriptions, level);
    }

    private static string GetDescription(string[] descriptions, int level)
    {
        if (descriptions == null || level < 0 || level >= descriptions.Length)
            return string.Empty;

        return descriptions[level];
    }
}
