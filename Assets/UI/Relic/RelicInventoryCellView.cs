using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class RelicInventoryCellView : MonoBehaviour, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerDownHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text quantityText;
    private bool dragged;
    public int RelicId { get; private set; }
    public event Action<int> Clicked;
    public event Action<RelicInventoryCellView, PointerEventData> DragStarted;
    public event Action<PointerEventData> DragMoved;
    public event Action DragEnded;
    public event Action<RelicInventoryCellView, bool> Hovered;

    public void Bind(int relicId, int quantity, Sprite sprite)
    {
        RelicId = relicId;
        if (icon != null)
        {
            icon.sprite = sprite;
            icon.enabled = sprite != null;
            icon.raycastTarget = false;
        }
        if (quantityText != null)
        {
            quantityText.text = quantity.ToString();
            quantityText.raycastTarget = false;
        }
    }

    public void OnPointerDown(PointerEventData data) => dragged = false;
    public void OnPointerClick(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left && !dragged && !data.dragging)
            Clicked?.Invoke(RelicId);
    }
    public void OnBeginDrag(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left)
            return;
        dragged = true;
        data.eligibleForClick = false;
        DragStarted?.Invoke(this, data);
    }
    public void OnDrag(PointerEventData data)
    {
        if (dragged) DragMoved?.Invoke(data);
    }
    public void OnEndDrag(PointerEventData data)
    {
        if (dragged) DragEnded?.Invoke();
    }
    public void OnPointerEnter(PointerEventData data) => Hovered?.Invoke(this, true);
    public void OnPointerExit(PointerEventData data) => Hovered?.Invoke(this, false);
}
