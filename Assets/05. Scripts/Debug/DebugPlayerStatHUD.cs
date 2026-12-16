#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using StatSystem;
using UnityEngine;

// PlayerStatComponent와 그 PlayerStatConfig의 상세 값을 표시하는 디버그 HUD.
//
//  - 컴포넌트 스탯: 공개 API TryGetStat<T>로 StatCategory별로 묶어 표시 (modifier 반영된 최종값).
//  - config: private 필드라 리플렉션으로 덤프. (프로덕션 클래스에 디버그 전용 API를 추가하지 않기 위함)
//    Debug -> 게임 코드 단방향 의존을 유지한다.
public sealed class DebugPlayerStatHUD : DebugHUD
{
    public override string Title => "Player Stats";
    public override Rect Area => new Rect(0f, 0f, 400f, Screen.height);

    // 컴포넌트 스탯을 StatCategory별로 묶어 보여주기 위한 뷰 정의.
    // (Stat, isInt) — TryGetStat<T>의 int/float 구분용. 여기 키는 전부
    // PlayerStatComponent가 지원하는 런타임 스탯이어야 한다.
    // 스킬(Q/W/E/R)은 요구사항에 따라 레벨만 노출한다.
    static readonly (StatCategory category, (Stat stat, bool isInt)[] rows)[] StatLayout =
    {
        (StatCategory.BaseStat, new[]
        {
            (Stat.TargetingPriority, true),
            (Stat.MaxHealth, false),
            (Stat.HealthRegen, false),
            (Stat.MovementSpeed, false),
        }),
        (StatCategory.BasicAttack, new[]
        {
            (Stat.Damage, false),
            (Stat.Range, false),
            (Stat.AttackSpeed, false),
        }),
        (StatCategory.DashAttack, new[]
        {
            (Stat.Damage, false),
            (Stat.Distance, false),
            (Stat.Duration, false),
            (Stat.Cooldown, false),
        }),
        (StatCategory.SkillQ, new[] { (Stat.Level, true) }),
        (StatCategory.SkillW, new[] { (Stat.Level, true) }),
        (StatCategory.SkillE, new[] { (Stat.Level, true) }),
        (StatCategory.SkillR, new[] { (Stat.Level, true) }),
        (StatCategory.Relic, new[] { (Stat.DropChanceBonus, false) }),
        (StatCategory.Economy, new[]
        {
            (Stat.MercenaryExtraSpawnCount, true),
            (Stat.CombatGoldGainMultiplier, false),
            (Stat.GlobalGoldGainMultiplier, false),
            (Stat.DropChanceBonus, false),
            (Stat.GlobalCostDiscountRate, false),
            (Stat.MercenaryCostDiscountRate, false),
            (Stat.MercenaryGoldRefundOnDeathRate, false),
        }),
        (StatCategory.SpecialAbility, new[]
        {
            (Stat.HealthDrainRate, false),
            (Stat.RespawnTime, false),
        }),
    };

    PlayerStatComponent _stat;
    UnitStatConfig _config;

    // config 리플렉션 캐시 (GetFields 할당을 매 프레임 반복하지 않기 위함).
    FieldInfo _configFieldInfo;
    readonly List<FieldInfo> _configFields = new List<FieldInfo>();

    Vector2 _scroll;
    GUIStyle _headerStyle;
    GUIStyle _categoryStyle;

    public override void Init()
    {
        // playerStatConfig 필드 정보는 인스턴스와 무관하게 타입 기준이라 미리 캐시 가능.
        _configFieldInfo = typeof(PlayerStatComponent)
            .GetField("playerStatConfig", BindingFlags.Instance | BindingFlags.NonPublic);
        TryAcquire();
    }

