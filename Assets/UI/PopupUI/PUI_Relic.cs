using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>렐릭 UI 입력을 조정하고 실제 상태 변경은 렐릭 시스템에 위임합니다.</summary>
public sealed class PUI_Relic : UI_Popup
{
    public override bool PausesGame => true;

    private const float TooltipHorizontalPadding = 8f;
    private const float TooltipVerticalPadding = 12f;
    private const float TooltipMeasurementSlack = 8f;
    private const float TooltipMinTextWidth = 200f;
    private const float TooltipMaxTextWidth = 430f;
    private const float TooltipEdgeMargin = 8f;
    private const string EquipFailureMessage = "Cannot equip this relic. Check whether you already have the same relic equipped.";

    [SerializeField] private RelicEquipmentView equipmentView;
    [SerializeField] private RelicSynthesisView synthesisView;
    [SerializeField] private RelicEffectSummaryView effectSummaryView;
    [SerializeField] private RelicInventoryView inventoryView;
    [SerializeField] private Button equipmentTab;
    [SerializeField] private Button synthesisTab;
    [SerializeField] private Sprite activeTabSprite;
    [SerializeField] private Sprite inactiveTabSprite;
    [SerializeField] private RectTransform inventoryRect;
    [SerializeField] private RectTransform equipmentInventoryBounds;
    [SerializeField] private RectTransform synthesisInventoryBounds;
    [SerializeField] private Image dragGhost;
    [SerializeField] private TMP_Text tooltipText;
    [SerializeField] private GameObject tooltipRoot;
    [SerializeField] private UiFeedback feedbackWindow;
    [SerializeField] private float feedbackDuration = 3f;

    private readonly RelicEffectSummaryProvider summaryProvider = new RelicEffectSummaryProvider();
    private RelicManager manager;
    private bool initialized;
    private bool synthesisMode;
    private bool dirty;
    private RelicInventoryCellView dragSource;
    private int? draggedId;
    private int dragPointerId;
    public bool IsSynthesisMode => synthesisMode;

    private void Awake() => InitializeViews();
    public override void Init() => InitializeViews();

    private void InitializeViews()
    {
        if (initialized) return;
        initialized = true;
        if (equipmentView != null)
        {
            equipmentView.Initialize();
            equipmentView.UnequipRequested += Unequip;
            equipmentView.DropRequested += DropEquipment;
            equipmentView.Hovered += HoverEquipment;
            equipmentView.SynergyHovered += HoverSynergy;
        }
        if (synthesisView != null)
        {
            synthesisView.Initialize();
            synthesisView.RemoveRequested += RemoveMaterial;
            synthesisView.DropRequested += DropMaterial;
            synthesisView.SynthesizeRequested += Synthesize;
            synthesisView.CancelRequested += CancelMaterials;
            synthesisView.ResultCollectRequested += CollectSynthesisResult;
            synthesisView.Hovered += HoverMaterial;
            synthesisView.ResultHovered += HoverSynthesisResult;
        }
        if (inventoryView != null)
        {
            inventoryView.Clicked += ClickInventory;
            inventoryView.DragStarted += BeginDrag;
            inventoryView.DragMoved += MoveDrag;
            inventoryView.DragEnded += CancelDrag;
            inventoryView.Hovered += HoverInventory;
        }
        if (equipmentTab != null) equipmentTab.onClick.AddListener(() => SetTab(false));
        if (synthesisTab != null) synthesisTab.onClick.AddListener(() => SetTab(true));
        if (dragGhost != null) dragGhost.raycastTarget = false;
        if (tooltipText != null) tooltipText.raycastTarget = false;
    }

    private void OnEnable()
    {
        InitializeViews();
        synthesisMode = false;
        CancelDrag();
        HideTooltip();
        if (feedbackWindow != null) feedbackWindow.Hide();
        ApplyTabLayout();
        TryBindManager();
    }

    private void TryBindManager()
    {
        if (manager != null || Managers.relicManager == null || Managers.relicManager.Synthesis == null) return;
        manager = Managers.relicManager;
        RelicEvents.EquipmentChanged += OnEquipmentChanged;
        RelicEvents.StorageChanged += OnStorageChanged;
        RelicEvents.SynthesisCompleted += OnSynthesisCompleted;
        manager.Synthesis.MaterialsChanged += OnMaterialsChanged;
        dirty = true;
        RefreshViews();
    }

