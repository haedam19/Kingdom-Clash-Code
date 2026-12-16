using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary> 슬롯에 표시되는 가변 수치 묶음. 값 비교로 변경 감지에 사용된다. </summary>
public struct MercenarySpec : IEquatable<MercenarySpec>
{
    public float damage;
    public float health;
    public float price;
    public int displayCount;

    public bool Equals(MercenarySpec other)
    {
        return damage == other.damage
            && health == other.health
            && price == other.price
            && displayCount == other.displayCount;
    }
}

public class HireUnit_UnitSlot : MonoBehaviour
{
    public int MercenaryId { get; private set; }

    /// <summary> 구매 버튼 클릭 시 발화. 소유자(PUI_HireUnit)가 구독한다. </summary>
    public event Action OnPurchaseClicked;

    [Header("Image Component")]
    [SerializeField] Image unitImage;

    [Header("Text Components")]
    [SerializeField] TMP_Text unitNameTxt;
    [SerializeField] TMP_Text unitSpecTxt;
    [SerializeField] TMP_Text unitPriceTxt;

    // 직전에 표시한 스펙. 같은 값이면 텍스트 재생성(문자열 할당)을 건너뛰기 위한 캐시
    private MercenarySpec lastSpec;
    private bool hasSpec = false;

    /// <summary>
    /// 슬롯의 초기 상태를 세팅하는 데에 사용
    /// </summary>
    public void SetUnitSlot(int mercenaryId, string displayName, Sprite sprite, float spriteScale, MercenarySpec spec)
    {
        MercenaryId = mercenaryId;
        unitImage.sprite = sprite;
        unitImage.transform.localScale = new Vector3(spriteScale, spriteScale, spriteScale);
        unitNameTxt.text = displayName;
        ApplySpec(spec);
    }

    /// <summary>
    /// 글로벌 버프/할인으로 인한 수치 변경을 표시에 반영. 직전 표시값과 같으면 갱신을 건너뛴다.
    /// </summary>
    public void UpdateUnitSpec(MercenarySpec spec)
    {
        if (hasSpec && spec.Equals(lastSpec))
            return;
        ApplySpec(spec);
    }

    // 구매 버튼 onClick에서 호출됨 (프리팹 배선)
    public void PurchaseUnit()
    {
        OnPurchaseClicked?.Invoke();
    }

    void ApplySpec(MercenarySpec spec)
    {
        lastSpec = spec;
        hasSpec = true;
        unitSpecTxt.text = $"DMG : {(int)spec.damage}\nHP : {(int)spec.health}\nCount : {spec.displayCount}";
        unitPriceTxt.text = ((int)spec.price).ToString();
    }
}
