using UnityEngine;
using UnityEngine.EventSystems;

public class BuildingStatTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public enum BuildingType { Nexus, Turret }

    [SerializeField] private BuildingType _buildingType;
    [SerializeField] private BuildingStatTooltipDisplay _tooltipDisplay;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_tooltipDisplay != null)
            _tooltipDisplay.ShowTooltip(_buildingType);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_tooltipDisplay != null)
            _tooltipDisplay.HideTooltip();
    }
}
