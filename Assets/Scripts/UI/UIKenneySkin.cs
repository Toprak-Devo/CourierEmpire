using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Kenney UI Pack (2x) ve Fantasy UI Borders (2x) paketlerinden 9-slice kart, buton,
    /// cerceve ve ilerleme cubugu sprite'larini merkezi olarak yukler ve onbellekler.
    /// </summary>
    public static class UIKenneySkin
    {
        private const string RESOURCE_BASE = "UI/KenneySkin/";
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(16);

        public static Sprite ButtonDepth => GetSliced("btn_rect_depth", new Vector4(24f, 26f, 24f, 24f));
        public static Sprite ButtonGloss => GetSliced("btn_rect_gloss", new Vector4(24f, 26f, 24f, 24f));
        public static Sprite ButtonFlat => GetSliced("btn_rect_flat", new Vector4(22f, 22f, 22f, 22f));
        public static Sprite ButtonSquare => GetSliced("btn_square_depth", new Vector4(22f, 24f, 22f, 22f));
        public static Sprite CardSurface => GetSliced("card_surface", new Vector4(22f, 22f, 22f, 22f));
        public static Sprite CardOutline => GetSliced("card_outline", new Vector4(22f, 22f, 22f, 22f));
        public static Sprite ModalFrame => GetSliced("modal_frame", new Vector4(28f, 28f, 28f, 28f));
        public static Sprite ModalBorder => GetSliced("modal_border", new Vector4(28f, 28f, 28f, 28f));
        public static Sprite BarTrack => GetSliced("bar_track", new Vector4(12f, 8f, 12f, 8f));
        public static Sprite Divider => GetSliced("divider", new Vector4(12f, 4f, 12f, 4f));

        private static Sprite _pillSprite;
        private static Sprite _roundedRectSprite;

        /// <summary>
        /// Yumusak ve puruzsuz gercek hap (capsule/pill) 9-slice sprite'i uretir.
        /// </summary>
        public static Sprite PillSprite
        {
            get
            {
                if (_pillSprite == null) _pillSprite = CreateProceduralRoundedSprite(64, 64, 30);
                return _pillSprite;
            }
        }

        /// <summary>
        /// Yuvarlatilmis koseli kart / buton / giris kutusu 9-slice sprite'i uretir.
        /// </summary>
        public static Sprite RoundedRectSprite
        {
            get
            {
                if (_roundedRectSprite == null) _roundedRectSprite = CreateProceduralRoundedSprite(64, 64, 18);
                return _roundedRectSprite;
            }
        }

        private static Sprite CreateProceduralRoundedSprite(int width, int height, int radius)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float r = Mathf.Min(radius, Mathf.Min(width, height) * 0.48f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (width - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (height - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();

            float b = Mathf.Ceil(r);
            return Sprite.Create(tex, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        }

        public static Sprite GetSliced(string key, Vector4 fallbackBorder)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Sprite spr = Resources.Load<Sprite>(RESOURCE_BASE + key);
            if (spr != null && spr.border.sqrMagnitude < 1f && spr.texture != null)
            {
                // Unity henuz 9-slice border ile yeniden import etmediyse aninda guvenli 9-slice kopya olustur
                Texture2D tex = spr.texture;
                Vector4 safeB = ClampBorder(tex, fallbackBorder);
                spr = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, safeB);
            }
            else if (spr == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(RESOURCE_BASE + key);
                if (tex != null)
                {
                    Vector4 safeB = ClampBorder(tex, fallbackBorder);
                    spr = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect, safeB);
                }
            }

            if (spr != null) Cache[key] = spr;
            return spr;
        }

        private static Vector4 ClampBorder(Texture2D tex, Vector4 border)
        {
            float maxX = Mathf.Max(2f, tex.width * 0.35f);
            float maxY = Mathf.Max(2f, tex.height * 0.35f);
            return new Vector4(
                Mathf.Min(border.x, maxX),
                Mathf.Min(border.y, maxY),
                Mathf.Min(border.z, maxX),
                Mathf.Min(border.w, maxY));
        }

        /// <summary>
        /// Modal pencere kartinin uzerine zarif, modern ve dokunmayi engellemeyen Kenney cerceve katmani ekler.
        /// </summary>
        public static Image AddModalBorderOverlay(Transform modalCard, Color? borderColor = null)
        {
            if (modalCard == null) return null;
            Sprite borderSpr = ModalBorder;
            if (borderSpr == null) return null;

            GameObject go = new GameObject("KenneyModalBorder");
            go.transform.SetParent(modalCard, false);
            Image img = go.AddComponent<Image>();
            img.sprite = borderSpr;
            img.type = Image.Type.Sliced;
            img.color = borderColor ?? new Color(0.18f, 0.28f, 0.38f, 0.22f);
            img.raycastTarget = false;

            RectTransform rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
        }
    }
}
