using Unity.VisualScripting;
using UnityEngine;
using StatSystem;

public class spf_SlashShot : MonoBehaviour
{
    [HideInInspector] public PlayerController player;

    [SerializeField]
    private Vector2 targetLocation;
    private float bulletSpeed = 40f;
    private int maxBulletPenetration = 2;
    private int currPenetration = 0;
    private float bulletDamage = 2;
    private Vector2 dir;

    [SerializeField]
    Collider2D bulletCollider;

    [SerializeField]
    GameObject effect;

    Animator animator;

    private void Awake()
    {
        animator = effect.GetComponent<Animator>();
    }

    void Update()
    {
        transform.position += (Vector3)dir * bulletSpeed * Time.deltaTime;
    }

    private void OnEnable()
    {
        bulletCollider.enabled = true;
        currPenetration = 0;
    }

    private void OnDisable()
    {
        bulletCollider.enabled = false;
        animator.SetTrigger("Exit");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("enemy"))
        {
            currPenetration++;
            other.transform.GetComponent<UnitController>().TakeDamage(bulletDamage, player);
            if (player)
            {
                if (!player.stat.TryGetStat<float>(new StatKey(StatCategory.SpecialAbility, Stat.HealthDrainRate), out float drainRate))
                    Debug.LogError("[spf_SlashShot] Failed to get drain rate stat from player.");

                player.health = Mathf.Min(player.MaxHealth
                    , player.health + drainRate * bulletDamage);
            }

            if (maxBulletPenetration != -1 && currPenetration >= maxBulletPenetration)
            {
                gameObject.SetActive(false); // Bullet hits its limit
            }
        }
    }

    // Bullet specification
    public void setBulletSpec(Vector2 currPos, Vector2 _target, float _speed = 45f, int _penetration = -1, float _damage = 1f)
    {
        this.transform.position = currPos;
        targetLocation = _target;
        dir = (targetLocation - (Vector2)transform.position).normalized;
        float rotZ = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0, 0, rotZ);
        bulletSpeed = _speed;
        maxBulletPenetration = _penetration;
        bulletDamage = _damage;
    }
}
