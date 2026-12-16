using StatSystem;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SideHUD_PlayerStatus : SideHUDView
{
    [Header("스탯 아이템")]
    [SerializeField] private List<SideHUD_PlayerStatItem> statItems = new List<SideHUD_PlayerStatItem>();

    private RectTransform statTooltipRect;
    private TextMeshProUGUI statTooltipText;
    private Canvas tooltipCanvas;

    public void ShowStatTooltip(string fullName, RectTransform sourceRect, TMP_Text sourceText)
    {
        if (string.IsNullOrEmpty(fullName) || sourceRect == null || sourceText == null)
            return;

        if (statTooltipRect == null)
            CreateStatTooltip();
        if (statTooltipRect == null)
            return;

        statTooltipText.font = sourceText.font;
        statTooltipText.fontSize = Mathf.Max(18f, sourceText.fontSize);
        statTooltipText.text = fullName;

        Vector2 textSize = statTooltipText.GetPreferredValues(fullName);
        float width = textSize.x + 28f;
        float height = Mathf.Max(36f, textSize.y + 14f);
        statTooltipRect.sizeDelta = new Vector2(width, height);

        RectTransform canvasRect = tooltipCanvas.transform as RectTransform;
        Camera uiCamera = tooltipCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : tooltipCanvas.worldCamera;
        Vector3[] corners = new Vector3[4];
        sourceRect.GetWorldCorners(corners);
        Vector2 rightScreenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, (corners[2] + corners[3]) * 0.5f);
        Vector2 leftScreenPoint = RectTransformUtility.WorldToScreenPoint(uiCamera, (corners[0] + corners[1]) * 0.5f);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, rightScreenPoint, uiCamera, out Vector2 rightPoint);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, leftScreenPoint, uiCamera, out Vector2 leftPoint);

        float x = rightPoint.x + 12f;
        if (x + width > canvasRect.rect.xMax - 8f)
            x = leftPoint.x - width - 12f;

        x = Mathf.Clamp(x, canvasRect.rect.xMin + 8f, canvasRect.rect.xMax - width - 8f);
        float y = Mathf.Clamp(rightPoint.y, canvasRect.rect.yMin + height * 0.5f + 8f,
            canvasRect.rect.yMax - height * 0.5f - 8f);
        statTooltipRect.anchoredPosition = new Vector2(x, y);
        statTooltipRect.SetAsLastSibling();
        statTooltipRect.gameObject.SetActive(true);
    }

    public void HideStatTooltip()
    {
        if (statTooltipRect != null)
            statTooltipRect.gameObject.SetActive(false);
    }

    private void CreateStatTooltip()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
            return;

        tooltipCanvas = canvas.rootCanvas;
        GameObject background = new GameObject("Stat Name Tooltip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup));
        statTooltipRect = background.GetComponent<RectTransform>();
        statTooltipRect.SetParent(tooltipCanvas.transform, false);
        statTooltipRect.anchorMin = new Vector2(0.5f, 0.5f);
        statTooltipRect.anchorMax = new Vector2(0.5f, 0.5f);
        statTooltipRect.pivot = new Vector2(0f, 0.5f);

        Image image = background.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.9f);
        image.raycastTarget = false;
        CanvasGroup canvasGroup = background.GetComponent<CanvasGroup>();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        GameObject label = new GameObject("Full Name", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.SetParent(statTooltipRect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(14f, 7f);
        labelRect.offsetMax = new Vector2(-14f, -7f);

        statTooltipText = label.GetComponent<TextMeshProUGUI>();
        statTooltipText.color = Color.white;
        statTooltipText.alignment = TextAlignmentOptions.Center;
        statTooltipText.enableWordWrapping = false;
        statTooltipText.raycastTarget = false;
        background.SetActive(false);
    }

    private void OnDisable()
    {
        HideStatTooltip();
    }

    private void OnDestroy()
    {
        if (statTooltipRect != null)
            Destroy(statTooltipRect.gameObject);
    }

    public override void Refresh()
    {
        foreach (SideHUD_PlayerStatItem item in statItems)
        {
            RefreshItem(item);
        }
    }

    private void RefreshItem(SideHUD_PlayerStatItem item)
    {
        if (item == null)
            return;

        item.SetValue(BuildValueText(item.StatKey));
    }

    private string BuildValueText(StatKey key)
    {
        PlayerController player = Managers.Instance?.PlayerCtrl;
        IStatComponent stats = player?.stat;
        if (stats == null)
            return "-";

        return (key.category, key.stat) switch
        {
            (StatCategory.BaseStat, Stat.MaxHealth) =>
                TryFormat<float>(stats, key, maxHealth =>
                    $"{Mathf.Max(0f, player.health):0}/{Mathf.Max(0f, maxHealth):0}"),

            (StatCategory.BaseStat, Stat.MovementSpeed) =>
                TryFormat<float>(stats, key, value => Mathf.Max(0f, value).ToString("0.##")),

            (StatCategory.BasicAttack, Stat.Damage) =>
                TryFormat<float>(stats, key, value => Mathf.Max(0f, value).ToString("0.##")),

            (StatCategory.BasicAttack, Stat.AttackSpeed) =>
                TryFormat<float>(stats, key, value => Mathf.Max(0f, value).ToString("0.##")),

            (StatCategory.SpecialAbility, Stat.HealthDrainRate) =>
                TryFormat<float>(stats, key, value => $"{Mathf.Max(0f, value) * 100f:0.##}%"),

            (StatCategory.SkillQ, Stat.Level) =>
                TryFormat<int>(stats, key, value => Mathf.Max(0, value).ToString()),

            _ => "-"
        };
    }

    private static string TryFormat<T>(IStatComponent stats, StatKey key, Func<T, string> formatter)
    {
        return stats.TryGetStat(key, out T value)
            ? formatter(value)
            : "-";
    }
}
