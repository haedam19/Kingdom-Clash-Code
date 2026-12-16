using StatSystem;
using UnityEngine;

/// <summary>
/// 플레이어의 주요 스탯을 막대그래프 형태로 표시하는 Side HUD 상세 뷰입니다.
/// </summary>
public class PUI_PlayerStatus : SideHUDView
{
    [Header("스탯 바")]
    [SerializeField] private UI_StatBar healthBar;
    [SerializeField] private UI_StatBar moveSpeedBar;
    [SerializeField] private UI_StatBar damageBar;
    [SerializeField] private UI_StatBar attackSpeedBar;
    [SerializeField] private UI_StatBar healthDrainBar;

    [Header("그래프 표시 상한")]
    [SerializeField, Min(0.0001f)] private float moveSpeedDisplayMax = 15f;
    [SerializeField, Min(0.0001f)] private float damageDisplayMax = 200f;
    [SerializeField, Min(0.0001f)] private float attackSpeedDisplayMax = 5f;
    [SerializeField, Min(0.0001f)] private float healthDrainDisplayMax = 1f;

    private static readonly StatKey MaxHealthKey = new StatKey(StatCategory.BaseStat, Stat.MaxHealth);
    private static readonly StatKey MoveSpeedKey = new StatKey(StatCategory.BaseStat, Stat.MovementSpeed);
    private static readonly StatKey DamageKey = new StatKey(StatCategory.BasicAttack, Stat.Damage);
    private static readonly StatKey AttackSpeedKey = new StatKey(StatCategory.BasicAttack, Stat.AttackSpeed);
    private static readonly StatKey HealthDrainKey = new StatKey(StatCategory.SpecialAbility, Stat.HealthDrainRate);

    public override void Refresh()
    {
        PlayerController player = Managers.Instance?.PlayerCtrl;
        IStatComponent stats = player?.stat;

        RefreshHealthBar(player, stats);
        RefreshStatBar(stats, MoveSpeedKey, moveSpeedBar, moveSpeedDisplayMax);
        RefreshStatBar(stats, DamageKey, damageBar, damageDisplayMax);
        RefreshStatBar(stats, AttackSpeedKey, attackSpeedBar, attackSpeedDisplayMax);
        RefreshStatBar(stats, HealthDrainKey, healthDrainBar, healthDrainDisplayMax);
    }

    private void RefreshHealthBar(PlayerController player, IStatComponent stats)
    {
        if (healthBar == null)
            return;

        if (player != null && stats != null && stats.TryGetStat(MaxHealthKey, out float maxHealth))
        {
            healthBar.SetValue(Mathf.Max(0f, player.health), Mathf.Max(0f, maxHealth));
            return;
        }

        healthBar.SetValue(0f, 1f);
    }

    private static void RefreshStatBar(IStatComponent stats, StatKey key, UI_StatBar bar, float displayMax)
    {
        if (bar == null)
            return;

        if (stats != null && stats.TryGetStat(key, out float value))
        {
            bar.SetValue(Mathf.Max(0f, value), displayMax);
            return;
        }

        bar.SetValue(0f, displayMax);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        moveSpeedDisplayMax = Mathf.Max(0.0001f, moveSpeedDisplayMax);
        damageDisplayMax = Mathf.Max(0.0001f, damageDisplayMax);
        attackSpeedDisplayMax = Mathf.Max(0.0001f, attackSpeedDisplayMax);
        healthDrainDisplayMax = Mathf.Max(0.0001f, healthDrainDisplayMax);
    }
#endif
}