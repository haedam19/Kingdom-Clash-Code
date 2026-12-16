using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AfterEffectFadeOut : MonoBehaviour
{
    public SpriteRenderer sp;
    public float fadeOutTime = 0.2f;

    void Start()
    {
        sp = GetComponent<SpriteRenderer>();
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut()
    {
        Color color = sp.color;
        while (color.a > 0f)
        {
            color.a -= Time.deltaTime / fadeOutTime;
            sp.color = color;
            yield return null;
        }
        Destroy(gameObject);
    }
}
