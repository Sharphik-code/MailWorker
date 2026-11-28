using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;


[Serializable]
public class LawData
{
    public string title = "Закон";
    [TextArea(1, 4)] public string description = "";

    [Tooltip("Имена предметов, которые нужно ВЫБРОСИТЬ в мусорку")]
    public string[] itemsToDiscard;
}

public class LawManager : MonoBehaviour
{
    public static LawManager Instance { get; private set; }

    [Header("Пул возможных законов (из чего выбирать)")]
    public List<LawData> lawPool = new List<LawData>();

    [Header("UI")]
    [Tooltip("Текст, куда выводится список активных законов")]
    public Text lawsText;

    [Header("Ссылки")]
    [Tooltip("Если не задан — берётся ShiftTimer.Instance автоматически")]
    public ShiftTimer shiftTimer;

    private readonly List<LawData> _activeLaws = new List<LawData>();
    private readonly List<LawData> _pool = new List<LawData>();

    public IReadOnlyList<LawData> ActiveLaws => _activeLaws;

    public event Action<LawData> OnLawAdded;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildPool();
    }

    void BuildPool()
    {
        _pool.Clear();

        GameConfig config = ConfigManager.Instance != null ? ConfigManager.Instance.Config : null;
        if (config != null && config.Laws != null && config.Laws.Length > 0)
        {
            foreach (LawEntry law in config.Laws)
            {
                if (law == null) continue;
                _pool.Add(new LawData
                {
                    title = law.title,
                    description = law.description,
                    itemsToDiscard = law.itemsToDiscard ?? Array.Empty<string>()
                });
            }

            if (_pool.Count > 0) return;
        }

        if (lawPool != null) _pool.AddRange(lawPool);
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
        if (_pool.Count == 0) return;
        if (_activeLaws.Count >= _pool.Count) return;

        LawData picked = null;
        for (int i = 0; i < 100; i++)
        {
            var candidate = _pool[UnityEngine.Random.Range(0, _pool.Count)];
            if (candidate != null && !_activeLaws.Contains(candidate)) { picked = candidate; break; }
        }
        if (picked == null) return;

        AddLaw(picked);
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
            if (!string.IsNullOrEmpty(_activeLaws[i].description))
            {
                sb.Append(": ");
                sb.Append(_activeLaws[i].description);
            }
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