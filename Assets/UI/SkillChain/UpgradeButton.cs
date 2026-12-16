using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class UpgradeButton : MonoBehaviour
{
    [SerializeField] Button _iconButton;
    [SerializeField] Image _iconImage;
    [SerializeField] GameObject _lightUpImage;

    // internal values
    UpgradeChain _upgrades;
    Color _defaultDisabledColor;
    bool _capturedDefault;

    void Awake()
    {
        // 불 끈 상태로 되돌릴 때 쓸 원래 disabled 색을 보존.
        if (_iconButton != null)
        {
            _defaultDisabledColor = _iconButton.colors.disabledColor;
            _capturedDefault = true;
        }
    }

    public void Enable(bool isEnabled)
    {
        _iconButton.interactable = isEnabled;
    }

    // 칸의 "찍힘(소유)" 연출 on/off. 초기 동기화(어댑터)와 구매 연출에서 공용으로 사용.
    public void SetLit(bool lit)
    {
        if (_lightUpImage != null) _lightUpImage.SetActive(lit);
        if (_iconButton != null)
        {
            ColorBlock colors = _iconButton.colors;
            colors.disabledColor = lit ? Color.white
                : (_capturedDefault ? _defaultDisabledColor : colors.disabledColor);
            _iconButton.colors = colors;
        }
    }

    public void Purchase()
    {
        //Referenced by UI button
        if (_upgrades.Upgrade())
        {
            SetLit(true);
        }
    }

#nullable enable
    public void Bootstrap(UpgradeChain upgrades)
    {
        _upgrades = upgrades;
    }
}
