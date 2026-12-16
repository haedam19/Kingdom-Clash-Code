using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ReinforcementManager : MonoBehaviour
{
    public GameObject reinforcementUI;
    public Slider selectionTimer;
    public Button[] btns; //3개로 유지
    public Sprite[] sprites;
    int id=0;

    private void Awake()
    {
        reinforcementUI = GameObject.Find("Reinforcement");

        btns = reinforcementUI.GetComponentsInChildren<Button>();
        Debug.Assert(btns.Length == 3);
        btns[0].onClick.AddListener(() => ReinforceUpdate(id + 0));
        btns[1].onClick.AddListener(() => ReinforceUpdate(id + 1));
        btns[2].onClick.AddListener(() => ReinforceUpdate(id + 2));

        selectionTimer = reinforcementUI.GetComponentInChildren<Slider>();

        reinforcementUI.SetActive(false);
    }

    public void ReinforceSelection()
    {
        Time.timeScale = 0f;
        reinforcementUI.SetActive(true);
        StartCoroutine(Timer());
    }

    private void ReinforceUpdate(int ReinforcementID)
    {
        Debug.Log(ReinforcementID);
        switch (ReinforcementID)
        {
            case 0:
                //Managers.Instance.playerInstance.GetComponent<Player>()._playerData.DamageRatio = 1.3f;
                break;
            case 1:
                id += 3;
                btns[0].transform.Find("Image").GetComponent<Image>().sprite = Resources.Load<Sprite>("301");
                btns[1].transform.Find("Image").GetComponent<Image>().sprite = Resources.Load<Sprite>("302");
                btns[2].transform.Find("Image").GetComponent<Image>().sprite = Resources.Load<Sprite>("303");
                btns[0].transform.Find("text").GetComponent<Text>().text = "플레이어의 공격력과 이동속도가 최대치로 고정되며\r\n차지에 소모되는 시간이 삭제됩니다.";
                btns[1].transform.Find("text").GetComponent<Text>().text = "적을 처치하면 피해를 입히는 연쇄 번개를 발사하여\r\n 최대 10명의 적을 추가로 타격합니다.";
                btns[2].transform.Find("text").GetComponent<Text>().text = "아무런 효과도 없는 것 같습니다\r\n획득해도 플레이어는 변하는게 없을거같습니다.";
                break;
            case 2:
                //Managers.Instance.playerInstance.GetComponent<Player>()._playerData.SpeedRatio = 1.3f;
                break;
            case 3:
                //Managers.Instance.playerInstance.GetComponent<Player>()._playerData.DamageRatio = 2.0f;
                //Managers.Instance.playerInstance.GetComponent<Player>()._playerData.SpeedRatio = 2.0f;
                break;
            case 4:
                Debug.Log("연쇄번개 적용");
                break;
            case 5:
                break;


        }
        Time.timeScale = 1.0f;
        reinforcementUI.SetActive(false);
        StopCoroutine(Timer());
    }

    IEnumerator Timer()
    {
        selectionTimer.value = selectionTimer.maxValue;
        yield return null;

        while(selectionTimer.value > 0)
        {
            selectionTimer.value -= 0.05f;
            yield return new WaitForSecondsRealtime(0.05f);
        }
    }
}
