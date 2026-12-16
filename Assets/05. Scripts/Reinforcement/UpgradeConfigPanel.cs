using StatSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UpgradeConfigPanel : MonoBehaviour
{
    StatKey maxHealthKey = new StatKey(StatCategory.BaseStat, Stat.MaxHealth);
    StatKey movementSpeedKey = new StatKey(StatCategory.BaseStat, Stat.MovementSpeed);
    StatKey attackDamageKey = new StatKey(StatCategory.BasicAttack, Stat.Damage);
    StatKey attackRangeKey = new StatKey(StatCategory.BasicAttack, Stat.Range);
    StatKey skillQKey = new StatKey(StatCategory.SkillQ, Stat.Level);
    StatKey skillWKey = new StatKey(StatCategory.SkillW, Stat.Level);
    StatKey skillEKey = new StatKey(StatCategory.SkillE, Stat.Level);
    StatKey skillRKey = new StatKey(StatCategory.SkillR, Stat.Level);

    [SerializeField] PlayerController controller;

    PlayerStatComponent playerStat;
    Button QExclusivityToggleBtn;
    Button FreePurchaseToggleBtn;

    Dictionary<StatKey, int> modifierIdMap = new Dictionary<StatKey, int>();

    [SerializeField] List<TMPro.TMP_Text> display;

    // Start is called before the first frame update
    void Start()
    {
        playerStat = FindObjectOfType<PlayerController>()?.stat as PlayerStatComponent;
        if (playerStat == null)
        {
            DeactivateConfigPanel();
            return;
        }
        QExclusivityToggleBtn = transform.Find("Q Unable Other Skills").GetComponentInChildren<Button>();
        FreePurchaseToggleBtn = transform.Find("Free Purchase").GetComponentInChildren<Button>();
        RefreshDisplay();
    }

    public void ConfigMaxHealth(float offset)
    {
        const float minValue = 0f;
        const float maxValue = 100f;

        if (offset == 0f)
            return;

        Config(maxHealthKey, offset, minValue, maxValue);
    }

    /// <summary> 플레이어의 이동속도를 offset만큼 더합니다. </summary>
    public void ConfigMovementSpeed(float offset)
    {
        const float minValue = 0f;
        const float maxValue = 10f;

        if (offset == 0f)
            return;
        Config(movementSpeedKey, offset, minValue, maxValue);
    }

    /// <summary> 플레이어의 기본 공격 공격력을 offset만큼 더합니다. </summary>
    public void ConfigAttackDamage(float offset)
    {
        const float minValue = 0f;
        const float maxValue = 10f;

        if (offset == 0f)
            return;
        Config(attackDamageKey, offset, minValue, maxValue);
    }

    /// <summary> 플레이어의 기본 공격 범위를 offset만큼 더합니다. </summary>
    public void ConfigAttackRange(float offset)
    {
        const float minValue = 0f;
        const float maxValue = 8f;

        if (offset == 0f)
            return;
        Config(attackRangeKey, offset, minValue, maxValue);
    }

    /// <summary> 플레이어의 Q 스킬 레벨을 offset만큼 더합니다. </summary>
    public void ConfigQ(int offset)
    {
        if (offset != 0)
            Config(skillQKey, (float)offset, 0f, 3f);
    }

    /// <summary> 플레이어의 W 스킬 레벨을 offset만큼 더합니다. </summary>
    public void ConfigW(int offset)
    {
        if (offset != 0)
            Config(skillWKey, (float)offset, 0f, 3f);
    }

    /// <summary> 플레이어의 E 스킬 레벨을 offset만큼 더합니다. </summary>
    public void ConfigE(int offset)
    {
        if (offset != 0)
            Config(skillEKey, (float)offset, 0f, 3f);
    }

    /// <summary> 플레이어의 R 스킬 레벨을 offset만큼 더합니다. </summary>
    public void ConfigR(int offset)
    {
        if (offset != 0)
            Config(skillRKey, (float)offset, 0f, 3f);
    }

    public void ToggleQSkillExclusivity()
    {
        // Disalbed -> Enabled
        if(controller.Q_Exclusivity)
        {
            controller.Q_Exclusivity = false;
            Image img = QExclusivityToggleBtn.GetComponent<Image>();
            img.color = new Color(0f, 1f, 0.375f);
            QExclusivityToggleBtn.GetComponentInChildren<TMPro.TMP_Text>().text = "E";
        }
        // Enabled -> Disabled
        else
        {
            controller.Q_Exclusivity = true;
            Image img = QExclusivityToggleBtn.GetComponent<Image>();
            img.color = new Color(0.85f, 0.1f, 0.25f);
            QExclusivityToggleBtn.GetComponentInChildren<TMPro.TMP_Text>().text = "D";
        }
    }

    public void ToggleFreePurchase()
    {
        // Normal -> Free Purchase Mode
        if (!Managers.goldManager.freePurchaseMode)
        {
            Managers.goldManager.freePurchaseMode = true;
            Image img = FreePurchaseToggleBtn.GetComponent<Image>();
            img.color = new Color(0f, 1f, 0.375f);
            FreePurchaseToggleBtn.GetComponentInChildren<TMPro.TMP_Text>().text = "E";
        }
        // Free Purchase Mode -> Normal
        else
        {
            Managers.goldManager.freePurchaseMode = false;
            Image img = FreePurchaseToggleBtn.GetComponent<Image>();
            img.color = new Color(0.85f, 0.1f, 0.25f);
            FreePurchaseToggleBtn.GetComponentInChildren<TMPro.TMP_Text>().text = "D";
        }
    }

    private float Config(StatKey key, float offset, float minValue, float maxValue)
    {
        float newValue;
        int modifierId;
        if (modifierIdMap.TryGetValue(key, out modifierId))
        {
            playerStat.TryFindModifier(key, modifierId, out StatModifierOperation op, out float currentValue);
            newValue = Mathf.Clamp(currentValue + offset, minValue, maxValue);
            if (newValue == 0)
            {
                playerStat.RemoveStatModifier(key, modifierId);
                modifierIdMap.Remove(key);
            }
            else
                playerStat.UpdateStatModifier(key, modifierId, op, newValue);
        }
        else
        {
            newValue = Mathf.Clamp(offset, minValue, maxValue);
            if (newValue != 0)
            {
                modifierId = playerStat.ApplyStatModifier(key, StatModifierOperation.Additive, newValue);
                if (modifierId == -1)
                    Debug.LogError("[UpgradeConfigPanel] Failed to apply stat modifier. Please check stat key is valid.");
                else
                    modifierIdMap.Add(key, modifierId);
            }
            
        }

        RefreshDisplay();
        return newValue;
    }

    private void RefreshDisplay()
    {
        if (display == null || display.Count < 8)
            return;

        display[0].text = GetDisplayValue(maxHealthKey);
        display[1].text = GetDisplayValue(movementSpeedKey);
        display[2].text = GetDisplayValue(attackDamageKey);
        display[3].text = GetDisplayValue(attackRangeKey);
        display[4].text = GetDisplayValue(skillQKey);
        display[5].text = GetDisplayValue(skillWKey);
        display[6].text = GetDisplayValue(skillEKey);
        display[7].text = GetDisplayValue(skillRKey);
    }

    private void DeactivateConfigPanel()
    {
        Debug.LogError("[UpgradeConfigPaenl] Failed to find player stat component. Upgrade Config Panel is deactivated.");
        gameObject.SetActive(false);
    }

    private string GetDisplayValue(StatKey key)
    {
        if (!modifierIdMap.TryGetValue(key, out int modifierId))
            return "0.0";

        if (!playerStat.TryFindModifier(key, modifierId, out _, out float value))
            return "0.0";

        return value.ToString("0.0");
    }
}
