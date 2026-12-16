using System.Collections;
using UnityEngine;

public sealed class TotemBannerReminder : MonoBehaviour
{
    private const string ReminderText = "The shrine empowers your enemies.\nDestroy it!";
    private const string MaxedText = "The shrine is fully activated.\nEnemies grow even stronger!";
    private const string DestroyedText = "The shrine has been destroyed!";

    [SerializeField] private TotemSystem totem;
    [SerializeField, Min(0.1f)] private float reminderInterval = 20f;
    [SerializeField, Min(0f)] private float displayDuration = 3f;
    [SerializeField] private AudioClip maxedSound;
    [SerializeField] private AudioClip destroyedSound;
    [SerializeField, Range(0f, 1f)] private float notificationVolume = 1f;

    private BannerPresenter presenter;
    private BannerHandle activeReminder;
    private Coroutine reminderRoutine;
    private BannerHandle activeNotification;
    private Coroutine notificationRoutine;

    private void OnEnable()
    {
        if (totem == null)
            totem = GetComponent<TotemSystem>();

        if (totem == null)
        {
            Debug.LogError("[TotemBannerReminder] TotemSystem 참조가 없습니다.", this);
            return;
        }

        totem.OnTotemLevelChanged += HandleTotemLevelChanged;
        totem.OnTotemMaxed += HandleTotemMaxed;
        if (totem.TotemLevel > 0)
            StartReminders();
    }

    private void OnDisable()
    {
        if (totem != null)
        {
            totem.OnTotemLevelChanged -= HandleTotemLevelChanged;
            totem.OnTotemMaxed -= HandleTotemMaxed;
        }

        StopReminders();
        StopNotification();
    }

    private void HandleTotemLevelChanged(int previousLevel, int newLevel)
    {
        if (newLevel == 0)
        {
            StopReminders();
            if (previousLevel > 0)
                ShowNotification(DestroyedText, destroyedSound);
        }
        else if (previousLevel == 0)
            StartReminders();
    }

    private void HandleTotemMaxed()
    {
        ShowNotification(MaxedText, maxedSound);
    }

    private void ShowNotification(string message, AudioClip clip)
    {
        StopNotification();
        presenter = BannerPresenter.Instance;
        if (activeReminder != null && presenter != null)
            presenter.Close(activeReminder);

        notificationRoutine = StartCoroutine(ShowNotificationRoutine(message, clip));
    }

    private void StopNotification()
    {
        if (notificationRoutine != null)
            StopCoroutine(notificationRoutine);
        notificationRoutine = null;

        if (activeNotification != null && presenter != null)
            presenter.Close(activeNotification);
        activeNotification = null;
    }

    private IEnumerator ShowNotificationRoutine(string message, AudioClip clip)
    {
        if (presenter != null)
            activeNotification = presenter.Request(message, BannerPriority.Wave);

        if (activeNotification != null)
        {
            yield return presenter.WaitUntilVisible(activeNotification);
            if (activeNotification.IsClosed)
            {
                activeNotification = null;
                notificationRoutine = null;
                yield break;
            }
        }

        if (clip != null && AudioManager.Instance != null)
            AudioManager.Instance.Play(AudioChannel.System, clip, notificationVolume);

        if (activeNotification != null)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, displayDuration));
            if (presenter != null)
                presenter.Close(activeNotification);
        }

        activeNotification = null;
        notificationRoutine = null;
    }

    private void StartReminders()
    {
        if (reminderRoutine == null)
            reminderRoutine = StartCoroutine(ShowTotemReminders());
    }

    private void StopReminders()
    {
        if (reminderRoutine != null)
        {
            StopCoroutine(reminderRoutine);
            reminderRoutine = null;
        }

        if (activeReminder != null && presenter != null)
            presenter.Close(activeReminder);

        activeReminder = null;
    }

    private IEnumerator ShowTotemReminders()
    {
        float interval = Mathf.Max(0.1f, reminderInterval);
        float nextReminderTime = Time.time + interval;

        while (totem != null && totem.TotemLevel > 0)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, nextReminderTime - Time.time));

            if (totem == null || totem.TotemLevel == 0)
                break;

            nextReminderTime += interval;
            presenter = BannerPresenter.Instance;
            if (presenter == null)
                continue;

            activeReminder = presenter.Request(ReminderText, BannerPriority.Reminder);
            if (activeReminder == null)
                continue;

            yield return presenter.WaitUntilVisible(activeReminder);

            if (!activeReminder.IsClosed)
            {
                yield return new WaitForSeconds(Mathf.Max(0f, displayDuration));
                if (presenter != null)
                    presenter.Close(activeReminder);
            }

            activeReminder = null;
            while (nextReminderTime <= Time.time)
                nextReminderTime += interval;
        }

        reminderRoutine = null;
    }
}
