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