    private void OnDisable()
    {
        CancelDrag();
        HideTooltip();
        if (feedbackWindow != null) feedbackWindow.Hide();
        RelicEvents.EquipmentChanged -= OnEquipmentChanged;
        RelicEvents.StorageChanged -= OnStorageChanged;
        RelicEvents.SynthesisCompleted -= OnSynthesisCompleted;
        if (manager != null)
        {
            CollectPendingResult(false);
            manager.Synthesis.MaterialsChanged -= OnMaterialsChanged;
            manager.Synthesis.CancelSelection();
        }
        manager = null;
    }

    private void LateUpdate()
    {
        TryBindManager();
        // 드롭 입력 처리 도중 셀을 제거하지 않도록 이벤트에서는 갱신만 예약합니다.
        if (dirty && !draggedId.HasValue) RefreshViews();
    }

    public void SetTab(bool showSynthesis)
    {
        if (synthesisMode == showSynthesis) return;
        CancelDrag();
        HideTooltip();
        if (synthesisMode && manager != null)
        {
            CollectPendingResult(true);
            manager.Synthesis.CancelSelection();
        }
        synthesisMode = showSynthesis;
        ApplyTabLayout();
        dirty = true;
    }

    private void ApplyTabLayout()
    {
        if (equipmentView != null) equipmentView.gameObject.SetActive(!synthesisMode);
        if (synthesisView != null) synthesisView.gameObject.SetActive(synthesisMode);
        if (effectSummaryView != null) effectSummaryView.gameObject.SetActive(!synthesisMode);
        SetTabSprite(equipmentTab, !synthesisMode);
        SetTabSprite(synthesisTab, synthesisMode);
        RectTransform bounds = synthesisMode ? synthesisInventoryBounds : equipmentInventoryBounds;
        if (inventoryRect != null && bounds != null)
        {
            inventoryRect.SetParent(bounds, false);
            inventoryRect.anchorMin = Vector2.zero;
            inventoryRect.anchorMax = Vector2.one;
            inventoryRect.offsetMin = Vector2.zero;
            inventoryRect.offsetMax = Vector2.zero;
        }
    }

    private void SetTabSprite(Button tab, bool active)
    {
        if (tab != null && tab.image != null)
            tab.image.sprite = active ? activeTabSprite : inactiveTabSprite;
    }

    private void RefreshViews()
    {
        if (manager == null) return;
        dirty = false;
        HideTooltip();
        if (equipmentView != null) equipmentView.Refresh(manager);
        if (synthesisView != null) synthesisView.Refresh(manager);
        if (inventoryView != null) inventoryView.Refresh(manager);
        if (effectSummaryView != null) effectSummaryView.SetRows(summaryProvider.Build(manager));
    }

    private static int FirstEmpty(IReadOnlyList<int?> slots)
    {
        for (int i = 0; i < slots.Count; i++) if (!slots[i].HasValue) return i;
        return -1;
    }

    public void ClickInventory(int id)
    {
        if (manager == null || draggedId.HasValue) return;
        if (synthesisMode && manager.Synthesis.HasPendingResult)
        {
            Feedback("Collect the synthesis result first.");
            return;
        }
        int index = FirstEmpty(synthesisMode ? manager.Synthesis.MaterialSlots : manager.EquippedRelicSlots);
        if (index < 0) { Feedback("No empty slots.\nDrag to replace an existing relic."); return; }
        bool success = synthesisMode
            ? manager.Synthesis.TryAddMaterial(id, index)
            : manager.TryEquipFromStorage(id, index);
        Complete(success, synthesisMode ? "Could not add this relic as a material." : EquipFailureMessage);
    }

    private void Unequip(int index)
    {
        if (manager != null && !synthesisMode) Complete(manager.TryUnequipToStorage(index));
    }
    private void RemoveMaterial(int index)
    {
        if (manager == null || !synthesisMode) return;
        if (manager.Synthesis.HasPendingResult)
        {
            Feedback("Collect the synthesis result first.");
            return;
        }
        Complete(manager.Synthesis.TryRemoveMaterial(index));
    }
    private void CancelMaterials()
    {
        if (manager == null || !synthesisMode) return;
        if (manager.Synthesis.HasPendingResult)
        {
            Feedback("Collect the synthesis result first.");
            return;
        }
        CancelDrag();
        manager.Synthesis.CancelSelection();
    }
    private void Synthesize()
    {
        if (manager == null || !synthesisMode) return;
        CancelDrag();
        Complete(manager.Synthesis.TrySynthesize());
    }

