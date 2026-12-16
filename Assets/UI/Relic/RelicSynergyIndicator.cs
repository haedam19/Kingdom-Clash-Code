using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>실제 Checker는 씬에서 주입합니다. 색상이나 파일명으로 효과를 추측하지 않습니다.</summary>
public sealed class RelicSynergyIndicator : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private RelicSynergyChecker checker;
    [SerializeField] private GameObject lightAndGlyph;
    [SerializeField, Range(0f, 1f)] private float inactiveBrightness = 0.2f;
    [SerializeField, Range(0f, 1f)] private float inactiveSaturation = 0.15f;

    private Graphic[] visuals;
    private Color[] activeColors;
    private bool? lastActive;
    private string tooltipTitle;
    private string tooltipDescription;
    private string pairCategory;
    private string singleCategory;

    public event Action<RelicSynergyIndicator, bool> Hovered;
    public string TooltipTitle => tooltipTitle;
    public string TooltipDescription => tooltipDescription;
    public string TooltipRequirements
    {
        get
        {
            RelicCategoryCounter counter = RelicCategoryCounter.Instance;
            int pairCount = counter != null ? counter.GetCount(pairCategory) : 0;
            int singleCount = counter != null ? counter.GetCount(singleCategory) : 0;
            return $"({pairCategory}: {pairCount}/2, {singleCategory}: {singleCount}/1)";
        }
    }
    public bool IsActive => checker != null && checker.IsActive;

    private void Awake()
    {
        InitializeVisuals();
        Refresh();
    }

    public void Bind(RelicSynergyChecker source)
    {
        Bind(source, tooltipTitle, tooltipDescription, pairCategory, singleCategory);
    }

    public void Bind(RelicSynergyChecker source, string title, string description,
        string pairCategory, string singleCategory)
    {
        checker = source;
        tooltipTitle = title;
        tooltipDescription = description;
        this.pairCategory = pairCategory;
        this.singleCategory = singleCategory;
        Refresh();
    }

    public void Refresh()
    {
        InitializeVisuals();
        if (visuals == null)
        {
            return;
        }

        bool isActive = checker != null && checker.IsActive;
        if (lastActive == isActive)
        {
            return;
        }

        for (int i = 0; i < visuals.Length; i++)
        {
            visuals[i].color = isActive ? activeColors[i] : InactiveColor(activeColors[i]);
        }

        lastActive = isActive;
    }

    private void LateUpdate() => Refresh();

    private void InitializeVisuals()
    {
        if (visuals != null || lightAndGlyph == null)
        {
            return;
        }

        visuals = lightAndGlyph.GetComponentsInChildren<Graphic>(true);
        activeColors = new Color[visuals.Length];
        for (int i = 0; i < visuals.Length; i++)
        {
            activeColors[i] = visuals[i].color;
        }

        if (visuals.Length > 0)
        {
            // LightAndGlyph가 포인터 이벤트의 레이캐스트 대상으로 동작하게 합니다.
            visuals[0].raycastTarget = true;
        }

        lightAndGlyph.SetActive(true);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        Hovered?.Invoke(this, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Hovered?.Invoke(this, false);
    }

    private Color InactiveColor(Color activeColor)
    {
        Color.RGBToHSV(activeColor, out float hue, out float saturation, out float brightness);
        Color inactiveColor = Color.HSVToRGB(
            hue,
            saturation * inactiveSaturation,
            brightness * inactiveBrightness);
        inactiveColor.a = activeColor.a;
        return inactiveColor;
    }
}
