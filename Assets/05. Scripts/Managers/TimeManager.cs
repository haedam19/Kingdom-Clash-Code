using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public float GameTime { get; private set; }

    void Awake()
    {
        GameTime = 0f;
    }
    // Update is called once per frame
    void Update()
    {
        if (Managers.Instance.play)
            GameTime += Time.deltaTime;
    }

    public IEnumerator WaitForGameTimeSeconds(float time)
    {
        float startTime = GameTime;
        while (GameTime < startTime + time)
        {
            yield return null;
        }
    }
}
