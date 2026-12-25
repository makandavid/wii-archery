using UnityEngine;

/// <summary>
/// Background music and one-shot sound effects.
/// Lives on the persistent GameManager object, so the music keeps playing when scenes change.
/// Volumes come from the Options panel (saved in PlayerPrefs with OptionsMenu's keys).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Sources (on this object)")]
    [Tooltip("Loops the background music.")]
    [SerializeField] private AudioSource musicSource;
    [Tooltip("Plays the short sound effects with PlayOneShot.")]
    [SerializeField] private AudioSource sfxSource;

    [Header("Sound effects")]
    [SerializeField] private AudioClip arrowSwish;
    [SerializeField] private AudioClip targetHit;
    [SerializeField] private AudioClip bombExplosion;
    [SerializeField] private AudioClip winJingle;
    [SerializeField] private AudioClip loseSound;

    private void Awake()
    {
        if (Instance != null && Instance != this)
            return;

        Instance = this;
        ApplyVolumes();
    }

    private void Start()
    {
        if (Instance != this)
            return;

        if (musicSource != null && musicSource.clip != null && !musicSource.isPlaying)
            musicSource.Play();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void ApplyVolumes()
    {
        if (musicSource != null)
            musicSource.volume = PlayerPrefs.GetFloat(OptionsMenu.MusicVolumeKey, OptionsMenu.DefaultMusicVolume);
        if (sfxSource != null)
            sfxSource.volume = PlayerPrefs.GetFloat(OptionsMenu.SfxVolumeKey, OptionsMenu.DefaultSfxVolume);
    }

    public void PlayArrowSwish() { PlaySfx(arrowSwish); }
    public void PlayTargetHit() { PlaySfx(targetHit); }
    public void PlayBombExplosion() { PlaySfx(bombExplosion); }
    public void PlayWinJingle() { PlaySfx(winJingle); }
    public void PlayLoseSound() { PlaySfx(loseSound); }

    private void PlaySfx(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }
}
