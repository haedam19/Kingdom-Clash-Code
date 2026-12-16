using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TurretBullet : MonoBehaviour
{
    private Vector2 direction = Vector2.zero;
    public UnitController target = null;
    public float damage;
    public float speed = 20f;
    [SerializeField] private Animator anim;
    [SerializeField] private AudioClip burstSFX;
    bool hit = false;

    void Update()
    {
        if (hit) return;

        bool targetValid = (target != null) && target.isAlive;

        if (targetValid)
        {
            direction = ((Vector2)(target.transform.position - transform.position)).normalized;
            float rotZ = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0, 0, rotZ);
            // transform.Translate(direction * Time.deltaTime * speed);
            transform.position += (Vector3)direction * speed * Time.deltaTime;
        }
        else
        {
            transform.Translate(direction * Time.deltaTime * speed);
            DestroyBullet();
        }
    }

    public void DestroyBullet()
    {
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.gameObject == target.gameObject)
        {
            hit = true;
            AudioManager.Instance.Play(AudioChannel.SFX, burstSFX, volume: 0.2f, followTarget: transform);
            transform.position = target.transform.position;
            transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            Transform spriteTransform = transform.Find("Sprite");
            spriteTransform.localPosition = Vector3.zero;
            anim.SetTrigger("Burst");
            target.TakeDamage(damage);
        }
    }
}
