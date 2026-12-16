using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TutorialMinionSpawnManager : MinionSpawnManager
{
    // 대규모 개편으로 인해 튜토리얼 관련 클래스 대부분이 break 상태.
    // 개편 전 컴파일 가능한 상태 유지를 위해 레거시 필드 따로 존치.
    protected int[] spawnablePoints = { 1, 3, 6, 8 };
    float baseSpawnCooldown = 20f;

    public bool SpawnEnabled
    {
        get => spawnON;
        set => spawnON = value;
    }

    private void Awake()
    {
        wayPoints = new Vector3[15];

        for (int i = 0; i < 10; i++)
        {
            spawnPos[i] = go_MinionSpawnPoints.transform.GetChild(i).position;
            finalDestinations[i] = go_finalDest.transform.GetChild(i).position;
        }
        for (int i = 0; i < 15; i++)
            wayPoints[i] = go_wayPoints.transform.GetChild(i).position;

        remainSpawnCooldown = 0.1f;
    }

    void Update()
    {
        if (!spawnON)
            return;

        remainSpawnCooldown -= Time.deltaTime;
        if (remainSpawnCooldown <= 0)
        {
            Spawn();
            remainSpawnCooldown = baseSpawnCooldown;
        }
    }

    override protected void Spawn()
    {
        foreach (int i in spawnablePoints)
        {
            GameObject minion = ObjectPool.Instance.minionQueueDict["Minion-A"].Dequeue();
            minion.transform.position = spawnPos[i];
            MeleeMinionFSM fsm = minion.GetComponent<MeleeMinionFSM>();
            AssignExitArea(fsm, i);
            fsm.wayPoints.Clear();

            switch (i)
            {
                case 0:
                case 1:
                case 2:
                    fsm.wayPoints.Add(wayPoints[5]);
                    fsm.wayPoints.Add(wayPoints[i]);
                    break;
                case 3:
                case 4:
                    fsm.wayPoints.Add(wayPoints[6]);
                    fsm.wayPoints.Add(wayPoints[i]);
                    break;
                case 5:
                case 6:
                case 7:
                    fsm.wayPoints.Add(wayPoints[12]);
                    fsm.wayPoints.Add(wayPoints[2 + i]);
                    break;
                case 8:
                case 9:
                    fsm.wayPoints.Add(wayPoints[13]);
                    fsm.wayPoints.Add(wayPoints[2 + i]);
                    break;
            }
            fsm.wayPoints.Add(finalDestinations[i]);
            fsm.curWayPointIdx = 0;
            fsm.curWayPoint = fsm.wayPoints[fsm.curWayPointIdx];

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

            minion.SetActive(true);
        }

    }
}
