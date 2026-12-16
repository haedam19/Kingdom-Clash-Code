using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.IO;

public class DialogueManager : MonoBehaviour
{
    [Header("UI Components")]
    public GameObject messageBox;
    public TMP_Text speakerText;
    public TMP_Text messageText;
    public GameObject endCursor;
    public GameObject TutorialCanvas;
    private TextAsset[] scriptFiles;

    [Header("Type Effect Settings"), Range(10, 50)]
    public int chunkPerSecond = 25;
    [Range(1, 5)]
    public int charChunkSize = 1; // 한 번에 출력할 문자 수

    private List<(string speaker, string message, string img)> dialogueLines = new List<(string, string, string)>();
    private int currentIndex = 0;
    private bool isDialogueActive = false;
    private bool isPrintingDone = true;
    private Coroutine typingCoroutine = null;
    private float inputCooldown = 0.1f;
    private float lastInputTime = -1f;
    public Action OnDialogueEnd;

    Dictionary<string, GameObject> inDialoguePrefabDict = new Dictionary<string, GameObject>();
    GameObject showingObject;

    private void Awake()
    {
        scriptFiles = Resources.LoadAll<TextAsset>("TextAssets/Dialogue");
        GameObject[] inDialoguePrefabArr = Resources.LoadAll<GameObject>("Prefabs/Dialogue");

        foreach (GameObject prefab in inDialoguePrefabArr)
            inDialoguePrefabDict.Add(prefab.name, prefab);
    }

    void Update()
    {

        if (isDialogueActive && Input.GetKeyDown(KeyCode.Space))
        {
            if (Time.time - lastInputTime < inputCooldown)
                return;
            lastInputTime = Time.time;

            if (isPrintingDone)
            {
                ShowNextLine();
            }
            else
            {
                // If printing is still in progress, skip to the end of the current line
                StopCoroutine(typingCoroutine);
                typingCoroutine = null;
                messageText.text = dialogueLines[currentIndex].message;
                isPrintingDone = true;
                endCursor.SetActive(true);
            }
        }
    }

    public void InitDialog(int index, Action endAction)
    {
        if (isDialogueActive)
            return;

        LoadScript(index);
        OnDialogueEnd = endAction;
        if (dialogueLines.Count > 0)
        {
            messageBox.SetActive(true);
            isDialogueActive = true;
            currentIndex = 0;
            DisplayLine(currentIndex);
        }
    }

    /// <summary>
    /// scriptFiles에서 대화 스크립트를 로드해 파싱하고, dialegueLines 리스트에 저장합니다.
    /// </summary>
    /// <param name="index"> scriptFiles에서 로드할 텍스트 애셋 인덱스</param>
    void LoadScript(int index)
    {
        dialogueLines.Clear();

        if (index > scriptFiles.Length - 1 || index < 0)
        {
            Debug.LogError("Invalid script index!");
            return;
        }

        TextAsset currentScript = scriptFiles[index];

        if (currentScript == null)
        {
            Debug.LogError("Script file not assigned!");
            return;
        }

        string[] lines = currentScript.text.Split(new[] { "\r\n", "\n", "\r" }, System.StringSplitOptions.RemoveEmptyEntries);

        foreach (var line in lines)
        {
            int speakerColonIndex = line.IndexOf(':');
            int actionColonIndex = line.IndexOf(';');

            if (speakerColonIndex >= 0)
            {


                string speaker = line.Substring(0, speakerColonIndex).Trim();
                string message;
                string imgPrefab;
                if (actionColonIndex >= 0)
                {
                    message = line.Substring(speakerColonIndex + 1, actionColonIndex - speakerColonIndex).Trim();
                    imgPrefab = line.Substring(actionColonIndex + 1).Trim();
                }
                else
                {
                    message = line.Substring(speakerColonIndex + 1).Trim();
                    imgPrefab = null;
                }
                dialogueLines.Add((speaker, message, imgPrefab));
            }
        }
    }

    void ShowNextLine()
    {
        currentIndex++;
        if (currentIndex < dialogueLines.Count)
        {
            DisplayLine(currentIndex);
        }
        else
        {
            EndDialogue();
        }
    }

    void DisplayLine(int index)
    {
        FlushPrevObject();
        speakerText.text = dialogueLines[index].speaker;
        typingCoroutine = StartCoroutine(TypeEffect(dialogueLines[index].message));
        if (dialogueLines[index].img != null)
            ShowImage(dialogueLines[index].img);
    }

    IEnumerator TypeEffect(string fullMsg)
    {
        messageText.text = "";
        isPrintingDone = false;
        endCursor.SetActive(false);

        int chunkNum = fullMsg.Length / charChunkSize;
        if (fullMsg.Length % charChunkSize != 0)
            chunkNum++;
        string subString;
        for (int i = 1; i < chunkNum; i++)
        {
            subString = fullMsg.Substring(0, i * charChunkSize);
            messageText.text = subString;
            yield return new WaitForSeconds(1f / chunkPerSecond);
        }
        messageText.text = fullMsg; // 마지막에 전체 메시지를 설정
        isPrintingDone = true;
        endCursor.SetActive(true);
    }

    void FlushPrevObject()
    {
        if (showingObject == null)
            return;
        GameObject obj = showingObject;
        Destroy(obj);
        showingObject = null;
    }

    void EndDialogue()
    {
        isDialogueActive = false;
        messageBox.SetActive(false);
        OnDialogueEnd?.Invoke();
    }

    void ShowImage(string key)
    {
        if (inDialoguePrefabDict.TryGetValue(key, out GameObject prefab))
        {
            FlushPrevObject();
            showingObject = Instantiate(prefab, TutorialCanvas.transform);
            showingObject.transform.SetAsLastSibling();
        }
        else
        {
            Debug.LogWarning($"Image prefab '{key}' not found in the dictionary.");
        }
    }
}
