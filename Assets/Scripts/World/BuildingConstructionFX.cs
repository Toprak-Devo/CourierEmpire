using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;

namespace CourierEmpire.World
{
    /// <summary>
    /// Saf Coroutine tabanli insaat ve seviye yukseltme gecis efekti:
    /// Eski modeli 0.2sn'de kucultur, zeminde toz bulutu partikulu patlatir,
    /// yeni modeli 0 -> 1.15 -> 0.95 -> 1.0 AnimationCurve ile 0.6sn'de ziplatarak yerlestirir.
    /// </summary>
    public class BuildingConstructionFX : MonoBehaviour
    {
        private static BuildingConstructionFX _instance;
        private static Material _cachedDustMat;
        private static Texture2D _cachedDustTex;
        private static readonly Dictionary<Transform, Vector3> OriginalScales = new Dictionary<Transform, Vector3>(32);

        private static readonly AnimationCurve BounceCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.50f, 1.15f),
            new Keyframe(0.78f, 0.95f),
            new Keyframe(1.00f, 1.00f)
        );

        public static BuildingConstructionFX EnsureInstance()
        {
            if (_instance != null) return _instance;
            GameObject go = new GameObject("BuildingConstructionFX_Runner");
            _instance = go.AddComponent<BuildingConstructionFX>();
            return _instance;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        public static void PlayUpgradeTransition(
            GameObject oldModel,
            GameObject newModel,
            Vector3 groundCenter,
            float intensityScale = 1f,
            Action onCompleted = null)
        {
            EnsureInstance().StartCoroutine(
                TransitionRoutine(oldModel, newModel, groundCenter, Mathf.Clamp(intensityScale, 0.7f, 2.2f), onCompleted));
        }

        private static IEnumerator TransitionRoutine(
            GameObject oldModel,
            GameObject newModel,
            Vector3 groundCenter,
            float intensityScale,
            Action onCompleted)
        {
            // Baslangicta yogun toz duman + insaat baslangic sesi
            SpawnDustBurst(groundCenter, intensityScale * 1.45f);
            AudioManager.Instance?.PlayConstructionStart();

            // 1. Eski modeli ~0.25 sn icinde hizla kucult ve gizle
            if (oldModel != null && oldModel.activeSelf)
            {
                Transform oldTr = oldModel.transform;
                Vector3 origOldScale = GetOrCacheOriginalScale(oldTr);
                const float shrinkDur = 0.25f;
                float t = 0f;

                while (t < shrinkDur && oldTr != null)
                {
                    t += Time.deltaTime;
                    float k = 1f - Mathf.Clamp01(t / shrinkDur);
                    oldTr.localScale = origOldScale * (k * k);
                    yield return null;
                }

                if (oldModel != null)
                {
                    oldModel.SetActive(false);
                    oldTr.localScale = origOldScale;
                }
            }

            // 2. Yeni modeli 0 olcekten ~1.60 sn (+1 sn daha uzun) insaat ziplamasiyla yerlestir
            if (newModel != null)
            {
                Transform newTr = newModel.transform;
                Vector3 targetScale = GetOrCacheOriginalScale(newTr);

                newTr.localScale = Vector3.zero;
                newModel.SetActive(true);

                const float growDur = 2.25f; // Toplam animasyon: 0.25s + 2.25s = 2.50s
                float t = 0f;
                bool midDustPlayed = false;
                bool settleDustPlayed = false;
                while (t < growDur && newTr != null)
                {
                    t += Time.deltaTime;
                    float norm = Mathf.Clamp01(t / growDur);
                    if (!midDustPlayed && norm >= 0.30f)
                    {
                        midDustPlayed = true;
                        SpawnDustBurst(groundCenter + new Vector3(0.45f, 0f, -0.35f), intensityScale * 1.35f);
                    }
                    if (!settleDustPlayed && norm >= 0.62f)
                    {
                        settleDustPlayed = true;
                        SpawnDustBurst(groundCenter + new Vector3(-0.35f, 0f, 0.35f), intensityScale * 1.55f);
                        AudioManager.Instance?.PlayConstructionComplete();
                    }
                    float eval = BounceCurve.Evaluate(norm);
                    newTr.localScale = targetScale * Mathf.Max(0f, eval);
                    yield return null;
                }

                if (newTr != null) newTr.localScale = targetScale;
            }

            onCompleted?.Invoke();
        }

        private static Vector3 GetOrCacheOriginalScale(Transform tr)
        {
            if (OriginalScales.TryGetValue(tr, out Vector3 cached) && cached.sqrMagnitude > 0.0001f)
                return cached;

            Vector3 s = tr.localScale;
            if (s.sqrMagnitude < 0.0001f) s = Vector3.one;
            OriginalScales[tr] = s;
            return s;
        }

        private static void SpawnDustBurst(Vector3 groundCenter, float scale)
        {
            GameObject fxGo = new GameObject("ConstructionDustBurst");
            fxGo.transform.position = groundCenter + new Vector3(0f, 0.25f, 0f);

            ParticleSystem ps = fxGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.55f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f * scale, 4.4f * scale);
            main.startSize = new ParticleSystem.MinMaxCurve(0.85f * scale, 1.85f * scale);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.84f, 0.80f, 0.73f, 0.85f),
                new Color(0.76f, 0.75f, 0.72f, 0.72f));
            main.gravityModifier = -0.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            int burstCount = Mathf.RoundToInt(28 * scale);
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burstCount) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 2.6f * scale;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.35f, 1.15f),
                new Keyframe(1f, 0.10f)));

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.65f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = g;

            ParticleSystemRenderer rend = ps.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                rend.material = GetDustMaterial();
                rend.renderMode = ParticleSystemRenderMode.Billboard;
            }

            ps.Play();
        }

        private static Material GetDustMaterial()
        {
            if (_cachedDustMat != null) return _cachedDustMat;
            Shader sh = Shader.Find("Sprites/Default");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Particles/Standard Unlit");
            _cachedDustMat = new Material(sh);
            _cachedDustMat.mainTexture = GetSoftDustTexture();
            return _cachedDustMat;
        }

        private static Texture2D GetSoftDustTexture()
        {
            if (_cachedDustTex != null) return _cachedDustTex;
            const int sz = 64;
            _cachedDustTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            _cachedDustTex.wrapMode = TextureWrapMode.Clamp;
            float half = (sz - 1) * 0.5f;
            Color[] cols = new Color[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                    float a = Mathf.Clamp01(1f - d);
                    cols[y * sz + x] = new Color(1f, 1f, 1f, a * a);
                }
            }
            _cachedDustTex.SetPixels(cols);
            _cachedDustTex.Apply();
            return _cachedDustTex;
        }
    }
}
