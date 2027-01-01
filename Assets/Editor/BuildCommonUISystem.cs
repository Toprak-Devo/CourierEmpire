using System.IO;
using CourierEmpire.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Assets/UI/MainUITheme.asset ile ortak kullanilabilir prefab'lari olusturur:
    /// - Assets/UI/Prefabs/Common/UIPanelHeader.prefab
    /// - Assets/UI/Prefabs/Common/UIProgressStatBar.prefab
    /// </summary>
    public static class BuildCommonUISystem
    {
        private const string ThemeDir = "Assets/UI";
        private const string ThemeAssetPath = ThemeDir + "/MainUITheme.asset";
        private const string PrefabDir = "Assets/UI/Prefabs/Common";
        private const string HeaderPrefabPath = PrefabDir + "/UIPanelHeader.prefab";
        private const string StatBarPrefabPath = PrefabDir + "/UIProgressStatBar.prefab";

        [MenuItem("Courier Empire/Build Common UI Theme & Prefabs")]
        public static void BuildAll()
        {
            if (!Directory.Exists(ThemeDir)) Directory.CreateDirectory(ThemeDir);
            if (!Directory.Exists(PrefabDir)) Directory.CreateDirectory(PrefabDir);

            UIThemeConfig theme = CreateOrUpdateMainTheme();
            Sprite roundedSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/HomeModern/ui_rounded_rect_9slice.png");
            Sprite pillSpr = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/HomeModern/ui_pill_9slice.png");

            BuildHeaderPrefab(theme, roundedSpr, pillSpr);
            BuildProgressStatBarPrefab(theme, pillSpr);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[BuildCommonUISystem] MainUITheme.asset, UIPanelHeader.prefab ve UIProgressStatBar.prefab hazir.");
        }

        private static UIThemeConfig CreateOrUpdateMainTheme()
        {
            UIThemeConfig cfg = AssetDatabase.LoadAssetAtPath<UIThemeConfig>(ThemeAssetPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<UIThemeConfig>();
                AssetDatabase.CreateAsset(cfg, ThemeAssetPath);
            }

            cfg.backdropColor = new Color(0.055f, 0.122f, 0.184f, 1f);      // #0E1F2F
            cfg.backdropTopColor = new Color(0.098f, 0.212f, 0.310f, 1f);   // #19364F
            cfg.glassCardBg = new Color(0.102f, 0.184f, 0.259f, 0.90f);     // #1A2F42
            cfg.glassBorder = new Color(0.290f, 0.455f, 0.569f, 0.45f);     // #4A7491
            cfg.pillBg = new Color(0.071f, 0.137f, 0.200f, 0.95f);          // #122333
            cfg.primaryGreen = new Color(0.165f, 0.780f, 0.478f, 1f);       // #2AC77A
            cfg.secondaryBlue = new Color(0.169f, 0.612f, 0.949f, 1f);      // #2B9CF2
            cfg.closeRed = new Color(0.910f, 0.298f, 0.298f, 1f);           // #E84C4C
            cfg.goldBadge = new Color(0.965f, 0.725f, 0.231f, 1f);          // #F6B93B
            cfg.lockedCardBg = new Color(0.149f, 0.204f, 0.259f, 0.92f);    // #263442
            cfg.glassTitleText = Color.white;                               // #FFFFFF
            cfg.glassSubtitleText = new Color(0.624f, 0.706f, 0.780f, 1f);  // #9FB4C7
            cfg.glassValueText = Color.white;                               // #FFFFFF

            EditorUtility.SetDirty(cfg);
            return cfg;
        }

        private static void BuildHeaderPrefab(UIThemeConfig theme, Sprite roundedSpr, Sprite pillSpr)
        {
            GameObject root = new GameObject("UIPanelHeader", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Shadow), typeof(UIThemedElement));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0.89f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(1080f, 160f);

            Image bg = root.GetComponent<Image>();
            bg.sprite = roundedSpr;
            bg.type = Image.Type.Sliced;
            root.GetComponent<Outline>().effectDistance = new Vector2(1.2f, -1.2f);
            Shadow sh = root.GetComponent<Shadow>();
            sh.effectColor = new Color(0.01f, 0.03f, 0.06f, 0.45f);
            sh.effectDistance = new Vector2(0f, -4f);
            root.GetComponent<UIThemedElement>().Configure(UIElementThemeRole.CardBg, theme);

            // Sol ikon rozeti
            GameObject iconBadge = CreateChildImage(root.transform, "IconBadge", roundedSpr, new Vector2(0.03f, 0.18f), new Vector2(0.14f, 0.82f), theme, UIElementThemeRole.SecondaryBtn);
            CreateChildImage(iconBadge.transform, "Icon", null, new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f), null, null).GetComponent<Image>().preserveAspect = true;

            // Baslik & alt baslik
            Text title = CreateChildText(root.transform, "Title", "BAŞLIK", 30, FontStyle.Bold, TextAnchor.MiddleLeft, new Vector2(0.165f, 0.48f), new Vector2(0.84f, 0.90f), theme, UIElementThemeRole.TitleText);
            title.resizeTextForBestFit = true;
            Text sub = CreateChildText(root.transform, "Subtitle", "Alt Başlık", 20, FontStyle.Normal, TextAnchor.MiddleLeft, new Vector2(0.165f, 0.12f), new Vector2(0.84f, 0.50f), theme, UIElementThemeRole.SubtitleText);
            sub.resizeTextForBestFit = true;

            // Sag ust kirmizi kapatma butonu
            GameObject closeGo = CreateChildImage(root.transform, "Btn_Close", pillSpr, new Vector2(0.865f, 0.20f), new Vector2(0.97f, 0.80f), theme, UIElementThemeRole.CloseBtn);
            closeGo.AddComponent<Button>().targetGraphic = closeGo.GetComponent<Image>();
            CreateChildText(closeGo.transform, "X", "✕", 28, FontStyle.Bold, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, theme, UIElementThemeRole.TitleText);

            PrefabUtility.SaveAsPrefabAsset(root, HeaderPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static void BuildProgressStatBarPrefab(UIThemeConfig theme, Sprite pillSpr)
        {
            GameObject root = new GameObject("UIProgressStatBar", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(UIThemedElement));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(460f, 64f);

            Image bg = root.GetComponent<Image>();
            bg.sprite = pillSpr;
            bg.type = Image.Type.Sliced;
            root.GetComponent<Outline>().effectDistance = new Vector2(1f, -1f);
            root.GetComponent<UIThemedElement>().Configure(UIElementThemeRole.PillBg, theme);

            // Sol ikon
            CreateChildImage(root.transform, "Icon", null, new Vector2(0.03f, 0.20f), new Vector2(0.13f, 0.80f), null, null).GetComponent<Image>().preserveAspect = true;

            // Etiket + Deger
            CreateChildText(root.transform, "Label", "Durum", 16, FontStyle.Normal, TextAnchor.MiddleLeft, new Vector2(0.15f, 0.48f), new Vector2(0.65f, 0.92f), theme, UIElementThemeRole.SubtitleText);
            CreateChildText(root.transform, "Value", "100%", 18, FontStyle.Bold, TextAnchor.MiddleRight, new Vector2(0.65f, 0.48f), new Vector2(0.96f, 0.92f), theme, UIElementThemeRole.ValueText);

            // Dolgu cubugu
            GameObject track = CreateChildImage(root.transform, "Track", pillSpr, new Vector2(0.15f, 0.14f), new Vector2(0.96f, 0.36f), theme, UIElementThemeRole.LockedCardBg);
            GameObject fill = CreateChildImage(track.transform, "Fill", pillSpr, new Vector2(0f, 0f), new Vector2(0.68f, 1f), theme, UIElementThemeRole.PrimaryBtn);
            fill.GetComponent<Image>().raycastTarget = false;

            PrefabUtility.SaveAsPrefabAsset(root, StatBarPrefabPath);
            Object.DestroyImmediate(root);
        }

        private static GameObject CreateChildImage(Transform parent, string name, Sprite spr, Vector2 aMin, Vector2 aMax, UIThemeConfig theme, UIElementThemeRole? role)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Image img = go.GetComponent<Image>();
            img.sprite = spr;
            img.type = spr != null ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;

            if (theme != null && role.HasValue)
            {
                UIThemedElement el = go.AddComponent<UIThemedElement>();
                el.Configure(role.Value, theme);
            }
            return go;
        }

        private static Text CreateChildText(Transform parent, string name, string content, int size, FontStyle style, TextAnchor anchor, Vector2 aMin, Vector2 aMax, UIThemeConfig theme, UIElementThemeRole role)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text txt = go.GetComponent<Text>();
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.alignment = anchor;
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.raycastTarget = false;

            UIThemedElement el = go.AddComponent<UIThemedElement>();
            el.Configure(role, theme);
            return txt;
        }
    }
}
