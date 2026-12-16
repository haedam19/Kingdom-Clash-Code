using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class MoneyDisplay : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI _text;

    void Update()
    {
        _text.text = Managers.goldManager.Balance.ToString();
    }
}
