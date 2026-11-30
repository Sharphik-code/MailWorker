using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;


[Serializable]
public class LawData
{
    public string title = "Закон";

    [Tooltip("Имена предметов, которые нужно ВЫБРОСИТЬ в мусорку")]
    public string[] itemsToDiscard = new string[0];
}

[Serializable]
public class ShiftLawSet
{
    public int shift = 1;
    public List<LawData> laws = new List<LawData>();
}

public class LawManager : MonoBehaviour
{
    public static LawManager Instance { get; private set; }

    [Header("Законы по сменам (на смене Y активно Y * 2 законов)")]
    public List<ShiftLawSet> lawsByShift = new List<ShiftLawSet>();

    [Header("UI")]
    [Tooltip("Текст, куда выводится список активных законов")]
    public Text lawsText;

    [Header("Ссылки")]
    [Tooltip("Если не задан — берётся ShiftTimer.Instance автоматически")]
    public ShiftTimer shiftTimer;

    private readonly List<LawData> _activeLaws = new List<LawData>();
    private readonly Dictionary<int, List<LawData>> _lawsByShift = new Dictionary<int, List<LawData>>();

    public IReadOnlyList<LawData> ActiveLaws => _activeLaws;

    public event Action<LawData> OnLawAdded;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildLawsByShift();
    }

    void BuildLawsByShift()
    {
        _lawsByShift.Clear();

        if (lawsByShift == null) return;

        foreach (ShiftLawSet shiftLaws in lawsByShift)
        {
            if (shiftLaws == null || shiftLaws.laws == null) continue;

            var laws = new List<LawData>();
            foreach (LawData law in shiftLaws.laws)
                if (law != null) laws.Add(law);

            if (laws.Count > 0) _lawsByShift[shiftLaws.shift] = laws;
        }
    }

    void OnEnable()
    {
        var st = shiftTimer != null ? shiftTimer : ShiftTimer.Instance;
        if (st != null) st.OnShiftStart += HandleShiftStart;
    }

    void OnDisable()
    {
        var st = shiftTimer != null ? shiftTimer : ShiftTimer.Instance;
        if (st != null) st.OnShiftStart -= HandleShiftStart;
    }

    void HandleShiftStart()
    {
        var st = shiftTimer != null ? shiftTimer : ShiftTimer.Instance;
        int shiftNumber = st != null ? st.ShiftNumber : 1;

        _activeLaws.Clear();

        int requiredCount = Mathf.Max(0, shiftNumber * 2);
        if (_lawsByShift.TryGetValue(shiftNumber, out List<LawData> shiftLaws))
        {
            for (int i = 0; i < shiftLaws.Count && _activeLaws.Count < requiredCount; i++)
                AddLaw(shiftLaws[i]);
        }

        if (_activeLaws.Count < requiredCount)
            Debug.LogWarning($"[LawManager] Для смены {shiftNumber} настроено законов меньше, чем {requiredCount}.");

        UpdateUI();
    }

    public void AddLaw(LawData law)
    {
        if (law == null || _activeLaws.Contains(law)) return;
        _activeLaws.Add(law);
        UpdateUI();
        OnLawAdded?.Invoke(law);
    }

    public bool HasLaw(string title)
    {
        foreach (var l in _activeLaws) if (l.title == title) return true;
        return false;
    }

    void UpdateUI()
    {
        if (lawsText == null) return;
        var sb = new StringBuilder();
        for (int i = 0; i < _activeLaws.Count; i++)
        {
            if (i > 0) sb.AppendLine();
            sb.Append("• ");
            sb.Append(_activeLaws[i].title);
        }
        lawsText.text = sb.ToString();
    }

    public IEnumerable<string> GetRequiredDiscards()
    {
        foreach (var law in _activeLaws)
        {
            if (law.itemsToDiscard == null) continue;
            foreach (var name in law.itemsToDiscard)
                if (!string.IsNullOrEmpty(name)) yield return name;
        }
    }
}