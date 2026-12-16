using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAnimManager : MonoBehaviour, IAnimManager
{
    [SerializeField] Animator animator;
    [SerializeField] SPUM_SpriteList spriteList;
    [SerializeField] s_DashStomp _s_DashStomp;

    private void Awake()
    {
        if (!animator) animator = GetComponent<Animator>();
    }

    public void Idle() { animator.SetFloat("Speed", 0f); }
    public void Move() { animator.SetFloat("Speed", 1f); }
    public void Attack() { animator.SetTrigger("Att"); }
    public void Dash()
    {
        animator.SetBool("isDashing", true);
        //spriteList.SetColor(new Color(0, 0, 0, 0));
    }
    public void StopDash()
    {
        animator.SetBool("isDashing", false);
        //spriteList.SetColor(new Color(1, 1, 1, 1));
    }
    public void Stun() { }
    public void StunOver() { }
    public void Dead() { }

    public void Stomp()
    {
        _s_DashStomp.SetStompFlag(true);
    }

    public void Initialize()
    {
        PlayerController controller = GetComponentInParent<PlayerController>();
        StartCoroutine(controller.RespawnDone(0.5f));
    }
}
