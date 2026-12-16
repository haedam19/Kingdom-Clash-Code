using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TogglePanel : MonoBehaviour
{
    public GameObject panel;

    void Update()
    {
        if(Input.GetKeyDown(KeyCode.P))
        {
            panel.SetActive(!panel.activeSelf);
        }
    }
}
