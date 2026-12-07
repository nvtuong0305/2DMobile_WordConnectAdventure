using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public enum BgmTrack
    {
        Menu = 0,
        Relax = 1,
        Tension = 2
    }

    public static SoundManager instance;

    public const string KeyBgmMuted = "IsBgmMuted";
    public const string KeySfxMuted = "IsSfxMuted";
    public const string KeyBgmVolume = "BgmVolume";
    public const string KeySfxVolume = "SfxVolume";

    [Header("Audio Sources")]
    public AudioSource audioSource; // SFX source
    public AudioSource bgmSource;   // Primary BGM source

    [Header("Audio Clips (Fallback / Override)")]
    public AudioClip selectLetterClip;
    public AudioClip correctWordClip;
    public AudioClip wrongWordClip;
    public AudioClip winLevelClip;

    [Header("Mute & Volume Settings")]
    public bool isBgmMuted = false;
    public bool isSfxMuted = false;

    public float BgmVolume { get; private set; } = 0.55f;
    public float SfxVolume { get; private set; } = 0.85f;

    private static readonly float[] PentatonicRatios =
    {
        1.00000f, // C5
        1.12246f, // D5
        1.25992f, // E5
        1.49831f, // G5
        1.68179f, // A5
        2.00000f, // C6
        2.24492f, // D6
        2.51984f  // E6
    };

    private readonly Dictionary<string, AudioClip> proClips = new Dictionary<string, AudioClip>();
    private AudioSource bgmFadeSource;
    private AudioSource voiceSource;
    private BgmTrack? currentBgmTrack;
    private Coroutine crossfadeRoutine;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        isBgmMuted = PlayerPrefs.GetInt(KeyBgmMuted, 0) == 1;
        isSfxMuted = PlayerPrefs.GetInt(KeySfxMuted, 0) == 1;
        BgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeyBgmVolume, 0.55f));
        SfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(KeySfxVolume, 0.85f));

        EnsureAudioSources();
        PreloadProAudio();
    }

    void Start()
    {
        UpdateBGM();
        if (currentBgmTrack == null)
            PlayBgmTrack(BgmTrack.Menu, 0.4f);
    }

    void EnsureAudioSources()
    {
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }
        if (bgmSource == null)
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.playOnAwake = false;
        }
        bgmSource.loop = true;

        if (bgmFadeSource == null)
        {
            bgmFadeSource = gameObject.AddComponent<AudioSource>();
            bgmFadeSource.playOnAwake = false;
            bgmFadeSource.loop = true;
            bgmFadeSource.volume = 0f;
        }

        if (voiceSource == null)
        {
            voiceSource = gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.loop = false;
            voiceSource.pitch = 1f;
        }
    }

    void PreloadProAudio()
    {
        string[] clipNames =
        {
            "bgm_menu", "bgm_relax", "bgm_tension",
            "sfx_select", "sfx_backtrack", "sfx_button", "sfx_correct",
            "sfx_combo", "sfx_wrong", "sfx_coin", "sfx_frost",
            "sfx_golden", "sfx_hint", "sfx_rocket", "sfx_wheel_tick",
            "sfx_timer_tick", "sfx_chest_open", "sfx_win"
        };

        foreach (string n in clipNames)
        {
            AudioClip clip = Resources.Load<AudioClip>("ProAudio/" + n);
            if (clip != null) proClips[n] = clip;
        }

        if (proClips.TryGetValue("sfx_select", out AudioClip sel)) selectLetterClip = sel;
        if (proClips.TryGetValue("sfx_correct", out AudioClip cor)) correctWordClip = cor;
        if (proClips.TryGetValue("sfx_wrong", out AudioClip wrg)) wrongWordClip = wrg;
        if (proClips.TryGetValue("sfx_win", out AudioClip win)) winLevelClip = win;
    }

    AudioClip GetClip(string proName, AudioClip fallback = null)
    {
        if (proClips.TryGetValue(proName, out AudioClip c) && c != null)
            return c;
        return fallback;
    }

    public void ToggleBGM()
    {
        isBgmMuted = !isBgmMuted;
        PlayerPrefs.SetInt(KeyBgmMuted, isBgmMuted ? 1 : 0);
        PlayerPrefs.Save();
        UpdateBGM();
    }

    public void ToggleSFX()
    {
        isSfxMuted = !isSfxMuted;
        if (isSfxMuted) WordPronouncer.Stop();
        PlayerPrefs.SetInt(KeySfxMuted, isSfxMuted ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetBgmVolume(float volume)
    {
        BgmVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(KeyBgmVolume, BgmVolume);
        PlayerPrefs.Save();
        UpdateBGM();
    }

    public void SetSfxVolume(float volume)
    {
        SfxVolume = Mathf.Clamp01(volume);
        if (voiceSource != null) voiceSource.volume = SfxVolume;
        if (SfxVolume <= 0f) WordPronouncer.Stop();
        PlayerPrefs.SetFloat(KeySfxVolume, SfxVolume);
        PlayerPrefs.Save();
    }

    void UpdateBGM()
    {
        if (bgmSource != null)
        {
            bgmSource.mute = isBgmMuted;
            if (crossfadeRoutine == null)
                bgmSource.volume = isBgmMuted ? 0f : BgmVolume;
        }
        if (bgmFadeSource != null)
            bgmFadeSource.mute = isBgmMuted;
    }

    public void PlayBgmTrack(BgmTrack track, float fadeSeconds = 1.0f)
    {
        EnsureAudioSources();
        if (currentBgmTrack == track && bgmSource != null && bgmSource.isPlaying)
            return;

        string clipKey = track == BgmTrack.Menu
            ? "bgm_menu"
            : (track == BgmTrack.Tension ? "bgm_tension" : "bgm_relax");

        AudioClip nextClip = GetClip(clipKey, bgmSource != null ? bgmSource.clip : null);
        if (nextClip == null) return;

        currentBgmTrack = track;
        if (bgmSource.clip == nextClip && bgmSource.isPlaying)
        {
            UpdateBGM();
            return;
        }

        if (crossfadeRoutine != null) StopCoroutine(crossfadeRoutine);
        if (!gameObject.activeInHierarchy || fadeSeconds <= 0.05f || !bgmSource.isPlaying)
        {
            bgmSource.clip = nextClip;
            bgmSource.volume = isBgmMuted ? 0f : BgmVolume;
            bgmSource.mute = isBgmMuted;
            bgmSource.Play();
            return;
        }

        crossfadeRoutine = StartCoroutine(CrossfadeBgmRoutine(nextClip, fadeSeconds));
    }

    IEnumerator CrossfadeBgmRoutine(AudioClip nextClip, float duration)
    {
        bgmFadeSource.clip = nextClip;
        bgmFadeSource.volume = 0f;
        bgmFadeSource.mute = isBgmMuted;
        bgmFadeSource.Play();

        float startVol = bgmSource.volume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float targetVol = isBgmMuted ? 0f : BgmVolume;
            bgmSource.volume = Mathf.Lerp(startVol, 0f, t);
            bgmFadeSource.volume = Mathf.Lerp(0f, targetVol, t);
            yield return null;
        }

        bgmSource.Stop();
        AudioSource oldPrimary = bgmSource;
        bgmSource = bgmFadeSource;
        bgmFadeSource = oldPrimary;
        bgmFadeSource.volume = 0f;
        bgmSource.volume = isBgmMuted ? 0f : BgmVolume;
        crossfadeRoutine = null;
    }

    // ==================== TACTILE SFX API ====================
    public void PlaySelect() => PlaySfx(GetClip("sfx_select", selectLetterClip), 1f, 0.9f);

    public void PlaySelectWithPitch(int stepIndex)
    {
        int idx = Mathf.Clamp(stepIndex, 0, PentatonicRatios.Length - 1);
        PlaySfx(GetClip("sfx_select", selectLetterClip), PentatonicRatios[idx], 0.95f);
    }

    public void PlayButton() => PlaySfx(GetClip("sfx_button", selectLetterClip), 1f, 0.72f);
    public void PlayBacktrack() => PlaySfx(GetClip("sfx_backtrack", selectLetterClip), 0.94f, 0.75f);
    public void PlayCorrect() => PlaySfx(GetClip("sfx_correct", correctWordClip), 1f, 1f);

    public void PlayCombo(int comboCount)
    {
        float pitch = 1f + Mathf.Clamp(comboCount - 2, 0, 5) * 0.06f;
        PlaySfx(GetClip("sfx_combo", correctWordClip), pitch, 0.95f);
    }

    public void PlayWrong() => PlaySfx(GetClip("sfx_wrong", wrongWordClip), 1f, 0.85f);
    public void PlayCoin() => PlaySfx(GetClip("sfx_coin", correctWordClip), 1f, 0.90f);
    public void PlayFrostBreak() => PlaySfx(GetClip("sfx_frost", correctWordClip), 1f, 0.95f);
    public void PlayGoldenChime() => PlaySfx(GetClip("sfx_golden", correctWordClip), 1f, 0.95f);
    public void PlayHint() => PlaySfx(GetClip("sfx_hint", selectLetterClip), 1f, 0.90f);
    public void PlayRocket() => PlaySfx(GetClip("sfx_rocket", correctWordClip), 1f, 0.95f);
    public void PlayWheelTick() => PlaySfx(GetClip("sfx_wheel_tick", selectLetterClip), 1f, 0.70f);
    public void PlayTimerTick() => PlaySfx(GetClip("sfx_timer_tick", selectLetterClip), 1f, 0.75f);
    public void PlayChestOpen() => PlaySfx(GetClip("sfx_chest_open", winLevelClip), 1f, 0.95f);
    public void PlayWin() => PlaySfx(GetClip("sfx_win", winLevelClip), 1f, 1f);

    public void StopVoice()
    {
        if (voiceSource != null) voiceSource.Stop();
    }

    public void PlayVoiceClip(AudioClip clip)
    {
        if (isSfxMuted || clip == null) return;
        EnsureAudioSources();
        if (voiceSource == null) return;
        voiceSource.Stop();
        voiceSource.pitch = 1f;
        voiceSource.volume = SfxVolume;
        voiceSource.clip = clip;
        voiceSource.Play();
    }

    void PlaySfx(AudioClip clip, float pitch = 1f, float volumeScale = 1f)
    {
        if (isSfxMuted || clip == null || audioSource == null) return;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip, Mathf.Clamp01(SfxVolume * volumeScale));
    }
}
