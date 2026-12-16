using System;
using System.Collections;
using System.Collections.Generic;
using BuffSystem;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class TotemSystem : MonoBehaviour
{
    public static TotemSystem instance;

    internal static void ResetSessionState()
    {
        instance = null;
    }

    [Header("Activation")]
    [SerializeField] float maxTotemPoint = 7f;
    [SerializeField] float pointsPerMinute = 3f; // Activator 1명 기준
    [SerializeField] float damagePerHit = 1f;

    [Header("Minimap Icon")]
    [SerializeField] private BuildingIconColorSetter iconColorSetter;

    [Header("SubObjects")]
    [SerializeField] float subObjectDistance = 0.5f; // 토템 중심에서 서브 오브젝트까지의 거리
    [SerializeField] GameObject MiddleSubObject; // 포인트가 max(7)이 되면 활성화
    [SerializeField] GameObject SideSubObjectPrefab; // 포인트가 1 오를 때마다 1개씩 활성화
    [SerializeField] GameObject SideSubObjectPrefab2;
    private List<GameObject> subObjects = new List<GameObject>(6);
    private Animator _anim;
    
    [Header("Floor Sprite")]
    private SpriteRenderer _floorSp; // 바닥면 스프라이트 렌더러
    private SpriteRenderer _fadeFloorSp; // 페이드용 스프라이트 렌더러
    [SerializeField] private Sprite[] floorSprite = new Sprite[7]; // 레벨 0~6에 대응하는 바닥 스프라이트
    [SerializeField] private float floorFadeDuration = 0.25f; // 바닥 스프라이트 페이드 시간(초)

    [Header("Shield Effect")]
    public GameObject _shieldEffect;
    private Coroutine _floorFadeRoutine;
    [SerializeField] TotemBuffProfile totemBuffProfile;
    readonly List<GlobalBuffSourceHandle> totemGlobalBuffHandles = new List<GlobalBuffSourceHandle>();

    #region ToTem Activation Fields
    public float TotemActivePoint { get; private set; } = 0f;
    public int TotemLevel => (int)Mathf.Floor(TotemActivePoint);
    public bool IsMaxed => TotemActivePoint >= maxTotemPoint;
    private int _previousTotemLevel = 0; // 레벨 변화 추적용
    #endregion

    #region Totem Wave Fields
    // 토템에 '한 번이라도 닿아' 충전에 기여 중인 Activator 집합
    readonly HashSet<Activator> _activators = new HashSet<Activator>();

    // 활성화 부대 생존 추적
    readonly HashSet<TotemGuards> _guards = new HashSet<TotemGuards>();
    public IReadOnlyCollection<TotemGuards> Guards => _guards;
    #endregion

    public event Action<float> OnTotemProgressed;
    public event Action OnTotemMaxed;
    public event Action<int, int> OnTotemLevelChanged; // (previousLevel, newLevel)
    public event Action<int> OnTotemLevelIncreased; // (newLevel)
    public event Action<int> OnTotemLevelDecreased; // (newLevel)

    void Awake()
    {
        if (instance == null) instance = this;
        else { Destroy(gameObject); return; }

        if (totemBuffProfile == null)
            totemBuffProfile = Resources.Load<TotemBuffProfile>("ScriptableObjects/TotemBuffs");

        if (totemBuffProfile == null)
            Debug.LogError("Totem Buff Profile is missing in the scene.");

        var rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;  
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        // 서브 오브젝트 초기화
        _floorSp = GetComponent<SpriteRenderer>();
        _anim = GetComponent<Animator>();
        _anim.enabled = false;
        _fadeFloorSp = transform.Find("FadeFloor")?.GetComponent<SpriteRenderer>();
        if (_fadeFloorSp != null)
        {
            var c = _fadeFloorSp.color; c.a = 0f; _fadeFloorSp.color = c;
        }
        if (MiddleSubObject)
            MiddleSubObject.SetActive(false);
        for(int i = 0; i < 6; i++) // 0~5번 인덱스 (레벨 1~6에 대응)
        {
            float angle = i * Mathf.PI / 3 + Mathf.PI / 6;

            if (i == 1 || i == 4)
                subObjects.Add(Instantiate(SideSubObjectPrefab2, transform));
            else
                subObjects.Add(Instantiate(SideSubObjectPrefab, transform));

            subObjects[i].SetActive(false);
            subObjects[i].transform.localPosition = new Vector3(
                Mathf.Cos(i * Mathf.PI / 3 + Mathf.PI / 6) * subObjectDistance,
                Mathf.Sin(i * Mathf.PI / 3 + Mathf.PI / 6) * subObjectDistance,
                0f);

            if (i == 2 || i == 5)
                subObjects[i].GetComponent<SpriteRenderer>().flipX = true;
        }
        
        _previousTotemLevel = TotemLevel; // 초기 레벨 저장
        
        // 초기 바닥 스프라이트 설정
        UpdateFloorSprite(TotemLevel);
        
    }

    private void OnEnable()
    {
        UpdateIconColor(TotemLevel);
    }

    void Start()
    {
        SyncTotemBuffToManager(TotemLevel);
    }

    void Update()
    {
        if (TotemLevel > 0 && HasMissingTotemBuff())
            SyncTotemBuffToManager(TotemLevel);

        bool invincible = _guards.Count > 0 || _activators.Count > 0;
        _shieldEffect.SetActive(invincible);

        if (_activators.Count == 0 || IsMaxed)
            return;

        float perSecond = (pointsPerMinute / 60f) * _activators.Count;
        TotemActivePoint = Mathf.Min(maxTotemPoint, TotemActivePoint + perSecond * Time.deltaTime);
        OnTotemProgressed?.Invoke(TotemActivePoint);

        // 토템 레벨 변화 확인 및 서브 오브젝트 관리
        int currentLevel = TotemLevel;
        if (currentLevel != _previousTotemLevel)
        {
            HandleTotemLevelChange(_previousTotemLevel, currentLevel);
            _previousTotemLevel = currentLevel;
        }

        // 최대 레벨 (토템 레벨 7) 도달 시 중앙 서브 오브젝트 활성화
        if (IsMaxed && MiddleSubObject && !MiddleSubObject.activeSelf)
        {
            Debug.Log("Totem Maxed!");
            MiddleSubObject.SetActive(true);
            _anim.enabled = true; // 애니메이터 활성화
            OnTotemMaxed?.Invoke();
        }
    }

    void OnDisable()
    {
        if (Managers.buffManager != null)
        {
            foreach (GlobalBuffSourceHandle handle in totemGlobalBuffHandles)
            {
                if (handle.IsValid)
                    Managers.buffManager.RemoveGlobalBuff(handle);
            }
        }

        totemGlobalBuffHandles.Clear();
    }

    // --- 2D Trigger 이벤트 ---

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other || !other.CompareTag("activator"))
            return;

        var act = other.GetComponent<Activator>();
        if (!act) return;

        act.isActivated = true;
        if (_activators.Add(act))
            act.OnDeactivated += HandleActivatorDeactivated;
    }

    // 규칙상: 토템에서 멀어져도 충전은 지속 → Exit는 의도적 no-op
    void OnTriggerExit2D(Collider2D other) { /* no-op by design */ }

    void HandleActivatorDeactivated(Activator act)
    {
        if (act == null) return;
        if (_activators.Remove(act))
            act.OnDeactivated -= HandleActivatorDeactivated;
    }

    // --- Guards 등록/해제 ---
    public void RegisterGuard(TotemGuards guard)
    {
        if (!guard) return;
        _guards.Add(guard);
    }

    public void UnregisterGuard(TotemGuards guard)
    {
        if (!guard) return;
        _guards.Remove(guard);
    }

    public void Hit()
    {
        if (_guards.Count > 0 || _activators.Count > 0)
            return;

        float previousPoint = TotemActivePoint;
        int previousLevel = TotemLevel;
        
        TotemActivePoint = Mathf.Max(0f, TotemActivePoint - damagePerHit);
        
        // 데미지로 인한 레벨 변화 확인
        int currentLevel = TotemLevel;
        if (currentLevel != previousLevel)
        {
            HandleTotemLevelChange(previousLevel, currentLevel);
            _previousTotemLevel = currentLevel;
        }
        
        // 중앙 오브젝트 비활성화 (최대 레벨에서 벗어남)
        if (previousPoint >= maxTotemPoint && !IsMaxed && MiddleSubObject && MiddleSubObject.activeSelf)
        {
            MiddleSubObject.SetActive(false);
            _anim.enabled = false; // 애니메이터 비활성화
        }
    }

    public float GetMaxPoint() { return maxTotemPoint; }

    public float GetCurrentPoint() { return TotemActivePoint; }
    
    /// <summary>
    /// 토템 레벨 변화 시 서브 오브젝트 활성화/비활성화 및 이벤트 처리
    /// </summary>
    /// <param name="previousLevel">이전 레벨</param>
    /// <param name="newLevel">새로운 레벨</param>
    private void HandleTotemLevelChange(int previousLevel, int newLevel)
    {
        UpdateIconColor(newLevel);

        // 이벤트 발생
        OnTotemLevelChanged?.Invoke(previousLevel, newLevel);
        
        // 바닥 스프라이트 업데이트
        UpdateFloorSprite(newLevel);
        
        if (newLevel > previousLevel)
        {
            // 레벨 증가: 새로 활성화해야 할 서브 오브젝트들
            for (int level = previousLevel + 1; level <= newLevel && level <= 6; level++)
            {
                int index = level - 1; // 레벨 1 -> 인덱스 0
                if (index >= 0 && index < subObjects.Count && !subObjects[index].activeSelf)
                {
                    subObjects[index].SetActive(true);
                }
            }
            OnTotemLevelIncreased?.Invoke(newLevel);
        }
        else if (newLevel < previousLevel)
        {
            // 레벨 감소: 비활성화해야 할 서브 오브젝트들  
            for (int level = previousLevel; level > newLevel && level <= 6; level--)
            {
                int index = level - 1; // 레벨 1 -> 인덱스 0
                if (index >= 0 && index < subObjects.Count && subObjects[index].activeSelf)
                {
                    subObjects[index].SetActive(false);
                }
            }
            OnTotemLevelDecreased?.Invoke(newLevel);
        }

        // 효과 적용
        SyncTotemBuffToManager(newLevel);
    }
    
    private void UpdateIconColor(int level)
    {
        if (iconColorSetter == null)
            return;

        // 토템 아이콘은 생존 여부 대신 활성화 레벨을 따릅니다.
        if (level > 0)
            iconColorSetter.SetActive();
        else
            iconColorSetter.SetInactive();
    }

    /// <summary>
    /// 토템 레벨에 따라 바닥 스프라이트를 업데이트
    /// </summary>
    /// <param name="level">토템 레벨 (0~6)</param>
    private void UpdateFloorSprite(int level)
    {
        if (_floorSp == null || floorSprite == null)
            return;
            
        // 레벨을 0~6 범위로 클램프
        int clampedLevel = Mathf.Clamp(level, 0, 6);
        
        // 배열 범위 확인 후 스프라이트 변경 (크로스페이드)
        if (clampedLevel < floorSprite.Length && floorSprite[clampedLevel] != null)
        {
            var target = floorSprite[clampedLevel];
            if (_floorSp.sprite == target) return;
            StartFloorSpriteCrossfade(target);
        }
    }

    bool HasMissingTotemBuff()
    {
        if (Managers.buffManager == null || totemBuffProfile == null || totemBuffProfile.Buffs == null)
            return false;

        IReadOnlyList<TotemBuffEntry> buffs = totemBuffProfile.Buffs;
        for (int i = 0; i < buffs.Count; i++)
        {
            if (buffs[i].GetValue(TotemLevel) != 0f &&
                (i >= totemGlobalBuffHandles.Count || !totemGlobalBuffHandles[i].IsValid))
                return true;
        }

        return false;
    }

    void SyncTotemBuffToManager(int level)
    {
        if (Managers.buffManager == null || totemBuffProfile == null || totemBuffProfile.Buffs == null)
            return;

        IReadOnlyList<TotemBuffEntry> buffs = totemBuffProfile.Buffs;
        while (totemGlobalBuffHandles.Count > buffs.Count)
        {
            int lastIndex = totemGlobalBuffHandles.Count - 1;
            GlobalBuffSourceHandle handle = totemGlobalBuffHandles[lastIndex];
            if (handle.IsValid)
                Managers.buffManager.RemoveGlobalBuff(handle);
            totemGlobalBuffHandles.RemoveAt(lastIndex);
        }

        while (totemGlobalBuffHandles.Count < buffs.Count)
            totemGlobalBuffHandles.Add(GlobalBuffSourceHandle.Invalid);

        for (int i = 0; i < buffs.Count; i++)
        {
            float value = buffs[i].GetValue(level);
            GlobalBuffSourceHandle handle = totemGlobalBuffHandles[i];

            if (value == 0f)
            {
                if (handle.IsValid)
                    Managers.buffManager.RemoveGlobalBuff(handle);
                totemGlobalBuffHandles[i] = GlobalBuffSourceHandle.Invalid;
                continue;
            }

            if (!handle.IsValid || !Managers.buffManager.UpdateGlobalBuffValue(handle, value))
                totemGlobalBuffHandles[i] = Managers.buffManager.ApplyGlobalBuff(buffs[i].CreateDescriptor(level));
        }
    }


    /// <summary>
    /// 바닥 스프라이트를 페이드 크로스페이드로 전환
    /// </summary>
    private void StartFloorSpriteCrossfade(Sprite target)
    {
        if (_floorSp == null)
            return;

        // 페이드 렌더러가 없거나, 페이드 시간이 0이면 즉시 교체
        if (_fadeFloorSp == null || floorFadeDuration <= 0f)
        {
            _floorSp.sprite = target;
            var c = _floorSp.color; c.a = 1f; _floorSp.color = c;
            return;
        }

        // 진행 중인 페이드가 있으면 정지 후 초기화
        if (_floorFadeRoutine != null)
        {
            StopCoroutine(_floorFadeRoutine);
            _floorFadeRoutine = null;
            var c1 = _floorSp.color; c1.a = 1f; _floorSp.color = c1;
            var c2 = _fadeFloorSp.color; c2.a = 0f; _fadeFloorSp.color = c2;
        }

        _floorFadeRoutine = StartCoroutine(CoFloorSpriteCrossfade(target));
    }

    private IEnumerator CoFloorSpriteCrossfade(Sprite target)
    {
        if (target == null)
        {
            _floorFadeRoutine = null;
            yield break;
        }

        var prevSprite = _floorSp.sprite;

        // 초기 알파 상태 설정
        var cFloor = _floorSp.color; cFloor.a = 1f; _floorSp.color = cFloor;
        var cFade = _fadeFloorSp.color; cFade.a = 0f; _fadeFloorSp.color = cFade;

        // 타겟 스프라이트를 페이드 렌더러에 설정
        _fadeFloorSp.sprite = target;

        float d = Mathf.Max(0.0001f, floorFadeDuration);
        float t = 0f;
        while (t < d)
        {
            t += Time.deltaTime;
            float a = Mathf.Clamp01(t / d);

            // 바닥: 1 -> 0, 페이드: 0 -> 1
            cFloor.a = 1f - a; _floorSp.color = cFloor;
            cFade.a = a; _fadeFloorSp.color = cFade;

            yield return null;
        }

        // 최종 스왑: 바닥이 타겟을 가지며 알파 1, 페이드는 이전 스프라이트로 알파 0
        _floorSp.sprite = target;
        cFloor.a = 1f; _floorSp.color = cFloor;

        _fadeFloorSp.sprite = prevSprite;
        cFade.a = 0f; _fadeFloorSp.color = cFade;

        _floorFadeRoutine = null;
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        UnityEditor.Handles.Label(transform.position + Vector3.up,
            $"Totem: {TotemActivePoint:0.0}/{maxTotemPoint:0.0}\n" +
            $"Activators: {_activators.Count}\n" +
            $"Guards: {_guards.Count}");
    }
#endif
}
