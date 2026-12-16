using StatSystem;
using System;
using UnityEngine;

namespace BuffSystem
{
    /** 버프 시스템은 BuffManager가 관리하는 방식에 따라 3가지 유형으로 버프를 구분 */
    public enum BuffType
    {
        // 맵에 존재하는 특정 타입의 모든 유닛이 반영구적으로 적용받음.
        // 이 타입의 버프는 적용 요청될 때 BuffManager가 descriptor를 보관하며,
        // 인스턴스화 및 인스턴스 관리까지 관여함.
        Global,

        // 특정 게임 로직에 의해 버프의 해제, 갱신이 결정됨.
        // 관련 시스템에서 요청하지만 BuffManager의 중계를 받음.
        // 한 번 적용되면 BuffManage는 관여하지 않고, 유관 시스템의 처리 요청을 받아 갱신, 해제해줌.
        // Duration이 0보다 큰 경우 BuffController가 만료된 logic-driven buff를 소멸처리해줄 수 있음.
        LogicDriven,

        // 한 번 적용되면 BuffManager는 물론 해당 버프를 적용한 시스템에서도 일체 관여하지 않음.
        // 일정 시간이 지나면 알아서 BuffController에 의해 소멸
        TimeDriven
    }

    /** GlobalBuff의 적용 대상을 지정하기 위한 enum */
    public enum BuffTarget
    {
        NotSpecified, // GlobalBuff가 아닌 경우에는 이 값을 사용
        Player,
        Mercenary,
        Turret,
        Nexus,
        Enemy,
        Minion,
        Boss,

        Building // == Turret || Nexus
    }

    /** 
     * 버프의 적용 방식.
     * 계산식: (final value) = ((base value) + sum(additive values)) * sum(multiplicative values)
     */
    public enum BuffOperation
    {
        Additive,
        Multiplicative
    }

    /**
     * 외부 시스템에서 BuffManager에 버프 적용을 요청할 때 사용하는 구조체.
     * 최초 요청시에만 사용하며, 이미 적용 중인 버프의 갱신은 value 또는 duration만 바꿀 수 있음.
     * duration 변경 API에는 최초 적용시간도 갱신할지 선택하는 플래그 같이 제공. (경과시간 초기화 효과를 구현하기 위함)
     */
    public struct BuffDescriptor
    {
        public string displayName;
        public BuffType buffType;
        public BuffTarget buffTarget; // buffType이 Global이 아닌 경우 NotSpecified로 설정하면 되며, 이후 로직에서는 무시됩니다.
        public StatCategory buffCategory;
        public Stat buffStat;
        public BuffOperation buffOperation;
        public float value;
        public float duration;
    }

    /**
     * 전역 지속 버프의 경우 새로 스폰되는 유닛들도 영향을 받아야 함.
     * 따라서 버프들이 유효한 동안엔 BuffManager가 GlobalBuffSource을 저장하고 있다가
     * 유닛이 새로 스폰되면 BuffManager가 해당 버프의 인스턴스를 만들어 유닛의 BuffController에 적용.
     */
    public class GlobalBuffSource
    {
        public BuffTarget target;
        public StatCategory category;
        public Stat statType;
        public BuffOperation operation;
        public float value; // 버프의 수치 (예: +20% 공격력은 0.2f로 표현)
        public float duration; // 버프 지속 시간. 0이면 life span이 없는 버프 (영구 버프)

        public GlobalBuffSource(BuffTarget target, StatCategory category, Stat statType, BuffOperation operation, float value, float duration)
        {
            this.target = target;
            this.category = category;
            this.statType = statType;
            this.operation = operation;
            this.value = value;
            this.duration = duration;
        }

        public GlobalBuffSource(BuffDescriptor descriptor)
        {
            target = descriptor.buffTarget;
            category = descriptor.buffCategory;
            statType = descriptor.buffStat;
            operation = descriptor.buffOperation;
            value = descriptor.value;
            duration = descriptor.duration;
        }
    }

    /** 실제 버프 인스턴스. BuffController에서 ID를 부여받아 관리됨. */
    public class BuffInstance
    {
        public Guid id { get; private set; }
        public StatCategory category { get; }
        public Stat statType { get; }
        public BuffOperation operation { get; }
        public float value; // 버프의 수치 (예: +20% 공격력은 0.2f로 표현)
        public float duration; // 버프 지속 시간. 0이면 life span이 없는 버프 (영구 버프)
        public float timeApplied; // 버프가 적용된 시간 (Time.time 기준)

        internal void BindId(Guid newId)
        {
            if (id != Guid.Empty && id != newId)
            {
                Debug.LogWarning($"[BuffInstance] 버프 ID 리바인딩 감지(기존={id}, 신규={newId}).\n" +
                    "핸들과의 1:1 매칭이 깨지는 버그 발생했는지 확인 요망.");
            }
            id = newId;
        }

        public BuffInstance(GlobalBuffSource globalSource)
        {
            category = globalSource.category;
            statType = globalSource.statType;
            operation = globalSource.operation;
            value = globalSource.value;
            duration = globalSource.duration;
            timeApplied = Time.time;
        }

        public BuffInstance(StatCategory category, Stat statType, BuffOperation operation, float value, float duration)
        {
            this.category = category;
            this.statType = statType;
            this.operation = operation;
            this.value = value;
            this.duration = duration;
            timeApplied = Time.time;
        }

        public BuffInstance(BuffDescriptor descriptor)
        {
            category = descriptor.buffCategory;
            statType = descriptor.buffStat;
            operation = descriptor.buffOperation;
            value = descriptor.value;
            duration = descriptor.duration;
            timeApplied = Time.time;
        }
    }

    /** BuffManager가 중앙에서 관리하는 글로벌 버프 소스의 핸들 */
    public readonly struct GlobalBuffSourceHandle
    {
        public Guid id { get; }
        public bool IsValid => id != Guid.Empty;
        public static GlobalBuffSourceHandle Invalid => new GlobalBuffSourceHandle(Guid.Empty);

        public GlobalBuffSourceHandle(Guid id)
        {
            this.id = id;
        }

        public static GlobalBuffSourceHandle Create()
        {
            return new GlobalBuffSourceHandle(Guid.NewGuid());
        }
    }

    /** BuffInstanceHandle은 BuffController에 실제로 적용된 인스턴스 단위의 핸들 */
    public readonly struct BuffInstanceHandle
    {
        public Guid id { get; }
        public BuffController controller { get; }

        public bool IsValid => id != Guid.Empty && controller != null;
        public static BuffInstanceHandle Invalid => new BuffInstanceHandle(Guid.Empty, null);

        public BuffInstanceHandle(Guid id, BuffController controller)
        {
            this.id = id;
            this.controller = controller;
        }

        public static BuffInstanceHandle Create(BuffController controller)
        {
            return new BuffInstanceHandle(Guid.NewGuid(), controller);
        }
    }
}
