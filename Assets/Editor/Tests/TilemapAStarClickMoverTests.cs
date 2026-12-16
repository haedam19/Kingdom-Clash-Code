using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TilemapAStarClickMoverTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private GameObject root;
    private Tile wallTile;
    private TilemapAStarClickMover mover;
    private BoxCollider2D wall;
    private Vector3 goal;

    private List<Vector3> Path => (List<Vector3>)Get("_path");

    [SetUp]
    public void SetUp()
    {
        // 기존 씬의 콜라이더와 떨어진 위치에 독립적인 테스트용 맵을 만듭니다.
        root = new GameObject("TilemapAStarClickMoverTests", typeof(Grid));
        root.transform.position = new Vector3(10000f, 10000f, 0f);
        GameObject tiles = Child("Walls");
        Tilemap tilemap = tiles.AddComponent<Tilemap>();
        wallTile = ScriptableObject.CreateInstance<Tile>();
        tilemap.SetTile(new Vector3Int(-1, -3, 0), wallTile);
        tilemap.SetTile(new Vector3Int(8, 3, 0), wallTile);
        for (int y = -1; y <= 1; y++)
            tilemap.SetTile(new Vector3Int(3, y, 0), wallTile);
        TilemapAStarPathfinder pathfinder = tiles.AddComponent<TilemapAStarPathfinder>();
        typeof(TilemapAStarPathfinder).GetField("_wallTilemap", Private).SetValue(pathfinder, tilemap);

        GameObject obstacle = Child("WallCollider");
        obstacle.layer = 31;
        obstacle.transform.localPosition = new Vector3(3.5f, 0.5f, 0f);
        wall = obstacle.AddComponent<BoxCollider2D>();
        wall.size = new Vector2(1f, 3f);

        GameObject player = Child("Player");
        player.transform.localPosition = new Vector3(0.8f, 0.5f, 0f);
        CapsuleCollider2D capsule = player.AddComponent<CapsuleCollider2D>();
        capsule.size = new Vector2(0.2f, 0.2f);
        mover = player.AddComponent<TilemapAStarClickMover>();
        Set("_pathfinder", pathfinder);
        Set("_capsuleCollider", capsule);
        Set("_wallRaycastMask", 1 << 31);
        Set("_wallLayerMask", (LayerMask)(1 << 31));
        goal = root.transform.position + new Vector3(6.5f, 0.5f, 0f);
        Physics2D.SyncTransforms();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(wallTile);
    }

    [Test]
    public void AStar_WhenSecondCellIsReachable_SkipsStartCellCenter()
    {
        mover.SetDestination(goal);
        Assert.IsTrue(mover.IsPathMoving);
        Assert.Greater(Path.Count, 1);
        Assert.AreNotEqual(root.transform.position + new Vector3(0.5f, 0.5f, 0f), Path[0]);
        Assert.AreEqual(goal, Path[Path.Count - 1]);
    }

    [Test]
    public void AStar_WhenSecondCellIsBlocked_KeepsStartCellCenter()
    {
        // 검사 레이를 모두 막아 경로의 첫 지점을 생략할 수 없도록 합니다.
        wall.transform.position = mover.transform.position;
        wall.size = new Vector2(10f, 10f);
        Physics2D.SyncTransforms();
        mover.SetDestination(goal);
        Assert.AreEqual(root.transform.position + new Vector3(0.5f, 0.5f, 0f), Path[0]);
    }

    [Test]
    public void AStar_RepeatedNearbyDestination_PreservesPathProgressAndDirection()
    {
        mover.SetDestination(goal);
        Vector3[] previous = Path.ToArray();
        Set("_pathIndex", 1);
        Set("_currentMoveDirection", Vector2.right);
        mover.SetDestination(goal + new Vector3(0.05f, 0f, 0f));
        CollectionAssert.AreEqual(previous, Path);
        Assert.AreEqual(1, Get("_pathIndex"));
        Assert.AreEqual(Vector2.right, mover.CurrentMoveDirection);
        Assert.AreEqual(goal, Get("_destination"));
    }

    [Test]
    public void AStar_DifferentDestination_ReplacesPath()
    {
        mover.SetDestination(goal);
        Set("_pathIndex", 1);
        Vector3 nextGoal = goal + Vector3.up;
        mover.SetDestination(nextGoal);
        Assert.AreEqual(0, Get("_pathIndex"));
        Assert.AreEqual(nextGoal, Path[Path.Count - 1]);
    }

    [Test]
    public void AStar_AfterCancellation_AcceptsNearbyDestination()
    {
        mover.SetDestination(goal);
        Call("CancelPath");
        Vector3 nextGoal = goal + new Vector3(0.05f, 0f, 0f);
        mover.SetDestination(nextGoal);
        Assert.IsTrue(mover.IsPathMoving);
        Assert.AreEqual(nextGoal, Get("_destination"));
    }

    [Test]
    public void DirectPath_NearbyDestination_StillUpdatesExactTarget()
    {
        mover.SetDestination(goal);
        wall.enabled = false;
        Physics2D.SyncTransforms();
        Vector3 nextGoal = goal + new Vector3(0.05f, 0f, 0f);
        mover.SetDestination(nextGoal);
        Assert.AreEqual(1, Path.Count);
        Assert.AreEqual(nextGoal, Path[0]);
        Assert.AreEqual(nextGoal, Get("_destination"));
    }

    [Test]
    public void AStar_SingleCellPath_IsNotRemoved()
    {
        Set("_useDirectLineWhenClear", false);
        mover.SetDestination(mover.transform.position);
        Assert.IsTrue(mover.IsPathMoving);
        Assert.AreEqual(1, Path.Count);
        Assert.AreEqual(root.transform.position + new Vector3(0.5f, 0.5f, 0f), Path[0]);
    }

    private GameObject Child(string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(root.transform, false);
        return child;
    }

    private object Get(string name) => typeof(TilemapAStarClickMover).GetField(name, Private).GetValue(mover);
    private void Set(string name, object value) => typeof(TilemapAStarClickMover).GetField(name, Private).SetValue(mover, value);
    private void Call(string name) => typeof(TilemapAStarClickMover).GetMethod(name, Private).Invoke(mover, null);
}
