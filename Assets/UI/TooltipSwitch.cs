using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using StatSystem;

public class TooltipSwitch : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public enum Content { Q, W, E, R }

    public Content content;
    [SerializeField] GameObject tooltip;
    [SerializeField] TMPro.TMP_Text TMP_ValueDescription;

    public void OnPointerEnter(PointerEventData eventData)
    {
        // Prevent tooltips from interfering with the player's aiming.
        if (!Input.GetMouseButton(0))
        {
            UpdateTooltipDescription();
            tooltip.SetActive(true);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        tooltip.SetActive(false);
    }

    void UpdateTooltipDescription()
    {
        PlayerStatComponent playerStat = Managers.Instance?.PlayerCtrl?.stat as PlayerStatComponent;
        StatCategory? category = content switch
        {
            Content.Q => StatCategory.SkillQ,
            Content.W => StatCategory.SkillW,
            Content.E => StatCategory.SkillE,
            Content.R => StatCategory.SkillR,
            _ => null
        };

        if (playerStat == null || !category.HasValue ||
            !playerStat.TryGetStat(new StatKey(category.Value, Stat.Level), out int level))
        {
            PrintTooltipErrorMessage();
            return;
        }

        List<string> lines = new List<string>();
        switch (content)
        {
            case Content.Q:
                PlayerQSpec qSpec = playerStat.GetPlayerQSpecPayload(level);
                AddStatLine(lines, qSpec.duration, $"- Duration: {qSpec.duration}s");
                AddStatLine(lines, qSpec.damageBonusRate, $"- Basic attack damage: +{qSpec.damageBonusRate * 100f}%");
                AddStatLine(lines, qSpec.moveSpeedBonusRate, $"- Move speed: +{qSpec.moveSpeedBonusRate * 100f}%");
                AddStatLine(lines, qSpec.attackSpeedBonusRate, $"- Attack speed: +{qSpec.attackSpeedBonusRate * 100f}%");
                AddStatLine(lines, qSpec.cooldown, $"- Cooldown: {qSpec.cooldown}s");
                break;

            case Content.W:
                PlayerWSpec wSpec = playerStat.GetPlayerWSpecPayload(level);
                AddStatLine(lines, wSpec.distance, $"- Dash distance: {wSpec.distance}");
                AddStatLine(lines, wSpec.damage, $"- Damage: {wSpec.damage}");
                AddStatLine(lines, wSpec.cooldown, $"- Cooldown: {wSpec.cooldown}s");
                break;

            case Content.E:
                PlayerESpec eSpec = playerStat.GetPlayerESpecPayload(level);
                float mainTargetDamage = eSpec.damage * eSpec.mainTargetDamageRate;
                AddStatLine(lines, eSpec.damage, $"- Damage: {eSpec.damage}");
                AddStatLine(lines, mainTargetDamage, $"- Main target damage: {mainTargetDamage} ({eSpec.mainTargetDamageRate * 100f}%)");
                AddStatLine(lines, eSpec.stunTime, $"- Stun duration: {eSpec.stunTime}s");
                AddStatLine(lines, eSpec.cooldown, $"- Cooldown: {eSpec.cooldown}s");
                break;

            case Content.R:
                PlayerRSpec rSpec = playerStat.GetPlayerRSpecPayload(level);
                AddStatLine(lines, rSpec.shotCounts, $"- Slashes: {rSpec.shotCounts}");
                AddStatLine(lines, rSpec.penetration, $"- Targets per slash: {rSpec.penetration}");
                AddStatLine(lines, rSpec.damage, $"- Damage per slash: {rSpec.damage}");
                AddStatLine(lines, rSpec.cooldown, $"- Cooldown: {rSpec.cooldown}s");
                break;
        }

        TMP_ValueDescription.text = string.Join("\r\n", lines);
    }

    private static void AddStatLine(List<string> lines, float value, string line)
    {
        if (value != 0f)
            lines.Add(line);
    }

    void PrintTooltipErrorMessage()
    {
        TMP_ValueDescription.text = "Failed to load skill tooltip description. Check whether the stat values are being loaded correctly.";
    }
}
