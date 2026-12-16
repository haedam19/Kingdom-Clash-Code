using StatSystem;
using System.Collections.Generic;
using UnityEngine;

public class TurretManager : MonoBehaviour
{
    public enum TurretID
    {
        Nexus,
        TopInner,
        TopOuter,
        BottomInner,
        BottomOuter
    }

    public TurretController TopInner;
    public TurretController TopOuter;
    public TurretController BottomInner;
    public TurretController BottomOuter;
    public NexusController Nexus;

    public int TurretLevel = 0;
    public int NexusLevel = 0;

    const float TurretRevivalCostMultiplier = 2.0f; // 부활 비용은 회복 비용의 2배로 설정
    public int TurretHealCost = 500;
    public int NexusHealCost = 1000;

    public int[] TurretUpgradeCost = { 200, 300, 400 };
    public int[] NexusUpgradeCost = { 200, 300, 400 };

    public int[] TurretDamage = { 3, 5, 10, 10 };

    public TurretController[] turrets = null;

    private const float NexusMaxHealthBonusPerLevel = 0.05f;
    private const float NexusSpawnIntervalBonusAtLevel2 = -0.10f;
    private const int NexusExtraSpawnCountAtLevel3 = 1;
    private const float TurretAttackSpeedBonusAtLevel1 = 0.10f;
    private const float TurretDamageBonusAtLevel2 = 0.30f;
    private const float TurretHealthRegenAtLevel3 = 0.25f;

    private static readonly float[] TurretMaxHealthBonusByLevel = { 0f, 0.05f, 0.15f, 0.30f };
    private static readonly StatKey TurretMaxHealthKey = new StatKey(StatCategory.BaseStat, Stat.MaxHealth);
    private static readonly StatKey TurretDamageKey = new StatKey(StatCategory.BasicAttack, Stat.Damage);
    private static readonly StatKey TurretAttackSpeedKey = new StatKey(StatCategory.BasicAttack, Stat.AttackSpeed);
    private static readonly StatKey TurretHealthRegenKey = new StatKey(StatCategory.BaseStat, Stat.HealthRegen);
    private static readonly StatKey NexusMaxHealthKey = new StatKey(StatCategory.BaseStat, Stat.MaxHealth);
    private static readonly StatKey NexusSpawnIntervalKey = new StatKey(StatCategory.Spawn, Stat.MinionSpawnInterval);
    private static readonly StatKey NexusSpawnCountKey = new StatKey(StatCategory.Spawn, Stat.MinionSpawnCountPerLane);

    private readonly Dictionary<TurretController, int> turretMaxHealthModifierIds = new Dictionary<TurretController, int>();
    private readonly Dictionary<TurretController, int> turretDamageModifierIds = new Dictionary<TurretController, int>();
    private readonly Dictionary<TurretController, int> turretAttackSpeedModifierIds = new Dictionary<TurretController, int>();
    private readonly Dictionary<TurretController, int> turretHealthRegenModifierIds = new Dictionary<TurretController, int>();

    private int nexusMaxHealthModifierId = -1;
    private int nexusSpawnIntervalModifierId = -1;
    private int nexusSpawnCountModifierId = -1;

    public void Start()
    {
        EnsureTurretArray();
    }

    // 비용 조회는 아래 메서드로 통일한다. 표시가와 결제가가 어긋나지 않도록 할인 적용 최종가를 돌려준다.
    public int GetTurretHealCost() => CostPolicy.ApplyGlobalDiscount(TurretHealCost);

    public int GetNexusHealCost() => CostPolicy.ApplyGlobalDiscount(NexusHealCost);

    public int GetTurretReviveCost() => CostPolicy.ApplyGlobalDiscount((int)(TurretHealCost * TurretRevivalCostMultiplier));


    public int GetTurretUpgradeCost()
    {
        if (TurretLevel >= TurretUpgradeCost.Length)
            return -1;

        return CostPolicy.ApplyGlobalDiscount(TurretUpgradeCost[TurretLevel]);
    }

    public int GetNexusUpgradeCost()
    {
        if (NexusLevel >= NexusUpgradeCost.Length)
            return -1;

        return CostPolicy.ApplyGlobalDiscount(NexusUpgradeCost[NexusLevel]);
    }

