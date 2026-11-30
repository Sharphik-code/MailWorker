using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuManager : MonoBehaviour
{
    [Header("Кнопки меню")]
    public MenuButton[] buttons;

    [Header("Появление")]
    public float appearDuration = 0.5f;
    public float delayBetweenButtons = 0.15f;
    [Range(0.1f, 1f)] public float appearScale = 0.75f;

    [Header("Переход")]
    public float sceneLoadDelay = 0.15f;

    public bool IsTransitioning { get; private set; }

    void Awake()
    {
        if (buttons == null || buttons.Length == 0)
            buttons = FindObjectsByType<MenuButton>(FindObjectsSortMode.None);
    }

    void Start()
    {
        StartCoroutine(ShowButtonsRoutine());
        StartCoroutine(ShowSpritesRoutine());
    }

    IEnumerator ShowButtonsRoutine()
    {
        if (buttons == null) yield break;

        foreach (MenuButton button in buttons)
            if (button != null) button.PrepareForShow(appearScale);

        foreach (MenuButton button in buttons)
        {
            if (IsTransitioning) yield break;
            if (button == null) continue;
            button.ShowAnimated(appearDuration, appearScale);
            if (delayBetweenButtons > 0f)
                yield return new WaitForSecondsRealtime(delayBetweenButtons);
        }
    }

    IEnumerator ShowSpritesRoutine()
    {
        foreach (MenuSpriteFader sprite in GetAllMenuSpriteFaders())
            if (sprite != null) sprite.PrepareForShow();

        foreach (MenuSpriteFader sprite in GetAllMenuSpriteFaders())
        {
            if (IsTransitioning) yield break;
            if (sprite == null) continue;
            sprite.ShowAnimated(appearDuration);
            if (delayBetweenButtons > 0f)
                yield return new WaitForSecondsRealtime(delayBetweenButtons);
        }
    }

    public void FadeOutAllAndExecute(MenuButton source)
    {
        if (IsTransitioning) return;
        if (source == null) return;

        if (source.action == MenuButtonAction.None)
        {
            PerformAction(source.action, source.sceneName);
            return;
        }

        IsTransitioning = true;

        float fadeDuration = 0f;
        foreach (MenuButton button in GetAllMenuButtons())
        {
            if (button == null) continue;
            fadeDuration = Mathf.Max(fadeDuration, button.FadeOut());
        }

        foreach (MenuSpriteFader sprite in GetAllMenuSpriteFaders())
        {
            if (sprite == null) continue;
            fadeDuration = Mathf.Max(fadeDuration, sprite.FadeOut());
        }

        StartCoroutine(ExecuteRoutine(source.action, source.sceneName, fadeDuration));
    }

    static IEnumerable<MenuButton> GetAllMenuButtons()
    {
        foreach (MenuButton button in Resources.FindObjectsOfTypeAll<MenuButton>())
            if (button.gameObject.scene.IsValid()) yield return button;
    }

    static IEnumerable<MenuSpriteFader> GetAllMenuSpriteFaders()
    {
        foreach (MenuSpriteFader sprite in Resources.FindObjectsOfTypeAll<MenuSpriteFader>())
            if (sprite.gameObject.scene.IsValid()) yield return sprite;
    }

    IEnumerator ExecuteRoutine(MenuButtonAction action, string sceneName, float fadeDuration)
    {
        float total = Mathf.Max(0f, fadeDuration) + Mathf.Max(0f, sceneLoadDelay);
        if (total > 0f)
            yield return new WaitForSecondsRealtime(total);

        PerformAction(action, sceneName);
    }

    public static void PerformAction(MenuButtonAction action, string sceneName)
    {
        if (action == MenuButtonAction.None) return;

        if (action == MenuButtonAction.QuitGame)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            return;
        }

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogWarning("[MenuManager] У кнопки не задано имя сцены.", null);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
