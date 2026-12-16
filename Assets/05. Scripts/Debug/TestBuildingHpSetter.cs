using System.Collections;
using UnityEngine;

/// <summary>
/// 테스트용: 게임 진입 시 넥서스(마왕성)와 각 포탑의 체력을 최대체력 대비 지정 비율로 설정합니다.
/// 수리 UI 테스트 등 손상된 건물 상태를 재현할 때 사용합니다.
/// 에디터와 Development Build에서만 동작하며, 릴리즈 빌드에서는 아무것도 하지 않습니다.
/// </summary>
public class TestBuildingHpSetter : MonoBehaviour
{
    [Header("최대체력 대비 시작 체력 비율 (0~1)")]
    [Range(0f, 1f)]
    [SerializeField] private float _nexusHpRate = 1f;

    [Tooltip("TurretManager.turrets[0]")]
    [Range(0f, 1f)]
    [SerializeField] private float _topOuterHpRate = 1f;

    [Tooltip("TurretManager.turrets[1]")]
    [Range(0f, 1f)]
    [SerializeField] private float _topInnerHpRate = 1f;

    [Tooltip("TurretManager.turrets[2]")]
    [Range(0f, 1f)]
    [SerializeField] private float _bottomOuterHpRate = 1f;

    [Tooltip("TurretManager.turrets[3]")]
    [Range(0f, 1f)]
    [SerializeField] private float _bottomInnerHpRate = 1f;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    void Start()
    {
        StartCoroutine(ApplyInitialHp());
    }

    IEnumerator ApplyInitialHp()
    {
        // TurretManager.Start의 turrets 배열 구성과 각 유닛의 스탯 초기화(MaxHealth 확정)가
        // 끝난 뒤 동작해야 하므로 준비될 때까지 대기
        yield return new WaitUntil(() =>
            Managers.turretManager != null
            && Managers.turretManager.Nexus != null
            && Managers.turretManager.turrets != null
            && Managers.turretManager.turrets.Length > 0
            && Managers.turretManager.Nexus.MaxHealth > 0f);

        TurretManager turretManager = Managers.turretManager;

        SetHpRate(turretManager.Nexus, _nexusHpRate, "Nexus");

        float[] turretRates = { _topOuterHpRate, _topInnerHpRate, _bottomOuterHpRate, _bottomInnerHpRate };
        for (int i = 0; i < turretRates.Length; i++)
        {
            if (i >= turretManager.turrets.Length) break;
            SetHpRate(turretManager.turrets[i], turretRates[i], $"turrets[{i}]");
        }

        Debug.Log("[TestBuildingHpSetter] 시작 건물 체력 설정 완료.");
    }

    private static void SetHpRate(TurretController turret, float rate, string label)
    {
        if (turret == null)
        {
            Debug.LogWarning($"[TestBuildingHpSetter] {label} 참조가 비어 있어 건너뜁니다.");
            return;
        }

        float maxHealth = turret.MaxHealth;
        if (maxHealth <= 0f)
        {
            Debug.LogWarning($"[TestBuildingHpSetter] {label}의 MaxHealth가 아직 준비되지 않아 건너뜁니다.");
            return;
        }

        turret.health = maxHealth * Mathf.Clamp01(rate);
        turret.UpdateHealthBar();
    }

    private static void SetHpRate(NexusController nexus, float rate, string label)
    {
        if (nexus == null)
        {
            Debug.LogWarning($"[TestBuildingHpSetter] {label} 참조가 비어 있어 건너뜁니다.");
            return;
        }

        float maxHealth = nexus.MaxHealth;
        if (maxHealth <= 0f)
        {
            Debug.LogWarning($"[TestBuildingHpSetter] {label}의 MaxHealth가 아직 준비되지 않아 건너뜁니다.");
            return;
        }

        nexus.health = maxHealth * Mathf.Clamp01(rate);
        nexus.UpdateHealthBar();
    }
#endif
}
