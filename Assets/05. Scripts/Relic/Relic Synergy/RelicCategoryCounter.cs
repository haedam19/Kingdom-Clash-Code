using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 장착 슬롯 변경 이벤트를 수신하여 카테고리별 렐릭 보유 수를 집계합니다.
/// 시너지 등 외부 시스템은 이 이벤트를 구독한 뒤 GetCount()로 직접 조회합니다.
/// </summary>
public class RelicCategoryCounter : MonoBehaviour
{
    public static RelicCategoryCounter Instance { get; private set; }

    internal static void ResetSessionState()
    {
        Instance = null;
    }

    /// <summary>
    /// 카테고리별 카운트가 변경되었을 때 발행됩니다.
    /// 구독자는 GetCount()를 호출하여 필요한 카테고리의 수량을 직접 확인해야 합니다.
    /// </summary>
    [SerializeField] private UnityEvent _onCountChanged;
    public UnityEvent OnCountChanged => _onCountChanged;

    private readonly Dictionary<string, int> _categoryCounts = new Dictionary<string, int>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[RelicCategoryCounter] Duplicate instance destroyed.");
            Destroy(this);
            return;
        }

        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void OnEnable()
    {
        RelicEvents.EquipmentChanged += HandleEquipmentChanged;
    }

    void Start()
    {
        Recount();
    }

    void OnDisable()
    {
        RelicEvents.EquipmentChanged -= HandleEquipmentChanged;
    }

    /// <summary>
    /// 특정 카테고리의 현재 장착 렐릭 수를 반환합니다.
    /// </summary>
    /// <param name="category">렐릭 카테고리 이름 (예: "Lord", "Turret")</param>
    /// <returns>해당 카테고리의 장착 수. 없으면 0.</returns>
    public int GetCount(string category)
    {
        if (string.IsNullOrEmpty(category))
            return 0;

        return _categoryCounts.TryGetValue(category, out int count) ? count : 0;
    }

    /// <summary>
    /// 전체 장착 렐릭 수를 반환합니다.
    /// </summary>
    public int GetTotalCount()
    {
        int total = 0;
        foreach (int count in _categoryCounts.Values)
            total += count;
        return total;
    }

    private void HandleEquipmentChanged(RelicEvents.EquipmentChange change)
    {
        Recount();
    }

    private void Recount()
    {
        _categoryCounts.Clear();

        RelicManager relicManager = Managers.relicManager;
        if (relicManager == null)
            return;

        Dictionary<int, Relic> dataTable = relicManager.relicDataTable;
        if (dataTable == null)
            return;

        IReadOnlyList<int?> equippedSlots = relicManager.EquippedRelicSlots;
        for (int i = 0; i < equippedSlots.Count; i++)
        {
            if (!equippedSlots[i].HasValue
                || !dataTable.TryGetValue(equippedSlots[i].Value, out Relic relic))
            {
                continue;
            }

            string category = relic.category;
            if (string.IsNullOrEmpty(category))
                continue;

            if (_categoryCounts.ContainsKey(category))
                _categoryCounts[category]++;
            else
                _categoryCounts[category] = 1;
        }

        _onCountChanged?.Invoke();
    }
}