    private void CollectSynthesisResult()
    {
        if (manager == null || !synthesisMode) return;
        CollectPendingResult(true);
    }

    private void BeginDrag(RelicInventoryCellView source, PointerEventData data)
    {
        if (manager == null || manager.GetStoredRelicQuantity(source.RelicId) <= 0) return;
        if (synthesisMode && manager.Synthesis.HasPendingResult)
        {
            Feedback("Collect the synthesis result first.");
            return;
        }
        CancelDrag();
        HideTooltip();
        dragSource = source;
        draggedId = source.RelicId;
        dragPointerId = data.pointerId;
        if (dragGhost != null)
        {
            dragGhost.sprite = RelicUIFormat.Icon(manager, draggedId);
            dragGhost.gameObject.SetActive(true);
        }
        MoveDrag(data);
    }
    private void MoveDrag(PointerEventData data)
    {
        if (!draggedId.HasValue || data.pointerId != dragPointerId || dragGhost == null) return;
        RectTransform parent = dragGhost.rectTransform.parent as RectTransform;
        Canvas canvas = dragGhost.canvas;
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, data.position, camera, out Vector2 point))
            dragGhost.rectTransform.localPosition = point;
    }
    private bool IsOwnDrop(PointerEventData data) => manager != null && draggedId.HasValue
        && dragSource != null && data.pointerDrag == dragSource.gameObject && data.pointerId == dragPointerId;
    private void DropEquipment(int index, PointerEventData data)
    {
        if (synthesisMode || !IsOwnDrop(data)) return;
        int id = draggedId.Value;
        CancelDrag();
        Complete(manager.TryReplaceEquippedFromStorage(id, index), EquipFailureMessage);
    }
    private void DropMaterial(int index, PointerEventData data)
    {
        if (!synthesisMode || !IsOwnDrop(data)) return;
        if (manager.Synthesis.HasPendingResult)
        {
            CancelDrag();
            Feedback("Collect the synthesis result first.");
            return;
        }
        int id = draggedId.Value;
        CancelDrag();
        Complete(manager.Synthesis.TryReplaceMaterial(id, index));
    }
    private void CancelDrag()
    {
        draggedId = null;
        dragSource = null;
        if (dragGhost != null) dragGhost.gameObject.SetActive(false);
    }

    private void Complete(bool success, string failureMessage = "Could not complete this action.")
    {
        dirty = true;
        HideTooltip();
        if (!success) Feedback(failureMessage);
    }

    private bool CollectPendingResult(bool showFailureFeedback)
    {
        if (manager == null || !manager.Synthesis.HasPendingResult)
            return true;

        CancelDrag();
        HideTooltip();
        bool success = manager.Synthesis.TryCollectResult();
        dirty = true;
        if (!success && showFailureFeedback)
            Feedback("Could not collect the synthesis result.");
        return success;
    }
    private void Feedback(string message)
    {
        if (feedbackWindow != null) feedbackWindow.Feedback(message, feedbackDuration);
    }
    private void HoverInventory(RelicInventoryCellView cell, bool entered)
    {
        ShowRelicTooltip(cell.RelicId, entered,
            manager != null ? $"Quantity: {manager.GetStoredRelicQuantity(cell.RelicId)}" : "",
            cell.transform as RectTransform);
    }
    private void HoverEquipment(RelicSlotView slot, bool entered)
        => ShowRelicTooltip(slot.RelicId, entered, "Click to unequip", slot.transform as RectTransform);
    private void HoverMaterial(RelicSlotView slot, bool entered)
        => ShowRelicTooltip(slot.RelicId, entered, "Click to return", slot.transform as RectTransform);
    private void HoverSynthesisResult(RelicSynthesisResultView slot, bool entered)
        => ShowRelicTooltip(slot.RelicId, entered, "Click to collect", slot.transform as RectTransform);
    private void HoverSynergy(RelicSynergyIndicator indicator, bool entered)
    {
        HideTooltip();
        if (!entered || indicator == null || tooltipText == null
            || string.IsNullOrEmpty(indicator.TooltipTitle)) return;
        int nameFontSize = Mathf.RoundToInt(tooltipText.fontSize) + 2;
        ShowTooltip($"<align=left><size={nameFontSize}>{indicator.TooltipTitle}</size>\n\n"
            + $"{indicator.TooltipDescription}\n\n{indicator.TooltipRequirements}",
            indicator.transform as RectTransform);
    }
    private void ShowRelicTooltip(int? id, bool entered, string state, RectTransform source)
    {
        HideTooltip();
        if (!entered || !id.HasValue || manager == null || draggedId.HasValue || tooltipText == null
            || !manager.relicDataTable.TryGetValue(id.Value, out Relic relic)) return;
        string colorHex = UnityEngine.ColorUtility.ToHtmlStringRGB(RelicManager.GetRarityColor(relic.rarity));
        int nameFontSize = Mathf.RoundToInt(tooltipText.fontSize) + 2;
        string text = $"<align=left><color=#{colorHex}><size={nameFontSize}><b>{relic.name}</b></size></color>\n"
            + $"{relic.category} · {relic.rarity}\n\n{relic.description}\n\n<align=right>{state}";
        ShowTooltip(text, source);
    }
    private void ShowTooltip(string text, RectTransform source)
    {
        if (tooltipText == null) return;
        tooltipText.text = text;
        tooltipText.gameObject.SetActive(true);
        if (tooltipRoot != null) tooltipRoot.SetActive(true);
        ResizeTooltip();
        PositionTooltip(source);
    }

    private void ResizeTooltip()
    {
        if (tooltipRoot == null || tooltipText == null) return;
        RectTransform tooltipRect = tooltipRoot.transform as RectTransform;
        if (tooltipRect == null) return;

        float textWidth = Mathf.Clamp(tooltipText.GetPreferredValues(tooltipText.text).x,
            TooltipMinTextWidth, TooltipMaxTextWidth);
        textWidth = Mathf.Ceil(textWidth);
        float measurementWidth = Mathf.Max(1f, textWidth - TooltipMeasurementSlack);
        Vector2 textSize = tooltipText.GetPreferredValues(tooltipText.text, measurementWidth, Mathf.Infinity);
        tooltipRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            textWidth + TooltipHorizontalPadding * 2f);
        tooltipRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Ceil(textSize.y) + TooltipVerticalPadding * 2f + TooltipMeasurementSlack);
    }
    private void PositionTooltip(RectTransform source)
    {
        if (source == null) return;
        RectTransform tooltipRect = tooltipRoot != null
            ? tooltipRoot.transform as RectTransform
            : tooltipText.rectTransform;
        if (tooltipRect == null) return;

        // 호버 대상 근처에 두고 툴팁 레이어 밖으로 벗어나지 않게 합니다.
        tooltipRect.pivot = new Vector2(1f, 0f);
        RectTransform layer = tooltipRect.parent as RectTransform;
        if (layer != null)
        {
            Vector2 point = layer.InverseTransformPoint(source.TransformPoint(source.rect.center));
            Rect bounds = layer.rect;
            float width = tooltipRect.rect.width;
            float height = tooltipRect.rect.height;
            float x = point.x;
            if (x - width < bounds.xMin + TooltipEdgeMargin)
                x = point.x + width + TooltipEdgeMargin;
            x = Mathf.Clamp(x, bounds.xMin + width + TooltipEdgeMargin,
                bounds.xMax - TooltipEdgeMargin);
            float y = Mathf.Clamp(point.y, bounds.yMin + TooltipEdgeMargin,
                bounds.yMax - height - TooltipEdgeMargin);
            tooltipRect.anchoredPosition = new Vector2(x, y);
        }
        else
        {
            tooltipRect.position = source.TransformPoint(source.rect.center);
        }
        tooltipRect.SetAsLastSibling();
    }
    private void HideTooltip()
    {
        if (tooltipText != null) tooltipText.gameObject.SetActive(false);
        if (tooltipRoot != null) tooltipRoot.SetActive(false);
    }
    private void OnEquipmentChanged(RelicEvents.EquipmentChange change) => dirty = true;
    private void OnStorageChanged(RelicEvents.StorageChange change) => dirty = true;
    private void OnMaterialsChanged() => dirty = true;
    private void OnSynthesisCompleted(RelicEvents.SynthesisResult result)
    {
        if (manager.relicDataTable.TryGetValue(result.ResultRelicId, out Relic relic))
            Feedback($"Synthesis complete: {relic.name} ({RelicUIFormat.Rarity((int)relic.rarity)})\nClick the result slot to collect it.");
    }
}
