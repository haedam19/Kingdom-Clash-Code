using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ParticleOnTriggerEnter : MonoBehaviour
{
    [Tooltip("Drag your Particle System here in the Inspector")]
    [SerializeField] ParticleSystem particleEffect;

    [Header("상호작용 프롬프트 (선택)")]
    [SerializeField] private UI_InteractionPrompt interactionPromptPrefab;
    [SerializeField] private Transform promptAnchor;

    private UI_InteractionPrompt interactionPrompt;

    private void Awake()
    {
        if (particleEffect != null)
            particleEffect.Stop();
    }

    [Tooltip("트리거 진입 순간 즉시 뿌릴 파티클 수 (전개 체감 속도)")]
    [SerializeField] int burstOnEnter = 15;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && particleEffect != null)
        {
            // 남아있던 파티클을 비우고 재생 + 즉시 버스트로 확 전개 (서서히 쌓이는 지연 제거)
            particleEffect.Clear();
            particleEffect.Play();
            if (burstOnEnter > 0) particleEffect.Emit(burstOnEnter);

            if (interactionPromptPrefab != null && promptAnchor != null)
            {
                // 월드 오브젝트의 배율이 화면 UI에 전달되지 않도록 독립된 Canvas로 생성합니다.
                if (interactionPrompt == null)
                    interactionPrompt = Instantiate(interactionPromptPrefab);

                interactionPrompt.SetTarget(promptAnchor);
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && particleEffect != null)
        {
            // 방출 중지 + 살아있는 파티클까지 즉시 제거 (수명 다 살 때까지 기다리지 않고 바로 사라짐)
            particleEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            HideInteractionPrompt();
        }
    }

    private void OnDisable()
    {
        if (particleEffect != null)
            particleEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        HideInteractionPrompt();
    }

    private void HideInteractionPrompt()
    {
        if (interactionPrompt != null)
            interactionPrompt.Hide();
    }

    private void OnDestroy()
    {
        if (interactionPrompt != null)
            Destroy(interactionPrompt.gameObject);
    }
}
