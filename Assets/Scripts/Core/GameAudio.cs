using UnityEngine;

/// <summary>
/// Persistent music + sound effects player. Music keeps playing across scene changes and both
/// sources follow the volume settings live.
/// </summary>
public sealed class GameAudio : MonoBehaviour
{
    static GameAudio instance;
    AudioSource music, effects;

    public static GameAudio Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("Game Audio");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<GameAudio>();
            }
            return instance;
        }
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        music = gameObject.AddComponent<AudioSource>();
        music.loop = true; music.playOnAwake = false; music.ignoreListenerPause = true;
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false; effects.ignoreListenerPause = true;
        GameSettings.Changed += ApplyVolumes;
        ApplyVolumes();
    }

    void OnDestroy() { if (instance == this) GameSettings.Changed -= ApplyVolumes; }

    void ApplyVolumes()
    {
        music.volume = GameSettings.MusicVolume;
        effects.volume = GameSettings.EffectsVolume;
    }

    public static int TrackCount { get { var a = CircusAssets.Get; return a != null && a.musicTracks != null ? a.musicTracks.Length : 0; } }

    public static string TrackName(int index)
    {
        var a = CircusAssets.Get;
        if (a == null || a.musicTracks == null || a.musicTracks.Length == 0) return "OFF";
        var clip = a.musicTracks[Mathf.Clamp(index, 0, a.musicTracks.Length - 1)];
        return clip != null ? clip.name.ToUpperInvariant() : "OFF";
    }

    /// <summary>Starts the saved soundtrack unless it is already playing.</summary>
    public static void EnsureMusic()
    {
        var self = Instance;
        int count = TrackCount;
        if (count == 0) return;
        var clip = CircusAssets.Get.musicTracks[Mathf.Clamp(GameSettings.MusicTrack, 0, count - 1)];
        if (self.music.clip == clip && self.music.isPlaying) return;
        self.music.clip = clip;
        self.music.Play();
    }

    public static void SelectTrack(int index)
    {
        int count = TrackCount;
        if (count == 0) return;
        GameSettings.MusicTrack = ((index % count) + count) % count;
        EnsureMusic();
    }

    public static void Play(AudioClip clip, float volume = 1f, float pitchJitter = 0f)
    {
        if (clip == null) return;
        var self = Instance;
        if (pitchJitter > 0f)
        {
            // A short-lived source lets pitch vary without affecting other effects.
            var temp = new GameObject("SFX " + clip.name).AddComponent<AudioSource>();
            temp.transform.SetParent(self.transform);
            temp.clip = clip; temp.volume = GameSettings.EffectsVolume * volume;
            temp.pitch = 1f + Random.Range(-pitchJitter, pitchJitter); temp.ignoreListenerPause = true;
            temp.Play();
            Destroy(temp.gameObject, clip.length / Mathf.Max(.5f, temp.pitch) + .1f);
            return;
        }
        self.effects.PlayOneShot(clip, volume);
    }

    public static void Click() => Play(CircusAssets.Get?.click, .9f);
    public static void Hover() => Play(CircusAssets.Get?.hover, .45f);
    public static void Back() => Play(CircusAssets.Get?.back, .9f);
}
