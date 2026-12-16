using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SmokeActivator : MonoBehaviour
{
    [SerializeField] GameObject[] smokeEffects;

    private void Awake()
    {
        foreach(GameObject smoke in smokeEffects)
        {
            smoke.SetActive(false);
        }
    }

    public void ActivateSmoke()
    {
        foreach (GameObject smoke in smokeEffects)
        {
            smoke.SetActive(true);
        }
    }
}
