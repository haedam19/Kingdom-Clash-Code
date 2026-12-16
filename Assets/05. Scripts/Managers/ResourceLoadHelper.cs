using System.Collections;
using UnityEngine;

public static class ResourceLoadHelper
{

    public static T Load<T>(string path) where T : Object
    {
        return Resources.Load<T>(path);
    }

    public static GameObject Instantiate(string path, Transform parent = null)
    {
        GameObject prefab = Load<GameObject>($"UIPrefabs/{path}");
        if (prefab == null)
        {
            Debug.Log($"Failed to load prefab : {path}");
            return null;
        }

        return Object.Instantiate(prefab, parent);
    }

    public static AudioClip LoadAudioClip(string sourceName)
    {
        return Resources.Load<AudioClip>($"Sound/{sourceName}");
    }
    public static AudioClip LoadBGM(string sourceName)
    {
        return Resources.Load<AudioClip>($"Sound/BGM/{sourceName}");
    }
    public static AudioClip LoadSFX(string sourceName)
    {
        return Resources.Load<AudioClip>($"Sound/SFX/{sourceName}");
    }
    public static AudioClip LoadSystemSound(string sourceName)
    {
        return Resources.Load<AudioClip>($"Sound/System Sound/{sourceName}");
    }

}
