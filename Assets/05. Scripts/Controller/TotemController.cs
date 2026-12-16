using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TotemController : UnitController
{
    TotemSystem totemSystem;
    public GameObject hpBarPrefab;
    public Image hpFill;

    protected override void SetupStatComponent()
    {
    }

    private void Start()
    {
        totemSystem = TotemSystem.instance;
    }

    private void Update()
    {
        UpdateActivationBar();
    }

    public override void Move() { }

    protected override void HandleInput() {}

    protected override void DeadImpl() { }

    public override void TakeDamage(float damage, UnitController attacker = null)
    {
        totemSystem.Hit();
    }

    void UpdateActivationBar()
    {
        float hpBarValue = totemSystem.GetCurrentPoint() / totemSystem.GetMaxPoint();
        float fillvalue = Mathf.Lerp(Mathf.Clamp01(hpBarValue), hpFill.fillAmount, 0.7f);
        hpFill.fillAmount = fillvalue;
    }

    public override float GetCooldownValue(int idx)
    {
        return -1f;
    }
}
