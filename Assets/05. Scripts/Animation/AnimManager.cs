using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IAnimManager
{
    void Idle();
    void Move();
    void Attack();
    void Dash();
    void StopDash();
    void Stun();
    void StunOver();
    void Dead();
}
