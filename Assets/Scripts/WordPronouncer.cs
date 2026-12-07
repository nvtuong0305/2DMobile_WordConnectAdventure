using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;

/// <summary>
/// Cross-platform offline English pronunciation helper.
/// Tier 1 (Primary): Bundled voice clips in Resources/WordAudio/{WORD} — instant, zero-latency,
/// guaranteed to work 100% offline on every Android device regardless of device TTS engine state.
/// Tier 2 (Fallback): Native Java AndroidTtsBridge on Android (main-thread safe + AudioAttributes)
/// or Windows SAPI SpeechSynthesizer in Editor.
/// </summary>
public static class WordPronouncer
{
    public const string KeyPronounceEnabled = "PronounceEnabled";

    public static bool IsEnabled
    {
        get => PlayerPrefs.GetInt(KeyPronounceEnabled, 1) == 1;
        set
        {
            PlayerPrefs.SetInt(KeyPronounceEnabled, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    private static readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>(StringComparer.OrdinalIgnoreCase);

#if UNITY_ANDROID && !UNITY_EDITOR
    private static bool androidWarmStarted;
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    private static Process activeSpeechProcess;
#endif

    public static void WarmUp()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (androidWarmStarted) return;
        androidWarmStarted = true;
        try
        {
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var bridge = new AndroidJavaClass("com.wordcraft.noichuphieuluu.AndroidTtsBridge"))
            {
                bridge.CallStatic("init", activity);
            }
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("AndroidTtsBridge WarmUp skip: " + ex.Message);
        }
#endif
    }

    public static string SanitizeEnglishWord(string word)
    {
        if (string.IsNullOrWhiteSpace(word)) return "";
        StringBuilder sb = new StringBuilder(word.Length);
        for (int i = 0; i < word.Length; i++)
        {
            char c = word[i];
            if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == ' ')
                sb.Append(c);
        }
        return sb.ToString().Trim();
    }

    private static AudioClip LoadBundledClip(string cleanWord)
    {
        string key = cleanWord.ToUpperInvariant().Replace(" ", "_");
        if (clipCache.TryGetValue(key, out AudioClip cached) && cached != null)
            return cached;

        AudioClip loaded = Resources.Load<AudioClip>("WordAudio/" + key);
        if (loaded != null)
            clipCache[key] = loaded;
        return loaded;
    }

    public static void Speak(string word, bool forceEvenIfAutoOff = true)
    {
        if (!forceEvenIfAutoOff && !IsEnabled) return;
        if (SoundManager.instance != null && SoundManager.instance.isSfxMuted) return;

        string clean = SanitizeEnglishWord(word);
        if (string.IsNullOrEmpty(clean)) return;

        // Tier 1: Bundled offline voice clip played via dedicated SoundManager voice channel
        AudioClip bundled = LoadBundledClip(clean);
        if (bundled != null && SoundManager.instance != null)
        {
            SoundManager.instance.PlayVoiceClip(bundled);
            return;
        }

        // Tier 2: Native OS TTS fallback for any word outside bundled bank
        string spokenLower = clean.ToLowerInvariant();
        try
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            float vol = SoundManager.instance != null ? Mathf.Clamp(Mathf.Max(0.45f, SoundManager.instance.SfxVolume), 0.1f, 1f) : 0.90f;
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var bridge = new AndroidJavaClass("com.wordcraft.noichuphieuluu.AndroidTtsBridge"))
            {
                bridge.CallStatic("speak", activity, spokenLower, vol);
            }
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            if (activeSpeechProcess != null && !activeSpeechProcess.HasExited)
            {
                try { activeSpeechProcess.Kill(); } catch { }
                activeSpeechProcess.Dispose();
                activeSpeechProcess = null;
            }

            int vol = SoundManager.instance != null ? Mathf.Clamp(Mathf.RoundToInt(SoundManager.instance.SfxVolume * 100f), 25, 100) : 88;
            string psCommand =
                $"Add-Type -AssemblyName System.Speech; " +
                $"$s = New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
                $"try {{ $s.SelectVoiceByHints([System.Speech.Synthesis.VoiceGender]::Female, [System.Speech.Synthesis.VoiceAge]::Adult, 0, [System.Globalization.CultureInfo]::GetCultureInfo('en-US')) }} catch {{}}; " +
                $"$s.Rate = -1; $s.Volume = {vol}; $s.Speak('{spokenLower}'); $s.Dispose()";

            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -WindowStyle Hidden -Command \"{psCommand}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            };
            activeSpeechProcess = Process.Start(psi);
#endif
        }
        catch (Exception ex)
        {
            UnityEngine.Debug.LogWarning("WordPronouncer fallback skip: " + ex.Message);
        }
    }
}
