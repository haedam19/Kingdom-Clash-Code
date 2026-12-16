using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class ObjectHoverTests
{
    private GameObject root;
    private ObjectHover hover;
    private Vector3 origin;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("ObjectHoverTests");
        origin = new Vector3(-0.1f, 3f, 0f);
        root.transform.localPosition = origin;
        hover = root.AddComponent<ObjectHover>();
        Invoke("OnEnable");
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(root);
    }

    [TestCase(0f)]
    [TestCase(-1f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    public void InvalidPeriod_LeavesPositionFiniteAndUnchanged(float period)
    {
        Set("period", period);
        Set("amplitude", 0.25f);
        Invoke("AdvanceHover", 1f);
        Assert.AreEqual(origin, root.transform.localPosition);
    }

    [Test]
    public void ZeroAmplitudeAndPeriod_DoNotProduceNaN()
    {
        Set("period", 0f);
        Set("amplitude", 0f);
        Invoke("AdvanceHover", 0f);
        Assert.AreEqual(origin, root.transform.localPosition);
    }

    [Test]
    public void HoverCycle_ReturnsToSamePhase_AndPreservesHorizontalPosition()
    {
        Set("period", 4f);
        Set("amplitude", 0.25f);
        Set("randomOffset", 0f);
        Invoke("AdvanceHover", 1f);
        Assert.AreEqual(origin.y + 0.25f, root.transform.localPosition.y, 0.0001f);
        Invoke("AdvanceHover", 4f);
        Assert.AreEqual(origin.y + 0.25f, root.transform.localPosition.y, 0.0001f);
        Assert.AreEqual(origin.x, root.transform.localPosition.x);
        Assert.AreEqual(origin.z, root.transform.localPosition.z);
    }

    [Test]
    public void ReenabledItem_RestartsFromOriginalPosition_WithoutDrifting()
    {
        Set("period", 4f);
        Set("amplitude", 0.25f);
        Set("randomOffset", 0f);
        Invoke("AdvanceHover", 1f);
        Invoke("OnDisable");
        Assert.AreEqual(origin, root.transform.localPosition);
        Invoke("OnEnable");
        Set("randomOffset", 0f);
        Invoke("AdvanceHover", 1f);
        Assert.AreEqual(origin.y + 0.25f, root.transform.localPosition.y, 0.0001f);
    }

    private void Set(string field, object value)
    {
        typeof(ObjectHover).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(hover, value);
    }

    private void Invoke(string method, params object[] arguments)
    {
        typeof(ObjectHover).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(hover, arguments);
    }
}
