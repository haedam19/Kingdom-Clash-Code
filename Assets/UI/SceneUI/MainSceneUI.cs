using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class MainSceneUI : UI_Scene
{
    [SerializeField] PlayerController playerController;
    [SerializeField] TMP_Text alertMsg;
    [SerializeField] TMP_Text gameTimer;
    [SerializeField] Image hpFill;
    [SerializeField] Image[] CD_Markers = new Image[5];
    [SerializeField] Image[] activationImages = new Image[4];
    SkillManager skillManager;
    
    float[] baseCD = new float[5];
    float[] remainCD = new float[5];

    Coroutine currentAlert;

    public override void Init()
    {
        if (EnsurePlayerBinding())
        {
            for (int i = 0; i < 5; i++)
            {
                baseCD[i] = skillManager.slots[i+1].baseCoolDown;
                remainCD[i] = skillManager.slots[i+1].remainCoolDown;
                CD_Markers[i].fillAmount = remainCD[i]/baseCD[i];
            }
        }
        alertMsg.text = null;
    }

    private void Awake()
    {
        Init();
    }

    private void Update()
    {
        // Update Game Time
        if (Managers.timeManager != null)
        {
            int min = (int)Managers.timeManager.GameTime / 60;
            string minText = min.ToString().PadLeft(2, '0');
            int sec = (int)Managers.timeManager.GameTime % 60;
            string secText = sec.ToString().PadLeft(2, '0');
            gameTimer.text = string.Format("Time: {0}:{1}", minText, secText);
            gameTimer.color = Managers.Instance.play ? Color.white : Color.gray;
        }
        
        if (!EnsurePlayerBinding()) return;

        //Update HP
        hpFill.fillAmount = playerController.health / playerController.MaxHealth;

        //Update Skill Cooldown Display
        if(skillManager.GetMutex())
        {
            for (int i = 0; i < 5; i++)
            {
                baseCD[i] = skillManager.slots[i + 1].baseCoolDown;
                remainCD[i] = skillManager.slots[i + 1].remainCoolDown;
                CD_Markers[i].fillAmount = remainCD[i] / baseCD[i];
            }
        }
        else
        {
            for (int i = 0; i < 5; i++)
                CD_Markers[i].fillAmount = 1f;
        }
        
        //Update Skill Activation Images
        foreach (Image img in activationImages)
            img.enabled = false;
        if (2 <= playerController.SkillCode && playerController.SkillCode <= 5)
            activationImages[playerController.SkillCode - 2].enabled = true;
        if (skillManager.slots[2].skill.isActive)
            activationImages[0].enabled = true;
    }

    public void ShowAlert(string msg, float time)
    {
        if (currentAlert != null)
            StopCoroutine(currentAlert);
        currentAlert = StartCoroutine(Alert(msg, time));
    }

    public bool EnsurePlayerBinding()
    {
        if (playerController == null)
        {
            playerController = FindObjectOfType<PlayerController>();
            if (playerController == null)
            {
                Debug.LogError("Cannot Bind Player Controller.");
                return false;
            }
        }
        if (skillManager == null)
        {
            skillManager = playerController.transform.Find("SkillSet").GetComponent<SkillManager>();
            if (skillManager == null)
            {
                Debug.LogError("Cannot Bind Player Skill Manager.");
                return false;
            }
        }
        return true;
    }

    IEnumerator Alert(string msg, float time)
    {
        alertMsg.text = msg;
        yield return new WaitForSeconds(time);
        alertMsg.text = null;
    }
}
