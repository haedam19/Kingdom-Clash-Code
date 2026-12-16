using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows a single status icon (highest-priority only) on the unit's forehead.
/// </summary>
public class StatusViewer : MonoBehaviour
{
    public enum STATUS { None = 0, Stun = 1, Slow = 2, Poisoned = 3 }

    [SerializeField] string animatorStatusParam = "StatusIndex";
    [SerializeField] Sprite[] statusDefaultSprites; // 상태별 기본 스프라이트 (애니메이션이 없는 경우 사용)

    readonly HashSet<STATUS> activeStatuses = new HashSet<STATUS>();
    STATUS currentShown = STATUS.None;

    SpriteRenderer spriteRenderer;
    Animator animator;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();

        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = null;
            spriteRenderer.enabled = false;
        }
    }

    // ============================================================
    // Public APIs
    // ===========================================================

    /// <summary>
    /// Toggle a status on/off. Highest-priority active status only is shown.
    /// </summary>
    public void SetStatus(STATUS status, bool active)
    {
        Debug.Log("SetStatus: " + status + " to " + active);
        if (status == STATUS.None)
            return;

        bool changed = false;

        if (active)
            changed = activeStatuses.Add(status);
        else
            changed = activeStatuses.Remove(status);

        if (changed)
            Refresh();
    }

    /// <summary>
    /// Clear every status immediately (e.g., on death).
    /// </summary>
    public void ClearAll()
    {
        if (activeStatuses.Count == 0 && currentShown == STATUS.None)
            return;

        activeStatuses.Clear();
        currentShown = STATUS.None;
        HideIcon();
    }

    // ============================================================
    // Private Methods
    // ============================================================

    void Refresh()
    {
        if (activeStatuses.Count == 0)
        {
            currentShown = STATUS.None;
            HideIcon();
            return;
        }

        STATUS next = GetHighestPriorityStatus();
        if (currentShown == next && spriteRenderer != null && spriteRenderer.enabled)
            return;

        currentShown = next;
        ShowIcon(next);
    }

    STATUS GetHighestPriorityStatus()
    {
        STATUS highest = STATUS.None;
        bool hasValue = false;

        foreach (STATUS status in activeStatuses)
        {
            if (!hasValue || (int)status < (int)highest)
            {
                highest = status;
                hasValue = true;
            }
        }

        return highest;
    }

    void ShowIcon(STATUS status)
    {
        if (status == STATUS.None)
        {
            HideIcon();
            return;
        }

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = true;

            if (statusDefaultSprites != null && (int)status < statusDefaultSprites.Length)
                spriteRenderer.sprite = statusDefaultSprites[(int)status];
        }

        if (animator != null)
            animator.SetInteger(animatorStatusParam, (int)status);
    }

    void HideIcon()
    {
        if (spriteRenderer != null)
        {
            spriteRenderer.enabled = false;
            spriteRenderer.sprite = null;
        }

        if (animator != null)
            animator.SetInteger(animatorStatusParam, (int)STATUS.None);
    }
}
