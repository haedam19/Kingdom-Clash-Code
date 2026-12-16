using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PUI_SkillUpgradeUI : UI_Popup
{
    [Header("Purchase Audio")]
    [SerializeField] private AudioClip skillUpgradeSuccessSound;
    [SerializeField, Range(0f, 1f)] private float skillUpgradeSuccessVolume = 1f;
    [SerializeField] private AudioClip insufficientGoldSound;
    [SerializeField, Range(0f, 1f)] private float insufficientGoldVolume = 1f;

    [SerializeField] private GameObject alertMsgBox;
    private const float alertMsgBoxTime = 1.5f;
    private float alertMsgBoxTimer;
    private UpgradeChain[] upgradeChains;

    private void OnEnable()
    {
        alertMsgBoxTimer = 0f;
        if (alertMsgBox != null)
            alertMsgBox.SetActive(false);

        upgradeChains = GetComponentsInChildren<UpgradeChain>(true);
        foreach (UpgradeChain chain in upgradeChains)
        {
            chain.InsufficientGold += ShowAlert;
            chain.Upgraded += OnUpgradeSucceeded;
        }
    }

    private void OnDisable()
    {
        if (upgradeChains == null)
            return;

        foreach (UpgradeChain chain in upgradeChains)
        {
            chain.InsufficientGold -= ShowAlert;
            chain.Upgraded -= OnUpgradeSucceeded;
        }
    }

    private void Update()
    {
        alertMsgBoxTimer -= Time.deltaTime;
        if (alertMsgBoxTimer <= 0f && alertMsgBox != null)
            alertMsgBox.SetActive(false);
    }

    private void OnUpgradeSucceeded(int level)
    {
        PlayPurchaseSound(skillUpgradeSuccessSound, skillUpgradeSuccessVolume);
    }

    private void PlayPurchaseSound(AudioClip clip, float volume)
    {
        if (clip == null || AudioManager.Instance == null)
            return;

        AudioManager.Instance.Play(AudioChannel.UI, clip, volume: volume);
    }

    private void ShowAlert()
    {
        PlayPurchaseSound(insufficientGoldSound, insufficientGoldVolume);

        if (alertMsgBox == null)
            return;

        alertMsgBox.SetActive(true);
        alertMsgBoxTimer = alertMsgBoxTime;
    }

    // 동작 확인용 더미 이벤트
    public void PrintLog(string log)
    {
        Debug.Log(log);
    }
}
