using UnityEngine;

public class RelicDropper : MonoBehaviour
{
    static RelicDropSpriteConfig spriteConfig;
    static RelicDropSpriteConfig SpriteConfig
    {
        get
        {
            if (spriteConfig == null)
            {
                spriteConfig = Resources.Load<RelicDropSpriteConfig>("Sprites/RelicDrops/RelicDropSpriteConfig");
            }
            return spriteConfig;
        }
    }

    static Sprite GetRelicDropSprite(int rarity)
    {
        return SpriteConfig?.GetSpriteByRarity(rarity);
    }

    static PlayerController player;

    internal static void ResetSessionState()
    {
        player = null;
    }
    static PlayerController Player
    {
        get
        {
            if (player == null)
            {
                player = FindObjectOfType<PlayerController>();
            }
            return player;
        }
    }

    static GameObject relicDropObj;
    static GameObject RelicDropObj
    {
        get
        {
            if (relicDropObj == null)
            {
                relicDropObj = Resources.Load<GameObject>("Prefabs/DropItems/RelicDrop");
            }
            return relicDropObj;
        }
    }

    public enum RelicRarityMethod
    {
        Deterministic,
        Stochastic
    }

    [Tooltip("Deterministc: Rarity 값으로 희귀도 고정\nStocastic: Rarity 이상 희귀도 가중 확률")]
    public RelicRarityMethod rarityMethod;
    [Tooltip("렐릭 드랍시 희귀도")]
    public int rarity = 1;
    [Range(0f, 1f)]
    public float dropChance;
    [Tooltip("플레이어와의 거리가 이 값보다 작을 때에만 드랍")]
    public float maxDistance;
    [Tooltip("플레이어의 마지막 공격 이후 렐릭 드랍이 유효한 시간(초)")]
    public float attackExpirationTime = 5f;

    // 플레이어로부터 마지막으로 공격받은 시간 추적
    private float timeSinceLastPlayerAttack = Mathf.Infinity;

    void Update()
    {
        // 마지막 플레이어 공격 이후 경과 시간 업데이트
        if (timeSinceLastPlayerAttack < Mathf.Infinity)
        {
            timeSinceLastPlayerAttack += Time.deltaTime;
        }
    }

    /// <summary>
    /// 플레이어에게 공격받았을 때 호출되어 타이머를 리셋합니다.
    /// </summary>
    public void OnPlayerAttack()
    {
        timeSinceLastPlayerAttack = 0f;
    }

    public void Drop()
    {
        if (Player == null)
            return;

        // 플레이어가 만료 시간 내에 공격한 적이 있는지 확인
        if (timeSinceLastPlayerAttack > attackExpirationTime)
            return;

        // 거리 계산
        Vector2 playerPos = player.transform.position;
        float distSquared = (playerPos - (Vector2)transform.position).sqrMagnitude;
        if (distSquared > maxDistance * maxDistance)
            return;

        RelicManager relicManager = Managers.relicManager;
        if (relicManager == null)
        {
            Debug.LogWarning("RelicManager not found. Cannot drop relic.");
            return;
        }

        // 드랍 확률 계산
        if (!CanDrop(dropChance))
            return;

        bool selected;
        int relicId;
        switch (rarityMethod)
        {
            case RelicRarityMethod.Deterministic:
                selected = relicManager.TrySelectWorldDropRelicId(rarity, out relicId);
                break;
            case RelicRarityMethod.Stochastic:
                selected = relicManager.TrySelectWorldDropRelicIdAtLeast(rarity, out relicId);
                break;
            default:
                selected = false;
                relicId = 0;
                break;
        }

        if (!selected)
        {
            Debug.LogWarning($"Failed to get valid relic ID (rarity={rarity}, method={rarityMethod})");
            return;
        }

        GameObject relicDropPrefab = RelicDropObj;
        if (relicDropPrefab == null)
        {
            Debug.LogWarning("Relic drop prefab not found. Cannot drop relic.");
            return;
        }

        GameObject relicDropObject = Instantiate(relicDropPrefab, transform.position, Quaternion.identity);
        DropInstance relicDrop = relicDropObject.GetComponent<DropInstance>();
        if (relicDrop == null)
        {
            Debug.LogError("Relic drop prefab does not contain DropInstance.");
            Destroy(relicDropObject);
            return;
        }

        relicDrop.player = Player;
        relicDrop.SetValues(relicId, GetRelicDropSprite(relicId / 1000));
        relicManager.DropHistory?.RecordDrop(relicId);
    }

    static public bool CanDrop(float probability, bool bUsePrd = true)
    {
        return bUsePrd ? RelicDropPRD.CanDrop(probability) : Random.value < probability;
    }
}
