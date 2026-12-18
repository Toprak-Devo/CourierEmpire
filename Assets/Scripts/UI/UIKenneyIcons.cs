using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Kenney Game Icons (2x White) paketindeki ikonlari merkezi olarak yukler, onbellekler ve UI elemanlarina ekler.
    /// </summary>
    public static class UIKenneyIcons
    {
        private const string RESOURCE_BASE = "UI/KenneyIcons/";
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>(24);

        public static Sprite Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (Cache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Sprite spr = Resources.Load<Sprite>(RESOURCE_BASE + key);
            if (spr == null)
            {
                Texture2D tex = Resources.Load<Texture2D>(RESOURCE_BASE + key);
                if (tex != null)
                {
                    spr = Sprite.Create(
                        tex,
                        new Rect(0f, 0f, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f),
                        100f);
                }
            }

            if (spr != null) Cache[key] = spr;
            return spr;
        }

        /// <summary>
        /// Bir panel veya buton icerisinde verilen anchor alanina en-boy orani korunmus beyaz/renkli ikon yerlestirir.
        /// </summary>
        public static Image PlaceIcon(
            Transform parent,
            string iconKey,
            Color tint,
            Vector2 anchorMin,
            Vector2 anchorMax,
            string objectName = "KenneyIcon")
        {
            Sprite spr = Get(iconKey);
            if (parent == null || spr == null) return null;

            GameObject go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = spr;
            img.color = tint;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;

            RectTransform rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
        }

        /// <summary>
        /// Mevcut bir butonun sol tarafina ikon ekler ve etiket metnini ikonla cakismayacak sekilde saga kaydirir.
        /// </summary>
        public static Image AttachLeftIconToButton(
            Button btn,
            Text label,
            string iconKey,
            Color iconColor,
            float iconRightAnchor = 0.27f,
            float verticalPad = 0.18f)
        {
            if (btn == null) return null;
            Image ico = PlaceIcon(
                btn.transform,
                iconKey,
                iconColor,
                new Vector2(0.05f, verticalPad),
                new Vector2(iconRightAnchor, 1f - verticalPad),
                "BtnIcon");

            if (ico != null && label != null)
            {
                RectTransform lrt = label.rectTransform;
                lrt.anchorMin = new Vector2(iconRightAnchor + 0.02f, 0.06f);
                lrt.anchorMax = new Vector2(0.96f, 0.94f);
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;
                label.alignment = TextAnchor.MiddleCenter;
            }
            return ico;
        }
    }
}
