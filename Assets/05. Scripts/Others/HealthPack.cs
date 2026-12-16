using UnityEngine;
using UnityEngine.UI;

public class HealthPack : MonoBehaviour
{
    private enum HealOp { FixAmount, PercentMaximumHealth }
    private enum State { Charging, Ready, Inactive }

    [Header("References")]
    [SerializeField] private TurretController owner; // 소유 포탑이 없으면 항상 사용 가능
    [SerializeField] private Collider2D col;
    [SerializeField] private Sprite activeFloor;
    [SerializeField] private Sprite inactiveFloor;
    [SerializeField] private Color activeColor = Color.white;
    [SerializeField] private Color inactiveColor = Color.white;
    [SerializeField] private SpriteRenderer floorSR;
    [SerializeField] private CircularProgressIndicator cooldownIndicator;
    [SerializeField] private GameObject item;
    [SerializeField] private AudioClip pickupSound;
    [SerializeField] private BuildingIconColorSetter iconColorSetter;

    [Header("Config")]
    [SerializeField] private HealOp op = HealOp.FixAmount;
    [SerializeField, Min(0f)] private float healValue = 50f;
    [SerializeField, Min(0f)] private float cooldown = 120f;

    private bool initializationAttempted;
    private bool initialized;
    private bool requiresOwner;
    private TurretController subscribedOwner;
    private State state = State.Inactive;
    private float remainCooldown;
    private int lastPickupFrame = -1;

    private bool CanOperate => initialized &&
        (!requiresOwner || (owner != null && owner.isAlive));

    private void Start()
    {
        if (initializationAttempted)
            return;

        initializationAttempted = true;
        initialized = Init();
        if (!initialized)
        {
            Debug.LogWarning($"[HealthPack] {name}: 필수 참조 또는 설정이 잘못되어 영구 비활성화합니다.", this);
            Deactivate();
            return;
        }

        SubscribeOwner();
        SynchronizeOwner();
    }

    private void OnEnable()
    {
        if (!initialized)
            return;

        PositionIndicator();
        SubscribeOwner();
        SynchronizeOwner();
    }

    private void OnDisable()
    {
        UnsubscribeOwner();
        Deactivate();
    }

    private void OnDestroy()
    {
        UnsubscribeOwner();
    }

    private void Update()
    {
        if (!CanOperate)
        {
            if (state != State.Inactive)
                Deactivate();
            return;
        }

        AdvanceCooldown(Time.deltaTime);
    }

    private bool Init()
    {
        if (activeFloor == null || inactiveFloor == null || floorSR == null ||
            col == null || item == null || item == gameObject ||
            cooldownIndicator == null || !cooldownIndicator.IsValid ||
            !IsFiniteNonNegative(cooldown) || !IsFiniteNonNegative(healValue) ||
            (op != HealOp.FixAmount && op != HealOp.PercentMaximumHealth))
            return false;

        requiresOwner = owner != null;
        col.isTrigger = true;
        UseSharedCanvas();
        PositionIndicator();
        return true;
    }

