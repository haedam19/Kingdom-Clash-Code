using StatSystem;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IStatComponent
{
    bool Init(UnitStatConfig statConfig);
    bool TryGetStat<T>(StatKey key, out T value);
    int ApplyStatModifier(StatKey key, StatModifierOperation op, float value);
    bool RemoveStatModifier(StatKey key, int modifierId);
    bool UpdateStatModifier(StatKey key, int modifierId, StatModifierOperation newOp, float newValue);

    bool TryFindModifier(StatKey key, int modifierId, out StatModifierOperation op, out float value);

    event Action<float, float> OnMaxHealthChanged;
    event Action<int, float> OnCooldownChanged;
    event Action<int, float> OnAttackRangeChanged;
}

/// <summary>
/// 유닛의 런타임 스탯을 관리하는 추상클래스.
/// 모든 유닛이 공유하는 최소한의 필드와 인터페이스를 정의함.
/// </summary>
public abstract class StatComponentBase : MonoBehaviour
{
    protected enum RuntimeStatValueType
    {
        Int,
        Float
    }

    protected static int nextModifierId = 0;

    internal static void ResetSessionState()
    {
        nextModifierId = 0;
    }

    protected struct StatModifier
    {
        public readonly int id;
        public readonly StatModifierOperation op;
        public readonly float value;

        public StatModifier(int id, StatModifierOperation op, float value)
        {
            this.id = id;
            this.op = op;
            this.value = value;
        }

        public StatModifier(StatModifierOperation op, float value)
        {
            this.id = nextModifierId++;
            this.op = op;
            this.value = value;
        }
    }

    protected const float MinMaxHealth = 1.0f;
    protected const float MinCooldown = 0.1f;

    protected Dictionary<StatKey, List<StatModifier>> modifiers = new Dictionary<StatKey, List<StatModifier>>();

    [SerializeField] protected int targetingPriority;
    [SerializeField] private float maxHealth;
    [SerializeField] protected float healthRegen;
    [SerializeField] protected float movementSpeed;
    [SerializeField] protected float basicAttackDamage;
    [SerializeField] protected float basicAttackSpeed;
    [SerializeField] protected float basicAttackRange;

    public event Action<float, float> OnMaxHealthChanged;
    public event Action<int, float> OnCooldownChanged;
    public event Action<int, float> OnAttackRangeChanged;

    // ================================================================
    // Properties
    // ================================================================
    protected float MaxHealth
    {
        get => maxHealth;
        set => maxHealth = Mathf.Max(value, MinMaxHealth);
    }

    protected float BasicAttackDamage
    {
        get => basicAttackDamage;
        set => basicAttackDamage = Mathf.Max(value, 0f);
    }

    protected float BasicAttackSpeed
    {
        get => basicAttackSpeed;
        set => basicAttackSpeed = Mathf.Max(value, 0f);
    }

    protected float BasicAttackRange
    {
        get => basicAttackRange;
        set => basicAttackRange = Mathf.Max(value, 0f);
    }

    // ================================================================
    // Methods
    // ================================================================

    protected void RaiseMaxHealthChanged(float oldValue, float newValue)
    {
        OnMaxHealthChanged?.Invoke(oldValue, newValue);
    }

    protected void RaiseCooldownChanged(int slot, float value)
    {
        OnCooldownChanged?.Invoke(slot, value);
    }

    protected void RaiseAttackRangeChanged(int slot, float value)
    {
        OnAttackRangeChanged?.Invoke(slot, value);
    }

    public bool TryFindModifier(StatKey key, int modifierId, out StatModifierOperation op, out float value)
    {
        op = default;
        value = default;

        if (!modifiers.TryGetValue(key, out List<StatModifier> statModifiers) || statModifiers == null)
            return false;

        int index = statModifiers.FindIndex(mod => mod.id == modifierId);
        if (index < 0)
            return false;

        StatModifier modifier = statModifiers[index];
        op = modifier.op;
        value = modifier.value;
        return true;
    }

    protected T CalculateFinalStat<T>(StatKey key)
    {
        T baseValue = GetBaseStat<T>(key);

        if (!modifiers.TryGetValue(key, out List<StatModifier> statModifiers) || statModifiers == null || statModifiers.Count == 0)
            return baseValue;

        switch (baseValue)
        {
            case float floatBaseValue:
                return (T)(object)CalculateGeneralFloatStat(floatBaseValue, statModifiers);
            case int intBaseValue:
                return (T)(object)CalculateGeneralIntStat(intBaseValue, statModifiers);
            default:
                Debug.LogWarning($"[{GetType().Name}] Unsupported final stat type request: {typeof(T).Name}");
                return baseValue;
        }
    }
    private float CalculateGeneralFloatStat(float baseValue, List<StatModifier> mods)
    {
        float additiveSum = 0f;
        float multiplicativeSum = 0f;
        foreach (StatModifier mod in mods)
        {
            if (mod.op == StatModifierOperation.Additive)
                additiveSum += mod.value;
            else if (mod.op == StatModifierOperation.Multiplicative)
                multiplicativeSum += mod.value;
        }

        return (baseValue + additiveSum) * (1f + multiplicativeSum);
    }

    private int CalculateGeneralIntStat(int baseValue, List<StatModifier> mods)
    {
        int additiveSum = 0;
        float multiplicativeSum = 0f;
        foreach (StatModifier mod in mods)
        {
            if (mod.op == StatModifierOperation.Additive)
                additiveSum += Mathf.FloorToInt(mod.value);
            else if (mod.op == StatModifierOperation.Multiplicative)
                multiplicativeSum += mod.value;
        }

        return Mathf.FloorToInt((baseValue + additiveSum) * (1f + multiplicativeSum));
    }

    // Key 별 적용 구현을 위한 abstract 메소드들

    protected abstract T GetBaseStat<T>(StatKey key);
    protected abstract bool TryResolveBaseIntStat(StatKey key, out int result);
    protected abstract bool TryResolveBaseFloatStat(StatKey key, out float result);
    protected abstract bool TryResolveFinalIntStat(StatKey key, out int result);
    protected abstract bool TryResolveFinalFloatStat(StatKey key, out float result);
    protected abstract void UpdateStatCache(StatKey key);


}
