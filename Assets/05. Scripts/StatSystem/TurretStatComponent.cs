using StatSystem;
using System.Collections.Generic;
using UnityEngine;

public sealed class TurretStatComponent : StatComponentBase, IStatComponent
{
    private const int AutoAttackSlot = 0;

    private static readonly Dictionary<StatKey, RuntimeStatValueType> SupportedRuntimeStats = new Dictionary<StatKey, RuntimeStatValueType>
    {
        { new StatKey(StatCategory.BaseStat, Stat.TargetingPriority), RuntimeStatValueType.Int },

        { new StatKey(StatCategory.BaseStat, Stat.MaxHealth), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BaseStat, Stat.HealthRegen), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BasicAttack, Stat.Damage), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BasicAttack, Stat.AttackSpeed), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BasicAttack, Stat.Range), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SpecialAbility, Stat.DamageReflectionChance), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SpecialAbility, Stat.DamageReflectionRate), RuntimeStatValueType.Float },
    };

    [SerializeField] private TurretStatConfig turretStatConfig;

    [Header("Special Ability")]
    [SerializeField] private float damageReflectionChance;
    [SerializeField] private float damageReflectionRate;

    /// <summary>
    /// 포탑용 스탯 초기값을 복사하고 런타임 캐시를 준비합니다.
    /// 지원하지 않는 스탯은 이 단계에서 제외됩니다.
    /// </summary>
    public bool Init(UnitStatConfig statConfig)
    {
        turretStatConfig = statConfig as TurretStatConfig;
        if (turretStatConfig == null)
        {
            Debug.LogError($"[TurretStatComponent] Invalid config type: {statConfig?.GetType()}");
            return false;
        }

        modifiers.Clear();

        targetingPriority = turretStatConfig.TargetingPriority;
        MaxHealth = turretStatConfig.BaseMaxHealth;
        healthRegen = turretStatConfig.BaseHealthRegen;
        BasicAttackDamage = turretStatConfig.BaseBasicAttackDamage;
        BasicAttackSpeed = turretStatConfig.BaseBasicAttackSpeed;
        BasicAttackRange = turretStatConfig.BaseBasicAttackRange;
        damageReflectionChance = turretStatConfig.DamageReflectionChance;
        damageReflectionRate = turretStatConfig.DamageReflectionRate;
        return true;
    }

    /// <summary>
    /// 포탑이 지원하는 런타임 스탯의 현재값을 타입에 맞게 반환합니다.
    /// 잘못된 키나 타입 요청은 false로 거절합니다.
    /// </summary>
    public bool TryGetStat<T>(StatKey key, out T value)
    {
        value = default;

        if (!TryGetRuntimeStatValueType(key, out RuntimeStatValueType valueType))
            return false;

        if (typeof(T) == typeof(int))
        {
            if (valueType != RuntimeStatValueType.Int)
            {
                Debug.LogWarning($"[TurretStatComponent] Type mismatch for stat ({key.category}, {key.stat}). Requested int, actual {valueType}.");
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
                Debug.LogWarning($"[TurretStatComponent] Type mismatch for stat ({key.category}, {key.stat}). Requested float, actual {valueType}.");
                return false;
            }

            if (!TryResolveFinalFloatStat(key, out float resolved))
                return false;

            value = (T)(object)resolved;
            return true;
        }

        Debug.LogWarning($"[TurretStatComponent] Unsupported stat type request: {typeof(T).Name}.");
        return false;
    }

    /// <summary>
    /// 지정한 스탯에 modifier를 추가하고 최종 캐시를 다시 계산합니다.
    /// 지원하지 않는 키는 등록하지 않습니다.
    /// </summary>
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

    /// <summary>
    /// 기존 modifier를 제거하고 해당 스탯의 최종 캐시를 갱신합니다.
    /// modifier가 없으면 false를 반환합니다.
    /// </summary>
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

    /// <summary>
    /// 기존 modifier의 연산 방식과 값을 바꾸고 캐시를 다시 계산합니다.
    /// 같은 키의 modifier만 수정할 수 있습니다.
    /// </summary>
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

    /// <summary>
    /// 변경된 스탯 키에 대응하는 런타임 캐시를 다시 계산합니다.
    /// 필요한 경우 체력/쿨다운 이벤트도 함께 발행합니다.
    /// </summary>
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
            case (StatCategory.BasicAttack, Stat.Damage):
                BasicAttackDamage = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.BasicAttack, Stat.AttackSpeed):
                UpdateAutoAttackSpeedCache(key);
                break;
            case (StatCategory.BasicAttack, Stat.Range):
                BasicAttackRange = CalculateFinalStat<float>(key);
                RaiseAttackRangeChanged(AutoAttackSlot, BasicAttackRange);
                break;
            case (StatCategory.SpecialAbility, Stat.DamageReflectionChance):
                damageReflectionChance = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.SpecialAbility, Stat.DamageReflectionRate):
                damageReflectionRate = CalculateFinalStat<float>(key);
                break;
        }
    }

    /// <summary>
    /// 지정한 스탯 키의 base 값을 반환합니다.
    /// 포탑이 지원하지 않는 조합은 기본값으로 실패 처리합니다.
    /// </summary>
    protected override T GetBaseStat<T>(StatKey key)
    {
        if (turretStatConfig == null)
        {
            Debug.LogError("[TurretStatComponent] Cannot resolve base stat. TurrestStatConfig is null.");
            return default;
        }

        if (typeof(T) == typeof(int))
        {
            if (TryResolveBaseIntStat(key, out int resolved))
                return (T)(object)resolved;

            Debug.LogError($"[TurretStatComponent] Unsupported int base stat: ({key.category}, {key.stat})");
            return default;
        }

        if (typeof(T) == typeof(float))
        {
            if (TryResolveBaseFloatStat(key, out float resolved))
                return (T)(object)resolved;

            Debug.LogError($"[TurretStatComponent] Unsupported float base stat: ({key.category}, {key.stat})");
            return default;
        }

        Debug.LogWarning($"[TurretStatComponent] Unsupported base stat type request: {typeof(T).Name}");
        return default;
    }

    /// <summary>
    /// 포탑이 가진 int base 스탯을 키 기준으로 해석합니다.
    /// 현재는 타겟팅 우선순위만 int 스탯입니다.
    /// </summary>
    protected override bool TryResolveBaseIntStat(StatKey key, out int result)
    {
        (bool success, int resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.TargetingPriority) => (true, turretStatConfig.TargetingPriority),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    /// <summary>
    /// 포탑이 가진 float base 스탯을 키 기준으로 해석합니다.
    /// 문서상 유효한 체력, 기본공격, 반사 관련 값만 지원합니다.
    /// </summary>
    protected override bool TryResolveBaseFloatStat(StatKey key, out float result)
    {
        (bool success, float resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.MaxHealth) => (true, turretStatConfig.BaseMaxHealth),
            (StatCategory.BaseStat, Stat.HealthRegen) => (true, turretStatConfig.BaseHealthRegen),
            (StatCategory.BasicAttack, Stat.Damage) => (true, turretStatConfig.BaseBasicAttackDamage),
            (StatCategory.BasicAttack, Stat.AttackSpeed) => (true, turretStatConfig.BaseBasicAttackSpeed),
            (StatCategory.BasicAttack, Stat.Range) => (true, turretStatConfig.BaseBasicAttackRange),
            (StatCategory.SpecialAbility, Stat.DamageReflectionChance) => (true, turretStatConfig.DamageReflectionChance),
            (StatCategory.SpecialAbility, Stat.DamageReflectionRate) => (true, turretStatConfig.DamageReflectionRate),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    /// <summary>
    /// 포탑의 현재 int 런타임 캐시를 키 기준으로 반환합니다.
    /// 외부 시스템의 즉시 조회에 사용됩니다.
    /// </summary>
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

    /// <summary>
    /// 포탑의 현재 float 런타임 캐시를 키 기준으로 반환합니다.
    /// 체력, 기본공격, 반사 수치는 모두 이 경로를 거칩니다.
    /// </summary>
    protected override bool TryResolveFinalFloatStat(StatKey key, out float result)
    {
        (bool success, float resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.MaxHealth) => (true, MaxHealth),
            (StatCategory.BaseStat, Stat.HealthRegen) => (true, healthRegen),
            (StatCategory.BasicAttack, Stat.Damage) => (true, BasicAttackDamage),
            (StatCategory.BasicAttack, Stat.AttackSpeed) => (true, BasicAttackSpeed),
            (StatCategory.BasicAttack, Stat.Range) => (true, BasicAttackRange),
            (StatCategory.SpecialAbility, Stat.DamageReflectionChance) => (true, damageReflectionChance),
            (StatCategory.SpecialAbility, Stat.DamageReflectionRate) => (true, damageReflectionRate),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    /// <summary>
    /// 이 컴포넌트가 지원하는 키인지와 값 타입이 무엇인지 확인합니다.
    /// 미지원 키는 경고를 남기고 false를 반환합니다.
    /// </summary>
    private bool TryGetRuntimeStatValueType(StatKey key, out RuntimeStatValueType valueType)
    {
        if (SupportedRuntimeStats.TryGetValue(key, out valueType))
            return true;

        Debug.LogWarning($"[TurretStatComponent] Unsupported runtime stat key: ({key.category}, {key.stat})");
        return false;
    }

    /// <summary>
    /// modifier 적용 대상이 되는 유효 런타임 키인지 간단히 판정합니다.
    /// 내부적으로 지원 키 딕셔너리를 그대로 사용합니다.
    /// </summary>
    private bool IsSupportedRuntimeStatKey(StatKey key)
    {
        return TryGetRuntimeStatValueType(key, out _);
    }

    /// <summary>
    /// 현재 기본공격 속도로부터 실제 공격 주기를 계산합니다.
    /// 공속이 0 이하이면 공격 불가 상태로 간주합니다.
    /// </summary>
    private float GetAutoAttackCooldown()
    {
        return BasicAttackSpeed > 0.0001f ? 1f / BasicAttackSpeed : float.PositiveInfinity;
    }

    /// <summary>
    /// 공속 캐시를 갱신하고 공격 주기가 달라졌다면 쿨다운 이벤트를 발행합니다.
    /// 스킬 매니저 등 외부 스냅샷 동기화에 사용됩니다.
    /// </summary>
    private void UpdateAutoAttackSpeedCache(StatKey key)
    {
        float previousCooldown = GetAutoAttackCooldown();
        BasicAttackSpeed = CalculateFinalStat<float>(key);
        float currentCooldown = GetAutoAttackCooldown();
        if (float.IsInfinity(previousCooldown) || float.IsInfinity(currentCooldown))
        {
            if (previousCooldown != currentCooldown)
                RaiseCooldownChanged(0, currentCooldown);
            return;
        }

        if (!Mathf.Approximately(previousCooldown, currentCooldown))
            RaiseCooldownChanged(AutoAttackSlot, currentCooldown);
    }
}
