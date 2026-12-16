using UnityEngine;
using UnityEngine.UI;

public sealed class RelicSynergyViewItem : MonoBehaviour
{
    public enum RelicCategory
    {
        Lord,
        Turret,
        Mercenary,
        Economy
    }

    public const int MainRequiredCount = 2;
    public const int SubRequiredCount = 1;

    [Header("시너지 조건")]
    [SerializeField] private string synergyName;
    [SerializeField] private RelicCategory mainRequirement;
    [SerializeField] private RelicCategory subRequirement;

    [Header("이미지")]
    [SerializeField] private Image background;
    [SerializeField] private Image icon;
    [SerializeField] private Image mainReqImage1;
    [SerializeField] private Image mainReqImage2;
    [SerializeField] private Image subReqImage;

    [Header("활성 색상")]
    [SerializeField] private Color activeBackgroundColor = new Color(1f, 1f, 1f, 0.39215687f);
    [SerializeField] private Color activeIconColor = new Color(0f, 0f, 0f, 1f);
    [SerializeField] private Color activeLightColor = new Color(1f, 1f, 1f, 0.39215687f);

    [Header("비활성 색상")]
    [SerializeField] private Color inactiveBackgroundColor = new Color(0.52201253f, 0.52201253f, 0.52201253f, 0.39215687f);
    [SerializeField] private Color inactiveIconColor = new Color(0f, 0f, 0f, 0.5529412f);
    [SerializeField] private Color inactiveLightColor = new Color(0.35220122f, 0.35220122f, 0.35220122f, 0.39215687f);

    private int displayedMainProgress = -1;
    private int displayedSubProgress = -1;

    public string SynergyName => synergyName;
    public string MainRequirementKey => GetCategoryKey(mainRequirement);
    public string SubRequirementKey => GetCategoryKey(subRequirement);

    public void SetProgress(int mainCount, int subCount)
    {
        int mainProgress = Mathf.Clamp(mainCount, 0, MainRequiredCount);
        int subProgress = Mathf.Clamp(subCount, 0, SubRequiredCount);
        bool shouldShow = mainProgress > 0 || subProgress > 0;

        if (displayedMainProgress == mainProgress
            && displayedSubProgress == subProgress
            && gameObject.activeSelf == shouldShow)
        {
            return;
        }

        displayedMainProgress = mainProgress;
        displayedSubProgress = subProgress;

        if (gameObject.activeSelf != shouldShow)
            gameObject.SetActive(shouldShow);

        if (!shouldShow)
            return;

        bool allRequirementsMet = mainProgress >= MainRequiredCount
            && subProgress >= SubRequiredCount;

        SetColor(background, allRequirementsMet ? activeBackgroundColor : inactiveBackgroundColor);
        SetColor(icon, allRequirementsMet ? activeIconColor : inactiveIconColor);
        SetColor(mainReqImage1, mainProgress >= 1 ? activeLightColor : inactiveLightColor);
        SetColor(mainReqImage2, mainProgress >= 2 ? activeLightColor : inactiveLightColor);
        SetColor(subReqImage, subProgress >= 1 ? activeLightColor : inactiveLightColor);
    }

    private static string GetCategoryKey(RelicCategory category)
    {
        return category switch
        {
            RelicCategory.Lord => "Lord",
            RelicCategory.Turret => "Turret",
            RelicCategory.Mercenary => "Mercenary",
            RelicCategory.Economy => "Economy",
            _ => string.Empty
        };
    }

    private static void SetColor(Image image, Color color)
    {
        if (image != null)
            image.color = color;
    }
}
