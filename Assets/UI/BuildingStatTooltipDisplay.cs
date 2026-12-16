using StatSystem;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class BuildingStatTooltipDisplay : MonoBehaviour
{
    enum State { ShowingNexus, ShowingTurret, Hidden }

    private const string DetailColor = "#BFC3C9";
    private const float NexusMaxHealthBonusPerLevel = 0.05f;
    private const float NexusSpawnIntervalReductionAtLevel2 = 0.10f;
    private const int NexusSpawnCountBonusAtLevel3 = 1;
    private const float TurretDamageBonusAtLevel2 = 0.30f;
    private const float TurretAttackSpeedBonusAtLevel1 = 0.10f;
    private const float TurretHealthRegenAtLevel3 = 0.25f;
    private const float DefaultTooltipHorizontalPadding = 20f;
    private const float DefaultTooltipVerticalPadding = 20f;

    private static readonly float[] TurretMaxHealthBonusByLevel = { 0f, 0.05f, 0.15f, 0.30f };
    private static readonly string NexusLevelZeroHint =
        $"<color={DetailColor}>Cumulative upgrade bonuses appear here.\nUpgrade the Aether to see them.</color>";
    private static readonly string TurretLevelZeroHint =
        $"<color={DetailColor}>Cumulative upgrade bonuses appear here.\nUpgrade the turrets to see them.</color>";

    private State state = State.Hidden;
    private string lastTooltipText;
    [SerializeField] private GameObject toolTipObject;
    [SerializeField] private TMP_Text tooltipText;

    private void Update()
    {
        if (state != State.Hidden)
            RefreshTooltipText(state);
    }

    public void ShowTooltip(BuildingStatTooltipTrigger.BuildingType type)
    {
        State nextState = State.Hidden;
        switch (type)
        {
            case BuildingStatTooltipTrigger.BuildingType.Nexus:
                nextState = State.ShowingNexus;
                break;
            case BuildingStatTooltipTrigger.BuildingType.Turret:
                nextState = State.ShowingTurret;
                break;
        }

        if (nextState == State.Hidden)
            return;

        state = nextState;

        if (toolTipObject != null)
            toolTipObject.SetActive(true);

        RefreshTooltipText(state);
    }

    public void HideTooltip()
    {
        state = State.Hidden;

        if (toolTipObject != null)
            toolTipObject.SetActive(false);
    }

    private void RefreshTooltipText(State state)
    {
        if (tooltipText == null)
            return;

        TurretManager manager = Managers.turretManager;
        if (manager == null)
        {
            SetTooltipText("Building stats unavailable.");
            return;
        }

        switch (state)
        {
            case State.ShowingNexus:
                SetTooltipText(BuildNexusTooltip(manager));
                break;
            case State.ShowingTurret:
                SetTooltipText(BuildTurretTooltip(manager));
                break;
            case State.Hidden:
                SetTooltipText(string.Empty);
                break;
        }
    }

    private void SetTooltipText(string text)
    {
        tooltipText.text = text;
        if (lastTooltipText == text)
            return;

        lastTooltipText = text;
        ResizeTooltipBackground();
    }

    private void ResizeTooltipBackground()
    {
        RectTransform backgroundRect = GetTooltipBackgroundRect();
        if (backgroundRect == null || tooltipText == null)
            return;

        Vector2 preferredSize = tooltipText.GetPreferredValues(tooltipText.text);
        Vector2 padding = GetTooltipPadding(backgroundRect);

        backgroundRect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            preferredSize.x + padding.x);
        backgroundRect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            preferredSize.y + padding.y);
    }

    private RectTransform GetTooltipBackgroundRect()
    {
        return toolTipObject != null ? toolTipObject.GetComponent<RectTransform>() : null;
    }

    private Vector2 GetTooltipPadding(RectTransform backgroundRect)
    {
        RectTransform textRect = tooltipText.transform as RectTransform;
        if (textRect == null || textRect.parent != backgroundRect)
            return new Vector2(DefaultTooltipHorizontalPadding, DefaultTooltipVerticalPadding);

        float horizontalPadding = textRect.offsetMin.x - textRect.offsetMax.x;
        float verticalPadding = textRect.offsetMin.y - textRect.offsetMax.y;

        return new Vector2(
            Mathf.Max(0f, horizontalPadding),
            Mathf.Max(0f, verticalPadding));
    }

    private static string BuildNexusTooltip(TurretManager manager)
    {
        int level = Mathf.Max(0, manager.NexusLevel);
        if (level == 0)
            return NexusLevelZeroHint;

        NexusController nexus = manager.Nexus;
        NexusStatConfig config = nexus != null ? nexus.StatConfig : null;

        float baseHealth = config != null
            ? config.BaseMaxHealth
            : GetFloatStat(nexus, StatCategory.BaseStat, Stat.MaxHealth);
        float baseSpawnInterval = config != null
            ? config.MinionSpawnInterval
            : GetFloatStat(nexus, StatCategory.Spawn, Stat.MinionSpawnInterval);

        float healthRate = NexusMaxHealthBonusPerLevel * level;
        float spawnIntervalReductionRate = level >= 2 ? NexusSpawnIntervalReductionAtLevel2 : 0f;
        int spawnCountBonus = level >= 3 ? NexusSpawnCountBonusAtLevel3 : 0;

        List<string> lines = new List<string>();
        if (healthRate > 0f)
        {
            float healthBonus = baseHealth * healthRate;
            lines.Add($"Max Health +{FormatPercent(healthRate)} {Detail($"+{FormatNumber(healthBonus)}")}");
        }

        if (spawnIntervalReductionRate > 0f)
        {
            float spawnIntervalReduction = baseSpawnInterval * spawnIntervalReductionRate;
            lines.Add($"Aetherling spawn interval -{FormatPercent(spawnIntervalReductionRate)} {Detail($"-{FormatNumber(spawnIntervalReduction)}s")}");
        }

        if (spawnCountBonus > 0)
            lines.Add($"Aetherlings per lane +{spawnCountBonus}");

        return string.Join("\n", lines);
    }

    private static string BuildTurretTooltip(TurretManager manager)
    {
        int level = Mathf.Max(0, manager.TurretLevel);
        if (level == 0)
            return TurretLevelZeroHint;

        float healthRate = GetTurretHealthRate(level);
        float damageRate = level >= 2 ? TurretDamageBonusAtLevel2 : 0f;
        float attackSpeedRate = level >= 1 ? TurretAttackSpeedBonusAtLevel1 : 0f;
        float healthRegenRate = level >= 3 ? TurretHealthRegenAtLevel3 : 0f;

        List<string> lines = new List<string>();
        if (healthRate > 0f)
            lines.Add($"Max Health +{FormatPercent(healthRate)}");
        if (healthRegenRate > 0f)
            lines.Add($"Health regeneration +{FormatNumber(healthRegenRate)}%/s");
        if (damageRate > 0f)
            lines.Add($"Attack Damage +{FormatPercent(damageRate)}");
        if (attackSpeedRate > 0f)
            lines.Add($"Attack Speed +{FormatPercent(attackSpeedRate)}");

        return string.Join("\n", lines);
    }

    private static float GetTurretHealthRate(int level)
    {
        int index = Mathf.Clamp(level, 0, TurretMaxHealthBonusByLevel.Length - 1);
        return TurretMaxHealthBonusByLevel[index];
    }

    private static float GetFloatStat(UnitController controller, StatCategory category, Stat stat)
    {
        if (controller != null &&
            controller.stat != null &&
            controller.stat.TryGetStat(new StatKey(category, stat), out float value))
        {
            return value;
        }

        return 0f;
    }

    private static string Detail(string text)
    {
        return $"<color={DetailColor}>({text})</color>";
    }

    private static string FormatPercent(float rate)
    {
        return FormatNumber(rate * 100f) + "%";
    }

    private static string FormatNumber(float value)
    {
        return value.ToString("0.##");
    }
}
