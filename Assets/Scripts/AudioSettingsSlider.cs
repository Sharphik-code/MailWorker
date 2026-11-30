using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum AudioChannel
{
    Master,
    Music,
    Sound
}

public static class AudioSettings
{
    const string MasterKey = "MailWorker.Audio.Master";
    const string MusicKey = "MailWorker.Audio.Music";
    const string SoundKey = "MailWorker.Audio.Sound";

    const float DefaultMusicVolume = 0.2f;
    const float DefaultSoundVolume = 0.2f;

    static bool _loaded;
    static float _master = 1f;
    static float _music = DefaultMusicVolume;
    static float _sound = DefaultSoundVolume;
    static float _pendingMaster = 1f;
    static float _pendingMusic = DefaultMusicVolume;
    static float _pendingSound = DefaultSoundVolume;

    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        Load();
    }

    public static float GetVolume(AudioChannel channel)
    {
        Load();

        switch (channel)
        {
            case AudioChannel.Music: return _music;
            case AudioChannel.Sound: return _sound;
            default: return _master;
        }
    }

    public static float GetEffectiveVolume(AudioChannel channel)
    {
        float master = GetVolume(AudioChannel.Master);
        if (channel == AudioChannel.Master) return master;
        return master * GetVolume(channel);
    }

    public static void SetVolume(AudioChannel channel, float value)
    {
        Load();

        value = Mathf.Clamp01(value);
        switch (channel)
        {
            case AudioChannel.Music: _music = value; _pendingMusic = value; break;
            case AudioChannel.Sound: _sound = value; _pendingSound = value; break;
            default: _master = value; _pendingMaster = value; break;
        }

        Save();
        Changed?.Invoke();
    }

    public static void SetPendingVolume(AudioChannel channel, float value)
    {
        Load();

        value = Mathf.Clamp01(value);
        switch (channel)
        {
            case AudioChannel.Music: _pendingMusic = value; break;
            case AudioChannel.Sound: _pendingSound = value; break;
            default: _pendingMaster = value; break;
        }
    }

    public static void RevertPending()
    {
        Load();
        _pendingMaster = _master;
        _pendingMusic = _music;
        _pendingSound = _sound;
    }

    public static void ApplyPending()
    {
        Load();

        _master = _pendingMaster;
        _music = _pendingMusic;
        _sound = _pendingSound;

        Save();
        Changed?.Invoke();
    }

    static void Load()
    {
        if (_loaded) return;
        _loaded = true;

        _master = PlayerPrefs.GetFloat(MasterKey, 1f);
        _music = PlayerPrefs.GetFloat(MusicKey, DefaultMusicVolume);
        _sound = PlayerPrefs.GetFloat(SoundKey, DefaultSoundVolume);
        _pendingMaster = _master;
        _pendingMusic = _music;
        _pendingSound = _sound;
    }

    static void Save()
    {
        PlayerPrefs.SetFloat(MasterKey, _master);
        PlayerPrefs.SetFloat(MusicKey, _music);
        PlayerPrefs.SetFloat(SoundKey, _sound);
        PlayerPrefs.Save();
    }
}

[RequireComponent(typeof(Slider))]
public class AudioSettingsSlider : MonoBehaviour
{
    [Tooltip("Какой канал настраивает этот слайдер")]
    public AudioChannel channel = AudioChannel.Master;

    [Tooltip("Кнопки Apply. Если пусто, ищутся автоматически по имени")]
    public Button[] applyButtons;

    Slider _slider;
    bool _applying;
    List<Button> _boundButtons = new List<Button>();

    void Awake()
    {
        _slider = GetComponent<Slider>();
        BindApplyButtons();
    }

    void OnEnable()
    {
        AudioSettings.RevertPending();
        AudioSettings.Changed += ApplyFromSettings;
        _slider.onValueChanged.AddListener(OnSliderChanged);
        ApplyFromSettings();
    }

    void OnDisable()
    {
        AudioSettings.Changed -= ApplyFromSettings;
        if (_slider != null) _slider.onValueChanged.RemoveListener(OnSliderChanged);
    }

    void OnDestroy()
    {
        foreach (Button button in _boundButtons)
            if (button != null) button.onClick.RemoveListener(Apply);
    }

    void BindApplyButtons()
    {
        _boundButtons.Clear();

        if (applyButtons != null)
            foreach (Button button in applyButtons)
                if (button != null && !_boundButtons.Contains(button)) _boundButtons.Add(button);

        foreach (Button button in Resources.FindObjectsOfTypeAll<Button>())
        {
            if (!button.gameObject.scene.IsValid()) continue;
            if (!IsApplyButton(button.name)) continue;
            if (_boundButtons.Contains(button)) continue;
            _boundButtons.Add(button);
        }

        foreach (Button button in _boundButtons)
            button.onClick.AddListener(Apply);
    }

    static bool IsApplyButton(string name)
    {
        return name.IndexOf("apply", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("acept", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("accept", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("примен", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public void Apply()
    {
        AudioSettings.ApplyPending();
    }

    void OnSliderChanged(float value)
    {
        if (_applying) return;

        float min = _slider.minValue;
        float max = _slider.maxValue;
        float normalized = Mathf.Approximately(max, min) ? 1f : Mathf.InverseLerp(min, max, value);
        AudioSettings.SetPendingVolume(channel, normalized);
    }

    void ApplyFromSettings()
    {
        if (_slider == null) return;

        float volume = AudioSettings.GetVolume(channel);
        float value = Mathf.Lerp(_slider.minValue, _slider.maxValue, volume);

        _applying = true;
        _slider.value = value;
        _applying = false;
    }
}
