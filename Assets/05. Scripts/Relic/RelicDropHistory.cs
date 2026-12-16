using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RelicDropHistory
{
    public readonly struct RelicDropRecord
    {
        public int RelicId { get; init; }
        public float ExpiresAt { get; init; }
    }

    public const float RetentionDuration = 5f;

    private Queue<RelicDropRecord> history = new Queue<RelicDropRecord>();

    public void RecordDrop(int relicId)
    {
        RemoveExpiredRecords();

        float expiresAt = GetCurrentTime() + RetentionDuration;
        history.Enqueue(new RelicDropRecord { RelicId = relicId, ExpiresAt = expiresAt });
    }

    // Query Methods

    public bool HasRecentlyDropped(int relicId)
    {
        RemoveExpiredRecords();

        foreach (RelicDropRecord record in history)
        {
            if (record.RelicId == relicId)
                return true;
        }

        return false;
    }

    public List<int> GetRecentlyDroppedRelics()
    {
        RemoveExpiredRecords();

        List<int> relicIds = new List<int>(history.Count);
        foreach (RelicDropRecord record in history)
            relicIds.Add(record.RelicId);

        return relicIds;
    }

    public List<int> GetRecentlyDroppedRelicsOfRarity(int rarity)
    {
        return GetRecentlyDroppedRelicsOfRarity(rarity, rarity);
    }

    public List<int> GetRecentlyDroppedRelicsOfRarity(int minRarity, int maxRarity)
    {
        RemoveExpiredRecords();

        List<int> relicIds = new List<int>();
        if (minRarity > maxRarity)
            return relicIds;

        foreach (RelicDropRecord record in history)
        {
            int rarity = record.RelicId / 1000;
            if (rarity >= minRarity && rarity <= maxRarity)
                relicIds.Add(record.RelicId);
        }

        return relicIds;
    }

    /// <summary>
    /// 만료된 기록을 제거.
    /// 현재는 매 프레임 할 필요가 없어 API 호출시마다 한 번에 처리하는 lazy 방식으로 사용.
    /// </summary>
    private void RemoveExpiredRecords()
    {
        float currentTime = GetCurrentTime();
        while (history.Count > 0 && history.Peek().ExpiresAt <= currentTime)
        {
            history.Dequeue();
        }
    }

    private static float GetCurrentTime()
    {
        return Managers.timeManager != null
            ? Managers.timeManager.GameTime
            : Time.realtimeSinceStartup;
    }
}