    public void TurretUpgrade(int level)
    {
        if (level <= TurretLevel)
            return;

        int maxLevel = Mathf.Min(TurretUpgradeCost.Length, TurretMaxHealthBonusByLevel.Length - 1);
        int targetLevel = Mathf.Clamp(level, 0, maxLevel);
        if (targetLevel <= TurretLevel)
            return;

        if (!ApplyTurretUpgradeModifiers(targetLevel))
            return;

        TurretLevel = targetLevel;
    }

    private bool ApplyTurretUpgradeModifiers(int level)
    {
        EnsureTurretArray();

        foreach (TurretController turret in turrets)
        {
            if (!CanApplyTurretModifiers(turret, level))
                return false;
        }

        foreach (TurretController turret in turrets)
        {
            if (turret != null && !ApplyTurretModifiers(turret, level))
                return false;
        }

        return true;
    }

    private bool CanApplyTurretModifiers(TurretController turret, int level)
    {
        if (turret == null)
            return true;

        IStatComponent turretStat = turret.stat;
        if (turretStat == null)
        {
            Debug.LogWarning($"[TurretManager] {turret.name} stat is not ready. Turret upgrade was skipped.");
            return false;
        }

        if (!CanReadTurretStat(turret, TurretMaxHealthKey))
            return false;

        if (level >= 1 && !CanReadTurretStat(turret, TurretAttackSpeedKey))
            return false;

        if (level >= 2 && !CanReadTurretStat(turret, TurretDamageKey))
            return false;

        if (level >= 3 && !CanReadTurretStat(turret, TurretHealthRegenKey))
            return false;

        return true;
    }

    private bool CanReadTurretStat(TurretController turret, StatKey key)
    {
        if (turret.stat.TryGetStat(key, out float _))
            return true;

        Debug.LogWarning($"[TurretManager] {turret.name} does not support turret upgrade stat: ({key.category}, {key.stat})");
        return false;
    }

    private bool ApplyTurretModifiers(TurretController turret, int level)
    {
        bool success = true;

        success &= ApplyOrUpdateTurretModifier(
            turret,
            turretMaxHealthModifierIds,
            TurretMaxHealthKey,
            StatModifierOperation.Multiplicative,
            TurretMaxHealthBonusByLevel[level]);

        if (level >= 1)
        {
            success &= ApplyOrUpdateTurretModifier(
                turret,
                turretAttackSpeedModifierIds,
                TurretAttackSpeedKey,
                StatModifierOperation.Multiplicative,
                TurretAttackSpeedBonusAtLevel1);
        }

        if (level >= 2)
        {
            success &= ApplyOrUpdateTurretModifier(
                turret,
                turretDamageModifierIds,
                TurretDamageKey,
                StatModifierOperation.Multiplicative,
                TurretDamageBonusAtLevel2);
        }

        if (level >= 3)
        {
            success &= ApplyOrUpdateTurretModifier(
                turret,
                turretHealthRegenModifierIds,
                TurretHealthRegenKey,
                StatModifierOperation.Additive,
                TurretHealthRegenAtLevel3);
        }

        return success;
    }

    private bool ApplyOrUpdateTurretModifier(
        TurretController turret,
        Dictionary<TurretController, int> modifierIds,
        StatKey key,
        StatModifierOperation operation,
        float value)
    {
        if (turret == null)
            return true;

        IStatComponent turretStat = turret.stat;
        if (turretStat == null)
        {
            Debug.LogWarning($"[TurretManager] {turret.name} stat is not ready. Turret upgrade modifier was skipped.");
            return false;
        }

        if (modifierIds.TryGetValue(turret, out int modifierId) &&
            modifierId >= 0 &&
            turretStat.TryFindModifier(key, modifierId, out _, out _))
        {
            return turretStat.UpdateStatModifier(key, modifierId, operation, value);
        }

        int newModifierId = turretStat.ApplyStatModifier(key, operation, value);
        if (newModifierId < 0)
        {
            Debug.LogWarning($"[TurretManager] Failed to apply turret upgrade modifier to {turret.name}: ({key.category}, {key.stat})");
            return false;
        }

        modifierIds[turret] = newModifierId;
        return true;
    }

    public void NexusUpgrade(int level)
    {
        if (level <= NexusLevel)
            return;

        int targetLevel = Mathf.Clamp(level, 0, NexusUpgradeCost.Length);
        if (targetLevel <= NexusLevel)
            return;

        if (Nexus == null || Nexus.stat == null)
        {
            Debug.LogWarning("[TurretManager] Nexus stat is not ready. Nexus upgrade was skipped.");
            return;
        }

        if (!ApplyNexusUpgradeModifiers(targetLevel))
            return;

        NexusLevel = targetLevel;
    }

