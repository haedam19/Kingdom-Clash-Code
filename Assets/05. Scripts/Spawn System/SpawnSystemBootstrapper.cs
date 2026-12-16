using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpawnSystemBootstrapper : MonoBehaviour
{
    [Header("Mandatory Components")]
    [SerializeField] UnitAliasCatalog unitAliasCatalog = null;
    [SerializeField] ObjectPool objectPool = null;
    [SerializeField] UnitDirectory unitDirectory = null;

    [Header("Nullable Components")]
    [SerializeField] EnemySpawnManager enemySpawnManager = null;
    [SerializeField] MinionSpawnManager minionSpawnManager = null;
    [SerializeField] TutorialEnemySpawnManager tutorialEnemySpawnManager = null;
    [SerializeField] TutorialMinionSpawnManager tutorialMinionSpawnManager = null;
    [SerializeField] WaveEventOrchestrator waveEventOrchestrator = null;

    void Awake()
    {
        // UnitAliasCatalog and ObjectPool must be assigned and initialized before any spawn managers.
        unitAliasCatalog.SpawnSysInit();
        objectPool.SpawnSysInit();
        unitDirectory.SpawnSysInit();

        // Initialize all spawn managers.
        enemySpawnManager?.SpawnSysInit();
        minionSpawnManager?.SpawnSysInit();

        objectPool.BuildQueue();

        tutorialEnemySpawnManager?.SpawnSysInit();
        tutorialMinionSpawnManager?.SpawnSysInit();
        waveEventOrchestrator?.SpawnSysInit();
    }
}
