using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TutorialManager : MonoBehaviour
{
    public enum TutorialState
    {
        Start,
        Dialog1,    // �ȳ� ��Ʈ
        Event1,     // ���ʿ��� �� ���� ����
        Dialog2,    // ���� �ȳ�
        Combat1_1,  // ù ���� ��, �÷��̾� ���� ���� ���·� ��ȯ
        Dialog3,    // ��ž ���� �� ��ž ����
        Combat1_2,  // �� ���ֵ�� ù ��° ���� (���Խ� �� ���� ���� ����)
        Dialog4,    // �Ʒ��ʿ��� �� ���� �� ���ռ�, �̴Ͼ� ���� �ܰ�
        Combat2,    // �� ���ֵ�� �� ��° ����
        Dialog5,    // �뺴 ���� �� ��ȭ ���� ���� �ܰ�
        Complete    // Ʃ�丮�� �Ϸ� �ܰ�
    }
    public TutorialState currentState = TutorialState.Start;
    DialogueManager dialogueManager;
    [Header("Player")]
    [SerializeField] PlayerController player;
    [SerializeField] TutorialNPC tutorialNPC;
    TutorialEnemySpawnManager enemySpawnManager;
    TutorialMinionSpawnManager minionSpawnManager;
    CameraFollow cameraFollow;

    [Header("Guide Windows")]
    public Transform windowRoot;
    public GameObject skillGuideWindow; // ��ų ���� â

    [Header("Blockers")]
    [SerializeField] GameObject[] blockers;
    Vector3 cameraReturnPos; // Event1���� ī�޶� �ǵ��ƿ��� �ڸ�

    // LocationsEvent
    Rect dialog2Trigger = new Rect(-4f, 85f, 60f, 50f);
    bool dialog2Triggered = false; // dialog2Trigger�� Ʈ���ŵǾ����� ����
    Rect combat1UnitAdvanceTrigger = new Rect(55f, 80f, 20f, 40f);
    bool combat1UnitAdvanceTriggered = false; // combat1UnitAdvanceTrigger�� Ʈ���ŵǾ����� ����

    List<TutorialEnemyFSM> enemies; // ��ü ���ֿ� �ϰ� ��� ������ ����
    static public int killCount = 0; // �� ���� ������ 1�� ����. �̺�Ʈ �߻� Ʈ���ŷ� ���
    static public int killEventThreshold = -1; // killCount�� �� ���� �����ϸ� �̺�Ʈ �߻�. ���� �� �Ǿ� ������ -1

    private void Start()
    {
        dialogueManager = GetComponent<DialogueManager>(); // ���� ������Ʈ�� �ִٰ� ����
        enemySpawnManager = FindObjectOfType<TutorialEnemySpawnManager>();
        minionSpawnManager = FindObjectOfType<TutorialMinionSpawnManager>();
        cameraFollow = Camera.main.GetComponent<CameraFollow>();
        Managers.Instance.SetPlay(false);
        StartCoroutine(tutorialNPC.FadeIn());
    }

    // Update is called once per frame
    void Update()
    {
        UpdateState();
    }

    public void OnNextState()
    {
        switch (currentState)
        {
            case TutorialState.Start:
                currentState = TutorialState.Dialog1;
                dialogueManager.InitDialog(0, EnterEvent1);
                break;
            case TutorialState.Dialog1:
                currentState = TutorialState.Event1;
                break;
            case TutorialState.Event1:
                currentState = TutorialState.Dialog2;
                dialogueManager.InitDialog(1, OnNextState);
                break;
            case TutorialState.Dialog2:
                currentState = TutorialState.Combat1_1;
                Managers.Instance.SetPlay(true);
                tutorialNPC.followMode = true;
                killCount = 0;
                killEventThreshold = 5;
                Instantiate(skillGuideWindow, windowRoot); // ��ų ���� â Ȱ��ȭ
                break;
            case TutorialState.Combat1_1:
                currentState = TutorialState.Dialog3;
                Managers.Instance.SetPlay(false);
                player.StopMove();
                StartCoroutine(TurretInstructionSequence());
                break;
            case TutorialState.Dialog3:
                currentState = TutorialState.Combat1_2;
                Managers.Instance.SetPlay(true);
                break;
            case TutorialState.Combat1_2:
                currentState = TutorialState.Dialog4;
                Managers.Instance.SetPlay(false);
                player.StopMove();
                StartCoroutine(NexusInstructionSequence());
                break;
            case TutorialState.Dialog4:
                currentState = TutorialState.Combat2;
                AdvanceAllStandbyEnemies(); // �� ���� ���Ĺ��� ���� ����
                Managers.Instance.SetPlay(true);
                killCount = 0;
                killEventThreshold = 8;
                break;
            case TutorialState.Combat2:
                currentState = TutorialState.Dialog5;
                Managers.Instance.SetPlay(false);
                player.StopMove();
                StartCoroutine(ShopInstructionSequence());
                break;
            case TutorialState.Dialog5:
                currentState = TutorialState.Complete;
                Camera.main.transform.position = cameraReturnPos; // �÷��̾� ��ġ�� ī�޶� �̵�
                minionSpawnManager.SpawnEnabled = false; // �̴Ͼ� ���� ��Ȱ��ȭ
                dialogueManager.InitDialog(7, EndTutorial);
                break;
        }
    }

    public void UpdateState()
    {
        switch(currentState)
        {
            case TutorialState.Start:
                if (tutorialNPC.transform.position.x > 28.1f)
                {
                    tutorialNPC.transform.position = Vector2.MoveTowards(
                        tutorialNPC.transform.position
                        , new Vector2(28f, 0f)
                        , 18f * Time.deltaTime);
                }
                else
                    OnNextState();
                break;
            case TutorialState.Combat1_1:
                if (!dialog2Triggered && dialog2Trigger.Contains(player.transform.position))
                {
                    dialog2Triggered = true; // Ʈ���Ű� �� ���� �۵��ϵ��� ����
                    OnNextState();
                }
                break;
            case TutorialState.Combat1_2:
                if (!combat1UnitAdvanceTriggered && combat1UnitAdvanceTrigger.Contains(player.transform.position))
                {
                    combat1UnitAdvanceTriggered = true; // Ʈ���Ű� �� ���� �۵��ϵ��� ����
                    AdvanceAllStandbyEnemies(); // ���Ĺ��� ���� ����
                }
                else if (combat1UnitAdvanceTriggered)
                {
                    if (killEventThreshold != -1 && killCount >= killEventThreshold)
                    {
                        enemies.Clear();
                        killEventThreshold = -1; // �̺�Ʈ �߻� �Ŀ��� �� �̻� Ʈ���ŵ��� �ʵ��� ����
                        OnNextState(); // ��� �� ������ ���ŵǸ� ���� �ܰ�� ����
                    }
                }
                break;
            case TutorialState.Combat2:
                if (killEventThreshold != -1 && killCount >= killEventThreshold)
                {
                    enemies.Clear();
                    killEventThreshold = -1; // �̺�Ʈ �߻� �Ŀ��� �� �̻� Ʈ���ŵ��� �ʵ��� ����
                    OnNextState(); // ��� �� ������ ���ŵǸ� ���� �ܰ�� ����
                }
                break;
        }
        
    }

    public void EnterEvent1()
    {
        OnNextState();
        // �� ���� ���� �̺�Ʈ ó��
        StartCoroutine(SpawnFirstScoutPartyEvent());
    }

    IEnumerator EventCameraMove(Vector3 startPos, Vector3 endPos)
    {
        cameraFollow.inCameraEvent = true; // ī�޶� �̺�Ʈ ����
        Camera cam = Camera.main;

        // z��ǥ�� cam�� z��ǥ�� ����
        float fixedZ = cam.transform.position.z;
        startPos.z = fixedZ;
        endPos.z = fixedZ;

        cameraReturnPos = startPos; // ī�޶� �ǵ��ƿ��� �ڸ� ����

        float totalTime = 1.25f;
        float accelTime = 0.25f;
        float constTime = 0.75f;
        float decelTime = 0.25f;

        float distance = Vector3.Distance(startPos, endPos);

        // �ְ� �ӵ� ��� (��ӵ� � ���� Ȱ��)
        // S = 0.5*a*t1^2 + vmax*t2 + 0.5*(-a)*t3^2
        // ����, ���, ���� ������ �Ÿ� �� = ��ü �Ÿ�
        // a = vmax / t1, ������ -a
        // S = 0.5*vmax*t1 + vmax*t2 + 0.5*vmax*t3
        //    = vmax * (0.5*t1 + t2 + 0.5*t3)
        float vmax = distance / (0.5f * accelTime + constTime + 0.5f * decelTime);

        float elapsed = 0f;
        Vector3 prevPos = startPos;

        while (elapsed < totalTime)
        {
            float t = elapsed;
            float curDist = 0f;

            if (t < accelTime)
            {
                // ���� ����: s = 0.5 * a * t^2
                float a = vmax / accelTime;
                curDist = 0.5f * a * t * t;
            }
            else if (t < accelTime + constTime)
            {
                // ��� ����
                float a = vmax / accelTime;
                float accelDist = 0.5f * a * accelTime * accelTime;
                float constDist = vmax * (t - accelTime);
                curDist = accelDist + constDist;
            }
            else
            {
                // ���� ����: s = vmax * t3 - 0.5 * a * t3^2
                float a = vmax / accelTime;
                float accelDist = 0.5f * a * accelTime * accelTime;
                float constDist = vmax * constTime;
                float t3 = t - (accelTime + constTime);
                float decelDist = vmax * t3 - 0.5f * a * t3 * t3;
                curDist = accelDist + constDist + decelDist;
            }

            float ratio = Mathf.Clamp01(curDist / distance);
            cam.transform.position = Vector3.Lerp(startPos, endPos, ratio);

            elapsed += Time.deltaTime;
            yield return null;
        }

        cam.transform.position = endPos; // ���� ��ġ ����
    }

    IEnumerator SpawnFirstScoutPartyEvent()
    {
        Vector3 startPos = Camera.main.transform.position;
        Vector3 endPos = new Vector3(142f, 90f, -10f);

        yield return StartCoroutine(EventCameraMove(startPos, endPos));
        yield return StartCoroutine(enemySpawnManager.SpawnEventWave(1));
        yield return new WaitForSeconds(1.5f);
        Camera.main.transform.position = cameraReturnPos; // ī�޶� �ǵ��ƿ���
        yield return new WaitForSeconds(0.25f);
        cameraFollow.inCameraEvent = false; // ī�޶� �̺�Ʈ ����
        OnNextState();
    }

    IEnumerator SpawnSecondScoutPartyEvent()
    {
        Vector3 startPos = Camera.main.transform.position;
        Vector3 endPos = new Vector3(130f, -86f, -10f);

        yield return StartCoroutine(EventCameraMove(startPos, endPos));
        yield return StartCoroutine(enemySpawnManager.SpawnEventWave(2));
        yield return new WaitForSeconds(1.5f);
    }

    void AdvanceAllStandbyEnemies()
    {
        enemies = FindObjectsOfType<TutorialEnemyFSM>().ToList(); // NOTE: Ȱ��ȭ�� ���ָ� �˻���
        foreach (var enemy in enemies)
        {
            enemy.eventWaitingFlag = false; // ���Ĺ��� ���� ����
        }
    }

    IEnumerator TurretInstructionSequence()
    {
        Vector3 topTurretPos = GameObject.Find("Turret_Top").transform.position;
        yield return StartCoroutine(EventCameraMove(Camera.main.transform.position, topTurretPos));

        bool dialogueFinished = false;
        dialogueManager.InitDialog(2, () => dialogueFinished = true);
        while (!dialogueFinished)
            yield return null;

        yield return StartCoroutine(EventCameraMove(Camera.main.transform.position, player.transform.position));

        cameraFollow.inCameraEvent = false;
        OnNextState();
    }

    IEnumerator NexusInstructionSequence()
    {
        yield return StartCoroutine(SpawnSecondScoutPartyEvent());

        bool dialogueFinished = false;
        dialogueManager.InitDialog(3, () => dialogueFinished = true);
        while (!dialogueFinished)
            yield return null;

        Vector3 nexusPos = GameObject.Find("Nexus").transform.position + new Vector3(10f, 4f, 0f); // (10, 4)�� ��ġ ������
        yield return StartCoroutine(EventCameraMove(Camera.main.transform.position, nexusPos));

        dialogueFinished = false;
        dialogueManager.InitDialog(4, () => dialogueFinished = true);
        while (!dialogueFinished)
            yield return null;
        minionSpawnManager.SpawnEnabled = true;
        yield return new WaitForSeconds(1f);

        Camera.main.transform.position = player.transform.position;
        cameraFollow.inCameraEvent = false;
        OnNextState();
    }

    IEnumerator ShopInstructionSequence()
    {
        bool dialogueFinished = false;
        dialogueManager.InitDialog(5, () => dialogueFinished = true);
        while (!dialogueFinished)
            yield return null;

        cameraReturnPos = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
        yield return StartCoroutine(EventCameraMove(Camera.main.transform.position, new Vector3(140f, 37f, -10f)));

        dialogueFinished = false;
        dialogueManager.InitDialog(6, () => dialogueFinished = true);
        while (!dialogueFinished)
            yield return null;

        OnNextState();
    }

    void EndTutorial()
    {
        
        ScreenFader fader = FindObjectOfType<ScreenFader>();
        fader.FadeOut();
        Invoke("ExitTutorialCaller", fader.fadeTime + 0.25f);
    }

    void ExitTutorialCaller() { Managers.Instance.ExitTutorial(); }
}
