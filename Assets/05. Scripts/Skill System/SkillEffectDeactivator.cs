using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 발동 이펙트가 있는 스킬의 이펙트 애니메이션에 이벤트 등록, 애니메이션이 끝나면 이펙트 비활성화되도록 하기 위한 코드
public class SkillEffectDeactivator : MonoBehaviour
{
    public void Deactivate()
    {
        gameObject.SetActive(false);
    }
}
