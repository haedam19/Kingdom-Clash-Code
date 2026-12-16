using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class RelicInventoryView : MonoBehaviour
{
    [SerializeField] private RelicInventoryCellView cellPrefab;
    [SerializeField] private Transform content;
    [SerializeField] private GameObject emptyState;
    private readonly Dictionary<int, RelicInventoryCellView> cells = new Dictionary<int, RelicInventoryCellView>();
    public event Action<int> Clicked;
    public event Action<RelicInventoryCellView, PointerEventData> DragStarted;
    public event Action<PointerEventData> DragMoved;
    public event Action DragEnded;
    public event Action<RelicInventoryCellView, bool> Hovered;

    public void Refresh(RelicManager manager)
    {
        if (cellPrefab == null || content == null || manager == null) return;
        List<int> removed = new List<int>();
        foreach (KeyValuePair<int, RelicInventoryCellView> entry in cells)
        {
            if (manager.GetStoredRelicQuantity(entry.Key) > 0) continue;
            // 지연된 Destroy 전에도 레이아웃과 입력에서 즉시 제외합니다.
            entry.Value.gameObject.SetActive(false);
            Destroy(entry.Value.gameObject);
            removed.Add(entry.Key);
        }
        foreach (int id in removed) cells.Remove(id);

        List<int> ids = new List<int>(manager.StoredRelics.Keys);
        ids.Sort();
        for (int i = 0; i < ids.Count; i++)
        {
            int id = ids[i];
            if (!cells.TryGetValue(id, out RelicInventoryCellView cell))
            {
                cell = Instantiate(cellPrefab, content);
                cells.Add(id, cell);
                cell.Clicked += value => Clicked?.Invoke(value);
                cell.DragStarted += (source, data) => DragStarted?.Invoke(source, data);
                cell.DragMoved += data => DragMoved?.Invoke(data);
                cell.DragEnded += () => DragEnded?.Invoke();
                cell.Hovered += (source, entered) => Hovered?.Invoke(source, entered);
            }
            cell.Bind(id, manager.GetStoredRelicQuantity(id), RelicUIFormat.Icon(manager, id));
            cell.transform.SetSiblingIndex(i);
            cell.gameObject.SetActive(true);
        }
        if (emptyState != null) emptyState.SetActive(ids.Count == 0);
    }
}
