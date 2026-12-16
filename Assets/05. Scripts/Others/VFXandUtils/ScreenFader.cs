using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ScreenFader : MonoBehaviour
{
    enum FadeState { None, FadeIn, FadeOut }
    FadeState fadeState = FadeState.None;

    Image fade;
    float time;
    [Range(0f, 1f)]
    public float fadeTime = 0.33f;

    void Awake()
    {
        fade = GetComponentInChildren<Image>();
        time = fadeTime;
        fade.color = new Color(0f, 0f, 0f, 1f);
    }

    private void Start()
    {
        FadeIn();
    }

    // Update is called once per frame
    void Update()
    {
        switch (fadeState)
        {
            case FadeState.None:
                break;
            case FadeState.FadeIn:
                time -= Time.deltaTime;
                if (time <= 0f)
                {
                    fadeState = FadeState.None;
                    fade.color = new Color(0f, 0f, 0f, 0f);
                }
                else
                {
                    fade.color = new Color(0f, 0f, 0f, time / fadeTime);
                }
                break;
            case FadeState.FadeOut:
                time -= Time.deltaTime;
                if (time <= 0f)
                {
                    fadeState = FadeState.None;
                    fade.color = new Color(0f, 0f, 0f, 1f);
                }
                else
                {
                    fade.color = new Color(0f, 0f, 0f, 1 - time / fadeTime);
                }
                break;
        }
    }

    public void FadeIn()
    {
        time = fadeTime;
        fadeState = FadeState.FadeIn;
    }

    public void FadeOut()
    {
        time = fadeTime;
        fadeState = FadeState.FadeOut;
    }
}
