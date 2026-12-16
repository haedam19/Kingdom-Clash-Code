using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// 초회차 플레이어에게 게임플레이 요소를 알려주는 Contextual help pop-up 관리
/// </summary>
public class ContextualHelper : MonoBehaviour
{
#if UNITY_EDITOR
    public bool doNotRecordShownHelp = false; // true면 PlayerPrefs에 저장하지 않고 매번 보여줌. 디버그용
#endif
    [Serializable]
    public struct ContextualHelpEntry
    {
        public string helpName;   // 도움말 이름이자 저장되는 PlayerPrefs 키 이름
        public string popupName;  // 열릴 팝업 클래스 이름 (= Popup 프리팹 이름, 예: PUI_BuildingUpgrade)
        public string[] keywords; // 도움말을 띄우는 트리거 키워드. 여러 개 가능
    }

    bool initialized = false;
    UIInteractionManager UI => Managers.UI;
    EnemySpawnManager enemySpawnManager => EnemySpawnManager.Instance;

    public List<ContextualHelpEntry> contextualHelpEntries;
    List<string> shownHelpNames = new List<string>();
    Dictionary<string, string> keywordToHelpNameTable = new Dictionary<string, string>();
    Queue<string> keywordQueue = new Queue<string>();

    void Start()
    {
        ValidateEntries();
        BuildKeywordToHelpNameTable();
        StartCoroutine(LazyEventSubscription());
        ShowContextualHelp("GameStart");
    }

    private void Update()
    {
        if (!initialized) return;
        if (Managers.IsPlaying && keywordQueue.Count > 0 && Time.timeScale > 0f && UI.UIManager.getStackSize() == 0)
        {
            ShowContextualHelp(keywordQueue.Dequeue());
        }
        if (contextualHelpEntries.Count == 0)
        {
            Destroy(this); // 이 컴포넌트만 제거되는건지 게임 오브젝트가 다 제거되는건지 체크 필요함
        }
    }


    public void ShowContextualHelp(string keyword)
    {
        if (keyword == null || !keywordToHelpNameTable.TryGetValue(keyword, out string helpName))
            return;

        if (PlayerPrefs.GetInt(helpName, 0) == 1)
            return;

        if (!initialized || !Managers.IsPlaying || Time.timeScale <= 0f || UI.UIManager.getStackSize() > 0)
        {
            keywordQueue.Enqueue(keyword);
            return;
        }

        ContextualHelpEntry entry = contextualHelpEntries.Find(candidate => candidate.helpName == helpName);
        UI_Popup popup = UI.UIManager.ShowPopupUI(entry.popupName);
        if (popup == null || !popup.gameObject.activeInHierarchy)
            return;

        shownHelpNames.Add(helpName);
        PlayerPrefs.SetInt(helpName, 1);
        PlayerPrefs.Save();
        RemoveShownEntry(helpName);
    }

    /// <summary>
    /// 렐릭 이벤트 구현체에 맞춰 int 매개변수 받는 메소드로 구독,
    /// 내부에서 ShowContextualHelp(string keyword) 호출하는 어댑터 메소드
    /// </summary>
    void ShowContextualHelpForRelic(int relicId)
    {
        ShowContextualHelp("Relic");
    }

    void ShowContextualHelpForTotemWave(int waveId)
    {
        if (waveId == 1001) ShowContextualHelp("Totem");
    }

    void RemoveShownEntry(string helpName)
    {
        List<string> ownedKeywords = new List<string>();
        foreach (KeyValuePair<string, string> mapping in keywordToHelpNameTable)
        {
            if (mapping.Value == helpName)
                ownedKeywords.Add(mapping.Key);
        }

        foreach (string keyword in ownedKeywords)
            keywordToHelpNameTable.Remove(keyword);

        contextualHelpEntries.RemoveAll(entry => entry.helpName == helpName);
    }

    // ================================================================
    // 초기화, 제거 관련 메소드
    // ================================================================

    /// <summary>
    /// 잘못 설정되었거나 이전 실행에서 이미 보여준 도움말을 제거합니다.
    /// </summary>
    void ValidateEntries()
    {
        contextualHelpEntries ??= new List<ContextualHelpEntry>();
        HashSet<string> helpNames = new HashSet<string>();

        contextualHelpEntries.RemoveAll(entry =>
        {
            if (string.IsNullOrWhiteSpace(entry.helpName))
            {
                Debug.LogWarning("도움말 이름이 비어 있어 엔트리를 건너뜁니다.", this);
                return true;
            }

            if (entry.keywords == null || !Array.Exists(entry.keywords, keyword => !string.IsNullOrWhiteSpace(keyword)))
            {
                Debug.LogWarning($"도움말 '{entry.helpName}'에 유효한 키워드가 없어 엔트리를 건너뜁니다.", this);
                return true;
            }

            if (!helpNames.Add(entry.helpName))
            {
                Debug.LogWarning($"도움말 이름 '{entry.helpName}'이 중복되어 뒤에 있는 엔트리를 건너뜁니다.", this);
                return true;
            }

            return PlayerPrefs.GetInt(entry.helpName, 0) == 1;
        });
    }

    void BuildKeywordToHelpNameTable()
    {
        // 중복 키워드는 남은 엔트리 중 가장 먼저 등록한 도움말에 연결합니다.
        keywordToHelpNameTable.Clear();
        foreach (ContextualHelpEntry entry in contextualHelpEntries)
        {
            foreach (string keyword in entry.keywords)
            {
                if (string.IsNullOrWhiteSpace(keyword))
                {
                    Debug.LogWarning($"도움말 '{entry.helpName}'의 빈 키워드를 건너뜁니다.", this);
                    continue;
                }

                if (keywordToHelpNameTable.TryGetValue(keyword, out string mappedHelpName))
                {
                    Debug.LogWarning(
                        $"중복 키워드 '{keyword}'는 도움말 '{mappedHelpName}'에 이미 연결되어 있어 " +
                        $"'{entry.helpName}'에 대한 이 키워드의 매핑을 건너뜁니다.", this);
                    continue;
                }

                keywordToHelpNameTable.Add(keyword, entry.helpName);
            }
        }
    }

    IEnumerator LazyEventSubscription()
    {
        yield return new WaitUntil(() => UI != null && UI.mainSceneUI != null);
        yield return new WaitUntil(() => enemySpawnManager != null);

        RelicEvents.RelicAcquired += ShowContextualHelpForRelic;
        UI.OnInteractionPromptShowm += ShowContextualHelp;
        enemySpawnManager.OnWaveSpawned += ShowContextualHelpForTotemWave;

        initialized = true;
    }

    private void OnDisable()
    {
        // 모든 구독 해제
        RelicEvents.RelicAcquired -= ShowContextualHelpForRelic;
        if (UI != null) UI.OnInteractionPromptShowm -= ShowContextualHelp;
        if (enemySpawnManager != null) enemySpawnManager.OnWaveSpawned -= ShowContextualHelpForTotemWave;

#if UNITY_EDITOR
        if (doNotRecordShownHelp)
        {
            Debug.Log("ContextualHelper: doNotRecordShownHelp is true, clearing PlayerPrefs for shown help entries.");
            foreach (var helpName in shownHelpNames)
            {
                PlayerPrefs.DeleteKey(helpName);
            }
            PlayerPrefs.Save();
        }
#endif

    }
}
