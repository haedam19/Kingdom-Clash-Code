using TMPro;
using UnityEngine;

public class PUI_HireUnit : UI_Popup
{
    /// <summary> 용병 종류별 고정 표시 정보 (인스펙터에서 세팅) </summary>
    [System.Serializable]
    struct MercenaryViewInfo
    {
        public string displayName;
        public Sprite sprite;
        public float spriteScale;
    }

    private const int LaneCount = 2; // 수량 표기 = 레인당 소환 수 * 레인 수

    private MercenaryManager mercenaryManager = null;
    private GoldManager goldManager = null;

    [SerializeField] HireUnit_UnitSlot[] slots;
    [SerializeField] MercenaryViewInfo[] mercenaryViewInfos;

    [Header("Purchase Audio")]
    [SerializeField] private AudioClip mercenaryPurchaseSuccessSound;
    [SerializeField, Range(0f, 1f)] private float mercenaryPurchaseSuccessVolume = 1f;
    [SerializeField] private AudioClip insufficientGoldSound;
    [SerializeField, Range(0f, 1f)] private float insufficientGoldVolume = 1f;

    [SerializeField] private GameObject alertMsgBox;
    private const float alertMsgBoxTime = 1.5f; // Time to show the alert message box
    private float alertMsgBoxTimer = 0f;

    [SerializeField] float baseRerollPrice = 50f;
    private int finalRerollPrice;

    // 매 프레임 재계산되는 용병 종류별 표시 스펙 (RefreshSlotSpecs에서 갱신)
    private MercenarySpec[] specCache;

    // 직전에 표시한 값. 같은 값이면 텍스트 갱신(문자열 할당)을 건너뛰기 위한 캐시
    private int lastShownRerollPrice = int.MinValue;
    private int lastShownBalance = int.MinValue;

    int MercenaryTypeCount => mercenaryViewInfos.Length;

    [Header("UI Components")]
    [SerializeField] TMP_Text rerollBtnTxt;
    [SerializeField] TMP_Text balanceDisplayTxt;

    void Start()
    {
        if (mercenaryManager == null)
        {
            mercenaryManager = Managers.mercenaryManager;
        }
        if (goldManager == null)
        {
            goldManager = Managers.goldManager;
        }

        specCache = new MercenarySpec[MercenaryTypeCount];
        finalRerollPrice = CostPolicy.ApplyGlobalDiscount(baseRerollPrice);

        // 최초 오픈 시 각 슬롯을 1회 무료 롤 (Start는 최초 활성화 때 한 번만 실행되므로 재오픈 시엔 슬롯 유지)
        for (int i = 0; i < slots.Length; i++)
        {
            int slotIdx = i; // 클로저 캡처용 복사본
            slots[i].OnPurchaseClicked += () => PurchaseMercenary(slotIdx);
            RollSlot(i);
        }
    }

    private void Update()
    {
        RefreshRerollPrice();
        RefreshBalance();
        RefreshSlotSpecs();
        TickAlertTimer();
    }

    private void OnEnable()
    {
        alertMsgBox.SetActive(false);
        alertMsgBoxTimer = 0f; // Reset the timer when the popup is enabled
    }

