using UnityEngine;
using UnityEngine.UI;

public class CircularProgressIndicator : MonoBehaviour
{
    [SerializeField] private Image background;
    [SerializeField] private Image fill;

    public bool IsValid => background != null && fill != null;

    public void ShowOn()
    {
        if (!IsValid)
            return;

        background.enabled = true;
        fill.enabled = true;
    }

    public void ShowOff()
    {
        if (background != null)
            background.enabled = false;
        if (fill != null)
            fill.enabled = false;
    }

    public void Set(float value)
    {
        if (fill != null)
            fill.fillAmount = float.IsNaN(value) ? 0f : Mathf.Clamp01(value);
    }
}
