using StatSystem;
using System.Collections.Generic;
using UnityEngine;

public class BossStatComponent : StatComponentBase, IStatComponent
{
    private const int AutoAttackSlot = 0;
    private const int Skill1Slot = 1;
    private const int Skill2Slot = 2;
    private const int Skill3Slot = 3;

    private static readonly Dictionary<StatKey, RuntimeStatValueType> SupportedRuntimeStats = new Dictionary<StatKey, RuntimeStatValueType>
    {
        { new StatKey(StatCategory.BaseStat, Stat.TargetingPriority), RuntimeStatValueType.Int },

        { new StatKey(StatCategory.BaseStat, Stat.MaxHealth), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BaseStat, Stat.HealthRegen), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BaseStat, Stat.MovementSpeed), RuntimeStatValueType.Float },

        { new StatKey(StatCategory.BasicAttack, Stat.Damage), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BasicAttack, Stat.AttackSpeed), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BasicAttack, Stat.Range), RuntimeStatValueType.Float },

        { new StatKey(StatCategory.BossSkill1, Stat.Damage), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BossSkill1, Stat.Distance), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BossSkill1, Stat.Duration), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BossSkill1, Stat.Cooldown), RuntimeStatValueType.Float },

        { new StatKey(StatCategory.BossSkill2, Stat.Damage), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BossSkill2, Stat.Distance), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BossSkill2, Stat.Cooldown), RuntimeStatValueType.Float },

        { new StatKey(StatCategory.BossSkill3, Stat.Damage), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BossSkill3, Stat.Distance), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BossSkill3, Stat.Cooldown), RuntimeStatValueType.Float },

        { new StatKey(StatCategory.Economy, Stat.Cost), RuntimeStatValueType.Float },
    };

    [SerializeField] private BossStatConfig bossStatConfig;

    [Header("Skill 1")]
    [SerializeField] private float skill1Damage;
    [SerializeField] private float skill1Distance;
    [SerializeField] private float skill1Duration;
    [SerializeField] private float skill1Cooldown;

    [Header("Skill 2")]
    [SerializeField] private float skill2Damage;
    [SerializeField] private float skill2Distance;
    [SerializeField] private float skill2Cooldown;

    [Header("Skill 3")]
    [SerializeField] private float skill3Damage;
    [SerializeField] private float skill3Distance;
    [SerializeField] private float skill3Cooldown;

    [Header("Economy")]
    [SerializeField] private float cost;

    public bool Init(UnitStatConfig statConfig)
    {
        bossStatConfig = statConfig as BossStatConfig;
        if (bossStatConfig == null)
        {
            Debug.LogError($"[BossStatComponent] Invalid config type: {statConfig?.GetType()}");
            return false;
        }

        modifiers.Clear();

        targetingPriority = bossStatConfig.TargetingPriority;
        MaxHealth = bossStatConfig.BaseMaxHealth;
        healthRegen = bossStatConfig.BaseHealthRegen;
        movementSpeed = bossStatConfig.BaseMovementSpeed;
        BasicAttackDamage = bossStatConfig.BaseBasicAttackDamage;
        BasicAttackSpeed = bossStatConfig.BaseBasicAttackSpeed;
        BasicAttackRange = bossStatConfig.BaseBasicAttackRange;

        skill1Damage = bossStatConfig.Skill1Damage;
        skill1Distance = bossStatConfig.Skill1Distance;
        skill1Duration = bossStatConfig.Skill1Duration;
        skill1Cooldown = Mathf.Max(bossStatConfig.Skill1Cooldown, MinCooldown);

        skill2Damage = bossStatConfig.Skill2Damage;
        skill2Distance = bossStatConfig.Skill2Distance;
        skill2Cooldown = Mathf.Max(bossStatConfig.Skill2Cooldown, MinCooldown);

        skill3Damage = bossStatConfig.Skill3Damage;
        skill3Distance = bossStatConfig.Skill3Distance;
        skill3Cooldown = Mathf.Max(bossStatConfig.Skill3Cooldown, MinCooldown);

        cost = bossStatConfig.BaseCost;
        return true;
    }

    public bool TryGetStat<T>(StatKey key, out T value)
    {
        value = default;

        if (!TryGetRuntimeStatValueType(key, out RuntimeStatValueType valueType))
            return false;

        if (typeof(T) == typeof(int))
        {
            if (valueType != RuntimeStatValueType.Int)
            {
                Debug.LogWarning($"[BossStatComponent] Type mismatch for stat ({key.category}, {key.stat}). Requested int, actual {valueType}.");
                return false;
            }

            if (!TryResolveFinalIntStat(key, out int resolved))
                return false;

            value = (T)(object)resolved;
            return true;
        }

        if (typeof(T) == typeof(float))
        {
            if (valueType != RuntimeStatValueType.Float)
            {
                Debug.LogWarning($"[BossStatComponent] Type mismatch for stat ({key.category}, {key.stat}). Requested float, actual {valueType}.");
                return false;
            }

            if (!TryResolveFinalFloatStat(key, out float resolved))
                return false;

            value = (T)(object)resolved;
            return true;
        }

        Debug.LogWarning($"[BossStatComponent] Unsupported stat type request: {typeof(T).Name}.");
        return false;
    }

    public int ApplyStatModifier(StatKey key, StatModifierOperation op, float value)
    {
        if (!IsSupportedRuntimeStatKey(key))
            return -1;

        if (!modifiers.TryGetValue(key, out List<StatModifier> statModifiers) || statModifiers == null)
        {
            statModifiers = new List<StatModifier>();
            modifiers[key] = statModifiers;
        }

        StatModifier modifier = new StatModifier(op, value);
        int modifierId = modifier.id;
        statModifiers.Add(modifier);
        UpdateStatCache(key);
        return modifierId;
    }

    public bool RemoveStatModifier(StatKey key, int modifierId)
    {
        if (!IsSupportedRuntimeStatKey(key))
            return false;

        if (!modifiers.TryGetValue(key, out List<StatModifier> statModifiers) || statModifiers == null)
            return false;

        int index = statModifiers.FindIndex(mod => mod.id == modifierId);
        if (index < 0)
            return false;

        statModifiers.RemoveAt(index);
        UpdateStatCache(key);
        return true;
    }

    public bool UpdateStatModifier(StatKey key, int modifierId, StatModifierOperation newOp, float newValue)
    {
        if (!IsSupportedRuntimeStatKey(key))
            return false;

        if (!modifiers.TryGetValue(key, out List<StatModifier> statModifiers) || statModifiers == null)
            return false;

        int index = statModifiers.FindIndex(mod => mod.id == modifierId);
        if (index < 0)
            return false;

        StatModifier current = statModifiers[index];
        statModifiers[index] = new StatModifier(current.id, newOp, newValue);
        UpdateStatCache(key);
        return true;
    }

    protected override void UpdateStatCache(StatKey key)
    {
        switch (key.category, key.stat)
        {
            case (StatCategory.BaseStat, Stat.TargetingPriority):
                targetingPriority = CalculateFinalStat<int>(key);
                break;
            case (StatCategory.BaseStat, Stat.MaxHealth):
                float previousMaxHealth = MaxHealth;
                MaxHealth = CalculateFinalStat<float>(key);
                if (!Mathf.Approximately(previousMaxHealth, MaxHealth))
                    RaiseMaxHealthChanged(previousMaxHealth, MaxHealth);
                break;
            case (StatCategory.BaseStat, Stat.HealthRegen):
                healthRegen = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.BaseStat, Stat.MovementSpeed):
                movementSpeed = CalculateFinalStat<float>(key);
                break;

            case (StatCategory.BasicAttack, Stat.Damage):
                BasicAttackDamage = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.BasicAttack, Stat.AttackSpeed):
                UpdateAutoAttackSpeedCache(key);
                break;
            case (StatCategory.BasicAttack, Stat.Range):
                float previousAutoAttackRange = BasicAttackRange;
                BasicAttackRange = CalculateFinalStat<float>(key);
                if (!Mathf.Approximately(previousAutoAttackRange, BasicAttackRange))
                    RaiseAttackRangeChanged(AutoAttackSlot, BasicAttackRange);
                break;

            case (StatCategory.BossSkill1, Stat.Damage):
                skill1Damage = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.BossSkill1, Stat.Distance):
                skill1Distance = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.BossSkill1, Stat.Duration):
                skill1Duration = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.BossSkill1, Stat.Cooldown):
                UpdateCooldownCache(key, Skill1Slot, ref skill1Cooldown);
                break;

            case (StatCategory.BossSkill2, Stat.Damage):
                skill2Damage = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.BossSkill2, Stat.Distance):
                skill2Distance = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.BossSkill2, Stat.Cooldown):
                UpdateCooldownCache(key, Skill2Slot, ref skill2Cooldown);
                break;

            case (StatCategory.BossSkill3, Stat.Damage):
                skill3Damage = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.BossSkill3, Stat.Distance):
                skill3Distance = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.BossSkill3, Stat.Cooldown):
                UpdateCooldownCache(key, Skill3Slot, ref skill3Cooldown);
                break;

            case (StatCategory.Economy, Stat.Cost):
                cost = CalculateFinalStat<float>(key);
                break;
        }
    }

    protected override T GetBaseStat<T>(StatKey key)
    {
        if (bossStatConfig == null)
        {
            Debug.LogError("[BossStatComponent] Cannot resolve base stat. BossStatConfig is null.");
            return default;
        }

        if (typeof(T) == typeof(int))
        {
            if (TryResolveBaseIntStat(key, out int resolved))
                return (T)(object)resolved;

            Debug.LogError($"[BossStatComponent] Unsupported int base stat: ({key.category}, {key.stat})");
            return default;
        }

        if (typeof(T) == typeof(float))
        {
            if (TryResolveBaseFloatStat(key, out float resolved))
                return (T)(object)resolved;

            Debug.LogError($"[BossStatComponent] Unsupported float base stat: ({key.category}, {key.stat})");
            return default;
        }

        Debug.LogWarning($"[BossStatComponent] Unsupported base stat type request: {typeof(T).Name}");
        return default;
    }

    protected override bool TryResolveBaseIntStat(StatKey key, out int result)
    {
        (bool success, int resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.TargetingPriority) => (true, bossStatConfig.TargetingPriority),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    protected override bool TryResolveBaseFloatStat(StatKey key, out float result)
    {
        (bool success, float resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.MaxHealth) => (true, bossStatConfig.BaseMaxHealth),
            (StatCategory.BaseStat, Stat.HealthRegen) => (true, bossStatConfig.BaseHealthRegen),
            (StatCategory.BaseStat, Stat.MovementSpeed) => (true, bossStatConfig.BaseMovementSpeed),

            (StatCategory.BasicAttack, Stat.Damage) => (true, bossStatConfig.BaseBasicAttackDamage),
            (StatCategory.BasicAttack, Stat.AttackSpeed) => (true, bossStatConfig.BaseBasicAttackSpeed),
            (StatCategory.BasicAttack, Stat.Range) => (true, bossStatConfig.BaseBasicAttackRange),

            (StatCategory.BossSkill1, Stat.Damage) => (true, bossStatConfig.Skill1Damage),
            (StatCategory.BossSkill1, Stat.Distance) => (true, bossStatConfig.Skill1Distance),
            (StatCategory.BossSkill1, Stat.Duration) => (true, bossStatConfig.Skill1Duration),
            (StatCategory.BossSkill1, Stat.Cooldown) => (true, bossStatConfig.Skill1Cooldown),

            (StatCategory.BossSkill2, Stat.Damage) => (true, bossStatConfig.Skill2Damage),
            (StatCategory.BossSkill2, Stat.Distance) => (true, bossStatConfig.Skill2Distance),
            (StatCategory.BossSkill2, Stat.Cooldown) => (true, bossStatConfig.Skill2Cooldown),

            (StatCategory.BossSkill3, Stat.Damage) => (true, bossStatConfig.Skill3Damage),
            (StatCategory.BossSkill3, Stat.Distance) => (true, bossStatConfig.Skill3Distance),
            (StatCategory.BossSkill3, Stat.Cooldown) => (true, bossStatConfig.Skill3Cooldown),

            (StatCategory.Economy, Stat.Cost) => (true, bossStatConfig.BaseCost),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    protected override bool TryResolveFinalIntStat(StatKey key, out int result)
    {
        (bool success, int resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.TargetingPriority) => (true, targetingPriority),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    protected override bool TryResolveFinalFloatStat(StatKey key, out float result)
    {
        (bool success, float resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.MaxHealth) => (true, MaxHealth),
            (StatCategory.BaseStat, Stat.HealthRegen) => (true, healthRegen),
            (StatCategory.BaseStat, Stat.MovementSpeed) => (true, movementSpeed),

            (StatCategory.BasicAttack, Stat.Damage) => (true, BasicAttackDamage),
            (StatCategory.BasicAttack, Stat.AttackSpeed) => (true, BasicAttackSpeed),
            (StatCategory.BasicAttack, Stat.Range) => (true, BasicAttackRange),

            (StatCategory.BossSkill1, Stat.Damage) => (true, skill1Damage),
            (StatCategory.BossSkill1, Stat.Distance) => (true, skill1Distance),
            (StatCategory.BossSkill1, Stat.Duration) => (true, skill1Duration),
            (StatCategory.BossSkill1, Stat.Cooldown) => (true, skill1Cooldown),

            (StatCategory.BossSkill2, Stat.Damage) => (true, skill2Damage),
            (StatCategory.BossSkill2, Stat.Distance) => (true, skill2Distance),
            (StatCategory.BossSkill2, Stat.Cooldown) => (true, skill2Cooldown),

            (StatCategory.BossSkill3, Stat.Damage) => (true, skill3Damage),
            (StatCategory.BossSkill3, Stat.Distance) => (true, skill3Distance),
            (StatCategory.BossSkill3, Stat.Cooldown) => (true, skill3Cooldown),

            (StatCategory.Economy, Stat.Cost) => (true, cost),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    private bool TryGetRuntimeStatValueType(StatKey key, out RuntimeStatValueType valueType)
    {
        if (SupportedRuntimeStats.TryGetValue(key, out valueType))
            return true;

        Debug.LogWarning($"[BossStatComponent] Unsupported runtime stat key: ({key.category}, {key.stat})");
        return false;
    }

    private bool IsSupportedRuntimeStatKey(StatKey key)
    {
        return TryGetRuntimeStatValueType(key, out _);
    }

    private float GetAutoAttackCooldown()
    {
        return BasicAttackSpeed > 0.0001f ? 1f / BasicAttackSpeed : float.PositiveInfinity;
    }

    private void UpdateAutoAttackSpeedCache(StatKey key)
    {
        float previousCooldown = GetAutoAttackCooldown();
        BasicAttackSpeed = CalculateFinalStat<float>(key);
        float currentCooldown = GetAutoAttackCooldown();
        if (float.IsInfinity(previousCooldown) || float.IsInfinity(currentCooldown))
        {
            if (previousCooldown != currentCooldown)
                RaiseCooldownChanged(AutoAttackSlot, currentCooldown);
            return;
        }

        if (!Mathf.Approximately(previousCooldown, currentCooldown))
            RaiseCooldownChanged(AutoAttackSlot, currentCooldown);
    }

    private void UpdateCooldownCache(StatKey key, int slot, ref float cache)
    {
        float previousValue = cache;
        cache = Mathf.Max(CalculateFinalStat<float>(key), MinCooldown);
        if (!Mathf.Approximately(previousValue, cache))
            RaiseCooldownChanged(slot, cache);
    }
}
