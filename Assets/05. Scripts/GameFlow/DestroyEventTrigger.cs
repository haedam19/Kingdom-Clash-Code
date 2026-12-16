using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DestroyEventTrigger : MonoBehaviour
{
    public void DestroyIt()
    {
        Destroy(gameObject);
    }
}
