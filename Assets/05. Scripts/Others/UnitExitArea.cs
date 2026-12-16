using UnityEngine;

/// <summary>미니언과 용병이 도달하면 자멸하는 2D 직사각형 영역입니다.</summary>
[DisallowMultipleComponent]
public class UnitExitArea : MonoBehaviour
{
    [SerializeField, Tooltip("로컬 좌표 기준 영역의 가로/세로 크기입니다. Transform의 회전과 스케일도 적용됩니다.")]
    private Vector2 size = new Vector2(5f, 30f);

    public bool Contains(Vector3 worldPosition)
    {
        if (!isActiveAndEnabled) return false;

        Vector3 localPosition = transform.InverseTransformPoint(worldPosition);
        return Mathf.Abs(localPosition.x) <= size.x * 0.5f &&
            Mathf.Abs(localPosition.y) <= size.y * 0.5f;
    }

    private void OnValidate()
    {
        size.x = Mathf.Max(0f, size.x);
        size.y = Mathf.Max(0f, size.y);
    }

    private void OnDrawGizmos()
    {
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.2f, 1f, 0.6f, 0.8f);
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(size.x, size.y, 0f));
        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}
