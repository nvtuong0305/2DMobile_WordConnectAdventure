package com.wordcraft.noichuphieuluu;

import android.app.Activity;
import android.media.AudioAttributes;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.speech.tts.TextToSpeech;
import java.util.Locale;

public class AndroidTtsBridge {
    private static final Handler mainHandler = new Handler(Looper.getMainLooper());
    private static TextToSpeech tts;
    private static boolean initializing = false;
    private static boolean ready = false;
    private static String pendingText = null;
    private static float pendingVolume = 0.95f;
    private static int uttCounter = 0;

    public static synchronized void init(final Activity activity) {
        if (activity == null || tts != null || initializing) {
            return;
        }
        initializing = true;
        activity.runOnUiThread(new Runnable() {
            @Override
            public void run() {
                try {
                    tts = new TextToSpeech(activity.getApplicationContext(), new TextToSpeech.OnInitListener() {
                        @Override
                        public void onInit(int status) {
                            initializing = false;
                            if (status == TextToSpeech.SUCCESS && tts != null) {
                                int res = tts.setLanguage(Locale.US);
                                if (res == TextToSpeech.LANG_MISSING_DATA || res == TextToSpeech.LANG_NOT_SUPPORTED) {
                                    res = tts.setLanguage(Locale.ENGLISH);
                                }
                                if (res == TextToSpeech.LANG_MISSING_DATA || res == TextToSpeech.LANG_NOT_SUPPORTED) {
                                    tts.setLanguage(Locale.UK);
                                }
                                tts.setAudioAttributes(new AudioAttributes.Builder()
                                    .setUsage(AudioAttributes.USAGE_GAME)
                                    .setContentType(AudioAttributes.CONTENT_TYPE_SPEECH)
                                    .build());
                                tts.setSpeechRate(0.92f);
                                ready = true;
                                if (pendingText != null && !pendingText.isEmpty()) {
                                    String txt = pendingText;
                                    float vol = pendingVolume;
                                    pendingText = null;
                                    speakInternal(txt, vol);
                                }
                            } else {
                                ready = false;
                            }
                        }
                    });
                } catch (Throwable t) {
                    initializing = false;
                    ready = false;
                }
            }
        });
    }

    public static synchronized void speak(final Activity activity, final String text, final float volume) {
        if (activity == null || text == null || text.trim().isEmpty()) {
            return;
        }
        final String clean = text.trim();
        mainHandler.post(() -> {
            if (tts == null || initializing || !ready) {
                pendingText = clean;
                pendingVolume = volume;
                init(activity);
            } else {
                speakInternal(clean, volume);
            }
        });
    }

    public static void stop() {
        mainHandler.post(() -> {
            pendingText = null;
            if (tts != null) tts.stop();
        });
    }

    private static void speakInternal(String text, float volume) {
        if (!ready || tts == null) {
            return;
        }
        try {
            Bundle params = new Bundle();
            float clamped = Math.max(0.0f, Math.min(1.0f, volume));
            params.putFloat(TextToSpeech.Engine.KEY_PARAM_VOLUME, clamped);
            uttCounter++;
            tts.speak(text, TextToSpeech.QUEUE_FLUSH, params, "wca_" + uttCounter);
        } catch (Throwable ignored) {
        }
    }
}
