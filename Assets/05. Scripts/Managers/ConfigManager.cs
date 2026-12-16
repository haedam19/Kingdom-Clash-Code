using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ConfigManager : MonoBehaviour
{
    private float sensitivity = 1.0f;

    public float getSensitivity()
    {
        return sensitivity;
    }

    public void setSensitivity(float sens)
    {
         sensitivity = sens;
    }
}