    public void Reroll()
    {
        if (goldManager.Purchase(finalRerollPrice))
        {
            // 리롤 결과는 직전 조합과 무조건 달라야 하므로 리롤 전 조합을 기록해둔다
            int[] prevIds = new int[slots.Length];
            for (int i = 0; i < slots.Length; i++)
                prevIds[i] = slots[i].MercenaryId;

            for (int i = 0; i < slots.Length; i++)
                RollSlot(i);

            // 직전 조합과 완전히 같게 나오면 임의 슬롯 하나를 다른 용병으로 강제 변경
            bool sameAsPrev = true;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].MercenaryId != prevIds[i])
                {
                    sameAsPrev = false;
                    break;
                }
            }
            if (sameAsPrev)
            {
                int slotIdx = Random.Range(0, slots.Length);
                RollSlot(slotIdx, prevIds[slotIdx]);
            }
        }
        else
        {
            ShowAlert();
        }
    }

    void PurchaseMercenary(int slotIdx)
    {
        int mercenaryId = slots[slotIdx].MercenaryId;
        int price = mercenaryManager.GetMercenaryPrice(mercenaryId);

        if (goldManager.Purchase(price))
        {
            mercenaryManager.SpawnMercenary(mercenaryId, price);
            PlayPurchaseSound(mercenaryPurchaseSuccessSound, mercenaryPurchaseSuccessVolume);

            // 고용된 슬롯은 새로운 무작위 용병으로 즉시 재롤
            RollSlot(slotIdx);
        }
        else
        {
            ShowAlert();
        }
    }

    /// <summary> 지정 슬롯 하나를 새로운 무작위 용병으로 롤한다. (가격 지불 없음)
    /// excludedMercenaryId를 지정하면 해당 용병을 제외한 나머지 중에서 뽑는다.
    void RollSlot(int slotIdx, int excludedMercenaryId = -1)
    {
        int index;
        if (excludedMercenaryId < 0)
        {
            index = Random.Range(0, MercenaryTypeCount);
        }
        else
        {
            // 제외 대상을 건너뛰고 나머지 종류 중에서 균등 추출
            index = Random.Range(0, MercenaryTypeCount - 1);
            if (index >= excludedMercenaryId)
                index++;
        }

        MercenaryViewInfo viewInfo = mercenaryViewInfos[index];
        int countPerLane = mercenaryManager.GetMercenarySpawnCountPerLane();
        slots[slotIdx].SetUnitSlot(index,
            viewInfo.displayName,
            viewInfo.sprite,
            viewInfo.spriteScale,
            BuildSpec(index, countPerLane));
    }

    void RefreshRerollPrice()
    {
        finalRerollPrice = CostPolicy.ApplyGlobalDiscount(baseRerollPrice);

        if (finalRerollPrice != lastShownRerollPrice)
        {
            lastShownRerollPrice = finalRerollPrice;
            rerollBtnTxt.text = finalRerollPrice.ToString();
        }
    }

    void RefreshBalance()
    {
        int shownBalance = (int)goldManager.Balance;
        if (shownBalance != lastShownBalance)
        {
            lastShownBalance = shownBalance;
            balanceDisplayTxt.text = shownBalance.ToString();
        }
    }

    void RefreshSlotSpecs()
    {
        int countPerLane = mercenaryManager.GetMercenarySpawnCountPerLane();
        for (int i = 0; i < MercenaryTypeCount; i++)
            specCache[i] = BuildSpec(i, countPerLane);

        // 값이 실제로 바뀐 경우에만 슬롯이 텍스트를 갱신한다 (변경 감지는 슬롯 내부에서)
        for (int i = 0; i < slots.Length; i++)
            slots[i].UpdateUnitSpec(specCache[slots[i].MercenaryId]);
    }

    void TickAlertTimer()
    {
        alertMsgBoxTimer -= Time.deltaTime;
        if (alertMsgBoxTimer <= 0f)
        {
            alertMsgBox.SetActive(false);
        }
    }

    private void PlayPurchaseSound(AudioClip clip, float volume)
    {
        if (clip == null || AudioManager.Instance == null)
            return;

        AudioManager.Instance.Play(AudioChannel.UI, clip, volume: volume);
    }

    void ShowAlert()
    {
        PlayPurchaseSound(insufficientGoldSound, insufficientGoldVolume);

        alertMsgBox.SetActive(true);
        alertMsgBoxTimer = alertMsgBoxTime;
    }

    MercenarySpec BuildSpec(int mercenaryIndex, int countPerLane)
    {
        return new MercenarySpec
        {
            damage = mercenaryManager.GetMercenaryAttackDamage(mercenaryIndex),
            health = mercenaryManager.GetMercenaryMaxHealth(mercenaryIndex),
            price = mercenaryManager.GetMercenaryPrice(mercenaryIndex),
            displayCount = countPerLane * LaneCount,
        };
    }
}
