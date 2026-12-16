using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Tilemaps;

/* <Description>
 * 클릭 이동 경로 결정 로직:
 * 1) 우클릭 시 화면 좌표를 월드 좌표로 변환해 목표 지점을 만든다.
 * 2) 캡슐 콜라이더 중심을 기준으로 목표까지의 벡터/거리와 외접원 반지름을 계산한다.
 * 3) 목표가 반지름 이내면 레이캐스트 없이 직선 이동 경로를 만든다.
 * 4) 그렇지 않으면 중심/좌우 오프셋 지점에서 목표 방향으로 3개의 평행 레이를 쏜다.
 * 5) 세 레이가 모두 벽 레이어에 히트하지 않으면 직선 경로를 사용한다.
 * 6) 하나라도 히트하면 A* 알고리즘으로 경로를 계산해 경로 리스트를 채운다.
 * 7) 이동은 경로 포인트를 순서대로 따라가며 도착 시 다음 포인트로 진행한다.
 */

public class TilemapAStarClickMover : MonoBehaviour
{
    [SerializeField] private TilemapAStarPathfinder _pathfinder;
    [SerializeField] private CapsuleCollider2D _capsuleCollider;
    [SerializeField] private bool _useDirectLineWhenClear = true;
    [SerializeField] private LayerMask _wallLayerMask = 1 << 6;
    [SerializeField] private float _arriveDistance = 0.05f;
    [SerializeField] private bool _useRightClick = true;

    private PlayerController _player;
    private readonly List<Vector3> _path = new List<Vector3>();
    private readonly List<RaycastResult> _uiHits = new List<RaycastResult>();
    private int _pathIndex;
    private bool _hasPath;
    private Vector3 _destination;
    private bool _movementAllowed = true;
    private Vector2 _currentMoveDirection = Vector2.zero;
    private TilemapCollider2D _wallCollider;
    private int _wallRaycastMask;
    private readonly RaycastHit2D[] _wallRaycastHits = new RaycastHit2D[16];

    public bool IsPathMoving => _hasPath;
    public Vector2 CurrentMoveDirection => _currentMoveDirection;

    // ============================================================================================
    // Unity Lifecycle Methods
    // ============================================================================================
    private void Awake()
    {
        if (_player == null)
            _player = GetComponent<PlayerController>();

        if (_pathfinder == null)
            _pathfinder = FindObjectOfType<TilemapAStarPathfinder>();

        if (_capsuleCollider == null)
            _capsuleCollider = GetComponent<CapsuleCollider2D>();

        if (_wallCollider == null && _pathfinder != null)
            _pathfinder.TryGetWallCollider(out _wallCollider);

        if (_wallLayerMask.value != 0)
            _wallRaycastMask = _wallLayerMask.value;
        else if (_wallCollider != null)
            _wallRaycastMask = 1 << _wallCollider.gameObject.layer;
    }

    /// <summary>
    /// 이동 제어 이벤트를 구독해 경로 이동 가능 여부를 갱신한다.
    /// </summary>
    private void OnEnable()
    {
        MoveControlEvents.MovementControlChanged += HandleMovementControlChanged;
        _movementAllowed = MoveControlEvents.IsMovementAllowed;
        if (!_movementAllowed)
            CancelPath();
    }

    /// <summary>
    /// 이동 제어 이벤트 구독을 해제한다.
    /// </summary>
    private void OnDisable()
    {
        MoveControlEvents.MovementControlChanged -= HandleMovementControlChanged;
    }

