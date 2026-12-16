using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class KillCountTicket : MonoBehaviour
{
    private void OnDestroy()
    {
        // Instance getter는 없으면 재생성해버리므로 파괴 콜백에서는 생성 없는 조회를 쓴다
        if (Managers.HasInstance)
            Managers.Instance.CurrentKillCount++;
    }
}
