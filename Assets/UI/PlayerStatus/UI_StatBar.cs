using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 주어진 수치에 따라 UI Image의 fillAmount(게이지 바) 및 텍스트를 갱신하는 컴포넌트
/// </summary>
public class UI_StatBar : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("게이지 바 Image (Image Type이 Filled여야 함)")]
    [SerializeField] private Image fillImage;

    [Tooltip("스탯 이름 레이블 텍스트 (선택 사항)")]
    [SerializeField] private TMP_Text labelText;

    [Tooltip("스탯 수치 표시 텍스트 (선택 사항)")]
    [SerializeField] private TMP_Text valueText;

    [Header("Value Settings")]
    [SerializeField] private float minValue = 0f;
    [SerializeField] private float maxValue = 100f;

    [Header("Display Format")]
    [Tooltip("수치 텍스트 포맷 (예: {0:F1}, {0:F0}, {0:P0})")]
    [SerializeField] private string valueFormat = "{0:F1}";

    [Tooltip("수치 텍스트에 최대치 함께 표기 여부 (예: '15.0 / 20.0')")]
    [SerializeField] private bool showMaxInText = false;

    [Tooltip("수치 텍스트를 퍼센트(%) 비율로 표기 여부")]
    [SerializeField] private bool usePercentageText = false;

    [Header("Animation")]
    [Tooltip("수치 변경 시 부드러운 게이지 보간 사용 여부")]
    [SerializeField] private bool smoothTransition = false;
    [SerializeField] private float smoothSpeed = 10f;

    private float _currentValue = 0f;
    private float _targetRatio = 0f;

    public float CurrentValue => _currentValue;
    public float MaxValue => maxValue;

    private void Update()
    {
        if (smoothTransition && fillImage != null)
        {
            fillImage.fillAmount = Mathf.Lerp(fillImage.fillAmount, _targetRatio, Time.unscaledDeltaTime * smoothSpeed);
        }
    }

    /// <summary>
    /// 현재 수치와 최대 수치를 동시에 설정합니다.
    /// </summary>
    public void SetValue(float current, float max)
    {
        maxValue = Mathf.Max(minValue + 0.0001f, max);
        SetValue(current);
    }

    /// <summary>
    /// 현재 수치를 갱신합니다.
    /// </summary>
    public void SetValue(float current)
    {
        _currentValue = current;
        float clampedValue = Mathf.Clamp(current, minValue, maxValue);
        _targetRatio = Mathf.Clamp01((clampedValue - minValue) / (maxValue - minValue));

        if (!smoothTransition && fillImage != null)
        {
            fillImage.fillAmount = _targetRatio;
        }

        UpdateText();
    }

    /// <summary>
    /// 0.0 ~ 1.0 범위의 정규화된 비율을 직접 설정합니다.
    /// </summary>
    public void SetNormalized(float ratio)
    {
        _targetRatio = Mathf.Clamp01(ratio);
        _currentValue = Mathf.Lerp(minValue, maxValue, _targetRatio);

        if (!smoothTransition && fillImage != null)
        {
            fillImage.fillAmount = _targetRatio;
        }

        UpdateText();
    }

    /// <summary>
    /// 레이블 텍스트를 설정합니다.
    /// </summary>
    public void SetLabel(string text)
    {
        if (labelText != null)
        {
            labelText.text = text;
        }
    }

    private void UpdateText()
    {
        if (valueText == null) return;

        if (usePercentageText)
        {
            valueText.text = string.Format("{0:P0}", _targetRatio);
        }
        else if (showMaxInText)
        {
            string formattedCurrent = string.Format(valueFormat, _currentValue);
            string formattedMax = string.Format(valueFormat, maxValue);
            valueText.text = $"{formattedCurrent} / {formattedMax}";
        }
        else
        {
            valueText.text = string.Format(valueFormat, _currentValue);
        }
    }
}
