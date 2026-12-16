using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TurretWreckage : MonoBehaviour
{
    SpriteRenderer spriteRenderer;
    [SerializeField]
    float darkenTime = 1f;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.color = Color.white;
        StartCoroutine(GraduallyDarken(darkenTime));
    }

    IEnumerator GraduallyDarken(float time)
    {
        float rgbValue = 1f;
        float period = 0.1f;
        float offset = 0.5f * (period / time); // rgb 값이 0.5가 될때까지 period마다 offset씩 줄어듦.
        
        while (rgbValue > 0.5f)
        {
            rgbValue -= offset;
            spriteRenderer.color = new Color(rgbValue, rgbValue, rgbValue);
            yield return new WaitForSeconds(period);
        }
    }
}
