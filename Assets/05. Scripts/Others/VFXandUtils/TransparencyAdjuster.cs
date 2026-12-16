using UnityEngine;
using UnityEngine.Tilemaps;

public class TransparencyAdjuster : MonoBehaviour
{
    public enum ComponentType
    {
        SpriteRenderer,
        Tilemap
    }

    [SerializeField] private Component targetComponent;
    [SerializeField] private ComponentType componentType = ComponentType.SpriteRenderer;
    [SerializeField, Range(0f, 1f)] private float overlapAlpha = 0.5f;

    private void Start()
    {
        if (IsTargetComponentValid())
            return;

        Debug.LogError(
            $"[TransparencyAdjuster] {name}: {GetExpectedTypeName()} 컴포넌트가 올바르게 할당되지 않았습니다.",
            this);
        enabled = false;
    }

    private void OnValidate()
    {
        if (IsTargetComponentValid())
            return;

        Debug.LogWarning(
            $"[TransparencyAdjuster] {name}: ComponentType은 {componentType}이지만 " +
            $"targetComponent에 {GetExpectedTypeName()}이(가) 할당되지 않았습니다.",
            this);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            SetAlpha(overlapAlpha);
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
            SetAlpha(1f);
    }

    private bool IsTargetComponentValid()
    {
        switch (componentType)
        {
            case ComponentType.SpriteRenderer:
                return targetComponent is SpriteRenderer;
            case ComponentType.Tilemap:
                return targetComponent is Tilemap;
            default:
                return false;
        }
    }

    private string GetExpectedTypeName()
    {
        switch (componentType)
        {
            case ComponentType.SpriteRenderer:
                return nameof(SpriteRenderer);
            case ComponentType.Tilemap:
                return nameof(Tilemap);
            default:
                return "지원되는 렌더링";
        }
    }

    private void SetAlpha(float alpha)
    {
        switch (targetComponent)
        {
            case SpriteRenderer spriteRenderer:
            {
                Color color = spriteRenderer.color;
                color.a = alpha;
                spriteRenderer.color = color;
                break;
            }
            case Tilemap tilemap:
            {
                Color color = tilemap.color;
                color.a = alpha;
                tilemap.color = color;
                break;
            }
        }
    }
}
