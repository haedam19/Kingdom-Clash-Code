using System;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class RelicEquipmentView : MonoBehaviour
{
    [SerializeField] private RelicSlotView[] slots = new RelicSlotView[5];
    [SerializeField] private RelicSynergyIndicator[] synergyIndicators = new RelicSynergyIndicator[6];
    public event Action<int> UnequipRequested;
    public event Action<int, PointerEventData> DropRequested;
    public event Action<RelicSlotView, bool> Hovered;
    public event Action<RelicSynergyIndicator, bool> SynergyHovered;
    private bool initialized;

    public void Initialize()
    {
        if (initialized) return;
        initialized = true;
        foreach (RelicSlotView slot in slots)
        {
            if (slot == null) continue;
            slot.Clicked += index => UnequipRequested?.Invoke(index);
            slot.Dropped += (index, data) => DropRequested?.Invoke(index, data);
            slot.Hovered += (source, entered) => Hovered?.Invoke(source, entered);
        }
        foreach (RelicSynergyIndicator indicator in synergyIndicators)
        {
            if (indicator == null) continue;
            indicator.Hovered += (source, entered) => SynergyHovered?.Invoke(source, entered);
        }
    }

    public void Refresh(RelicManager manager)
    {
        Initialize();
        for (int i = 0; i < slots.Length && i < manager.EquippedRelicSlots.Count; i++)
        {
            int? id = manager.EquippedRelicSlots[i];
            if (slots[i] != null) slots[i].Bind(i, id, RelicUIFormat.Icon(manager, id));
        }
        foreach (RelicSynergyIndicator indicator in synergyIndicators)
            if (indicator != null) indicator.Refresh();
    }
}
