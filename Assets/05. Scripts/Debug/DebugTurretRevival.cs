#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

/// <summary>
/// 포탑의 사망 및 부활을 수동으로 반복 검증하기 위한 디버그 HUD입니다.
/// </summary>
public class DebugTurretRevival : DebugHUD
{
    private const float DamageAmount = 10000f;
    private const float ReviveHealthRatio = 0.2f;
    private const float WindowWidth = 330f;
    private const float WindowHeight = 230f;

    private static readonly string[] TurretNames =
    {
        "상단 외곽",
        "상단 내곽",
        "하단 외곽",
        "하단 내곽"
    };

    private readonly TurretController[] turrets = new TurretController[4];
    private string resultMessage = "포탑 참조를 찾는 중입니다.";

    public override string Title => "포탑 사망/부활 테스트";
    public override Rect Area => new Rect(0f, 0f, WindowWidth, WindowHeight);
    public override bool BlocksPlayerInput => true;

    public override void Init()
    {
        TryBindTurrets();
    }

    public override void Update()
    {
        if (!HasAllTurrets())
            TryBindTurrets();
    }

    public override void OnGUI()
    {
        GUILayout.BeginArea(Area, GUI.skin.box);
        GUILayout.Label("[F3] " + Title);

        for (int i = 0; i < turrets.Length; i++)
            DrawTurretControls(i);

        GUILayout.Space(4f);
        GUILayout.Label(resultMessage);
        GUILayout.EndArea();
    }

    private bool TryBindTurrets()
    {
        TurretManager turretManager = Managers.turretManager;
        if (turretManager == null)
            turretManager = Object.FindObjectOfType<TurretManager>();

        if (turretManager == null)
        {
            resultMessage = "TurretManager를 찾지 못했습니다.";
            return false;
        }

        if (turretManager.turrets != null && turretManager.turrets.Length >= turrets.Length)
        {
            for (int i = 0; i < turrets.Length; i++)
                turrets[i] = turretManager.turrets[i];
        }
        else
        {
            turrets[0] = turretManager.TopOuter;
            turrets[1] = turretManager.TopInner;
            turrets[2] = turretManager.BottomOuter;
            turrets[3] = turretManager.BottomInner;
        }

        if (!HasAllTurrets())
        {
            resultMessage = "일부 포탑 참조가 아직 준비되지 않았습니다.";
            return false;
        }

        resultMessage = "포탑 4개 참조를 확보했습니다.";
        return true;
    }

    private bool HasAllTurrets()
    {
        for (int i = 0; i < turrets.Length; i++)
        {
            if (turrets[i] == null)
                return false;
        }

        return true;
    }

    private void DrawTurretControls(int index)
    {
        TurretController turret = turrets[index];
        string state = turret == null
            ? "참조 없음"
            : turret.isAlive
                ? $"생존 {turret.health:F0}/{turret.MaxHealth:F0}"
                : "사망";

        GUILayout.BeginHorizontal();
        GUILayout.Label($"{TurretNames[index]}\n{state}", GUILayout.Width(105f));

        bool previousEnabled = GUI.enabled;
        GUI.enabled = turret != null && turret.isAlive;
        if (GUILayout.Button("10000 피해", GUILayout.Height(38f)))
        {
            turret.TakeDamage(DamageAmount);
            resultMessage = $"{TurretNames[index]} 포탑에 {DamageAmount:F0} 피해를 적용했습니다.";
        }

        GUI.enabled = turret != null && !turret.isAlive;
        if (GUILayout.Button("20% 부활", GUILayout.Height(38f)))
        {
            bool revived = turret.TryRevive(ReviveHealthRatio);
            resultMessage = revived
                ? $"{TurretNames[index]} 포탑을 최대 체력의 20%로 부활시켰습니다."
                : $"{TurretNames[index]} 포탑 부활에 실패했습니다.";
        }

        GUI.enabled = previousEnabled;
        GUILayout.EndHorizontal();
    }
}
#endif