    private void Update()
    {
        if (_useRightClick && _movementAllowed && Input.GetMouseButtonDown(1) && !IsPointerOverUI())
        {
            Vector3 worldTarget = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            worldTarget.z = transform.position.z;
            SetDestination(worldTarget);
        }

        FollowPath();
    }

    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData pointer = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };
        _uiHits.Clear();
        EventSystem.current.RaycastAll(pointer, _uiHits);
        foreach (RaycastResult hit in _uiHits)
        {
            if (hit.module is GraphicRaycaster)
                return true;
        }
        return false;
    }

    // ============================================================================================
    // Public Methods
    // ============================================================================================

    /// <summary>
    /// 목표 지점을 갱신한다.
    /// 직선 경로가 안전하면 즉시 경로로 채우고, 아니면 A* 결과를 사용한다.
    /// 벽 타일을 클릭하면 가장 가까운 이동 가능 셀로 스냅한다.
    /// </summary>
    public void SetDestination(Vector3 worldTarget)
    {
        if (!_movementAllowed)
            return;

        if (_pathfinder == null)
        {
            Debug.LogWarning("TilemapAStarClickMover needs a TilemapAStarPathfinder reference.");
            CancelPath();
            return;
        }

        if (!_pathfinder.TryGetNearestWalkableWorld(worldTarget, out Vector3 snappedTarget, out bool _))
        {
            CancelPath();
            return;
        }

        // A* 탐색 전에 직선 경로가 가능한지 시도
        if (_useDirectLineWhenClear && TryBuildDirectPath(snappedTarget))
        {
            _destination = snappedTarget;
            return;
        }

        // 이동 중 비슷한 목적지로 반복된 명령은 경로와 진행 위치를 유지합니다.
        if (_hasPath && ((Vector2)(snappedTarget - _destination)).sqrMagnitude < 0.01f)
            return;

        // 직선 경로가 불가능하면 A* 알고리즘 시도
        if (_pathfinder.TryFindPath(transform.position, snappedTarget, _path))
        {
            // 현재 위치에서 다음 셀까지 통행 가능하면 출발 셀 중심으로 돌아가지 않습니다.
            if (_path.Count >= 2 && CanMoveDirectly(_path[1]))
                _path.RemoveAt(0);

            _pathIndex = 0;
            _hasPath = _path.Count > 0;
            _destination = snappedTarget;
            if (!_hasPath)
                _currentMoveDirection = Vector2.zero;
        }
        else
        {
            CancelPath();
        }
    }

    // ============================================================================================
    // Private Methods
    // ============================================================================================

    /// <summary>
    /// 직선 통행이 가능하면 목표 좌표만 포함하는 경로를 만든다.
    /// </summary>
    private bool TryBuildDirectPath(Vector3 worldTarget)
    {
        if (!CanMoveDirectly(worldTarget))
            return false;

        _path.Clear();
        _path.Add(worldTarget);
        _pathIndex = 0;
        _hasPath = true;
        return true;
    }

    /// <summary>
    /// 경로를 변경하지 않고 캡슐 중심/좌우의 3개 레이로 직선 통행 가능 여부를 검사한다.
    /// 기존 직선 이동과 동일하게 캡슐 반지름 이내의 목표는 레이 검사를 생략한다.
    /// </summary>
    private bool CanMoveDirectly(Vector3 worldTarget)
    {
        if (_wallCollider == null && _pathfinder != null)
        {
            if (_pathfinder.TryGetWallCollider(out _wallCollider))
            {
                if (_wallLayerMask.value != 0)
                    _wallRaycastMask = _wallLayerMask.value;
                else
                    _wallRaycastMask = 1 << _wallCollider.gameObject.layer;
            }
        }

        if (_wallRaycastMask == 0)
            return false;

        if (_capsuleCollider == null)
        {
            Debug.LogWarning("TilemapAStarClickMover needs a CapsuleCollider2D to raycast from.");
            return false;
        }

        Vector2 origin = _capsuleCollider.bounds.center;
        Vector2 toTarget = (Vector2)worldTarget - origin;
        float distance = toTarget.magnitude;
        if (distance <= Mathf.Epsilon)
            return false;

        Vector2 direction = toTarget / distance;
        Vector2 perpendicular = new Vector2(-direction.y, direction.x);
        Vector3 extents = _capsuleCollider.bounds.extents;
        float radius = Mathf.Max(extents.x, extents.y);
        if (distance <= radius)
            return true;

        Vector2 offset = perpendicular * radius;
        Vector2 leftOrigin = origin + offset;
        Vector2 rightOrigin = origin - offset;

        if (IsWallHit(origin, direction, distance))
            return false;
        if (IsWallHit(leftOrigin, direction, distance))
            return false;
        if (IsWallHit(rightOrigin, direction, distance))
            return false;

        return true;
    }

    /// <summary>
    /// origin에서 direction으로 쏜 레이가 벽 레이어에 맞았는지 확인한다.
    /// </summary>
    private bool IsWallHit(Vector2 origin, Vector2 direction, float distance)
    {
        if (_wallRaycastMask == 0)
            return false;

        int hitCount = Physics2D.RaycastNonAlloc(origin, direction, _wallRaycastHits, distance, _wallRaycastMask);
        return hitCount > 0;
    }

    /// <summary>
    /// 경로의 현재 포인트를 향해 이동하고, 도착하면 다음 포인트로 진행한다.
    /// 마지막 포인트까지 도달하면 경로 이동을 종료한다.
    /// </summary>
    private void FollowPath()
    {
        if (!_movementAllowed)
        {
            CancelPath();
            return;
        }

        if (!_hasPath)
            return;

        Vector3 target = _path[_pathIndex];
        target.z = transform.position.z;

        float moveSpeed = _player != null ? _player.MovementSpeed : 0f;
        Vector3 nextPosition = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
        Vector3 frameDelta = nextPosition - transform.position;
        if (frameDelta.sqrMagnitude > 0.000001f)
            _currentMoveDirection = ((Vector2)frameDelta).normalized;
        transform.position = nextPosition;

        float sqrDistance = (transform.position - target).sqrMagnitude;
        if (sqrDistance <= _arriveDistance * _arriveDistance)
        {
            _pathIndex++;
            if (_pathIndex >= _path.Count)
            {
                _hasPath = false;
                _currentMoveDirection = Vector2.zero;
            }
        }
    }

    /// <summary>
    /// 이동 제어 이벤트를 받아 현재 경로를 유지/취소한다.
    /// </summary>
    private void HandleMovementControlChanged(bool isAllowed, MovementControlReason reason)
    {
        _movementAllowed = isAllowed;
        if (!isAllowed)
            CancelPath();
    }

    /// <summary>
    /// 현재 경로를 초기화하고 이동을 중지한다.
    /// </summary>
    private void CancelPath()
    {
        _path.Clear();
        _pathIndex = 0;
        _hasPath = false;
        _currentMoveDirection = Vector2.zero;
    }
}
