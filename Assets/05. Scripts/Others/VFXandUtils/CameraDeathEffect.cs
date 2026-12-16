using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraDeathEffect : MonoBehaviour
{
    bool activated = false;
    Material cameraMaterial;
    public float grayScale = 0.0f;
    Coroutine deathEffectCoroutine;

    float appliedTime = 1.0f;

    void Start()
    {
        cameraMaterial = new Material(Shader.Find("Custom/Grayscale"));
    }

    //후처리 효과. src 이미지(현재 화면)를 dest 이미지로 교체
    void OnRenderImage(RenderTexture src, RenderTexture dest)
    {
        if(activated)
        {
            cameraMaterial.SetFloat("_Grayscale", grayScale);
            Graphics.Blit(src, dest, cameraMaterial);
        }
        else
        {
            Graphics.Blit(src, dest);
        }
    }

    public void DeathCameraEffect()
    {
        activated = true;
        deathEffectCoroutine = StartCoroutine(DeathEffect());
    }

    public void RecoverFromDeath()
    {
        StopCoroutine(deathEffectCoroutine);
        grayScale = 0.0f;
        activated = false;
    }

    private IEnumerator DeathEffect()
    {
        float elapsedTime = 0.0f;

        while (elapsedTime < appliedTime)
        {
            elapsedTime += Time.deltaTime;

            grayScale = elapsedTime / appliedTime;
            yield return null;
        }
    }

}
