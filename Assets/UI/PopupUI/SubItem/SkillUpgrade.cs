using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[System.Serializable]
public struct SkillUpgrade
{
    [field: SerializeField] public int _upgradeCost { get; private set; }
    [SerializeField] private UnityEvent _upgradeAction;

    // finalCost: 할인 등 비용 정책이 반영된 최종 결제가 (UpgradeChain이 계산해서 전달)
    public bool Purchase(bool test, int finalCost)
    {
        bool approved = test || Managers.goldManager.Purchase(finalCost);
        if (approved) _upgradeAction.Invoke();
        return approved;
    }
}