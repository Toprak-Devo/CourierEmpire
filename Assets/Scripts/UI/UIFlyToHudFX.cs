using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Odul aliminda ust HUD'daki Para / Elmas / XP kapsulune ucan kucuk ikon efekti (Juice).
    /// </summary>
    public static class UIFlyToHudFX
    {
        public static void SpawnBurst(MonoBehaviour host, Transform canvasRoot, string iconKey, Color tint, Vector2 targetAnchorNorm, int count = 5)
        {
            if (host == null || canvasRoot == null || count <= 0) return;
            Sprite spr = UIKenneyIcons.Get(iconKey);
            if (spr == null) return;

            host.StartCoroutine(PlayBurstRoutine(canvasRoot, spr, tint, targetAnchorNorm, Mathf.Clamp(count, 1, 8)));
        }

        private static IEnumerator PlayBurstRoutine(Transform canvasRoot, Sprite spr, Color tint, Vector2 targetNorm, int count)
        {
            Vector2 startNorm = new Vector2(0.50f, 0.45f);
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("FlyFX_Icon");
                go.transform.SetParent(canvasRoot, false);
                go.transform.SetAsLastSibling();

                Image img = go.AddComponent<Image>();
                img.sprite = spr;
                img.color = tint;
                img.raycastTarget = false;
                img.preserveAspect = true;

                RectTransform rt = img.rectTransform;
                Vector2 jitter = new Vector2(Random.Range(-0.08f, 0.08f), Random.Range(-0.05f, 0.05f));
                Vector2 from = startNorm + jitter;
                Vector2 halfSize = new Vector2(0.026f, 0.015f);
                rt.anchorMin = from - halfSize;
                rt.anchorMax = from + halfSize;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                float delay = i * 0.055f;
                canvasRoot.GetComponent<MonoBehaviour>()?.StartCoroutine(FlyOne(go, rt, from, targetNorm, halfSize, delay));
            }
            yield return null;
        }

        private static IEnumerator FlyOne(GameObject go, RectTransform rt, Vector2 from, Vector2 to, Vector2 halfSize, float delay)
        {
            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);

            float dur = 0.48f;
            float elapsed = 0f;
            Vector2 ctrl = (from + to) * 0.5f + new Vector2(Random.Range(-0.10f, 0.10f), 0.12f);

            while (elapsed < dur && go != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - Mathf.Pow(1f - t, 3f);

                Vector2 p = (1f - ease) * (1f - ease) * from
                          + 2f * (1f - ease) * ease * ctrl
                          + ease * ease * to;
                float scale = Mathf.Lerp(1.15f, 0.65f, ease);
                rt.anchorMin = p - halfSize * scale;
                rt.anchorMax = p + halfSize * scale;
                yield return null;
            }

            if (go != null)
                Object.Destroy(go);
        }
    }
}
