using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GamePause : MonoBehaviour
{
    public GameObject pausePanel;
    public Button sceneButton;
    public string sceneName = "Menu";
    public KeyCode pauseKey = KeyCode.Escape;

    private bool _paused;
    private float _timeScaleBeforePause = 1f;
    private bool _audioPausedBefore;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SetupGamePause(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetupGamePause(scene);
    }

    static void SetupGamePause(Scene scene)
    {
        if (scene.name == "Menu") return;
        if (FindFirstObjectByType<GamePause>() != null) return;

        GamePause controller = new GameObject("GamePause").AddComponent<GamePause>();
        controller.ResolveReferences();
    }

    void Awake()
    {
        ResolveReferences();
        if (pausePanel != null && pausePanel.activeSelf) pausePanel.SetActive(false);
    }

    void Update()
    {
        if (!Input.GetKeyDown(pauseKey)) return;

        if (_paused) Resume();
        else Pause();
    }

    public void Pause()
    {
        if (_paused) return;

        _timeScaleBeforePause = Time.timeScale > 0f ? Time.timeScale : 1f;
        _audioPausedBefore = AudioListener.pause;
        Time.timeScale = 0f;
        AudioListener.pause = true;

        if (pausePanel != null) pausePanel.SetActive(true);
        BindSceneButton();
        _paused = true;
    }

    public void Resume()
    {
        if (!_paused) return;

        Time.timeScale = _timeScaleBeforePause > 0f ? _timeScaleBeforePause : 1f;
        AudioListener.pause = _audioPausedBefore;
        if (pausePanel != null) pausePanel.SetActive(false);
        _paused = false;
    }

    public void GoToScene()
    {
        if (_paused)
        {
            Time.timeScale = _timeScaleBeforePause > 0f ? _timeScaleBeforePause : 1f;
            AudioListener.pause = _audioPausedBefore;
            _paused = false;
        }

        SceneManager.LoadScene(string.IsNullOrWhiteSpace(sceneName) ? "Menu" : sceneName);
    }

    void OnDestroy()
    {
        if (!_paused) return;
        Time.timeScale = _timeScaleBeforePause > 0f ? _timeScaleBeforePause : 1f;
        AudioListener.pause = _audioPausedBefore;
        _paused = false;
    }

    void ResolveReferences()
    {
        if (pausePanel == null) pausePanel = FindPausePanel();
        if (pausePanel == null) pausePanel = CreateRuntimePanel();
        if (sceneButton == null) sceneButton = FindSceneButton();
        BindSceneButton();
    }

    void BindSceneButton()
    {
        if (sceneButton == null) return;
        sceneButton.onClick.RemoveListener(GoToScene);
        sceneButton.onClick.AddListener(GoToScene);
    }

    static GameObject FindPausePanel()
    {
        foreach (GameObject gameObject in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (!gameObject.scene.IsValid()) continue;
            string name = gameObject.name;
            if (name.IndexOf("pause", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("пауз", StringComparison.OrdinalIgnoreCase) >= 0)
                return gameObject;
        }
        return null;
    }

    Button FindSceneButton()
    {
        if (pausePanel == null) return null;

        Button[] buttons = pausePanel.GetComponentsInChildren<Button>(true);
        foreach (Button button in buttons)
        {
            string name = button.name;
            if (name.IndexOf("menu", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("exit", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("меню", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("главн", StringComparison.OrdinalIgnoreCase) >= 0)
                return button;
        }

        return buttons.Length > 0 ? buttons[0] : null;
    }

    GameObject CreateRuntimePanel()
    {
        GameObject canvasObject = new GameObject("PauseCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        GameObject panel = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvasObject.transform, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;

        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject textObject = new GameObject("PauseText", typeof(RectTransform), typeof(Text));
        textObject.transform.SetParent(panelRect, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0.5f, 0.62f);
        textRect.anchorMax = new Vector2(0.5f, 0.62f);
        textRect.sizeDelta = new Vector2(900f, 140f);
        textRect.anchoredPosition = Vector2.zero;

        Text title = textObject.GetComponent<Text>();
        title.text = "Пауза";
        title.font = font;
        title.fontSize = 72;
        title.alignment = TextAnchor.MiddleCenter;
        title.color = Color.white;

        GameObject buttonObject = new GameObject("MenuButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(panelRect, false);
        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(360f, 90f);
        buttonRect.anchoredPosition = new Vector2(0f, -120f);

        buttonObject.GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 1f);
        sceneButton = buttonObject.GetComponent<Button>();

        GameObject labelObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
        labelObject.transform.SetParent(buttonRect, false);
        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        Text label = labelObject.GetComponent<Text>();
        label.text = "В меню";
        label.font = font;
        label.fontSize = 36;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = Color.white;

        panel.SetActive(false);
        return panel;
    }
}
