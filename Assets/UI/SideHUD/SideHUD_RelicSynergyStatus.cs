using System.Collections.Generic;
using UnityEngine;

public sealed class SideHUD_RelicSynergyStatus : SideHUDView
{
    [Header("렐릭 시너지 아이템")]
    [SerializeField] private List<RelicSynergyViewItem> viewItems = new List<RelicSynergyViewItem>();

    private RelicCategoryCounter categoryCounter;
    private readonly List<ItemProgress> itemProgresses = new List<ItemProgress>();

    private void OnEnable()
    {
        BindCounter();
        Refresh();
    }

    private void Start()
    {
        BindCounter();
        Refresh();
    }

    private void OnDisable()
    {
        UnbindCounter();
    }

    public override void Refresh()
    {
        BindCounter();

        if (viewItems == null)
            return;

        itemProgresses.Clear();

        for (int i = 0; i < viewItems.Count; i++)
        {
            RelicSynergyViewItem item = viewItems[i];
            if (item == null)
                continue;

            int mainCount = categoryCounter != null
                ? categoryCounter.GetCount(item.MainRequirementKey)
                : 0;
            int subCount = categoryCounter != null
                ? categoryCounter.GetCount(item.SubRequirementKey)
                : 0;

            item.SetProgress(mainCount, subCount);
            itemProgresses.Add(new ItemProgress(
                item,
                Mathf.Clamp(mainCount, 0, RelicSynergyViewItem.MainRequiredCount),
                Mathf.Clamp(subCount, 0, RelicSynergyViewItem.SubRequiredCount),
                i));
        }

        ApplySiblingOrder();
    }

    private void ApplySiblingOrder()
    {
        itemProgresses.Sort(CompareProgress);

        for (int i = 0; i < itemProgresses.Count; i++)
        {
            Transform itemTransform = itemProgresses[i].Item.transform;
            if (itemTransform.GetSiblingIndex() != i)
                itemTransform.SetSiblingIndex(i);
        }
    }

    private static int CompareProgress(ItemProgress left, ItemProgress right)
    {
        int mainComparison = right.MainProgress.CompareTo(left.MainProgress);
        if (mainComparison != 0)
            return mainComparison;

        int subComparison = right.SubProgress.CompareTo(left.SubProgress);
        if (subComparison != 0)
            return subComparison;

        return left.OriginalOrder.CompareTo(right.OriginalOrder);
    }

    private void BindCounter()
    {
        RelicCategoryCounter currentCounter = RelicCategoryCounter.Instance;
        if (categoryCounter == currentCounter)
            return;

        UnbindCounter();
        categoryCounter = currentCounter;

        if (categoryCounter != null)
            categoryCounter.OnCountChanged?.AddListener(Refresh);
    }

    private void UnbindCounter()
    {
        if (categoryCounter != null)
            categoryCounter.OnCountChanged?.RemoveListener(Refresh);

        categoryCounter = null;
    }

    private readonly struct ItemProgress
    {
        public ItemProgress(
            RelicSynergyViewItem item,
            int mainProgress,
            int subProgress,
            int originalOrder)
        {
            Item = item;
            MainProgress = mainProgress;
            SubProgress = subProgress;
            OriginalOrder = originalOrder;
        }

        public RelicSynergyViewItem Item { get; }
        public int MainProgress { get; }
        public int SubProgress { get; }
        public int OriginalOrder { get; }
    }
}
