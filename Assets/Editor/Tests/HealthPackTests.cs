using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class HealthPackTests
{
    private const string PrefabPath = "Assets/04. Prefabs/Game Props/Health Pack Spot.prefab";
    private readonly List<UnityEngine.Object> objects = new List<UnityEngine.Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (UnityEngine.Object value in objects)
        {
            if (value == null)
                continue;
            HealthPack pack = value is GameObject go ? go.GetComponent<HealthPack>() : null;
            if (pack != null)
                Invoke(pack, "OnDisable");
        }
        for (int i = objects.Count - 1; i >= 0; i--)
        {
            if (objects[i] != null)
                UnityEngine.Object.DestroyImmediate(objects[i]);
        }
        objects.Clear();
    }

    [Test]
    public void UnlinkedSpot_ChargesAndSpawnsItem_WithGrowingRing()
    {
        HealthPack pack = CreatePack();
        Invoke(pack, "Start");
        AssertCharging(pack, 120f);

        Invoke(pack, "AdvanceCooldown", 30f);
        Assert.AreEqual(0.25f, Fill(pack).fillAmount, 0.0001f);
        Invoke(pack, "AdvanceCooldown", 100f);
        Assert.IsTrue(Get<GameObject>(pack, "item").activeSelf);
        Assert.IsTrue(Get<Collider2D>(pack, "col").enabled);
        Assert.IsTrue(Get<Collider2D>(pack, "col").isTrigger);
        Assert.IsFalse(Fill(pack).enabled);
    }

    [Test]
    public void TurretDeathAndRevival_ClearItemAndRestartFullCooldown()
    {
        TurretController turret = CreateTurret();
        HealthPack pack = CreatePack(turret);
        Invoke(pack, "Start");
        Invoke(pack, "AdvanceCooldown", 120f);
        turret.Dead();
        AssertInactive(pack);

        int revivedCount = 0;
        turret.OnRevived += () => revivedCount++;
        Assert.IsTrue(turret.TryRevive(0.5f));
        AssertCharging(pack, 120f);
        Assert.AreEqual(1, revivedCount);
        Invoke(pack, "AdvanceCooldown", 30f);
        Assert.IsFalse(turret.TryRevive(0.5f));
        Assert.AreEqual(1, revivedCount);
        Assert.AreEqual(90f, Get<float>(pack, "remainCooldown"));
    }

    [Test]
    public void DeadOwnerAtStartup_StaysInactiveUntilRevived()
    {
        TurretController turret = CreateTurret();
        turret.isAlive = false;
        turret.health = 0f;
        HealthPack pack = CreatePack(turret);
        Invoke(pack, "Start");
        AssertInactive(pack);
        Assert.IsTrue(turret.TryRevive(1f));
        AssertCharging(pack, 120f);
    }

    [Test]
    public void MissingReferences_FailPermanently_WithoutNullReferenceErrors()
    {
        TurretController turret = CreateTurret();
        HealthPack pack = CreatePack(turret);
        Set(pack, "col", null);
        Set(pack, "floorSR", null);
        UnityEngine.Object.DestroyImmediate(Fill(pack));
        LogAssert.Expect(LogType.Warning, new Regex("\\[HealthPack\\]"));
        Assert.DoesNotThrow(() => Invoke(pack, "Start"));
        Assert.IsFalse(Get<bool>(pack, "initialized"));

        turret.Dead();
        Assert.IsTrue(turret.TryRevive(1f));
        Invoke(pack, "OnEnable");
        Assert.IsFalse(Get<GameObject>(pack, "item").activeSelf);
        Assert.IsNull(Get<TurretController>(pack, "subscribedOwner"));
    }

    [TestCase(-1f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void InvalidCooldown_FailsInitialization(float cooldown)
    {
        HealthPack pack = CreatePack();
        Set(pack, "cooldown", cooldown);
        LogAssert.Expect(LogType.Warning, new Regex("\\[HealthPack\\]"));
        Invoke(pack, "Start");
        Assert.IsFalse(Get<bool>(pack, "initialized"));
        AssertInactive(pack);
    }

    [Test]
    public void PlayerPickup_HealsOnceAndRestartsCharging()
    {
        HealthPack pack = CreatePack();
        PlayerController player = CreatePlayer();
        Collider2D body = player.gameObject.AddComponent<BoxCollider2D>();
        Collider2D secondBody = player.gameObject.AddComponent<CircleCollider2D>();
        Invoke(pack, "Start");
        Invoke(pack, "AdvanceCooldown", 120f);
        Invoke(pack, "OnTriggerEnter2D", body);
        Invoke(pack, "OnTriggerEnter2D", secondBody);
        Assert.AreEqual(80f, player.health);
        AssertCharging(pack, 120f);
    }

    [Test]
    public void NonPlayerAndDeadPlayer_DoNotConsumeItem()
    {
        HealthPack pack = CreatePack();
        Invoke(pack, "Start");
        Invoke(pack, "AdvanceCooldown", 120f);
        GameObject other = Track(new GameObject("Other"));
        Invoke(pack, "OnTriggerEnter2D", other.AddComponent<BoxCollider2D>());
        PlayerController player = CreatePlayer();
        player.isAlive = false;
        Invoke(pack, "OnTriggerEnter2D", player.gameObject.AddComponent<BoxCollider2D>());
        Assert.IsTrue(Get<GameObject>(pack, "item").activeSelf);
        Assert.AreEqual(30f, player.health);
    }

    [Test]
    public void PercentPickup_UsesCurrentMaximumHealth()
    {
        HealthPack pack = CreatePack();
        PlayerController player = CreatePlayer();
        FieldInfo field = typeof(HealthPack).GetField("op", BindingFlags.Instance | BindingFlags.NonPublic);
        field.SetValue(pack, Enum.ToObject(field.FieldType, 1));
        Set(pack, "healValue", 25f);
        Invoke(pack, "Start");
        Invoke(pack, "AdvanceCooldown", 120f);
        PlayerStatConfig config = Track(ScriptableObject.CreateInstance<PlayerStatConfig>());
        config.BaseMaxHealth = 400f;
        Assert.IsTrue(player.stat.Init(config));
        Invoke(pack, "OnTriggerEnter2D", player.gameObject.AddComponent<BoxCollider2D>());
        Assert.AreEqual(130f, player.health);
    }

    [Test]
    public void ZeroCooldown_SpawnsImmediately_AndPreventsDuplicatePickup()
    {
        HealthPack pack = CreatePack();
        Set(pack, "cooldown", 0f);
        PlayerController player = CreatePlayer();
        Collider2D collider = player.gameObject.AddComponent<BoxCollider2D>();
        Invoke(pack, "Start");
        Assert.IsTrue(Get<GameObject>(pack, "item").activeSelf);
        Invoke(pack, "OnTriggerEnter2D", collider);
        Invoke(pack, "OnTriggerEnter2D", collider);
        Assert.AreEqual(80f, player.health);
        Assert.IsTrue(Get<GameObject>(pack, "item").activeSelf);
        Assert.IsFalse(float.IsNaN(Fill(pack).fillAmount));
    }

    [Test]
    public void FullHealthPlayer_StillConsumesPack()
    {
        HealthPack pack = CreatePack();
        PlayerController player = CreatePlayer();
        player.health = player.MaxHealth;
        Invoke(pack, "Start");
        Invoke(pack, "AdvanceCooldown", 120f);
        Invoke(pack, "OnTriggerEnter2D", player.gameObject.AddComponent<BoxCollider2D>());
        Assert.AreEqual(player.MaxHealth, player.health);
        AssertCharging(pack, 120f);
    }

    [Test]
    public void ReenabledSpot_ResynchronizesOwner_AndResetsCooldown()
    {
        TurretController turret = CreateTurret();
        HealthPack pack = CreatePack(turret);
        Invoke(pack, "Start");
        Invoke(pack, "AdvanceCooldown", 30f);
        Invoke(pack, "OnDisable");
        turret.Dead();
        Invoke(pack, "OnEnable");
        AssertInactive(pack);
        Assert.IsTrue(turret.TryRevive(1f));
        AssertCharging(pack, 120f);
        Invoke(pack, "AdvanceCooldown", 30f);
        Invoke(pack, "OnDisable");
        Invoke(pack, "OnEnable");
        AssertCharging(pack, 120f);
    }

    [Test]
    public void DestroyedOwner_DoesNotBecomeAnUnlinkedAlwaysActiveSpot()
    {
        TurretController turret = CreateTurret();
        HealthPack pack = CreatePack(turret);
        Invoke(pack, "Start");
        UnityEngine.Object.DestroyImmediate(turret.gameObject);
        Invoke(pack, "Update");
        AssertInactive(pack);
    }

    [Test]
    public void SharedWorldCanvas_IsUsed_WithoutMovingGraphicsOutsidePrefab()
    {
        GameObject parent = Track(new GameObject("SharedCanvas", typeof(RectTransform), typeof(Canvas)));
        Canvas shared = parent.GetComponent<Canvas>();
        shared.renderMode = RenderMode.WorldSpace;
        parent.transform.localScale = new Vector3(0.1f, 0.2f, 1f);
        HealthPack pack = CreatePack();
        pack.transform.SetParent(parent.transform, false);
        Invoke(pack, "Start");
        CircularProgressIndicator indicator = Get<CircularProgressIndicator>(pack, "cooldownIndicator");
        Canvas own = indicator.GetComponent<Canvas>();
        Canvas.ForceUpdateCanvases();
        Assert.IsTrue(own == null);
        Assert.AreSame(shared, Fill(pack).canvas);
        Assert.IsTrue(pack.transform is RectTransform);
        Assert.AreSame(pack.transform, indicator.transform.parent);
        Assert.IsTrue(Fill(pack).transform.IsChildOf(pack.transform));
        Assert.That(Vector3.Distance(pack.transform.position + Vector3.up * 3f,
            indicator.transform.position), Is.LessThan(0.0001f));

    }

    [Test]
    public void StandaloneSpot_KeepsOwnWorldCanvas()
    {
        HealthPack pack = CreatePack();
        Invoke(pack, "Start");
        Canvas own = Get<CircularProgressIndicator>(pack, "cooldownIndicator").GetComponent<Canvas>();
        Assert.IsNotNull(own);
        Assert.IsTrue(own.enabled);
        Assert.AreEqual(RenderMode.WorldSpace, own.renderMode);
        Assert.AreSame(own, Fill(pack).canvas);
    }

    [Test]
    public void DisabledSharedSpot_KeepsGraphicsWithinPrefabHierarchy()
    {
        GameObject parent = Track(new GameObject("SharedCanvas", typeof(RectTransform), typeof(Canvas)));
        parent.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        HealthPack pack = CreatePack();
        pack.transform.SetParent(parent.transform, false);
        Invoke(pack, "Start");
        int childCount = parent.transform.childCount;
        Invoke(pack, "OnDisable");
        CircularProgressIndicator indicator = Get<CircularProgressIndicator>(pack, "cooldownIndicator");
        Assert.IsTrue(Fill(pack).transform.IsChildOf(indicator.transform));
        Invoke(pack, "OnEnable");
        Assert.AreSame(parent.GetComponent<Canvas>(), Fill(pack).canvas);
        Assert.IsTrue(Fill(pack).transform.IsChildOf(indicator.transform));
        Assert.AreEqual(childCount, parent.transform.childCount);
        Assert.IsNull(indicator.GetComponent<Canvas>());
    }

    [Test]
    public void SharedCanvas_RemovesOwnCanvasAndDependentComponents()
    {
        HealthPack pack = CreatePack();
        CircularProgressIndicator indicator = Get<CircularProgressIndicator>(pack, "cooldownIndicator");
        indicator.gameObject.AddComponent<CanvasScaler>();
        indicator.gameObject.AddComponent<GraphicRaycaster>();
        GameObject parent = Track(new GameObject("SharedCanvas", typeof(RectTransform), typeof(Canvas)));
        parent.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        pack.transform.SetParent(parent.transform, false);
        Invoke(pack, "Start");
        Assert.IsNull(indicator.GetComponent<Canvas>());
        Assert.IsNull(indicator.GetComponent<CanvasScaler>());
        Assert.IsNull(indicator.GetComponent<GraphicRaycaster>());
        Assert.IsTrue(Fill(pack).transform.IsChildOf(pack.transform));
    }

    [Test]
    public void Heal_ClampsToMaximum_AndRejectsDeadOrInvalidRequests()
    {
        PlayerController player = CreatePlayer();
        Assert.AreEqual(170f, player.Heal(1000f));
        Assert.AreEqual(200f, player.health);
        Assert.AreEqual(0f, player.Heal(1f));
        player.health = 30f;
        Assert.AreEqual(0f, player.Heal(float.NaN));
        Assert.AreEqual(0f, player.Heal(float.PositiveInfinity));
        Assert.AreEqual(0f, player.Heal(-1f));
        player.isAlive = false;
        Assert.AreEqual(0f, player.Heal(50f));
        Assert.AreEqual(30f, player.health);
    }

    private T Track<T>(T value) where T : UnityEngine.Object
    {
        objects.Add(value);
        return value;
    }

    private HealthPack CreatePack(TurretController owner = null)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        Assert.IsNotNull(prefab);
        GameObject instance = Track(UnityEngine.Object.Instantiate(prefab));
        HealthPack pack = instance.GetComponent<HealthPack>();
        Set(pack, "owner", owner);
        return pack;
    }

    private TurretController CreateTurret()
    {
        GameObject go = Track(new GameObject("Turret"));
        go.SetActive(false);
        TurretController turret = go.AddComponent<TurretController>();
        TurretStatComponent stat = go.AddComponent<TurretStatComponent>();
        TurretStatConfig config = Track(ScriptableObject.CreateInstance<TurretStatConfig>());
        config.BaseMaxHealth = 200f;
        Assert.IsTrue(stat.Init(config));
        turret.stat = stat;
        turret.health = 200f;
        turret.isAlive = true;
        return turret;
    }

    private PlayerController CreatePlayer()
    {
        GameObject go = Track(new GameObject("Player"));
        go.SetActive(false);
        PlayerController player = go.AddComponent<PlayerController>();
        PlayerStatComponent stat = go.GetComponent<PlayerStatComponent>();
        PlayerStatConfig config = Track(ScriptableObject.CreateInstance<PlayerStatConfig>());
        config.BaseMaxHealth = 200f;
        Assert.IsTrue(stat.Init(config));
        player.stat = stat;
        player.health = 30f;
        player.isAlive = true;
        go.SetActive(true);
        return player;
    }

    private static Image Fill(HealthPack pack)
    {
        return Get<Image>(Get<CircularProgressIndicator>(pack, "cooldownIndicator"), "fill");
    }

    private static void AssertCharging(HealthPack pack, float cooldown)
    {
        Assert.IsFalse(Get<GameObject>(pack, "item").activeSelf);
        Assert.IsFalse(Get<Collider2D>(pack, "col").enabled);
        Assert.IsTrue(Fill(pack).enabled);
        Assert.AreEqual(0f, Fill(pack).fillAmount);
        Assert.AreEqual(cooldown, Get<float>(pack, "remainCooldown"));
    }

    private static void AssertInactive(HealthPack pack)
    {
        Assert.IsFalse(Get<GameObject>(pack, "item").activeSelf);
        Assert.IsFalse(Fill(pack).enabled);
        Collider2D collider = Get<Collider2D>(pack, "col");
        if (collider != null)
            Assert.IsFalse(collider.enabled);
    }

    private static T Get<T>(object target, string field)
    {
        return (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    }

    private static void Set(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }

    private static void Invoke(object target, string method, params object[] arguments)
    {
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, arguments);
    }
}
