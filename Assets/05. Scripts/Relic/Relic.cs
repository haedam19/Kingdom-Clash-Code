using System;
using System.Collections.Generic;
using BuffSystem;
using UnityEngine;

[System.Serializable]
public class Relic
{
    public int id;
    public string category;
    public string name;
    public string description;
    public RelicManager.RelicRarity rarity;
    public IReadOnlyList<BuffDescriptor> buffs => _buffs;
    readonly List<BuffDescriptor> _buffs = new List<BuffDescriptor>();

    public Relic(int id, string category, string name, string description, List<RelicBuffDTO> buffDataList)
    {
        this.id = id;
        this.category = category ?? string.Empty;
        this.name = string.IsNullOrEmpty(name) ? $"Relic_{id}" : name;
        this.description = description;

        if (System.Enum.IsDefined(typeof(RelicManager.RelicRarity), id / 1000))
        {
            this.rarity = (RelicManager.RelicRarity)(id / 1000);
        }
        else
        {
            this.rarity = RelicManager.RelicRarity.None;
            Debug.LogWarning($"[Relic] Unexpected rarity value from id={id}.");
        }

        if (buffDataList == null)
            return;

        for (int i = 0; i < buffDataList.Count; i++)
        {
            if (TryCreateDescriptor(buffDataList[i], out BuffDescriptor descriptor))
                _buffs.Add(descriptor);
        }
    }

    bool TryCreateDescriptor(RelicBuffDTO data, out BuffDescriptor descriptor)
    {
        descriptor = default;
        if (data == null)
        {
            Debug.LogWarning($"[Relic] Null buff entry found. relicId={id}");
            return false;
        }

        if (!TryParseEnum(data.buffType, out BuffType buffType))
        {
            Debug.LogWarning($"[Relic] Failed to parse buffType '{data.buffType}'. relicId={id}");
            return false;
        }
        if (!TryParseEnum(data.buffTarget, out BuffTarget buffTarget))
        {
            Debug.LogWarning($"[Relic] Failed to parse buffTarget '{data.buffTarget}'. relicId={id}");
            return false;
        }
        if (!TryParseEnum(data.buffCategory, out StatSystem.StatCategory buffCategory))
        {
            Debug.LogWarning($"[Relic] Failed to parse buffCategory '{data.buffCategory}'. relicId={id}");
            return false;
        }
        if (!TryParseEnum(data.buffStat, out StatSystem.Stat buffStat))
        {
            Debug.LogWarning($"[Relic] Failed to parse buffStat '{data.buffStat}'. relicId={id}");
            return false;
        }
        if (!TryParseEnum(data.buffOperation, out BuffOperation buffOperation))
        {
            Debug.LogWarning($"[Relic] Failed to parse buffOperation '{data.buffOperation}'. relicId={id}");
            return false;
        }

        descriptor = new BuffDescriptor
        {
            displayName = $"{name}:{buffStat}",
            buffType = buffType,
            buffTarget = buffTarget,
            buffCategory = buffCategory,
            buffStat = buffStat,
            buffOperation = buffOperation,
            value = data.value,
            duration = data.duration
        };

        if (descriptor.buffType == BuffType.Global && !Mathf.Approximately(descriptor.duration, 0f))
        {
            Debug.LogWarning($"[Relic] Global buff duration forced to 0. relicId={id}, stat={descriptor.buffStat}");
            descriptor.duration = 0f;
        }

        return true;
    }

    static bool TryParseEnum<TEnum>(string raw, out TEnum value) where TEnum : struct
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            value = default;
            return false;
        }

        return Enum.TryParse(raw, true, out value);
    }
}
