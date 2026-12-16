using UnityEngine;

[DisallowMultipleComponent]
public class TotemGuards : MonoBehaviour
{
    TotemSystem _totem;

    void Awake()
    {
        _totem = TotemSystem.instance;
        if (_totem != null)
            _totem.RegisterGuard(this);
        else
            Debug.LogWarning("[TotemGuards] TotemSystem.instance not found. Guard not registered.");
    }

    void OnDestroy()
    {
        if (_totem != null)
            _totem.UnregisterGuard(this);
    }
}
