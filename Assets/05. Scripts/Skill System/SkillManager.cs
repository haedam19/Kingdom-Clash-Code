using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// <para>
/// 유닛이 가진 스킬들의 쿨타임과 Skill Lock을 관리합니다.
/// </para>
/// SkillSet 오브젝트에 부착하세요.
/// </summary>
public class SkillManager : MonoBehaviour
{
    private UnitController controller;
    private IStatComponent subscribedStat;
    public float remainGlobalCoolDown = 0;
    private bool mutex = true;

    [Serializable]
    public class SkillSlot
    {
        public Skill skill;
        public float baseGlobalCoolDown;
        public float baseCoolDown;
        public float remainCoolDown;
    }

    public List<SkillSlot> slots;

    public void Init(UnitController controller)
    {
        this.controller = controller;
        for (int i = 0; i < slots.Count; i++)
            slots[i].baseCoolDown = controller.GetCooldownValue(i);

        TrySubscribeCooldownChanged();
    }

    void Update()
    {
        // Remaining Cooldown Calculation
        remainGlobalCoolDown = Mathf.Max(0f, remainGlobalCoolDown - Time.deltaTime);
        foreach (SkillSlot slot in slots)
        {
            slot.remainCoolDown = Mathf.Max(0f, slot.remainCoolDown - Time.deltaTime);
        }
    }

    public bool isSkillReady(int idx)
    {
        if (idx >= slots.Count)
        {
            Debug.LogError("슬롯에 스킬이 없습니다.");
            return false;
        }

        return mutex
            && ((slots[idx].remainCoolDown <= 0)
            && (slots[idx].baseGlobalCoolDown <= 0 || remainGlobalCoolDown <= 0));
    }

    public void UseSkill(int idx)
    {
        if (isSkillReady(idx))
        {
            // 스킬 시전과 쿨타임 적용
            slots[idx].remainCoolDown = slots[idx].baseCoolDown;
            if (slots[idx].baseGlobalCoolDown > 0f)
                remainGlobalCoolDown = slots[idx].baseGlobalCoolDown;
            slots[idx].skill.LaunchSkill();
        }
    }

    public void LockSkills()
    {
        mutex = false;
    }

    public void UnlockSkills()
    {
        mutex = true;
    }

    public bool GetMutex() { return mutex; }

    public void ForceStop()
    {
        foreach(SkillSlot slot in slots)
        {
            if (slot.skill.isActive)
                slot.skill.ForceStopSkill();
        }
        UnlockSkills(); // Skill Lock 확실한 반환을 위해 호출
    }

    public void ReadyAllSkills()
    {
        foreach (SkillSlot slot in slots)
            slot.remainCoolDown = 0f;
    }

    public void SetRemainCooldown(int idx, float value)
    {
        if (idx < 0 || idx >= slots.Count)
            return;

        slots[idx].remainCoolDown = Mathf.Max(0f, value);
    }

    public void ClearCooldown(int idx)
    {
        SetRemainCooldown(idx, 0f);
    }

    private void OnEnable()
    {
        TrySubscribeCooldownChanged();
    }

    private void OnDisable()
    {
        ForceStop();
        UnsubscribeCooldownChanged();
    }

    /// <summary>
    /// 스탯 컴포넌트의 쿨다운 변경 이벤트를 구독.
    /// 스탯 컴포넌트 초기화 전에 OnEnabled 호출로 구독을 시도할 수 있으므로
    /// 멱등성 있게 구현하여 스탯 컴포넌트 초기화 이후에 다시 구독 시도할 수 있도록 함.
    /// </summary>
    private void TrySubscribeCooldownChanged()
    {
        // 이미 스탯 컴포넌트 구독 중이면 중복 구독 X
        if (subscribedStat != null)
            return;

        // 구독 불가능 상태면 구독 시도 X
        if (controller == null || controller.stat == null)
            return;

        subscribedStat = controller.stat;
        subscribedStat.OnCooldownChanged += HandleCooldownChanged;
    }

    private void UnsubscribeCooldownChanged()
    {
        if (subscribedStat == null)
            return;

        subscribedStat.OnCooldownChanged -= HandleCooldownChanged;
        subscribedStat = null;
    }

    void HandleCooldownChanged(int slot, float newValue)
    {
        if (slot < 0 || slot >= slots.Count)
            return;
        slots[slot].baseCoolDown = newValue;
    }
}
