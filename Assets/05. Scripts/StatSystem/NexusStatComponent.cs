using StatSystem;
using System.Collections.Generic;
using UnityEngine;

public sealed class NexusStatComponent : StatComponentBase, IStatComponent
{
    private const float MinMinionSpawnInterval = 0.1f;
    private const int MinMinionCountPerLane = 1;
    private const int MaxMinionCountPerLane = 5;

    private static readonly Dictionary<StatKey, RuntimeStatValueType> SupportedRuntimeStats = new Dictionary<StatKey, RuntimeStatValueType>
    {
        { new StatKey(StatCategory.BaseStat, Stat.TargetingPriority), RuntimeStatValueType.Int },
        { new StatKey(StatCategory.BaseStat, Stat.MaxHealth), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BaseStat, Stat.HealthRegen), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.Spawn, Stat.MinionSpawnInterval), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.Spawn, Stat.MinionSpawnCountPerLane), RuntimeStatValueType.Int },
        { new StatKey(StatCategory.SpecialAbility, Stat.DamageReflectionChance), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SpecialAbility, Stat.DamageReflectionRate), RuntimeStatValueType.Float },
    };

    [SerializeField] private NexusStatConfig nexusStatConfig;

    [Header("Spawn")]
    [SerializeField] private float minionSpawnInterval;
    [SerializeField] private int minionSpawnCountPerLane;

    [Header("Special Ability")]
    [SerializeField] private float damageReflectionChance;
    [SerializeField] private float damageReflectionRate;

    public bool Init(UnitStatConfig statConfig)
    {
        nexusStatConfig = statConfig as NexusStatConfig;
        if (nexusStatConfig == null)
        {
            Debug.LogError($"[NexusStatComponent] Invalid config type: {statConfig?.GetType()}");
            return false;
        }

        modifiers.Clear();

        targetingPriority = nexusStatConfig.TargetingPriority;
        MaxHealth = nexusStatConfig.BaseMaxHealth;
        healthRegen = nexusStatConfig.BaseHealthRegen;
        MinionSpawnInterval = nexusStatConfig.MinionSpawnInterval;
        MinionSpawnCountPerLane = nexusStatConfig.MinionSpawnCountPerLane;
        damageReflectionChance = nexusStatConfig.DamageReflectionChance;
        damageReflectionRate = nexusStatConfig.DamageReflectionRate;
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
                Debug.LogWarning($"[NexusStatComponent] Type mismatch for stat ({key.category}, {key.stat}). Requested int, actual {valueType}.");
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
                Debug.LogWarning($"[NexusStatComponent] Type mismatch for stat ({key.category}, {key.stat}). Requested float, actual {valueType}.");
                return false;
            }

            if (!TryResolveFinalFloatStat(key, out float resolved))
                return false;

            value = (T)(object)resolved;
            return true;
        }

        Debug.LogWarning($"[NexusStatComponent] Unsupported stat type request: {typeof(T).Name}.");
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
            case (StatCategory.Spawn, Stat.MinionSpawnInterval):
                MinionSpawnInterval = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.Spawn, Stat.MinionSpawnCountPerLane):
                MinionSpawnCountPerLane = CalculateFinalStat<int>(key);
                break;
            case (StatCategory.SpecialAbility, Stat.DamageReflectionChance):
                damageReflectionChance = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.SpecialAbility, Stat.DamageReflectionRate):
                damageReflectionRate = CalculateFinalStat<float>(key);
                break;
        }
    }

    protected override T GetBaseStat<T>(StatKey key)
    {
        if (nexusStatConfig == null)
        {
            Debug.LogError("[NexusStatComponent] Cannot resolve base stat. NexusStatConfig is null.");
            return default;
        }

        if (typeof(T) == typeof(int))
        {
            if (TryResolveBaseIntStat(key, out int resolved))
                return (T)(object)resolved;

            Debug.LogError($"[NexusStatComponent] Unsupported int base stat: ({key.category}, {key.stat})");
            return default;
        }

        if (typeof(T) == typeof(float))
        {
            if (TryResolveBaseFloatStat(key, out float resolved))
                return (T)(object)resolved;

            Debug.LogError($"[NexusStatComponent] Unsupported float base stat: ({key.category}, {key.stat})");
            return default;
        }

        Debug.LogWarning($"[NexusStatComponent] Unsupported base stat type request: {typeof(T).Name}");
        return default;
    }

    protected override bool TryResolveBaseIntStat(StatKey key, out int result)
    {
        (bool success, int resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.TargetingPriority) => (true, nexusStatConfig.TargetingPriority),
            (StatCategory.Spawn, Stat.MinionSpawnCountPerLane) => (true, nexusStatConfig.MinionSpawnCountPerLane),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    protected override bool TryResolveBaseFloatStat(StatKey key, out float result)
    {
        (bool success, float resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.MaxHealth) => (true, nexusStatConfig.BaseMaxHealth),
            (StatCategory.BaseStat, Stat.HealthRegen) => (true, nexusStatConfig.BaseHealthRegen),
            (StatCategory.Spawn, Stat.MinionSpawnInterval) => (true, nexusStatConfig.MinionSpawnInterval),
            (StatCategory.SpecialAbility, Stat.DamageReflectionChance) => (true, nexusStatConfig.DamageReflectionChance),
            (StatCategory.SpecialAbility, Stat.DamageReflectionRate) => (true, nexusStatConfig.DamageReflectionRate),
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
            (StatCategory.Spawn, Stat.MinionSpawnCountPerLane) => (true, minionSpawnCountPerLane),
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
            (StatCategory.Spawn, Stat.MinionSpawnInterval) => (true, minionSpawnInterval),
            (StatCategory.SpecialAbility, Stat.DamageReflectionChance) => (true, damageReflectionChance),
            (StatCategory.SpecialAbility, Stat.DamageReflectionRate) => (true, damageReflectionRate),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    private float MinionSpawnInterval
    {
        get => minionSpawnInterval;
        set => minionSpawnInterval = Mathf.Max(value, MinMinionSpawnInterval);
    }

    private int MinionSpawnCountPerLane
    {
        get => minionSpawnCountPerLane;
        set => minionSpawnCountPerLane = Mathf.Clamp(value, MinMinionCountPerLane, MaxMinionCountPerLane);
    }

    private bool TryGetRuntimeStatValueType(StatKey key, out RuntimeStatValueType valueType)
    {
        if (SupportedRuntimeStats.TryGetValue(key, out valueType))
            return true;

        Debug.LogWarning($"[NexusStatComponent] Unsupported runtime stat key: ({key.category}, {key.stat})");
        return false;
    }

    private bool IsSupportedRuntimeStatKey(StatKey key)
    {
        return TryGetRuntimeStatValueType(key, out _);
    }
}
