using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine;

[Description("Attatch this component to a parent object of [SkillUpgradeButton] cluster.")]
public class UpgradeChainBootstrapper : MonoBehaviour
{
    [SerializeField] UpgradeChain _upgrades;

    void Start()
    {
        Bootstrap();
        Destroy(this);
    }

    private void Bootstrap()
    {
        List<UpgradeButton> _buttons = new();
        foreach (Transform child in transform)
        {
            if (child.TryGetComponent(out UpgradeButton button))
            {
                button.Enable(false);
                _buttons.Add(button);
                button.Bootstrap(_upgrades);
            }
        }
        _buttons.Reverse();
        _upgrades.SetButtons(_buttons);
    }
}
