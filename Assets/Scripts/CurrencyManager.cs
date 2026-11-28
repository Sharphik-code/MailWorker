using System;
using UnityEngine;
using UnityEngine.UI;

public class CurrencyManager : MonoBehaviour
{
    public static CurrencyManager Instance { get; private set; }

    [SerializeField] private int _currency = 0;

    [Header("UI")]
    public Text currencyText;

    public event Action<int> OnCurrencyChanged;

    public int Currency => _currency;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        UpdateUI();
    }

    public void Add(int amount)
    {
        if (amount == 0) return;
        _currency += amount;
        UpdateUI();
        OnCurrencyChanged?.Invoke(_currency);
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0) return true;
        if (_currency < amount) return false;
        _currency -= amount;
        UpdateUI();
        OnCurrencyChanged?.Invoke(_currency);
        return true;
    }

    public void Set(int value)
    {
        _currency = value;
        UpdateUI();
        OnCurrencyChanged?.Invoke(_currency);
    }

    void UpdateUI()
    {
        if (currencyText != null) currencyText.text = _currency.ToString();
    }
}