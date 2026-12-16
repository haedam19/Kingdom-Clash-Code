using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using BuffSystem;
using StatSystem;

public class AccelField : MonoBehaviour
{
    [SerializeField] private BuffOperation buffOperation;
    [SerializeField] private float buffValue;
    BuffDescriptor descriptor;

    // Cache Fields
    BuffInstanceHandle buffHandle = BuffInstanceHandle.Invalid;
    BuffController playerBuffCtrl;

    private void Awake()
    {
        descriptor = new BuffDescriptor();
        descriptor.displayName = "Underground Passage";
        descriptor.buffTarget = BuffTarget.NotSpecified;
        descriptor.buffType = BuffType.LogicDriven;
        descriptor.buffCategory = StatCategory.BaseStat;
        descriptor.buffStat = Stat.MovementSpeed;
        descriptor.buffOperation = buffOperation;
        descriptor.value = buffValue;
        descriptor.duration = 0f;
    }

    private void Update()
    {
        if (buffHandle.IsValid)
        {
            if (playerBuffCtrl == null || !playerBuffCtrl.isActiveAndEnabled)
            {
                Debug.LogWarning("플레이어 버프 컨트롤러가 유효하지 않지만 버프 핸들이 유효합니다. 버프 컨트롤러 측에서는 버프가 해제되었을 수 있으므로 버프 핸들을 무효화합니다.");
                ClearCache();
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!buffHandle.IsValid && playerBuffCtrl == null && collision.gameObject.CompareTag("Player"))
        {
            playerBuffCtrl = collision.GetComponent<BuffController>();
            if (playerBuffCtrl != null)
            {
                ApplyBuff();
            }

        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            if (buffHandle.IsValid && collision.GetComponent<BuffController>() == playerBuffCtrl)
            {
                RemoveBuff();
            }
        }
    }

    private void OnDisable()
    {
        if (buffHandle.IsValid)
            RemoveBuff();
    }

    private void ApplyBuff()
    {
        if (!Managers.buffManager)
        {
            ClearCache();
            return;
        }

        buffHandle = Managers.buffManager.ApplyLogicDrivenBuff(descriptor, playerBuffCtrl);
        if (buffHandle.IsValid)
        {
            // TODO: 버프 아이콘 띄우기 등 버프 적용 관련 이벤트
        }
        else
        {
            ClearCache();
            Debug.LogError("[AccelField] 가속 버프 적용에 실패했습니다.");
        }
    }

    private void RemoveBuff()
    {
        if (!Managers.buffManager)
            return;

        bool success = Managers.buffManager.RemoveLogicDrivenBuff(buffHandle);
        if (!success)
            Debug.LogError("[AccelField] 가속 버프 해제가 실패했습니다.");

        ClearCache();
    }

    private void ClearCache()
    {
        buffHandle = BuffInstanceHandle.Invalid;
        playerBuffCtrl = null;
        // TODO: 버프 아이콘 띄우기 등 버프 적용 관련 이벤트 원상복구
    }
}
