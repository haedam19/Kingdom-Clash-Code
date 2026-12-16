using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>합성 최소 등급과 미회수 결과를 같은 중앙 슬롯에 표시합니다.</summary>
public sealed class RelicSynthesisResultView : MonoBehaviour, IPointerClickHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image blocker;
    [SerializeField] private Image expectationIcon;
    [SerializeField] private Image resultIcon;

    public int? RelicId { get; private set; }
    public event Action CollectRequested;
    public event Action<RelicSynthesisResultView, bool> Hovered;

    public void Bind(int? resultRelicId, Sprite resultSprite, Sprite expectationSprite)
    {
        RelicId = resultRelicId;
        bool hasResult = resultRelicId.HasValue && resultSprite != null;
        bool hasExpectation = !hasResult && expectationSprite != null;

        SetImage(resultIcon, resultSprite, hasResult);
        SetImage(expectationIcon, expectationSprite, hasExpectation);
        if (blocker != null)
            blocker.gameObject.SetActive(!hasResult && !hasExpectation);
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left && !data.dragging && RelicId.HasValue)
            CollectRequested?.Invoke();
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (RelicId.HasValue)
            Hovered?.Invoke(this, true);
    }

    public void OnPointerExit(PointerEventData data)
    {
        Hovered?.Invoke(this, false);
    }

    private static void SetImage(Image image, Sprite sprite, bool visible)
    {
        if (image == null)
            return;

        image.sprite = sprite;
        image.gameObject.SetActive(visible);
        image.raycastTarget = false;
    }
}
