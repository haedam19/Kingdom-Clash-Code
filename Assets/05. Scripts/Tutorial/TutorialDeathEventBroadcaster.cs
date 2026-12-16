using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TutorialDeathEventBroadcaster : MonoBehaviour
{
    private void OnDestroy()
    {
        TutorialManager.killCount++;
    }
}
