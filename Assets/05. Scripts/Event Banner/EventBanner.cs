using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EventBanner : MonoBehaviour
{
    private const float SingleLineFontSize = 38f;
    private const float TwoLineFontSize = 32f;

    float fadeDuration;
    Image bannerImage;
    TMP_Text bannerText;
    bool showOnDone = false;
    bool isClosing;

    public bool IsShown => showOnDone;

    private void Awake()
    {
        // 인스펙터 미할당 대비 초기화
        bannerImage = GetComponent<Image>();
        bannerText = GetComponentInChildren<TMP_Text>();
        bannerImage.color = new Color(bannerImage.color.r, bannerImage.color.g, bannerImage.color.b, 0f);
        bannerText.color = new Color(bannerText.color.r, bannerText.color.g, bannerText.color.b, 0f);
    }

    public void Init(float fadeDuration, string text)
    {
        this.fadeDuration = Mathf.Max(0f, fadeDuration);
        bannerText.text = text;
        UpdateFontSize();
        StartCoroutine(FadeIn());
    }

    private void UpdateFontSize()
    {
        bannerText.enableAutoSizing = false;
        bannerText.fontSize = SingleLineFontSize;
        Canvas.ForceUpdateCanvases();
        bannerText.ForceMeshUpdate();

        if (bannerText.textInfo.lineCount > 1)
        {
            bannerText.fontSize = TwoLineFontSize;
            bannerText.ForceMeshUpdate();
        }
    }

    public void ShowOff()
    {
        if (isClosing)
            return;

        isClosing = true;
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeIn()
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeDuration);
            bannerImage.color = new Color(bannerImage.color.r, bannerImage.color.g, bannerImage.color.b, alpha);
            bannerText.color = new Color(bannerText.color.r, bannerText.color.g, bannerText.color.b, alpha);
            elapsed += Time.deltaTime;
            yield return null;
        }
        bannerImage.color = new Color(bannerImage.color.r, bannerImage.color.g, bannerImage.color.b, 1f);
        bannerText.color = new Color(bannerText.color.r, bannerText.color.g, bannerText.color.b, 1f);

        showOnDone = true;
    }

    IEnumerator FadeOut()
    {
        // 페이드 인이 아직 완료되지 않았으면 대기
        while (!showOnDone)
            yield return null;

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeDuration);
            bannerImage.color = new Color(bannerImage.color.r, bannerImage.color.g, bannerImage.color.b, alpha);
            bannerText.color = new Color(bannerText.color.r, bannerText.color.g, bannerText.color.b, alpha);
            elapsed += Time.deltaTime;
            yield return null;
        }
        bannerImage.color = new Color(bannerImage.color.r, bannerImage.color.g, bannerImage.color.b, 0f);
        bannerText.color = new Color(bannerText.color.r, bannerText.color.g, bannerText.color.b, 0f);
        Destroy(gameObject);
    }
}
