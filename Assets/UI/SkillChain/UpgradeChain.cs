using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class UpgradeChain : MonoBehaviour
{
    [SerializeField] List<SkillUpgrade> _upgradeEvents = new();
    [SerializeField] Button _priceTagButton;
    [SerializeField] TextMeshProUGUI _priceTagText;
    [Space(10)]
    bool _test = false;

    List<UpgradeButton> _buttons = new();
    int _index = 0;

    // 어댑터가 구독: 구매로 도달한 새 레벨(= 구매한 칸 인덱스)을 통지한다.
    // UpgradeChain은 스킬/스탯을 모른 채 "n단계에 도달했다"만 알린다.
    public event Action<int> Upgraded;

    // 유효한 단계의 골드 결제가 거절된 경우에만 통지한다.
    public event Action InsufficientGold;

    // 비용 정책: 원가 -> 최종가 변환. 어댑터가 할인 등을 주입하며, 기본은 무할인.
    // 표시와 결제가 모두 이 정책을 거치므로 두 값이 항상 일치한다.
    Func<int, int> _costPolicy = cost => cost;

    public void SetCostPolicy(Func<int, int> policy)
    {
        _costPolicy = policy ?? (cost => cost);
        RefreshPriceTag(); // 정책이 버튼 세팅보다 늦게 주입돼도 표시를 일치시킨다
    }

    int GetFinalCost(int cellIndex)
    {
        return _costPolicy(_upgradeEvents[cellIndex]._upgradeCost);
    }

    // 현재 구매 대상 칸(_index) 기준으로 가격표를 갱신한다. 남은 칸이 없으면 MAX 처리.
    public void RefreshPriceTag()
    {
        if (_upgradeEvents.Count > _index)
        {
            if (_priceTagText != null) _priceTagText.text = GetFinalCost(_index).ToString();
        }
        else
        {
            if (_priceTagText != null) _priceTagText.text = "MAX";
            if (_priceTagButton != null) _priceTagButton.interactable = false;
        }
    }

    public void Purchase()
    {
        if (_buttons.Count > _index) _buttons[_index].Purchase();
        else Upgrade();
    }

    public bool Upgrade()
    {
        //Dummy Warning
        if (_test) Debug.LogWarning("Variable [_test] set as True; Upgrade Cost Not Applied");

        //Implementation
        if (_upgradeEvents.Count <= _index)
        {
            Debug.LogError($"Upgrade Error: In chain {gameObject.name}, [Number of Buttons]is greater than [Available Upgrades].");
            return false;
        }
        
        if (_upgradeEvents.Count > _index && _upgradeEvents[_index].Purchase(_test, GetFinalCost(_index)))
        {
            //Purchase accepted
            int newLevel = _index; // 증가 전 인덱스 = 방금 구매한 칸 = 도달한 레벨

            //Apply to buttons' Activation
            //Reminder : There will be cases in which there are no buttons at all
            if (_buttons.Count > _index) _buttons[_index].Enable(false);
            if (_buttons.Count > ++_index) _buttons[_index].Enable(true);

            //Apply to price tag
            //Reminder : There will be cases in which there are no buttons
            RefreshPriceTag();

            Upgraded?.Invoke(newLevel);
            return true;
        }
        else
        {
            InsufficientGold?.Invoke();
            return false;
        }
    }

    //Used only by Bootstrapper
    public void SetButtons(List<UpgradeButton> buttons)
    {
        _buttons = buttons;
        RefreshPriceTag();
        _buttons[_index].Enable(true);
    }

    // 어댑터 전용: 플레이어의 현재 스킬 레벨(level)에 맞춰 체인 상태를 한 번에 동기화한다.
    // 칸 0..level은 소유(불 켜짐, 비활성), 칸 level+1이 다음 구매 대상.
    // 구매 로직/골드 차감/UnityEvent는 타지 않는 순수 시각 동기화다.
    // (SetButtons가 먼저 호출된 뒤 실행되어야 하며, 이전 상태를 전부 덮어쓴다.)
    public void InitializeToStep(int level)
    {
        if (_buttons == null || _buttons.Count == 0) return;

        int maxCell = _buttons.Count - 1;
        level = Mathf.Clamp(level, 0, maxCell);

        // 전체 리셋 후 재구성: 0..level 소유 처리
        for (int i = 0; i < _buttons.Count; i++)
        {
            _buttons[i].Enable(false);
            _buttons[i].SetLit(i <= level);
        }

        _index = level + 1; // 다음 구매 대상 칸

        if (_index < _buttons.Count)
            _buttons[_index].Enable(true);

        RefreshPriceTag();
    }
}
