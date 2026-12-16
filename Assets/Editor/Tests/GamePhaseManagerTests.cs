using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class GamePhaseManagerTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private readonly List<GameObject> objects = new List<GameObject>();
    private GamePhaseManager manager;

    [SetUp]
    public void SetUp()
    {
        manager = Create("PhaseManager").AddComponent<GamePhaseManager>();
    }

    [TearDown]
    public void TearDown()
    {
        for (int i = objects.Count - 1; i >= 0; i--)
            if (objects[i] != null)
                UnityEngine.Object.DestroyImmediate(objects[i]);
        objects.Clear();
    }

    [Test]
    public void NoBossReservations_NeverStartsFinalPhase()
    {
        manager.Initialize(Array.Empty<float>());
        Assert.AreEqual(0, manager.ScheduledBossCount);
        Assert.AreEqual(GamePhaseManager.Phase.Normal, manager.CurrentPhase);
        Assert.IsFalse(manager.CanSpawnBoss(0));
    }

    [Test]
    public void OneReservation_IsFinalEvenWithFirstBossType_AndStaysFinalAfterDeath()
    {
        manager.Initialize(new[] { 60f });
        AIController boss = CreateBoss();
        manager.RegisterBoss(0, boss);
        Assert.AreEqual(GamePhaseManager.Phase.Final, manager.CurrentPhase);
        Assert.IsNull(manager.BossRetreatTime);
        RaiseDeath(boss);
        Assert.AreEqual(GamePhaseManager.Phase.Final, manager.CurrentPhase);
        UnityEngine.Object.DestroyImmediate(boss.gameObject);
        Evaluate(1000f);
        Assert.AreEqual(GamePhaseManager.Phase.Final, manager.CurrentPhase);
    }

    [Test]
    public void MiddleBossDeath_ReturnsToNormal_ButBlocksNextSpawnUntilDeletion()
    {
        manager.Initialize(new[] { 60f, 120f, 180f });
        AIController boss = CreateBoss();
        manager.RegisterBoss(0, boss);
        Assert.AreEqual(GamePhaseManager.Phase.Boss, manager.CurrentPhase);
        Assert.AreEqual(110f, manager.BossRetreatTime);
        RaiseDeath(boss);
        Assert.AreEqual(GamePhaseManager.Phase.Normal, manager.CurrentPhase);
        Assert.IsFalse(manager.CanSpawnBoss(1));
        UnityEngine.Object.DestroyImmediate(boss.gameObject);
        Assert.IsTrue(manager.CanSpawnBoss(1));
        Assert.IsFalse(manager.CanSpawnBoss(2));
        manager.RegisterBoss(1, CreateBoss());
        Assert.AreEqual(GamePhaseManager.Phase.Boss, manager.CurrentPhase);
        Assert.AreEqual(170f, manager.BossRetreatTime);
    }

    [Test]
    public void ManualRetreat_UsesSeparateEvent_AndFinalPhaseRemainsSticky()
    {
        manager.Initialize(new[] { 10f, 20f });
        AIController boss = CreateBoss();
        manager.RegisterBoss(0, boss);
        RaiseRetreat(boss);
        Assert.AreEqual(GamePhaseManager.Phase.Normal, manager.CurrentPhase);
        Assert.IsFalse(manager.CanSpawnBoss(1));
        UnityEngine.Object.DestroyImmediate(boss.gameObject);
        boss = CreateBoss();
        manager.RegisterBoss(1, boss);
        RaiseRetreat(boss);
        Assert.AreEqual(GamePhaseManager.Phase.Final, manager.CurrentPhase);
    }

    [Test]
    public void SimultaneousReservations_AreDistinct_AndEndGameCancelsWait()
    {
        manager.Initialize(new[] { 30f, 30f });
        manager.RegisterBoss(0, CreateBoss());
        Assert.Throws<InvalidOperationException>(() => manager.RegisterBoss(1, CreateBoss()));
        IEnumerator wait = manager.WaitForBossSlot(2);
        Assert.IsTrue(wait.MoveNext());
        manager.EndGame();
        Assert.IsFalse(wait.MoveNext());
        Assert.IsFalse(manager.CanSpawnBoss(1));
        Assert.AreEqual(GamePhaseManager.Phase.Ended, manager.CurrentPhase);
    }

    [Test]
    public void WaveStart_ChangesPhaseBeforeBossExists_AndKeepsItDuringSpawnDelay()
    {
        manager.Initialize(new[] { 60f, 120f });
        manager.BeginBossWave(0);
        Assert.IsNull(manager.ActiveBoss);
        Assert.AreEqual(GamePhaseManager.Phase.Boss, manager.CurrentPhase);
        Evaluate(65f);
        Assert.AreEqual(GamePhaseManager.Phase.Boss, manager.CurrentPhase);
        manager.RegisterBoss(0, CreateBoss());
        Assert.AreEqual(GamePhaseManager.Phase.Boss, manager.CurrentPhase);
    }

    [Test]
    public void NextWaveStart_PreviousBossExitCannotUndoPendingBossPhase()
    {
        manager.Initialize(new[] { 60f, 120f, 180f });
        AIController previous = CreateBoss();
        manager.RegisterBoss(0, previous);
        manager.BeginBossWave(1);
        RaiseRetreat(previous);
        Assert.AreEqual(GamePhaseManager.Phase.Boss, manager.CurrentPhase);
        UnityEngine.Object.DestroyImmediate(previous.gameObject);
        Evaluate(125f);
        Assert.AreEqual(GamePhaseManager.Phase.Boss, manager.CurrentPhase);
        AIController next = CreateBoss();
        manager.RegisterBoss(1, next);
        RaiseDeath(next);
        Assert.AreEqual(GamePhaseManager.Phase.Normal, manager.CurrentPhase);
    }

    [Test]
    public void FinalWaveStart_IsFinalBeforeSpawn_AndLateEarlierBossCannotRewindIt()
    {
        manager.Initialize(new[] { 60f, 120f });
        manager.BeginBossWave(1);
        Assert.AreEqual(GamePhaseManager.Phase.Final, manager.CurrentPhase);
        Evaluate(121f);
        manager.RegisterBoss(0, CreateBoss());
        manager.BeginBossWave(0);
        Assert.AreEqual(GamePhaseManager.Phase.Final, manager.CurrentPhase);
        manager.EndGame();
        manager.BeginBossWave(1);
        Assert.AreEqual(GamePhaseManager.Phase.Ended, manager.CurrentPhase);
    }

    [Test]
    public void WaveParsing_CachesBoolean_AndRejectsMultipleBossesAcrossSteps()
    {
        UnitAliasCatalog previous = UnitAliasCatalog.Instance;
        UnitAliasCatalog catalog = Create("Aliases").AddComponent<UnitAliasCatalog>();
        FieldInfo singleton = typeof(UnitAliasCatalog).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
        singleton.SetValue(null, catalog);
        typeof(UnitAliasCatalog).GetField("aliasMap", Private).SetValue(catalog,
            new Dictionary<string, UnitId> { { "hero", UnitId.Boss_1 }, { "soldier", UnitId.E_Swordman } });
        try
        {
            EnemySpawnManager spawner = Create("Spawner").AddComponent<EnemySpawnManager>();
            string soldier = "[\"soldier\",0,0,0,0,0,0,0,0,0,0]";
            string hero = "[\"hero\",0,0,0,0,0,0,0,0,0,0]";
            string json = "{\"waves\":[" + Wave(1, soldier) + "," + Wave(2, soldier, hero) + "," + Wave(3, hero, hero) + "]}";
            LogAssert.Expect(LogType.Error, "Wave 3: 보스는 전체 스텝을 합쳐 최대 한 기만 포함할 수 있습니다. 이 웨이브를 제외합니다.");
            typeof(EnemySpawnManager).GetMethod("ParseWaveJson", Private).Invoke(spawner, new object[] { json });
            IDictionary waves = (IDictionary)typeof(EnemySpawnManager).GetField("waveDict", Private).GetValue(spawner);
            Assert.AreEqual(2, waves.Count);
            FieldInfo flag = waves[1].GetType().GetField("IsBossWave");
            Assert.AreEqual(typeof(bool), flag.FieldType);
            Assert.IsFalse((bool)flag.GetValue(waves[1]));
            Assert.IsTrue((bool)flag.GetValue(waves[2]));
        }
        finally
        {
            singleton.SetValue(null, previous);
        }
    }

    [TestCase("Boss1")]
    [TestCase("Boss2")]
    [TestCase("Boss3")]
    public void BossPrefabs_HaveRetreatClipAndState(string name)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/04. Prefabs/Units/{name}.prefab");
        AnimationClip clip = new SerializedObject(prefab.GetComponent<AIController>())
            .FindProperty("retreatAnimation").objectReferenceValue as AnimationClip;
        Assert.IsNotNull(clip);
        Assert.IsFalse(clip.isLooping);
        UnityEditor.Animations.AnimatorController animator = prefab.GetComponentInChildren<Animator>(true)
            .runtimeAnimatorController as UnityEditor.Animations.AnimatorController;
        Assert.IsTrue(Array.Exists(animator.layers[0].stateMachine.states,
            state => state.state.name == "5_Retreat" && state.state.motion == clip));
    }

    private static string Wave(int id, params string[] spawns)
    {
        string[] steps = Array.ConvertAll(spawns, spawn => "{\"delay\":0,\"spawns\":" + spawn + "}");
        return "{\"id\":" + id + ",\"steps\":[" + string.Join(",", steps) + "]}";
    }

    private GameObject Create(string name)
    {
        GameObject go = new GameObject(name);
        go.SetActive(false);
        objects.Add(go);
        return go;
    }

    private AIController CreateBoss()
    {
        AIController boss = Create("Boss").AddComponent<AIController>();
        boss.type = UnitController.UnitType.Boss;
        return boss;
    }

    private static void RaiseDeath(AIController boss)
    {
        boss.isAlive = false;
        ((Action)typeof(UnitController).GetField("OnDied", Private).GetValue(boss))?.Invoke();
    }

    private static void RaiseRetreat(AIController boss)
    {
        boss.isAlive = false;
        ((Action)typeof(AIController).GetField("OnRetreatStarted", Private).GetValue(boss))?.Invoke();
    }

    private void Evaluate(float time)
    {
        typeof(GamePhaseManager).GetMethod("EvaluateBossTimeout", Private).Invoke(manager, new object[] { time });
    }
}
