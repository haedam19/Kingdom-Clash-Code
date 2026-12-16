using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class Activator : MonoBehaviour
{
    public System.Action<Activator> OnDeactivated;
    public bool isActivated = false;

    void Awake()
    {
        // 태그 강제(실수 방지; 원치 않으면 인스펙터에서 미리 지정)
        if (!CompareTag("activator"))
            gameObject.tag = "activator";
    }

    void OnDestroy()
    {
        // 사망/파괴 시 TotemSystem에서 제거되도록 알림
        OnDeactivated?.Invoke(this);
        OnDeactivated = null;
    }
}
