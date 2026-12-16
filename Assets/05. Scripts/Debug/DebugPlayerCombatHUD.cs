#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;

// 플레이어 회복 또는 킬을 일부러 만드는 디버그 툴
// 10% 회복, 100% 회복, 킬 (최대 체력만큼 데미지) 버튼 제공
// 버튼 뿐만 아니라 H, J, K 키를 단축키로 사용
public class DebugPlayerCombatHUD : DebugHUD
{
    private const float WindowWidth = 300f;
    private const float WindowHeight = 140f;

    private PlayerController _player;

    public override string Title => "플레이어 전투 테스트";
    public override Rect Area => new Rect(0f, 0f, WindowWidth, WindowHeight);
    public override bool BlocksPlayerInput => true;

    public override void Init()
    {
        TryBindPlayer();
    }

    public override void Update()
    {
        if (!TryBindPlayer())
            return;

        if (Input.GetKeyDown(KeyCode.H))
            Heal(0.1f);
        else if (Input.GetKeyDown(KeyCode.J))
            Heal(1f);
        else if (Input.GetKeyDown(KeyCode.K))
            Kill();
    }

    public override void OnGUI()
    {
        GUILayout.BeginArea(Area, GUI.skin.box);
        GUILayout.Label("[F2] " + Title);

        if (!TryBindPlayer())
        {
            GUILayout.Label("플레이어를 찾는 중입니다.");
            GUILayout.EndArea();
            return;
        }

        GUILayout.Label(_player.isAlive
            ? $"체력: {_player.health:F0} / {_player.MaxHealth:F0}"
            : "플레이어 사망");

        bool previousEnabled = GUI.enabled;
        GUI.enabled = _player.isAlive;

        if (GUILayout.Button("[H] 최대 체력의 10% 회복"))
            Heal(0.1f);
        if (GUILayout.Button("[J] 최대 체력의 100% 회복"))
            Heal(1f);
        if (GUILayout.Button("[K] 킬 (최대 체력만큼 피해)"))
            Kill();

        GUI.enabled = previousEnabled;
        GUILayout.EndArea();
    }

    private bool TryBindPlayer()
    {
        if (_player == null)
            _player = Object.FindObjectOfType<PlayerController>();

        return _player != null;
    }

    private void Heal(float maxHealthRatio)
    {
        if (_player == null || !_player.isAlive)
            return;

        float maxHealth = _player.MaxHealth;
        _player.health = Mathf.Min(maxHealth, _player.health + maxHealth * maxHealthRatio);
    }

    private void Kill()
    {
        if (_player != null && _player.isAlive)
            _player.TakeDamage(_player.MaxHealth);
    }
}
#endif
