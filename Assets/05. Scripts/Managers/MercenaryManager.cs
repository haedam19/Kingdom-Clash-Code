using BuffSystem;
using StatSystem;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Profiling;


public class MercenaryManager : MonoBehaviour
{
    public struct MercenaryData
    {
        public UnitId mercenaryId;
        public float damage;
        public float maxHealth;
        public float price;

        public static readonly MercenaryData Empty;
        public bool IsEmpty => mercenaryId == UnitId.None
            && damage == 0f
            && maxHealth == 0f
            && price == 0f;
    }

    MinionSpawnManager minionSpawnManager = null;
    public MercenaryData[] mercenaryDataList = null;

    private void Awake()
    {
        minionSpawnManager = FindObjectOfType<MinionSpawnManager>();
        if (minionSpawnManager == null)
        {
            Debug.LogError("MinionSpawnManager not found in the scene.");
        }

        #region Load Mercenary Data
        mercenaryDataList = new MercenaryData[3];
        AIController[] aiControllers = new AIController[3];

        // 용병 프리팹 로드해서 AIController 얻기
        GameObject mercenaryA = Resources.Load<GameObject>("Prefabs/Mercenary-A");
        GameObject mercenaryB = Resources.Load<GameObject>("Prefabs/Mercenary-B");
        GameObject mercenaryC = Resources.Load<GameObject>("Prefabs/Mercenary-C");
        aiControllers[0] = mercenaryA.GetComponent<AIController>();
        aiControllers[1] = mercenaryB.GetComponent<AIController>();
        aiControllers[2] = mercenaryC.GetComponent<AIController>();

        //AIController 배열 순회하며 데이터 추출 -> mercenaryDatas 배열에 저장
        for (int i = 0; i < 3; i++)
        {
            if (aiControllers[i] == null)
            {
                Debug.LogError("AIController is null");
                continue;
            }
            bool success = aiControllers[i].TryExportMercenaryDefaultData(out mercenaryDataList[i]);
            if (!success)
                Debug.LogError("Failed to Load Mercenary Data.");
        }
        #endregion
    }

    public void SpawnMercenary(int mercenaryId, int paidPrice)
    {
        UnitId id;
        switch (mercenaryId)
        {
            case 0:
                id = UnitId.Mercenary_A;
                break;
            case 1:
                id = UnitId.Mercenary_B;
                break;
            case 2:
                id = UnitId.Mercenary_C;
                break;
            default:
                Debug.LogError("Invalid mercenaryId: " + mercenaryId);
                return;
        }

        minionSpawnManager.Spawn(id, GetMercenarySpawnCountPerLane(), Mathf.Max(0, paidPrice));
    }

    /// <summary> 상점 표기용 최종 공격력. 프리팹 기본값에 용병 대상 글로벌 버프를 직접 반영해 계산한다.
    public float GetMercenaryAttackDamage(int mercenaryIndex)
    {
        List<float> buffValues = Managers.buffManager.GetGlobalBuffValues(BuffTarget.Mercenary, StatCategory.BasicAttack, Stat.Damage);
        if (buffValues.Count == 0)
            return mercenaryDataList[mercenaryIndex].damage;

        return (mercenaryDataList[mercenaryIndex].damage + buffValues[0]) * buffValues[1];
    }

    /// <summary> 상점 표기용 최종 최대 체력. 프리팹 기본값에 용병 대상 글로벌 버프를 직접 반영해 계산한다.
    public float GetMercenaryMaxHealth(int mercenaryIndex)
    {
        List<float> buffValues = Managers.buffManager.GetGlobalBuffValues(BuffTarget.Mercenary, StatCategory.BaseStat, Stat.MaxHealth);
        if (buffValues.Count == 0)
            return mercenaryDataList[mercenaryIndex].maxHealth;

        return (mercenaryDataList[mercenaryIndex].maxHealth + buffValues[0]) * buffValues[1];
    }

    /// <summary> 전역/용병 할인이 적용된 최종 판매가. 할인 계산은 공용 정책(CostPolicy)에 위임한다. </summary>
    public int GetMercenaryPrice(int mercenaryIndex)
    {
        return CostPolicy.ApplyMercenaryDiscount(mercenaryDataList[mercenaryIndex].price);
    }

    public int GetMercenarySpawnCountPerLane()
    {
        Managers.Instance.PlayerCtrl.stat.TryGetStat(new StatKey(StatCategory.Economy, Stat.MercenaryExtraSpawnCount), out int extraSpawnCount);
        return extraSpawnCount + 1;
    }
}
