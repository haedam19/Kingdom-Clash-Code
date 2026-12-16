using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EventDelegate : MonoBehaviour
{
    [SerializeField] private UnityEvent _event;

    public void Invoke()
    {
        _event.Invoke();
    }

    public void AddListener(UnityAction call)
    {
        _event.AddListener(call);
    }
}
