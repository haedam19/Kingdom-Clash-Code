using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class ManagersSessionCleanupTests
{
    private const BindingFlags StaticFields = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private readonly List<GameObject> objects = new List<GameObject>();
    private AudioManager previousAudioManager;
    private SoundManager previousSoundManager;
    private string previousNextScene;

    [SetUp]
    public void SetUp()
    {
        previousAudioManager = Managers.audioManager;
        previousSoundManager = Managers.soundManager;
        previousNextScene = AsyncLoadingSceneManager.nextScene;
        ResetSession();
    }

    [TearDown]
    public void TearDown()
    {
        ResetSession();
        for (int i = objects.Count - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(objects[i]);
        objects.Clear();
        Managers.audioManager = previousAudioManager;
        Managers.soundManager = previousSoundManager;
        AsyncLoadingSceneManager.nextScene = previousNextScene;
        SetStatic(typeof(Managers), "isShuttingDown", false);
    }

    [Test]
    public void DestroyManagers_ClearsAllMovementLocksSilently_AndNextRoundCanMove()
    {
        Managers first = Create<Managers>();
        SetStatic(typeof(Managers), "_instance", first);
        MoveControlEvents.Acquire(first, MovementControlReason.GlobalPause);
        MoveControlEvents.Acquire(new object(), MovementControlReason.Death);
        int callbacks = 0;
        MoveControlEvents.MovementControlChanged += (_, _) => callbacks++;

        DestroySession(first);
        DestroySession(first); // 중복 정리도 안전해야 합니다.

        Assert.AreEqual(0, callbacks);
        Assert.AreEqual(0, MoveControlEvents.ActiveLockCount);
        Assert.IsTrue(MoveControlEvents.IsMovementAllowed);
        Assert.IsFalse(Managers.HasInstance);
        int managerCount = UnityEngine.Object.FindObjectsOfType<Managers>(true).Length;
        _ = Managers.Instance; // 다른 씬의 기존 매니저를 찾을 수 있지만 새로 생성하지 않습니다.
        Assert.AreEqual(managerCount, UnityEngine.Object.FindObjectsOfType<Managers>(true).Length);

        Managers next = Create<Managers>();
        SetStatic(typeof(Managers), "_instance", next);
        SetStatic(typeof(Managers), "isShuttingDown", false);
        next.play = true;
        next.SetPlay(false);
        Assert.IsFalse(MoveControlEvents.IsMovementAllowed);
        next.SetPlay(true);
        Assert.IsTrue(MoveControlEvents.IsMovementAllowed);
        Assert.AreEqual(0, callbacks); // 이전 판의 구독자가 남지 않습니다.
    }

    [Test]
    public void DestroyManagers_RemovesOldRelicAndRewardSubscribers_ButAllowsNewSubscribers()
    {
        int oldCalls = 0;
        RelicEvents.RelicAcquired += _ => oldCalls++;
        RelicEvents.EquipmentChanged += _ => oldCalls++;
        RelicEvents.StorageChanged += _ => oldCalls++;
        RelicEvents.SynthesisCompleted += _ => oldCalls++;
        KillRewardEvents.RewardableUnitDied += _ => oldCalls++;

        DestroySession(Create<Managers>());
        int newCalls = 0;
        RelicEvents.RelicAcquired += _ => newCalls++;
        KillRewardEvents.RewardableUnitDied += _ => newCalls++;

        Raise(typeof(RelicEvents), "RaiseRelicAcquired", 1001);
        Raise(typeof(RelicEvents), "RaiseEquipmentChanged", default(RelicEvents.EquipmentChange));
        Raise(typeof(RelicEvents), "RaiseStorageChanged", default(RelicEvents.StorageChange));
        Raise(typeof(RelicEvents), "RaiseSynthesisCompleted", default(RelicEvents.SynthesisResult));
        Raise(typeof(KillRewardEvents), "RaiseRewardableUnitDied", default(KillRewardEvents.RewardableUnitDeath));
        Assert.AreEqual(0, oldCalls);
        Assert.AreEqual(2, newCalls);
    }

    [Test]
    public void DestroyManagers_ClearsSceneReferencesAndModifierIds_PreservesAudioAndLoadingRequest()
    {
        Managers managers = Create<Managers>();
        SetStatic(typeof(Managers), "_instance", managers);
        AudioManager audio = Create<AudioManager>();
        SoundManager sound = Create<SoundManager>();
        Managers.audioManager = audio;
        Managers.soundManager = sound;
        AsyncLoadingSceneManager.nextScene = "Lobby";
        Managers.timeManager = Create<TimeManager>();
        Managers.turretManager = Create<TurretManager>();
        Managers.buffManager = Create<BuffManager>();
        Managers.relicManager = Create<RelicManager>();

        Type[] singletonTypes =
        {
            typeof(UnitAliasCatalog), typeof(ObjectPool), typeof(UnitDirectory), typeof(EnemySpawnManager),
            typeof(WaveEventOrchestrator), typeof(GamePhaseManager), typeof(TotemSystem),
            typeof(RelicCategoryCounter), typeof(BannerPresenter)
        };
        foreach (Type type in singletonTypes)
        {
            GameObject go = CreateObject();
            Component instance = go.AddComponent(type);
            string field = type.GetField("instance", StaticFields) != null ? "instance" : "<Instance>k__BackingField";
            SetStatic(type, field, instance);
        }
        SetStatic(typeof(StatComponentBase), "nextModifierId", 42);

        DestroySession(managers);

        Assert.IsNull(Managers.timeManager);
        Assert.IsNull(Managers.turretManager);
        Assert.IsNull(Managers.buffManager);
        Assert.IsNull(Managers.relicManager);
        foreach (Type type in singletonTypes)
        {
            string field = type.GetField("instance", StaticFields) != null ? "instance" : "<Instance>k__BackingField";
            Assert.IsNull(type.GetField(field, StaticFields).GetValue(null), type.Name);
        }
        Assert.AreEqual(0, typeof(StatComponentBase).GetField("nextModifierId", StaticFields).GetValue(null));
        Assert.AreSame(audio, Managers.audioManager);
        Assert.AreSame(sound, Managers.soundManager);
        Assert.IsTrue(audio != null && sound != null);
        Assert.AreEqual("Lobby", AsyncLoadingSceneManager.nextScene);
    }

    [TestCase(false, 0.75f)]
    [TestCase(true, 1f)]
    public void DestroyManagers_DuringVictory_RestoresTimeScaleOnlyIfStillOwned(bool scaleChanged, float expectedScale)
    {
        float originalScale = Time.timeScale;
        try
        {
            Managers managers = Create<Managers>();
            SetStatic(typeof(Managers), "_instance", managers);
            SetStatic(typeof(Managers), "isShuttingDown", false);
            managers.play = true;
            Time.timeScale = 0.75f;

            MethodInfo completeVictory = typeof(Managers).GetMethod("CompleteVictory", BindingFlags.Instance | BindingFlags.NonPublic);
            IEnumerator victory = (IEnumerator)completeVictory.Invoke(managers, new object[] { false });
            Assert.IsTrue(victory.MoveNext());
            Assert.AreEqual(0.3f, Time.timeScale);

            if (scaleChanged)
                Time.timeScale = 1f;

            DestroySession(managers);

            Assert.AreEqual(expectedScale, Time.timeScale);
        }
        finally
        {
            Time.timeScale = originalScale;
        }
    }

    private GameObject CreateObject()
    {
        GameObject go = new GameObject("SessionCleanupTest");
        go.SetActive(false);
        objects.Add(go);
        return go;
    }

    private T Create<T>() where T : Component => CreateObject().AddComponent<T>();

    private static void DestroySession(Managers managers)
    {
        typeof(Managers).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(managers, null);
    }

    private static void ResetSession()
    {
        typeof(Managers).GetMethod("ResetSessionState", StaticFields).Invoke(null, null);
    }

    private static void SetStatic(Type type, string name, object value)
    {
        type.GetField(name, StaticFields).SetValue(null, value);
    }

    private static void Raise(Type type, string name, object value)
    {
        type.GetMethod(name, StaticFields).Invoke(null, new[] { value });
    }
}
