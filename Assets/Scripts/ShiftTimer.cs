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
    public int shiftNumber = 1;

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
    public int ShiftNumber => shiftNumber;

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
            shiftNumber = cfg.shiftNumber;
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
        HandleTimeSkipHotkeys();

        if (!IsRunning) return;

        ElapsedSeconds += Time.deltaTime;
        ApplyElapsed();
    }

    void HandleTimeSkipHotkeys()
    {
        if (!Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl)) return;
        if (!Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift)) return;
        if (!Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt)) return;

        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus))
            SkipHours(1);
        else if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
            SkipHours(-1);
    }

    public void SkipHours(int hours)
    {
        if (hours == 0) return;

        float totalSeconds = Mathf.Max(0.01f, shiftDurationRealMinutes * 60f);
        int hourSpan = Mathf.Max(1, endHour - startHour);
        float secondsPerHour = totalSeconds / hourSpan;

        ElapsedSeconds = Mathf.Clamp(ElapsedSeconds + hours * secondsPerHour, 0f, totalSeconds);

        if (ElapsedSeconds < totalSeconds)
        {
            IsRunning = true;
            IsEnded = false;
        }

        ApplyElapsed();
    }

    void ApplyElapsed()
    {
        float totalSeconds = Mathf.Max(0.01f, shiftDurationRealMinutes * 60f);
        int hourSpan = Mathf.Max(1, endHour - startHour);
        float t = Mathf.Clamp01(ElapsedSeconds / totalSeconds);
        int hourOffset = Mathf.FloorToInt(t * hourSpan);
        CurrentGameHour = Mathf.Clamp(startHour + hourOffset, startHour, endHour);

        if (CurrentGameHour != _lastHourShown)
        {
            _lastHourShown = CurrentGameHour;
            UpdateClockUI();
            OnHourChanged?.Invoke(CurrentGameHour);
        }

        if (ElapsedSeconds < totalSeconds) return;

        CurrentGameHour = endHour;
        UpdateClockUI();
        if (!IsEnded) OnShiftEnd?.Invoke();
        IsRunning = false;
        IsEnded = true;
    }

    void UpdateClockUI()
    {
        if (clockText != null)
            clockText.text = $"{CurrentGameHour:00}:00";
    }
}