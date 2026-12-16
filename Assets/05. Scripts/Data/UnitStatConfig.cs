using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 유닛의 스탯 base 값을 지정하는 scriptable object.
/// 
/// <para>
/// 일반 적 유닛, 미니언 등 가장 단순한 유닛의 초기화 데이터로 사용되거나,
/// 플레이어 등 더 복잡한 유닛의 초기화 데이터 클래스 정의를 위한 베이스 클래스로 사용.
/// </para>
/// 
/// <para>
/// 주의: 이 클래스는 런타임에 직접적으로 참조되지 않음.
/// StatComponentBase를 상속한 컴포넌트에서 이 클래스를 참조하여 초기값을 가져오는 방식으로 사용할 것.
/// </para>
/// </summary>
//[CreateAssetMenu(fileName = "UnitStatConfig", menuName = "Game/Unit Stat Config")]
public class UnitStatConfig : ScriptableObject
{
    [Header("Metadata")]
    [TextArea(2, 10)] private string decription; // 실제 객체에 대한 설명을 쓸 경우 인스펙터에서 이 필드를 이용

    [Header("Base Stats")]
    public int TargetingPriority; // 높을수록 우선순위 높음
    public float BaseMaxHealth;
    public float BaseHealthRegen;

    [Header("Movement")]
    public bool IsMovable = true; // false 설정시 자리에 고정된 유닛으로 취급
    public float BaseMovementSpeed;

    [Header("BasicAttack")]
    public bool IsArmed = true; // false 설정시 공격 기능이 없는 유닛으로 취급
    public float BaseBasicAttackDamage;
    public float BaseBasicAttackRange;
    public float BaseBasicAttackSpeed;
}
