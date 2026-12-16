using TMPro;
using UnityEngine;

public class BuildingUpgradeLevelDisplay : MonoBehaviour
{
    [Header("업그레이드 체인")]
    [SerializeField] private UpgradeChain _nexusUpgradeChain;
    [SerializeField] private UpgradeChain _turretUpgradeChain;

    [Header("레벨 텍스트")]
    [SerializeField] private TextMeshProUGUI _nexusLevelText;
    [SerializeField] private TextMeshProUGUI _turretLevelText;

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

        RefreshLevels();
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
        RefreshText(_nexusLevelText, purchasedCellIndex + 1, ref _lastNexusLevel);
    }

    private void HandleTurretUpgraded(int purchasedCellIndex)
    {
        RefreshText(_turretLevelText, purchasedCellIndex + 1, ref _lastTurretLevel);
    }

    private void RefreshLevels()
    {
        TurretManager manager = Managers.turretManager;
        int nexusLevel = manager != null ? manager.NexusLevel : 0;
        int turretLevel = manager != null ? manager.TurretLevel : 0;

        RefreshText(_nexusLevelText, nexusLevel, ref _lastNexusLevel);
        RefreshText(_turretLevelText, turretLevel, ref _lastTurretLevel);
    }

    private static void RefreshText(TextMeshProUGUI text, int level, ref int lastLevel)
    {
        if (text == null || level == lastLevel)
            return;

        lastLevel = level;
        text.text = $"Lv. {Mathf.Max(0, level)}";
    }
}
