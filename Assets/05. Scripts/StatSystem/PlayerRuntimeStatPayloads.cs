using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace StatSystem
{
    public struct PlayerDashAttackSpec
    {
        public float damage;
        public float distance;
        public float duration;
        public float cooldown;
    }

    public struct PlayerQSpec
    {
        public int level;
        public float damageBonusRate;
        public float moveSpeedBonusRate;
        public float attackSpeedBonusRate;
        public float duration;
        public float cooldown;
    }

    public struct PlayerWSpec
    {
        public int level;
        public float damage;
        public float distance;
        public float duration;
        public float cooldown;
    }

    public struct PlayerESpec
    {
        public int level;
        public float damage;
        public float mainTargetDamageRate;
        public float stunTime;
        public float cooldown;
    }

    public struct PlayerRSpec
    {
        public int level;
        public float damage;
        public int shotCounts;
        public float penetration;
        public float cooldown;
    }
}
