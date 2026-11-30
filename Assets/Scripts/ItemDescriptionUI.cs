using System;
using UnityEngine;
using UnityEngine.UI;

public class ItemDescriptionUI : MonoBehaviour
{
    public static ItemDescriptionUI Instance { get; private set; }

    [Header("Внешние элементы")]
    public GameObject descriptionPanel;
    public Text descriptionText;

    [Tooltip("Скрывать панель при запуске сцены")]
    public bool hideOnStart = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        EnsureInstance();
    }

    public static void EnsureInstance()
    {
        if (Instance != null) return;

        foreach (var existing in Resources.FindObjectsOfTypeAll<ItemDescriptionUI>())
        {
            if (existing.gameObject.scene.IsValid())
            {
                Instance = existing;
                return;
            }
        }

        new GameObject("ItemDescriptionUI").AddComponent<ItemDescriptionUI>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        ResolveExternalElements();

        if (descriptionPanel == null)
            Debug.LogError("[ItemDescriptionUI] Не назначена descriptionPanel.", this);
        if (descriptionText == null)
            Debug.LogError("[ItemDescriptionUI] Не назначен descriptionText.", this);

        if (hideOnStart && descriptionPanel != null)
            descriptionPanel.SetActive(false);
    }

    void ResolveExternalElements()
    {
        if (descriptionText == null)
        {
            GameObject textObject = GameObject.Find("Текст описания");
            if (textObject != null) descriptionText = textObject.GetComponent<Text>();
        }

        if (descriptionText == null)
        {
            foreach (Text text in Resources.FindObjectsOfTypeAll<Text>())
            {
                if (!text.gameObject.scene.IsValid()) continue;
                if (text.name.IndexOf("описания", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    descriptionText = text;
                    break;
                }
            }
        }

        if (descriptionPanel == null && descriptionText != null)
        {
            descriptionPanel = descriptionText.transform.parent != null
                ? descriptionText.transform.parent.gameObject
                : descriptionText.gameObject;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Show(string text)
    {
        if (descriptionPanel != null) descriptionPanel.SetActive(true);
        if (descriptionText != null) descriptionText.text = text ?? "";
    }

    public void Hide()
    {
        if (descriptionPanel != null) descriptionPanel.SetActive(false);
    }
}
