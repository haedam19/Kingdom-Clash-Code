using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MinionSpawnManager : MonoBehaviour
{
    [SerializeField]
    protected bool spawnON = true;

    [Header("HP Bar Prefab")]
    [SerializeField] protected GameObject hpBarPrefab;

    [Header("Nexus")]
    [SerializeField] protected NexusController nexus;

    [Header("Spots")]
    [SerializeField] protected GameObject go_MinionSpawnPoints;
    [SerializeField] protected GameObject go_wayPoints;
    [SerializeField] protected GameObject go_finalDest;

    [Header("퇴장 영역")]
    [SerializeField] protected UnitExitArea topExitArea;
    [SerializeField] protected UnitExitArea bottomExitArea;

    protected Vector3[] spawnPos = new Vector3[10];
    protected Vector3[] wayPoints = new Vector3[29];
    protected Vector3[] finalDestinations = new Vector3[10];

    [Header("Spawn Cooldown")]
    [SerializeField] protected float firstSpawnTime = 15f;
    [SerializeField] protected float remainSpawnCooldown;

    // 공격로당 소환 수(1~5)별 스폰 포인트 배치. 인덱스 = 소환 수 - 1.
    // (0~4: 상단 공격로, 5~9: 하단 공격로. 2, 7이 각 공격로의 중앙 지점)
    static readonly int[][] spawnLayouts =
    {
        new[] { 2, 7 },
        new[] { 1, 3, 6, 8 },
        new[] { 0, 2, 4, 5, 7, 9 },
        new[] { 0, 1, 3, 4, 5, 6, 8, 9 },
        new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 },
    };
    // 체력바 위치를 조정하기 위한 상수값. value값만큼 +y방향 조정.
    protected readonly Dictionary<string, float> hpBarOffsetY = new Dictionary<string, float>()
    {
        { "Minion", 8.67f },
        { "Mercenary-A", 11.5f },
        { "Mercenary-B", 12.0f },
        { "Mercenary-C", 14.5f }
    };

    public void SpawnSysInit()
    {
        for (int i = 0; i < 10; i++)
        {
            spawnPos[i] = go_MinionSpawnPoints.transform.GetChild(i).position;
            finalDestinations[i] = go_finalDest.transform.GetChild(i).position;
        }
        for (int i = 0; i < 29; i++)
            wayPoints[i] = go_wayPoints.transform.GetChild(i).position;

        remainSpawnCooldown = firstSpawnTime;
    }

    // Update is called once per frame
    void Update()
    {
        if (!spawnON || !nexus)
            return;

        remainSpawnCooldown -= Time.deltaTime;
        if (remainSpawnCooldown <= 0)
        {
            Spawn();
            remainSpawnCooldown = nexus.MinionSpawnInterval;
        }
    }

    virtual protected void Spawn()
    {
        int perLaneCount = nexus.MinionSpawnCountPerLane;
        int[] spawnPoints = spawnLayouts[perLaneCount - 1];

        foreach (int i in spawnPoints)
        {
            if (ObjectPool.Instance.unitQueueDict[UnitId.Minion_A].Count == 0)
            {
                ObjectPool.Instance.RefillQueue(UnitId.Minion_A);
                if (ObjectPool.Instance.unitQueueDict[UnitId.Minion_A].Count == 0)
                {
                    Debug.LogError("Failed to refill Minion_A queue. Spawn aborted.");
                    break;
                }

                Debug.Log("Refill Minion Queue.");
            }

            GameObject minion = ObjectPool.Instance.unitQueueDict[UnitId.Minion_A].Dequeue();
            minion.transform.position = spawnPos[i];
            AssignWayPoints(minion.GetComponent<MeleeMinionFSM>(), i);

            RectTransform hpFrameRect = Instantiate(hpBarPrefab
                , Camera.main.WorldToScreenPoint(minion.transform.position)
                , Quaternion.identity
                , ObjectPool.Instance.hpBarCanvas)
                .GetComponent<RectTransform>();
            Slider hpBar = hpFrameRect.GetComponentInChildren<Slider>();
            hpBar.transform.localPosition += new Vector3(0, hpBarOffsetY["Minion"], 0f);
            AIController controller = minion.GetComponent<AIController>();
            controller.hpFrameRect = hpFrameRect;
            controller.hpBar = hpBar;

            float delay;
            if (i < 4.5f)
                delay = i / 2f ;
            else
                delay = (9f - i) / 2f;
            StartCoroutine(DelayedActivate(minion, delay));
        }
    }

    /// <summary> 용병 스폰. perLaneCount는 공격로(상단/하단)당 소환 수이며 [1, 5]로 클램프된다. </summary>
    virtual public void Spawn(UnitId type, int perLaneCount)
    {
        Spawn(type, perLaneCount, 0);
    }

    /// <summary>
    /// 구매한 용병을 스폰하고 실제 결제액을 생성된 전체 용병에게 정수 단위로 분배합니다.
    /// 모든 용병이 사망해 100% 환급되면 환급 기준액의 합이 실제 결제액과 일치합니다.
    /// </summary>
    virtual public void Spawn(UnitId type, int perLaneCount, int paidPrice)
    {
        perLaneCount = Mathf.Clamp(perLaneCount, 1, 5);
        int[] mercenarySpawnPoints = spawnLayouts[perLaneCount - 1];
        paidPrice = Mathf.Max(0, paidPrice);
        int baseRefundableCost = paidPrice / mercenarySpawnPoints.Length;
        int refundableCostRemainder = paidPrice % mercenarySpawnPoints.Length;
        int spawnIndex = 0;

        foreach (int i in mercenarySpawnPoints)
        {
            // 소환 수가 풀 잔량을 넘을 수 있으므로 큐가 비면 즉시 리필.
            // (RefillQueue는 큐를 새 큐로 교체하므로 잔여 클론이 남은 상태에서 호출하면 누수 — 빈 큐일 때만 호출)
            if (ObjectPool.Instance.unitQueueDict[type].Count == 0)
            {
                ObjectPool.Instance.RefillQueue(type);
                if (ObjectPool.Instance.unitQueueDict[type].Count == 0)
                {
                    Debug.LogError($"Failed to refill {type} queue. Spawn aborted.");
                    break;
                }
            }

            GameObject mercenary = ObjectPool.Instance.unitQueueDict[type].Dequeue();
            mercenary.transform.position = spawnPos[i];
            AssignWayPoints(mercenary.GetComponent<MeleeMinionFSM>(), i);

            RectTransform hpFrameRect = Instantiate(hpBarPrefab
                , Camera.main.WorldToScreenPoint(mercenary.transform.position)
                , Quaternion.identity
                , ObjectPool.Instance.hpBarCanvas)
                .GetComponent<RectTransform>();
            Slider hpBar = hpFrameRect.GetComponentInChildren<Slider>();
            switch(type)
            {
                case UnitId.Mercenary_A:
                    hpBar.transform.localPosition += new Vector3(0, hpBarOffsetY["Mercenary-A"], 0f);
                    break;
                case UnitId.Mercenary_B:
                    hpBar.transform.localPosition += new Vector3(0, hpBarOffsetY["Mercenary-B"], 0f);
                    break;
                case UnitId.Mercenary_C:
                    hpBar.transform.localPosition += new Vector3(0, hpBarOffsetY["Mercenary-C"], 0f); ;
                    break;
            }
            AIController controller = mercenary.GetComponent<AIController>();
            controller.hpFrameRect = hpFrameRect;
            controller.hpBar = hpBar;

            int refundableCost = baseRefundableCost
                + (spawnIndex < refundableCostRemainder ? 1 : 0);
            MercenaryRefunder refunder = mercenary.GetComponent<MercenaryRefunder>();
            if (refunder != null)
                refunder.Init(controller, refundableCost);

            spawnIndex++;

            mercenary.SetActive(true);
            AIAudio audio = controller.transform.GetComponentInChildren<AIAudio>();
            if (audio != null)
                audio.PlaySpawn();
        }

        if(ObjectPool.Instance.unitQueueDict[type].Count < 2)
        {
            ObjectPool.Instance.RefillQueue(type);
            Debug.Log($"Refill {type.ToString()} Queue.");
        }
    }

    // 스폰 포인트 인덱스(0~4: 상단 공격로, 5~9: 하단 공격로)에 맞는 웨이포인트 경로를 지정한다.
    protected void AssignWayPoints(MeleeMinionFSM fsm, int i)
    {
        AssignExitArea(fsm, i);
        fsm.wayPoints.Clear();

        switch (i)
        {
            case 0:
            case 1:
            case 2:
                fsm.wayPoints.Add(wayPoints[12]);
                fsm.wayPoints.Add(wayPoints[7 + i]);
                fsm.wayPoints.Add(wayPoints[5]);
                fsm.wayPoints.Add(wayPoints[i]);
                break;
            case 3:
            case 4:
                fsm.wayPoints.Add(wayPoints[13]);
                fsm.wayPoints.Add(wayPoints[7 + i]);
                fsm.wayPoints.Add(wayPoints[6]);
                fsm.wayPoints.Add(wayPoints[3 + i]);
                break;
            case 5:
            case 6:
            case 7:
                fsm.wayPoints.Add(wayPoints[26]);
                fsm.wayPoints.Add(wayPoints[16 + i]);
                fsm.wayPoints.Add(wayPoints[19]);
                fsm.wayPoints.Add(wayPoints[9 + i]);
                break;
            case 8:
            case 9:
                fsm.wayPoints.Add(wayPoints[27]);
                fsm.wayPoints.Add(wayPoints[16 + i]);
                fsm.wayPoints.Add(wayPoints[20]);
                fsm.wayPoints.Add(wayPoints[9 + i]);
                break;
        }
        fsm.wayPoints.Add(finalDestinations[i]);
        fsm.curWayPointIdx = 0;
        fsm.curWayPoint = fsm.wayPoints[fsm.curWayPointIdx];
    }

    protected void AssignExitArea(MeleeMinionFSM fsm, int spawnPointIndex)
    {
        // null도 덮어써서 이전 스폰의 퇴장 영역 참조가 남지 않게 합니다.
        fsm.ExitArea = spawnPointIndex < 5 ? topExitArea : bottomExitArea;
    }

    IEnumerator DelayedActivate(GameObject obj, float delay)
    {
        yield return new WaitForSeconds(delay);
        obj.SetActive(true);
    }
}
