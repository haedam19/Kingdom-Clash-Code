using UnityEngine;

[CreateAssetMenu(fileName = "Player Stat Config", menuName = "Game/Player Stat Config")]
public class PlayerStatConfig : UnitStatConfig
{
    // Constatns
    // 레벨은 0-based
    public const int Q_MaxLevel = 3;
    public const int W_MaxLevel = 3;
    public const int E_MaxLevel = 3;
    public const int R_MaxLevel = 3;

    [Header("Dash Attack")]
    public float dashAttackDamage = 8.0f;
    public float dashAttackDistance = 30.0f;
    public float dashAttackDuration = 0.2f;
    public float dashAttackCooldown = 2.5f;

    [Header("Skill Q")]
    public float[] Q_DmgBonusRate = { 0.0f, 0.0f, 0.0f, 0.5f }; // 레벨에만 의존
    public float[] Q_MsBonusRate = { 0.3f, 0.5f, 0.7f, 0.9f };  // 레벨에만 의존
    public float[] Q_AsBonusRate = { 0.6f, 0.9f, 1.2f, 1.5f };  // 레벨에만 의존
    public float[] Q_Duration = { 10f, 10f, 10f, 10f };
    public float[] Q_Cooldown = { 20f, 20f, 20f, 20f };

    [Header("Skill W")]
    public float[] W_Damage = { 8f, 9f, 10f, 11f };
    public float[] W_Cooldown = { 10f, 9f, 8f, 7f };
    public float[] W_Distance = { 37.5f, 42.5f, 47.5f, 52.5f }; // 레벨에만 의존
    public float[] W_Duration = { 0.25f, 0.27f, 0.39f, 0.31f }; // 레벨에만 의존. 돌진 거리가 길어지는 만큼 증가, 하지만 조금 더 빨라지게

    [Header("Skill E")]
    public float[] E_Damage = { 7f, 7f, 7f, 7f };
    public float[] E_Cooldown = { 10f, 10f, 10f, 10f };
    public float[] E_MainTargetDamageRate = { 1f, 1.5f, 2f, 2.5f }; // 레벨에만 의존
    public float[] E_StunTime = { 1f, 1.25f, 1.5f, 2f };            // 레벨에만 의존

    [Header("Skill R")]
    public float[] R_Damage = { 2f, 3f, 4f, 5f };
    public float[] R_Cooldown = { 30f, 30f, 30f, 30f };
    public int[] R_ShotCounts = { 6, 6, 6, 6 };          // 레벨에만 의존
    public float[] R_Penetration = { 2f, 3f, 4f, 6f };   // 레벨에만 의존

    [Header("Relic")]
    public float RelicDropChanceBonus;

    [Header("Economy")]
    public float CombatGoldGainMultiplier = 1f; // 배율 스탯이므로 기본값 1 (0이면 골드 수급이 막힘)
    public float GlobalGoldGainMultiplier = 1f; // 배율 스탯이므로 기본값 1 (0이면 골드 수급이 막힘)
    public float GoldDropChanceBonus;
    public float GlobalCostDiscountRate;
    public float MercenaryCostDiscountRate;
    public int MercenaryExtraSpawnCount;
    public float MercenaryGoldRefundOnDeathRate;
    public float GoldBasedBonusDamageRate;

    [Header("SpecialAbility")]
    public float HealthDrainRate = 0.05f;
    public float RespawnTime = 5f;
}
