using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
public sealed class DragStateController : MonoBehaviour
{
    public enum State
    {
        Braking,
        Dash,
        Knockback
    }

    public sealed class Handle
    {
        internal Handle() { }
    }

    private readonly Dictionary<Handle, State> requests = new Dictionary<Handle, State>();
    private Rigidbody2D body;
    private float defaultDrag;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        defaultDrag = body.drag;
    }

    private void OnDisable()
    {
        Reset();
    }

    public Handle Acquire(State state)
    {
        if (body == null || !isActiveAndEnabled)
            return null;

        Handle handle = new Handle();
        requests.Add(handle, state);
        ApplyDrag();
        return handle;
    }

    public void UpdateRequest(Handle handle, State state)
    {
        if (handle == null || !requests.ContainsKey(handle))
            return;

        requests[handle] = state;
        ApplyDrag();
    }

    public void Release(Handle handle)
    {
        if (handle != null && requests.Remove(handle))
            ApplyDrag();
    }

    public void Reset()
    {
        requests.Clear();
        if (body != null)
            body.drag = defaultDrag;
    }

    private void ApplyDrag()
    {
        float drag = defaultDrag;
        foreach (State state in requests.Values)
        {
            if (state == State.Dash || state == State.Knockback)
            {
                drag = 0f;
                break;
            }

            drag = 45f;
        }

        body.drag = drag;
    }
}
