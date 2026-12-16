using BuffSystem;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Diagnostics;

#region Data Transfer Objects
/**
 * 렐릭 데이터 카탈로그 원본은 json 포맷으로 작성합니다.
 * json 역직렬화용 클래스를 그대로 사용하면 데이터 접근을 위해 여러 계층을 거쳐야 하므로
 * 아래 DTO용 클래스들은 json 파싱 때 임시 객체로만 사용하고,
 * RelicManager에서는 각 데이터를 필드로 저장해 수평화합니다.
 */

[System.Serializable]
class RelicDataBaseDTO
{
    public int CommonEnd, UncommonEnd, RareEnd, UniqueEnd;
    public List<int> RelicRarityWeight;
    public List<int> SynthesisSourceValue;
    public List<int> SynthesisOutputThresholds;
    public List<RelicDataDTO> Relics;
}

[System.Serializable]
class RelicDataDTO
{
    public int id;
    public string category;
    public string name;
    public string description;
    public List<RelicBuffDTO> buffs;
}

[System.Serializable]
public class RelicBuffDTO
{
    public string buffType;
    public string buffTarget;
    public string buffCategory;
    public string buffStat;
    public string buffOperation;
    public float value;
    public float duration;
}
#endregion

public class RelicManager : MonoBehaviour
{
    public enum RelicRarity { None = 0, Common = 1, Uncommon = 2, Rare = 3, Unique = 4 }

    private const int EquippedRelicSlotCount = 5;
    private const float RelicNotifyVisibleSeconds = 3.5f;
    private static readonly Dictionary<RelicRarity, Color> RarityColors = new Dictionary<RelicRarity, Color>
    {
        { RelicRarity.Common, new Color32(95, 93, 114, 255) },
        { RelicRarity.Uncommon, new Color32(201, 94, 115, 255) },
        { RelicRarity.Rare, new Color32(232, 198, 77, 255) },
        { RelicRarity.Unique, new Color32(131, 84, 178, 255) }
    };

    public static Color GetRarityColor(RelicRarity rarity)
    {
        return RarityColors.TryGetValue(rarity, out Color color) ? color : Color.white;
    }

    // Metadata
    private int[] relicLastIds;
    private int[] relicRarityWeight;
    private int[] synthesisSourceValue;
    private int[] synthesisTargetValue;

    // Data Tables
    public Dictionary<int, Relic> relicDataTable = null;
    public Dictionary<int, Sprite> relicImageTable = null;

    // Player Belonged Relic Data Fields
    private readonly int?[] equippedRelicSlots = new int?[EquippedRelicSlotCount];
    private readonly Dictionary<int, int> storedRelics = new Dictionary<int, int>();
    private IReadOnlyList<int?> equippedRelicSlotsView;
    private IReadOnlyDictionary<int, int> storedRelicsView;

    // Other Fields
    private readonly List<GlobalBuffSourceHandle> activeGlobalRelicBuffs = new List<GlobalBuffSourceHandle>();
    private readonly List<BuffInstanceHandle> activeLogicRelicBuffs = new List<BuffInstanceHandle>();
    private NotifyGroup relicNotifyGroup;
    
