using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// �÷��̾ ���� �� �浹�ϸ� ������ŵ�ϴ�. �� ���� Root Object�� ������ ����ϼ���.
/// </summary>
public class Baldemail : MonoBehaviour
{
    bool isActive = true;

    [SerializeField] float stuntime;
    [SerializeField] float damage;
    [SerializeField] float cooldown;
    [SerializeField] AIAudio counterAttackAudio;

    void Start()
    {
        if (stuntime <= 0 || cooldown <= 0)
        {
            Debug.LogError("Baldemail: stuntime and cooldown must be greater than zero.");
            isActive = false;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!isActive)
            return;

        if (collision.gameObject.CompareTag("Player"))
        {
            var player = collision.gameObject.GetComponent<PlayerController>();
            if (player!= null)
            {
                Debug.Log("Baldemail: Player collided with Baldemail.");
            }
            if (player != null && player.IsDashing)
            {
                if (damage > 0)
                    player.TakeDamage(damage);
                player.Stun(stuntime);
                if (counterAttackAudio != null)
                    counterAttackAudio.PlayHit();
                isActive = false;

                Invoke("Enable", cooldown);
            }
        }
    }

    private void Enable()
    {
        isActive = true;
    }
}
