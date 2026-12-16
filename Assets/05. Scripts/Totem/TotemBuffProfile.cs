using System;
using System.Collections.Generic;
using BuffSystem;
using StatSystem;
using UnityEngine;

[Serializable]
public struct TotemBuffEntry
{
    public string displayName;
    public StatCategory category;
    public Stat stat;
    public BuffOperation operation;

    public float level1;
    public float level2;
    public float level3;
    public float level4;
    public float level5;
    public float level6;
    public float level7;

    public float GetValue(int level)
    {
        switch (level)
        {
            case 1: return level1;
            case 2: return level2;
            case 3: return level3;
            case 4: return level4;
            case 5: return level5;
            case 6: return level6;
            case 7: return level7;
            default: return 0f;
        }
    }

    public BuffDescriptor CreateDescriptor(int level)
    {
        return new BuffDescriptor
        {
            displayName = displayName,
            buffType = BuffType.Global,
            buffTarget = BuffTarget.Enemy,
            buffCategory = category,
            buffStat = stat,
            buffOperation = operation,
            value = GetValue(level),
            duration = 0f
        };
    }
}
[CreateAssetMenu(fileName = "TotemBuffProfile", menuName = "Game/Totem Buff Profile")]
public class TotemBuffProfile : ScriptableObject
{
    [SerializeField] private List<TotemBuffEntry> buffs = new List<TotemBuffEntry>();

    public IReadOnlyList<TotemBuffEntry> Buffs => buffs;
}
