using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 독자적인 로직을 가지므로 NPC를 상속하지 않고 별도의 스크립트로 작성합니다.
/// </summary>
public class TutorialNPC : MonoBehaviour
{
    public bool followMode = false; // 플레이어를 따라다니는 모드

    [SerializeField] SpriteRenderer rootSprite;
    [SerializeField] SpriteRenderer shadowSprite;
    const float rootAlpha = 1.0f;
    const float shadowAlpha = 0.56f;
    const float fadeTime = 0.5f; // 페이드 시간
    bool IsVisible
    {
        get
        {
            return rootSprite.color.a > 0.9f;
        }
    }

    Vector2 posOffset = new Vector2(-5f, 0f); // Follow Mode시 목표 위치 (플레이어에 대한 상대 위치)
    float maxSpeedScale = 5f; // maxSpeed는 플레이어 이동속도의 maxSpeedScale배가 됨.
    float maxSpeedThreshold = 50f; // 이 거리 이상 떨어지면 플레이어를 maxSpeed로 따라감.

    [SerializeField] PlayerController player;

    private void Start()
    {
        rootSprite.color = new Color(1f, 1f, 1f, 0f);
        shadowSprite.color = new Color(0f, 0f, 0f, 0f);
        followMode = false; // 초기에는 따라다니지 않음
    }

    private void Update()
    {
        if (followMode)
        {
            Vector2 targetPos = (Vector2)player.transform.position + posOffset;
            float distance = Vector2.Distance(transform.position, targetPos);
            float normalSpeed = player.MovementSpeed;
            float t = Mathf.Clamp(distance / maxSpeedThreshold, 0f, 1f);
            float finalSpeed = Mathf.Lerp(normalSpeed, normalSpeed * maxSpeedScale, t);
            transform.position = Vector2.MoveTowards(transform.position, targetPos, finalSpeed * Time.deltaTime);
        }

        rootSprite.flipX = player.transform.position.x < transform.position.x; // 플레이어가 NPC보다 왼쪽에 있으면 NPC를 좌측으로 뒤집음
    }

    public IEnumerator FadeIn(float delay = 0f)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        float elapsed = 0f;
        Color rootColor = rootSprite.color;
        Color shadowColor = shadowSprite.color;

        // 시작 알파 0
        rootColor.a = 0f;
        shadowColor.a = 0f;
        rootSprite.color = rootColor;
        shadowSprite.color = shadowColor;

        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeTime);

            rootColor.a = Mathf.Lerp(0f, rootAlpha, t);
            shadowColor.a = Mathf.Lerp(0f, shadowAlpha, t);

            rootSprite.color = rootColor;
            shadowSprite.color = shadowColor;

            yield return null;
        }

        // 최종값 보정
        rootColor.a = rootAlpha;
        shadowColor.a = shadowAlpha;
        rootSprite.color = rootColor;
        shadowSprite.color = shadowColor;
    }

    public IEnumerator FadeOut()
    {
        float elapsed = 0f;
        Color rootColor = rootSprite.color;
        Color shadowColor = shadowSprite.color;

        // 시작 알파 현재값
        float startRootAlpha = rootColor.a;
        float startShadowAlpha = shadowColor.a;

        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fadeTime);

            rootColor.a = Mathf.Lerp(startRootAlpha, 0f, t);
            shadowColor.a = Mathf.Lerp(startShadowAlpha, 0f, t);

            rootSprite.color = rootColor;
            shadowSprite.color = shadowColor;

            yield return null;
        }

        // 최종값 보정
        rootColor.a = 0f;
        shadowColor.a = 0f;
        rootSprite.color = rootColor;
        shadowSprite.color = shadowColor;
    }

}
