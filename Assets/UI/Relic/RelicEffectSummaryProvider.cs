using System.Collections.Generic;
using BuffSystem;
using StatSystem;

/// <summary>장착 렐릭의 직접 기여만 집계합니다. 다른 버프와 조건부 공명을 합산하지 않습니다.</summary>
public sealed class RelicEffectSummaryProvider
{
    public List<string> Build(RelicManager manager)
    {
        Dictionary<(BuffTarget, StatCategory, Stat, BuffOperation), float> totals =
            new Dictionary<(BuffTarget, StatCategory, Stat, BuffOperation), float>();
        List<string> conditional = new List<string>();
        foreach (int? id in manager.EquippedRelicSlots)
        {
            if (!id.HasValue || !manager.relicDataTable.TryGetValue(id.Value, out Relic relic)) continue;
            foreach (BuffDescriptor buff in relic.buffs)
            {
                if (buff.buffType != BuffType.Global || buff.duration > 0)
                {
                    conditional.Add($"{relic.name}: {relic.description}");
                    break;
                }
            }
            foreach (BuffDescriptor buff in relic.buffs)
            {
                if (buff.buffType != BuffType.Global || buff.duration > 0) continue;
                var key = (buff.buffTarget, buff.buffCategory, buff.buffStat, buff.buffOperation);
                totals.TryGetValue(key, out float value);
                totals[key] = value + buff.value;
            }
        }
        List<string> rows = new List<string>();
        foreach (KeyValuePair<(BuffTarget, StatCategory, Stat, BuffOperation), float> entry in totals)
        {
            rows.Add(FormatRow(entry.Key.Item1, entry.Key.Item2, entry.Key.Item3, entry.Key.Item4, entry.Value));
        }
        rows.Sort(System.StringComparer.Ordinal);
        conditional.Sort(System.StringComparer.Ordinal);
        foreach (string row in conditional) rows.Add($"Conditional: {row}");
        return rows;
    }

    private static string Signed(float value) => value.ToString("+0.##;-0.##;0", System.Globalization.CultureInfo.InvariantCulture);
    private static bool IsRate(Stat stat) => stat == Stat.HealthRegen || stat == Stat.GlobalCostDiscountRate
        || stat == Stat.MercenaryCostDiscountRate || stat == Stat.CombatGoldGainMultiplier
        || stat == Stat.GlobalGoldGainMultiplier || stat == Stat.MercenaryGoldRefundOnDeathRate;

    private static string FormatRow(BuffTarget target, StatCategory category, Stat stat, BuffOperation operation, float value)
    {
        if (stat == Stat.GoldBasedBonusDamageRate)
        {
            if (value == 0f)
                return "All attacks deal 0 bonus damage from held Gold.";

            string goldPerDamage = (1d / System.Math.Abs(value))
                .ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
            return $"All attacks deal {Signed(System.Math.Sign(value))} bonus damage per {goldPerDamage} Gold held.";
        }

        bool rate = operation == BuffOperation.Multiplicative || IsRate(stat);
        // 할인율은 비용 감소량으로 표시합니다.
        float displayValue = stat == Stat.GlobalCostDiscountRate || stat == Stat.MercenaryCostDiscountRate
            ? -value : value;
        string amount = Signed(rate ? displayValue * 100 : displayValue) + (rate ? "%" : "");
        string effect = $"{StatName(stat)} {amount}";
        if (category == StatCategory.Economy)
            return effect;

        string targetName = RelicUIFormat.Category(target.ToString());
        if (category == StatCategory.BasicAttack || category == StatCategory.BaseStat)
            return $"{targetName} {effect}";

        return $"{targetName} {category} {effect}";
    }

    private static string StatName(Stat stat)
    {
        switch (stat)
        {
            case Stat.Damage: return "Damage";
            case Stat.AttackSpeed: return "Attack Speed";
            case Stat.MaxHealth: return "Max Health";
            case Stat.HealthRegen: return "Health Regeneration";
            case Stat.Range: return "Attack Range";
            case Stat.MovementSpeed: return "Move Speed";
            case Stat.GlobalCostDiscountRate: return "All Gold Costs";
            case Stat.MercenaryCostDiscountRate: return "Mercenary Hiring Cost";
            case Stat.MercenaryExtraSpawnCount: return "Extra Mercenaries When Hired";
            case Stat.CombatGoldGainMultiplier: return "Gold Gained from Kills and Gold Drops";
            case Stat.GlobalGoldGainMultiplier: return "All Gold Gained";
            default: return stat.ToString();
        }
    }
}
