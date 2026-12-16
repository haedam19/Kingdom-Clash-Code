using StatSystem;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class NexusController : UnitController, IMinionSpawnStatSource
{
    private const float DefaultMinionSpawnInterval = 20f;
    private const int DefaultMinionSpawnCountPerLane = 3;
    private const int MinMinionCountPerLane = 1;
    private const int MaxMinionCountPerLane = 5;

    [SerializeField] private NexusStatConfig statConfig;

    public NexusStatConfig StatConfig => statConfig;

    [Header("체력바")]
    public Image hpFill;
    private float hpFillValue;

    [Header("피격 경고 및 파괴 잔해")]
    public GameObject warningIcon;
    public GameObject towerIcon;
    public GameObject wreckage;
    [HideInInspector] public Animator warningAnim;
    [HideInInspector] public AudioSource AudioSource;
    [HideInInspector] public float warningtime = 10f;
    [HideInInspector] public float curWarningTime = 10f;

    private bool isPlayingClip;
    private bool isDestroyed;

    protected override void Awake()
    {
        base.Awake();

        if (warningIcon != null)
        {
            warningAnim = warningIcon.GetComponent<Animator>();
            AudioSource = warningIcon.GetComponent<AudioSource>();
            warningIcon.SetActive(false);
        }

        isStunable = false;
    }

    void Update()
    {
        ApplyHealthRegen();
        if (health > MaxHealth)
            health = MaxHealth;

        UpdateHealthBar();
        if (health <= 0f)
            Dead();

        curWarningTime += Time.deltaTime;
    }

    protected override void SetupStatComponent()
    {
        stat = GetComponent<NexusStatComponent>();
        if (stat == null)
            stat = gameObject.AddComponent<NexusStatComponent>();

        if (statConfig == null)
            Debug.LogError($"[NexusController]{gameObject.name}: statConfig is null. NexusStatComponent initialization failed.");
        else if (!stat.Init(statConfig))
            Debug.LogError($"[NexusController]{gameObject.name}: Failed to initialize NexusStatComponent.");
    }

    public void UpdateHealthBar()
    {
        if (hpFill == null || MaxHealth <= 0f)
            return;

        hpFillValue = Mathf.Lerp(Mathf.Clamp01(health / MaxHealth), hpFill.fillAmount, 0.7f);
        hpFill.fillAmount = hpFillValue;

        if (hpFillValue > 0.75f)
            hpFill.color = new Color32(0, 255, 0, 255);
        else if (hpFillValue > 0.5f)
            hpFill.color = new Color32(255, 242, 0, 255);
        else if (hpFillValue > 0.25f)
            hpFill.color = new Color32(255, 136, 0, 255);
        else if (hpFillValue > 0f)
            hpFill.color = new Color32(255, 0, 0, 255);
    }

    public override void TakeDamage(float damage, UnitController attacker = null)
    {
        if (isDestroyed || isInvincible)
            return;

        health = Mathf.Max(health - damage, 0f);
        if (attacker != null)
            lastAttacker = attacker;

        if (curWarningTime >= warningtime)
            IsAttacked();

        if (attacker == null || stat == null)
            return;

        stat.TryGetStat(new StatKey(StatCategory.SpecialAbility, Stat.DamageReflectionChance), out float chance);
        if (Random.Range(0f, 100f) > chance)
            return;

        stat.TryGetStat(new StatKey(StatCategory.SpecialAbility, Stat.DamageReflectionRate), out float rate);
        attacker.TakeDamage(damage * rate / 100f);
    }

    public override float GetCooldownValue(int idx)
    {
        Debug.LogWarning("[NexusController] GetCooldownValue was called. Nexus does not have abilities.");
        return -1f;
    }

    public override void Move() { }

    protected override void HandleInput() { }

    public float MinionSpawnInterval
    {
        get
        {
            if (stat != null && stat.TryGetStat(new StatKey(StatCategory.Spawn, Stat.MinionSpawnInterval), out float interval))
                return Mathf.Max(interval, 0.1f);

            return DefaultMinionSpawnInterval;
        }
    }

    public int MinionSpawnCountPerLane
    {
        get
        {
            if (stat != null && stat.TryGetStat(new StatKey(StatCategory.Spawn, Stat.MinionSpawnCountPerLane), out int count))
                return Mathf.Clamp(count, MinMinionCountPerLane, MaxMinionCountPerLane);

            return DefaultMinionSpawnCountPerLane;
        }
    }

    private void ApplyHealthRegen()
    {
        if (stat == null)
            return;

        stat.TryGetStat(new StatKey(StatCategory.BaseStat, Stat.HealthRegen), out float regenPercent);

        if (regenPercent <= 0f || health <= 0f || health >= MaxHealth)
            return;

        float regenAmount = MaxHealth * (regenPercent * 0.01f) * Time.deltaTime;
        if (regenAmount <= 0f)
            return;

        health = Mathf.Min(MaxHealth, health + regenAmount);
    }

    protected override void DeadImpl()
    {
        if (isDestroyed)
            return;

        isDestroyed = true;
        IsAttacked();

        if (wreckage != null)
            Instantiate(wreckage, transform.position, Quaternion.identity);

        Managers.Instance?.Lose();
        Destroy(gameObject);
    }

    private void IsAttacked()
    {
        if (warningIcon == null || isPlayingClip)
            return;

        curWarningTime = 0f;

        if (towerIcon != null)
            towerIcon.SetActive(false);

        warningIcon.SetActive(true);
        warningAnim?.SetTrigger("IsWarning");
        StartCoroutine(PlayWarningClip());
    }

    private IEnumerator PlayWarningClip()
    {
        isPlayingClip = true;

        int count = 0;
        while (count < 2)
        {
            if (gameObject.activeSelf && Managers.soundManager != null && AudioSource != null)
            {
                var groups = Managers.soundManager.audioMixer.FindMatchingGroups("SFX");
                if (groups.Length > 0)
                    AudioSource.outputAudioMixerGroup = groups[0];

                Managers.soundManager.PlaySourceSystemSound("Turret_Warning", AudioSource);
                yield return new WaitForSeconds(Managers.soundManager.GetSystemSoundClipLength("Turret_Warning"));
            }
            else
            {
                yield return null;
            }

            count++;
        }

        if (towerIcon != null)
            towerIcon.SetActive(true);

        if (warningIcon != null)
            warningIcon.SetActive(false);

        isPlayingClip = false;
    }
}
