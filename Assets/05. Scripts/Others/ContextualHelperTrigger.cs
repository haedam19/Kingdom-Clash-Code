using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ContextualHelperTrigger : MonoBehaviour
{
    [SerializeField] ContextualHelper helper;
    [SerializeField] string keyword;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (helper != null && collision.CompareTag("Player"))
        {
            helper.ShowContextualHelp(keyword);
            Destroy(gameObject);
        }
    }
}