    // Properties
    public int EquippedRelicCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < equippedRelicSlots.Length; i++)
            {
                if (equippedRelicSlots[i].HasValue)
                    count++;
            }

            return count;
        }
    }

    public IReadOnlyList<int?> EquippedRelicSlots => equippedRelicSlotsView;
    public IReadOnlyDictionary<int, int> StoredRelics => storedRelicsView;
    public RelicDropHistory DropHistory { get; private set; }
    public RelicSynthesisSystem Synthesis { get; private set; }

    // 새 UI 전환 전까지 기존 UI의 읽기 참조를 유지하기 위한 임시 호환 프로퍼티입니다.
    public List<int> EquippedRelics => GetEquippedRelicIds();

    private void Awake()
    {
        if (relicDataTable == null)
            relicDataTable = new Dictionary<int, Relic>();
        if (relicImageTable == null)
            relicImageTable = new Dictionary<int, Sprite>();

        LoadRelicData();
        LoadImageData();
        ValidateRelicDataIntegrity();
        relicNotifyGroup = FindObjectOfType<NotifyGroup>();
        equippedRelicSlotsView = System.Array.AsReadOnly(equippedRelicSlots);
        storedRelicsView = new ReadOnlyDictionary<int, int>(storedRelics);
        DropHistory = new RelicDropHistory();
        Synthesis = new RelicSynthesisSystem(
            new SynthesisInventoryGateway(this),
            synthesisSourceValue,
            synthesisTargetValue);
    }

    void OnDisable()
    {
        ClearRelicBuffs();
    }

    #region Data Loader Methods (private)
    private void LoadRelicData()
    {
        TextAsset loadedJson = Resources.Load<TextAsset>("Json/Relics");
        if (loadedJson == null)
        {
            Debug.LogWarning("[RelicManager] Failed to load Relics.json.");
            return;
        }

        RelicDataBaseDTO loadedData = JsonUtility.FromJson<RelicDataBaseDTO>(loadedJson.text);
        if (loadedData == null)
        {
            Debug.LogWarning("[RelicManager] Failed to parse Relics.json.");
            return;
        }

        InitRuntimeMetaData(loadedData);
        InitRelicDataTable(loadedData);
    }

    private void InitRuntimeMetaData(RelicDataBaseDTO loadedData)
    {
        relicLastIds = new int[]
        {
            loadedData.CommonEnd,
            loadedData.UncommonEnd,
            loadedData.RareEnd,
            loadedData.UniqueEnd
        };

        relicRarityWeight = loadedData.RelicRarityWeight != null
            ? loadedData.RelicRarityWeight.ToArray()
            : null;
        synthesisSourceValue = loadedData.SynthesisSourceValue != null
            ? loadedData.SynthesisSourceValue.ToArray()
            : null;
        synthesisTargetValue = loadedData.SynthesisOutputThresholds != null
            ? loadedData.SynthesisOutputThresholds.ToArray()
            : null;
    }

    private void InitRelicDataTable(RelicDataBaseDTO loadedData)
    {
        relicDataTable.Clear();
        if (loadedData == null || loadedData.Relics == null)
            return;

        HashSet<int> duplicateGuard = new HashSet<int>();
        foreach (RelicDataDTO relic in loadedData.Relics)
        {
            if (relic == null)
                continue;

            if (!duplicateGuard.Add(relic.id))
            {
                Debug.LogWarning($"[RelicManager] Duplicate relic id skipped: {relic.id}");
                continue;
            }

            Relic runtimeRelic = new Relic(relic.id, relic.category, relic.name, relic.description, relic.buffs);
            relicDataTable[relic.id] = runtimeRelic;
        }
    }

    private void LoadImageData()
    {
        relicImageTable.Clear();
        Sprite defaultIcon = Resources.Load<Sprite>("Sprites/RelicIcon/0");

        foreach (int id in relicDataTable.Keys)
        {
            Sprite relicIcon = Resources.Load<Sprite>($"Sprites/RelicIcon/{id}");
            if (relicIcon != null)
            {
                relicImageTable[id] = relicIcon;
                continue;
            }

            relicImageTable[id] = defaultIcon;
            Debug.LogWarning($"[RelicManager] Relic icon missing for id={id}. Fallback icon used.");
        }

        if (!relicImageTable.ContainsKey(0))
            relicImageTable[0] = defaultIcon;
    }


    /// <summary> 렐릭 데이터의 무결성을 검증합니다. 실패하면 강제로 크래시를 발생시킵니다. </summary>
    private void ValidateRelicDataIntegrity()
    {
        bool valid = true;

        // 1. RelicRarityWeight 검증: 4개 항목 존재
        if (relicRarityWeight == null || relicRarityWeight.Length != 4)
        {
            int count = relicRarityWeight == null ? 0 : relicRarityWeight.Length;
            Debug.LogError($"[RelicManager] RelicRarityWeight should have exactly 4 entries for rarities 1-4. Current count: {count}");
            valid = false;
        }

        // 2. SynthesisSourceValue 검증: 4개 항목 존재, 오름차순 정렬, 중복값 없음
        if (synthesisSourceValue == null || synthesisSourceValue.Length != 4)
        {
            int count = synthesisSourceValue == null ? 0 : synthesisSourceValue.Length;
            Debug.LogError($"[RelicManager] SynthesisSourceValue should have exactly 4 entries for rarities 1-4. Current count: {count}");
            valid = false;
        }
        else
        {
            for (int i = 0; i < 3; i++)
            {
                if (synthesisSourceValue[i] >= synthesisSourceValue[i + 1])
                {
                    Debug.LogError($"[RelicManager] SynthesisSourceValue must be sorted in ascending order and not contain deplicated values.");
                    valid = false;
                    break;
                }
            }
        }

        // 3. SynthesisOutputThresholds 검증: 4개 항목 존재, 0번 인덱스의 값은 0, 오름차순 정렬, 중복값 없음
        if (synthesisTargetValue == null || synthesisTargetValue.Length != 4)
        {
            int count = synthesisTargetValue == null ? 0 : synthesisTargetValue.Length;
            Debug.LogError($"[RelicManager] SynthesisOutputThresholds should have exactly 4 entries for rarities 1-4. Current count: {count}");
            valid = false;
        }
        else
        {
            if (synthesisTargetValue[0] != 0)
            {
                Debug.LogError($"[RelicManager] SynthesisOutputThresholds[0] should be 0. Current value: {synthesisTargetValue[0]}");
                valid = false;
            }

            for (int i = 0; i < 3; i++)
            {
                if (synthesisTargetValue[i] >= synthesisTargetValue[i + 1])
                {
                    Debug.LogError("[RelicManager] SynthesisOutputThresholds must be sorted in ascending order and not contain deplicated values.");
                    valid = false;
                    break;
                }
            }
        }

        // 4. RelicDictionary 검증: [1001, CommonEnd], [2001, UncommonEnd], [3001, RareEnd], [4001, UniqueEnd] 4개의 구간에 모든 id가 존재하는지
        if (relicDataTable == null)
        {
            Debug.LogError("[RelicManager] RelicDictionary is null.");
            valid = false;
        }
        else if (relicLastIds == null || relicLastIds.Length != 4)
        {
            int count = relicLastIds == null ? 0 : relicLastIds.Length;
            Debug.LogError($"[RelicManager] Relic last id metadata should have exactly 4 entries. Current count: {count}");
            valid = false;
        }
        else
        {
            int[] starts = { 1001, 2001, 3001, 4001 };
            string[] labels = { "Common", "Uncommon", "Rare", "Unique" };

            for (int rangeIndex = 0; rangeIndex < starts.Length; rangeIndex++)
            {
                int start = starts[rangeIndex];
                int end = relicLastIds[rangeIndex];
                string label = labels[rangeIndex];

                if (end < start)
                {
                    Debug.LogError($"[RelicManager] Invalid {label} range. start={start}, end={end}");
                    valid = false;
                    continue;
                }

                List<int> missingIds = new List<int>();
                for (int id = start; id <= end; id++)
                {
                    if (!relicDataTable.ContainsKey(id))
                        missingIds.Add(id);
                }

                if (missingIds.Count > 0)
                {
                    Debug.LogError($"[RelicManager] Missing relic ids in {label} range [{start}, {end}]: {string.Join(", ", missingIds)}");
                    valid = false;
                }
            }
        }

        if (!valid)
        {
            Debug.LogError("[RelicManager] Relic data integrity validation failed. Crash program.");
            Utils.ForceCrash(ForcedCrashCategory.FatalError);
        }

    }
    #endregion

    // ================================================================
    // Public Methods
    // ================================================================

    public bool TryAcquireRelic(int relicId)
    {
        if (!IsValidRelicId(relicId))
        {
            Debug.LogWarning($"[RelicManager] Invalid relic id: {relicId}");
            return false;
        }

        int targetSlotIndex = FindLowestAvailableSlot(relicId);
        if (targetSlotIndex >= 0)
        {
            equippedRelicSlots[targetSlotIndex] = relicId;
            UpdateRelicToGame();
            RelicEvents.RaiseEquipmentChanged(new RelicEvents.EquipmentChange
            {
                SlotIndex = targetSlotIndex,
                PreviousRelicId = null,
                CurrentRelicId = relicId
            });
        }
        else
        {
            RelicEvents.StorageChange storageChange = AddToStorage(relicId);
            RelicEvents.RaiseStorageChanged(storageChange);
        }

        RelicEvents.RaiseRelicAcquired(relicId);
        if (relicNotifyGroup != null)
        {
            Relic relic = relicDataTable[relicId];
            relicImageTable.TryGetValue(relicId, out Sprite icon);
            string colorHex = UnityEngine.ColorUtility.ToHtmlStringRGB(GetRarityColor(relic.rarity));
            string notifyText = $"<color=#{colorHex}><b>{relic.name}</b></color>\n<color=#FFFFFF>{relic.description}</color>";
            relicNotifyGroup.EntryNotify(icon, notifyText, RelicNotifyVisibleSeconds);
        }
        return true;
    }

    public bool CanEquipRelic(int relicId, int targetSlotIndex)
    {
        if (!IsValidRelicId(relicId) || !IsValidEquipmentSlotIndex(targetSlotIndex))
            return false;

        if (equippedRelicSlots[targetSlotIndex].HasValue)
            return false;

        return !IsRelicEquipped(relicId);
    }

    public bool TryEquipFromStorage(int relicId, int targetSlotIndex)
    {
        if (!CanEquipRelic(relicId, targetSlotIndex))
            return false;

        if (!TryTakeFromStorage(relicId, out RelicEvents.StorageChange storageChange))
            return false;

        equippedRelicSlots[targetSlotIndex] = relicId;
        UpdateRelicToGame();

        RelicEvents.RaiseStorageChanged(storageChange);
        RelicEvents.RaiseEquipmentChanged(new RelicEvents.EquipmentChange
        {
            SlotIndex = targetSlotIndex,
            PreviousRelicId = null,
            CurrentRelicId = relicId
        });
        return true;
    }

    /// <summary>보관함 렐릭으로 지정 슬롯을 교체하고 최종 상태만 알립니다.</summary>
    public bool TryReplaceEquippedFromStorage(int relicId, int slotIndex)
    {
        if (!IsValidRelicId(relicId) || !IsValidEquipmentSlotIndex(slotIndex)
            || GetStoredRelicQuantity(relicId) <= 0)
            return false;

        int? previousId = equippedRelicSlots[slotIndex];
        if (!previousId.HasValue)
            return TryEquipFromStorage(relicId, slotIndex);
        if (previousId.Value == relicId)
            return true;
        if (IsRelicEquipped(relicId))
            return false;

        if (!TryTakeFromStorage(relicId, out RelicEvents.StorageChange taken))
            return false;
        RelicEvents.StorageChange returned = AddToStorage(previousId.Value);
        equippedRelicSlots[slotIndex] = relicId;
        UpdateRelicToGame();
        RelicEvents.RaiseStorageChanged(taken);
        RelicEvents.RaiseStorageChanged(returned);
        RelicEvents.RaiseEquipmentChanged(new RelicEvents.EquipmentChange
        {
            SlotIndex = slotIndex,
            PreviousRelicId = previousId,
            CurrentRelicId = relicId
        });
        return true;
    }

    public bool TryUnequipToStorage(int slotIndex)
    {
        if (!IsValidEquipmentSlotIndex(slotIndex) || !equippedRelicSlots[slotIndex].HasValue)
            return false;

        int relicId = equippedRelicSlots[slotIndex].Value;
        equippedRelicSlots[slotIndex] = null;
        RelicEvents.StorageChange storageChange = AddToStorage(relicId);
        UpdateRelicToGame();

        RelicEvents.RaiseStorageChanged(storageChange);
        RelicEvents.RaiseEquipmentChanged(new RelicEvents.EquipmentChange
        {
            SlotIndex = slotIndex,
            PreviousRelicId = relicId,
            CurrentRelicId = null
        });
        return true;
    }

    public int? GetEquippedRelicId(int slotIndex)
    {
        return IsValidEquipmentSlotIndex(slotIndex) ? equippedRelicSlots[slotIndex] : null;
    }

    public List<int> GetEquippedRelicIds()
    {
        List<int> relicIds = new List<int>(EquippedRelicSlotCount);
        for (int i = 0; i < equippedRelicSlots.Length; i++)
        {
            if (equippedRelicSlots[i].HasValue)
                relicIds.Add(equippedRelicSlots[i].Value);
        }

        return relicIds;
    }

    public int GetStoredRelicQuantity(int relicId)
    {
        return storedRelics.TryGetValue(relicId, out int quantity) ? quantity : 0;
    }

    public float GetAverageRarityOfInventory()
    {
        List<int> relicIds = GetEquippedRelicIds();
        if (relicIds.Count == 0)
            return 0f;

        int totalRarity = 0;
        for (int i = 0; i < relicIds.Count; i++)
            totalRarity += relicIds[i] / 1000;

        return (float)totalRarity / relicIds.Count;
    }

    public int GetMaxRarityOfInventory()
    {
        int maxRarity = 0;
        for (int i = 0; i < equippedRelicSlots.Length; i++)
        {
            if (!equippedRelicSlots[i].HasValue)
                continue;

            int rarity = equippedRelicSlots[i].Value / 1000;
            if (rarity > maxRarity)
                maxRarity = rarity;
        }

        return maxRarity;
    }

    // ================================================================
    // Private Methods
    // ================================================================

    private bool IsRelicOwned(int relicId)
    {
        if (IsRelicEquipped(relicId) || GetStoredRelicQuantity(relicId) > 0)
            return true;

        return Synthesis != null
            && (Synthesis.ContainsMaterial(relicId) || Synthesis.PendingResultRelicId == relicId);
    }

    private bool IsValidRelicId(int relicId)
    {
        return relicDataTable != null && relicDataTable.ContainsKey(relicId);
    }

    private int FindLowestAvailableSlot(int relicId)
    {
        if (IsRelicEquipped(relicId))
            return -1;

        for (int i = 0; i < equippedRelicSlots.Length; i++)
        {
            if (!equippedRelicSlots[i].HasValue)
                return i;
        }

        return -1;
    }

    private int FindEquippedSlot(int relicId)
    {
        for (int i = 0; i < equippedRelicSlots.Length; i++)
        {
            if (equippedRelicSlots[i] == relicId)
                return i;
        }

        return -1;
    }

    private bool IsRelicEquipped(int relicId)
    {
        return FindEquippedSlot(relicId) >= 0;
    }

    private static bool IsValidEquipmentSlotIndex(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < EquippedRelicSlotCount;
    }

    private RelicEvents.StorageChange AddToStorage(int relicId)
    {
        int previousQuantity = GetStoredRelicQuantity(relicId);
        int currentQuantity = previousQuantity + 1;
        storedRelics[relicId] = currentQuantity;
        return new RelicEvents.StorageChange
        {
            RelicId = relicId,
            PreviousQuantity = previousQuantity,
            CurrentQuantity = currentQuantity
        };
    }

    private bool TryTakeFromStorage(int relicId, out RelicEvents.StorageChange change)
    {
        int previousQuantity = GetStoredRelicQuantity(relicId);
        if (previousQuantity <= 0)
        {
            change = default;
            return false;
        }

        int currentQuantity = previousQuantity - 1;
        if (currentQuantity == 0)
            storedRelics.Remove(relicId);
        else
            storedRelics[relicId] = currentQuantity;

        change = new RelicEvents.StorageChange
        {
            RelicId = relicId,
            PreviousQuantity = previousQuantity,
            CurrentQuantity = currentQuantity
        };
        return true;
    }

    private void ReturnToStorage(int relicId)
    {
        RelicEvents.RaiseStorageChanged(AddToStorage(relicId));
    }

    private void ReturnAllToStorage(IReadOnlyList<int> relicIds)
    {
        if (relicIds == null || relicIds.Count == 0)
            return;

        List<RelicEvents.StorageChange> changes = new List<RelicEvents.StorageChange>(relicIds.Count);
        for (int i = 0; i < relicIds.Count; i++)
        {
            if (IsValidRelicId(relicIds[i]))
                changes.Add(AddToStorage(relicIds[i]));
        }

        // 전체 수량 복구가 완료된 뒤 렐릭별 변경 이벤트를 순서대로 발행합니다.
        for (int i = 0; i < changes.Count; i++)
            RelicEvents.RaiseStorageChanged(changes[i]);
    }

    private bool TryTakeFromStorageForSynthesis(int relicId)
    {
        if (!TryTakeFromStorage(relicId, out RelicEvents.StorageChange change))
            return false;

        RelicEvents.RaiseStorageChanged(change);
        return true;
    }

    private bool TryExchangeStoredRelic(int incomingId, int returnedId)
    {
        if (!IsValidRelicId(incomingId) || !IsValidRelicId(returnedId)
            || GetStoredRelicQuantity(incomingId) <= 0)
            return false;
        if (incomingId == returnedId)
            return true;
        if (!TryTakeFromStorage(incomingId, out RelicEvents.StorageChange taken))
            return false;
        RelicEvents.StorageChange returned = AddToStorage(returnedId);
        RelicEvents.RaiseStorageChanged(taken);
        RelicEvents.RaiseStorageChanged(returned);
        return true;
    }

    private sealed class SynthesisInventoryGateway : IRelicSynthesisInventory
    {
        private readonly RelicManager manager;

        public SynthesisInventoryGateway(RelicManager manager)
        {
            this.manager = manager;
        }

        public bool IsValidRelicId(int relicId) => manager.IsValidRelicId(relicId);

        public bool TryTakeFromStorage(int relicId) => manager.TryTakeFromStorageForSynthesis(relicId);
        public bool TryExchangeStoredRelic(int incomingId, int returnedId)
            => manager.TryExchangeStoredRelic(incomingId, returnedId);

        public void ReturnToStorage(int relicId) => manager.ReturnToStorage(relicId);

        public void ReturnAllToStorage(IReadOnlyList<int> relicIds) => manager.ReturnAllToStorage(relicIds);

        public bool TrySelectSynthesisResultIdAtLeast(int minimumRarity, out int relicId)
            => manager.TrySelectSynthesisResultIdAtLeast(minimumRarity, out relicId);

        public bool TryAcquireRelic(int relicId) => manager.TryAcquireRelic(relicId);
    }

    private void UpdateRelicToGame()
    {
        ClearRelicBuffs();
        ApplyRelicBuffs();
    }

    private void ApplyRelicBuffs()
    {
        if (Managers.buffManager == null)
            return;

        for (int slotIndex = 0; slotIndex < equippedRelicSlots.Length; slotIndex++)
        {
            if (!equippedRelicSlots[slotIndex].HasValue)
                continue;

            int relicId = equippedRelicSlots[slotIndex].Value;
            if (!relicDataTable.TryGetValue(relicId, out Relic relic))
            {
                Debug.LogWarning($"[RelicManager] Relic id not found during apply: {relicId}");
                continue;
            }

            if (relic.buffs == null)
                continue;

            foreach (BuffDescriptor descriptor in relic.buffs)
                TryApplyDescriptor(relic, descriptor);
        }
    }

    private void TryApplyDescriptor(Relic relic, BuffDescriptor descriptor)
    {
        if (Managers.buffManager == null)
            return;

        switch (descriptor.buffType)
        {
            case BuffType.Global:
            {
                GlobalBuffSourceHandle handle = Managers.buffManager.ApplyGlobalBuff(descriptor);
                if (handle.IsValid)
                    activeGlobalRelicBuffs.Add(handle);
                else
                    Debug.LogWarning($"[RelicManager] Failed to apply Global buff. relicId={relic.id}, stat={descriptor.buffStat}");
                break;
            }
            case BuffType.LogicDriven:
            {
                List<BuffController> targets = CollectControllersForTarget(descriptor.buffTarget);
                for (int i = 0; i < targets.Count; i++)
                {
                    BuffInstanceHandle handle = Managers.buffManager.ApplyLogicDrivenBuff(descriptor, targets[i]);
                    if (handle.IsValid)
                        activeLogicRelicBuffs.Add(handle);
                }
                break;
            }
            case BuffType.TimeDriven:
            {
                Debug.LogWarning($"[RelicManager] TimeDriven relic buff applied as one-shot. relicId={relic.id}, stat={descriptor.buffStat}");
                List<BuffController> targets = CollectControllersForTarget(descriptor.buffTarget);
                for (int i = 0; i < targets.Count; i++)
                    Managers.buffManager.ApplyTimeDrivenBuff(descriptor, targets[i]);
                break;
            }
            default:
                Debug.LogWarning($"[RelicManager] Unsupported buff type. relicId={relic.id}, buffType={descriptor.buffType}");
                break;
        }
    }

    private void ClearRelicBuffs()
    {
        if (Managers.buffManager != null)
        {
            for (int i = 0; i < activeGlobalRelicBuffs.Count; i++)
            {
                GlobalBuffSourceHandle handle = activeGlobalRelicBuffs[i];
                if (handle.IsValid)
                    Managers.buffManager.RemoveGlobalBuff(handle);
            }

            for (int i = 0; i < activeLogicRelicBuffs.Count; i++)
            {
                BuffInstanceHandle handle = activeLogicRelicBuffs[i];
                if (handle.IsValid)
                    Managers.buffManager.RemoveLogicDrivenBuff(handle);
            }
        }

        activeGlobalRelicBuffs.Clear();
        activeLogicRelicBuffs.Clear();
    }

    private List<BuffController> CollectControllersForTarget(BuffTarget target)
    {
        List<BuffController> result = new List<BuffController>();
        HashSet<BuffController> dedupe = new HashSet<BuffController>();

        UnitDirectory directory = UnitDirectory.Instance;
        if (directory != null)
        {
            foreach (UnitController unit in directory.AliveUnits)
            {
                if (unit == null || !IsTargetMatched(target, unit))
                    continue;

                BuffController controller = ResolveBuffController(unit);
                if (controller != null && dedupe.Add(controller))
                    result.Add(controller);
            }
        }

        if (target == BuffTarget.Player && Managers.Instance != null && Managers.Instance.PlayerCtrl != null)
        {
            BuffController controller = ResolveBuffController(Managers.Instance.PlayerCtrl);
            if (controller != null && dedupe.Add(controller))
                result.Add(controller);
        }

        return result;
    }

    // ================================================================
    // Private Static Utils
    // ================================================================

    /// <summary> 렐릭 id에서 추출한 rarity 값은 1-based, 렐릭 rarity별 데이터를 담은 컨테이너는 0-based이므로 이 차이를 보정하기 위한 유틸 메소드 </summary>
    private static int GetRarityIndex(int rarity) => rarity - 1;

    static bool IsTargetMatched(BuffTarget target, UnitController unit)
    {
        switch (target)
        {
            case BuffTarget.Player:
                return unit.type == UnitController.UnitType.Player;
            case BuffTarget.Mercenary:
                return unit.type == UnitController.UnitType.Mercenery;
            case BuffTarget.Turret:
                return unit.type == UnitController.UnitType.Turret;
            case BuffTarget.Nexus:
                return unit.type == UnitController.UnitType.Nexus;
            case BuffTarget.Enemy:
                return unit.type == UnitController.UnitType.Enemy;
            case BuffTarget.Minion:
                return unit.type == UnitController.UnitType.Minion;
            case BuffTarget.Boss:
                return unit.type == UnitController.UnitType.Boss || unit.type == UnitController.UnitType.MiniBoss;
            case BuffTarget.Building:
                return unit.type == UnitController.UnitType.Turret || unit.type == UnitController.UnitType.Nexus;
            default:
                return false;
        }
    }

    static BuffController ResolveBuffController(UnitController unit)
    {
        if (unit == null)
            return null;

        BuffController controller = unit.GetComponent<BuffController>();
        if (controller != null)
            return controller;

        return unit.gameObject.AddComponent<BuffController>();
    }

    #region RelicSelection
    public bool TrySelectWorldDropRelicId(int rarity, out int relicId)
    {
        HashSet<int> recentlyDroppedIds = DropHistory != null
            ? new HashSet<int>(DropHistory.GetRecentlyDroppedRelicsOfRarity(rarity))
            : new HashSet<int>();

        return TrySelectRandomRelicId(
            rarity,
            id => !IsRelicOwned(id) && !recentlyDroppedIds.Contains(id),
            out relicId);
    }

    public bool TrySelectWorldDropRelicIdAtLeast(int minimumRarity, out int relicId)
    {
        relicId = 0;
        return TrySelectRarityAtLeast(minimumRarity, out int selectedRarity)
            && TrySelectWorldDropRelicId(selectedRarity, out relicId);
    }

    public bool TrySelectSynthesisResultIdAtLeast(int minimumRarity, out int relicId)
    {
        relicId = 0;
        return TrySelectRarityAtLeast(minimumRarity, out int selectedRarity)
            && TrySelectRandomRelicId(selectedRarity, id => !IsRelicOwned(id), out relicId);
    }

    private bool TrySelectRandomRelicId(
        int rarity,
        System.Predicate<int> preferredCandidatePredicate,
        out int relicId)
    {
        relicId = 0;
        if (!IsValidRarity(rarity) || relicDataTable == null)
            return false;

        List<int> allCandidates = new List<int>();
        List<int> preferredCandidates = new List<int>();
        foreach (int candidateId in relicDataTable.Keys)
        {
            if ((candidateId / 1000) != rarity)
                continue;

            allCandidates.Add(candidateId);
            if (preferredCandidatePredicate != null && preferredCandidatePredicate(candidateId))
                preferredCandidates.Add(candidateId);
        }

        allCandidates.Sort();
        preferredCandidates.Sort();
        List<int> selectionPool = preferredCandidates.Count > 0 ? preferredCandidates : allCandidates;
        if (selectionPool.Count == 0)
            return false;

        relicId = selectionPool[Random.Range(0, selectionPool.Count)];
        return true;
    }

    private bool TrySelectRarityAtLeast(int minimumRarity, out int selectedRarity)
    {
        selectedRarity = 0;
        if (!IsValidRarity(minimumRarity)
            || relicRarityWeight == null
            || relicRarityWeight.Length < (int)RelicRarity.Unique)
        {
            return false;
        }

        int totalWeight = 0;
        for (int rarity = minimumRarity; rarity <= (int)RelicRarity.Unique; rarity++)
            totalWeight += System.Math.Max(0, relicRarityWeight[GetRarityIndex(rarity)]);

        if (totalWeight <= 0)
            return false;

        int randomValue = Random.Range(0, totalWeight);
        int cumulativeWeight = 0;
        for (int rarity = minimumRarity; rarity <= (int)RelicRarity.Unique; rarity++)
        {
            cumulativeWeight += System.Math.Max(0, relicRarityWeight[GetRarityIndex(rarity)]);
            if (randomValue < cumulativeWeight)
            {
                selectedRarity = rarity;
                return true;
            }
        }

        return false;
    }

    private static bool IsValidRarity(int rarity)
    {
        return rarity >= (int)RelicRarity.Common && rarity <= (int)RelicRarity.Unique;
    }
    #endregion

    #region LegacyCompatibility
    public int GetRandomRelicIDRarityOf(int rarity)
    {
        return TrySelectWorldDropRelicId(rarity, out int relicId) ? relicId : 0;
    }

    public int GetRandomRelicIDRarityOver(int rarity)
    {
        return TrySelectWorldDropRelicIdAtLeast(rarity, out int relicId) ? relicId : 0;
    }

    public void AddRandomRelicToInventoryRarityOver(int rarity)
    {
        if (TrySelectSynthesisResultIdAtLeast(rarity, out int relicId))
            TryAcquireRelic(relicId);
    }

    public void RelicSynthesis(int inventoryIndex1, int inventoryIndex2)
    {
        List<int> relicIds = GetEquippedRelicIds();
        if (!TryGetRelicIdsByIndices(relicIds, new[] { inventoryIndex1, inventoryIndex2 }, out List<int> selectedRelicIds))
            return;

        TryLegacySynthesis(selectedRelicIds);
    }

    public void RelicSynthesis(int inventoryIndex1, int inventoryIndex2, int inventoryIndex3)
    {
        List<int> relicIds = GetEquippedRelicIds();
        if (!TryGetRelicIdsByIndices(
                relicIds,
                new[] { inventoryIndex1, inventoryIndex2, inventoryIndex3 },
                out List<int> selectedRelicIds))
        {
            return;
        }

        TryLegacySynthesis(selectedRelicIds);
    }

    public void RelicSynthesisByRelicId(int relicId1, int relicId2)
    {
        TryLegacySynthesis(new[] { relicId1, relicId2 });
    }

    public void RelicSynthesisByRelicId(int relicId1, int relicId2, int relicId3)
    {
        TryLegacySynthesis(new[] { relicId1, relicId2, relicId3 });
    }

    public int GetExpectedRarityWhenSynthesisByInventoryID(int inventoryIndex1, int inventoryIndex2)
    {
        List<int> relicIds = GetEquippedRelicIds();
        if (!TryGetRelicIdsByIndices(relicIds, new[] { inventoryIndex1, inventoryIndex2 }, out List<int> selectedRelicIds))
            return 0;

        return Synthesis.CalculateExpectedRarity(selectedRelicIds[0], selectedRelicIds[1]);
    }

    public int GetExpectedRarityWhenSynthesisByInventoryID(int inventoryIndex1, int inventoryIndex2, int inventoryIndex3)
    {
        List<int> relicIds = GetEquippedRelicIds();
        if (!TryGetRelicIdsByIndices(
                relicIds,
                new[] { inventoryIndex1, inventoryIndex2, inventoryIndex3 },
                out List<int> selectedRelicIds))
        {
            return 0;
        }

        return Synthesis.CalculateExpectedRarity(
            selectedRelicIds[0],
            selectedRelicIds[1],
            selectedRelicIds[2]);
    }

    public int GetExpectedRarityWhenSynthesisByRelicID(int relicId1, int relicId2)
    {
        return Synthesis.CalculateExpectedRarity(relicId1, relicId2);
    }

    public int GetExpectedRarityWhenSynthesisByRelicID(int relicId1, int relicId2, int relicId3)
    {
        return Synthesis.CalculateExpectedRarity(relicId1, relicId2, relicId3);
    }

    private bool TryLegacySynthesis(IReadOnlyList<int> relicIds)
    {
        if (relicIds == null
            || relicIds.Count < RelicSynthesisSystem.MinimumMaterialCount
            || relicIds.Count > RelicSynthesisSystem.MaterialSlotCount
            || Synthesis.MaterialCount > 0
            || Synthesis.HasPendingResult)
        {
            Debug.LogWarning("[RelicManager] Legacy synthesis request is invalid or material slots are already in use.");
            return false;
        }

        Dictionary<int, int> unequippedRelicsBySlot = new Dictionary<int, int>();
        HashSet<int> reservedEquippedSlots = new HashSet<int>();
        Dictionary<int, int> reservedStorageQuantities = new Dictionary<int, int>();

        for (int i = 0; i < relicIds.Count; i++)
        {
            int relicId = relicIds[i];
            if (!IsValidRelicId(relicId))
                return false;

            int equippedSlot = FindEquippedSlot(relicId);
            if (equippedSlot >= 0 && reservedEquippedSlots.Add(equippedSlot))
            {
                unequippedRelicsBySlot[equippedSlot] = relicId;
                continue;
            }

            int requiredStorageQuantity = reservedStorageQuantities.TryGetValue(relicId, out int currentRequired)
                ? currentRequired + 1
                : 1;
            reservedStorageQuantities[relicId] = requiredStorageQuantity;
            if (GetStoredRelicQuantity(relicId) < requiredStorageQuantity)
                return false;
        }

        foreach (KeyValuePair<int, int> entry in unequippedRelicsBySlot)
            TryUnequipToStorage(entry.Key);

        for (int i = 0; i < relicIds.Count; i++)
        {
            if (Synthesis.TryAddMaterial(relicIds[i], i))
                continue;

            RollbackLegacySynthesis(unequippedRelicsBySlot);
            return false;
        }

        if (Synthesis.TrySynthesize())
            return Synthesis.TryCollectResult();

        RollbackLegacySynthesis(unequippedRelicsBySlot);
        return false;
    }

    private void RollbackLegacySynthesis(IReadOnlyDictionary<int, int> unequippedRelicsBySlot)
    {
        Synthesis.CancelSelection();
        foreach (KeyValuePair<int, int> entry in unequippedRelicsBySlot)
        {
            // 슬롯에 있던 ID는 합성 취소로 보관함에 복원되어 있습니다.
            if (!equippedRelicSlots[entry.Key].HasValue)
                TryEquipFromStorage(entry.Value, entry.Key);
        }
    }

    private static bool TryGetRelicIdsByIndices(
        IReadOnlyList<int> equippedIds,
        IReadOnlyList<int> indices,
        out List<int> relicIds)
    {
        relicIds = new List<int>(indices.Count);
        HashSet<int> distinctIndices = new HashSet<int>();
        for (int i = 0; i < indices.Count; i++)
        {
            int index = indices[i];
            if (index < 0 || index >= equippedIds.Count || !distinctIndices.Add(index))
            {
                relicIds.Clear();
                return false;
            }

            relicIds.Add(equippedIds[index]);
        }

        return true;
    }
    #endregion
}
