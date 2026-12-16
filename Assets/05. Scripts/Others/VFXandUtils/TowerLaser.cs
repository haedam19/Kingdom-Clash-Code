using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TowerLaser : MonoBehaviour
{
    private LineRenderer lineRenderer;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();

        lineRenderer.positionCount = 2;
        lineRenderer.enabled = false;
    }

    public void Play(Vector3 from, Vector3 to)
    {
        StartLaser();
        lineRenderer.SetPosition(0, from);
        lineRenderer.SetPosition(1, to);
        // Debug.Log("레이저 발사");
    }

    public void StartLaser()
    {
        lineRenderer.enabled = true;
    }

    public void StopLaser()
    {
        lineRenderer.enabled=false;
    }
}
