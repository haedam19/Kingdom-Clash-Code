using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface IMinionSpawnStatSource
{
    float MinionSpawnInterval { get; }
    int MinionSpawnCountPerLane { get; }
}