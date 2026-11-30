using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum MenuButtonAction { OpenScene, QuitGame, None }

[RequireComponent(typeof(Button))]
public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Действие")]
    public MenuButtonAction action = MenuButtonAction.OpenScene;
    [Tooltip("Имя сцены для действия OpenScene (должна быть в Build Settings)")]
    public string sceneName = "Mail 1";
    public MenuManager manager;

    [Header("Анимация")]
    public float hoverScale = 1.08f;
    public float hoverDuration = 0.15f;
    public float clickFadeDuration = 0.45f;

    private Button _button;
    private RectTransform _rect;
    private CanvasGroup _group;
    private Vector3 _baseScale = Vector3.one;
    private bool _hovered;
    private bool _clicked;
    private Coroutine _showRoutine;
    private Coroutine _fadeRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SetupSecondaryButtons(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetupSecondaryButtons(scene);
    }

    static void SetupSecondaryButtons(Scene scene)
    {
        if (scene.name != "Menu") return;

        foreach (Button button in Resources.FindObjectsOfTypeAll<Button>())
        {
            if (button.gameObject.scene != scene) continue;
            if (!IsSecondaryButton(button.name)) continue;

            MenuButton menuButton = button.GetComponent<MenuButton>();
            if (menuButton == null) menuButton = button.gameObject.AddComponent<MenuButton>();

            menuButton.action = MenuButtonAction.None;
            menuButton.enabled = true;
        }
    }

    static bool IsSecondaryButton(string name)
    {
        return name.IndexOf("settings", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("настрой", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("other", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("credits", StringComparison.OrdinalIgnoreCase) >= 0
            || name.IndexOf("титр", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    void Awake()
    {
        _button = GetComponent<Button>();
        _rect = GetComponent<RectTransform>();

        _group = GetComponent<CanvasGroup>();
        if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();

        if (_rect != null) _baseScale = _rect.localScale;
        else _baseScale = transform.localScale;

        if (manager == null) manager = FindFirstObjectByType<MenuManager>();
    }

    void OnEnable()
    {
        if (_button != null) _button.onClick.AddListener(OnClick);
    }

    void OnDisable()
    {
        if (_button != null) _button.onClick.RemoveListener(OnClick);
    }

    void OnDestroy()
    {
        if (_button != null) _button.onClick.RemoveListener(OnClick);
    }

    void Update()
    {
        if (_rect == null) return;

        float factor = 1f;
        if (_clicked) factor = 0.9f;
        else if (_hovered) factor = hoverScale;

        Vector3 target = _baseScale * factor;
        float smoothness = 4f / Mathf.Max(0.02f, hoverDuration);
        float t = 1f - Mathf.Exp(-smoothness * Time.unscaledDeltaTime);
        _rect.localScale = Vector3.Lerp(_rect.localScale, target, t);
    }

    public void PrepareForShow(float appearScale)
    {
        if (_showRoutine != null) { StopCoroutine(_showRoutine); _showRoutine = null; }
        if (_fadeRoutine != null) { StopCoroutine(_fadeRoutine); _fadeRoutine = null; }

        _clicked = false;
        _hovered = false;
        _group.alpha = 0f;
        _group.blocksRaycasts = false;
        if (_button != null) _button.interactable = false;
        SetScale(_baseScale * Mathf.Max(0.01f, appearScale));
    }

    public void ShowAnimated(float duration, float appearScale)
    {
        PrepareForShow(appearScale);
        _showRoutine = StartCoroutine(ShowRoutine(duration));
    }

    IEnumerator ShowRoutine(float duration)
    {
        float d = Mathf.Max(0.01f, duration);
        _group.blocksRaycasts = true;
        if (_button != null) _button.interactable = true;

        float elapsed = 0f;
        while (elapsed < d)
        {
            elapsed += Time.unscaledDeltaTime;
            _group.alpha = Mathf.Clamp01(elapsed / d);
            yield return null;
        }

        _group.alpha = 1f;
        _showRoutine = null;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_clicked) _hovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _hovered = false;
    }

    void OnClick()
    {
        if (_clicked) return;
        if (manager != null && manager.IsTransitioning) return;
        if (_group != null && _group.alpha < 0.99f) return;
        if (action == MenuButtonAction.None) return;

        if (manager != null)
        {
            manager.FadeOutAllAndExecute(this);
            return;
        }

        FadeOut();
        StartCoroutine(ExecuteLocalRoutine());
    }

    public float FadeOut()
    {
        if (_fadeRoutine != null) return clickFadeDuration;

        _clicked = true;
        _hovered = false;
        if (_button != null) _button.interactable = false;
        if (_group != null) _group.blocksRaycasts = false;
        if (_showRoutine != null) { StopCoroutine(_showRoutine); _showRoutine = null; }

        _fadeRoutine = StartCoroutine(FadeOutRoutine());
        return clickFadeDuration;
    }

    IEnumerator FadeOutRoutine()
    {
        float fromAlpha = _group != null ? _group.alpha : 1f;
        float d = Mathf.Max(0.01f, clickFadeDuration);
        float elapsed = 0f;

        while (elapsed < d)
        {
            elapsed += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(elapsed / d);
            if (_group != null) _group.alpha = Mathf.Lerp(fromAlpha, 0f, k);
            yield return null;
        }

        if (_group != null) _group.alpha = 0f;
        _fadeRoutine = null;
    }

    IEnumerator ExecuteLocalRoutine()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0.01f, clickFadeDuration));
        MenuManager.PerformAction(action, sceneName);
    }

    void SetScale(Vector3 scale)
    {
        if (_rect != null) _rect.localScale = scale;
        else transform.localScale = scale;
    }
}