    private static bool IsFiniteNonNegative(float value)
    {
        return value >= 0f && !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private void SubscribeOwner()
    {
        if (!initialized || owner == null || subscribedOwner != null)
            return;

        subscribedOwner = owner;
        subscribedOwner.OnDied += Deactivate;
        subscribedOwner.OnRevived += Charge;
    }

    private void UnsubscribeOwner()
    {
        if (subscribedOwner != null)
        {
            subscribedOwner.OnDied -= Deactivate;
            subscribedOwner.OnRevived -= Charge;
        }
        subscribedOwner = null;
    }

    private void SynchronizeOwner()
    {
        if (CanOperate)
            Charge();
        else
            Deactivate();
    }

    private void UseSharedCanvas()
    {
        Canvas sharedCanvas = null;
        if (transform.parent != null)
        {
            Canvas[] ancestors = transform.parent.GetComponentsInParent<Canvas>();
            foreach (Canvas ancestor in ancestors)
            {
                if (ancestor.isActiveAndEnabled)
                {
                    sharedCanvas = ancestor;
                    break;
                }
            }
        }

        if (sharedCanvas == null || sharedCanvas.renderMode != RenderMode.WorldSpace)
            return;

        // UI 계층은 유지하고, 초기화할 때 자체 Canvas와 종속 컴포넌트만 제거합니다.
        RemoveLocalCanvasComponent(cooldownIndicator.GetComponent<GraphicRaycaster>());
        RemoveLocalCanvasComponent(cooldownIndicator.GetComponent<CanvasScaler>());
        RemoveLocalCanvasComponent(cooldownIndicator.GetComponent<Canvas>());
    }

    private static void RemoveLocalCanvasComponent(Behaviour component)
    {
        if (component == null)
            return;

        if (Application.isPlaying)
            Destroy(component);
        else
            DestroyImmediate(component);
    }

    private void PositionIndicator()
    {
        cooldownIndicator.transform.position = transform.position + Vector3.up * 3f;
    }

    private void AdvanceCooldown(float deltaTime)
    {
        if (!CanOperate || state != State.Charging)
            return;

        remainCooldown = Mathf.Max(0f, remainCooldown - Mathf.Max(0f, deltaTime));
        cooldownIndicator.Set(cooldown > 0f ? 1f - remainCooldown / cooldown : 1f);
        if (remainCooldown <= 0f)
            Ready();
    }

    private void Ready()
    {
        if (!CanOperate)
            return;

        state = State.Ready;
        if (iconColorSetter != null)
            iconColorSetter.SetActive();
        remainCooldown = 0f;
        floorSR.sprite = activeFloor;
        floorSR.color = activeColor;
        item.SetActive(true);
        cooldownIndicator.ShowOff();
        col.enabled = true;
    }

    private void Charge()
    {
        if (!CanOperate || !isActiveAndEnabled)
            return;

        state = State.Charging;
        if (iconColorSetter != null)
            iconColorSetter.SetActive();
        floorSR.sprite = activeFloor;
        floorSR.color = activeColor;
        col.enabled = false;
        item.SetActive(false);
        remainCooldown = cooldown;
        cooldownIndicator.Set(0f);
        cooldownIndicator.ShowOn();
        if (remainCooldown <= 0f)
            Ready();
    }

    // 초기화 실패 시에도 누락된 참조로 예외를 발생시키지 않고 정지합니다.
    private void Deactivate()
    {
        state = State.Inactive;
        if (iconColorSetter != null)
            iconColorSetter.SetInactive();
        remainCooldown = 0f;
        if (floorSR != null)
        {
            if (inactiveFloor != null)
                floorSR.sprite = inactiveFloor;
            floorSR.color = inactiveColor;
        }
        if (col != null)
            col.enabled = false;
        if (item != null && item != gameObject)
            item.SetActive(false);
        if (cooldownIndicator != null)
        {
            cooldownIndicator.Set(0f);
            cooldownIndicator.ShowOff();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!CanOperate || !isActiveAndEnabled || state != State.Ready ||
            collision == null || lastPickupFrame == Time.frameCount)
            return;

        PlayerController player = collision.GetComponentInParent<PlayerController>();
        if (player == null || !player.isAlive || player.health <= 0f)
            return;

        float amount = op == HealOp.PercentMaximumHealth
            ? player.MaxHealth * (healValue * 0.01f)
            : healValue;
        // 여러 콜라이더 또는 쿨다운 0인 경우에도 같은 프레임의 중복 획득을 방지합니다.
        lastPickupFrame = Time.frameCount;
        player.Heal(amount);
        if (pickupSound != null && AudioManager.Instance != null)
            AudioManager.Instance.Play(AudioChannel.SFX, pickupSound, startTime: 0.1f, followTarget: player.transform);
        Charge();
    }
}