    public bool IsTurretAlive(TurretID id)
    {
        switch (id)
        {
            case TurretID.Nexus:
                return Nexus != null && Nexus.isAlive;
            case TurretID.TopInner:
                return TopInner != null && TopInner.isAlive;
            case TurretID.TopOuter:
                return TopOuter != null && TopOuter.isAlive;
            case TurretID.BottomInner:
                return BottomInner != null && BottomInner.isAlive;
            case TurretID.BottomOuter:
                return BottomOuter != null && BottomOuter.isAlive;
            default:
                return false;
        }
    }

    public void TryReviveTurret(TurretID id, float percentage)
    {
        TurretController turret;
        switch (id)
        {
            case TurretID.TopInner:
                turret = TopInner;
                break;
            case TurretID.TopOuter:
                turret = TopOuter;
                break;
            case TurretID.BottomInner:
                turret = BottomInner;
                break;
            case TurretID.BottomOuter:
                turret = BottomOuter;
                break;
            case TurretID.Nexus:
            default:
                return;
        }

        turret?.TryRevive(percentage / 100f);
    }

    public void TurretHeal(TurretID id, float percentage)
    {
        if (IsTurretAlive(id) == false)
            return;

        switch (id)
        {
            case TurretID.Nexus:
                Nexus.health = Mathf.Min(Nexus.health + Nexus.MaxHealth * (percentage / 100f), Nexus.MaxHealth);
                Nexus.UpdateHealthBar();
                break;
            case TurretID.TopInner:
                TopInner.health = Mathf.Min(TopInner.health + TopInner.MaxHealth * (percentage / 100f), TopInner.MaxHealth);
                TopInner.UpdateHealthBar();
                break;
            case TurretID.TopOuter:
                TopOuter.health = Mathf.Min(TopOuter.health + TopOuter.MaxHealth * (percentage / 100f), TopOuter.MaxHealth);
                TopOuter.UpdateHealthBar();
                break;
            case TurretID.BottomInner:
                BottomInner.health = Mathf.Min(BottomInner.health + BottomInner.MaxHealth * (percentage / 100f), BottomInner.MaxHealth);
                BottomInner.UpdateHealthBar();
                break;
            case TurretID.BottomOuter:
                BottomOuter.health = Mathf.Min(BottomOuter.health + BottomOuter.MaxHealth * (percentage / 100f), BottomOuter.MaxHealth);
                BottomOuter.UpdateHealthBar();
                break;
        }

    }

    private void EnsureTurretArray()
    {
        if (turrets != null && turrets.Length > 0)
            return;

        turrets = new TurretController[4];
        turrets[0] = TopOuter;
        turrets[1] = TopInner;
        turrets[2] = BottomOuter;
        turrets[3] = BottomInner;
    }

    private bool ApplyNexusUpgradeModifiers(int level)
    {
        bool success = true;

        success &= ApplyOrUpdateNexusModifier(
            ref nexusMaxHealthModifierId,
            NexusMaxHealthKey,
            StatModifierOperation.Multiplicative,
            NexusMaxHealthBonusPerLevel * level);

        if (level >= 2)
        {
            success &= ApplyOrUpdateNexusModifier(
                ref nexusSpawnIntervalModifierId,
                NexusSpawnIntervalKey,
                StatModifierOperation.Multiplicative,
                NexusSpawnIntervalBonusAtLevel2);
        }

        if (level >= 3)
        {
            success &= ApplyOrUpdateNexusModifier(
                ref nexusSpawnCountModifierId,
                NexusSpawnCountKey,
                StatModifierOperation.Additive,
                NexusExtraSpawnCountAtLevel3);
        }

        return success;
    }

    private bool ApplyOrUpdateNexusModifier(ref int modifierId, StatKey key, StatModifierOperation operation, float value)
    {
        IStatComponent nexusStat = Nexus != null ? Nexus.stat : null;
        if (nexusStat == null)
            return false;

        if (modifierId >= 0 && nexusStat.TryFindModifier(key, modifierId, out _, out _))
            return nexusStat.UpdateStatModifier(key, modifierId, operation, value);

        modifierId = nexusStat.ApplyStatModifier(key, operation, value);
        if (modifierId < 0)
        {
            Debug.LogWarning($"[TurretManager] Failed to apply nexus upgrade modifier: ({key.category}, {key.stat})");
            return false;
        }

        return true;
    }
}
