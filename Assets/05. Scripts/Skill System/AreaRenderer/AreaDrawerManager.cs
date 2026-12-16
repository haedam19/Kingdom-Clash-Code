using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AreaDrawerManager : MonoBehaviour
{
    void Start()
    {
        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer)
        {
            meshRenderer.sortingOrder = 99;
            meshRenderer.enabled = false;
        }
        SpriteRenderer spriteRenderer = GetComponent<SpriteRenderer>();
        if(spriteRenderer)
            spriteRenderer.enabled = false;
    }

    private void LateUpdate()
    {
        if (transform.parent.localScale.x < 0)
            transform.localScale = new Vector3(- Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
        else
            transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
    }
}
