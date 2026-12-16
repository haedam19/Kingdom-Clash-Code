using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class DragStateControllerTests
{
    private const float DefaultDrag = 5f;
    private Rigidbody2D body;
    private DragStateController controller;

    [SetUp]
    public void SetUp()
    {
        GameObject unit = new GameObject("Drag state test unit");
        body = unit.AddComponent<Rigidbody2D>();
        body.drag = DefaultDrag;
        controller = unit.AddComponent<DragStateController>();
        typeof(DragStateController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(controller, null);
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(body.gameObject);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void KnockbackOverridesBraking_AndRestoresRemainingState(bool knockbackEndsFirst)
    {
        DragStateController.Handle dash = controller.Acquire(DragStateController.State.Dash);
        Assert.AreEqual(0f, body.drag);
        controller.UpdateRequest(dash, DragStateController.State.Braking);
        Assert.AreEqual(45f, body.drag);

        DragStateController.Handle knockback = controller.Acquire(DragStateController.State.Knockback);
        Assert.AreEqual(0f, body.drag);

        controller.Release(knockbackEndsFirst ? knockback : dash);
        Assert.AreEqual(knockbackEndsFirst ? 45f : 0f, body.drag);
        controller.Release(knockbackEndsFirst ? dash : knockback);
        Assert.AreEqual(DefaultDrag, body.drag);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void OverlappingZeroDragRequests_RestoreOnlyAfterBothEnd(bool dashEndsFirst)
    {
        DragStateController.Handle dash = controller.Acquire(DragStateController.State.Dash);
        DragStateController.Handle knockback = controller.Acquire(DragStateController.State.Knockback);

        controller.Release(dashEndsFirst ? dash : knockback);
        Assert.AreEqual(0f, body.drag);
        controller.Release(dashEndsFirst ? knockback : dash);
        Assert.AreEqual(DefaultDrag, body.drag);
    }

    [Test]
    public void ResetInvalidatesOldHandles()
    {
        DragStateController.Handle oldHandle = controller.Acquire(DragStateController.State.Dash);
        controller.Reset();
        Assert.AreEqual(DefaultDrag, body.drag);

        DragStateController.Handle currentHandle = controller.Acquire(DragStateController.State.Braking);
        controller.Release(oldHandle);
        controller.UpdateRequest(oldHandle, DragStateController.State.Knockback);
        Assert.AreEqual(45f, body.drag);
        controller.Release(currentHandle);
        Assert.AreEqual(DefaultDrag, body.drag);
    }
}
