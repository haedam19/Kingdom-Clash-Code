using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class RelicSystemTests
{
    private GameObject managerObject;
    private RelicManager relicManager;

    [SetUp]
    public void SetUp()
    {
        managerObject = new GameObject("RelicSystemTests_RelicManager");
        relicManager = managerObject.AddComponent<RelicManager>();
        MethodInfo awakeMethod = typeof(RelicManager).GetMethod(
            "Awake",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(awakeMethod);
        awakeMethod.Invoke(relicManager, null);

        FieldInfo notifyGroupField = typeof(RelicManager).GetField(
            "relicNotifyGroup",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(notifyGroupField);
        notifyGroupField.SetValue(relicManager, null);
        UnityEngine.Random.InitState(12345);
    }

    [TearDown]
    public void TearDown()
    {
        if (managerObject != null)
            UnityEngine.Object.DestroyImmediate(managerObject);
    }

    [Test]
    public void Acquire_UsesLowestEmptySlot_AndStoresDuplicate()
    {
        List<string> eventOrder = new List<string>();
        Action<RelicEvents.EquipmentChange> equipmentHandler = change => eventOrder.Add("Equipment");
        Action<RelicEvents.StorageChange> storageHandler = change => eventOrder.Add("Storage");
        Action<int> acquiredHandler = relicId => eventOrder.Add("Acquired");

        RelicEvents.EquipmentChanged += equipmentHandler;
        RelicEvents.StorageChanged += storageHandler;
        RelicEvents.RelicAcquired += acquiredHandler;
        try
        {
            Assert.IsTrue(relicManager.TryAcquireRelic(1001));
            Assert.AreEqual(1001, relicManager.GetEquippedRelicId(0));
            CollectionAssert.AreEqual(new[] { "Equipment", "Acquired" }, eventOrder);

            eventOrder.Clear();
            Assert.IsTrue(relicManager.TryAcquireRelic(1001));
            Assert.AreEqual(1, relicManager.GetStoredRelicQuantity(1001));
            CollectionAssert.AreEqual(new[] { "Storage", "Acquired" }, eventOrder);
        }
        finally
        {
            RelicEvents.EquipmentChanged -= equipmentHandler;
            RelicEvents.StorageChanged -= storageHandler;
            RelicEvents.RelicAcquired -= acquiredHandler;
        }
    }

    [Test]
    public void EquipAndUnequip_KeepSlotPosition_AndPublishStorageFirst()
    {
        Assert.IsTrue(relicManager.TryAcquireRelic(1001));
        Assert.IsTrue(relicManager.TryUnequipToStorage(0));

        List<string> eventOrder = new List<string>();
        RelicEvents.EquipmentChange lastEquipmentChange = default;
        Action<RelicEvents.StorageChange> storageHandler = change => eventOrder.Add("Storage");
        Action<RelicEvents.EquipmentChange> equipmentHandler = change =>
        {
            eventOrder.Add("Equipment");
            lastEquipmentChange = change;
        };

        RelicEvents.StorageChanged += storageHandler;
        RelicEvents.EquipmentChanged += equipmentHandler;
        try
        {
            Assert.IsTrue(relicManager.TryEquipFromStorage(1001, 3));
            CollectionAssert.AreEqual(new[] { "Storage", "Equipment" }, eventOrder);
            Assert.AreEqual(3, lastEquipmentChange.SlotIndex);
            Assert.IsNull(lastEquipmentChange.PreviousRelicId);
            Assert.AreEqual(1001, lastEquipmentChange.CurrentRelicId);

            eventOrder.Clear();
            Assert.IsTrue(relicManager.TryUnequipToStorage(3));
            CollectionAssert.AreEqual(new[] { "Storage", "Equipment" }, eventOrder);
            Assert.AreEqual(3, lastEquipmentChange.SlotIndex);
            Assert.AreEqual(1001, lastEquipmentChange.PreviousRelicId);
            Assert.IsNull(lastEquipmentChange.CurrentRelicId);
        }
        finally
        {
            RelicEvents.StorageChanged -= storageHandler;
            RelicEvents.EquipmentChanged -= equipmentHandler;
        }
    }

    [Test]
    public void CancelSelection_ReturnsEveryMaterial_AndPublishesMaterialsOnce()
    {
        Assert.IsTrue(relicManager.TryAcquireRelic(1001));
        Assert.IsTrue(relicManager.TryAcquireRelic(1001));
        Assert.IsTrue(relicManager.TryAcquireRelic(1001));
        Assert.AreEqual(2, relicManager.GetStoredRelicQuantity(1001));

        Assert.IsTrue(relicManager.Synthesis.TryAddMaterial(1001, 0));
        Assert.IsTrue(relicManager.Synthesis.TryAddMaterial(1001, 2));
        Assert.AreEqual(0, relicManager.GetStoredRelicQuantity(1001));

        int storageEventCount = 0;
        int materialsEventCount = 0;
        Action<RelicEvents.StorageChange> storageHandler = change =>
        {
            storageEventCount++;
            Assert.IsNull(relicManager.Synthesis.MaterialSlots[0]);
            Assert.IsNull(relicManager.Synthesis.MaterialSlots[2]);
        };
        Action materialsHandler = () => materialsEventCount++;

        RelicEvents.StorageChanged += storageHandler;
        relicManager.Synthesis.MaterialsChanged += materialsHandler;
        try
        {
            relicManager.Synthesis.CancelSelection();

            Assert.AreEqual(2, relicManager.GetStoredRelicQuantity(1001));
            Assert.AreEqual(2, storageEventCount);
            Assert.AreEqual(1, materialsEventCount);
        }
        finally
        {
            RelicEvents.StorageChanged -= storageHandler;
            relicManager.Synthesis.MaterialsChanged -= materialsHandler;
        }
    }

    [Test]
    public void Synthesize_HoldsResultUntilCollected_AndBlocksNewMaterials()
    {
        Assert.IsTrue(relicManager.TryAcquireRelic(1001));
        Assert.IsTrue(relicManager.TryAcquireRelic(1001));
        Assert.IsTrue(relicManager.TryAcquireRelic(1001));
        Assert.IsTrue(relicManager.Synthesis.TryAddMaterial(1001, 0));
        Assert.IsTrue(relicManager.Synthesis.TryAddMaterial(1001, 1));
        Assert.AreEqual(1, relicManager.Synthesis.GetExpectedRarity());

        List<string> eventOrder = new List<string>();
        RelicEvents.SynthesisResult synthesisResult = default;
        Action<RelicEvents.EquipmentChange> equipmentHandler = change => eventOrder.Add("Equipment");
        Action<RelicEvents.StorageChange> storageHandler = change => eventOrder.Add("Storage");
        Action<int> acquiredHandler = relicId => eventOrder.Add("Acquired");
        Action materialsHandler = () => eventOrder.Add("Materials");
        Action<RelicEvents.SynthesisResult> synthesisHandler = result =>
        {
            eventOrder.Add("Synthesis");
            synthesisResult = result;
        };

        RelicEvents.EquipmentChanged += equipmentHandler;
        RelicEvents.StorageChanged += storageHandler;
        RelicEvents.RelicAcquired += acquiredHandler;
        relicManager.Synthesis.MaterialsChanged += materialsHandler;
        RelicEvents.SynthesisCompleted += synthesisHandler;
        try
        {
            Assert.IsTrue(relicManager.Synthesis.TrySynthesize());
            CollectionAssert.AreEqual(
                new[] { "Materials", "Synthesis" },
                eventOrder);
            CollectionAssert.AreEqual(new[] { 1001, 1001 }, synthesisResult.ConsumedRelicIds);
            Assert.AreNotEqual(1001, synthesisResult.ResultRelicId);
            Assert.AreEqual(synthesisResult.ResultRelicId, relicManager.Synthesis.PendingResultRelicId);
            Assert.IsNull(relicManager.Synthesis.MaterialSlots[0]);
            Assert.IsNull(relicManager.Synthesis.MaterialSlots[1]);
            Assert.IsFalse(relicManager.Synthesis.TryAddMaterial(1001, 0));

            eventOrder.Clear();
            Assert.IsTrue(relicManager.Synthesis.TryCollectResult());
            CollectionAssert.AreEqual(new[] { "Equipment", "Acquired", "Materials" }, eventOrder);
            Assert.IsFalse(relicManager.Synthesis.HasPendingResult);
        }
        finally
        {
            RelicEvents.EquipmentChanged -= equipmentHandler;
            RelicEvents.StorageChanged -= storageHandler;
            RelicEvents.RelicAcquired -= acquiredHandler;
            relicManager.Synthesis.MaterialsChanged -= materialsHandler;
            RelicEvents.SynthesisCompleted -= synthesisHandler;
        }
    }

    [Test]
    public void WorldDropSelection_PrefersUnownedAndNotRecentlyDroppedRelic()
    {
        Assert.IsTrue(relicManager.TryAcquireRelic(1001));
        Assert.IsTrue(relicManager.TryAcquireRelic(1002));
        relicManager.DropHistory.RecordDrop(1003);

        Assert.IsTrue(relicManager.TrySelectWorldDropRelicId(1, out int relicId));
        Assert.AreEqual(1004, relicId);

        Assert.IsTrue(relicManager.TryAcquireRelic(1003));
        Assert.IsTrue(relicManager.TryAcquireRelic(1004));
        Assert.IsTrue(relicManager.TrySelectWorldDropRelicId(1, out relicId));
        Assert.IsTrue(relicManager.relicDataTable.ContainsKey(relicId));
        Assert.AreEqual(1, relicId / 1000);
    }

    [Test]
    public void ReplaceEquipment_PublishesOnlyFinalState_AndRejectsDuplicates()
    {
        relicManager.TryAcquireRelic(1001);
        relicManager.TryAcquireRelic(1002);
        relicManager.TryAcquireRelic(1002);
        Assert.IsFalse(relicManager.TryReplaceEquippedFromStorage(1002, 0));
        Assert.AreEqual(1001, relicManager.GetEquippedRelicId(0));
        relicManager.TryUnequipToStorage(1);
        List<string> events = new List<string>();
        Action<RelicEvents.StorageChange> storage = change =>
        {
            Assert.AreEqual(1002, relicManager.GetEquippedRelicId(0));
            Assert.AreEqual(1, relicManager.GetStoredRelicQuantity(1001));
            Assert.AreEqual(1, relicManager.GetStoredRelicQuantity(1002));
            events.Add("Storage");
        };
        Action<RelicEvents.EquipmentChange> equipment = change =>
        {
            Assert.AreEqual(1001, change.PreviousRelicId);
            Assert.AreEqual(1002, change.CurrentRelicId);
            events.Add("Equipment");
        };
        RelicEvents.StorageChanged += storage;
        RelicEvents.EquipmentChanged += equipment;
        try
        {
            Assert.IsTrue(relicManager.TryReplaceEquippedFromStorage(1002, 0));
            CollectionAssert.AreEqual(new[] { "Storage", "Storage", "Equipment" }, events);
            events.Clear();
            Assert.IsTrue(relicManager.TryReplaceEquippedFromStorage(1002, 0));
            Assert.IsFalse(relicManager.TryReplaceEquippedFromStorage(2001, 0));
            Assert.IsEmpty(events);
        }
        finally
        {
            RelicEvents.StorageChanged -= storage;
            RelicEvents.EquipmentChanged -= equipment;
        }
    }

    [Test]
    public void ReplaceMaterial_PreservesQuantities_AndFailedSelection()
    {
        relicManager.TryAcquireRelic(1001);
        relicManager.TryAcquireRelic(1001);
        relicManager.TryAcquireRelic(1002);
        relicManager.TryAcquireRelic(1002);
        relicManager.Synthesis.TryAddMaterial(1001, 2);
        Assert.IsFalse(relicManager.Synthesis.TryReplaceMaterial(2001, 2));
        Assert.AreEqual(1001, relicManager.Synthesis.MaterialSlots[2]);
        List<string> events = new List<string>();
        Action<RelicEvents.StorageChange> storage = change =>
        {
            Assert.AreEqual(1002, relicManager.Synthesis.MaterialSlots[2]);
            Assert.AreEqual(1, relicManager.GetStoredRelicQuantity(1001));
            Assert.AreEqual(0, relicManager.GetStoredRelicQuantity(1002));
            events.Add("Storage");
        };
        Action materials = () => events.Add("Materials");
        RelicEvents.StorageChanged += storage;
        relicManager.Synthesis.MaterialsChanged += materials;
        try
        {
            Assert.IsTrue(relicManager.Synthesis.TryReplaceMaterial(1002, 2));
            CollectionAssert.AreEqual(new[] { "Storage", "Storage", "Materials" }, events);
        }
        finally
        {
            RelicEvents.StorageChanged -= storage;
            relicManager.Synthesis.MaterialsChanged -= materials;
        }
        relicManager.Synthesis.CancelSelection();
        Assert.AreEqual(1, relicManager.GetStoredRelicQuantity(1001));
        Assert.AreEqual(1, relicManager.GetStoredRelicQuantity(1002));
    }

    [Test]
    public void RelicPopup_ClicksUseFirstEmptySlot_AndTabExitReturnsMaterials()
    {
        RelicManager previous = Managers.relicManager;
        GameObject popupObject = new GameObject("RelicPopupTest");
        popupObject.SetActive(false);
        try
        {
            Managers.relicManager = relicManager;
            relicManager.TryAcquireRelic(1001);
            relicManager.TryUnequipToStorage(0);
            PUI_Relic popup = popupObject.AddComponent<PUI_Relic>();
            popupObject.SetActive(true);
            // EditMode에서는 일반 MonoBehaviour의 활성화 콜백을 직접 호출합니다.
            InvokePopupLifecycle(popup, "OnEnable");
            popup.ClickInventory(1001);
            Assert.AreEqual(1001, relicManager.GetEquippedRelicId(0));
            relicManager.TryAcquireRelic(1001);
            popup.SetTab(true);
            popup.ClickInventory(1001);
            Assert.AreEqual(1001, relicManager.Synthesis.MaterialSlots[0]);
            popup.SetTab(true);
            Assert.AreEqual(1, relicManager.Synthesis.MaterialCount);
            popup.SetTab(false);
            Assert.AreEqual(0, relicManager.Synthesis.MaterialCount);
            Assert.AreEqual(1, relicManager.GetStoredRelicQuantity(1001));
            popup.SetTab(true);
            popup.ClickInventory(1001);
            popupObject.SetActive(false);
            InvokePopupLifecycle(popup, "OnDisable");
            Assert.AreEqual(0, relicManager.Synthesis.MaterialCount);
            popupObject.SetActive(true);
            InvokePopupLifecycle(popup, "OnEnable");
            Assert.IsFalse(popup.IsSynthesisMode);
        }
        finally
        {
            PUI_Relic popup = popupObject.GetComponent<PUI_Relic>();
            if (popup != null) InvokePopupLifecycle(popup, "OnDisable");
            UnityEngine.Object.DestroyImmediate(popupObject);
            Managers.relicManager = previous;
        }
    }

    private static void InvokePopupLifecycle(PUI_Relic popup, string method)
    {
        typeof(PUI_Relic).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(popup, null);
    }

    [Test]
    public void InventoryDrag_DoesNotAlsoClick_AndRightClickDoesNotMove()
    {
        GameObject eventObject = new GameObject("RelicInputTest", typeof(UnityEngine.EventSystems.EventSystem));
        GameObject cellObject = new GameObject("RelicCellTest", typeof(RectTransform));
        try
        {
            RelicInventoryCellView cell = cellObject.AddComponent<RelicInventoryCellView>();
            cell.Bind(1001, 2, null);
            int clicks = 0;
            cell.Clicked += id => clicks++;
            UnityEngine.EventSystems.PointerEventData data = new UnityEngine.EventSystems.PointerEventData(
                eventObject.GetComponent<UnityEngine.EventSystems.EventSystem>());
            data.button = UnityEngine.EventSystems.PointerEventData.InputButton.Left;
            cell.OnPointerDown(data);
            cell.OnBeginDrag(data);
            cell.OnEndDrag(data);
            cell.OnPointerClick(data);
            Assert.AreEqual(0, clicks);
            cell.OnPointerDown(data);
            cell.OnPointerClick(data);
            Assert.AreEqual(1, clicks);
            data.button = UnityEngine.EventSystems.PointerEventData.InputButton.Right;
            cell.OnPointerDown(data);
            cell.OnPointerClick(data);
            Assert.AreEqual(1, clicks);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(cellObject);
            UnityEngine.Object.DestroyImmediate(eventObject);
        }
    }

    [Test]
    public void EffectSummary_ExcludesStorage_AndAddsMatchingContributions()
    {
        relicManager.TryAcquireRelic(1001);
        relicManager.TryAcquireRelic(2001);
        relicManager.TryAcquireRelic(1001);
        List<string> rows = new RelicEffectSummaryProvider().Build(relicManager);
        Assert.Contains("Player Damage +40%", rows);
        Assert.Contains("Player Attack Speed +35%", rows);
    }

    [Test]
    public void EffectSummary_ExpressesGoldBasedDamagePerOneBonusDamage()
    {
        RelicEffectSummaryProvider provider = new RelicEffectSummaryProvider();

        Assert.IsTrue(relicManager.TryAcquireRelic(1004));
        Assert.Contains("All attacks deal +1 bonus damage per 400 Gold held.", provider.Build(relicManager));

        Assert.IsTrue(relicManager.TryAcquireRelic(4004));
        Assert.Contains("All attacks deal +1 bonus damage per 200 Gold held.", provider.Build(relicManager));
    }
}
