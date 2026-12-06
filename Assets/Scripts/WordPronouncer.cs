using System;
using System.Diagnostics;
using System.Text;
using UnityEngine;

/// <summary>
/// Cross-platform offline English pronunciation helper (Android TextToSpeech on device,
/// Windows SAPI SpeechSynthesizer in Editor/Standalone) with zero third-party SDK dependencies.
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

#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject ttsObj;
    private static bool ttsInitializing;
    private static bool ttsReady;
    private static string queuedWord;

    private class TtsInitListener : AndroidJavaProxy
    {
        public TtsInitListener() : base("android.speech.tts.TextToSpeech$OnInitListener") { }

        public void onInit(int status)
        {
            ttsInitializing = false;
            if (status == 0 && ttsObj != null)
            {
                try
                {
                    using (var localeClass = new AndroidJavaClass("java.util.Locale"))
                    {
                        var usLocale = localeClass.GetStatic<AndroidJavaObject>("US");
                        ttsObj.Call<int>("setLanguage", usLocale);
                    }
                    ttsObj.Call<int>("setSpeechRate", 0.90f);
                    ttsReady = true;
                    if (!string.IsNullOrEmpty(queuedWord))
                    {
                        string wordToSpeak = queuedWord;
                        queuedWord = null;
                        SpeakAndroidInternal(wordToSpeak);
                    }
                }
                catch
                {
                    ttsReady = false;
                }
            }
        }
    }

    private static void SpeakAndroidInternal(string cleanWord)
    {
        if (!ttsReady || ttsObj == null || string.IsNullOrEmpty(cleanWord)) return;
        try
        {
            string uttId = "wca_" + UnityEngine.Random.Range(1000, 99999);
            ttsObj.Call<int>("speak", cleanWord, 0, null, uttId);
        }
        catch { }
    }
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    private static Process activeSpeechProcess;
#endif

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

    public static void Speak(string word, bool forceEvenIfAutoOff = true)
    {
        if (!forceEvenIfAutoOff && !IsEnabled) return;
        if (SoundManager.instance != null && SoundManager.instance.isSfxMuted) return;

        string clean = SanitizeEnglishWord(word);
        if (string.IsNullOrEmpty(clean)) return;

        try
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (ttsObj == null && !ttsInitializing)
            {
                ttsInitializing = true;
                queuedWord = clean;
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                {
                    var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                    ttsObj = new AndroidJavaObject("android.speech.tts.TextToSpeech", activity, new TtsInitListener());
                }
                return;
            }
            if (!ttsReady)
            {
                queuedWord = clean;
                return;
            }
            SpeakAndroidInternal(clean);
#elif UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            if (activeSpeechProcess != null && !activeSpeechProcess.HasExited)
            {
                try { activeSpeechProcess.Kill(); } catch { }
                activeSpeechProcess.Dispose();
                activeSpeechProcess = null;
            }

            int vol = SoundManager.instance != null ? Mathf.Clamp(Mathf.RoundToInt(SoundManager.instance.SfxVolume * 100f), 25, 100) : 88;
            // clean contains only ASCII [A-Za-z ] so single-quoted literal is safe from injection
            string psCommand =
                $"Add-Type -AssemblyName System.Speech; " +
                $"$s = New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
                $"try {{ $s.SelectVoiceByHints([System.Speech.Synthesis.VoiceGender]::NotSet, [System.Speech.Synthesis.VoiceAge]::NotSet, 0, [System.Globalization.CultureInfo]::GetCultureInfo('en-US')) }} catch {{}}; " +
                $"$s.Rate = -1; $s.Volume = {vol}; $s.Speak('{clean}'); $s.Dispose()";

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
