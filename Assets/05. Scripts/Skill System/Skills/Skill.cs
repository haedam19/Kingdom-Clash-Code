using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// <para>
/// 스킬의 활성화 여부, 시작 및 종료시 연산, 동작의 진행 흐름을 관리합니다.
/// </para>
/// SkillSet의 자식 오브젝트에 부착하세요.
/// </summary>
public class Skill : MonoBehaviour
{
    static string[] playerTeamTags = new string[] { "Player", "minion", "building" };
    static string[] enemyTeamTags = new string[] { "enemy" };

    [HideInInspector]
    public enum Team { Unknown, Player, Enemy }
    public Team team;

    [HideInInspector]
    public UnitController controller;
    [HideInInspector]
    public SkillManager manager;

    [HideInInspector]
    public bool isActive;
    [HideInInspector]
    public bool isProceedable;

    [HideInInspector]
    protected SkillPiece currentAction;
    [HideInInspector]
    protected int currentActionIndex;

    [HideInInspector]
    public GameObject target;

    // Lock Management Fields
    [SerializeField]
    protected bool needSkillLock = true;
    [SerializeField]
    protected bool needControlLock = true;
    
    protected bool isSkillLockAcquired = false;
    protected bool isControlLockAcquired = false;

    [SerializeField]
    public List<string> skillSound;

    public AudioSource audioSrc;

    protected virtual void Awake()  
    {
        controller = transform.parent.parent.GetComponent<UnitController>();
        manager = GetComponentInParent<SkillManager>();
        team = GetTeam(controller.tag);
        isActive = false;
    }

    // Update is called once per frame
    protected virtual void Update()
    {
        if (isActive)
        {
            currentAction.ActionUpdate();
        }
    }

    protected virtual void FixedUpdate()
    {
        if (isActive)
        {
            currentAction.ActionFixedUpdate();
        }
    }

    #region TriggerAndCollision
    protected virtual void OnTriggerEnter2D(Collider2D other)
    {
        currentAction.TriggerEnter(other);

    }
    protected virtual void OnTriggerExit2D(Collider2D other)
    {
        currentAction.TriggerExit(other);
    }
    protected virtual void OnTriggerStay2D(Collider2D other)
    {
        currentAction.TriggerStay(other);
    }
    protected virtual void OnCollisionEnter2D(Collision2D collision)
    {
        currentAction.CollisionEnter(collision);
    }
    protected virtual void OnCollisionStay2D(Collision2D collision)
    {
        currentAction.CollisionStay(collision);
    }
    protected virtual void OnCollisionExit2D(Collision2D collision)
    {
        currentAction.CollisionExit(collision);
    }
    #endregion

    public virtual void TransitAction() { }

    public void LaunchSkill()
    {
        AcquireLock();
        this.InitializeSkill();
        isActive = true;
        currentAction.ActionEnter();
    }

    public virtual void InitializeSkill() { }

    public virtual void TerminateSkill()
    {
        ReleaseLock();
        isActive = false;
    }

    public virtual void ForceStopSkill()
    {
        currentAction.ActionForceStop();
        this.TerminateSkill();
    }

    #region LockControl
    private void AcquireLock()
    {
        if (needSkillLock)
        {
            if (manager)
                manager.LockSkills();
            else
                Debug.LogError("유닛에 SkillManager가 없습니다.");
        }
        if (needControlLock)
        {
            if(controller)
                controller.LockControl();
            else
                Debug.LogError("유닛에 character controller가 없습니다.");
        }
        isSkillLockAcquired = true;
        isControlLockAcquired = true;
    }

    private void AcquireControlLock()
    {
        Debug.Log("ControlLock을 획득하였습니다.");
        if (needControlLock)
        {
            if (controller)
                controller.LockControl();
            else
                Debug.LogError("유닛에 character controller가 없습니다.");
        }
        isControlLockAcquired = true;
    }

    private void AcquireSkillLock()
    {
        Debug.Log("Lock을 획득하였습니다.");
        if (needSkillLock)
        {
            if (manager)
                manager.LockSkills();
            else
                Debug.LogError("유닛에 SkillManager가 없습니다.");
        }
        isSkillLockAcquired = true;
    }

    protected void ReleaseLock()
    {
        // 스킬 시전 중 이미 Lock을 해제한 경우
        if (!isSkillLockAcquired && !isControlLockAcquired)
            return;

        if (needSkillLock)
        {
            if (manager)
                manager.UnlockSkills();
            else
                Debug.LogError("유닛에 SkillManager가 없습니다.");
        }
        if (needControlLock)
        {
            if (controller)
                controller.UnlockControl();
            else
                Debug.LogError("유닛에 character controller가 없습니다.");
        }
        isSkillLockAcquired = false;
        isControlLockAcquired= false;
    }
    protected void ReleaseSkillLock()
    {
        // 스킬 시전 중 이미 Lock을 해제한 경우
        if (!isSkillLockAcquired)
            return;

        if (needSkillLock)
        {
            if (manager)
                manager.UnlockSkills();
            else
                Debug.LogError("유닛에 SkillManager가 없습니다.");
        }
        isSkillLockAcquired = false;
    }
    protected void ReleaseControlLock()
    {
        // 스킬 시전 중 이미 Lock을 해제한 경우
        if (!isControlLockAcquired)
            return;

        if (needControlLock)
        {
            if (controller)
                controller.UnlockControl();
            else
                Debug.LogError("유닛에 character controller가 없습니다.");
        }
        isControlLockAcquired = false;
    }
    #endregion

    public virtual void PlaySound()
    {
        Managers.soundManager.PlayEffectSound(skillSound[currentActionIndex], audioSrc);
    }

    static public Team GetTeam(string tag)
    {
        for (int i = 0; i < playerTeamTags.Length; i++)
        {
            if (tag == playerTeamTags[i])
                return Team.Player;
        }

        for (int i = 0;i < enemyTeamTags.Length; i++)
        {
            if (tag == enemyTeamTags[i])
                return Team.Enemy;
        }

        return Team.Unknown;
    }
}
