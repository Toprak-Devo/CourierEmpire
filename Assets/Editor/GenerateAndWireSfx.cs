using System;
using System.IO;
using CourierEmpire.Audio;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Assets/Audio/SFX altina mobil tycoon standardinda 10 adet temiz, yumusak zarfli (.wav)
    /// ses efekti uretir ve sahnedeki AudioManager dizilerine otomatik baglar.
    /// </summary>
    public static class GenerateAndWireSfx
    {
        private const string SfxDir = "Assets/Audio/SFX";
        private const int SampleRate = 44100;

        [MenuItem("Courier Empire/Generate and Wire SFX Clips")]
        public static void Run()
        {
            if (!Directory.Exists(SfxDir))
                Directory.CreateDirectory(SfxDir);

            WriteIfMissing("sfx_ui_click.wav", SynthClick());
            WriteIfMissing("sfx_ui_tab_switch.wav", SynthTabSwitch());
            WriteIfMissing("sfx_ui_error.wav", SynthError());
            WriteIfMissing("sfx_purchase_success.wav", SynthPurchase());
            WriteIfMissing("sfx_coin_reward.wav", SynthCoin());
            WriteIfMissing("sfx_xp_quest_complete.wav", SynthQuestComplete());
            WriteIfMissing("sfx_level_up.wav", SynthLevelUp());
            WriteIfMissing("sfx_construction_start.wav", SynthConstructionStart());
            WriteIfMissing("sfx_construction_complete.wav", SynthConstructionComplete());
            WriteIfMissing("sfx_notification_ping.wav", SynthNotificationPing());

            AssetDatabase.Refresh();

            AudioManager am = UnityEngine.Object.FindFirstObjectByType<AudioManager>(FindObjectsInactive.Include);
            if (am == null)
            {
                Debug.LogWarning("[GenerateAndWireSfx] WAV dosyalari uretildi ancak sahnede AudioManager bulunamadi.");
                return;
            }

            SerializedObject so = new SerializedObject(am);
            int wired = 0;
            wired += AssignSingleArray(so, "uiClickClips", "sfx_ui_click.wav");
            wired += AssignSingleArray(so, "uiTabSwitchClips", "sfx_ui_tab_switch.wav");
            wired += AssignSingleArray(so, "uiCancelOrErrorClips", "sfx_ui_error.wav");
            wired += AssignSingleArray(so, "purchaseSuccessClips", "sfx_purchase_success.wav");
            wired += AssignSingleArray(so, "coinRewardClips", "sfx_coin_reward.wav");
            wired += AssignSingleArray(so, "xpOrQuestCompleteClips", "sfx_xp_quest_complete.wav");
            wired += AssignSingleArray(so, "levelUpClips", "sfx_level_up.wav");
            wired += AssignSingleArray(so, "constructionStartClips", "sfx_construction_start.wav");
            wired += AssignSingleArray(so, "constructionCompleteClips", "sfx_construction_complete.wav");
            wired += AssignSingleArray(so, "notificationPingClips", "sfx_notification_ping.wav");

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(am);

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[GenerateAndWireSfx] " + wired + "/10 SFX slotu AudioManager'a baglandi ve sahne kaydedildi: " + scene.path);
        }

        private static int AssignSingleArray(SerializedObject so, string propName, string fileName)
        {
            string assetPath = SfxDir + "/" + fileName;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(assetPath);
            if (clip == null)
            {
                Debug.LogWarning("[GenerateAndWireSfx] AudioClip yuklenemedi: " + assetPath);
                return 0;
            }
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null)
            {
                Debug.LogWarning("[GenerateAndWireSfx] Property bulunamadi: " + propName);
                return 0;
            }
            prop.arraySize = 1;
            prop.GetArrayElementAtIndex(0).objectReferenceValue = clip;
            return 1;
        }

        private static void WriteIfMissing(string fileName, float[] samples)
        {
            string fullPath = Path.Combine(SfxDir, fileName);
            if (File.Exists(fullPath)) return;
            WriteWav16(fullPath, samples);
        }

        private static float[] SynthClick()
        {
            int len = (int)(SampleRate * 0.055f);
            float[] s = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float n = i / (float)len;
                float env = Mathf.Pow(1f - n, 2.8f) * Mathf.Clamp01(t / 0.002f);
                float freq = Mathf.Lerp(920f, 520f, n);
                s[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.42f;
            }
            return s;
        }

        private static float[] SynthTabSwitch()
        {
            int len = (int)(SampleRate * 0.085f);
            float[] s = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float n = i / (float)len;
                float env = Mathf.Sin(n * Mathf.PI) * 0.28f;
                float freq = Mathf.Lerp(420f, 780f, n);
                s[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.7f + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.3f) * env;
            }
            return s;
        }

        private static float[] SynthError()
        {
            int len = (int)(SampleRate * 0.24f);
            float[] s = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float v = 0f;
                if (t < 0.11f)
                {
                    float e = Mathf.Exp(-t * 24f) * Mathf.Clamp01(t / 0.004f);
                    v = Mathf.Sin(2f * Mathf.PI * 260f * t) * e * 0.45f;
                }
                else
                {
                    float t2 = t - 0.11f;
                    float e = Mathf.Exp(-t2 * 22f) * Mathf.Clamp01(t2 / 0.004f);
                    v = Mathf.Sin(2f * Mathf.PI * 195f * t2) * e * 0.45f;
                }
                s[i] = v;
            }
            return s;
        }

        private static float[] SynthPurchase()
        {
            return SynthArpeggio(new float[] { 523.25f, 659.25f, 783.99f }, 0.065f, 0.34f, 0.40f);
        }

        private static float[] SynthCoin()
        {
            return SynthArpeggio(new float[] { 1046.5f, 1396.9f }, 0.055f, 0.26f, 0.36f);
        }

        private static float[] SynthQuestComplete()
        {
            return SynthArpeggio(new float[] { 587.33f, 739.99f, 880.00f, 1174.66f }, 0.060f, 0.38f, 0.36f);
        }

        private static float[] SynthLevelUp()
        {
            return SynthArpeggio(new float[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.085f, 0.52f, 0.42f);
        }

        private static float[] SynthConstructionStart()
        {
            int len = (int)(SampleRate * 0.26f);
            float[] s = new float[len];
            System.Random rng = new System.Random(101);
            float[] hits = { 0.0f, 0.12f };
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float v = 0f;
                for (int h = 0; h < hits.Length; h++)
                {
                    float dt = t - hits[h];
                    if (dt < 0f || dt > 0.10f) continue;
                    float e = Mathf.Exp(-dt * 42f);
                    float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.25f;
                    float tone = Mathf.Sin(2f * Mathf.PI * 190f * dt) * 0.75f;
                    v += (tone + noise) * e * 0.45f;
                }
                s[i] = Mathf.Clamp(v, -0.95f, 0.95f);
            }
            return s;
        }

        private static float[] SynthConstructionComplete()
        {
            return SynthArpeggio(new float[] { 659.25f, 987.77f, 1318.51f }, 0.07f, 0.48f, 0.38f);
        }

        private static float[] SynthNotificationPing()
        {
            int len = (int)(SampleRate * 0.28f);
            float[] s = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 14f) * Mathf.Clamp01(t / 0.003f);
                s[i] = (Mathf.Sin(2f * Mathf.PI * 1174.66f * t) * 0.75f +
                        Mathf.Sin(2f * Mathf.PI * 2349.32f * t) * 0.25f) * env * 0.32f;
            }
            return s;
        }

        private static float[] SynthArpeggio(float[] notes, float noteStep, float tailDur, float gain)
        {
            float totalDur = notes.Length * noteStep + tailDur;
            int len = (int)(SampleRate * totalDur);
            float[] s = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)SampleRate;
                float v = 0f;
                for (int n = 0; n < notes.Length; n++)
                {
                    float dt = t - n * noteStep;
                    if (dt < 0f) continue;
                    float env = Mathf.Exp(-dt * 9.5f) * Mathf.Clamp01(dt / 0.004f);
                    float f = notes[n];
                    v += (Mathf.Sin(2f * Mathf.PI * f * dt) * 0.78f +
                          Mathf.Sin(2f * Mathf.PI * f * 2f * dt) * 0.22f) * env;
                }
                s[i] = Mathf.Clamp(v * gain, -0.95f, 0.95f);
            }
            return s;
        }

        private static void WriteWav16(string path, float[] samples)
        {
            using (FileStream fs = new FileStream(path, FileMode.Create))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                int byteCount = samples.Length * 2;
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + byteCount);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(SampleRate);
                bw.Write(SampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(byteCount);
                for (int i = 0; i < samples.Length; i++)
                {
                    short val = (short)Mathf.Clamp(Mathf.RoundToInt(samples[i] * 32767f), short.MinValue, short.MaxValue);
                    bw.Write(val);
                }
            }
        }
    }
}
