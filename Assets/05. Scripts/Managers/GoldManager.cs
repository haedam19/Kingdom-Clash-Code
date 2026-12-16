using UnityEngine;
using StatSystem;

[System.Flags]
public enum GoldSource
{
    None = 0,
    Kill = 1 << 0,    // 1
    Drop = 1 << 1,    // 2
    Sale = 1 << 2,    // 4
    Other = 1 << 3,   // 8
    Refund = 1 << 4,  // 구매 취소/사망 환급. 골드 획득 배율을 적용하지 않습니다.
}

public class GoldManager : MonoBehaviour
{
    public const float MaxGold = 5000f;

    [SerializeField]
    private float incomesPerSecond = 1f;
    [SerializeField]
    private float currentGold = 200f;
    
    private int skillUpgradePoint = 0;

    float oneSecTimer = 0f;
    public bool freePurchaseMode = false;
    
    public float Balance { get { return currentGold; } } // 잔고 확인용 getter


    // Update is called once per frame
    void Update()
    {
        oneSecTimer += Time.deltaTime;
        if (oneSecTimer >= 1f)
        {
            oneSecTimer -= 1f;
            currentGold += incomesPerSecond;
            if (currentGold > MaxGold)
                currentGold = MaxGold;
        }
    }

    public void EarnGold(float amount, GoldSource source)
    {
        float multiplier = CalcMultiplier(source);
 
        currentGold += (amount * multiplier);
        if (currentGold > MaxGold)
            currentGold = MaxGold;
    }

    public bool Purchase(float price)
    {
        if (freePurchaseMode)
        {
            return true; // Free purchase mode allows all purchases
        }

        if (currentGold < price)
        {
            return false;
        }
        else
        {
            currentGold -= price;
            return true;
        }
    }

    public bool PurchaseSkillUpgrade()
    {
        if (freePurchaseMode)
        {
            return true;
        }
        if (skillUpgradePoint > 0)
        {
            skillUpgradePoint--;
            return true;
        }
        else
        {
            return false;
        }
    }

    private float CalcMultiplier(GoldSource source)
    {
        if (source == GoldSource.Refund)
            return 1f;

        const GoldSource combatGoldGainMultiplierMask = GoldSource.Kill | GoldSource.Drop;

        // Basic Global Multiplier
        if (!Managers.Instance.PlayerCtrl.stat.TryGetStat(new StatKey(StatCategory.Economy, Stat.GlobalGoldGainMultiplier), out float globalMultiplier))
        {
            Debug.LogError("전역 골드 획득 배율을 불러오는 데에 실패했습니다. 1로 폴백합니다.");
            globalMultiplier = 1f;
        }
        else if (globalMultiplier <= 0f)
        {
            Debug.LogWarning("전역 골드 획득 계수가 0이하 확인되었습니다. 0으로 폴백합니다. 의도된 동작인지 확인하십시오.");
            globalMultiplier = 0f;
        }

        // Apply Combat Multiplier
        if ((combatGoldGainMultiplierMask & source) != 0)
        {
            bool success = Managers.Instance.PlayerCtrl.stat.TryGetStat(new StatKey(StatCategory.Economy, Stat.CombatGoldGainMultiplier), out float combatMultiplier);
            if (!success)
            {
                Debug.LogError("전투 골드 획득 배율을 불러오는 데에 실패했습니다. 1로 폴백합니다.");
                combatMultiplier = 1f;
            }
            else if (combatMultiplier <= 0f)
            {
                Debug.LogWarning("전투 골드 획득 계수가 0이하 확인되었습니다. 0으로 폴백합니다. 의도된 동작인지 확인하십시오.");
                combatMultiplier = 0f;
            }
            globalMultiplier *= combatMultiplier;
        }
        
        return globalMultiplier;
    }
}
