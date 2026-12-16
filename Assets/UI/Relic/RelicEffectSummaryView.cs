using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class RelicEffectSummaryView : MonoBehaviour
{
    [Serializable]
    public sealed class SynergyEntry
    {
        public RelicSynergyChecker checker;
        public string title;
        [TextArea] public string conditionAndEffect;
    }

    [SerializeField] private TMP_Text summaryText;
    [SerializeField] private SynergyEntry[] synergies = Array.Empty<SynergyEntry>();
    private string directSummary = "";
    private string lastText;

    public void SetRows(IReadOnlyList<string> rows)
    {
        directSummary = rows.Count == 0 ? "No relic equipped." : string.Join("\n", rows);
        RefreshSynergies();
    }

    // 프리팹 애셋에는 씬 Checker를 저장할 수 없으므로 런타임 주입도 지원합니다.
    public void BindSynergies(SynergyEntry[] entries)
    {
        synergies = entries ?? Array.Empty<SynergyEntry>();
        RefreshSynergies();
    }

    private void LateUpdate() => RefreshSynergies();
    private void RefreshSynergies()
    {
        string text = directSummary;
        foreach (SynergyEntry entry in synergies)
        {
            if (entry == null || entry.checker == null) continue;
            string state = entry.checker.IsActive ? "Active" : "Inactive";
            text += $"\nSynergy [{state}] {entry.title}: {entry.conditionAndEffect}";
        }
        if (summaryText != null && text != lastText)
        {
            summaryText.text = text;
            lastText = text;
        }
    }
}
