using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "AI Stat Config", menuName = "Game/AI Stat Config")]
public class AIStatConfig : UnitStatConfig
{
    [Header("Economy")]
    public float BaseCost;
}
