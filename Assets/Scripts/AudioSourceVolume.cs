using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class AudioSourceVolume : MonoBehaviour
{
    [Tooltip("Канал громкости, к которому относится этот источник")]
    public AudioChannel channel = AudioChannel.Sound;

    [Tooltip("Если включено, базовая громкость берётся из AudioSource при запуске")]
    public bool useSceneVolumeAsBase = true;

    [Tooltip("Базовая громкость до применения настроек")]
    [Range(0f, 1f)] public float baseVolume = 1f;

    AudioSource _source;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureControllers()
    {
        foreach (AudioSource source in Resources.FindObjectsOfTypeAll<AudioSource>())
        {
            if (!source.gameObject.scene.IsValid()) continue;
            if (source.GetComponent<AudioSourceVolume>() != null) continue;

            var controller = source.gameObject.AddComponent<AudioSourceVolume>();
            controller.channel = source.loop ? AudioChannel.Music : AudioChannel.Sound;
            controller.ApplyVolume();
        }
    }

    void Awake()
    {
        _source = GetComponent<AudioSource>();
        if (useSceneVolumeAsBase) baseVolume = _source.volume;
    }

    void OnEnable()
    {
        AudioSettings.Changed += ApplyVolume;
        ApplyVolume();
    }

    void OnDisable()
    {
        AudioSettings.Changed -= ApplyVolume;
    }

    public void ApplyVolume()
    {
        if (_source == null) return;
        _source.volume = Mathf.Clamp01(baseVolume) * AudioSettings.GetEffectiveVolume(channel);
    }
}
