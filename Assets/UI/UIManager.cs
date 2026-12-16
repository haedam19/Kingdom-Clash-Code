using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIManager
{
    private const string DefaultRootName = "@UI_Root";
    private const string PopupRootName = "@Popups";

    Stack<UI_Popup> _popupStack = new Stack<UI_Popup>();  // Ȱ��ȭ�� �˾� ������ ����
    List<UI_Popup> _popupList = new List<UI_Popup>();     // ��� �˾��� ����
    UI_Scene _sceneUI = null;
    public MainSceneUI _mainSceneUI = null;

    private GameObject _root;
    private RectTransform _popupRoot;
    private readonly System.Func<bool> canShowPopup;
    private bool ownsPause;
    private float timeScaleBeforePause;

    /// <summary>열린 팝업 중 하나라도 요청하면 정지하고 마지막 요청 종료 시 복원합니다.</summary>
    public void RefreshPauseState()
    {
        bool shouldPause = false;
        foreach (UI_Popup popup in _popupStack)
        {
            if (popup != null && popup.gameObject.activeInHierarchy && popup.PausesGame)
            {
                shouldPause = true;
                break;
            }
        }

        if (shouldPause && !ownsPause)
        {
            timeScaleBeforePause = Time.timeScale;
            ownsPause = true;
            Time.timeScale = 0f;
        }
        else if (!shouldPause)
        {
            ReleasePause();
        }
    }

    /// <summary>관리자 수명이 끝날 때 자신이 보유한 일시정지만 해제합니다.</summary>
    public void ReleasePause()
    {
        if (!ownsPause) return;
        ownsPause = false;
        Time.timeScale = timeScaleBeforePause;
    }

    public UIManager()
    {
    }

    internal UIManager(System.Func<bool> canShowPopup)
    {
        this.canShowPopup = canShowPopup;
    }

    public UIManager(Transform root)
    {
        _root = root != null ? root.gameObject : null;
    }

    public GameObject Root
    {
        get
        {
            if (_root == null)
            {
                _root = GameObject.Find(DefaultRootName);
                if (_root == null)
                {
                    _root = new GameObject { name = DefaultRootName };
                }
            }

            return _root;
        }
    }

    public int getStackSize()
    {
        return _popupStack.Count;
    }

    public UI_Popup PeekPopupUI()
    {
        return _popupStack.Count > 0 ? _popupStack.Peek() : null;
    }

    private RectTransform PopupRoot
    {
        get
        {
            if (_popupRoot == null)
            {
                Transform existing = Root.transform.Find(PopupRootName);
                if (existing != null)
                {
                    _popupRoot = existing as RectTransform;
                }
                else
                {
                    GameObject popupRoot = new GameObject(PopupRootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                    _popupRoot = popupRoot.GetComponent<RectTransform>();
                    _popupRoot.SetParent(Root.transform, false);

                    Canvas canvas = popupRoot.GetComponent<Canvas>();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                    CanvasScaler scaler = popupRoot.GetComponent<CanvasScaler>();
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920, 1080);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                }
            }

            return _popupRoot;
        }
    }

    public T ShowSceneUI<T>(string name = null) where T : UI_Scene
    {
        if (string.IsNullOrEmpty(name))
            name = typeof(T).Name;
        GameObject go = ResourceLoadHelper.Instantiate($"Scene/{name}");
        T sceneUI = Util.GetOrAddComponent<T>(go);
        _sceneUI = sceneUI;

        go.transform.SetParent(Root.transform);
        return sceneUI;
    }

    public T ShowPopupUI<T>(string name = null) where T : UI_Popup
    {
        if (canShowPopup?.Invoke() == false)
            return null;

        if (string.IsNullOrEmpty(name))
            name = typeof(T).Name;

        T popup = _popupList.Find(p => p.GetType() == typeof(T)) as T;

        if (popup == null)
        {
            GameObject go = ResourceLoadHelper.Instantiate($"Popup/{name}", PopupRoot);

            popup = Util.GetOrAddComponent<T>(go);
            popup.SetUIManager(this); // UIManager �ν��Ͻ��� �˾��� ����
            _popupList.Add(popup);
            _popupStack.Push(popup);


            go.transform.SetAsLastSibling();
            popup.gameObject.SetActive(true);
            RefreshPauseState();
            popup.Init();
        }
        else if (!popup.gameObject.activeSelf)
        {
            _popupStack.Push(popup);
            popup.gameObject.SetActive(true);
            popup.transform.SetAsLastSibling();
            RefreshPauseState();
        }
        else
        {
            return popup;
        }
        return popup;
    }

    // 문자열 이름으로 팝업을 여는 비제네릭 버전. "프리팹 이름 = 팝업 클래스 이름" 규약을 전제로,
    // 인스펙터에 직렬화된 이름(NpcUiInteraction 등)으로 팝업을 열 때 사용한다.
    public UI_Popup ShowPopupUI(string name)
    {
        if (string.IsNullOrEmpty(name) || canShowPopup?.Invoke() == false)
            return null;

        UI_Popup popup = _popupList.Find(p => p.GetType().Name == name);

        if (popup == null)
        {
            GameObject go = ResourceLoadHelper.Instantiate($"Popup/{name}", PopupRoot);
            popup = go != null ? go.GetComponent<UI_Popup>() : null;

            if (popup == null)
            {
                Debug.LogError($"[UIManager] Popup/{name} 프리팹이 없거나 UI_Popup 컴포넌트를 찾지 못했습니다.");
                if (go != null) Object.Destroy(go);
                return null;
            }

            popup.SetUIManager(this);
            _popupList.Add(popup);
            _popupStack.Push(popup);

            go.transform.SetAsLastSibling();
            popup.gameObject.SetActive(true);
            RefreshPauseState();
            popup.Init();
        }
        else if (!popup.gameObject.activeSelf)
        {
            _popupStack.Push(popup);
            popup.gameObject.SetActive(true);
            popup.transform.SetAsLastSibling();
            RefreshPauseState();
        }

        return popup;
    }

    public void CloseAllPopups()
    {
        while (_popupStack.Count > 0)
            ClosePopupUI();
    }

    public void ClosePopupUI(UI_Popup popup)
    {
        if (_popupStack.Count == 0 || _popupStack.Peek() != popup)
        {
            Debug.Log("Close Popup Failed! Incorrect popup to close.");
            return;
        }

        ClosePopupUI();
    }

    public void ClosePopupUI()
    {
        if (_popupStack.Count == 0)
            return;

        // ���ÿ��� �˾��� �����ϰ� ��Ȱ��ȭ
        UI_Popup popup = _popupStack.Pop();
        if (popup != null) popup.gameObject.SetActive(false);
        RefreshPauseState();
    }
}
