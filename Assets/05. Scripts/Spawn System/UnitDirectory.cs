using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UnitDirectory : MonoBehaviour
{
    [SerializeField] uint totalUnitCount = 0;

    public static UnitDirectory Instance { get; private set; }

    internal static void ResetSessionState()
    {
        Instance = null;
    }
    private readonly HashSet<UnitController> _aliveUnits = new HashSet<UnitController>();

    public IReadOnlyCollection<UnitController> AliveUnits => _aliveUnits;

    // Start is called before the first frame update
    public void SpawnSysInit()
    {
        if (Instance && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public void Register(UnitController unit)
    {
        if (unit == null || !_aliveUnits.Add(unit))
            return;

        totalUnitCount++;
        Managers.buffManager?.OnUnitRegistered(unit);
    }

    public void Unregister(UnitController unit)
    {
        if (unit == null || !_aliveUnits.Remove(unit))
            return;

        totalUnitCount--;
        Managers.buffManager?.OnUnitUnregistered(unit);
    }

    public void EnterWaitingAll()
    {
        foreach (UnitController unit in _aliveUnits)
        {
            if (unit is PlayerController p)
            {
                p.StopMove();
                p.LockControl(MovementControlReason.WaitingState);
            }
            else if (unit is TurretController t)
                t.weaponActive = false;
            else if (unit is AIController ai)
            {
                ai.EnterWaitState(false);
            }
            else
            {
                if (unit is TotemController || unit is NexusController) // 토템, 넥서스 컨트롤러는 별도의 대기 상태 X
                    continue;
                Debug.LogError("Unknown controller type.");
            }
        }
    }

    public void EnterWaitingAll(List<UnitController> whiteList)
    {
        foreach (UnitController unit in _aliveUnits)
        {
            if (whiteList.Contains(unit))
                continue;
            if (unit is PlayerController p)
            {
                p.StopMove();
                p.LockControl(MovementControlReason.WaitingState);
            }
            else if (unit is TurretController t)
                t.weaponActive = false;
            else if (unit is AIController ai)
            {
                ai.EnterWaitState(false);
            }
            else
            {
                if(unit is TotemController || unit is NexusController) // 토템, 넥서스 컨트롤러는 별도의 대기 상태 X
                    continue;
                Debug.LogError("Unknown controller type.");
            }
        }
    }

    public void ExitWaitingAll()
    {
        foreach (UnitController unit in _aliveUnits)
        {
            if (unit is PlayerController p)
            {
                p.UnlockControl(MovementControlReason.WaitingState);
            }
            else if (unit is TurretController t)
            {
                t.weaponActive = true;
            }
            else if (unit is AIController ai)
            {
                ai.ExitWaitState();
            }
            else
            {
                if (unit is TotemController || unit is NexusController) // 토템, 넥서스 컨트롤러는 별도의 대기 상태 X
                    continue;
                Debug.LogError("Unknown controller type.");
            }
        }
    }
}
