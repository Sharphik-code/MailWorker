using UnityEngine;

public static class GameSounds
{
    public static float silenceOnStartSeconds = 1.5f;

    private static float _sceneStartRealtime = -1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void OnBeforeSceneLoad()
    {
        _sceneStartRealtime = Time.realtimeSinceStartup;
    }

    public static AudioSource Resolve(AudioSource source, MonoBehaviour owner)
    {
        if (source != null) return source;
        if (owner == null) return null;
        return owner.GetComponent<AudioSource>();
    }

    public static void Play(AudioClip clip, AudioSource source, Transform anchor, float volume = 1f)
    {
        if (clip == null) return;
        if (IsSilentAtStart()) return;

        float v = Mathf.Max(0f, volume);
        if (source != null)
        {
            source.PlayOneShot(clip, v);
            return;
        }

        if (anchor != null)
            AudioSource.PlayClipAtPoint(clip, anchor.position, v);
    }

    static bool IsSilentAtStart()
    {
        if (_sceneStartRealtime < 0f) return false;
        return Time.realtimeSinceStartup - _sceneStartRealtime < silenceOnStartSeconds;
    }
}
