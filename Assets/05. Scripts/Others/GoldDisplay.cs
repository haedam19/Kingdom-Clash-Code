using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class GoldDisplay : MonoBehaviour
{
    [SerializeField] TMP_Text indicator;

    [Tooltip("잔액 텍스트 기본 색상")]
    [SerializeField] Color defaultColor;
    [Tooltip("보유 상한 도달시 잔액 텍스트 색상")]
    [SerializeField] Color maxColor;

    // Update is called once per frame
    void Update()
    {
        if (!Managers.goldManager) indicator.text = "-";
        else if (Managers.goldManager.freePurchaseMode) indicator.text = "Inf.";
        else
        {
            int balanceInt = (int)Managers.goldManager.Balance;
            int maxInt = (int)GoldManager.MaxGold;
            indicator.text = balanceInt.ToString("F0");
            indicator.color = balanceInt < maxInt ? defaultColor : maxColor;
        }
    }
}
