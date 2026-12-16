using UnityEngine;

public static class RelicUIFormat
{
    public static Sprite Icon(RelicManager manager, int? id)
    {
        if (manager == null || !id.HasValue) return null;
        if (manager.relicImageTable.TryGetValue(id.Value, out Sprite sprite)) return sprite;
        manager.relicImageTable.TryGetValue(0, out sprite);
        return sprite;
    }

    public static string Rarity(int rarity)
    {
        switch (rarity)
        {
            case 1: return "Common";
            case 2: return "Uncommon";
            case 3: return "Rare";
            case 4: return "Unique";
            default: return "None";
        }
    }

    public static string Category(string category)
    {
        switch (category)
        {
            case "Player": return "Player";
            case "Turret": return "Turret";
            case "Mercenary": return "Mercenary";
            case "Economy": return "Economy";
            default: return category;
        }
    }
}
