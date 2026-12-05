using UnityEngine;

/// <summary>Menu UI sounds (wired to buttons in the MainMenu scene). Follows the effects volume setting.</summary>
public class SoundEffectsScript : MonoBehaviour
{
    public AudioClip[] audioClips;
    public AudioSource effectsSource;

    void Awake()
    {
        ApplyVolume();
        GameSettings.Changed += ApplyVolume;
    }

    void OnDestroy() => GameSettings.Changed -= ApplyVolume;

    void ApplyVolume()
    {
        if (effectsSource != null) effectsSource.volume = GameSettings.EffectsVolume;
    }

    void Play(int index)
    {
        if (effectsSource != null && audioClips != null && audioClips.Length > index && audioClips[index] != null)
            effectsSource.PlayOneShot(audioClips[index]);
    }

    public void Hover() => Play(0);
    public void Click() => Play(1);
    public void OnDice() => Play(2);
}
