using System.Collections.Generic;
using StatSystem;
using UnityEngine;

// 스킬 업그레이드 UI(UpgradeChain)와 플레이어 스탯(PlayerController.stat) 사이의 어댑터.
//
// 설계 의도:
//  - UpgradeChain / PUI_SkillUpgradeUI 는 스킬/스탯을 전혀 모른다. (범용 UI로 유지)
//  - 스탯을 읽고 쓰는 로직은 전부 이 어댑터에 격리한다.
//  - 팝업이 열릴 때(= 이 컴포넌트가 붙은 오브젝트가 생성될 때) 레벨 상태를 1회 동기화한다.
//
// 매핑(A안): 칸 i = 스킬 레벨 i. 플레이어 레벨 L이면 칸 0..L 소유(불 켜짐), 칸 L+1이 다음 구매 대상.
// 비용은 "칸 i(= 레벨 i)를 구매하는 값" = 레벨 (i-1)->i 비용이며, 칸 0(레벨 0)은 기본 소유라 무료.
//
// Bootstrapper(Start)가 각 체인의 버튼 목록을 세팅한 뒤에 실행되어야 하므로
// 실행 순서를 뒤로 미룬다.
[DefaultExecutionOrder(100)]
public class PlayerSkillUpgradeAdapter : MonoBehaviour
{
    [SerializeField] UpgradeChain qChain;
    [SerializeField] UpgradeChain wChain;
    [SerializeField] UpgradeChain eChain;
    [SerializeField] UpgradeChain rChain;

    IStatComponent _stat;

    // 스킬별 레벨 모디파이어 id. 스킬 레벨의 base는 0이므로 additive N 모디파이어로 레벨 N을 표현한다.
    readonly Dictionary<StatCategory, int> _levelModifierIds = new Dictionary<StatCategory, int>();

    void Start()
    {
        PlayerController controller = FindObjectOfType<PlayerController>();
        _stat = controller != null ? controller.stat : null;
        if (_stat == null)
        {
            Debug.LogError("[PlayerSkillUpgradeAdapter] PlayerController.stat을 찾지 못했습니다. 스킬 UI 동기화를 건너뜁니다.");
            return;
        }

        Bind(qChain, StatCategory.SkillQ);
        Bind(wChain, StatCategory.SkillW);
        Bind(eChain, StatCategory.SkillE);
        Bind(rChain, StatCategory.SkillR);
    }

    void Update()
    {
        RefreshPrice(qChain);
        RefreshPrice(wChain);
        RefreshPrice(eChain);
        RefreshPrice(rChain);
    }

    void Bind(UpgradeChain chain, StatCategory category)
    {
        if (chain == null) return;

        // 1) 비용 정책 주입: 전역 할인율을 반영한 최종가를 표시/결제 공용으로 쓴다.
        //    (InitializeToStep보다 먼저 주입해야 초기 가격표부터 할인가로 표시된다)
        chain.SetCostPolicy(ApplyGlobalDiscount);

        // 2) 현재 레벨을 읽어 UI 초기 상태를 맞춘다. (스탯 -> UI, 1회)
        _stat.TryGetStat(new StatKey(category, Stat.Level), out int level);
        chain.InitializeToStep(level);

        // 3) 구매로 레벨이 오르면 스탯에 반영한다. (UI -> 스탯)
        chain.Upgraded += newLevel => RaiseSkillLevel(category, newLevel);
    }

    // 할인 계산은 공용 정책(CostPolicy)에 위임한다. 결제 순간의 할인율이 항상 반영된다.
    int ApplyGlobalDiscount(int baseCost)
    {
        return CostPolicy.ApplyGlobalDiscount(baseCost);
    }

    void RefreshPrice(UpgradeChain chain)
    {
        if (chain == null) return;

        chain.RefreshPriceTag();
    }

    // 해당 스킬의 레벨을 newLevel(절대값)로 설정한다.
    // base 0 + additive newLevel = 레벨 newLevel. 스킬당 모디파이어 하나를 유지하며 값만 갱신.
    void RaiseSkillLevel(StatCategory category, int newLevel)
    {
        StatKey key = new StatKey(category, Stat.Level);

        if (_levelModifierIds.TryGetValue(category, out int modifierId))
        {
            _stat.UpdateStatModifier(key, modifierId, StatModifierOperation.Additive, newLevel);
        }
        else
        {
            int id = _stat.ApplyStatModifier(key, StatModifierOperation.Additive, newLevel);
            if (id == -1)
            {
                Debug.LogError($"[PlayerSkillUpgradeAdapter] 스킬 레벨 모디파이어 적용 실패: {category}");
                return;
            }
            _levelModifierIds[category] = id;
        }
    }
}
