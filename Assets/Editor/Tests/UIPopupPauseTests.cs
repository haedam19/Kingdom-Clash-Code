using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class UIPopupPauseTests
{
    private UIManager manager;
    private GameObject root;
    private float originalScale;

    [SetUp]
    public void SetUp()
    {
        originalScale = Time.timeScale;
        Time.timeScale = 0.75f;
        root = new GameObject("UIPopupPauseTests");
        manager = new UIManager(root.transform);
    }

    [TearDown]
    public void TearDown()
    {
        manager.ReleasePause();
        Object.DestroyImmediate(root);
        Time.timeScale = originalScale;
    }

    // 캐시된 팝업 경로를 사용해 실제 리소스·씬 연결 없이 정책을 검증합니다.
    private T Cache<T>() where T : UI_Popup
    {
        GameObject go = new GameObject(typeof(T).Name, typeof(RectTransform));
        go.transform.SetParent(root.transform);
        go.SetActive(false);
        T popup = go.AddComponent<T>();
        popup.SetUIManager(manager);
        FieldInfo field = typeof(UIManager).GetField("_popupList", BindingFlags.NonPublic | BindingFlags.Instance);
        ((List<UI_Popup>)field.GetValue(manager)).Add(popup);
        return popup;
    }

    [Test]
    public void NonPausingPopup_DoesNotChangeTimeScale()
    {
        Cache<PUI_HireUnit>();
        manager.ShowPopupUI<PUI_HireUnit>();
        Assert.AreEqual(0.75f, Time.timeScale);
        manager.ClosePopupUI();
        Assert.AreEqual(0.75f, Time.timeScale);
    }

    [Test]
    public void NestedPopups_StayPausedUntilLastRequestCloses_AndCanReopen()
    {
        Cache<PUI_Relic>();
        Cache<PUI_Menu>();
        Cache<PUI_HireUnit>();
        manager.ShowPopupUI<PUI_Relic>();
        manager.ShowPopupUI<PUI_Menu>();
        manager.ShowPopupUI<PUI_HireUnit>();
        Assert.AreEqual(0f, Time.timeScale);
        manager.ClosePopupUI();
        manager.ClosePopupUI();
        Assert.AreEqual(0f, Time.timeScale);
        manager.ClosePopupUI();
        Assert.AreEqual(0.75f, Time.timeScale);
        manager.ShowPopupUI("PUI_Relic");
        manager.ShowPopupUI("PUI_Relic");
        Assert.AreEqual(1, manager.getStackSize());
        Assert.AreEqual(0f, Time.timeScale);
        manager.ClosePopupUI();
        Assert.AreEqual(0.75f, Time.timeScale);
    }

    [Test]
    public void CloseAllPopups_DismissesStackAndRestoresPreviousTimeScale()
    {
        PUI_Relic relic = Cache<PUI_Relic>();
        PUI_Menu menu = Cache<PUI_Menu>();
        PUI_HireUnit hireUnit = Cache<PUI_HireUnit>();
        manager.ShowPopupUI<PUI_Relic>();
        manager.ShowPopupUI<PUI_Menu>();
        manager.ShowPopupUI<PUI_HireUnit>();
        Assert.AreEqual(0f, Time.timeScale);

        manager.CloseAllPopups();

        Assert.AreEqual(0, manager.getStackSize());
        Assert.IsFalse(relic.gameObject.activeSelf);
        Assert.IsFalse(menu.gameObject.activeSelf);
        Assert.IsFalse(hireUnit.gameObject.activeSelf);
        Assert.AreEqual(0.75f, Time.timeScale);
    }

    [Test]
    public void PreviouslyPausedGame_IsNotResumedByPopup()
    {
        Time.timeScale = 0f;
        Cache<PUI_Relic>();
        manager.ShowPopupUI<PUI_Relic>();
        manager.ClosePopupUI();
        Assert.AreEqual(0f, Time.timeScale);
    }

    [Test]
    public void ExternalDisable_AndManagerTeardown_ReleaseOwnedPause()
    {
        PUI_Relic popup = Cache<PUI_Relic>();
        manager.ShowPopupUI<PUI_Relic>();
        popup.gameObject.SetActive(false);
        manager.RefreshPauseState();
        Assert.AreEqual(0.75f, Time.timeScale);
        manager.ClosePopupUI();
        manager.ShowPopupUI<PUI_Relic>();
        manager.ReleasePause();
        manager.ReleasePause();
        Assert.AreEqual(0.75f, Time.timeScale);
    }

    [Test]
    public void ChangeToNonPausingPopup_ResumesGame()
    {
        PUI_Menu popup = Cache<PUI_Menu>();
        Cache<PUI_HireUnit>();
        manager.ShowPopupUI<PUI_Menu>();
        popup.Change<PUI_HireUnit>();
        Assert.AreEqual(0.75f, Time.timeScale);
    }
}
