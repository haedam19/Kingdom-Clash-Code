using BuffSystem;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StatSystem
{
    public enum StatCategory
    {
        BaseStat,
        BasicAttack,    // 기본 공격 관련

        // Player-only
        DashAttack,
        SkillQ,
        SkillW,
        SkillE,
        SkillR,
        Relic,
        Economy,        // 경제 관련

        // Boss
        BossSkill1,
        BossSkill2,
        BossSkill3,

        // etc
        SpecialAbility,  // 일반적인 스탯과는 다른 특수 능력 관련 수치
        Spawn            // 미니언 소환 관련
    }

    public enum Stat
    {
        TargetingPriority, // 타겟팅 우선순위
        MaxHealth,         // 최대 체력
        Damage,            // 공격기의 피해량
        TargetMaxHPBasedDamage,  // 공격기의 대상 최대 체력 비례 피해량
        AttackSpeed,       // 공격 속도
        Cooldown,          // 쿨타임
        MovementSpeed,     // 이동 속도
        Range,             // 공격 범위
        HealthRegen,       // 체력 재생 (초당 최대체력 대비 회복량. %값 기록)
        Level,             // 레벨 (플레이어 일부 스탯의 base값 갱신에 사용)
        Duration,
        Distance,

        Cost,                                 // 구매 비용
        CombatGoldGainMultiplier,             // 전투(처치/드랍) 골드 획득량 배율
        GlobalGoldGainMultiplier,             // 모든 골드 획득량 배율
        DropChanceBonus,                      // 드랍 추가 확률
        GlobalCostDiscountRate,               // 전체 할인율
        MercenaryCostDiscountRate,            // 용병 할인율
        MercenaryExtraSpawnCount,             // 용병 추가 소환량
        MercenaryGoldRefundOnDeathRate,       // 사망 시 골드 환급율
        GoldBasedBonusDamageRate,             // 보유 골드 비례 추뎀 계수 (예시: 0.1이면 골드당 0.1 추가데미지)

        DamageReflectionChance,      // 데미지 반사 확률
        DamageReflectionRate,        // 데미지 반사율

        HealthDrainRate,
        RespawnTime,

        MinionSpawnInterval,
        MinionSpawnCountPerLane
    }

    // 일반 계산식: (final value) = ((base value) + sum(additive values)) * sum(multiplicative values)
    public enum StatModifierOperation
    {
        Additive,
        Multiplicative,
    }

    public readonly struct StatKey : IEquatable<StatKey>
    {
        public readonly StatCategory category;
        public readonly Stat stat;

        public StatKey(StatCategory category, Stat stat)
        {
            this.category = category;
            this.stat = stat;
        }

        public bool Equals(StatKey other)
        {
            return category == other.category && stat == other.stat;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((int)category * 397) ^ (int)stat;
            }
        }
    }
}
