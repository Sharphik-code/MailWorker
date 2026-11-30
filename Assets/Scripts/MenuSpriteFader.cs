using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(SpriteRenderer))]
public class MenuSpriteFader : MonoBehaviour
{
    public float appearDuration = 0.5f;
    public float fadeDuration = 0.45f;

    private SpriteRenderer _renderer;
    private Color _baseColor;
    private Coroutine _showRoutine;
    private Coroutine _fadeRoutine;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        SetupMenuSprites(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetupMenuSprites(scene);
    }

    static void SetupMenuSprites(Scene scene)
    {
        if (scene.name != "Menu") return;

        foreach (SpriteRenderer renderer in Resources.FindObjectsOfTypeAll<SpriteRenderer>())
        {
            if (renderer.gameObject.scene != scene) continue;
            if (renderer.GetComponent<MenuSpriteFader>() == null)
                renderer.gameObject.AddComponent<MenuSpriteFader>();
        }
    }

    void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
        _baseColor = _renderer.color;
        SetAlpha(0f);
    }

    public void PrepareForShow()
    {
        if (_showRoutine != null) { StopCoroutine(_showRoutine); _showRoutine = null; }
        if (_fadeRoutine != null) { StopCoroutine(_fadeRoutine); _fadeRoutine = null; }
        SetAlpha(0f);
    }

    public void ShowAnimated(float duration)
    {
        PrepareForShow();
        _showRoutine = StartCoroutine(ShowRoutine(duration));
    }

    public float FadeOut()
    {
        if (_fadeRoutine != null) return fadeDuration;
        if (_showRoutine != null) { StopCoroutine(_showRoutine); _showRoutine = null; }

        float fromAlpha = _renderer != null ? _renderer.color.a : 0f;
        _fadeRoutine = StartCoroutine(FadeOutRoutine(fromAlpha));
        return fadeDuration;
    }

    IEnumerator ShowRoutine(float duration)
    {
        float d = Mathf.Max(0.01f, duration);
        float elapsed = 0f;

        while (elapsed < d)
        {
            elapsed += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(0f, _baseColor.a, Mathf.Clamp01(elapsed / d)));
            yield return null;
        }

        SetAlpha(_baseColor.a);
        _showRoutine = null;
    }

    IEnumerator FadeOutRoutine(float fromAlpha)
    {
        float d = Mathf.Max(0.01f, fadeDuration);
        float elapsed = 0f;

        while (elapsed < d)
        {
            elapsed += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(fromAlpha, 0f, Mathf.Clamp01(elapsed / d)));
            yield return null;
        }

        SetAlpha(0f);
        _fadeRoutine = null;
    }

    void SetAlpha(float alpha)
    {
        if (_renderer == null) return;
        Color color = _baseColor;
        color.a = alpha;
        _renderer.color = color;
    }
}
