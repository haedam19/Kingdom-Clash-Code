using StatSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerStatComponent : StatComponentBase, IStatComponent
{
    #region Constants
    public const int AutoAttackSlot = 0;
    public const int DashAttackSlot = 1;
    public const int QSlot = 2;
    public const int WSlot = 3;
    public const int ESlot = 4;
    public const int RSlot = 5;
    #endregion

    private static readonly Dictionary<StatKey, RuntimeStatValueType> SupportedRuntimeStats = new Dictionary<StatKey, RuntimeStatValueType>
    {
        { new StatKey(StatCategory.BaseStat, Stat.TargetingPriority), RuntimeStatValueType.Int },
        { new StatKey(StatCategory.SkillQ, Stat.Level), RuntimeStatValueType.Int },
        { new StatKey(StatCategory.SkillW, Stat.Level), RuntimeStatValueType.Int },
        { new StatKey(StatCategory.SkillE, Stat.Level), RuntimeStatValueType.Int },
        { new StatKey(StatCategory.SkillR, Stat.Level), RuntimeStatValueType.Int },
        { new StatKey(StatCategory.Economy, Stat.MercenaryExtraSpawnCount), RuntimeStatValueType.Int },

        { new StatKey(StatCategory.BaseStat, Stat.MaxHealth), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BaseStat, Stat.HealthRegen), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BaseStat, Stat.MovementSpeed), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BasicAttack, Stat.Damage), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BasicAttack, Stat.Range), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.BasicAttack, Stat.AttackSpeed), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.DashAttack, Stat.Damage), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.DashAttack, Stat.Distance), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.DashAttack, Stat.Duration), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.DashAttack, Stat.Cooldown), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SkillQ, Stat.Duration), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SkillQ, Stat.Cooldown), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SkillW, Stat.Damage), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SkillW, Stat.Cooldown), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SkillE, Stat.Damage), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SkillE, Stat.Cooldown), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SkillR, Stat.Damage), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SkillR, Stat.Cooldown), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.Relic, Stat.DropChanceBonus), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.Economy, Stat.CombatGoldGainMultiplier), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.Economy, Stat.GlobalGoldGainMultiplier), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.Economy, Stat.DropChanceBonus), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.Economy, Stat.GlobalCostDiscountRate), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.Economy, Stat.MercenaryCostDiscountRate), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.Economy, Stat.MercenaryGoldRefundOnDeathRate), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.Economy, Stat.GoldBasedBonusDamageRate), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SpecialAbility, Stat.HealthDrainRate), RuntimeStatValueType.Float },
        { new StatKey(StatCategory.SpecialAbility, Stat.RespawnTime), RuntimeStatValueType.Float },
    };

    // 베이스값 설정 애셋
    [SerializeField] PlayerStatConfig playerStatConfig;

    // ================================================================
    // Cahced Runtime Final Stats;
    // ================================================================

    // 스킬의 경우 대부분의 변동이 레벨에 의한 base 값 변동에만 의존하므로
    // 현 시점에는 데미지 (q의 경우는 지속시간), 쿨감만 스탯 시스템에서 final값 관리.
    // 나머지는 StatCategory, Stat enum의 복잡도를 줄이기 위해 별도의 Property로 관리함.
    // 향후 확장이 필요할 때 수정할 것.
    // 외부에서 수정이 가능한 스탯은 꼭 StatKey를 이용하여 접근 및 수정하도록 할 것!

    // QWER 스킬 중 따로 캐싱 안 하는 값은 레벨에 종속된 스탯임.

    [Header("Dash Attack")]
    [SerializeField] float dashAttackDamage;
    [SerializeField] float dashAttackDistance;
    [SerializeField] float dashAttackDuration;
    [SerializeField] float dashAttackCooldown;

    [Header("Skills")]
    [SerializeField] int qLevel;
    [SerializeField] float qDuration; // 레벨 변경시 이쪽 캐시도 같이 업데이트 해줄 것
    [SerializeField] float qCooldown; // 레벨 변경시 이쪽 캐시도 같이 업데이트 해줄 것

    [SerializeField] int wLevel;
    [SerializeField] float wDamage;   // 레벨 변경시 이쪽 캐시도 같이 업데이트 해줄 것
    [SerializeField] float wCooldown; // 레벨 변경시 이쪽 캐시도 같이 업데이트 해줄 것

    [SerializeField] int eLevel;
    [SerializeField] float eDamage;   // 레벨 변경시 이쪽 캐시도 같이 업데이트 해줄 것
    [SerializeField] float eCooldown; // 레벨 변경시 이쪽 캐시도 같이 업데이트 해줄 것

    [SerializeField] int rLevel;
    [SerializeField] float rDamage;   // 레벨 변경시 이쪽 캐시도 같이 업데이트 해줄 것
    [SerializeField] float rCooldown; // 레벨 변경시 이쪽 캐시도 같이 업데이트 해줄 것

    [Header("Relics and Gold")]
    [SerializeField] float relicDropChanceBonus;
    [SerializeField] float combatGoldGainMultiplier;
    [SerializeField] float globalGoldGainMultiplier;
    [SerializeField] float goldDropChanceBonus;
    [SerializeField] float globalCostDiscountRate;
    [SerializeField] float mercenaryCostDiscountRate;
    [SerializeField] int mercenaryExtraSpawnCount;
    [SerializeField] float mercenaryGoldRefundOnDeathRate;
    [SerializeField] float goldBasedBonusDamageRate;

    [Header("Specials")]
    [SerializeField] float healthDrainRate;
    [SerializeField] float respawnTime;

    // ================================================================
    // Public Methods
    // ================================================================

    public bool Init(UnitStatConfig statConfig)
    {
        playerStatConfig = statConfig as PlayerStatConfig;
        if (playerStatConfig == null)
        {
            Debug.LogError($"Failed to initialize PlayerStatComponent. Invalid config type: {statConfig?.GetType()}");
            return false;
        }

        modifiers.Clear();

        // Base Stats 7종
        targetingPriority = playerStatConfig.TargetingPriority;
        MaxHealth = playerStatConfig.BaseMaxHealth;
        healthRegen = playerStatConfig.BaseHealthRegen;
        movementSpeed = playerStatConfig.BaseMovementSpeed;
        BasicAttackDamage = playerStatConfig.BaseBasicAttackDamage;
        BasicAttackSpeed = playerStatConfig.BaseBasicAttackSpeed;
        BasicAttackRange = playerStatConfig.BaseBasicAttackRange;

        // Dash Attack 4종
        dashAttackDamage = playerStatConfig.dashAttackDamage;
        dashAttackDistance = playerStatConfig.dashAttackDistance;
        dashAttackDuration = playerStatConfig.dashAttackDuration;
        dashAttackCooldown = playerStatConfig.dashAttackCooldown;

        // 스킬 관련 12종
        qLevel = 0;
        wLevel = 0;
        eLevel = 0;
        rLevel = 0;
        qDuration = playerStatConfig.Q_Duration[qLevel];
        qCooldown = playerStatConfig.Q_Cooldown[qLevel];
        wDamage = playerStatConfig.W_Damage[wLevel];
        wCooldown = playerStatConfig.W_Cooldown[wLevel];
        eDamage = playerStatConfig.E_Damage[eLevel];
        eCooldown = playerStatConfig.E_Cooldown[eLevel];
        rDamage = playerStatConfig.R_Damage[rLevel];
        rCooldown = playerStatConfig.R_Cooldown[rLevel];
        
        // Relic 1종
        relicDropChanceBonus = playerStatConfig.RelicDropChanceBonus;

        // Economy 8종
        combatGoldGainMultiplier = playerStatConfig.CombatGoldGainMultiplier;
        globalGoldGainMultiplier = playerStatConfig.GlobalGoldGainMultiplier;
        goldDropChanceBonus = playerStatConfig.GoldDropChanceBonus;
        globalCostDiscountRate = playerStatConfig.GlobalCostDiscountRate;
        mercenaryCostDiscountRate = playerStatConfig.MercenaryCostDiscountRate;
        mercenaryExtraSpawnCount = playerStatConfig.MercenaryExtraSpawnCount;
        mercenaryGoldRefundOnDeathRate = playerStatConfig.MercenaryGoldRefundOnDeathRate;
        goldBasedBonusDamageRate = playerStatConfig.GoldBasedBonusDamageRate;

        // SpecialAbility 2종
        healthDrainRate = playerStatConfig.HealthDrainRate;
        respawnTime = playerStatConfig.RespawnTime;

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
                Debug.LogWarning($"[PlayerStatComponent] Type mismatch for stat ({key.category}, {key.stat}). Requested int, actual {valueType}.");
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
                Debug.LogWarning($"[PlayerStatComponent] Type mismatch for stat ({key.category}, {key.stat}). Requested float, actual {valueType}.");
                return false;
            }

            if (!TryResolveFinalFloatStat(key, out float resolved))
                return false;

            value = (T)(object)resolved;
            return true;
        }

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

    public bool RemoveStatModifier(StatKey key,int modifierId)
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

    // ================================================================
    // 스킬 스펙 일괄 반환 특수 API
    // ================================================================

    public PlayerQSpec GetPlayerQSpecPayload(int level)
    {
        PlayerQSpec spec = new PlayerQSpec();
        spec.level = Mathf.Clamp(level, 0, PlayerStatConfig.Q_MaxLevel);
        spec.damageBonusRate = playerStatConfig.Q_DmgBonusRate[spec.level];
        spec.moveSpeedBonusRate = playerStatConfig.Q_MsBonusRate[spec.level];
        spec.attackSpeedBonusRate = playerStatConfig.Q_AsBonusRate[spec.level];
        spec.duration = qDuration;
        spec.cooldown = qCooldown;
        return spec;
    }

    public PlayerWSpec GetPlayerWSpecPayload(int level)
    {
        PlayerWSpec spec = new PlayerWSpec();
        spec.level = Mathf.Clamp(level, 0, PlayerStatConfig.W_MaxLevel);
        spec.damage = wDamage;
        spec.distance = playerStatConfig.W_Distance[spec.level];
        spec.duration = playerStatConfig.W_Duration[spec.level];
        spec.cooldown = wCooldown;
        return spec;
    }

    public PlayerESpec GetPlayerESpecPayload(int level)
    {
        PlayerESpec spec = new PlayerESpec();
        spec.level = Mathf.Clamp(level, 0, PlayerStatConfig.E_MaxLevel);
        spec.damage = eDamage;
        spec.mainTargetDamageRate = playerStatConfig.E_MainTargetDamageRate[spec.level];
        spec.stunTime = playerStatConfig.E_StunTime[spec.level];
        spec.cooldown = eCooldown;
        return spec;
    }

    public PlayerRSpec GetPlayerRSpecPayload(int level)
    {
        PlayerRSpec spec = new PlayerRSpec();
        spec.level = Mathf.Clamp(level, 0, PlayerStatConfig.R_MaxLevel);
        spec.damage = rDamage;
        spec.shotCounts = playerStatConfig.R_ShotCounts[spec.level];
        spec.penetration = playerStatConfig.R_Penetration[spec.level];
        spec.cooldown = rCooldown;
        return spec;
    }

    // ================================================================
    // Stat Key 별 내부 계산 로직
    // ================================================================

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
            case (StatCategory.BasicAttack, Stat.Range):
                float previousAutoAttackRange = BasicAttackRange;
                BasicAttackRange = CalculateFinalStat<float>(key);
                if (!Mathf.Approximately(previousAutoAttackRange, BasicAttackRange))
                    RaiseAttackRangeChanged(AutoAttackSlot, BasicAttackRange);
                break;
            case (StatCategory.BasicAttack, Stat.AttackSpeed):
                float previousAutoAttackCooldown = GetAutoAttackCooldown();
                BasicAttackSpeed = CalculateFinalStat<float>(key);
                float newAutoAttackCooldown = GetAutoAttackCooldown();
                if (!Mathf.Approximately(previousAutoAttackCooldown, newAutoAttackCooldown))
                    RaiseCooldownChanged(AutoAttackSlot, newAutoAttackCooldown);
                break;

            case (StatCategory.DashAttack, Stat.Damage):
                dashAttackDamage = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.DashAttack, Stat.Distance):
                dashAttackDistance = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.DashAttack, Stat.Duration):
                dashAttackDuration = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.DashAttack, Stat.Cooldown):
                UpdateCooldownCache(key, DashAttackSlot, ref dashAttackCooldown);
                break;

            case (StatCategory.SkillQ, Stat.Level):
                qLevel = Mathf.Clamp(CalculateFinalStat<int>(key), 0, PlayerStatConfig.Q_MaxLevel);
                qDuration = CalculateFinalStat<float>(new StatKey(StatCategory.SkillQ, Stat.Duration));
                UpdateCooldownCache(new StatKey(StatCategory.SkillQ, Stat.Cooldown), QSlot, ref qCooldown);
                break;
            case (StatCategory.SkillQ, Stat.Duration):
                qDuration = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.SkillQ, Stat.Cooldown):
                UpdateCooldownCache(key, QSlot, ref qCooldown);
                break;

            case (StatCategory.SkillW, Stat.Level):
                wLevel = Mathf.Clamp(CalculateFinalStat<int>(key), 0, PlayerStatConfig.W_MaxLevel);
                wDamage = CalculateFinalStat<float>(new StatKey(StatCategory.SkillW, Stat.Damage));
                UpdateCooldownCache(new StatKey(StatCategory.SkillW, Stat.Cooldown), WSlot, ref wCooldown);
                break;
            case (StatCategory.SkillW, Stat.Damage):
                wDamage = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.SkillW, Stat.Cooldown):
                UpdateCooldownCache(key, WSlot, ref wCooldown);
                break;

            case (StatCategory.SkillE, Stat.Level):
                eLevel = Mathf.Clamp(CalculateFinalStat<int>(key), 0, PlayerStatConfig.E_MaxLevel);
                eDamage = CalculateFinalStat<float>(new StatKey(StatCategory.SkillE, Stat.Damage));
                UpdateCooldownCache(new StatKey(StatCategory.SkillE, Stat.Cooldown), ESlot, ref eCooldown);
                break;
            case (StatCategory.SkillE, Stat.Damage):
                eDamage = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.SkillE, Stat.Cooldown):
                UpdateCooldownCache(key, ESlot, ref eCooldown);
                break;

            case (StatCategory.SkillR, Stat.Level):
                rLevel = Mathf.Clamp(CalculateFinalStat<int>(key), 0, PlayerStatConfig.R_MaxLevel);
                rDamage = CalculateFinalStat<float>(new StatKey(StatCategory.SkillR, Stat.Damage));
                UpdateCooldownCache(new StatKey(StatCategory.SkillR, Stat.Cooldown), RSlot, ref rCooldown);
                break;
            case (StatCategory.SkillR, Stat.Damage):
                rDamage = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.SkillR, Stat.Cooldown):
                UpdateCooldownCache(key, RSlot, ref rCooldown);
                break;

            case (StatCategory.Relic, Stat.DropChanceBonus):
                relicDropChanceBonus = CalculateFinalStat<float>(key);
                break;

            case (StatCategory.Economy, Stat.CombatGoldGainMultiplier):
                combatGoldGainMultiplier = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.Economy, Stat.GlobalGoldGainMultiplier):
                globalGoldGainMultiplier = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.Economy, Stat.DropChanceBonus):
                goldDropChanceBonus = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.Economy, Stat.GlobalCostDiscountRate):
                globalCostDiscountRate = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.Economy, Stat.MercenaryCostDiscountRate):
                mercenaryCostDiscountRate = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.Economy, Stat.MercenaryExtraSpawnCount):
                mercenaryExtraSpawnCount = CalculateFinalStat<int>(key);
                break;
            case (StatCategory.Economy, Stat.MercenaryGoldRefundOnDeathRate):
                mercenaryGoldRefundOnDeathRate = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.Economy, Stat.GoldBasedBonusDamageRate):
                goldBasedBonusDamageRate = CalculateFinalStat<float>(key);
                break;

            case (StatCategory.SpecialAbility, Stat.HealthDrainRate):
                healthDrainRate = CalculateFinalStat<float>(key);
                break;
            case (StatCategory.SpecialAbility, Stat.RespawnTime):
                respawnTime = CalculateFinalStat<float>(key);
                break;
        }
    }

    protected override T GetBaseStat<T>(StatKey key)
    {
        if (playerStatConfig == null)
        {
            Debug.LogError("[PlayerStatComponent] Cannot resolve base stat. PlayerStatConfig is null.");
            return default;
        }

        if (typeof(T) == typeof(int))
        {
            if (TryResolveBaseIntStat(key, out int resolved))
                return (T)(object)resolved;

            Debug.LogError($"[PlayerStatComponent] Unsupported int base stat: ({key.category}, {key.stat})");
            return default;
        }

        if (typeof(T) == typeof(float))
        {
            if (TryResolveBaseFloatStat(key, out float resolved))
                return (T)(object)resolved;

            Debug.LogWarning($"[PlayerStatComponent] Unsupported float base stat: ({key.category}, {key.stat})");
            return default;
        }

        Debug.LogWarning($"[PlayerStatComponent] Unsupported base stat type request: {typeof(T).Name}");
        return default;
    }

    protected override bool TryResolveBaseIntStat(StatKey key, out int result)
    {
        (bool success, int resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.TargetingPriority) => (true, playerStatConfig.TargetingPriority),
            (StatCategory.SkillQ, Stat.Level) => (true, 0),
            (StatCategory.SkillW, Stat.Level) => (true, 0),
            (StatCategory.SkillE, Stat.Level) => (true, 0),
            (StatCategory.SkillR, Stat.Level) => (true, 0),
            (StatCategory.Economy, Stat.MercenaryExtraSpawnCount) => (true, playerStatConfig.MercenaryExtraSpawnCount),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    protected override bool TryResolveBaseFloatStat(StatKey key, out float result)
    {
        (bool success, float resolved) = (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.MaxHealth) => (true, playerStatConfig.BaseMaxHealth),
            (StatCategory.BaseStat, Stat.HealthRegen) => (true, playerStatConfig.BaseHealthRegen),
            (StatCategory.BaseStat, Stat.MovementSpeed) => (true, playerStatConfig.BaseMovementSpeed),

            (StatCategory.BasicAttack, Stat.Damage) => (true, playerStatConfig.BaseBasicAttackDamage),
            (StatCategory.BasicAttack, Stat.AttackSpeed) => (true, playerStatConfig.BaseBasicAttackSpeed),
            (StatCategory.BasicAttack, Stat.Range) => (true, playerStatConfig.BaseBasicAttackRange),

            (StatCategory.DashAttack, Stat.Damage) => (true, playerStatConfig.dashAttackDamage),
            (StatCategory.DashAttack, Stat.Distance) => (true, playerStatConfig.dashAttackDistance),
            (StatCategory.DashAttack, Stat.Duration) => (true, playerStatConfig.dashAttackDuration),
            (StatCategory.DashAttack, Stat.Cooldown) => (true, playerStatConfig.dashAttackCooldown),

            (StatCategory.SkillQ, Stat.Duration) => (true, playerStatConfig.Q_Duration[qLevel]),
            (StatCategory.SkillQ, Stat.Cooldown) => (true, playerStatConfig.Q_Cooldown[qLevel]),
            (StatCategory.SkillW, Stat.Damage) => (true, playerStatConfig.W_Damage[wLevel]),
            (StatCategory.SkillW, Stat.Cooldown) => (true, playerStatConfig.W_Cooldown[wLevel]),
            (StatCategory.SkillE, Stat.Damage) => (true, playerStatConfig.E_Damage[eLevel]),
            (StatCategory.SkillE, Stat.Cooldown) => (true, playerStatConfig.E_Cooldown[eLevel]),
            (StatCategory.SkillR, Stat.Damage) => (true, playerStatConfig.R_Damage[rLevel]),
            (StatCategory.SkillR, Stat.Cooldown) => (true, playerStatConfig.R_Cooldown[rLevel]),

            (StatCategory.Relic, Stat.DropChanceBonus) => (true, playerStatConfig.RelicDropChanceBonus),

            (StatCategory.Economy, Stat.CombatGoldGainMultiplier) => (true, playerStatConfig.CombatGoldGainMultiplier),
            (StatCategory.Economy, Stat.GlobalGoldGainMultiplier) => (true, playerStatConfig.GlobalGoldGainMultiplier),
            (StatCategory.Economy, Stat.DropChanceBonus) => (true, playerStatConfig.GoldDropChanceBonus),
            (StatCategory.Economy, Stat.GlobalCostDiscountRate) => (true, playerStatConfig.GlobalCostDiscountRate),
            (StatCategory.Economy, Stat.MercenaryCostDiscountRate) => (true, playerStatConfig.MercenaryCostDiscountRate),
            (StatCategory.Economy, Stat.MercenaryGoldRefundOnDeathRate) => (true, playerStatConfig.MercenaryGoldRefundOnDeathRate),
            (StatCategory.Economy, Stat.GoldBasedBonusDamageRate) => (true, playerStatConfig.GoldBasedBonusDamageRate),

            (StatCategory.SpecialAbility, Stat.HealthDrainRate) => (true, playerStatConfig.HealthDrainRate),
            (StatCategory.SpecialAbility, Stat.RespawnTime) => (true, playerStatConfig.RespawnTime),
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
            (StatCategory.SkillQ, Stat.Level) => (true, qLevel),
            (StatCategory.SkillW, Stat.Level) => (true, wLevel),
            (StatCategory.SkillE, Stat.Level) => (true, eLevel),
            (StatCategory.SkillR, Stat.Level) => (true, rLevel),
            (StatCategory.Economy, Stat.MercenaryExtraSpawnCount) => (true, mercenaryExtraSpawnCount),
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
            (StatCategory.BasicAttack, Stat.Range) => (true, BasicAttackRange),
            (StatCategory.BasicAttack, Stat.AttackSpeed) => (true, BasicAttackSpeed),

            (StatCategory.DashAttack, Stat.Damage) => (true, dashAttackDamage),
            (StatCategory.DashAttack, Stat.Distance) => (true, dashAttackDistance),
            (StatCategory.DashAttack, Stat.Duration) => (true, dashAttackDuration),
            (StatCategory.DashAttack, Stat.Cooldown) => (true, dashAttackCooldown),

            (StatCategory.SkillQ, Stat.Duration) => (true, qDuration),
            (StatCategory.SkillQ, Stat.Cooldown) => (true, qCooldown),
            (StatCategory.SkillW, Stat.Damage) => (true, wDamage),
            (StatCategory.SkillW, Stat.Cooldown) => (true, wCooldown),
            (StatCategory.SkillE, Stat.Damage) => (true, eDamage),
            (StatCategory.SkillE, Stat.Cooldown) => (true, eCooldown),
            (StatCategory.SkillR, Stat.Damage) => (true, rDamage),
            (StatCategory.SkillR, Stat.Cooldown) => (true, rCooldown),

            (StatCategory.Relic, Stat.DropChanceBonus) => (true, relicDropChanceBonus),

            (StatCategory.Economy, Stat.CombatGoldGainMultiplier) => (true, combatGoldGainMultiplier),
            (StatCategory.Economy, Stat.GlobalGoldGainMultiplier) => (true, globalGoldGainMultiplier),
            (StatCategory.Economy, Stat.DropChanceBonus) => (true, goldDropChanceBonus),
            (StatCategory.Economy, Stat.GlobalCostDiscountRate) => (true, globalCostDiscountRate),
            (StatCategory.Economy, Stat.MercenaryCostDiscountRate) => (true, mercenaryCostDiscountRate),
            (StatCategory.Economy, Stat.MercenaryGoldRefundOnDeathRate) => (true, mercenaryGoldRefundOnDeathRate),
            (StatCategory.Economy, Stat.GoldBasedBonusDamageRate) => (true, goldBasedBonusDamageRate),

            (StatCategory.SpecialAbility, Stat.HealthDrainRate) => (true, healthDrainRate),
            (StatCategory.SpecialAbility, Stat.RespawnTime) => (true, respawnTime),
            _ => (false, default)
        };

        result = resolved;
        return success;
    }

    // ================================================================
    // Utility Methods (Private)
    // ================================================================

    private bool TryGetRuntimeStatValueType(StatKey key, out RuntimeStatValueType valueType)
    {
        if (SupportedRuntimeStats.TryGetValue(key, out valueType))
            return true;

        Debug.LogWarning($"[PlayerStatComponent] Unsupported runtime stat key: ({key.category}, {key.stat})");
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

    private void UpdateCooldownCache(StatKey key, int slot, ref float cache)
    {
        float previousValue = cache;
        cache = Mathf.Max(CalculateFinalStat<float>(key), MinCooldown);
        if (!Mathf.Approximately(previousValue, cache))
            RaiseCooldownChanged(slot, cache);
    }
}
