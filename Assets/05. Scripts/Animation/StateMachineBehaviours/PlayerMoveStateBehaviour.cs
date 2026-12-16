using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMoveStateBehaviour : StateMachineBehaviour
{
    GameObject playerRoot;
    SPUM_SpriteList _spriteOBj;

    // OnStateEnter is called when a transition starts and the state machine starts to evaluate this state
    override public void OnStateEnter(Animator animator, AnimatorStateInfo stateinfo, int layerindex)
    {
        if (_spriteOBj == null)
        {
            playerRoot = animator.transform.Find("Root").gameObject;
            _spriteOBj = playerRoot.GetComponent<SPUM_SpriteList>();
        }
        _spriteOBj.SetColor(new Color(0, 0, 0, 0));
    }

    // OnStateUpdate is called on each Update frame between OnStateEnter and OnStateExit callbacks
    //override public void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    
    //}

    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        if (_spriteOBj == null)
        {
            playerRoot = animator.transform.Find("Root").gameObject;
            _spriteOBj = playerRoot.GetComponent<SPUM_SpriteList>();
        }
        _spriteOBj.SetColor(new Color(1, 1, 1, 1));
    }

    // OnStateMove is called right after Animator.OnAnimatorMove()
    //override public void OnStateMove(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that processes and affects root motion
    //}

    // OnStateIK is called right after Animator.OnAnimatorIK()
    //override public void OnStateIK(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    //{
    //    // Implement code that sets up animation IK (inverse kinematics)
    //}
}
