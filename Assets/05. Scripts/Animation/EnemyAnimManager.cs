using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemyAnimManager : MonoBehaviour, IAnimManager
{
    private Animator animator;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    public void Idle() { animator.SetBool("isMoving", false); }
    public void Move() { animator.SetBool("isMoving", true); }
    public void Attack() { animator.SetTrigger("Attack"); }
    public void Dash() { }
    public void StopDash() { }
    public void Stun()
    { 
        animator.SetBool("Stun", true);
        animator.SetFloat("StunOffset", Random.Range(0.1f, 0.9f));
    }
    public void StunOver() { animator.SetBool("Stun", false); }

    public void Dead() { animator.SetTrigger("Dead"); }
}
