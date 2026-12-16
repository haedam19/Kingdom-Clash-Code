using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Nexus Stat Config", menuName = "Game/Nexus Stat Config")]
public class NexusStatConfig : UnitStatConfig
{
    [Header("Spawn")]
    [Min(0.1f)] public float MinionSpawnInterval = 20f;
    [Range(1, 5)] public int MinionSpawnCountPerLane = 3;

    [Header("SpecialAbility")]
    public float DamageReflectionChance;
    public float DamageReflectionRate;
}
