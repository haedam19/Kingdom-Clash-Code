using System.Collections.Generic;

internal interface IRelicSynthesisInventory
{
    bool IsValidRelicId(int relicId);
    bool TryTakeFromStorage(int relicId);
    bool TryExchangeStoredRelic(int incomingId, int returnedId);
    void ReturnToStorage(int relicId);
    void ReturnAllToStorage(IReadOnlyList<int> relicIds);
    bool TrySelectSynthesisResultIdAtLeast(int minimumRarity, out int relicId);
    bool TryAcquireRelic(int relicId);
}
