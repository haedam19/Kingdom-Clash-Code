using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class AudioVolumeSettingsTests
{
    private string temporaryKey;

    [SetUp]
    public void SetUp()
    {
        temporaryKey = "AudioVolumeSettingsTests_" + Guid.NewGuid().ToString("N");
    }

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(temporaryKey);
    }

    [Test]
    public void MissingValue_UsesDefault_WithoutCreatingSavedValue()
    {
        Assert.AreEqual(80f, ReadVolume());
        Assert.IsFalse(PlayerPrefs.HasKey(temporaryKey));
    }

    [TestCase(0f)]
    [TestCase(37.5f)]
    [TestCase(100f)]
    public void ValidSavedFloat_IsPreserved(float value)
    {
        PlayerPrefs.SetFloat(temporaryKey, value);
        Assert.AreEqual(value, ReadVolume());
    }

    [TestCase(-1f)]
    [TestCase(101f)]
    [TestCase(float.NaN)]
    [TestCase(float.PositiveInfinity)]
    [TestCase(float.NegativeInfinity)]
    public void InvalidSavedFloat_UsesDefault(float value)
    {
        PlayerPrefs.SetFloat(temporaryKey, value);
        Assert.AreEqual(80f, ReadVolume());
    }

    [Test]
    public void SavedString_UsesDefault()
    {
        PlayerPrefs.SetString(temporaryKey, "broken-volume");
        Assert.AreEqual(80f, ReadVolume());
    }

    [Test]
    public void SavedInteger_UsesDefault()
    {
        PlayerPrefs.SetInt(temporaryKey, 25);
        Assert.AreEqual(80f, ReadVolume());
    }

    [Test]
    public void Popup_HasFiveDistinctSliders_AndSystemAndUIAreInCorrectRows()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Resources/UIPrefabs/Popup/PUI_SettingConfig.prefab");
        SerializedObject popup = new SerializedObject(prefab.GetComponent<PUI_SettingConfig>());
        string[] fields = { "masterVolumeSlider", "backgroundVolumeSlider", "SFXVolumeSlider", "systemVolumeSlider", "uiVolumeSlider" };
        System.Collections.Generic.HashSet<Slider> sliders = new System.Collections.Generic.HashSet<Slider>();
        foreach (string field in fields)
        {
            Slider slider = popup.FindProperty(field).objectReferenceValue as Slider;
            Assert.IsNotNull(slider, field);
            Assert.IsTrue(sliders.Add(slider), field);
            Assert.AreEqual(0f, slider.minValue);
            Assert.AreEqual(100f, slider.maxValue);
        }

        Slider system = (Slider)popup.FindProperty("systemVolumeSlider").objectReferenceValue;
        Slider ui = (Slider)popup.FindProperty("uiVolumeSlider").objectReferenceValue;
        Assert.AreEqual("System", system.transform.parent.name);
        Assert.AreEqual("UI", ui.transform.parent.name);
    }

    [Test]
    public void NewChannels_ExposeMixerParameters_AndLegacyUpdatePreservesThem()
    {
        AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Resources/Sound/MainAudioMixer.mixer");
        string[] parameters = { "Master Volume", "BackgroundMusic Volume", "SFX Volume", "System Volume", "UI Volume" };
        float[] previousValues = new float[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
            Assert.IsTrue(mixer.GetFloat(parameters[i], out previousValues[i]), parameters[i]);

        GameObject root = new GameObject("AudioVolumeSettingsTests");
        root.SetActive(false);
        try
        {
            AudioMixerHandler handler = root.AddComponent<AudioMixerHandler>();
            typeof(AudioMixerHandler).GetField("_audioMixer", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(handler, mixer);
            handler.SetVolume(10f, 20f, 30f, 40f, 50f);
            Assert.AreEqual(40f, handler.SystemVolume);
            Assert.AreEqual(50f, handler.UIVolume);

            handler.SetVolume(70f, 60f, 50f);
            Assert.AreEqual(40f, handler.SystemVolume);
            Assert.AreEqual(50f, handler.UIVolume);

            handler.SetVolume(70f, 60f, 50f, 0f, 0f);
            Assert.AreEqual(0f, handler.SystemVolume);
            Assert.AreEqual(0f, handler.UIVolume);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            for (int i = 0; i < parameters.Length; i++)
                mixer.SetFloat(parameters[i], previousValues[i]);
        }
    }

    private float ReadVolume()
    {
        MethodInfo method = typeof(AudioMixerHandler).GetMethod("LoadVolume", BindingFlags.NonPublic | BindingFlags.Static);
        return (float)method.Invoke(null, new object[] { temporaryKey, 80f });
    }
}
