using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PUI_RelicSynthesis : UI_Popup
{
    public override bool PausesGame => true;

    Dictionary<int, Sprite> ManagerSpriteDictionary = null;

    #region UIComponents
    [SerializeField]
    Image[] SynthesisRelicImages = new Image[3];
    [SerializeField]
    Button[] SynthesisRelicButtons = new Button[3];

    [SerializeField]
    Image[] InventoryRelicImages = new Image[5];
    [SerializeField]
    Button[] InventoryRelicButtons = new Button[5];

    [SerializeField]
    Button SynthesisButton;

    [SerializeField]
    TextMeshProUGUI ExpectedSynthesisRank;
    #endregion

    List<int> SynthesisTargetRelics = new List<int>();
    bool[] InventorySelectedBools = new bool[5];


    private void Awake()
    {
        if (ManagerSpriteDictionary == null)
        {
            ManagerSpriteDictionary = Managers.relicManager.relicImageTable;
        }
        #region Button Initialize
        for (int i = 0; i< InventoryRelicButtons.Length; i++)
        {
            int index = i; //i를 쓰면 참조로 넘어감
            InventoryRelicButtons[i].onClick.AddListener(() => OnInventoryButtonClicked(index));
        }
        for(int i = 0; i< SynthesisRelicButtons.Length; i++)
        {
            int index = i;
            SynthesisRelicButtons[i].onClick.AddListener(() => OnSynthesisRelicButtonClicked(index));
        }
        SynthesisButton.onClick.AddListener(Synthesis);
        #endregion
        ClearSynthesisSelection();
    }
    
    void Start()
    {
        ClearSynthesisField();
        ClearSynthesisSelection();
        UpdateInventoryImages();
    }

    private void OnEnable()
    {
        ClearSynthesisField();
        ClearSynthesisSelection();
        UpdateInventoryImages();
    }


    void Update()
    {
        
    }
    private void ClearSynthesisField()
    {
        ClearSynthesisImage();
        SynthesisTargetRelics.Clear();
        ExpectedSynthesisRank.text = "합성 불가";
        ExpectedSynthesisRank.color = Color.gray;
    }
    private void ClearSynthesisImage()
    {
        foreach (var image in SynthesisRelicImages)
        {
            image.enabled = false;
        }
    }
    private void ClearSynthesisSelection()
    {
        for (int i = 0; i < InventorySelectedBools.Length; i++)
        {
            InventorySelectedBools[i] = false;
        }
    }
    private void UpdateInventoryImages()
    {
        for (int i = 0; i < InventoryRelicImages.Length; i++)
        {
            if (i < Managers.relicManager.EquippedRelics.Count)
            {
                InventoryRelicImages[i].sprite = ManagerSpriteDictionary[Managers.relicManager.EquippedRelics[i]];
            }
            else
            {
                InventoryRelicImages[i].sprite = ManagerSpriteDictionary[0];
            }
        }
        foreach (var button in InventoryRelicButtons)
        {
            button.image.color = Color.white;
        }
    }

    private void UpdateSynthesisField()
    {
        ClearSynthesisImage();
        for (int i = 0; i < SynthesisTargetRelics.Count; i++)
        {
            SynthesisRelicImages[i].sprite = ManagerSpriteDictionary[SynthesisTargetRelics[i]];
            SynthesisRelicImages[i].enabled = true;
        }
    }
    private void OnInventoryButtonClicked(int inventoryId)
    {
        if (inventoryId >= Managers.relicManager.EquippedRelics.Count || inventoryId < 0) //인벤토리 범위 밖일시 리턴
            return;
        if (InventorySelectedBools[inventoryId] == false) // 선택되지 않은 위치면.
        {
            if (SynthesisTargetRelics.Count >= 3) //합성창 꽉차있으면 리턴
                return;
            InventoryRelicButtons[inventoryId].image.color = Color.yellow;
            InventorySelectedBools[inventoryId] = true;
            SynthesisTargetRelics.Add(Managers.relicManager.EquippedRelics[inventoryId]);
            SynthesisTargetRelics.Sort();
            UpdateSynthesisField();
        }
        else
        {
            InventoryRelicButtons[inventoryId].image.color = Color.white;
            InventorySelectedBools[inventoryId] = false;
            SynthesisTargetRelics.Remove(Managers.relicManager.EquippedRelics[inventoryId]);
            SynthesisTargetRelics.Sort();
            UpdateSynthesisField();
        }
        if(SynthesisTargetRelics.Count <= 1)
        {
            UpdateExpectedSynthesisRank(-1);
            
        }
        else if(SynthesisTargetRelics.Count == 2)
        {
            int expectedRank = Managers.relicManager.GetExpectedRarityWhenSynthesisByRelicID(SynthesisTargetRelics[0], SynthesisTargetRelics[1]);
            UpdateExpectedSynthesisRank(expectedRank);
        }
        else if(SynthesisTargetRelics.Count == 3)
        {
            int expectedRank = Managers.relicManager.GetExpectedRarityWhenSynthesisByRelicID(SynthesisTargetRelics[0], SynthesisTargetRelics[1], SynthesisTargetRelics[2]);
            UpdateExpectedSynthesisRank(expectedRank);
        }
    }

    private void Synthesis()
    {
        if(SynthesisTargetRelics.Count == 2)
        {
            Managers.relicManager.RelicSynthesisByRelicId(SynthesisTargetRelics[0], SynthesisTargetRelics[1]);
        }
        else if (SynthesisTargetRelics.Count == 3)
        {
            Managers.relicManager.RelicSynthesisByRelicId(SynthesisTargetRelics[0], SynthesisTargetRelics[1], SynthesisTargetRelics[2]);
        }
        SynthesisTargetRelics.Clear();
        UpdateInventoryImages();
        ClearSynthesisField();
        for (int i = 0; i < InventorySelectedBools.Length; i++)
        {
            InventorySelectedBools[i] = false;
        }
    }

    private void UpdateExpectedSynthesisRank(int expectedRank)
    {
        if(expectedRank == -1)
        {
            ExpectedSynthesisRank.text = "합성 불가";
            ExpectedSynthesisRank.color = Color.gray;
        }
        else
        {
            switch (expectedRank)
            {
                case 0:
                    ExpectedSynthesisRank.text = "합성 불가";
                    ExpectedSynthesisRank.color = Color.gray;
                    break;
                case 1:
                    ExpectedSynthesisRank.text = "흔함";
                    ExpectedSynthesisRank.color = Color.white;
                    break;
                case 2:
                    ExpectedSynthesisRank.text = "드묾";
                    ExpectedSynthesisRank.color = Color.green;
                    break;
                case 3:
                    ExpectedSynthesisRank.text = "희귀";
                    ExpectedSynthesisRank.color = Color.cyan;
                    break;
                case 4:
                    ExpectedSynthesisRank.text = "유니크";
                    ExpectedSynthesisRank.color = Color.yellow;
                    break;
            }
        }
    }

    private void OnSynthesisRelicButtonClicked(int ButtonIndex)
    {
        //해당 버튼 찾아서 합성 해제
    }
}
