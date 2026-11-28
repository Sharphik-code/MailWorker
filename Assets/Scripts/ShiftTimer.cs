using System;
using UnityEngine;
using UnityEngine.UI;

public class ShiftTimer : MonoBehaviour
{
    public static ShiftTimer Instance { get; private set; }

    [Header("Смена")]
    public float shiftDurationRealMinutes = 10f;
    public int startHour = 8;
    public int endHour = 18;

    [Header("UI")]
    public Text clockText;

    [Header("Старт")]
    public bool autoStart = true;

    public event Action OnShiftStart;
    public event Action<int> OnHourChanged;
    public event Action OnShiftEnd;

    public int CurrentGameHour { get; private set; }
    public float ElapsedSeconds { get; private set; }
    public bool IsRunning { get; private set; }
    public bool IsEnded { get; private set; }

    private int _lastHourShown = -1;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (ConfigManager.Instance != null)
        {
            var cfg = ConfigManager.Instance.Config.Shift;
            shiftDurationRealMinutes = cfg.shiftDurationRealMinutes;
            startHour = cfg.startHour;
            endHour = cfg.endHour;
        }
    }

    void Start()
    {
        if (autoStart) StartShift();
    }

    public void StartShift()
    {
        ElapsedSeconds = 0f;
        IsRunning = true;
        IsEnded = false;
        CurrentGameHour = startHour;
        _lastHourShown = -1;

        UpdateClockUI();
        OnShiftStart?.Invoke();
        OnHourChanged?.Invoke(startHour);
        _lastHourShown = startHour;
    }

    void Update()
    {
        if (!IsRunning) return;

        ElapsedSeconds += Time.deltaTime;

        float totalSeconds = Mathf.Max(0.01f, shiftDurationRealMinutes * 60f);
        float t = Mathf.Clamp01(ElapsedSeconds / totalSeconds);

        int hourSpan = Mathf.Max(1, endHour - startHour);
        int hourOffset = Mathf.FloorToInt(t * hourSpan);
        CurrentGameHour = Mathf.Clamp(startHour + hourOffset, startHour, endHour);

        if (CurrentGameHour != _lastHourShown)
        {
            _lastHourShown = CurrentGameHour;
            UpdateClockUI();
            OnHourChanged?.Invoke(CurrentGameHour);
        }

        if (ElapsedSeconds >= totalSeconds)
        {
            IsRunning = false;
            IsEnded = true;
            CurrentGameHour = endHour;
            UpdateClockUI();
            OnShiftEnd?.Invoke();
        }
    }

    void UpdateClockUI()
    {
        if (clockText != null)
            clockText.text = $"{CurrentGameHour:00}:00";
    }
}