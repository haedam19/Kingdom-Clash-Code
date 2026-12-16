using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Turret Stat Config", menuName = "Game/Turret Stat Config")]
public class TurretStatConfig : UnitStatConfig
{
    [Header("SpecialAbility")]
    public float DamageReflectionChance;
    public float DamageReflectionRate;
}
