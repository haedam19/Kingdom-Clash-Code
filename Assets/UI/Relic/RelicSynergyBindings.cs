using System;
using UnityEngine;

/// <summary>프리팹의 표시 파츠를 현재 씬의 실제 공명 조건과 연결합니다.</summary>
public sealed class RelicSynergyBindings : MonoBehaviour
{
    [Serializable]
    public sealed class Entry
    {
        public string title;
        public string pairCategory;
        public string singleCategory;
        [TextArea] public string description;
        public RelicSynergyIndicator indicator;
    }
    [SerializeField] private Entry[] entries;
    [SerializeField] private RelicEffectSummaryView summary;

    private void OnEnable() => Bind();
    private void Start() => Bind();

    public void Bind()
    {
        if (entries == null) return;
        RelicSynergyChecker[] checkers = FindObjectsOfType<RelicSynergyChecker>();
        foreach (Entry entry in entries)
        {
            RelicSynergyChecker match = null;
            foreach (RelicSynergyChecker checker in checkers)
            {
                if (!checker.MatchesPair(entry.pairCategory, 2, entry.singleCategory, 1)) continue;
                match = checker;
                break;
            }
            if (entry.indicator != null)
                entry.indicator.Bind(match, entry.title, entry.description,
                    entry.pairCategory, entry.singleCategory);
        }

        // 시너지 설명은 석판의 LightAndGlyph 툴팁에서 표시합니다.
        if (summary != null) summary.BindSynergies(Array.Empty<RelicEffectSummaryView.SynergyEntry>());
    }
}
