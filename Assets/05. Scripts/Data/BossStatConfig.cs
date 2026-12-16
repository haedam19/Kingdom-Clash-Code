using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Boss Stat Config", menuName = "Game/Boss Stat Config")]
public class BossStatConfig : AIStatConfig
{
    [Header("Skill 1")]
    public float Skill1Damage;
    public float Skill1Distance;
    public float Skill1Duration;
    public float Skill1Cooldown;

    [Header("Skill 2")]
    public float Skill2Damage;
    public float Skill2Distance;
    public float Skill2Cooldown;

    [Header("Skill 3")]
    public float Skill3Damage;
    public float Skill3Distance;
    public float Skill3Cooldown;
}
