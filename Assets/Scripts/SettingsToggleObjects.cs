using UnityEngine;

public class SettingsToggleObjects : MonoBehaviour
{
    public string key = "MailWorker.Settings.Checkbox";
    public bool defaultValue = true;
    public GameObject[] objectsToDisableWhenOff;

    void Start()
    {
        Apply();
    }

    public void Apply()
    {
        bool active = PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) != 0;

        if (objectsToDisableWhenOff == null) return;
        foreach (GameObject target in objectsToDisableWhenOff)
            if (target != null) target.SetActive(active);
    }
}
