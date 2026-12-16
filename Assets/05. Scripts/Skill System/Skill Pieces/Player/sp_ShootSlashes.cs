using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using StatSystem;

public class sp_ShootSlashes : SkillPiece
{
    public int bulletShootCount;
    public int bulletPalletCount;
    public float shootInterval;
    public float bulletLifeTime;
    public float bulletSpeed;
    public int bulletPenentration = -1;
    public float bulletDamage;

    Vector2 targetPosition;

    private GameObject bulletPrefab;
    private Transform bulletRoot;
    private PlayerController playerCtrl;
    private Queue<spf_SlashShot> bulletPool = new Queue<spf_SlashShot>();
    private int poolCapacity;
    private Coroutine shootRoutine;
    private AudioClip slashSound;

    public sp_ShootSlashes(Skill _skill, GameObject bulletPrefab, GameObject _target, int _bulletShootCount, int _bulletPalletCount, float _shootInterval, float _bulletLifeTime, float _bulletSpeed, AudioClip slashSound)
        : base(_skill)
    {
        this.bulletPrefab = bulletPrefab;
        this.slashSound = slashSound;
        bulletShootCount = _bulletShootCount;
        bulletPalletCount = _bulletPalletCount;
        shootInterval = _shootInterval;
        bulletLifeTime = _bulletLifeTime;
        bulletSpeed = _bulletSpeed;
        bulletRoot = GameObject.Find("SlashRoot").transform;
        playerCtrl = skill.controller as PlayerController;
        if (playerCtrl == null)
            Debug.LogError("SootSlashes 액션의 주체가 되는 Playercontroller를 찾을 수 없습니다.");

        EnsureBulletPoolCapacity(bulletShootCount * bulletPalletCount);
    }

    public override void ActionEnter()
    {
        if (playerCtrl == null || !playerCtrl.stat.TryGetStat(new StatKey(StatCategory.SkillR, Stat.Level), out int level))
        {
            Debug.LogError("[sp_ShootSlashes] Failed to get R skill level from player stats.");
            skill.TransitAction();
            return;
        }

        PlayerStatComponent playerStat = playerCtrl.stat as PlayerStatComponent;
        if (playerStat == null)
        {
            Debug.LogError("[sp_ShootSlashes] Failed to cast player stat component.");
            skill.TransitAction();
            return;
        }

        PlayerRSpec rSpec = playerStat.GetPlayerRSpecPayload(level);
        bulletShootCount = rSpec.shotCounts;
        bulletPenentration = Mathf.RoundToInt(rSpec.penetration);
        bulletDamage = rSpec.damage;

        // 보유 골드 비례 추가 데미지 (렐릭 효과). 시전 시점의 보유 골드를 기준으로 계산됨.
        if (!playerCtrl.stat.TryGetStat<float>(new StatKey(StatCategory.Economy, Stat.GoldBasedBonusDamageRate), out float goldBasedBonusDamageRate))
            Debug.LogError("[sp_ShootSlashes] Failed to get gold based bonus damage rate stat from player.");
        bulletDamage += Managers.goldManager.Balance * goldBasedBonusDamageRate;

        EnsureBulletPoolCapacity(bulletShootCount * bulletPalletCount);

        skill.controller.flipControlledBySkill = true;
        skill.controller.anim.SetBool("SkillR", true);
        shootRoutine = skill.StartCoroutine(ShootBulletWhileMoving());
    }
    public override void ActionUpdate()
    {
        Vector2 dir = targetPosition - (Vector2)skill.transform.position;
        skill.controller.FlipSpritesBySkill(dir.x > 0f);
    }

    public override void ActionExit()
    {
        shootRoutine = null;
        RestoreControllerState();
        skill.TransitAction();
    }

    public override void ActionForceStop()
    {
        if (shootRoutine != null)
        {
            skill.StopCoroutine(shootRoutine);
            shootRoutine = null;
        }

        RestoreControllerState();
    }

    private void RestoreControllerState()
    {
        skill.controller.flipControlledBySkill = false;
        skill.controller.anim.SetBool("SkillR", false);
    }

    private IEnumerator ShootBulletWhileMoving()
    {
        for (int i = 0; i < bulletShootCount; i++)
        {
            Shoot();
            yield return new WaitForSeconds(shootInterval);
        }
        ActionExit();
    }

    // Shoots the bullet and manages its lifetime
    private void Shoot()
    {
        for (int i = 0; i < bulletPalletCount; i++)
        {
            if (bulletPool.Count > 0)
            {
                spf_SlashShot bullet = bulletPool.Dequeue();

                targetPosition = skill.target != null ? (Vector2)skill.target.transform.position : Vector2.zero;

                bullet.setBulletSpec((Vector2)skill.transform.position, targetPosition, bulletSpeed, bulletPenentration, bulletDamage);
                bullet.gameObject.SetActive(true);

                if (slashSound != null && AudioManager.Instance != null)
                    AudioManager.Instance.Play(AudioChannel.SFX, slashSound,
                        volume: 0.5f,
                        followTarget: skill.controller.transform);

                // Manages the bullet's lifetime externally
                skill.StartCoroutine(HandleBulletLifetime(bullet));
            }
            else
            {
                Debug.LogWarning("źȯ Ǯ�� ��� �ֽ��ϴ�!");
                break;
            }
        }
    }

    private IEnumerator HandleBulletLifetime(spf_SlashShot bullet)
    {
        yield return new WaitForSeconds(bulletLifeTime);
        bullet.gameObject.SetActive(false); // Disable the bullet
        bulletPool.Enqueue(bullet); // Re-enqueue the bullet into the pool
    }

    private void EnsureBulletPoolCapacity(int requiredCount)
    {
        while (poolCapacity < requiredCount)
        {
            GameObject bullet = Object.Instantiate(bulletPrefab);
            bullet.transform.SetParent(bulletRoot);
            bullet.SetActive(false);

            spf_SlashShot bulletScript = bullet.GetComponent<spf_SlashShot>();
            bulletScript.player = playerCtrl;
            bulletPool.Enqueue(bulletScript);
            poolCapacity++;
        }
    }

    
}
