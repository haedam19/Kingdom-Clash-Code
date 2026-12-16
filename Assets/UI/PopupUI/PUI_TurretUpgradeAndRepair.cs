using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class PUI_TurretUpgradeAndRepair : UI_Popup
{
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
    Button TurretUpgradeButton;
    [SerializeField]
    Button NexusUpgradeButton;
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


    public override void Init()
    {
        //안쪽 포탑은 바깥쪽이 안깨진 경우 버튼 비활성화
        //강화n회이상 되어야 부서진 것 되돌리기 가능
        //업그레이드 적용하기
    }

    public void Start()
    {
        
    }
    public void Update()
    {
        UpdateSlider();
        UpdateButton();
    }

    #region Repair
    public void RepairTopOuterTurret()
    {
        if (Managers.goldManager.Purchase(0))
        {
            Managers.turretManager.TurretHeal(TurretManager.TurretID.TopOuter, 20);
        }
    }
    public void RepairTopInnerTurret()
    {
        if (Managers.goldManager.Purchase(Managers.turretManager.TurretHealCost))
        {
            Managers.turretManager.TurretHeal(TurretManager.TurretID.TopInner, 20);
        }
    }
    public void RepairBottomOuterTurret()
    {
        if (Managers.goldManager.Purchase(Managers.turretManager.TurretHealCost))
        {
            Managers.turretManager.TurretHeal(TurretManager.TurretID.BottomOuter, 20);
        }
    }
    public void RepairBottomInnerTurret()
    {
        if (Managers.goldManager.Purchase(Managers.turretManager.TurretHealCost))
        {
            Managers.turretManager.TurretHeal(TurretManager.TurretID.BottomInner, 20);
        }
    }

    public void RepairNexus()
    {
        if (Managers.goldManager.Purchase(Managers.turretManager.NexusHealCost))
        {
            Managers.turretManager.TurretHeal(TurretManager.TurretID.Nexus, 20);
        }
    }
    #endregion

    public void UpgradeTurret()
    {
        if (Managers.goldManager.Purchase(Managers.turretManager.TurretUpgradeCost[Managers.turretManager.TurretLevel]))
        {
            Managers.turretManager.TurretUpgrade(Managers.turretManager.TurretLevel + 1);
        }
    }

    public void UpgradeNexus()
    {
        if (Managers.goldManager.Purchase(Managers.turretManager.NexusUpgradeCost[Managers.turretManager.NexusLevel]))
        {
            Managers.turretManager.NexusUpgrade(Managers.turretManager.NexusLevel + 1);
        }
    }

    private void UpdateSlider()
    {
        CastleHP.value = Managers.turretManager.Nexus.health / Managers.turretManager.Nexus.MaxHealth;
        TopInnerTurretHP.value = Managers.turretManager.TopInner.health / Managers.turretManager.TopInner.MaxHealth;
        TopOuterTurretHP.value = Managers.turretManager.TopOuter.health / Managers.turretManager.TopOuter.MaxHealth;
        BottomInnerTurretHP.value = Managers.turretManager.BottomInner.health / Managers.turretManager.BottomInner.MaxHealth;
        BottomOuterTurretHP.value = Managers.turretManager.BottomOuter.health / Managers.turretManager.BottomOuter.MaxHealth;
    }

    private void UpdateButton()
    {
        //업그레이드 버튼
        if(Managers.turretManager.NexusLevel >=3)
            NexusUpgradeButton.interactable = false;
        if(Managers.turretManager.TurretLevel >=3)
            TurretUpgradeButton.interactable = false;
        //힐버튼
        //탑1차
        if(Managers.turretManager.TopOuter.health >= Managers.turretManager.TopOuter.MaxHealth || 
           Managers.turretManager.TopInner.health == 0 ||
           (Managers.turretManager.TopInner.health >0&&Managers.turretManager.TurretLevel < 2 && Managers.turretManager.TopOuter.health == 0))
            TopOuterRepairButton.interactable = false;
        else
            TopOuterRepairButton.interactable =true;

        //탑2차
        if (Managers.turretManager.TopInner.health >= Managers.turretManager.TopInner.MaxHealth ||
           (Managers.turretManager.TopInner.health == 0 && Managers.turretManager.TurretLevel < 2))
            TopInnerRepairButton.interactable = false;
        else
            TopInnerRepairButton.interactable = true;

        //바텀1차
        if (Managers.turretManager.BottomOuter.health >= Managers.turretManager.BottomOuter.MaxHealth ||
            Managers.turretManager.BottomInner.health == 0 ||
            (Managers.turretManager.BottomInner.health > 0 && Managers.turretManager.TurretLevel < 2 && Managers.turretManager.BottomOuter.health == 0))
            BottomOuterRepairButton.interactable = false;
        else
            BottomOuterRepairButton.interactable = true;

        //바텀2차
        if (Managers.turretManager.BottomInner.health >= Managers.turretManager.BottomInner.MaxHealth ||
           (Managers.turretManager.BottomInner.health == 0 && Managers.turretManager.TurretLevel < 2))
            BottomInnerRepairButton.interactable = false;
        else
            BottomOuterRepairButton.interactable = true;

        //넥서스
        if (Managers.turretManager.Nexus.health >= Managers.turretManager.Nexus.MaxHealth)
            NexusRepairButton.interactable = false;
        else
            NexusRepairButton.interactable = true;

    }

}