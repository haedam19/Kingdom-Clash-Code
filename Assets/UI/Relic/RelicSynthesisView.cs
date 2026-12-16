using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class RelicSynthesisView : MonoBehaviour
{
    [SerializeField] private RelicSlotView[] slots = new RelicSlotView[3];
    [SerializeField] private Image[] materialBlockers = new Image[3];
    [SerializeField] private RelicSynthesisResultView resultSlot;
    [SerializeField] private Sprite[] minimumRaritySprites = new Sprite[4];
    [SerializeField] private TMP_Text minimumRarityText;
    [SerializeField] private Button synthesizeButton;
    [SerializeField] private Button cancelAllButton;
    public event Action<int> RemoveRequested;
    public event Action<int, PointerEventData> DropRequested;
    public event Action SynthesizeRequested;
    public event Action CancelRequested;
    public event Action ResultCollectRequested;
    public event Action<RelicSlotView, bool> Hovered;
    public event Action<RelicSynthesisResultView, bool> ResultHovered;
    private bool initialized;

    public void Initialize()
    {
        if (initialized) return;
        initialized = true;
        foreach (RelicSlotView slot in slots)
        {
            if (slot == null) continue;
            slot.Clicked += index => RemoveRequested?.Invoke(index);
            slot.Dropped += (index, data) => DropRequested?.Invoke(index, data);
            slot.Hovered += (source, entered) => Hovered?.Invoke(source, entered);
        }
        if (resultSlot != null)
        {
            resultSlot.CollectRequested += () => ResultCollectRequested?.Invoke();
            resultSlot.Hovered += (source, entered) => ResultHovered?.Invoke(source, entered);
        }
        if (synthesizeButton != null) synthesizeButton.onClick.AddListener(() => SynthesizeRequested?.Invoke());
        if (cancelAllButton != null) cancelAllButton.onClick.AddListener(() => CancelRequested?.Invoke());
    }

    public void Refresh(RelicManager manager)
    {
        Initialize();
        RelicSynthesisSystem synthesis = manager.Synthesis;
        for (int i = 0; i < slots.Length && i < synthesis.MaterialSlots.Count; i++)
        {
            int? id = synthesis.MaterialSlots[i];
            if (slots[i] != null) slots[i].Bind(i, id, RelicUIFormat.Icon(manager, id));
            if (materialBlockers != null && i < materialBlockers.Length && materialBlockers[i] != null)
                materialBlockers[i].gameObject.SetActive(synthesis.HasPendingResult);
        }
        int rarity = synthesis.GetExpectedRarity();
        Sprite expectationSprite = GetMinimumRaritySprite(rarity);
        if (resultSlot != null)
        {
            resultSlot.Bind(
                synthesis.PendingResultRelicId,
                RelicUIFormat.Icon(manager, synthesis.PendingResultRelicId),
                expectationSprite);
        }
        if (minimumRarityText != null)
        {
            if (synthesis.HasPendingResult)
                minimumRarityText.text = "Click the result relic to collect it.";
            else
                minimumRarityText.text = rarity > 0
                    ? $"Minimum rarity: {RelicUIFormat.Rarity(rarity)}"
                    : "Add at least two materials.";
        }
        if (synthesizeButton != null)
            synthesizeButton.interactable = synthesis.CanSynthesize && rarity > 0;
        if (cancelAllButton != null)
            cancelAllButton.interactable = !synthesis.HasPendingResult && synthesis.MaterialCount > 0;
    }

    private Sprite GetMinimumRaritySprite(int rarity)
    {
        int index = rarity - 1;
        return minimumRaritySprites != null && index >= 0 && index < minimumRaritySprites.Length
            ? minimumRaritySprites[index]
            : null;
    }
}
