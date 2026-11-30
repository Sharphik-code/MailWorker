using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Toggle))]
public class SettingsToggleSave : MonoBehaviour
{
    public string key = "MailWorker.Settings.Checkbox";
    public bool defaultValue = true;

    private Toggle _toggle;

    void Awake()
    {
        _toggle = GetComponent<Toggle>();
        _toggle.isOn = LoadValue();
    }

    void OnEnable()
    {
        if (_toggle == null) _toggle = GetComponent<Toggle>();
        _toggle.onValueChanged.AddListener(SaveValue);
    }

    void OnDisable()
    {
        if (_toggle != null) _toggle.onValueChanged.RemoveListener(SaveValue);
    }

    void OnDestroy()
    {
        if (_toggle != null) SaveValue(_toggle.isOn);
    }

    public bool LoadValue()
    {
        return PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) != 0;
    }

    public void SaveValue(bool value)
    {
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
    }
}
