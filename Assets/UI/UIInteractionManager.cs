using System;
using System.Collections;
using UnityEngine;

public class UIInteractionManager : MonoBehaviour
{
    UIManager _uiManager;
    NpcUiInteraction _npcUiInteraction;
    UI_InteractionPrompt _interactionPrompt;

    public MainSceneUI mainSceneUI => _uiManager._mainSceneUI;

    public UIManager UIManager => _uiManager;

    UI_Popup currentOpenedPopup = null;

    public event Action<string> OnInteractionPromptShowm;

    void Awake()
    {
        _uiManager = new UIManager(() => Managers.IsPlaying);
        _uiManager._mainSceneUI = _uiManager.Root.transform.GetComponentInChildren<MainSceneUI>();
        _npcUiInteraction = FindObjectOfType<NpcUiInteraction>();

        UI_InteractionPrompt prefab = Resources.Load<UI_InteractionPrompt>("UIPrefabs/Scene/UI_InteractionPrompt");
        if (prefab != null)
        {
            _interactionPrompt = Instantiate(prefab, _uiManager.Root.transform);
            _interactionPrompt.name = prefab.name;
            _interactionPrompt.Shown += HandleInteractionPromptShown;
        }
        else
        {
            Debug.LogWarning("상호작용 프롬프트 프리팹을 찾을 수 없습니다.");
        }
    }

    private void Update()
    {
        // 외부 비활성화·파괴 경로에서도 정지 요청이 남지 않도록 확인합니다.
        _uiManager.RefreshPauseState();

        bool menuKeyPressed = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Z);

        if (!Managers.IsPlaying)
        {
            if (menuKeyPressed && _uiManager.getStackSize() > 0)
                CloseUI();

            if (_interactionPrompt != null)
                _interactionPrompt.Hide();
            return;
        }

        // 키를 누르지 않은 프레임에도 대상을 갱신해 표시와 입력이 같은 결과를 사용하게 합니다.
        if (_npcUiInteraction != null)
            _npcUiInteraction.RefreshTarget();

        if (menuKeyPressed)
        {
            if (_uiManager.getStackSize() != 0)
            {
                CloseUI();
            }
            else
            { 
                OpenMenuUI();
            }
        }
        else if (Input.GetKeyDown(KeyCode.I) && _uiManager.getStackSize() == 0)
        {
            _uiManager.ShowPopupUI<PUI_Relic>();
        }
        else if (Input.GetKeyDown(KeyCode.F))
        {
            if (currentOpenedPopup == null)
            {
                string popupName = _npcUiInteraction?.QueryPopupName();
                if (_uiManager.getStackSize() == 0 && !string.IsNullOrEmpty(popupName))
                    currentOpenedPopup = _uiManager.ShowPopupUI(popupName);
            }
            else if (currentOpenedPopup == _uiManager.PeekPopupUI())
            {
                CloseUI();
            }
            
        }

        RefreshInteractionPrompt();
    }

    private void RefreshInteractionPrompt()
    {
        if (_interactionPrompt == null) return;

        NpcUiInteraction.Entry? target = _npcUiInteraction != null ? _npcUiInteraction.CurrentTarget : null;
        if (_uiManager.getStackSize() == 0 && target.HasValue)
            _interactionPrompt.SetTarget(target.Value.promptAnchor);
        else
            _interactionPrompt.Hide();
    }

    private void HandleInteractionPromptShown(Transform anchor)
    {
        NpcUiInteraction.Entry? target = _npcUiInteraction != null ? _npcUiInteraction.CurrentTarget : null;
        if (target.HasValue && target.Value.promptAnchor == anchor)
            OnInteractionPromptShowm?.Invoke(target.Value.name);
    }

    private void OnDisable()
    {
        if (_interactionPrompt != null)
            _interactionPrompt.Hide();
    }

    public void CloseAllPopups()
    {
        currentOpenedPopup = null;
        _uiManager.CloseAllPopups();
        if (_interactionPrompt != null)
            _interactionPrompt.Hide();
    }

    private void CloseUI()
    {
        if (currentOpenedPopup == _uiManager.PeekPopupUI())
            currentOpenedPopup = null;

        _uiManager.ClosePopupUI();
    }

    private void OpenMenuUI()
    {
        _uiManager.ShowPopupUI<PUI_Menu>();
    }

    private void OnDestroy()
    {
        _uiManager?.ReleasePause();
        if (_interactionPrompt != null)
        {
            _interactionPrompt.Shown -= HandleInteractionPromptShown;
            Destroy(_interactionPrompt.gameObject);
        }
    }
}
