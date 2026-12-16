using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class AudioGroupPositionTests
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private GameObject root;
    private AudioGroup group;
    private AudioSource source;
    private Camera camera;
    private AudioListener listener;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("AudioGroupPositionTests");
        group = root.AddComponent<AudioGroup>();
        GameObject sourceObject = new GameObject("Source");
        sourceObject.transform.SetParent(root.transform);
        source = sourceObject.AddComponent<AudioSource>();
        source.volume = 0.4f;
        source.minDistance = 10f;
        source.maxDistance = 200f;
        source.rolloffMode = AudioRolloffMode.Linear;
        SetField("_carousel", new[] { source });
        Invoke("Awake");

        GameObject cameraObject = new GameObject("Camera");
        cameraObject.transform.SetParent(root.transform);
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 10f;
        camera.aspect = 2f;
        listener = cameraObject.AddComponent<AudioListener>();
        SetField("_camera", camera);
        SetField("_listener", listener);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(root);
    }

    [TestCase(0f, 1f)]
    [TestCase(10f, 1f)]
    [TestCase(105f, 0.5f)]
    [TestCase(200f, 0f)]
    [TestCase(300f, 0f)]
    public void LinearAttenuation_RespectsDistanceSettings(float distance, float expected)
    {
        Assert.That(Attenuation(distance), Is.EqualTo(expected).Within(0.0001f));
    }

    [Test]
    public void EqualMinAndMaxDistance_MutesBeyondRange()
    {
        source.maxDistance = source.minDistance;
        Assert.That(Attenuation(11f), Is.Zero);
    }

    [Test]
    public void LogarithmicAttenuation_HoldsItsValueBeyondMaxDistance()
    {
        source.rolloffMode = AudioRolloffMode.Logarithmic;
        Assert.That(Attenuation(20f), Is.EqualTo(0.5f).Within(0.0001f));
        Assert.That(Attenuation(400f), Is.EqualTo(0.05f).Within(0.0001f));
    }

    [Test]
    public void CustomAttenuation_UsesTheConfiguredCurve()
    {
        source.rolloffMode = AudioRolloffMode.Custom;
        source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        Assert.That(Attenuation(100f), Is.EqualTo(0.5f).Within(0.0001f));
    }

    [TestCase(0.25f, 0f)]
    [TestCase(0.5f, 0f)]
    [TestCase(0.75f, 0f)]
    [TestCase(0f, -0.2f)]
    [TestCase(1f, 0.2f)]
    [TestCase(-1f, -0.2f)]
    [TestCase(2f, 0.2f)]
    public void StereoPan_CentersMiddleHalf_AndLimitsEdges(float viewportX, float expected)
    {
        Vector3 position = camera.ViewportToWorldPoint(new Vector3(viewportX, 0.5f, 10f));
        float pan = (float)Invoke("CalculateStereoPan", position);
        Assert.That(pan, Is.EqualTo(expected).Within(0.0001f));
    }

    [Test]
    public void MovingListener_RecalculatesFromOriginalVolume_WithoutCompounding()
    {
        source.transform.position = Vector3.zero;
        listener.transform.position = new Vector3(0f, 0f, -105f);
        Invoke("UpdatePositionalAudio", 0);
        Assert.That(source.volume, Is.EqualTo(0.2f).Within(0.0001f));
        Invoke("UpdatePositionalAudio", 0);
        Assert.That(source.volume, Is.EqualTo(0.2f).Within(0.0001f));

        listener.transform.position = new Vector3(0f, 0f, -10f);
        Invoke("UpdatePositionalAudio", 0);
        Assert.That(source.volume, Is.EqualTo(0.4f).Within(0.0001f));
        Assert.That(source.spatialBlend, Is.Zero);
    }

    [Test]
    public void ResetPlayback_RestoresVolumePositionAndPan_ForPoolReuse()
    {
        source.transform.localPosition = new Vector3(50f, 0f, 0f);
        source.volume = 0.01f;
        source.panStereo = 0.2f;
        SetField("_followTargets", new[] { camera.transform });
        SetField("_spatialPlaybacks", new[] { true });

        Invoke("ResetSpatialPlayback", 0);

        Assert.That(source.volume, Is.EqualTo(0.4f).Within(0.0001f));
        Assert.That(source.panStereo, Is.Zero);
        Assert.That(source.spatialBlend, Is.Zero);
        Assert.That(source.transform.localPosition, Is.EqualTo(Vector3.zero));
        Assert.That(((Transform[])GetField("_followTargets"))[0], Is.Null);
        Assert.That(((bool[])GetField("_spatialPlaybacks"))[0], Is.False);
    }

    private float Attenuation(float distance)
    {
        MethodInfo method = typeof(AudioGroup).GetMethod("CalculateAttenuation", BindingFlags.Static | BindingFlags.NonPublic);
        return (float)method.Invoke(null, new object[] { source, distance });
    }

    private object Invoke(string name, params object[] arguments)
    {
        return typeof(AudioGroup).GetMethod(name, PrivateInstance).Invoke(group, arguments);
    }

    private void SetField(string name, object value)
    {
        typeof(AudioGroup).GetField(name, PrivateInstance).SetValue(group, value);
    }

    private object GetField(string name)
    {
        return typeof(AudioGroup).GetField(name, PrivateInstance).GetValue(group);
    }
}
