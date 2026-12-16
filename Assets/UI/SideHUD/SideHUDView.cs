using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class SideHUDView : MonoBehaviour
{
    public void Show()
    {
        gameObject.SetActive(true);
        Refresh();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public virtual void Refresh()
    {
    }
}
