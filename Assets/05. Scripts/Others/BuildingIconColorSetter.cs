using UnityEngine;

public class BuildingIconColorSetter : MonoBehaviour
{
    [SerializeField] private UnitController unit;
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color inactiveColor = Color.gray;

    private void OnEnable()
    {
        if (!unit || !sr) return;
        unit.OnRevived += SetActive;
        unit.OnDied += SetInactive;

        // 경고 종료나 재활성화 시에도 현재 생존 상태에 맞는 색상을 적용합니다.
        if (unit.isAlive)
            SetActive();
        else
            SetInactive();
    }

    private void OnDisable()
    {
        if (!unit) return;
        unit.OnRevived -= SetActive;
        unit.OnDied -= SetInactive;
    }

    public void SetActive()
    {
        if (sr) sr.color = activeColor;
    }

    public void SetInactive()
    {
        if (sr) sr.color = inactiveColor;
    }
}
