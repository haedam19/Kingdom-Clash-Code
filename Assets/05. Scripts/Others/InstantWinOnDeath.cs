using UnityEngine;

[DisallowMultipleComponent]
public sealed class InstantWinOnDeath : MonoBehaviour
{
    private UnitController unit;

    private void Awake()
    {
        unit = GetComponent<UnitController>();
        if (unit == null)
            Debug.LogError("[InstantWinOnDeath] 같은 오브젝트에 UnitController가 필요합니다.", this);
    }

    private void OnEnable()
    {
        if (unit != null)
            unit.OnDied += HandleDied;
    }

    private void OnDisable()
    {
        if (unit != null)
            unit.OnDied -= HandleDied;
    }

    private void HandleDied()
    {
        if (Managers.HasInstance)
            Managers.Instance.WinImmediately();
    }
}
