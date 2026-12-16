using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
///  Show attack indicator before start attack
/// </summary>
public class sp_AttackWarning : SkillPiece
{
    #region ShowUp Style Test
    enum ShowUpStyle { pop, linear, exp2, log2 }
    ShowUpStyle style = ShowUpStyle.log2;
    #endregion

    public enum IndicatorType { Quadrant, Circle, Line }

    public IndicatorType indicatorType;
    public Vector2 _direction;
    protected float _warningTime;
    protected float _elapsedTime;

    protected GameObject _indicator;
    protected Transform _fill;
    protected SpriteRenderer[] _spArray;

    public sp_AttackWarning(Skill skill, GameObject indicator, IndicatorType type, float time) : base(skill)
    {
        _indicator = indicator;
        indicatorType = type;
        _fill = indicator.transform.Find("Fill");
        _spArray = skill.GetComponentsInChildren<SpriteRenderer>();
        foreach (SpriteRenderer sp in _spArray)
            sp.enabled = false;
        _warningTime = time;
        _elapsedTime = 0f;
    }

    public override void ActionEnter()
    {
        Vector2 worldDirection = skill.target.transform.position - skill.controller.transform.position;
        worldDirection.Normalize();
        _direction = worldDirection;

        // 부모 Transform의 좌표계로 변환해 루트 flip으로 인한 회전축 반전을 자연스럽게 반영합니다.
        Transform indicatorTransform = _indicator.transform;
        Transform parent = indicatorTransform.parent;
        Vector3 localDirection = parent != null
            ? parent.worldToLocalMatrix.MultiplyVector(worldDirection)
            : (Vector3)worldDirection;

        float deg = Mathf.Atan2(localDirection.y, localDirection.x) * Mathf.Rad2Deg;
        if (indicatorType == IndicatorType.Quadrant)
            deg += 45f;
        
        indicatorTransform.localRotation = Quaternion.Euler(0f, 0f, deg);

        // fill 부분 스케일 0으로 초기화. 스프라이트 켜기.
        _fill.localScale = Vector3.zero;
        foreach (SpriteRenderer sp in _spArray)
            sp.enabled = true;
        _elapsedTime = 0f;
    }

    public override void ActionExit()
    {
        DisableIndicator();
        skill.TransitAction();
    }

    public override void ActionForceStop()
    {
        DisableIndicator();
    }

    public override void ActionFixedUpdate()
    {

    }

    public override void ActionUpdate()
    {
        _elapsedTime += Time.deltaTime;
        
        float amount = CalcFillAmount();
        _fill.localScale = CalcFillScale(amount);

        if (_elapsedTime >= _warningTime)
            ActionExit();
    }

    protected void DisableIndicator()
    {
        foreach (SpriteRenderer sp in _spArray)
            sp.enabled = false;
        _fill.localScale = Vector3.zero;
        _elapsedTime = 0f;
    }

    protected float CalcFillAmount()
    {
        float a;
        float amount;
        switch (style)
        {
            // 1.2배 처리 이유: 플레이어가 indicator 다 차는 타이밍을 정확히 볼 수 있게 하기 위함 + 자연스러움
            case ShowUpStyle.pop:
                amount = 1.2f * _elapsedTime > _warningTime ? 1f : 0f;
                break;
            case ShowUpStyle.linear:
                amount = Mathf.Clamp01(1.2f * _elapsedTime / _warningTime);
                break;
            case ShowUpStyle.exp2:
                a = Mathf.Clamp01(1.2f * _elapsedTime / _warningTime);
                amount = a * a;
                break;
            case ShowUpStyle.log2:
                a = Mathf.Clamp01(1.2f * _elapsedTime / _warningTime) + 1f;
                amount = Mathf.Log(a, 2);
                break;
            default:
                amount = 1.2f * _elapsedTime / _warningTime;
                break;
        }
        return amount;
    }

    protected Vector3 CalcFillScale(float fillAmount)
    {
        // 원, 사분원은 전체 스케일, 선은 x축 방향 스케일만 조정
        switch (indicatorType)
        {
            case IndicatorType.Line:
                return new Vector3(fillAmount, 1f, 1f);
            default:
                return fillAmount * Vector3.one;
        }
    }
}
