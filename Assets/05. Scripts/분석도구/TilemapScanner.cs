#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.Tilemaps;
using System.Collections.Generic;

public class TilemapScanner : MonoBehaviour
{
    [MenuItem("Tools/Scan Tilemap")]
    static void ScanTilemap()
    {
        GameObject selectedGO = Selection.activeGameObject;
        if (selectedGO == null)
        {
            Debug.LogError("먼저 타일맵 GameObject를 선택하세요.");
            return;
        }

        Tilemap tilemap = selectedGO.GetComponent<Tilemap>();
        if (tilemap == null)
        {
            Debug.LogError("선택한 GameObject에 Tilemap 컴포넌트가 없습니다.");
            return;
        }

        BoundsInt bounds = tilemap.cellBounds;
        HashSet<TileBase> uniqueTiles = new HashSet<TileBase>();
        int totalTileCount = 0;

        foreach (Vector3Int pos in bounds.allPositionsWithin)
        {
            TileBase tile = tilemap.GetTile(pos);
            if (tile != null)
            {
                uniqueTiles.Add(tile);
                totalTileCount++;
            }
        }

        Debug.Log($"=== 타일맵 분석 결과 ===");
        Debug.Log($"- 타일맵 오브젝트: {selectedGO.name}");
        Debug.Log($"- 사용된 타일 종류 수: {uniqueTiles.Count}");
        Debug.Log($"- 배치된 총 타일 수: {totalTileCount}");
        foreach (var tile in uniqueTiles)
        {
            string path = AssetDatabase.GetAssetPath(tile);
            Debug.Log($"Tile: {tile.name} | Path: {path}");
        }
    }
}
#endif