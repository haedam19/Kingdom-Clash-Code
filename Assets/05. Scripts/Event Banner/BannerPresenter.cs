using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BannerPriority
{
    Reminder,
    Wave
}

public sealed class BannerHandle
{
    internal string Text;
    internal BannerPriority Priority;
    internal bool CloseRequested;

    public bool IsVisible { get; internal set; }
    public bool IsClosed { get; internal set; }
}

public sealed class BannerPresenter : MonoBehaviour
{
    public static BannerPresenter Instance { get; private set; }

    internal static void ResetSessionState()
    {
        Instance = null;
    }

    [SerializeField] private EventBanner bannerPrefab;
    [SerializeField] private Transform bannerRoot;
    [SerializeField] private float fadeDuration = 0.5f;

    private readonly List<BannerHandle> pending = new List<BannerHandle>();
    private BannerHandle current;
    private EventBanner currentView;

    private void OnEnable()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError("[BannerPresenter] 중복된 배너 표시기가 있습니다.", this);
            enabled = false;
            return;
        }

        Instance = this;
    }

    public BannerHandle Request(string message, BannerPriority priority)
    {
        if (!isActiveAndEnabled || bannerPrefab == null || string.IsNullOrEmpty(message))
        {
            Debug.LogError("[BannerPresenter] 배너 표시 요청을 처리할 수 없습니다.", this);
            return null;
        }

        BannerHandle handle = new BannerHandle
        {
            Text = message,
            Priority = priority
        };
        pending.Add(handle);
        return handle;
    }

    public IEnumerator WaitUntilVisible(BannerHandle handle)
    {
        if (handle == null)
            yield break;

        while (!handle.IsVisible && !handle.IsClosed)
            yield return null;
    }

    public void Close(BannerHandle handle)
    {
        if (handle == null || handle.IsClosed || handle.CloseRequested)
            return;

        handle.CloseRequested = true;
        if (handle != current)
        {
            pending.Remove(handle);
            handle.IsClosed = true;
            return;
        }

        if (currentView != null)
            currentView.ShowOff();
    }

    private void Update()
    {
        if (current != null)
        {
            if (currentView == null)
            {
                current.IsClosed = true;
                current = null;
            }
            else if (currentView.IsShown)
            {
                current.IsVisible = true;
            }
        }

        if (current != null || pending.Count == 0)
            return;

        int nextIndex = 0;
        for (int i = 1; i < pending.Count; i++)
        {
            if (pending[i].Priority > pending[nextIndex].Priority)
                nextIndex = i;
        }

        current = pending[nextIndex];
        pending.RemoveAt(nextIndex);
        currentView = Instantiate(bannerPrefab, bannerRoot != null ? bannerRoot : transform);
        currentView.Init(fadeDuration, current.Text);
    }

    private void OnDisable()
    {
        if (Instance == this)
            Instance = null;

        if (current != null)
            current.IsClosed = true;

        foreach (BannerHandle handle in pending)
            handle.IsClosed = true;

        pending.Clear();
        current = null;

        if (currentView != null)
            Destroy(currentView.gameObject);

        currentView = null;
    }
}
