using UnityEngine;
#if UNITY_EDITOR
using TMPro;
#endif

/// <summary>
/// 유닛 루트의 Rigidbody2D의 mass / drag 값을 유닛 머리 위에 실시간으로 표시하는
/// 에디터 전용 디버깅 컴포넌트.
/// 넉백 로직이 일시적으로 낮춘 mass/drag가 복구되지 않는 버그를 눈으로 추적하기 위한 용도.
///
/// 동작 로직 전체를 #if UNITY_EDITOR 로 감싸므로 릴리즈 빌드에는 포함되지 않는다.
/// (클래스 자체는 항상 컴파일되어 프리팹의 "Missing Script" 문제를 피한다.)
/// 유닛 프리팹 루트(= Rigidbody2D가 붙은 곳)에 부착해서 사용한다.
/// </summary>
[DisallowMultipleComponent]
public class RigidBodyStatusVisualizer : MonoBehaviour
{
    [Tooltip("라벨 폰트 크기 (TextMeshPro fontSize, 월드 단위 기준)")]
    public float size = 4f;

    [Tooltip("유닛 위치에서 라벨을 띄울 +Y 높이")]
    public float height = 1.5f;

#if UNITY_EDITOR
    private Rigidbody2D rb;
    private TextMeshPro label;

    private void Awake()
    {
        // 루트의 Rigidbody2D 참조
        rb = GetComponent<Rigidbody2D>();
        if (rb == null)
        {
            Debug.LogWarning($"[RigidBodyStatusVisualizer] {name}: 루트에 Rigidbody2D가 없어 비활성화합니다.", this);
            enabled = false;
            return;
        }

        CreateLabel();
    }

    /// <summary>비-GUI TextMeshPro(월드 메시) 라벨을 자식으로 생성한다.</summary>
    private void CreateLabel()
    {
        var go = new GameObject("RigidBodyStatusLabel");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, height, 0f);

        label = go.AddComponent<TextMeshPro>();
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.yellow;
        label.raycastTarget = false;

        // 2D 스프라이트 위에 그려지도록 정렬을 맞춘다.
        var meshRenderer = label.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            var sprite = GetComponentInChildren<SpriteRenderer>();
            if (sprite != null)
            {
                meshRenderer.sortingLayerID = sprite.sortingLayerID;
                meshRenderer.sortingOrder = sprite.sortingOrder + 100;
            }
            else
            {
                meshRenderer.sortingOrder = short.MaxValue;
            }
        }
    }

    private void LateUpdate()
    {
        if (rb == null || label == null)
            return;

        // 인스펙터에서 size/height를 바꿔도 즉시 반영되도록 매 프레임 갱신
        label.transform.localPosition = new Vector3(0f, height, 0f);
        label.fontSize = size;

        // 부모(유닛 루트)가 좌우반전(x 스케일 -1)되면 라벨도 미러링되므로,
        // 라벨 로컬 스케일에 부모 x 부호를 적용해 월드 스케일을 +1로 상쇄한다.
        float parentSignX = Mathf.Sign(transform.localScale.x);
        label.transform.localScale = new Vector3(parentSignX, 1f, 1f);

        label.text = $"mass: {rb.mass:0.###}\ndrag: {rb.drag:0.###}";
    }
#endif
}
