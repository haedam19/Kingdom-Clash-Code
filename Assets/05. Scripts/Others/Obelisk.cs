using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BuffSystem;
using StatSystem;

public class Obelisk : MonoBehaviour
{
    [Header("Effect Settings")]
    [SerializeField] BuffOperation op;
    [SerializeField] float value;

    [Header("References")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Sprite activeSprite;
    [SerializeField] Sprite inactiveSprite;
    [SerializeField] private BuildingIconColorSetter iconColorSetter;

    GlobalBuffSourceHandle enemyBuffHandle = GlobalBuffSourceHandle.Invalid;
    GlobalBuffSourceHandle bossBuffHandle = GlobalBuffSourceHandle.Invalid;
    private bool IsActive => enemyBuffHandle.IsValid || bossBuffHandle.IsValid;

    private void OnEnable()
    {
        UpdateIconColor();
    }

    public void EnableObelisk()
    {
        if (IsActive)
            return;

        BuffDescriptor enemyDescriptor = new BuffDescriptor();
        enemyDescriptor.displayName = "Obelisk of Suppression";
        enemyDescriptor.buffType = BuffType.Global;
        enemyDescriptor.buffTarget = BuffTarget.Enemy;
        enemyDescriptor.buffCategory = StatCategory.BasicAttack;
        enemyDescriptor.buffStat = Stat.Damage;
        enemyDescriptor.buffOperation = op;
        enemyDescriptor.value = value;
        enemyDescriptor.duration = 0f;

        BuffDescriptor bossDescriptor = new BuffDescriptor();
        bossDescriptor.displayName = "Obelisk of Suppression";
        bossDescriptor.buffType = BuffType.Global;
        bossDescriptor.buffTarget = BuffTarget.Boss;
        bossDescriptor.buffCategory = StatCategory.BasicAttack;
        bossDescriptor.buffStat = Stat.Damage;
        bossDescriptor.buffOperation = op;
        bossDescriptor.value = value;
        bossDescriptor.duration = 0f;

        enemyBuffHandle = Managers.buffManager.ApplyGlobalBuff(enemyDescriptor);
        bossBuffHandle = Managers.buffManager.ApplyGlobalBuff(bossDescriptor);
        if (IsActive)
            UpdateVisualState();
    }

    public void DisableObelisk()
    {
        if (!IsActive)
            return;

        bool enemyRemoved = !enemyBuffHandle.IsValid || Managers.buffManager.RemoveGlobalBuff(enemyBuffHandle);
        bool bossRemoved = !bossBuffHandle.IsValid || Managers.buffManager.RemoveGlobalBuff(bossBuffHandle);

        if (!enemyRemoved || !bossRemoved)
            Debug.LogError("버프매니저에서 해당 버프를 찾지 못했습니다. 버프가 이미 제거된 것으로 간주합니다.");

        enemyBuffHandle = GlobalBuffSourceHandle.Invalid;
        bossBuffHandle = GlobalBuffSourceHandle.Invalid;
        UpdateVisualState();
    }

    bool EnsureSpriteRendererReference()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        return spriteRenderer != null;
    }

    void UpdateVisualState()
    {
        if (EnsureSpriteRendererReference())
            spriteRenderer.sprite = IsActive ? activeSprite : inactiveSprite;
        UpdateIconColor();
    }

    private void UpdateIconColor()
    {
        if (iconColorSetter == null)
            return;

        if (IsActive)
            iconColorSetter.SetActive();
        else
            iconColorSetter.SetInactive();
    }
}
