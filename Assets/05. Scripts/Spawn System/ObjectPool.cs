using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ObjectInfo
{
    public GameObject goPrefab; // 유닛 프리팹
    [HideInInspector] public UnitId unitId = UnitId.None; // 유닛 ID
    public GameObject minimapIcon; // 해당 유닛의 미니맵 아이콘
    public int count; // 미리 생성해둘 유닛 수
    public Transform tParent; // 부모 오브젝트 (hierarchy 정리용)
}

public class ObjectPool : MonoBehaviour
{
    #region Singleton
    private static ObjectPool instance;
    public static ObjectPool Instance { get { return instance; } }

    internal static void ResetSessionState()
    {
        instance = null;
    }
    #endregion

    [HideInInspector] public Transform hpBarCanvas; // 유닛들 체력바 드로우할 캔버스
    [SerializeField] ObjectInfo[] objectInfo = null;

    public Dictionary<UnitId, Queue<GameObject>> unitQueueDict = new Dictionary<UnitId, Queue<GameObject>>();
    public Dictionary<string, Queue<GameObject>> minionQueueDict = new Dictionary<string, Queue<GameObject>>(); // 삭제하고 unitQueueDict로 통합 예정
    public Dictionary<string, Queue<GameObject>> mercenaryQueueDict = new Dictionary<string, Queue<GameObject>>(); // 삭제하고 unitQueueDict로 통합 예정

    public Queue<GameObject> minionQueue = new Queue<GameObject>(); // 6
    public List<Queue<GameObject>> mercenaryQueues = new List<Queue<GameObject>>(3); // 7, 8, 9

    [Header("Default Icons")]
    public GameObject enemyIcon;
    public GameObject minionIcon;

    public void SpawnSysInit()
    {
        // 초기화가 타 클래스에 종속적이므로 Awake, Start가 아닌 별도 Init 함수로 초기화

        if (instance == null)
        {
            instance = this;
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }

        hpBarCanvas = transform.Find("HPBars");

        CacheUnitIds(UnitAliasCatalog.Instance);
    }

    private void CacheUnitIds(UnitAliasCatalog unitAliases)
    {
        for (int i = 0; i < objectInfo.Length; i++)
        {
            string name = objectInfo[i].goPrefab.name;
            if (unitAliases.TryGetUnitId(name, out UnitId unitId))
            {
                objectInfo[i].unitId = unitId; // ObjectInfo에도 UnitId 기록
            }
            else
            {
                Debug.LogError($"[ObjectPool] Cannot specify UnitId from prefab name: {name}");
            }
        }
    }

    Queue<GameObject> InsertQueue(ObjectInfo objectInfo)
    {
        Queue<GameObject> queue = new Queue<GameObject>();

        for (int i = 0; i < objectInfo.count; i++)
        {
            GameObject clone = Instantiate(objectInfo.goPrefab, transform.position, Quaternion.identity);
            clone.SetActive(false);

            // 일반 오브젝트인 경우
            if (objectInfo.tParent != null)
            {
                clone.transform.SetParent(objectInfo.tParent);
            }
            else
            {
                clone.transform.SetParent(this.transform);
            }

            if (objectInfo.minimapIcon)
            {
                // 유닛별 전용 아이콘 있다면 우선 적용
                GameObject Icon = Instantiate(objectInfo.minimapIcon, transform.position, Quaternion.identity);
                Icon.transform.SetParent(clone.transform);
            }
            else if (clone.CompareTag("enemy") && enemyIcon)
            {
                // 적 유닛 기본 아이콘
                GameObject Icon = Instantiate(enemyIcon, transform.position, Quaternion.identity);
                Icon.transform.SetParent(clone.transform);
            }
            else if (clone.CompareTag("minion") && minionIcon)
            {
                // 미니언 기본 아이콘
                GameObject Icon = Instantiate(minionIcon, transform.position, Quaternion.identity);
                Icon.transform.SetParent(clone.transform);
            }
            queue.Enqueue(clone);
        }

        return queue;
    }

    public void ReturnToQueue(GameObject gameObject)
    {
        
    }

    public ObjectInfo[] GetObjectInfoArray()
    {
        return (ObjectInfo[])objectInfo.Clone();
    }

    public void OverrideEnemyObjectInfoCOunt(Dictionary<UnitId, int> countInfo)
    {
        for (int i = 0; i < objectInfo.Length; i++)
        {
            UnitId unitId = objectInfo[i].unitId;
            if (!IsEnemyPoolUnit(unitId))
                continue;

            objectInfo[i].count = 0;
            if (countInfo.TryGetValue(unitId, out int count))
            {
                objectInfo[i].count = count;
            }
        }
    }

    private static bool IsEnemyPoolUnit(UnitId unitId)
    {
        return unitId >= UnitId.E_Swordman && unitId <= UnitId.MB_Paladin_Combatant;
    }

    public void BuildQueue()
    {
        for (int i = 0; i < objectInfo.Length; i++)
        {
            Queue<GameObject> queue = InsertQueue(objectInfo[i]);
            unitQueueDict.Add(objectInfo[i].unitId, queue);
        }
    }

    public void RefillQueue(UnitId unitId)
    {
        int i = 0;
        for(i = 0; i < objectInfo.Length; i++)
        {
            if (objectInfo[i].unitId == unitId)
                break;
        }
        Queue<GameObject> queue = InsertQueue(objectInfo[i]);
        unitQueueDict[unitId] = queue;
    }
}
