using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Managers 클래스에서 플레이어 리스폰시 사용
public class RespawnTimer : MonoBehaviour
{
    [SerializeField] Image fill;
    [SerializeField] Image background;
    [SerializeField] Image frame;
    [SerializeField] TMP_Text timeText;
    [SerializeField] TMP_Text respawnText;

    float totalTime;
    float remainTime;

    public void Awake()
    {
        ToggleTimerActivation(false);
    }
     
    public IEnumerator SetRespawnTimer(float seconds)
    {
        totalTime = seconds;
        remainTime = seconds;
        timeText.text = Mathf.Floor(remainTime).ToString();
        fill.fillAmount = 1.0f;
        ToggleTimerActivation(true);

        while (remainTime > 0)
        {
            yield return null;
            remainTime = Mathf.Max(remainTime - Time.deltaTime, 0.0f);
            timeText.text = Mathf.Floor(remainTime).ToString();
            fill.fillAmount = remainTime / totalTime;
        }
        ToggleTimerActivation(false);
    }

    private void ToggleTimerActivation(bool value)
    {
        fill.enabled = value;
        background.enabled = value;
        frame.enabled = value;
        timeText.enabled = value;
        respawnText.enabled = value;
    }
}
