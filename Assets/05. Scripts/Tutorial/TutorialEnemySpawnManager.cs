using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TutorialEnemySpawnManager : EnemySpawnManager
{
    public enum EventFlag { None, SpawnEvent }
    public EventFlag eventFlag = EventFlag.None;

    void Awake()
    {
        wayPoints = new Vector3[15];
        // SpawnPos: 0 - 4 => Top / 5 - 9 => Bottom / 10 => BossTest
        for (int i = 0; i < 11; i++)
            spawnPos[i] = go_EnemySpawnPoints.transform.GetChild(i).position;
        for (int i = 0; i < 15; i++)
            wayPoints[i] = go_wayPoints.transform.GetChild(i).position;
    }

    override protected void Spawn(int unitType, int spawnPosIdx)
    {
        GameObject enemy = null;
        UnitId id = (UnitId)unitType;
        // int unitType -> enum EnemyCode -> string으로 변환
        // 오브젝트풀에서 string을 키로 큐 찾기
        if (ObjectPool.Instance.unitQueueDict.TryGetValue(id, out var queue))
        {
            if (queue.Count > 0)
            {
                enemy = queue.Dequeue();
            }
            else
            {
                Debug.LogWarning($"Object pool for {id} is empty.");
            }
        }

        // 잘못된 유닛 코드 입력
        if (enemy is null)
        {
            Debug.LogError(string.Format("스폰시스템에 잘못된 유닛 코드({0})가 입력되었습니다.", unitType));
            return;
        }

        // 스폰 지점과 웨이포인트 설정
        enemy.transform.position = spawnPos[spawnPosIdx];
        FSM fsm = enemy.GetComponent<FSM>();
        fsm.wayPoints.Clear();
        switch (spawnPosIdx)
        {
            case 0:
            case 1:
            case 2:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx]);
                fsm.wayPoints.Add(wayPoints[5]);
                break;
            case 3:
            case 4:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx]);
                fsm.wayPoints.Add(wayPoints[6]);
                break;
            case 5:
            case 6:
            case 7:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx + 2]);
                fsm.wayPoints.Add(wayPoints[12]);
                break;
            case 8:
            case 9:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx + 2]);
                fsm.wayPoints.Add(wayPoints[13]);
                break;
        }
        fsm.wayPoints.Add(wayPoints[14]);
        fsm.curWayPointIdx = 0;
        fsm.curWayPoint = fsm.wayPoints[fsm.curWayPointIdx];

        TutorialEnemyFSM tutorialFSM = fsm as TutorialEnemyFSM;
        if(tutorialFSM != null && eventFlag == EventFlag.SpawnEvent)
        {
            tutorialFSM.eventWaitingFlag = true;
            tutorialFSM.spawnPos = spawnPos[spawnPosIdx];
            tutorialFSM.curState = (int)TutorialEnemyFSM.State.WAIT;
        }

        if (unitType <= 2)
        {
            RectTransform hpFrameRect = Instantiate(hpBarPrefab
                , Camera.main.WorldToScreenPoint(enemy.transform.position)
                , Quaternion.identity
                , ObjectPool.Instance.hpBarCanvas)
                .GetComponent<RectTransform>();
            Slider hpBar = hpFrameRect.GetComponentInChildren<Slider>();
            AIController controller = enemy.GetComponent<AIController>();
            controller.hpFrameRect = hpFrameRect;
            controller.hpBar = hpBar;
        }

        enemy.SetActive(true);
    }

    void SpawnEvent(int unitType, int spawnPosIdx, float offsetX)
    {
        GameObject enemy = null;
        UnitId id = (UnitId)unitType;
        if (ObjectPool.Instance.unitQueueDict.TryGetValue(id, out var queue))
        {
            if (queue.Count > 0)
            {
                enemy = queue.Dequeue();
            }
            else
            {
                Debug.LogWarning($"Object pool for {id} is empty.");
            }
        }

        // 잘못된 유닛 코드 입력
        if (enemy is null)
        {
            Debug.LogError(string.Format("스폰시스템에 잘못된 유닛 코드({0})가 입력되었습니다.", unitType));
            return;
        }

        // 스폰 지점과 웨이포인트 설정
        enemy.transform.position = spawnPos[spawnPosIdx];
        FSM fsm = enemy.GetComponent<FSM>();
        fsm.wayPoints.Clear();
        switch (spawnPosIdx)
        {
            case 0:
            case 1:
            case 2:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx]);
                fsm.wayPoints.Add(wayPoints[5]);
                break;
            case 3:
            case 4:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx]);
                fsm.wayPoints.Add(wayPoints[6]);
                break;
            case 5:
            case 6:
            case 7:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx + 2]);
                fsm.wayPoints.Add(wayPoints[12]);
                break;
            case 8:
            case 9:
                fsm.wayPoints.Add(wayPoints[spawnPosIdx + 2]);
                fsm.wayPoints.Add(wayPoints[13]);
                break;
        }
        fsm.wayPoints.Add(wayPoints[14]);
        fsm.curWayPointIdx = 0;
        fsm.curWayPoint = fsm.wayPoints[fsm.curWayPointIdx];

        TutorialEnemyFSM tutorialFSM = fsm as TutorialEnemyFSM;
        if (tutorialFSM != null && eventFlag == EventFlag.SpawnEvent)
        {
            tutorialFSM.eventWaitingFlag = true;
            tutorialFSM.spawnPos = spawnPos[spawnPosIdx];
            tutorialFSM.waitingAlignOffset = new Vector3(offsetX, 0f, 0f);
            tutorialFSM.curState = (int)TutorialEnemyFSM.State.WAIT;
            enemy.AddComponent<TutorialDeathEventBroadcaster>(); // 킬 이벤트 브로드캐스터 부착
        }

        if (unitType <= 2)
        {
            RectTransform hpFrameRect = Instantiate(hpBarPrefab
                , Camera.main.WorldToScreenPoint(enemy.transform.position)
                , Quaternion.identity
                , ObjectPool.Instance.hpBarCanvas)
                .GetComponent<RectTransform>();
            Slider hpBar = hpFrameRect.GetComponentInChildren<Slider>();
            AIController controller = enemy.GetComponent<AIController>();
            controller.hpFrameRect = hpFrameRect;
            controller.hpBar = hpBar;
        }

        enemy.SetActive(true);
    }

    public IEnumerator SpawnEventWave(int type)
    {
        switch(type)
        {
            case 1:
                
                eventFlag = EventFlag.SpawnEvent;
                SpawnEvent(1, 2, -30f);
                yield return new WaitForSeconds(1.5f);
                SpawnEvent(0, 1, -15f); SpawnEvent(0, 3, -15f);
                yield return new WaitForSeconds(1.5f);
                SpawnEvent(1, 0, 0f); SpawnEvent(1, 4, 0f);
                eventFlag = EventFlag.None;
                break;
            case 2:
                eventFlag = EventFlag.SpawnEvent;
                SpawnEvent(1, 6, -30f); SpawnEvent(1, 8, -30f);
                yield return new WaitForSeconds(1.5f);
                SpawnEvent(0, 5, -15f); SpawnEvent(0, 7, -15f); SpawnEvent(0, 9, -15f);
                yield return new WaitForSeconds(1.5f);
                SpawnEvent(2, 5, 0f); SpawnEvent(2, 7, 0f); SpawnEvent(2, 9, 0f);
                break;

        }
    }
}
