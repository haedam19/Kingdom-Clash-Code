using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>석판의 고정 슬롯. 슬롯 자체는 드래그 출발점이 아닙니다.</summary>
public sealed class RelicSlotView : MonoBehaviour, IPointerClickHandler, IDropHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image icon;
    public int Index { get; private set; }
    public int? RelicId { get; private set; }
    public event Action<int> Clicked;
    public event Action<int, PointerEventData> Dropped;
    public event Action<RelicSlotView, bool> Hovered;

    public void Bind(int index, int? relicId, Sprite sprite)
    {
        Index = index;
        RelicId = relicId;
        if (icon != null)
        {
            icon.sprite = sprite;
            icon.enabled = relicId.HasValue && sprite != null;
            icon.raycastTarget = false;
        }
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left && !data.dragging && RelicId.HasValue)
            Clicked?.Invoke(Index);
    }

    public void OnDrop(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left)
            Dropped?.Invoke(Index, data);
    }

    public void OnPointerEnter(PointerEventData data) => Hovered?.Invoke(this, true);
    public void OnPointerExit(PointerEventData data) => Hovered?.Invoke(this, false);
}
