using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using StatSystem;
using TMPro;

public class PUI_BuildingUpgrade : UI_Popup
{
    [Header("Purchase Audio")]
    [SerializeField] private AudioClip buildingUpgradeSuccessSound;
    [SerializeField, Range(0f, 1f)] private float buildingUpgradeSuccessVolume = 1f;
    [SerializeField] private AudioClip buildingRepairSuccessSound;
    [SerializeField, Range(0f, 1f)] private float buildingRepairSuccessVolume = 1f;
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

    private void TickAlertTimer()
    {
        alertMsgBoxTimer -= Time.deltaTime;
        if (alertMsgBoxTimer <= 0f && alertMsgBox != null)
            alertMsgBox.SetActive(false);
    }

    private void OnUpgradeSucceeded(int level)
    {
        PlayPurchaseSound(buildingUpgradeSuccessSound, buildingUpgradeSuccessVolume);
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

    private bool TryPurchaseGold(int cost)
    {
        if (Managers.goldManager.Purchase(cost))
            return true;

        ShowAlert();
        return false;
    }

    public enum TurretID
    {
        Nexus,
        TopInner,
        TopOuter,
        BottomInner,
        BottomOuter
    }

    [SerializeField]
    Slider CastleHP;
    [SerializeField]
    Slider TopInnerTurretHP;
    [SerializeField]
    Slider BottomInnerTurretHP;
    [SerializeField]
    Slider TopOuterTurretHP;
    [SerializeField]
    Slider BottomOuterTurretHP;

    [SerializeField]
    Button NexusUpgradeButton;
    [SerializeField]
    Button TurretUpgradeButton;

    [SerializeField]
    Button NexusRepairButton;
    [SerializeField]
    Button TopInnerRepairButton;
    [SerializeField]
    Button TopOuterRepairButton;
    [SerializeField]
    Button BottomInnerRepairButton;
    [SerializeField]
    Button BottomOuterRepairButton;

    [Header("포탑 부활 이벤트")]
    [SerializeField] EventDelegate TopInnerReviveEventDelegate;
    [SerializeField] EventDelegate TopOuterReviveEventDelegate;
    [SerializeField] EventDelegate BottomInnerReviveEventDelegate;
    [SerializeField] EventDelegate BottomOuterReviveEventDelegate;

    [Header("포탑 수리/복구 버튼 표시")]
    [SerializeField] TextMeshProUGUI TopInnerRepairButtonName;
    [SerializeField] TextMeshProUGUI TopOuterRepairButtonName;
    [SerializeField] TextMeshProUGUI BottomInnerRepairButtonName;
    [SerializeField] TextMeshProUGUI BottomOuterRepairButtonName;

    [SerializeField] Image TopInnerHealthBarBackground;
    [SerializeField] Image TopOuterHealthBarBackground;
    [SerializeField] Image BottomInnerHealthBarBackground;
    [SerializeField] Image BottomOuterHealthBarBackground;

    [Header("포탑 복구 요구사항 표시")]
    [SerializeField] GameObject TopInnerSpecs;
    [SerializeField] GameObject TopOuterSpecs;
    [SerializeField] GameObject BottomInnerSpecs;
    [SerializeField] GameObject BottomOuterSpecs;

    [SerializeField] GameObject TopInnerRevivalRequirementText;
    [SerializeField] GameObject TopOuterRevivalRequirementText;
    [SerializeField] GameObject BottomInnerRevivalRequirementText;
    [SerializeField] GameObject BottomOuterRevivalRequirementText;

    [SerializeField] Color ReviveButtonTextColor = new Color32(255, 128, 0, 255);
    [SerializeField] Color DestroyedHealthBarBackgroundColor = new Color32(128, 128, 128, 255);

    private sealed class TurretButtonState
    {
        public Button.ButtonClickedEvent RepairClick;
        public string RepairName;
        public Color RepairTextColor;
        public Color HealthBarBackgroundColor;
        public bool? IsAlive;
    }

    private readonly TurretButtonState topInnerButtonState = new TurretButtonState();
    private readonly TurretButtonState topOuterButtonState = new TurretButtonState();
    private readonly TurretButtonState bottomInnerButtonState = new TurretButtonState();
    private readonly TurretButtonState bottomOuterButtonState = new TurretButtonState();
    private bool turretButtonStatesInitialized;

    private void Awake()
    {
        InitializeTurretButtonStates();
    }

    public override void Init()
    {
        InitializeTurretButtonStates();
    }

    public void Start()
    {

    }
    public void Update()
    {
        TickAlertTimer();
        UpdateSliderValues();
        UpdateButtonAvailabilities();
        UpdateTurretButtonModes();
        UpdateRevivalRequirementVisibility();
    }

    #region Repair

    private void RepairBuilding(int cost, TurretManager.TurretID turretID, int percentage)
    {
        if (Managers.turretManager.IsTurretAlive(turretID))
        {
            if (TryPurchaseGold(cost))
            {
                Managers.turretManager.TurretHeal(turretID, percentage);
                PlayPurchaseSound(buildingRepairSuccessSound, buildingRepairSuccessVolume);
            }
        }
    }

    public void RepairNexus() =>
        RepairBuilding(Managers.turretManager.GetNexusHealCost(), TurretManager.TurretID.Nexus, 20);
    public void RepairTopOuterTurret() =>
        RepairBuilding(Managers.turretManager.GetTurretHealCost(), TurretManager.TurretID.TopOuter, 20);
    public void RepairTopInnerTurret() =>
        RepairBuilding(Managers.turretManager.GetTurretHealCost(), TurretManager.TurretID.TopInner, 20);
    public void RepairBottomOuterTurret() =>
        RepairBuilding(Managers.turretManager.GetTurretHealCost(), TurretManager.TurretID.BottomOuter, 20);
    public void RepairBottomInnerTurret() =>
        RepairBuilding(Managers.turretManager.GetTurretHealCost(), TurretManager.TurretID.BottomInner, 20);
    #endregion

    #region Revive

    private void ReviveTurret(int cost, TurretManager.TurretID turretID, int percentage)
    {
        if (Managers.turretManager.IsTurretAlive(turretID))
            return;

        if (TryPurchaseGold(cost))
        {
            Managers.turretManager.TryReviveTurret(turretID, percentage);
            if (Managers.turretManager.IsTurretAlive(turretID))
                PlayPurchaseSound(buildingRepairSuccessSound, buildingRepairSuccessVolume);
        }
    }

    public void ReviveTopOuterTurret() =>
        ReviveTurret(Managers.turretManager.GetTurretReviveCost(), TurretManager.TurretID.TopOuter, 20);
    public void ReviveTopInnerTurret() =>
        ReviveTurret(Managers.turretManager.GetTurretReviveCost(), TurretManager.TurretID.TopInner, 20);
    public void ReviveBottomOuterTurret() =>
        ReviveTurret(Managers.turretManager.GetTurretReviveCost(), TurretManager.TurretID.BottomOuter, 20);
    public void ReviveBottomInnerTurret() =>
        ReviveTurret(Managers.turretManager.GetTurretReviveCost(), TurretManager.TurretID.BottomInner, 20);

    #endregion

    public void UpgradeTurret()
    {
        int cost = Managers.turretManager.GetTurretUpgradeCost();
        if (cost < 0) return; // 만렙

        if (TryPurchaseGold(cost))
        {
            int previousLevel = Managers.turretManager.TurretLevel;
            Managers.turretManager.TurretUpgrade(previousLevel + 1);
            if (Managers.turretManager.TurretLevel > previousLevel)
                OnUpgradeSucceeded(Managers.turretManager.TurretLevel);
        }
    }

    public void UpgradeNexus()
    {
        int cost = Managers.turretManager.GetNexusUpgradeCost();
        if (cost < 0) return; // 만렙

        if (TryPurchaseGold(cost))
        {
            int previousLevel = Managers.turretManager.NexusLevel;
            Managers.turretManager.NexusUpgrade(previousLevel + 1);
            if (Managers.turretManager.NexusLevel > previousLevel)
                OnUpgradeSucceeded(Managers.turretManager.NexusLevel);
        }
    }

    private void UpdateSliderValues()
    {
        CastleHP.value = Managers.turretManager.Nexus.health / GetMaxHealth(Managers.turretManager.Nexus);
        TopInnerTurretHP.value = Managers.turretManager.TopInner.health / GetMaxHealth(Managers.turretManager.TopInner);
        TopOuterTurretHP.value = Managers.turretManager.TopOuter.health / GetMaxHealth(Managers.turretManager.TopOuter);
        BottomInnerTurretHP.value = Managers.turretManager.BottomInner.health / GetMaxHealth(Managers.turretManager.BottomInner);
        BottomOuterTurretHP.value = Managers.turretManager.BottomOuter.health / GetMaxHealth(Managers.turretManager.BottomOuter);
    }

    private void UpdateButtonAvailabilities()
    {
        TurretManager manager = Managers.turretManager;
        //힐버튼
        //탑1차 - 리팩토링하긴 했는데 혹시 몰라서 나머지는 보류

        bool invTopOuterRepairCondition =
            !HealthNotFull(manager.TopOuter) || !Alive(manager.TopInner) || (!Alive(manager.TopOuter) && !LevelCheck(2));
        UpdateRepairButtonAvaliability(TopOuterRepairButton, !invTopOuterRepairCondition);

        //탑2차
        if (Managers.turretManager.TopInner.health >= GetMaxHealth(Managers.turretManager.TopInner) ||
           (Managers.turretManager.TopInner.health == 0 && Managers.turretManager.TurretLevel < 2))
            TopInnerRepairButton.interactable = false;
        else
            TopInnerRepairButton.interactable = true;

        //바텀1차
        if (Managers.turretManager.BottomOuter.health >= GetMaxHealth(Managers.turretManager.BottomOuter) ||
            //안쪽까지 터졌거나
            Managers.turretManager.BottomInner.health == 0 ||
            //바깥 터렛만 터졌음에도 터렛 레벨은 2강이 아닐 때
            (Managers.turretManager.BottomInner.health > 0 && Managers.turretManager.TurretLevel < 2 && Managers.turretManager.BottomOuter.health == 0))
            BottomOuterRepairButton.interactable = false;
        else
            BottomOuterRepairButton.interactable = true;

        //바텀2차
        if (Managers.turretManager.BottomInner.health >= GetMaxHealth(Managers.turretManager.BottomInner) ||
           (Managers.turretManager.BottomInner.health == 0 && Managers.turretManager.TurretLevel < 2))
            BottomInnerRepairButton.interactable = false;
        else
            BottomInnerRepairButton.interactable = true;

        //넥서스
        if (Managers.turretManager.Nexus.health >= GetMaxHealth(Managers.turretManager.Nexus))
            NexusRepairButton.interactable = false;
        else
            NexusRepairButton.interactable = true;

    }

    private void InitializeTurretButtonStates()
    {
        if (turretButtonStatesInitialized)
            return;

        CacheTurretButtonState(
            TopInnerRepairButton,
            TopInnerRepairButtonName,
            TopInnerHealthBarBackground,
            topInnerButtonState);
        CacheTurretButtonState(
            TopOuterRepairButton,
            TopOuterRepairButtonName,
            TopOuterHealthBarBackground,
            topOuterButtonState);
        CacheTurretButtonState(
            BottomInnerRepairButton,
            BottomInnerRepairButtonName,
            BottomInnerHealthBarBackground,
            bottomInnerButtonState);
        CacheTurretButtonState(
            BottomOuterRepairButton,
            BottomOuterRepairButtonName,
            BottomOuterHealthBarBackground,
            bottomOuterButtonState);

        turretButtonStatesInitialized = true;
    }

    private void CacheTurretButtonState(
        Button button,
        TextMeshProUGUI buttonName,
        Image healthBarBackground,
        TurretButtonState state)
    {
        if (button != null)
            state.RepairClick = button.onClick;
        if (buttonName != null)
        {
            state.RepairName = buttonName.text;
            state.RepairTextColor = buttonName.color;
        }
        if (healthBarBackground != null)
            state.HealthBarBackgroundColor = healthBarBackground.color;
    }

    private void UpdateTurretButtonModes()
    {
        InitializeTurretButtonStates();

        TurretManager manager = Managers.turretManager;
        UpdateTurretButtonMode(
            TopInnerRepairButton,
            TopInnerReviveEventDelegate,
            TopInnerRepairButtonName,
            TopInnerHealthBarBackground,
            "Restore Upper Inner Turret",
            manager.IsTurretAlive(TurretManager.TurretID.TopInner),
            topInnerButtonState);
        UpdateTurretButtonMode(
            TopOuterRepairButton,
            TopOuterReviveEventDelegate,
            TopOuterRepairButtonName,
            TopOuterHealthBarBackground,
            "Restore Upper Outer Turret",
            manager.IsTurretAlive(TurretManager.TurretID.TopOuter),
            topOuterButtonState);
        UpdateTurretButtonMode(
            BottomInnerRepairButton,
            BottomInnerReviveEventDelegate,
            BottomInnerRepairButtonName,
            BottomInnerHealthBarBackground,
            "Restore Lower Inner Turret",
            manager.IsTurretAlive(TurretManager.TurretID.BottomInner),
            bottomInnerButtonState);
        UpdateTurretButtonMode(
            BottomOuterRepairButton,
            BottomOuterReviveEventDelegate,
            BottomOuterRepairButtonName,
            BottomOuterHealthBarBackground,
            "Restore Lower Outer Turret",
            manager.IsTurretAlive(TurretManager.TurretID.BottomOuter),
            bottomOuterButtonState);
    }

    private void UpdateTurretButtonMode(
        Button button,
        EventDelegate reviveEventDelegate,
        TextMeshProUGUI buttonName,
        Image healthBarBackground,
        string reviveName,
        bool isAlive,
        TurretButtonState state)
    {
        if (state.IsAlive == isAlive)
            return;

        state.IsAlive = isAlive;

        if (button != null)
        {
            if (isAlive)
            {
                button.onClick = state.RepairClick ?? new Button.ButtonClickedEvent();
            }
            else
            {
                Button.ButtonClickedEvent reviveClick = new Button.ButtonClickedEvent();
                if (reviveEventDelegate != null)
                    reviveClick.AddListener(reviveEventDelegate.Invoke);
                button.onClick = reviveClick;
            }
        }

        if (buttonName != null)
        {
            buttonName.text = isAlive ? state.RepairName : reviveName;
            buttonName.color = isAlive ? state.RepairTextColor : ReviveButtonTextColor;
        }

        if (healthBarBackground != null)
        {
            healthBarBackground.color = isAlive
                ? state.HealthBarBackgroundColor
                : DestroyedHealthBarBackgroundColor;
        }
    }

    private void UpdateRevivalRequirementVisibility()
    {
        TurretManager manager = Managers.turretManager;
        bool revivalUnlocked = LevelCheck(2);

        UpdateRevivalRequirementVisibility(
            TopInnerSpecs,
            TopInnerRevivalRequirementText,
            manager.IsTurretAlive(TurretManager.TurretID.TopInner),
            revivalUnlocked);
        UpdateRevivalRequirementVisibility(
            TopOuterSpecs,
            TopOuterRevivalRequirementText,
            manager.IsTurretAlive(TurretManager.TurretID.TopOuter),
            revivalUnlocked);
        UpdateRevivalRequirementVisibility(
            BottomInnerSpecs,
            BottomInnerRevivalRequirementText,
            manager.IsTurretAlive(TurretManager.TurretID.BottomInner),
            revivalUnlocked);
        UpdateRevivalRequirementVisibility(
            BottomOuterSpecs,
            BottomOuterRevivalRequirementText,
            manager.IsTurretAlive(TurretManager.TurretID.BottomOuter),
            revivalUnlocked);
    }

    private void UpdateRevivalRequirementVisibility(
        GameObject specs,
        GameObject revivalRequirementText,
        bool isAlive,
        bool revivalUnlocked)
    {
        bool showRequirement = !isAlive && !revivalUnlocked;

        SetActiveIfChanged(specs, !showRequirement);
        SetActiveIfChanged(revivalRequirementText, showRequirement);
    }

    private void SetActiveIfChanged(GameObject target, bool active)
    {
        if (target != null && target.activeSelf != active)
            target.SetActive(active);
    }

    private float GetMaxHealth(UnitController controller)
    {
        float ret;
        bool bSuccess = controller.stat.TryGetStat(new StatKey(StatCategory.BaseStat, Stat.MaxHealth), out ret);
        if (!bSuccess)
            Debug.LogError("Failed to retrieve building max health value. Fallback to default value");
        return ret;
    }

    private bool LevelCheck(int minimum) =>
        Managers.turretManager.TurretLevel >= minimum;

    private bool Alive(UnitController controller) =>
        controller.health > 0;

    private bool HealthNotFull(UnitController controller) =>
        controller.health < GetMaxHealth(controller);

    private void UpdateRepairButtonAvaliability(Button button, bool condition) =>
        button.interactable = condition;

}
