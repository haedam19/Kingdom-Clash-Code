using StatSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SideHUD_PlayerStatItem : MonoBehaviour
{
    [Header("스탯 정보")]
    [SerializeField] private string shortName;
    [SerializeField] private string fullName;
    [SerializeField] private StatCategory statCategory;
    [SerializeField] private Stat stat;

    [Header("UI 레퍼런스")]
    [SerializeField] private Image statNameBackground;
    [SerializeField] private TMP_Text statNameText;
    [SerializeField] private TMP_Text statValueText;

    [Header("표시 설정")]
    [SerializeField, Min(1f)] private float defaultFontSize = 20f;

    private SideHUD_PlayerStatus statusView;

    public StatKey StatKey => new StatKey(statCategory, stat);

    private void OnEnable()
    {
        statusView = GetComponentInParent<SideHUD_PlayerStatus>();
        ShowShortName();
    }

    public void SetValue(string value)
    {
        if (statValueText != null)
        {
            statValueText.text = value;
        }
    }

    public void ShowShortName()
    {
        if (statNameText == null)
        {
            return;
        }

        statNameText.enableAutoSizing = false;
        statNameText.enableWordWrapping = false;
        statNameText.fontSize = defaultFontSize;
        statNameText.text = shortName;
    }

    public void ShowTooltip()
    {
        if (statNameBackground != null)
            statusView?.ShowStatTooltip(fullName, statNameBackground.rectTransform, statNameText);
    }

    public void HideTooltip()
    {
        statusView?.HideStatTooltip();
    }

    private void OnDisable()
    {
        HideTooltip();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        defaultFontSize = Mathf.Max(1f, defaultFontSize);

        if (!Application.isPlaying)
        {
            ShowShortName();
        }
    }
#endif
}