    bool TryAcquire()
    {
        // 1) 컴포넌트 취득 (한 번만). Unity의 fake-null 오버로드로 파괴된 객체도 걸러짐.
        if (_stat == null)
        {
            _stat = UnityEngine.Object.FindObjectOfType<PlayerStatComponent>();
            if (_stat == null) return false;
        }

        // 2) config 취득. PlayerController가 런타임 Init()에서 넘겨주므로 컴포넌트 발견 시점엔
        //    아직 null일 수 있다. 따라서 null인 동안만 매번 다시 읽어 자가 복구하고,
        //    한 번 성공하면 이후로는 재시도하지 않는다.
        if (_config == null)
        {
            _config = _configFieldInfo?.GetValue(_stat) as UnitStatConfig;
            if (_config != null)
            {
                // public 필드는 상속분(UnitStatConfig)까지 한 번의 GetFields로 반환됨.
                _configFields.Clear();
                _configFields.AddRange(_config.GetType()
                    .GetFields(BindingFlags.Instance | BindingFlags.Public));
            }
        }

        return true;
    }

    public override void OnGUI()
    {
        EnsureStyles();

        GUILayout.BeginArea(Area, GUI.skin.box);

        GUILayout.Label($"[F1] {Title}", _headerStyle);

        if (!TryAcquire())
        {
            GUILayout.Label("PlayerStatComponent를 씬에서 찾지 못했습니다.");
            GUILayout.EndArea();
            return;
        }

        _scroll = GUILayout.BeginScrollView(_scroll);

        GUILayout.Space(4);
        GUILayout.Label("― PlayerStatComponent (runtime) ―", _headerStyle);
        DrawPlayerStats();

        GUILayout.Space(8);
        GUILayout.Label("― PlayerStatConfig (base) ―", _headerStyle);
        if (_config != null)
            DumpFields(_configFields, _config);
        else
            GUILayout.Label("config 없음 (초기화 전이거나 null)");

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    // StatCategory별로 소제목을 달고 각 스탯을 최종값으로 표시.
    void DrawPlayerStats()
    {
        foreach ((StatCategory category, (Stat stat, bool isInt)[] rows) in StatLayout)
        {
            GUILayout.Label(category.ToString(), _categoryStyle);

            foreach ((Stat stat, bool isInt) in rows)
            {
                StatKey key = new StatKey(category, stat);
                string value;
                if (isInt)
                    value = _stat.TryGetStat(key, out int iv) ? iv.ToString() : "―";
                else
                    value = _stat.TryGetStat(key, out float fv) ? fv.ToString("0.###") : "―";

                GUILayout.Label($"    {stat} = {value}");
            }
        }
    }

    // ================================================================
    // config 리플렉션 유틸
    // ================================================================

    // 스칼라/열거형/문자열/배열만 라벨로 출력. (Dictionary, 오브젝트 참조 등은 생략)
    void DumpFields(List<FieldInfo> fields, object target)
    {
        Type currentDeclaring = null;
        foreach (FieldInfo field in fields)
        {
            if (!IsPrintable(field.FieldType) && !field.FieldType.IsArray)
                continue;

            // 선언 타입이 바뀌면 소제목 표시 (상속 계층 구분용).
            if (field.DeclaringType != currentDeclaring)
            {
                currentDeclaring = field.DeclaringType;
                GUILayout.Label($"[{currentDeclaring.Name}]", _categoryStyle);
            }

            object value = field.GetValue(target);
            GUILayout.Label($"    {field.Name} = {Format(value)}");
        }
    }

    static bool IsPrintable(Type t) => t.IsPrimitive || t.IsEnum || t == typeof(string);

    static string Format(object value)
    {
        if (value == null) return "null";
        if (value is float f) return f.ToString("0.###");
        if (value is Array arr)
        {
            StringBuilder sb = new StringBuilder("[");
            for (int i = 0; i < arr.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(Format(arr.GetValue(i)));
            }
            sb.Append("]");
            return sb.ToString();
        }
        return value.ToString();
    }

    void EnsureStyles()
    {
        if (_headerStyle == null)
            _headerStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
        if (_categoryStyle == null)
            _categoryStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 10 };
    }
}
#endif
